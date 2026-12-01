using System;
using System.Collections.Generic;
using System.Numerics;
using LegendQuest.Characters;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// A real-time fight. Runs in fixed 20 ms ticks from a seed, takes commands, and returns what
/// happened each tick.
/// </summary>
/// <remarks>
/// <para>
/// Based on 11-combat.md and the contract's §3 API. The fight draws nothing and reads no clock.
/// Time is NowMs in whole ms, advanced by Step, and every roll comes from the fight's own Pcg32.
/// So the game (Step from Update with an accumulator) and the simulator (Step in a loop) play the
/// exact same fight from the same seed and commands. Commands are queued and applied at the start
/// of the next tick.
/// </para>
/// <para>
/// Tick order: queued commands; the encounter script (waves, guests, supports, time limit); due
/// hits and projectiles; each fighter (auras, Focus, death saves, Help, casts, swing timer, orders,
/// auto attack, walking); separation; AI for free fighters; and the outcome. Everything loops over
/// lists in fixed order, so nothing depends on hash order.
/// </para>
/// <para>
/// Partials: Battle.Join (setup), Battle.Actions (skills, casts, telegraphs, hits), Battle.Effects
/// (what a hit does), Battle.Rolls (5e rules), Battle.Auras, Battle.Life (damage, healing, downed,
/// threat, Focus, Soul-Link), Battle.Encounter (waves, supports, phases, endings), Battle.Movement,
/// Battle.Queries (for the HUD), and Battle.Brains (AI).
/// </para>
/// </remarks>
public sealed partial class Battle
{
    /// <summary>One rules tick, in ms.</summary>
    public const int TickMs = 20;

    /// <summary>One turn from the old turn-based rules, in ms. Used for aura ticks and death saves.</summary>
    public const int TurnMs = 3000;

    private readonly List<Fighter> _fighters = new();
    private readonly List<BattleEvent> _events = new();
    private readonly List<BattleCommand> _queue = new();
    private readonly List<Scheduled> _scheduled = new();
    private readonly Pcg32 _rng;
    private long _sequence;

    /// <summary>Sets up a fight. Everyone in the setups joins (later if they have a FromSeconds) at their arena positions.</summary>
    /// <param name="encounter">The fight.</param>
    /// <param name="setups">Who's in it: the party, guests and foes (EncounterRoster builds them).</param>
    /// <param name="rules">Difficulty, flags, leader, bag.</param>
    /// <param name="seed">The seed for every roll.</param>
    /// <param name="arena">The floor, or null for BattleArena.Default.</param>
    public Battle(EncounterDefinition encounter, IReadOnlyList<CombatantSetup> setups, BattleRules rules, ulong seed, BattleArena arena = null)
    {
        Encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
        Rules = rules ?? new BattleRules(Difficulty.Balanced);
        Arena = arena ?? BattleArena.Default();
        _rng = new Pcg32(seed);

        int partyPlace = 0;
        foreach (CombatantSetup setup in setups) Join(setup, ref partyPlace);
        Leader = Rules.LeaderId is null ? null : Find(Rules.LeaderId);
        SetUpEncounter();
        foreach (Fighter fighter in _fighters) StartProcs(fighter);
    }

    /// <summary>The encounter being fought.</summary>
    public EncounterDefinition Encounter { get; }

    /// <summary>The rules it's played with.</summary>
    public BattleRules Rules { get; }

    /// <summary>The floor.</summary>
    public BattleArena Arena { get; }

    /// <summary>Time since the fight started, in ms.</summary>
    public int NowMs { get; private set; }

    /// <summary>The current outcome.</summary>
    public FightOutcome Outcome { get; private set; }

    /// <summary>Everyone who is or was in the fight, in join order (which is also update order).</summary>
    public IReadOnlyList<Fighter> Fighters => _fighters;

    /// <summary>The player-controlled fighter, or null when the AI controls everyone.</summary>
    public Fighter Leader { get; }

    /// <summary>Advances the fight one tick and returns its events in order.</summary>
    public IReadOnlyList<BattleEvent> Step()
    {
        if (Outcome != FightOutcome.Ongoing)
        {
            var left = new List<BattleEvent>(_events);
            _events.Clear();
            return left;
        }

        NowMs += TickMs;
        ApplyCommands();
        RunEncounter();
        RunScheduled();
        foreach (Fighter fighter in _fighters) Tick(fighter);
        Separate();
        Think();
        Sweep();
        CheckOutcome();

        var happened = new List<BattleEvent>(_events);
        _events.Clear();
        return happened;
    }

    /// <summary>Queues a command for the start of the next tick.</summary>
    public void Command(BattleCommand command)
    {
        if (command is not null) _queue.Add(command);
    }

    /// <summary>A fighter by id, or null.</summary>
    public Fighter Find(string id)
    {
        if (id is null) return null;
        foreach (Fighter fighter in _fighters)
            if (fighter.Id == id) return fighter;
        return null;
    }

    /// <summary>Writes the party's HP back to their PartyMembers after the fight. On a win the fallen get up at 1 HP, then after-fight passives heal them.</summary>
    /// <remarks>Guests and summons are skipped. Call once when the fight is over (or after a concede, to keep the damage).</remarks>
    public void ApplyToParty()
    {
        foreach (Fighter fighter in _fighters)
        {
            if (fighter.Kind != FighterKind.Member || fighter.Member is null) continue;
            int hp = fighter.IsDown || fighter.IsDead ? (Outcome == FightOutcome.Won ? 1 : 0) : fighter.Hp;
            fighter.Member.Hp = Math.Clamp(hp, 0, fighter.Member.MaxHp);
        }
        if (Outcome != FightOutcome.Won) return;

        // After a win, passives that heal the party (Natural Recovery's tenth, Song of Rest's level).
        foreach (Fighter healer in _fighters)
        {
            if (healer.Kind != FighterKind.Member || healer.Member is null) continue;
            foreach (SkillDefinition passive in healer.PassiveSkills)
                foreach (Proc proc in passive.Procs)
                {
                    if (proc.Trigger != ProcTrigger.AfterFight) continue;
                    foreach (Effect effect in proc.Effects)
                    {
                        if (effect.Kind != EffectType.Heal) continue;
                        foreach (Fighter member in _fighters)
                        {
                            if (member.Kind != FighterKind.Member || member.Member is not PartyMember party) continue;
                            int amount = (int)Math.Round(party.MaxHp * effect.MaxHpShare) + effect.LevelTimes * healer.Level + effect.Flat;
                            party.Hp = Math.Clamp(party.Hp + amount, 0, party.MaxHp);
                        }
                    }
                }
        }
    }

    // Events.

    /// <summary>Adds an event to this tick.</summary>
    internal void Emit(BattleEvent happened) => _events.Add(happened with { AtMs = NowMs });

    /// <summary>Adds an event with an actor and target to this tick.</summary>
    internal void Emit(BattleEventKind kind, Fighter actor, Fighter target = null, string text = null, int amount = 0, string skill = null,
        HitFlags flags = HitFlags.None, DamageType type = default)
    {
        _events.Add(new BattleEvent
        {
            Kind = kind, AtMs = NowMs, ActorId = actor?.Id, TargetId = target?.Id, Text = text, Amount = amount, SkillId = skill, Flags = flags,
            DamageType = type, Position = (target ?? actor)?.Position ?? default,
        });
    }

    // Scheduling hits, arrivals and anything else for a later tick.

    /// <summary>Runs something at a time: the first tick on or after it, after that tick's commands and script, in scheduling order.</summary>
    /// <param name="atMs">When.</param>
    /// <param name="what">What to run.</param>
    internal void At(int atMs, Action what)
    {
        var item = new Scheduled(Math.Max(atMs, NowMs), _sequence++, what);
        int i = _scheduled.Count;
        while (i > 0 && Compare(_scheduled[i - 1], item) > 0) i--;
        _scheduled.Insert(i, item);
    }

    /// <summary>Runs everything due by now, by time then scheduling order. Anything it schedules for now runs too.</summary>
    private void RunScheduled()
    {
        while (_scheduled.Count > 0 && _scheduled[0].AtMs <= NowMs)
        {
            Scheduled next = _scheduled[0];
            _scheduled.RemoveAt(0);
            next.What();
            if (Outcome != FightOutcome.Ongoing) return;
        }
    }

    /// <summary>Sorts scheduled items by time, then by when they were scheduled.</summary>
    private static int Compare(Scheduled a, Scheduled b) => a.AtMs != b.AtMs ? a.AtMs.CompareTo(b.AtMs) : a.Sequence.CompareTo(b.Sequence);

    /// <summary>Something waiting to run.</summary>
    private readonly record struct Scheduled(int AtMs, long Sequence, Action What);

    // Outcome.

    /// <summary>Removes anything that ended this tick (gone auras).</summary>
    private void Sweep()
    {
        foreach (Fighter fighter in _fighters)
            fighter.AuraList.RemoveAll(aura => aura.Gone);
    }

    /// <summary>Sets a win or loss if reached: all foes beaten with no waves left (or a time limit survived, or an HP share reached), or the whole party down.</summary>
    private void CheckOutcome()
    {
        if (Outcome != FightOutcome.Ongoing) return;

        bool members = false, standing = false;
        foreach (Fighter fighter in _fighters)
        {
            if (fighter.Side != Side.Party || fighter.Kind != FighterKind.Member || !fighter.Present) continue;
            members = true;
            standing |= fighter.IsStanding;
        }
        if (!members)
        {
            foreach (Fighter fighter in _fighters)
                standing |= fighter.Side == Side.Party && fighter.IsStanding;
        }
        if (!standing)
        {
            Outcome = FightOutcome.Lost;
            Emit(BattleEventKind.FightLost, null, text: "The party has fallen.");
            return;
        }

        if (SurvivedLongEnough() || HealthShareReached() || AllFoesBeaten())
        {
            Outcome = FightOutcome.Won;
            foreach (Fighter fighter in _fighters)
            {
                if (fighter.Side != Side.Party || !(fighter.IsDown || fighter.IsDead) || fighter.Kind != FighterKind.Member) continue;
                fighter.IsDown = false;
                fighter.IsDead = false;
                fighter.Hp = 1;
            }
            Emit(BattleEventKind.FightWon, null, text: $"{Encounter.Name}: won.");
        }
    }

    /// <summary>True if every foe that's arrived is beaten and none are left to come.</summary>
    private bool AllFoesBeaten()
    {
        if (WavesLeft) return false;
        foreach (Fighter fighter in _fighters)
            if (fighter.Side == Side.Foes && fighter.IsStanding) return false;
        return true;
    }

    // One fighter's tick.

    /// <summary>Everything that happens to one fighter in a tick.</summary>
    private void Tick(Fighter f)
    {
        if (!f.Present || f.IsDead || f.HasLeft) return;

        TickAuras(f);
        if (f.IsDown)
        {
            TickDowned(f);
            return;
        }

        RecordHp(f);
        GainFocusOverTime(f);
        TickForm(f);
        TickVanish(f);
        TickSummon(f);
        if (!f.IsStanding) return;

        TickHelp(f);
        TickCast(f);
        TickSwing(f);
        TickOrder(f);
        TickAuto(f);
        Resettle(f);
        TickArmed(f);
        Walk(f);
        TickThreatHeld(f);
    }

    /// <summary>Records HP every second, for Rewind.</summary>
    private void RecordHp(Fighter f)
    {
        if (NowMs % 1000 != 0) return;
        int slot = NowMs / 1000 % f.HpHistory.Length;
        f.HpHistory[slot] = f.Hp;
    }

    /// <summary>HP some time ago (as close as the record has), or current HP if the record doesn't go back that far.</summary>
    internal int HpAgo(Fighter f, int ms)
    {
        int seconds = Math.Clamp(ms / 1000, 1, f.HpHistory.Length - 1);
        if (NowMs / 1000 < seconds) return f.Hp;
        return f.HpHistory[(NowMs / 1000 - seconds) % f.HpHistory.Length];
    }

    /// <summary>Counts time a fighter spends at the top of a foe's threat table, for the simulator's "threat held".</summary>
    private void TickThreatHeld(Fighter f)
    {
        if (f.Side != Side.Party) return;
        foreach (Fighter foe in _fighters)
        {
            if (foe.Side != Side.Foes || !foe.IsStanding || foe.Target != f) continue;
            f.ThreatHeldMs += TickMs;
            return;
        }
    }

    // Commands.

    /// <summary>Applies every queued command in order.</summary>
    private void ApplyCommands()
    {
        if (_queue.Count == 0) return;
        var commands = new List<BattleCommand>(_queue);
        _queue.Clear();
        foreach (BattleCommand command in commands) Apply(command);
    }

    /// <summary>Applies one command.</summary>
    private void Apply(BattleCommand command)
    {
        Fighter actor = Find(command.ActorId);
        if (actor is null || !actor.Present || actor.IsDead || actor.HasLeft) return;
        Fighter target = Find(command.TargetId);

        switch (command.Kind)
        {
            case CommandKind.Target:
                SetTarget(actor, target);
                break;
            case CommandKind.MoveTo:
                if (actor.IsDown) return;
                actor.Order = null;
                actor.Chase = false;
                CancelHelp(actor);
                if (actor.Action is { InMotion: false } casting && casting.Skill.Interruptible && !casting.Auto) Interrupt(actor, "moved");
                SetGoal(actor, Arena.Clamp(command.Point));
                break;
            case CommandKind.Use:
                Use(actor, command.SkillId, target);
                break;
            case CommandKind.Potion:
                DrinkPotion(actor);
                break;
            case CommandKind.SoulLink:
                SoulLinkStrike(actor, target ?? actor.Target);
                break;
            case CommandKind.AutoAttack:
                actor.AutoAttackOn = command.On && actor.Target is { } t && Hostile(actor, t);
                break;
            case CommandKind.Help:
                if (target is null || !target.IsDown || target.Side != actor.Side || actor.IsDown) return;
                actor.Order = new Order { Kind = CommandKind.Help, Target = target };
                break;
            case CommandKind.Stop:
                actor.Order = null;
                actor.Goal = null;
                actor.Chase = false;
                CancelHelp(actor);
                if (actor.Action is { InMotion: false } held && !held.Auto) Interrupt(actor, "stopped");
                break;
        }
    }

    /// <summary>Sets someone's target. A foe turns on the auto attack, an ally (for heals) leaves it alone, and null clears it and stops the auto attack.</summary>
    internal void SetTarget(Fighter actor, Fighter target)
    {
        if (target is not null && (!target.Present || target.IsDead || target.HasLeft)) return;
        actor.Target = target;
        actor.Chase = target is not null && Hostile(actor, target);
        if (target is null) actor.AutoAttackOn = false;
        else if (Hostile(actor, target)) actor.AutoAttackOn = true;
    }

    /// <summary>True if two fighters are on opposite sides.</summary>
    internal static bool Hostile(Fighter a, Fighter b) => a is not null && b is not null && a.Side != b.Side;
}
