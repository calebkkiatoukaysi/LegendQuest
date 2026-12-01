using System;
using System.Collections.Generic;
using LegendQuest.Rules;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// One skill as data: a class's auto attack, skill, ultimate, reaction or passive, or a foe's move.
/// Holds its cost, cooldown, reach, targets, and its Effects in order.
/// </summary>
/// <remarks>
/// Every skill in 10-classes.md is one of these in SkillCatalog, with id `&lt;class code&gt;-&lt;kebab name&gt;`.
/// So is every foe telegraph. Skills are data, never code, so a new class is just new rows. Times are
/// in ms. Turns from the class tables convert per 11-combat.md §4.2: CD 1-4 become SkillCatalog's
/// Cd1-Cd4, "once a fight" is a 45 s cooldown that's ready at the start, and a turn is 3 s. Its clip
/// is Motion if set; otherwise auto-&lt;kind&gt;-n for a weapon auto and skill-&lt;id&gt; for anything
/// else (contract §2.3). Hits land on that clip's hit or release events (MotionTimings).
/// </remarks>
public sealed record SkillDefinition
{
    /// <summary>`&lt;class code&gt;-&lt;kebab name&gt;` for a class skill, `foe-&lt;name&gt;` for a foe move.</summary>
    public required string Id { get; init; }

    /// <summary>Name shown on the bar and in the log.</summary>
    public required string Name { get; init; }

    /// <summary>The class whose kit it's in, or null for a foe or form move.</summary>
    public ClassId? Class { get; init; }

    /// <summary>Class rank it unlocks at: 1 for auto and skill 1, 2 and 3 for the next skills, 4 and 10 for passives, 5 for the ultimate.</summary>
    public int Rank { get; init; } = 1;

    /// <summary>The skill type: auto attack, action (on the GCD), bonus (off it), armed reaction, or passive.</summary>
    public SkillKind Kind { get; init; } = SkillKind.Action;

    /// <summary>Focus cost.</summary>
    public int Focus { get; init; }

    /// <summary>Extra HP cost (the Hemomancer's). Never takes the user below 1.</summary>
    public int HpCost { get; init; }

    /// <summary>Its own cooldown before haste, or 0 for GCD only.</summary>
    public int CooldownMs { get; init; }

    /// <summary>True for the class ultimate: once a fight in the tables, so a 45 s cooldown ready at the start, with a short visible wind-up.</summary>
    public bool Ultimate { get; init; }

    /// <summary>Cast time before the clip, shown on a cast bar. The caster is rooted. 0 for most skills.</summary>
    public int CastMs { get; init; }

    /// <summary>Visible wind-up before the clip for foe moves (or ultimates): the telegraph with its ground marker. The area is fixed after it.</summary>
    public int TelegraphMs { get; init; }

    /// <summary>True if a cast or telegraph can be stopped by a Stun, knockdown, moving, Counterspell, an interrupt, or failing the CON save from a hit.</summary>
    public bool Interruptible { get; init; } = true;

    /// <summary>Reach: the weapon's, melee 30, reach 42, short 100, long 220, the room, or self only.</summary>
    public SkillRange Range { get; init; } = SkillRange.Weapon;

    /// <summary>Who it targets: a foe, an ally (including the user), the user, or nobody (an area around the user, or the room).</summary>
    public SkillTarget Target { get; init; } = SkillTarget.Foe;

    /// <summary>Who else it hits, using 11-combat.md §4.3's shapes.</summary>
    public AreaShape Area { get; init; } = AreaShape.Single;

    /// <summary>Area size in world pixels for shapes that use one (a Ring's radius). 0 for the shape's default.</summary>
    public float AreaPx { get; init; }

    /// <summary>A count: N random foes, N allies, darts spread, chain links.</summary>
    public int Count { get; init; }

    /// <summary>What it does, in order.</summary>
    public IReadOnlyList<Effect> Effects { get; init; } = Array.Empty<Effect>();

    /// <summary>How many separate hits it lands, each on a hit or release event of its clip (three darts, two beams). Each hit applies every effect not marked Once.</summary>
    public int Strikes { get; init; } = 1;

    /// <summary>True if it gets one more hit at level 5 and another at 9 (Eldritch Blast's beams).</summary>
    public bool StrikesByLevel { get; init; }

    /// <summary>True if it's a hit with the weapon in hand: uses the weapon's attack and reach, and as an auto plays the weapon's swing.</summary>
    public bool Weapon { get; init; }

    /// <summary>For a projectile, the damage school it flies as (speed and color). Null for a hit that lands where it's struck.</summary>
    public DamageType? Projectile { get; init; }

    /// <summary>Its clip, if not the default (auto-&lt;kind&gt;-n for a weapon auto, skill-&lt;id&gt; for the rest).</summary>
    public string Motion { get; init; }

    /// <summary>For an armed reaction, what triggers it.</summary>
    public ReactionTrigger Trigger { get; init; }

    /// <summary>For an armed reaction, how long it waits for its trigger.</summary>
    public int ArmMs { get; init; } = 4000;

    /// <summary>True if it can only be used once per foe (Pick Pocket).</summary>
    public bool OncePerFoe { get; init; }

    /// <summary>True if its auras need concentration: one at a time, and a hit can break them.</summary>
    public bool Concentration { get; init; }

    /// <summary>For a passive, stat mods that are always on while the class has the rank.</summary>
    public IReadOnlyList<StatMod> Mods { get; init; } = Array.Empty<StatMod>();

    /// <summary>For a passive, what it does when something happens.</summary>
    public IReadOnlyList<Proc> Procs { get; init; } = Array.Empty<Proc>();

    /// <summary>For a passive, mods it gives allies near the user (Aura of Protection's CHA to saves).</summary>
    public IReadOnlyList<StatMod> AllyMods { get; init; } = Array.Empty<StatMod>();

    /// <summary>How close an ally must be for AllyMods, in world pixels. 0 for the whole room.</summary>
    public float AllyRadius { get; init; }

    /// <summary>For a foe move, its save DC (the stat block's, before difficulty), or 0 to use the user's own.</summary>
    public int Dc { get; init; }

    /// <summary>For a foe move, its attack bonus (the stat block's, before difficulty), or 0 to use the main attack's.</summary>
    public int AttackBonus { get; init; }

    /// <summary>What the AI scores the skill by.</summary>
    public AiUse Ai { get; init; } = AiUse.Damage;

    /// <summary>Extra value to the AI in damage points, for what a buff, control effect or taunt is worth.</summary>
    public double AiValue { get; init; }

    /// <summary>Minimum targets in its area before the AI uses it (an area skill on one foe is a waste).</summary>
    public int AiMinTargets { get; init; } = 1;

    /// <summary>Tooltip text.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>True if it's on the GCD. Only action skills are.</summary>
    public bool OnGcd => Kind == SkillKind.Action;

    /// <summary>True if it's used actively (not a passive).</summary>
    public bool Active => Kind != SkillKind.Passive;

    /// <summary>How many hits it lands at a given level.</summary>
    public int StrikesAt(int level) => StrikesByLevel ? Strikes + (level >= 5 ? 1 : 0) + (level >= 9 ? 1 : 0) : Strikes;

    /// <summary>The clip for a fighter with a weapon kind on their nth swing.</summary>
    /// <param name="weapon">Their weapon kind.</param>
    /// <param name="swing">Swings so far, for the auto's 1, 2, 3.</param>
    public string MotionFor(WeaponKind weapon, int swing)
    {
        if (Motion is not null) return Motion;
        if (Weapon && Kind == SkillKind.Auto) return WeaponKinds.AutoClip(weapon, swing);
        return "skill-" + Id;
    }

    /// <summary>The skill's default clip, for --validate and the contract's list. Null for weapon autos and passives, which have no clip of their own.</summary>
    public string OwnMotion => !Active ? null : Motion ?? (Weapon && Kind == SkillKind.Auto ? null : "skill-" + Id);

    /// <summary>The kind of move, for the clip's fallback timing.</summary>
    public MotionKind MotionKind => Kind == SkillKind.Auto ? MotionKind.Auto
        : Ultimate ? MotionKind.Ultimate
        : Projectile is not null || Range is SkillRange.Long or SkillRange.Room && !Weapon ? MotionKind.Release
        : MotionKind.Melee;
}

/// <summary>One thing a skill does, to whoever On says.</summary>
/// <remarks>
/// One record for every kind, with only the fields that kind uses set. A skill's effects apply in
/// order on each hit to that hit's targets. A later effect can require the earlier one to have
/// landed (IfLanded), like Vicious Mockery's disadvantage or Thunderwave's push only on a failed save.
/// </remarks>
public sealed record Effect
{
    /// <summary>The effect type.</summary>
    public EffectType Kind { get; init; }

    /// <summary>Who it applies to.</summary>
    public EffectOn On { get; init; } = EffectOn.Targets;

    /// <summary>True if it only applies on the first hit of a multi-hit skill.</summary>
    public bool Once { get; init; }

    /// <summary>True if it only applies to targets the previous effect landed on (hit, or failed save).</summary>
    public bool IfLanded { get; init; }

    // Amounts: damage, healing, temporary HP.

    /// <summary>The dice.</summary>
    public DiceExpression Dice { get; init; }

    /// <summary>True if the dice scale up at levels 5 and 9 (the tables' ⁺).</summary>
    public bool Plus { get; init; }

    /// <summary>True to use the weapon's dice with all its bonuses (ability, magic, gauntlets), rolled WeaponTimes times.</summary>
    public bool Weapon { get; init; }

    /// <summary>How many times the weapon dice are rolled (Last Harvest's three).</summary>
    public int WeaponTimes { get; init; } = 1;

    /// <summary>An ability whose modifier is added.</summary>
    public Ability? AddAbility { get; init; }

    /// <summary>True to add the user's casting ability modifier (or the better of STR and DEX for non-casters).</summary>
    public bool AddCasting { get; init; }

    /// <summary>Adds user level times this (1 for "+ level", 3 for Wild Shape's 3 × level).</summary>
    public int LevelTimes { get; init; }

    /// <summary>A flat amount added.</summary>
    public int Flat { get; init; }

    /// <summary>The damage type, or null for the weapon's.</summary>
    public DamageType? Type { get; init; }

    /// <summary>How it reaches the target: an attack roll (weapon's for weapon hits, spell attack otherwise), a saving throw, or a sure hit.</summary>
    public Delivery Delivery { get; init; } = Delivery.Sure;

    /// <summary>The saving throw, for Delivery.Save or a condition's.</summary>
    public Ability? Save { get; init; }

    /// <summary>True if a made save halves it. Otherwise a made save negates it.</summary>
    public bool Half { get; init; }

    /// <summary>True if Sneak Attack can add to it when its conditions are met.</summary>
    public bool Sneak { get; init; }

    /// <summary>True if Sneak Attack always adds to it (Shadow Dance).</summary>
    public bool ForceSneak { get; init; }

    /// <summary>True if undead and fiends save against it with disadvantage (Dawnlight).</summary>
    public bool UndeadDisadvantage { get; init; }

    /// <summary>For Heal: heals from a pool of this many HP per level per fight (Lay on Hands), up to what the target is missing.</summary>
    public int PoolPerLevel { get; init; }

    /// <summary>True if a crit does an extra half on top of 5e's doubled dice.</summary>
    public bool CritsHarder { get; init; }

    /// <summary>True if it ignores resistance (Spire Lance).</summary>
    public bool IgnoreResistance { get; init; }

    /// <summary>Share of damage dealt that heals the user (Drain all, Last Harvest half).</summary>
    public double Lifesteal { get; init; }

    /// <summary>Share of damage dealt that heals each ally (Crimson Tide's quarter).</summary>
    public double PartyHealShare { get; init; }

    /// <summary>True if a Marked target takes it twice (Rain of Arrows).</summary>
    public bool TwiceIfMarked { get; init; }

    /// <summary>Share of damage for targets after the first (Chain Lightning's half), or 1.</summary>
    public double OthersShare { get; init; } = 1.0;

    /// <summary>Extra dice against undead and fiends (Divine Smite's 1d8), who also save with disadvantage.</summary>
    public DiceExpression VsUndead { get; init; }

    // Other kinds.

    /// <summary>The aura it applies (Aura, Taunt).</summary>
    public AuraDefinition Aura { get; init; }

    /// <summary>Distance in world pixels, for a knockback or dash.</summary>
    public float Distance { get; init; }

    /// <summary>Conditions it removes (Cleanse). Empty removes every harmful aura.</summary>
    public IReadOnlyList<ConditionId> Cleanses { get; init; } = Array.Empty<ConditionId>();

    /// <summary>EnemyCatalog id of the summon (Summon), or SkillCatalog form id (Transform).</summary>
    public string Id { get; init; }

    /// <summary>How long a summon, form or rider lasts. 0 for the rest of the fight.</summary>
    public int DurationMs { get; init; }

    /// <summary>Effects a rider adds to the user's next hit (Divine Smite, Poisoned Edge).</summary>
    public IReadOnlyList<Effect> Rider { get; init; } = Array.Empty<Effect>();

    /// <summary>A number for kinds that need one: Focus gained, gold share in percent, how many to summon.</summary>
    public int Amount { get; init; }

    /// <summary>For Heal: a share of max HP instead of dice (Nobody Left Behind's quarter).</summary>
    public double MaxHpShare { get; init; }

    /// <summary>For Heal: only gets the Downed up and doesn't heal anyone standing.</summary>
    public bool DownedOnly { get; init; }

    // Targeting conditions (used by the advanced class kits).

    /// <summary>True if it only applies to targets the previous effect didn't land on (a made save), like Bleed the Clock's Slowed for those who resist the freeze.</summary>
    public bool IfSaved { get; init; }

    /// <summary>For Heal: only heals those standing (Rally's heal, separate from it getting up the Downed).</summary>
    public bool StandingOnly { get; init; }

    /// <summary>True if it only lands on a target an ally hit in the last 3 s ("a foe already hit this round", like Cudgel Blow's knockdown).</summary>
    public bool IfHitByAlly { get; init; }

    /// <summary>True if it only lands on undead and fiends (Sunburst's blinding, Gilded Dawn's scorch).</summary>
    public bool UndeadOnly { get; init; }

    /// <summary>True if it skips the user in an area that would include them (Hold protects the rest of the party, not the Bulwark).</summary>
    public bool NotSelf { get; init; }

    /// <summary>Only hits targets within this many world pixels of the user (feet to feet, plus sizes). 0 for anywhere. Used for Grapeshot's front row and Force Bolt's push on a melee foe.</summary>
    public float WithinPx { get; init; }

    /// <summary>Where it works: anywhere, outdoors only, or indoors only (Broadside and its Grapeshot), by BattleRules.Outdoors.</summary>
    public Place Place { get; init; }

    /// <summary>For Strike: every other ally standing in reach of the target strikes it instead of the user (My Father's Sword).</summary>
    public bool ByAllies { get; init; }
}

/// <summary>Where an effect works (Effect.Place).</summary>
public enum Place
{
    /// <summary>Any fight.</summary>
    Anywhere,

    /// <summary>Outdoor fights only.</summary>
    Outdoors,

    /// <summary>Indoor fights only.</summary>
    Indoors,
}

/// <summary>Anything that stays on someone for a while: a buff, debuff, condition, damage or healing over time, or a shield.</summary>
/// <remarks>
/// 11-combat.md §4.4. The same aura from the same source refreshes. With Stacks it also adds a stack
/// (up to MaxStacks). From a different source it's a separate aura. Ticking auras tick every TickMs:
/// damage or healing (no crits, dodges or blocks, and counts as a hit for Focus models that count
/// ticks), or a save to end it.
/// </remarks>
public sealed record AuraDefinition
{
    /// <summary>Its id, for the icon and the refresh rule.</summary>
    public required string Id { get; init; }

    /// <summary>Name shown on the frame.</summary>
    public required string Name { get; init; }

    /// <summary>True if it helps the bearer (a buff).</summary>
    public bool Beneficial { get; init; }

    /// <summary>Duration. 0 means it lasts until removed (used up, cleansed, or the fight ends).</summary>
    public int DurationMs { get; init; }

    /// <summary>The 5e condition it applies, with that condition's rules (Restrained, Stunned, Prone, Poisoned...), or null.</summary>
    public ConditionId? Condition { get; init; }

    /// <summary>Stat mods while it's on, per stack.</summary>
    public IReadOnlyList<StatMod> Mods { get; init; } = Array.Empty<StatMod>();

    /// <summary>True if reapplying adds a stack.</summary>
    public bool Stacks { get; init; }

    /// <summary>Max stacks.</summary>
    public int MaxStacks { get; init; } = 5;

    /// <summary>Tick interval.</summary>
    public int TickMs { get; init; } = 3000;

    /// <summary>Damage per tick (or healing, with TickHeals), per stack. None for no tick.</summary>
    public DiceExpression TickDice { get; init; }

    /// <summary>True if the tick dice scale up at levels 5 and 9.</summary>
    public bool TickPlus { get; init; }

    /// <summary>The tick's damage type.</summary>
    public DamageType TickType { get; init; }

    /// <summary>True if the tick heals instead of hurts.</summary>
    public bool TickHeals { get; init; }

    /// <summary>A save rolled each tick to end it (Restrained's STR save) against the source's DC, or null.</summary>
    public Ability? SaveEnds { get; init; }

    /// <summary>What uses it up: the bearer's next attack roll or save, the next attack on them, or their next hit.</summary>
    public AuraUse UsedBy { get; init; }

    /// <summary>Uses before it's gone (Mirror Image's three images), for UsedBy. 1 otherwise.</summary>
    public int Charges { get; init; } = 1;

    /// <summary>True for a temporary HP shield. Its Amount absorbs hits first.</summary>
    public bool Shield { get; init; }

    /// <summary>True if cleansing can't remove it (Thirty Summers' healing over time).</summary>
    public bool Uncleansable { get; init; }

    /// <summary>For a decoy (UsedBy AttackTaken, no condition): percent chance an attack on the bearer hits a decoy and misses, using a charge (Mirror Image 50, Rooftops 100). 0 if not a decoy.</summary>
    public int Decoy { get; init; }

    /// <summary>True if it counts as Marked for skills that care (Hunter's Mark's +1d6, Rain of Arrows' double) without the Marked condition's advantage.</summary>
    public bool CountsAsMarked { get; init; }
}

/// <summary>One stat change from a passive or aura.</summary>
/// <param name="Stat">The stat it changes.</param>
/// <param name="Amount">How much (points, or percent for the Pct stats, Haste and Crit).</param>
/// <param name="Dice">Dice it adds, for the dice stats.</param>
/// <param name="Type">The damage type it applies to (what's resisted, the extra dice's type), or null for all.</param>
/// <param name="Condition">The condition it applies to, for Immune.</param>
/// <param name="When">When it applies.</param>
/// <param name="Of">An ability whose modifier (the source's) is added to Amount, like Aura of Protection's CHA.</param>
public readonly record struct StatMod(Stat Stat, int Amount = 0, DiceExpression Dice = default, DamageType? Type = null, ConditionId? Condition = null,
    When When = When.Always, Ability? Of = null);

/// <summary>What a passive does when something happens.</summary>
/// <param name="Trigger">What triggers it.</param>
/// <param name="Effects">What it does: on the hit's target for OnHit, otherwise on the user.</param>
/// <param name="CooldownMs">Time before it can trigger again (Empowered's once a turn is 3 s).</param>
/// <param name="OncePerFight">True if it only triggers once a fight.</param>
/// <param name="When">When it applies.</param>
/// <param name="ChancePct">Percent chance it triggers (Echo Strike's one in five).</param>
public sealed record Proc(ProcTrigger Trigger, IReadOnlyList<Effect> Effects, int CooldownMs = 0, bool OncePerFight = false, When When = When.Always,
    int ChancePct = 100);

/// <summary>A form a skill turns someone into for a while (Wild Shape), with its own bar.</summary>
/// <param name="Id">The form's id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Auto">Skill id of its auto attack.</param>
/// <param name="Skills">Skill ids in bar order after the auto.</param>
/// <param name="Weapon">How it fights, for auto attack clips.</param>
/// <param name="SwingMs">Its swing time.</param>
public sealed record FormDefinition(string Id, string Name, string Auto, IReadOnlyList<string> Skills, WeaponKind Weapon, int SwingMs);

/// <summary>The type of a skill.</summary>
public enum SkillKind
{
    /// <summary>The auto attack, on its own swing timer.</summary>
    Auto,

    /// <summary>An action (A): on the GCD.</summary>
    Action,

    /// <summary>A bonus action (B): off the GCD, with a short lockout shared by all bonus skills.</summary>
    Bonus,

    /// <summary>A reaction (R): press to arm, and it fires on its trigger.</summary>
    Reaction,

    /// <summary>A passive (P): always on.</summary>
    Passive,
}

/// <summary>How far a skill reaches (11-combat.md §2.2).</summary>
public enum SkillRange
{
    /// <summary>The weapon's reach: melee, reach, or long for a ranged weapon.</summary>
    Weapon,

    /// <summary>30 px between feet.</summary>
    Melee,

    /// <summary>42 px: spears, whips.</summary>
    Reach,

    /// <summary>100 px: thrown weapons, short spells.</summary>
    Short,

    /// <summary>220 px: bows, most spells.</summary>
    Long,

    /// <summary>Anywhere in the room.</summary>
    Room,

    /// <summary>The user only.</summary>
    Self,
}

/// <summary>Who a skill targets.</summary>
public enum SkillTarget
{
    /// <summary>A foe.</summary>
    Foe,

    /// <summary>An ally, the user included.</summary>
    Ally,

    /// <summary>The user.</summary>
    Self,

    /// <summary>Nobody in particular: an area around the user, or the room.</summary>
    None,
}

/// <summary>Who else a skill hits (11-combat.md §4.3).</summary>
public enum AreaShape
{
    /// <summary>The target alone.</summary>
    Single,

    /// <summary>Everyone on the target's side within AreaPx of the target.</summary>
    Ring,

    /// <summary>The target and every foe within 36 px of it.</summary>
    Neighbours,

    /// <summary>Every foe within 48 px of the target (a row).</summary>
    Row,

    /// <summary>Every foe within 60 px in front of the user (the front row of foes).</summary>
    Front,

    /// <summary>A line from the user through the target, 24 px wide, to the skill's range (a column).</summary>
    Line,

    /// <summary>Every foe in the fight.</summary>
    AllFoes,

    /// <summary>Every ally in the fight.</summary>
    AllAllies,

    /// <summary>Count random picks among engaged foes, one per hit. Picks can repeat.</summary>
    RandomFoes,

    /// <summary>The target and up to Count - 1 nearest other foes, one hit each in turn (the darts).</summary>
    Spread,

    /// <summary>Allies within 60 px of the user (your row).</summary>
    AlliesNear,

    /// <summary>Allies further from the foes than the user (your back row).</summary>
    AlliesBehind,

    /// <summary>The target and the Count - 1 allies nearest them.</summary>
    Allies,

    /// <summary>The target, then Count more foes, each the nearest to the last.</summary>
    Chain,
}

/// <summary>How a damage effect reaches its target.</summary>
public enum Delivery
{
    /// <summary>It can't miss.</summary>
    Sure,

    /// <summary>An attack roll against AC: the weapon's for a weapon blow, a spell attack otherwise.</summary>
    Attack,

    /// <summary>A saving throw against the user's DC.</summary>
    Save,
}

/// <summary>The effect type.</summary>
/// <remarks>Add new ones at the end. Each needs a case in Battle.Apply.</remarks>
public enum EffectType
{
    /// <summary>Deals damage.</summary>
    Damage,

    /// <summary>Heals, and gets a Downed ally up.</summary>
    Heal,

    /// <summary>Temporary HP, as a shield aura.</summary>
    TempHp,

    /// <summary>Applies an aura.</summary>
    Aura,

    /// <summary>Removes conditions.</summary>
    Cleanse,

    /// <summary>Knocks them Distance away from the user.</summary>
    Knockback,

    /// <summary>Pulls them to the user's melee reach.</summary>
    Pull,

    /// <summary>The user dashes Distance away from the nearest foe (or toward the target, with a negative Distance).</summary>
    Dash,

    /// <summary>The user steps to just behind the target.</summary>
    Teleport,

    /// <summary>The user swaps places with the ally furthest back.</summary>
    Swap,

    /// <summary>Taunts them: they must attack the user (the Taunted aura, plus top threat).</summary>
    Taunt,

    /// <summary>Summons Amount (at least one) of a stat block (Id) on the user's side.</summary>
    Summon,

    /// <summary>Turns the user into a form (Id) for DurationMs.</summary>
    Transform,

    /// <summary>Arms the skill's reaction.</summary>
    Arm,

    /// <summary>Adds Rider's effects to the user's next hit.</summary>
    Rider,

    /// <summary>Gives Amount Focus.</summary>
    Focus,

    /// <summary>Another action: resets the GCD, and the next action skill starts no cooldown.</summary>
    Reset,

    /// <summary>Takes Amount percent of the target's loot as gold (shown on the result panel).</summary>
    Gold,

    /// <summary>Restores HP to what it was DurationMs ago, if that's higher.</summary>
    Rewind,

    /// <summary>Removes beneficial auras from foes (Reveal ending Mirror Images and invisibility).</summary>
    Dispel,

    /// <summary>Interrupts their cast or telegraph.</summary>
    Interrupt,

    /// <summary>A free weapon hit on the target (Riposte's Strike, Crownsworn's Strike from every ally).</summary>
    Strike,

    /// <summary>Rerolls a failed save (a passive's proc).</summary>
    Reroll,

    /// <summary>Drops to 1 HP instead of 0 (a passive's proc).</summary>
    StayUp,

    /// <summary>The user charges along the skill's line to its end (the Uprooting Charge).</summary>
    Charge,

    /// <summary>The user vanishes for DurationMs, then steps out behind their target (Smoke Bomb).</summary>
    Vanish,

    /// <summary>In a brawl or nonlethal fight, removes a foe at or under MaxHpShare of its HP from the fight (Arrest).</summary>
    TakeOut,

    /// <summary>Throws the best throwable in the bag (Alchemist's Fire) at double strength and uses it up. With nothing in the bag, throws whatever's at hand: Dice of Type, doubled (Throw Anything).</summary>
    Throw,

    /// <summary>One of Rider's effects at random, on whoever On says (Rummage's random potion).</summary>
    OneOf,

    /// <summary>Their auto attack fires as soon as it can: the swing timer ends now (the head start of Count the Ground and No Procedure).</summary>
    Ready,

    /// <summary>A passive proc on skill use: the skill repeats at half strength right after (Echo Strike).</summary>
    Echo,
}

/// <summary>Who an effect applies to.</summary>
public enum EffectOn
{
    /// <summary>The hit's targets: the skill's area where it landed.</summary>
    Targets,

    /// <summary>The user.</summary>
    Self,

    /// <summary>The skill's main target, whatever the area.</summary>
    Primary,

    /// <summary>Every standing ally.</summary>
    AllAllies,

    /// <summary>Every foe in the fight.</summary>
    AllFoes,

    /// <summary>Whoever triggered a reaction.</summary>
    Attacker,

    /// <summary>Every ally except the user.</summary>
    OtherAllies,

    /// <summary>A random standing foe, other than the hit's target if possible (Prism Ray's second ray).</summary>
    RandomFoe,
}

/// <summary>What triggers an armed reaction (11-combat.md §4.2).</summary>
public enum ReactionTrigger
{
    /// <summary>None: not a reaction.</summary>
    None,

    /// <summary>A melee attack that misses the user (Riposte).</summary>
    MeleeMissOnYou,

    /// <summary>An attack on the user, before it's rolled (Shield).</summary>
    AttackOnYou,

    /// <summary>A hit on the user, after it lands (Hellish Rebuke).</summary>
    HitOnYou,

    /// <summary>A foe starting a cast or telegraph within the skill's range (Counterspell).</summary>
    FoeCast,

    /// <summary>An attack on the ally it was armed on. The user takes it instead (Cover).</summary>
    AttackOnAlly,

    /// <summary>A ranged attack or spell at an ally. It goes to a random foe instead (Refract).</summary>
    RangedOnAlly,
}

/// <summary>The stat a StatMod changes.</summary>
public enum Stat
{
    /// <summary>Armor class.</summary>
    Ac,

    /// <summary>To hit, in points.</summary>
    ToHit,

    /// <summary>To hit, in dice (Bless's 1d4, Battle Hymn's 1d6).</summary>
    ToHitDice,

    /// <summary>Damage on each hit, in points.</summary>
    Damage,

    /// <summary>Damage on each hit, in dice of a type (Radiant Strikes' 1d8 radiant).</summary>
    DamageDice,

    /// <summary>Haste, in percent (Slowed is -50).</summary>
    Haste,

    /// <summary>Critical chance, in percent.</summary>
    Crit,

    /// <summary>Damage taken, in percent (Shield Wall's -50).</summary>
    DamageTakenPct,

    /// <summary>Resistance to a damage type (Type), or to all.</summary>
    Resist,

    /// <summary>Vulnerability to a damage type.</summary>
    Vulnerable,

    /// <summary>Immunity to a condition (Condition).</summary>
    Immune,

    /// <summary>Saving throws, in points.</summary>
    Save,

    /// <summary>Saving throws, in dice.</summary>
    SaveDice,

    /// <summary>Movement speed, in percent.</summary>
    SpeedPct,

    /// <summary>Healing done, in percent.</summary>
    HealingPct,

    /// <summary>Healing done, in points per heal.</summary>
    HealingFlat,

    /// <summary>Focus gained every 3 s.</summary>
    FocusPerTurn,

    /// <summary>Save DCs, in points.</summary>
    Dc,

    /// <summary>Attacks on the bearer have advantage.</summary>
    AttackersAdvantage,

    /// <summary>Attacks on the bearer have disadvantage.</summary>
    AttackersDisadvantage,

    /// <summary>The bearer's attacks have advantage.</summary>
    Advantage,

    /// <summary>The bearer's attacks have disadvantage.</summary>
    Disadvantage,

    /// <summary>The bearer takes Dice more from the aura's source's hits (Hex, Hunter's Mark).</summary>
    TakenFromSource,

    /// <summary>The bearer takes Dice more from everyone's hits.</summary>
    TakenFromAll,

    /// <summary>Threat generated, in percent.</summary>
    Threat,

    /// <summary>Area damage taken, in percent. At -100, none on a made save (Evasion).</summary>
    AreaTakenPct,

    /// <summary>Area damage halved, and none on a made save (Evasion).</summary>
    Evasion,

    /// <summary>The bearer's saves have advantage against a condition (Condition), or all.</summary>
    SaveAdvantage,

    /// <summary>The bearer's next skill costs no Focus.</summary>
    FreeSkill,

    /// <summary>Cooldown speed in percent. Separate from haste, so it doesn't affect the swing.</summary>
    CooldownRate,

    /// <summary>Potions heal more, in percent.</summary>
    PotionPct,

    /// <summary>The bearer's next hit is a critical (Feint).</summary>
    SureCrit,

    /// <summary>Restrained applied by the bearer lasts Amount ms longer (Knots Hold).</summary>
    RestrainedMs,

    /// <summary>Damage can't break the bearer's concentration (Spire Training).</summary>
    KeepConcentration,

    /// <summary>Attacks on the bearer get +Amount to hit (Read the Wound's +2).</summary>
    AttackersToHit,

    /// <summary>+Amount to every attack roll and save for each of the bearer's allies still standing (Name on the Door).</summary>
    RollsPerAlly,

    /// <summary>The bearer's next d20 is a 20 (Lucky Stone, used up by the next roll).</summary>
    Natural20,

    /// <summary>Healing the bearer receives, in percent (Gilded Dawn's -100: no healing).</summary>
    HealingTakenPct,

    /// <summary>A foe must pass a WIS save against the source's DC to target the bearer (Sanctuary).</summary>
    Sanctuary,

    /// <summary>An ally under the bearer's Sanctuary heals Dice when attacked (Bees Guard the Honey).</summary>
    SanctuaryHeal,

    /// <summary>Foes can't target the bearer and switch to someone else (Hold).</summary>
    Untargetable,

    /// <summary>Attacks on the bearer go to the source instead while the source is standing (Nobody Left Behind's Cover for everyone).</summary>
    Covered,

    /// <summary>The bearer's heals over time also tick on the Downed, Amount times over (Thirty Summers).</summary>
    HotOnDowned,

    /// <summary>Beasts won't target the bearer unless the bearer has hurt them (They Know Me).</summary>
    BeastsIgnore,

    /// <summary>Gold from fights, in percent (Captain's Share), for the result panel (Battle.GoldBonusPct).</summary>
    GoldPct,

    /// <summary>Shop prices in percent (Haggle's -20). The shop reads it from the passive; the fight ignores it.</summary>
    PricePct,
}

/// <summary>When a StatMod applies.</summary>
public enum When
{
    /// <summary>Always.</summary>
    Always,

    /// <summary>On melee attacks.</summary>
    Melee,

    /// <summary>On ranged attacks.</summary>
    Ranged,

    /// <summary>On spells (anything that isn't a weapon hit).</summary>
    Spell,

    /// <summary>Against a Marked target.</summary>
    VsMarked,

    /// <summary>While the bearer is below half HP.</summary>
    BelowHalf,

    /// <summary>Against undead and fiends.</summary>
    VsUndead,

    /// <summary>In a dark place (underground, or at night).</summary>
    Dark,

    /// <summary>In daylight.</summary>
    Daylight,

    /// <summary>On a target below a quarter of its HP.</summary>
    TargetBelowQuarter,

    /// <summary>Against a target Restrained or Prone.</summary>
    VsHeld,

    /// <summary>On the bearer's own class skills (rank 6's +1 to hit).</summary>
    ClassSkill,

    /// <summary>Against a target Restrained or Prone because of the mod's own source (Keeper of the Peace).</summary>
    VsHeldBySource,

    /// <summary>Against a foe targeting one of the bearer's allies, not the bearer (Lane Rules).</summary>
    VsAttackingOthers,

    /// <summary>On someone other than the bearer (Sorry Somewhere Useful's heals and shields on others).</summary>
    OnOthers,
}

/// <summary>What triggers a passive's proc.</summary>
public enum ProcTrigger
{
    /// <summary>A hit the bearer lands.</summary>
    OnHit,

    /// <summary>A heal the bearer gives someone else.</summary>
    OnHealOther,

    /// <summary>A save the bearer fails.</summary>
    OnFailedSave,

    /// <summary>The bearer drops to 0.</summary>
    OnDropped,

    /// <summary>An ally drops to 0.</summary>
    OnAllyDropped,

    /// <summary>The fight starts.</summary>
    FightStart,

    /// <summary>The fight is won (the screen applies these: Natural Recovery, Song of Rest).</summary>
    AfterFight,

    /// <summary>The bearer dodges an attack.</summary>
    OnDodge,

    /// <summary>A skill the bearer uses (Echo Strike).</summary>
    OnSkillUsed,

    /// <summary>A foe puts a control condition (Stunned, Frozen, Restrained, Prone, Charmed, Frightened, Blinded) on one of the bearer's allies (Choose It Yourself).</summary>
    OnAllyControlled,

    /// <summary>A foe winds up a big move (a telegraph of 1 s or more). The effects target that foe (Somebody Allowed to Say No).</summary>
    OnFoeBigMove,
}

/// <summary>What uses an aura up.</summary>
public enum AuraUse
{
    /// <summary>None: it lasts its full duration.</summary>
    None,

    /// <summary>The bearer's next attack roll (Mocked, Feinting).</summary>
    NextAttack,

    /// <summary>The bearer's next attack roll or save (Inspired).</summary>
    NextRoll,

    /// <summary>The next attack on the bearer (Marked, Shield's ward, Mirror Image's images).</summary>
    AttackTaken,

    /// <summary>The next skill the bearer uses (Archmage's Patience).</summary>
    NextSkill,
}

/// <summary>What the AI uses a skill for.</summary>
public enum AiUse
{
    /// <summary>Damage.</summary>
    Damage,

    /// <summary>Healing.</summary>
    Heal,

    /// <summary>A buff on allies.</summary>
    Buff,

    /// <summary>A debuff or control on foes.</summary>
    Control,

    /// <summary>Drawing the foes' attention.</summary>
    Taunt,

    /// <summary>Keeping the user alive (a shield, Second Wind, a dodge).</summary>
    Defensive,

    /// <summary>Summoning someone.</summary>
    Summon,

    /// <summary>Anything else. The AI ignores it unless AiValue says otherwise.</summary>
    Utility,
}
