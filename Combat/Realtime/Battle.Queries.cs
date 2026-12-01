using System;
using System.Collections.Generic;
using LegendQuest.Characters;

namespace LegendQuest.Combat.Realtime;

/// <summary>Read-only queries for the HUD: a fighter's bar (slots, cooldowns, GCD, costs, why not), threat, boss phases.</summary>
/// <remarks>None of these change the fight, so they're safe to call every frame.</remarks>
public sealed partial class Battle
{
    /// <summary>Slot keys: 1 auto, 2-4 skills, 5 ultimate, 6 potion, 7 Soul-Link.</summary>
    public const int PotionKey = 6, SoulLinkKey = 7;

    /// <summary>A fighter's hotbar (11-combat.md §2.4): keys 1-5 are their class's (or form's) auto, skills and ultimate, 6 the potion, 7 the Soul-Link for the duo.</summary>
    public IReadOnlyList<BarSlot> Bar(Fighter f)
    {
        var slots = new List<BarSlot>();
        Fighter target = f.Target;
        if (f.Form is not null || f.ClassId is null)
        {
            for (int i = 0; i < f.BarSkills.Count; i++) slots.Add(Slot(f, i + 1, f.BarSkills[i], 1, target));
        }
        else
        {
            ClassKit kit = SkillCatalog.Kit(f.ClassId.Value);
            int[] ranks = { 1, 1, ClassRanks.Opens(ClassRanks.Skill2Rank), ClassRanks.Opens(ClassRanks.Skill3Rank), ClassRanks.Opens(ClassRanks.UltimateRank) };
            IReadOnlyList<SkillDefinition> bar = kit.Bar;
            for (int i = 0; i < bar.Count; i++) slots.Add(Slot(f, i + 1, bar[i], ranks[i], target));
        }
        if (f.Kind == FighterKind.Member) slots.Add(Slot(f, PotionKey, Potion, 1, f));
        if (f.Id is Origins.You or Origins.SoulBound && f.Kind == FighterKind.Member)
        {
            string why = SoulLinkProblem(f, target);
            slots.Add(new BarSlot(SoulLinkKey, SkillCatalog.Get(SkillCatalog.SoulLinkStrike), SoulLinkActive, 1, 0, 0, 0, 0, 0, true,
                target is not null && InReach(f, SkillCatalog.Get(SkillCatalog.SoulLinkStrike), target), why is null, why, _soulCharges));
        }
        return slots;
    }

    /// <summary>One bar slot.</summary>
    private BarSlot Slot(Fighter f, int key, SkillDefinition skill, int unlock, Fighter target)
    {
        bool unlocked = f.Rank >= unlock && (f.BarSkills.Contains(skill) || skill == Potion);
        int left = CooldownLeft(f, skill);
        int total = skill == Potion ? PotionCooldownMs : f.CooldownTotal.TryGetValue(skill.Id, out int was) ? was : CooldownLength(f, skill);
        int gcdLeft = skill.OnGcd ? Math.Max(0, f.GcdUntilMs - NowMs) : 0;
        Fighter aimed = target is not null && (skill.Target != SkillTarget.Foe || Hostile(f, target)) ? target : DefaultTarget(f, skill);
        string why = unlocked ? Problem(f, skill, aimed) : $"Rank {unlock}";
        int cost = FocusCost(f, skill);
        return new BarSlot(key, skill, unlocked, unlock, left, total, gcdLeft, f.GcdTotalMs, cost, cost <= f.Focus, aimed is null || InReach(f, skill, aimed),
            unlocked && why is null, why, 0);
    }

    /// <summary>Why a fighter can't use a skill on a target now (cooldown, GCD, Focus, no target...), or null if they can. Being out of reach doesn't count, since using it walks them in.</summary>
    /// <param name="f">The user.</param>
    /// <param name="skill">The skill.</param>
    /// <param name="target">The target, or null to let the skill choose.</param>
    public string WhyNot(Fighter f, SkillDefinition skill, Fighter target = null) => Problem(f, skill, target);

    /// <summary>A boss's phases for the pips on its frame: current phase, its name, and where each starts.</summary>
    public PhaseView Phase(Fighter boss)
    {
        IReadOnlyList<FoePhase> phases = boss.Enemy?.Phases ?? Array.Empty<FoePhase>();
        string name = boss.Phase >= 2 && boss.Phase - 2 < phases.Count ? phases[boss.Phase - 2].Name : null;
        var shares = new List<double> { 1.0 };
        foreach (FoePhase phase in phases) shares.Add(phase.AtShare);
        return new PhaseView(boss.Phase, name, shares);
    }

    /// <summary>True if a foe gets the wide boss frame: it has phases, or it's the only foe in a boss fight.</summary>
    public bool IsBoss(Fighter f) => f.Side == Side.Foes && (f.Enemy?.Phases.Count > 0 || Encounter.Boss && f.Kind == FighterKind.Foe && f.Enemy?.Big == true);

    /// <summary>Time left on an aura, for its timer.</summary>
    public int Remaining(Aura aura) => aura.RemainingMs(NowMs);

    /// <summary>Extra gold from the fight's loot in percent, from party passives (Captain's Share), for the result panel.</summary>
    public int GoldBonusPct
    {
        get
        {
            int total = 0;
            foreach (Fighter f in _fighters)
                if (f.Side == Side.Party && f.Kind == FighterKind.Member) total += (int)Sum(f, Stat.GoldPct, default);
            return total;
        }
    }

    /// <summary>Gold the party stole in the fight (Pick Pocket, Everyone's Pocket), as percent of each foe's loot by foe id, for the result panel. Sum of the Stole events.</summary>
    public IReadOnlyDictionary<string, int> Stolen => _stolen;
}

/// <summary>One hotbar slot.</summary>
/// <param name="Key">Its key, 1 to 7.</param>
/// <param name="Skill">The skill in it.</param>
/// <param name="Unlocked">True if the class rank has opened it.</param>
/// <param name="UnlockRank">The rank it opens at.</param>
/// <param name="CooldownLeftMs">Its own cooldown left.</param>
/// <param name="CooldownTotalMs">Full cooldown length, for the sweep.</param>
/// <param name="GcdLeftMs">GCD left on it (0 for skills off the GCD).</param>
/// <param name="GcdTotalMs">Length of the last GCD.</param>
/// <param name="FocusCost">Its current cost.</param>
/// <param name="Affordable">True if they have the Focus.</param>
/// <param name="InReach">True if its target is in reach (tinted red if not).</param>
/// <param name="Usable">True if pressing it now would use it (or walk into reach).</param>
/// <param name="WhyNot">Why not, or null.</param>
/// <param name="Charges">Soul-Link charges, for slot 7.</param>
public sealed record BarSlot(int Key, SkillDefinition Skill, bool Unlocked, int UnlockRank, int CooldownLeftMs, int CooldownTotalMs, int GcdLeftMs, int GcdTotalMs,
    int FocusCost, bool Affordable, bool InReach, bool Usable, string WhyNot, int Charges);

/// <summary>A boss's phases as its frame shows them.</summary>
/// <param name="Current">Current phase, from 1.</param>
/// <param name="Name">Current phase name, or null for the first.</param>
/// <param name="Shares">HP share each phase starts at, including the first (1.0). Where the pips go on the bar.</param>
public sealed record PhaseView(int Current, string Name, IReadOnlyList<double> Shares);
