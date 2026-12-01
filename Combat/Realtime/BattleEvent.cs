using System;
using System.Numerics;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Something that happened in a fight. The screen plays it as a cue (animation, number, sound,
/// ground marker) and the log prints it as a line.
/// </summary>
/// <remarks>
/// Contract §3. Every event is stamped with its tick (AtMs). A hit's Hit and Damaged events are
/// stamped with the tick it lands, so the number shows on the right frame. ActionStarted carries the
/// clip and when it lands (ImpactMs for the first hit, DurationMs for the clip length). Fields that
/// don't apply to a kind stay at their defaults.
/// </remarks>
public sealed record BattleEvent
{
    /// <summary>What happened.</summary>
    public BattleEventKind Kind { get; init; }

    /// <summary>When it happened, in ms since the fight started.</summary>
    public int AtMs { get; init; }

    /// <summary>Fighter id of who did it, or null.</summary>
    public string ActorId { get; init; }

    /// <summary>Fighter id of who it was done to, or null.</summary>
    public string TargetId { get; init; }

    /// <summary>The skill id, or null.</summary>
    public string SkillId { get; init; }

    /// <summary>The animation clip the actor plays, or null.</summary>
    public string Motion { get; init; }

    /// <summary>The number: damage, healing, Focus, a death save roll, a phase number.</summary>
    public int Amount { get; init; }

    /// <summary>What kind of hit it was.</summary>
    public HitFlags Flags { get; init; }

    /// <summary>The damage type, for colors and sounds.</summary>
    public DamageType DamageType { get; init; }

    /// <summary>A position: a marker's center, where someone moved, where a projectile launched.</summary>
    public Vector2 Position { get; init; }

    /// <summary>The area of a telegraph or blast, or null.</summary>
    public BattleArea Area { get; init; }

    /// <summary>Duration: a telegraph's wind-up, an aura's length, a clip's length.</summary>
    public int DurationMs { get; init; }

    /// <summary>Fight time a hit lands (ActionStarted) or a projectile arrives (ProjectileLaunched).</summary>
    public int ImpactMs { get; init; }

    /// <summary>The aura id, or null.</summary>
    public string AuraId { get; init; }

    /// <summary>The combat log line.</summary>
    public string Text { get; init; }

    /// <summary>A short, stable description for the determinism hash. Everything except the log line.</summary>
    public string Signature() => FormattableString.Invariant(
        $"{(int)Kind}|{AtMs}|{ActorId}|{TargetId}|{SkillId}|{Motion}|{Amount}|{(int)Flags}|{(int)DamageType}|{Position.X:F2},{Position.Y:F2}|{DurationMs}|{ImpactMs}|{AuraId}");
}

/// <summary>The kind of BattleEvent.</summary>
/// <remarks>From contract §3. Add new ones at the end.</remarks>
public enum BattleEventKind
{
    /// <summary>A fighter starts a move. Its clip starts (Motion) and ImpactMs says when the first hit lands.</summary>
    ActionStarted,

    /// <summary>A foe winds up a big move: its area (a ground marker) and time until it lands.</summary>
    Telegraph,

    /// <summary>A cast with a cast time starts. Its bar fills over DurationMs.</summary>
    CastStarted,

    /// <summary>A cast or telegraph was stopped before it finished.</summary>
    CastInterrupted,

    /// <summary>A projectile launches from Position and arrives at ImpactMs.</summary>
    ProjectileLaunched,

    /// <summary>An attack hits (Flags show if it's a crit).</summary>
    Hit,

    /// <summary>An attack misses outright.</summary>
    Missed,

    /// <summary>An attack misses because the target dodged.</summary>
    Dodged,

    /// <summary>An attack misses because the target blocked with a shield.</summary>
    Blocked,

    /// <summary>HP lost: Amount of DamageType.</summary>
    Damaged,

    /// <summary>HP gained.</summary>
    Healed,

    /// <summary>Damage taken by temporary HP instead.</summary>
    Absorbed,

    /// <summary>An aura is applied.</summary>
    AuraApplied,

    /// <summary>An aura is reapplied: its timer restarts or it gains a stack.</summary>
    AuraRefreshed,

    /// <summary>An aura is removed: expired, cleansed or used up.</summary>
    AuraRemoved,

    /// <summary>An aura ticks: damage or healing over time, or a save to end it.</summary>
    AuraTicked,

    /// <summary>Someone walked to Position.</summary>
    Moved,

    /// <summary>Someone was knocked back to Position.</summary>
    KnockedBack,

    /// <summary>Someone was pulled to Position.</summary>
    Pulled,

    /// <summary>Someone was knocked down (Prone).</summary>
    KnockedDown,

    /// <summary>Someone got back up.</summary>
    GotUp,

    /// <summary>A party member hit 0 HP and is on the ground.</summary>
    Downed,

    /// <summary>A Downed party member's death save. Amount is the roll; Flags.Save if it succeeded.</summary>
    DeathSave,

    /// <summary>A Downed party member is back up.</summary>
    Revived,

    /// <summary>A foe died, or a party member is out for the fight after three failed saves.</summary>
    Died,

    /// <summary>A guest at 0 HP, or a yielding foe, leaves the fight unhurt for the story.</summary>
    FellBack,

    /// <summary>Someone joins the fight: a wave, a summon, a guest.</summary>
    Joined,

    /// <summary>A support acts.</summary>
    SupportActed,

    /// <summary>A boss enters a new phase. Amount is its number, Text its name.</summary>
    PhaseChanged,

    /// <summary>Someone shouts Text.</summary>
    Bark,

    /// <summary>The Soul-Link gains a charge. Amount is the total charges.</summary>
    SoulLinkCharged,

    /// <summary>The duo's Soul-Link Strike.</summary>
    SoulLinkStrike,

    /// <summary>A foe switches target (the top of its threat table changed).</summary>
    ThreatTargetChanged,

    /// <summary>The fight is won.</summary>
    FightWon,

    /// <summary>The fight is lost (or conceded).</summary>
    FightLost,

    /// <summary>A skill was used: cooldown, GCD and Focus cost (Amount). The hotbar sweeps start here.</summary>
    SkillUsed,

    /// <summary>A reaction was armed (Riposte, Shield, Cover...) and waits DurationMs for its trigger.</summary>
    Armed,

    /// <summary>An armed reaction fired.</summary>
    ReactionFired,

    /// <summary>Focus gained or spent outside a skill cost. Amount is signed.</summary>
    FocusChanged,

    /// <summary>Someone was taunted and must attack ActorId for DurationMs.</summary>
    Taunted,

    /// <summary>A command couldn't be done. Text says why, for the hotbar's red flash.</summary>
    Denied,

    /// <summary>Someone took on a form (Wild Shape) or left it.</summary>
    Transformed,

    /// <summary>Someone starts helping a Downed ally up, a channel of DurationMs.</summary>
    HelpStarted,

    /// <summary>A potion was drunk.</summary>
    PotionDrunk,

    /// <summary>Someone vanished (a smoke bomb) for DurationMs.</summary>
    Vanished,

    /// <summary>Gold or a potion stolen from a foe (Pick Pocket). Amount and Text say what.</summary>
    Stole,
}

/// <summary>What kind of hit an event was.</summary>
[Flags]
public enum HitFlags
{
    /// <summary>Nothing special.</summary>
    None = 0,

    /// <summary>A crit: drawn gold and bigger.</summary>
    Crit = 1,

    /// <summary>Dodged.</summary>
    Dodge = 2,

    /// <summary>Blocked.</summary>
    Block = 4,

    /// <summary>Missed.</summary>
    Miss = 8,

    /// <summary>A save was made (half damage, or none).</summary>
    Save = 16,

    /// <summary>A damage or heal over time tick: drawn smaller and tinted.</summary>
    Tick = 32,

    /// <summary>It killed or downed them.</summary>
    Kill = 64,

    /// <summary>A big hit: an ultimate, a boss's heavy skill, or a crit over a quarter of their HP. Shakes the screen.</summary>
    Big = 128,

    /// <summary>An auto attack hit.</summary>
    Auto = 256,

    /// <summary>Area damage.</summary>
    Area = 512,
}

/// <summary>The state of a fight.</summary>
public enum FightOutcome
{
    /// <summary>Still going.</summary>
    Ongoing,

    /// <summary>Won.</summary>
    Won,

    /// <summary>Lost: the whole party is down.</summary>
    Lost,
}

/// <summary>A fighter's role in the fight.</summary>
public enum FighterKind
{
    /// <summary>A party member.</summary>
    Member,

    /// <summary>Fights on the party's side without being in the party.</summary>
    Guest,

    /// <summary>A foe.</summary>
    Foe,

    /// <summary>Called in by a skill (Whistle for the Watch, a boss's whelps).</summary>
    Summon,
}
