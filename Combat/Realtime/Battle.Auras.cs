using System;
using System.Collections.Generic;
using System.Numerics;
using LegendQuest.Rules;

namespace LegendQuest.Combat.Realtime;

/// <summary>Auras (11-combat.md §3.6 and §4.4): applying and refreshing, ticks and saves, using up, cleansing, concentration, condition effects, and summing stat mods.</summary>
public sealed partial class Battle
{
    /// <summary>How long a knockdown keeps someone on the ground.</summary>
    public const int KnockdownMs = 1500;

    /// <summary>Default duration for temporary HP.</summary>
    private const int DefaultShieldMs = 30000;

    // What's on someone.

    /// <summary>True if a condition is on someone.</summary>
    public bool Has(Fighter f, ConditionId condition)
    {
        foreach (Aura aura in f.AuraList)
            if (!aura.Gone && aura.Definition.Condition == condition) return true;
        return false;
    }

    /// <summary>True if someone counts as marked: the Marked condition, or an aura that acts as a mark (Hunter's Mark).</summary>
    public bool IsMarked(Fighter f)
    {
        foreach (Aura aura in f.AuraList)
            if (!aura.Gone && (aura.Definition.Condition == ConditionId.Marked || aura.Definition.CountsAsMarked)) return true;
        return false;
    }

    /// <summary>True if someone is Restrained or Prone because of a given source.</summary>
    private bool HeldBy(Fighter f, Fighter source)
    {
        foreach (Aura aura in f.AuraList)
            if (!aura.Gone && aura.Source == source && aura.Definition.Condition is ConditionId.Restrained or ConditionId.Prone) return true;
        return false;
    }

    /// <summary>The first aura with this condition on someone, or null.</summary>
    internal Aura First(Fighter f, ConditionId condition)
    {
        foreach (Aura aura in f.AuraList)
            if (!aura.Gone && aura.Definition.Condition == condition) return aura;
        return null;
    }

    /// <summary>True if someone can act: not out, not Stunned or Frozen, not vanished.</summary>
    public bool CanAct(Fighter f) => f.IsStanding && !f.Vanished && !Has(f, ConditionId.Stunned) && !Has(f, ConditionId.Frozen);

    /// <summary>True if someone can walk: they can act, aren't rooted (Restrained, Prone), and aren't mid-move, casting or helping someone up.</summary>
    public bool CanMove(Fighter f) => CanAct(f) && f.Action is null && f.Helping is null && !Has(f, ConditionId.Restrained) && !Has(f, ConditionId.Prone);

    /// <summary>True if an aura definition changes a stat.</summary>
    private static bool HasMod(AuraDefinition aura, Stat stat)
    {
        foreach (StatMod mod in aura.Mods)
            if (mod.Stat == stat) return true;
        return false;
    }

    /// <summary>True if someone is immune to a condition.</summary>
    internal bool Immune(Fighter f, ConditionId condition)
    {
        foreach ((StatMod mod, Fighter _) in Mods(f, Stat.Immune))
            if (mod.Condition == condition) return true;
        return false;
    }

    /// <summary>Every mod on someone for a stat, with its source: their passives, their auras (once per stack), and allies' passives that reach them.</summary>
    internal IEnumerable<(StatMod Mod, Fighter From)> Mods(Fighter f, Stat stat)
    {
        foreach (SkillDefinition passive in f.PassiveSkills)
            foreach (StatMod mod in passive.Mods)
                if (mod.Stat == stat) yield return (mod, f);

        foreach (Aura aura in f.AuraList)
        {
            if (aura.Gone) continue;
            foreach (StatMod mod in aura.Definition.Mods)
                if (mod.Stat == stat)
                    for (int i = 0; i < aura.Stacks; i++) yield return (mod, aura.Source ?? f);
        }

        foreach (Fighter ally in _fighters)
        {
            if (ally.Side != f.Side || !ally.IsStanding) continue;
            foreach (SkillDefinition passive in ally.PassiveSkills)
            {
                if (passive.AllyMods.Count == 0) continue;
                if (passive.AllyRadius > 0f && Vector2.Distance(ally.Position, f.Position) > passive.AllyRadius) continue;
                foreach (StatMod mod in passive.AllyMods)
                    if (mod.Stat == stat) yield return (mod, ally);
            }
        }
    }

    /// <summary>True if a mod applies in this context.</summary>
    /// <param name="mod">The mod.</param>
    /// <param name="f">Who has it.</param>
    /// <param name="context">The context.</param>
    /// <param name="from">Its source (the passive's owner or aura's source), for mods that care.</param>
    internal bool Counts(StatMod mod, Fighter f, in ModContext context, Fighter from = null)
    {
        if (mod.Type is DamageType type && context.Type is DamageType asked && type != asked && mod.Stat is Stat.Resist or Stat.Vulnerable) return false;
        return mod.When switch
        {
            When.Always => true,
            When.Melee => context.Melee,
            When.Ranged => context.Ranged,
            When.Spell => context.Spell,
            When.VsMarked => context.Other is not null && IsMarked(context.Other),
            When.BelowHalf => f.HpShare < 0.5,
            When.VsUndead => context.Other?.Enemy?.Undead == true,
            When.Dark => Rules.Dark,
            When.Daylight => !Rules.Dark && Rules.Outdoors,
            When.TargetBelowQuarter => context.Other is not null && context.Other.HpShare < 0.25,
            When.VsHeld => context.Other is not null && (Has(context.Other, ConditionId.Restrained) || Has(context.Other, ConditionId.Prone)),
            When.ClassSkill => context.ClassSkill,
            When.VsHeldBySource => context.Other is not null && HeldBy(context.Other, from ?? f),
            When.VsAttackingOthers => context.Other?.Target is Fighter victim && victim != f && victim.Side == f.Side && Hostile(context.Other, f),
            When.OnOthers => context.Other is not null && context.Other != f,
            _ => false,
        };
    }

    /// <summary>Total of all mods for a stat on someone in this context, including ability-modifier mods from their source.</summary>
    internal double Sum(Fighter f, Stat stat, in ModContext context)
    {
        double total = 0;
        foreach ((StatMod mod, Fighter from) in Mods(f, stat))
        {
            if (!Counts(mod, f, context, from)) continue;
            total += mod.Amount;
            if (mod.Of is Ability ability) total += from.Scores.Modifier(ability);
        }
        return total;
    }

    /// <summary>True if any mod for a stat applies to someone in this context.</summary>
    internal bool Any(Fighter f, Stat stat, in ModContext context)
    {
        foreach ((StatMod mod, Fighter from) in Mods(f, stat))
            if (Counts(mod, f, context, from)) return true;
        return false;
    }

    /// <summary>Rolls every die a stat's mods add (Bless's 1d4).</summary>
    internal int RollMods(Fighter f, Stat stat, in ModContext context)
    {
        int total = 0;
        foreach ((StatMod mod, Fighter from) in Mods(f, stat))
            if (Counts(mod, f, context, from) && !mod.Dice.IsNone) total += mod.Dice.Roll(_rng).Total;
        return total;
    }

    // Applying.

    /// <summary>Applies an aura. If the same source's aura is already on them it refreshes (or stacks). Does nothing for a condition they're immune to.</summary>
    /// <returns>The aura on them, or null if it didn't apply.</returns>
    internal Aura ApplyAura(Fighter t, AuraDefinition definition, Fighter source, SkillDefinition skill, int dc, int amount = 0)
    {
        if (t.IsDead || t.HasLeft || !t.Present) return null;
        if (definition.Condition is ConditionId condition && Immune(t, condition))
        {
            Emit(new BattleEvent { Kind = BattleEventKind.AuraRemoved, ActorId = source?.Id, TargetId = t.Id, AuraId = definition.Id, Text = $"{t.Name} is immune to {definition.Name}." });
            return null;
        }
        if (definition.Condition == ConditionId.Prone && t.Enemy is { Big: true }) return null;
        if (definition.Condition == ConditionId.Restrained && definition.DurationMs > 0 && source is not null)
        {
            int longer = (int)Sum(source, Stat.RestrainedMs, default);
            if (longer > 0) definition = definition with { DurationMs = definition.DurationMs + longer };
        }

        foreach (Aura existing in t.AuraList)
        {
            if (existing.Gone || existing.Id != definition.Id || existing.Source != source) continue;
            if (definition.Stacks) existing.Stacks = Math.Min(definition.MaxStacks, existing.Stacks + 1);
            existing.StartMs = NowMs;
            existing.EndsAtMs = definition.DurationMs > 0 ? NowMs + definition.DurationMs : 0;
            existing.Charges = definition.Charges;
            if (definition.Shield) existing.Amount = Math.Max(existing.Amount, amount);
            Emit(new BattleEvent
            {
                Kind = BattleEventKind.AuraRefreshed, ActorId = source?.Id, TargetId = t.Id, AuraId = definition.Id, SkillId = skill?.Id, Amount = existing.Stacks,
                DurationMs = definition.DurationMs,
            });
            return existing;
        }

        var aura = new Aura(definition, source, skill, NowMs, dc)
        {
            EndsAtMs = definition.DurationMs > 0 ? NowMs + definition.DurationMs : 0,
            NextTickMs = NowMs + definition.TickMs,
            Amount = amount,
        };
        if (skill?.Concentration == true && source is not null)
        {
            // One concentration at a time (§3.6). A different skill ends the old one, and so does the same
            // skill on a new target. One cast hitting several targets in the same tick keeps them all.
            if (source.Concentrating is not null && source.Concentrating != skill) EndConcentration(source);
            else if (source.Concentrating == skill)
                foreach (Fighter other in _fighters)
                    foreach (Aura held in other.AuraList)
                        if (!held.Gone && held.Concentration && held.Source == source && held.Skill == skill && held.StartMs < NowMs) RemoveAura(other, held, "concentration moved");
            source.Concentrating = skill;
            aura.Concentration = true;
        }
        t.AuraList.Add(aura);
        Emit(new BattleEvent
        {
            Kind = BattleEventKind.AuraApplied, ActorId = source?.Id, TargetId = t.Id, AuraId = definition.Id, SkillId = skill?.Id, Amount = definition.Shield ? amount : 1,
            DurationMs = definition.DurationMs, Text = $"{t.Name}: {definition.Name}.",
        });
        OnCondition(t, aura, source);
        if (!definition.Beneficial && definition.Condition is ConditionId control && Controls(control) && source is not null && Hostile(source, t)) AllyControlled(t, aura, source);
        return aura;
    }

    /// <summary>True if a condition takes away control, for passives that answer it (Choose It Yourself).</summary>
    private static bool Controls(ConditionId condition) => condition is ConditionId.Stunned or ConditionId.Frozen or ConditionId.Restrained or ConditionId.Prone
        or ConditionId.Charmed or ConditionId.Frightened or ConditionId.Blinded;

    /// <summary>Runs the side's OnAllyControlled procs (Choose It Yourself, once a fight) when a foe puts a control condition on an ally.</summary>
    private void AllyControlled(Fighter t, Aura aura, Fighter source)
    {
        foreach (Fighter ally in _fighters)
        {
            if (ally.Side != t.Side || !ally.IsStanding) continue;
            foreach (SkillDefinition passive in ally.PassiveSkills)
                foreach (Proc proc in passive.Procs)
                {
                    if (proc.Trigger != ProcTrigger.OnAllyControlled || aura.Gone || !ProcReady(ally, passive, proc)) continue;
                    Emit(new BattleEvent { Kind = BattleEventKind.ReactionFired, ActorId = ally.Id, TargetId = t.Id, SkillId = passive.Id, Text = $"{ally.Name} won't have it ({passive.Name})." });
                    foreach (Effect effect in proc.Effects) ApplyLoose(ally, passive, effect, t, source);
                    return;
                }
        }
    }

    /// <summary>Immediate condition effects: Stun or freeze stops a cast, knockdown drops them, taunt turns them, root stops walking.</summary>
    private void OnCondition(Fighter t, Aura aura, Fighter source)
    {
        switch (aura.Definition.Condition)
        {
            case ConditionId.Stunned:
            case ConditionId.Frozen:
                Interrupt(t, aura.Name);
                t.Goal = null;
                CancelHelp(t);
                break;
            case ConditionId.Prone:
                Interrupt(t, "knocked down");
                t.Goal = null;
                CancelHelp(t);
                t.CurrentMotion = "knockdown";
                t.MotionStartMs = NowMs;
                Emit(new BattleEvent { Kind = BattleEventKind.KnockedDown, ActorId = source?.Id, TargetId = t.Id, Motion = "knockdown", Position = t.Position, DurationMs = aura.TotalMs });
                break;
            case ConditionId.Restrained:
                t.Goal = null;
                break;
            case ConditionId.Taunted when source is not null:
                if (t.Target != source && Hostile(t, source))
                {
                    t.Target = source;
                    Emit(new BattleEvent { Kind = BattleEventKind.ThreatTargetChanged, ActorId = t.Id, TargetId = source.Id });
                }
                Emit(new BattleEvent { Kind = BattleEventKind.Taunted, ActorId = source.Id, TargetId = t.Id, DurationMs = aura.TotalMs, Text = $"{t.Name} is taunted by {source.Name}." });
                break;
        }
    }

    /// <summary>Removes an aura with a reason. Removing a knockdown means getting up. A concentration source stops concentrating when its last aura goes.</summary>
    internal void RemoveAura(Fighter t, Aura aura, string why)
    {
        if (aura.Gone) return;
        aura.Gone = true;
        Emit(new BattleEvent { Kind = BattleEventKind.AuraRemoved, ActorId = aura.SourceId, TargetId = t.Id, AuraId = aura.Id, Text = why is null ? null : $"{t.Name}: {aura.Name} ends ({why})." });
        if (aura.Definition.Condition == ConditionId.Prone && t.IsStanding)
        {
            t.CurrentMotion = "getup";
            t.MotionStartMs = NowMs;
            Emit(new BattleEvent { Kind = BattleEventKind.GotUp, ActorId = t.Id, Motion = "getup", Position = t.Position });
        }
    }

    /// <summary>Updates someone's auras: expired ones come off and ticking ones tick (damage, healing, or a save to end).</summary>
    private void TickAuras(Fighter t)
    {
        for (int i = 0; i < t.AuraList.Count; i++)
        {
            Aura aura = t.AuraList[i];
            if (aura.Gone) continue;
            AuraDefinition definition = aura.Definition;
            bool ticks = !definition.TickDice.IsNone || definition.SaveEnds is not null;
            if (ticks && NowMs >= aura.NextTickMs && !t.IsDead)
            {
                aura.NextTickMs += definition.TickMs;
                TickAura(t, aura);
                if (aura.Gone) continue;
            }
            if (aura.EndsAtMs > 0 && NowMs >= aura.EndsAtMs) RemoveAura(t, aura, null);
        }
    }

    /// <summary>One aura tick: damage or healing per stack (no crit, dodge or block, counts for Wild Focus), or its save.</summary>
    private void TickAura(Fighter t, Aura aura)
    {
        AuraDefinition definition = aura.Definition;
        int onDowned = definition.TickHeals && t.IsDown && aura.Source is Fighter healer ? (int)Sum(healer, Stat.HotOnDowned, default) : 0;
        if (!definition.TickDice.IsNone && (!t.IsDown || onDowned > 0))
        {
            int level = aura.Source?.Level ?? 1;
            DiceExpression dice = definition.TickPlus ? Scaled(definition.TickDice, level) : definition.TickDice;
            int amount = 0;
            for (int i = 0; i < aura.Stacks; i++) amount += Math.Max(0, dice.Roll(_rng).Total);
            if (onDowned > 0) amount *= onDowned;
            Emit(new BattleEvent { Kind = BattleEventKind.AuraTicked, ActorId = aura.SourceId, TargetId = t.Id, AuraId = aura.Id, Amount = amount, Flags = HitFlags.Tick });
            if (definition.TickHeals) Heal(aura.Source ?? t, t, amount, aura.Skill, tick: true);
            else Hurt(t, amount, definition.TickType, aura.Source, HitFlags.Tick, aura.Skill, ignoreResistance: false);
            if (aura.Source is Fighter source && source.IsStanding) GainFocus(source, FocusModels.Get(source.FocusModel).PerTick);
        }

        if (definition.SaveEnds is Ability save && !aura.Gone && t.IsStanding)
        {
            bool made = Save(t, save, aura.Dc, definition.Condition, aura.Source);
            Emit(new BattleEvent { Kind = BattleEventKind.AuraTicked, ActorId = aura.SourceId, TargetId = t.Id, AuraId = aura.Id, Flags = made ? HitFlags.Save : HitFlags.None });
            if (made) RemoveAura(t, aura, "saved");
        }
    }

    /// <summary>Uses up auras consumed by a kind of use (Inspired on an attack roll, Marked on the next attack, a free skill on the next skill). Removes a charge, and the aura when none are left.</summary>
    internal void UseUp(Fighter t, AuraUse use, Func<Aura, bool> only = null)
    {
        foreach (Aura aura in t.AuraList)
        {
            if (aura.Gone) continue;
            AuraUse by = aura.Definition.UsedBy;
            bool matches = by == use || use == AuraUse.NextAttack && by == AuraUse.NextRoll;
            if (!matches || only is not null && !only(aura)) continue;
            aura.Charges--;
            if (aura.Charges <= 0) RemoveAura(t, aura, "used");
        }
    }

    /// <summary>Removes harmful auras: those with the listed conditions, or all cleansable ones.</summary>
    internal void Cleanse(Fighter t, IReadOnlyList<ConditionId> conditions)
    {
        foreach (Aura aura in t.AuraList)
        {
            if (aura.Gone || aura.Beneficial || aura.Definition.Uncleansable) continue;
            bool named = conditions.Count == 0 || aura.Definition.Condition is ConditionId c && Contains(conditions, c);
            if (named) RemoveAura(t, aura, "cleansed");
        }
    }

    /// <summary>True if a list has a condition.</summary>
    private static bool Contains(IReadOnlyList<ConditionId> list, ConditionId id)
    {
        foreach (ConditionId each in list)
            if (each == id) return true;
        return false;
    }

    /// <summary>Ends someone's concentration and removes every aura it holds up.</summary>
    internal void EndConcentration(Fighter source)
    {
        if (source.Concentrating is null) return;
        SkillDefinition skill = source.Concentrating;
        source.Concentrating = null;
        foreach (Fighter f in _fighters)
            foreach (Aura aura in f.AuraList)
                if (!aura.Gone && aura.Concentration && aura.Source == source && aura.Skill == skill) RemoveAura(f, aura, "concentration broken");
    }

    /// <summary>Gives temporary HP as a shield aura. A bigger shield of the same kind replaces a smaller one.</summary>
    internal void Shield(Fighter t, int amount, AuraDefinition definition, Fighter source, SkillDefinition skill)
    {
        if (amount <= 0) return;
        definition ??= SkillCatalog.TempHpShield("temp-hp", "Temporary Hit Points", DefaultShieldMs);
        ApplyAura(t, definition, source, skill, 0, amount);
    }
}

/// <summary>Context for a stat check: against whom, what kind of hit, and what damage type.</summary>
internal readonly struct ModContext
{
    /// <summary>The other fighter: the attack's target, or the attacker.</summary>
    public Fighter Other { get; init; }

    /// <summary>True for a melee hit.</summary>
    public bool Melee { get; init; }

    /// <summary>True for a ranged hit.</summary>
    public bool Ranged { get; init; }

    /// <summary>True for a spell (anything that isn't a weapon hit).</summary>
    public bool Spell { get; init; }

    /// <summary>The damage type, or null.</summary>
    public DamageType? Type { get; init; }

    /// <summary>True if it's one of the user's own class skills.</summary>
    public bool ClassSkill { get; init; }
}
