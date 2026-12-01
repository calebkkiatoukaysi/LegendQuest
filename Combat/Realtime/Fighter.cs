using System;
using System.Collections.Generic;
using System.Numerics;
using LegendQuest.Characters;
using LegendQuest.Rules;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Someone in a real-time fight: a party member, guest, foe or summon. Holds their position, HP,
/// Focus, auras, current action and timers.
/// </summary>
/// <remarks>
/// Battle changes it; the screen and AI only read it. HP is the fighter's own during the fight, and
/// Battle.ApplyToParty writes the party's back afterward. All times are fight time in ms
/// (Battle.NowMs) and all distances are world pixels.
/// </remarks>
public sealed class Fighter
{
    /// <summary>Max Focus.</summary>
    public const int MaxFocus = 100;

    internal readonly List<Aura> AuraList = new();
    internal readonly Dictionary<string, int> CooldownUntil = new(StringComparer.Ordinal);
    internal readonly List<SkillDefinition> BarSkills = new();
    internal readonly List<SkillDefinition> PassiveSkills = new();
    internal readonly List<Armed> ArmedList = new();
    internal readonly List<Rider> Riders = new();
    internal readonly List<ThreatEntry> ThreatTable = new();
    internal readonly HashSet<string> UsedOnFoe = new(StringComparer.Ordinal);
    internal readonly HashSet<string> ProcsSpent = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, int> ProcReadyAt = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, int> Pools = new(StringComparer.Ordinal);
    internal readonly int[] HpHistory = new int[16];
    internal readonly List<(Fighter Who, int AtMs)> RecentHits = new();
    internal readonly Dictionary<string, int> CooldownTotal = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, int> CooldownOverride = new(StringComparer.Ordinal);
    internal readonly HashSet<Fighter> HurtBy = new();
    internal readonly Dictionary<Aura, bool> SanctuarySaves = new();

    /// <summary>Creates a fighter. Battle fills in the rest.</summary>
    internal Fighter(string id, string name, Side side, FighterKind kind, int index)
    {
        Id = id;
        Name = name;
        Side = side;
        Kind = kind;
        Index = index;
    }

    // Identity.

    /// <summary>A party member's origin id, a foe's npc id, or a made-up one.</summary>
    public string Id { get; }

    /// <summary>Display name.</summary>
    public string Name { get; }

    /// <summary>Their side.</summary>
    public Side Side { get; }

    /// <summary>Their role in the fight.</summary>
    public FighterKind Kind { get; }

    /// <summary>Their index in Battle.Fighters, which is also the update order each tick.</summary>
    public int Index { get; }

    /// <summary>Their class, for a party member or companion guest. Null for a stat block.</summary>
    public ClassId? ClassId { get; internal set; }

    /// <summary>Their stat block id, for a foe, summon or stat block guest. Null for a party member.</summary>
    public string EnemyId => Enemy?.Id;

    /// <summary>Their party member, or null.</summary>
    public PartyMember Member { get; internal set; }

    /// <summary>Their stat block, or null.</summary>
    public EnemyDefinition Enemy { get; internal set; }

    /// <summary>Their level.</summary>
    public int Level { get; internal set; } = 1;

    /// <summary>Their class rank, 1 to 10 (10 for stat blocks, which have all their skills).</summary>
    public int Rank { get; internal set; } = ClassRanks.MaxRank;

    /// <summary>Their ability scores.</summary>
    public AbilityScores Scores { get; internal set; } = new();

    /// <summary>Their proficiency bonus.</summary>
    public int Proficiency { get; internal set; } = 2;

    // Position.

    /// <summary>Where their feet are, in world pixels.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Which way they face: +1 to the right, -1 to the left.</summary>
    public int Facing { get; internal set; } = 1;

    /// <summary>How far past their feet their body reaches, for reach and areas (a big foe's bulk).</summary>
    public float Size { get; internal set; }

    /// <summary>When they next look for a freer spot around their target if crowded (Battle.Resettle).</summary>
    internal int ResettleAtMs { get; set; }

    /// <summary>Where they're walking to, or null if standing still.</summary>
    public Vector2? Goal { get; internal set; }

    /// <summary>Their starting position, for foes pulled too far from home.</summary>
    public Vector2 Home { get; internal set; }

    // Health.

    /// <summary>Current HP.</summary>
    public int Hp { get; internal set; }

    /// <summary>Max HP.</summary>
    public int MaxHp { get; internal set; }

    /// <summary>Temporary HP: the total of all shield auras.</summary>
    public int TempHp
    {
        get
        {
            int total = 0;
            foreach (Aura aura in AuraList)
                if (!aura.Gone && aura.Definition.Shield) total += aura.Amount;
            return total;
        }
    }

    /// <summary>Their Focus, 0 to 100.</summary>
    public int Focus => FocusMilli / 1000;

    /// <summary>Focus in thousandths, so per-second regen can be paid per tick.</summary>
    internal int FocusMilli { get; set; }

    /// <summary>Auras on them, in the order applied.</summary>
    public IReadOnlyList<Aura> Auras => AuraList;

    /// <summary>True if at 0 and on the ground: a Downed party member (or knocked out in a brawl).</summary>
    public bool IsDown { get; internal set; }

    /// <summary>True if dead (a foe) or out for the fight (a party member who failed three death saves).</summary>
    public bool IsDead { get; internal set; }

    /// <summary>True if they left the fight alive: a guest who dropped out, a foe who yielded or was knocked out in a brawl, a summon that timed out.</summary>
    public bool HasLeft { get; internal set; }

    /// <summary>True if out of the fight for now: down, dead or gone.</summary>
    public bool IsOut => IsDown || IsDead || HasLeft || !Present;

    /// <summary>True if standing and in the fight.</summary>
    public bool IsStanding => !IsOut;

    /// <summary>True once they've arrived. False for a wave or guest that hasn't come yet.</summary>
    public bool Present { get; internal set; } = true;

    /// <summary>Successful death saves while Downed.</summary>
    public int DeathSuccesses { get; internal set; }

    /// <summary>Failed death saves while Downed.</summary>
    public int DeathFailures { get; internal set; }

    /// <summary>True if Downed and stable: no more death saves, but still down.</summary>
    public bool Stable { get; internal set; }

    /// <summary>Times Downed this fight.</summary>
    public int Downs { get; internal set; }

    // Current action.

    /// <summary>Who they're fighting (or healing), or null.</summary>
    public Fighter Target { get; internal set; }

    /// <summary>True if their auto attack is on.</summary>
    public bool AutoAttackOn { get; internal set; }

    /// <summary>Time until their next auto attack. 0 when it's ready and waiting for them to be free and in reach.</summary>
    public int SwingLeftMs { get; internal set; }

    /// <summary>Full auto attack interval after haste.</summary>
    public int SwingTotalMs { get; internal set; }

    /// <summary>What they're casting or winding up, for the cast bar and telegraph, or null.</summary>
    public CastView Casting => Action is { } a && (a.CastUntilMs > 0 || a.TelegraphUntilMs > 0) && !a.InMotion
        ? new CastView(a.Skill.Id, a.Skill.Name, a.CastStartMs, a.CastUntilMs > 0 ? a.CastUntilMs : a.TelegraphUntilMs, a.Skill.Interruptible, a.TelegraphUntilMs > 0)
        : null;

    /// <summary>The animation clip for their current move, or null.</summary>
    public string CurrentMotion { get; internal set; }

    /// <summary>Fight time CurrentMotion started.</summary>
    public int MotionStartMs { get; internal set; }

    /// <summary>How they fight, for auto attack clips and sounds.</summary>
    public WeaponKind WeaponKind { get; internal set; }

    /// <summary>Their current form (Wild Shape), or null.</summary>
    public FormDefinition Form { get; internal set; }

    /// <summary>Fight time their form ends.</summary>
    internal int FormUntilMs { get; set; }

    /// <summary>True if vanished (a smoke bomb). Nobody can target them.</summary>
    public bool Vanished => VanishUntilMs > 0;

    /// <summary>Fight time they come out of the smoke, or 0.</summary>
    internal int VanishUntilMs { get; set; }

    /// <summary>Current boss phase. 1 for the first (or for anyone without phases).</summary>
    public int Phase { get; internal set; } = 1;

    /// <summary>Fight time their GCD ends.</summary>
    public int GcdUntilMs { get; internal set; }

    /// <summary>Length of their last GCD, for the sweep.</summary>
    public int GcdTotalMs { get; internal set; }

    /// <summary>Fight time the bonus skill lockout ends.</summary>
    internal int BonusUntilMs { get; set; }

    /// <summary>Fight time the potion is ready again.</summary>
    public int PotionReadyMs { get; internal set; }

    /// <summary>The ally they're helping up, while channeling.</summary>
    public Fighter Helping { get; internal set; }

    /// <summary>Fight time the Help channel finishes.</summary>
    internal int HelpUntilMs { get; set; }

    /// <summary>The move in progress, from cast or wind-up to its last hit.</summary>
    internal ActionState Action { get; set; }

    /// <summary>An unfinished order: walk somewhere, use a skill once in reach, or help someone up.</summary>
    internal Order Order { get; set; }

    /// <summary>True if their next action skill starts no cooldown (Action Surge, Command).</summary>
    internal bool NextActionFree { get; set; }

    /// <summary>The concentration skill they're keeping up, or null.</summary>
    internal SkillDefinition Concentrating { get; set; }

    /// <summary>Auto attack swings so far, for the clip's 1, 2, 3.</summary>
    internal int Swings { get; set; }

    /// <summary>Last time damage forced a concentration save. At most one per turn.</summary>
    internal int LastConcentrationSaveMs { get; set; } = -100000;

    /// <summary>Last time anyone hit them, for foe resets.</summary>
    internal int LastHurtMs { get; set; }

    /// <summary>Last time the party hit them, for Sneak Attack.</summary>
    internal int LastHitByPartyMs { get; set; } = -100000;

    /// <summary>Last time a foe hit them.</summary>
    internal int LastHitByFoesMs { get; set; } = -100000;

    /// <summary>Last time their Sneak Attack landed, for its once every 3 s limit.</summary>
    internal int LastSneakMs { get; set; } = -100000;

    /// <summary>Fight time of the next death save.</summary>
    internal int NextDeathSaveMs { get; set; }

    /// <summary>Fight time their AI next thinks.</summary>
    internal int NextThinkMs { get; set; }

    /// <summary>A decision their AI made that it will act on after the reaction delay.</summary>
    internal BattleCommand Pending { get; set; }

    /// <summary>Fight time Pending is acted on.</summary>
    internal int PendingAtMs { get; set; }

    /// <summary>True if they follow their target to stay in reach. Set by targeting a foe, cleared by walking somewhere.</summary>
    internal bool Chase { get; set; }

    /// <summary>Next time their AI may step away from a melee foe, so ranged fighters don't spend the whole fight running.</summary>
    internal int KiteReadyMs { get; set; }

    /// <summary>True for a foe walking home to reset. It ignores everyone until it gets there.</summary>
    internal bool Resetting { get; set; }

    /// <summary>Fight time it started walking home to reset.</summary>
    internal int ResetFromMs { get; set; }

    /// <summary>Their bar from before a form, restored when it ends.</summary>
    internal List<SkillDefinition> SavedBar { get; set; }

    /// <summary>Fight time a summon leaves, or 0.</summary>
    internal int LeavesAtMs { get; set; }

    /// <summary>Who summoned this summon.</summary>
    internal Fighter Summoner { get; set; }

    /// <summary>Next time per-turn Focus bonuses tick (rank 7, Arcane Recovery).</summary>
    internal int NextTurnMs { get; set; } = 3000;

    /// <summary>Stat block skill ids that a phase can add to or remove from.</summary>
    internal List<string> FoeSkills { get; } = new();

    // Numbers worked out once when they join.

    /// <summary>AC with all gear (before auras).</summary>
    public int BaseAc { get; internal set; }

    /// <summary>AC from DEX, for dodges.</summary>
    internal int DexAc { get; set; }

    /// <summary>AC from their shield, for blocks.</summary>
    internal int ShieldAc { get; set; }

    /// <summary>Main attack: the weapon in hand, or a stat block's first attack.</summary>
    internal AttackProfile MainAttack { get; set; }

    /// <summary>A stat block's attacks in order (the Multiattack combo).</summary>
    internal IReadOnlyList<AttackProfile> Attacks { get; set; } = Array.Empty<AttackProfile>();

    /// <summary>The ability their spells and skills use.</summary>
    internal Ability CastingAbility { get; set; } = Ability.Strength;

    /// <summary>Spell attack bonus before proficiency.</summary>
    internal int SpellAttackExtra { get; set; }

    /// <summary>Auto attack interval before haste.</summary>
    internal int BaseSwingMs { get; set; } = WeaponKinds.SwingMs;

    /// <summary>Their Focus model.</summary>
    public FocusModel FocusModel { get; internal set; }

    /// <summary>Threat multiplier in percent.</summary>
    internal int ThreatPct { get; set; } = 100;

    /// <summary>Walk speed in world pixels per second, before auras.</summary>
    internal float WalkSpeed { get; set; } = 72f;

    /// <summary>True if they fight at range. Archers and casters keep their distance.</summary>
    public bool Ranged { get; internal set; }

    /// <summary>True if the AI treats them as a healer.</summary>
    internal bool Healer { get; set; }

    /// <summary>True if the AI treats them as a defender: they taunt and stand in front.</summary>
    internal bool Defender { get; set; }

    // Stats for the simulator.

    /// <summary>Damage they've dealt this fight.</summary>
    public int DamageDone { get; internal set; }

    /// <summary>Healing done this fight (to others and themselves, actual amount).</summary>
    public int HealingDone { get; internal set; }

    /// <summary>Damage they've taken this fight.</summary>
    public int DamageTaken { get; internal set; }

    /// <summary>Time spent at the top of a foe's threat table, in ms.</summary>
    public int ThreatHeldMs { get; internal set; }

    /// <summary>Every skill used this fight, by id, with counts.</summary>
    public Dictionary<string, int> Uses { get; } = new(StringComparer.Ordinal);

    /// <summary>Bar skills in order: auto first, then skills and ultimate they have the rank for (or a form's).</summary>
    public IReadOnlyList<SkillDefinition> Skills => BarSkills;

    /// <summary>Passives they have the rank for.</summary>
    public IReadOnlyList<SkillDefinition> Passives => PassiveSkills;

    /// <summary>Their auto attack.</summary>
    public SkillDefinition Auto { get; internal set; }

    /// <summary>Share of HP left, 0 to 1.</summary>
    public double HpShare => MaxHp <= 0 ? 0 : Hp / (double)MaxHp;

    /// <inheritdoc/>
    public override string ToString() => $"{Name} ({Id})";
}

/// <summary>What a fighter is casting or winding up, for the cast bar and ground marker.</summary>
/// <param name="SkillId">The skill.</param>
/// <param name="Name">Its name, for the bar.</param>
/// <param name="StartMs">When it started.</param>
/// <param name="ImpactMs">When the cast or wind-up finishes and the move starts.</param>
/// <param name="Interruptible">True if it can be interrupted.</param>
/// <param name="Telegraph">True for a foe telegraph instead of a cast.</param>
public sealed record CastView(string SkillId, string Name, int StartMs, int ImpactMs, bool Interruptible, bool Telegraph);

/// <summary>One entry in a foe's threat table.</summary>
public sealed class ThreatEntry
{
    /// <summary>Adds someone to the table.</summary>
    internal ThreatEntry(Fighter who) => Who = who;

    /// <summary>The fighter.</summary>
    public Fighter Who { get; }

    /// <summary>Threat they've built on this foe.</summary>
    public double Value { get; internal set; }
}

/// <summary>A move in progress, from cast or wind-up to its last hit.</summary>
internal sealed class ActionState
{
    public SkillDefinition Skill;
    public Fighter Target;
    public Vector2 Aim;
    public BattleArea Area;
    public bool Auto;
    public bool SoulLink;
    public int CastStartMs;
    public int CastUntilMs;
    public int TelegraphUntilMs;
    public bool InMotion;
    public string Motion;
    public int MotionStartMs;
    public List<int> BlowsAt = new();
    public int NextBlow;
    public int Strikes;
    public bool Partner;
    public bool Echo;
}

/// <summary>An armed reaction waiting for its trigger.</summary>
internal sealed class Armed
{
    public SkillDefinition Skill;
    public Fighter Over;
    public int UntilMs;
}

/// <summary>Effects waiting to ride on a fighter's next hit.</summary>
internal sealed class Rider
{
    public SkillDefinition Skill;
    public IReadOnlyList<Effect> Effects;
    public int UntilMs;
}

/// <summary>An order a fighter has been given.</summary>
internal sealed class Order
{
    public CommandKind Kind;
    public SkillDefinition Skill;
    public Fighter Target;
    public Vector2 Point;
}
