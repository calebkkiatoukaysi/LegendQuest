using System;
using System.Collections.Generic;
using LegendQuest.Combat.Realtime;
using LegendQuest.Rules;

namespace LegendQuest.Combat;

/// <summary>
/// A foe's stat block: looks, AC, HP, speed, and what it does.
/// </summary>
/// <remarks>
/// The SRD monster stat block, cut down to what the engine uses. Every foe of a kind has the
/// average of its hit dice, like the SRD prints, so fights play the same each time. It looks like
/// one of the Creatures or one of the Cast.
/// </remarks>
public sealed class EnemyDefinition
{
    /// <summary>The id encounters use.</summary>
    public required string Id { get; init; }

    /// <summary>Name shown on screen and in the log.</summary>
    public required string Name { get; init; }

    /// <summary>The Creatures sprite it uses, or null if it's one of the Cast.</summary>
    public string Creature { get; init; }

    /// <summary>The Cast sprite it uses, or null if it's a creature.</summary>
    public string Cast { get; init; }

    /// <summary>Armor class.</summary>
    public required int ArmourClass { get; init; }

    /// <summary>Hit dice with Constitution included ("2d8+2"). HP is their average.</summary>
    public required DiceExpression HitDice { get; init; }

    /// <summary>Movement per turn in meters.</summary>
    public required float Speed { get; init; }

    /// <summary>Ability scores. DEX for initiative, all six for saves.</summary>
    public required AbilityScores Scores { get; init; }

    /// <summary>Its attacks. The first is the main one; with Multiattack the Attack action uses them all.</summary>
    public required IReadOnlyList<EnemyAttack> Attacks { get; init; }

    /// <summary>Extra abilities beyond the common ones, including passives (Pack Tactics).</summary>
    public IReadOnlyList<AbilityId> Abilities { get; init; } = Array.Empty<AbilityId>();

    /// <summary>XP value, the SRD's for its challenge rating.</summary>
    public int Xp { get; init; }

    /// <summary>LootTableCatalog id for its drops, or null for none.</summary>
    public string LootTable { get; init; }

    /// <summary>True if it fights at range, so the AI keeps it off the front.</summary>
    public bool Ranged { get; init; }

    /// <summary>True if it takes two slots side by side (the Thornmother). It can't be pushed or pulled.</summary>
    public bool Big { get; init; }

    // Real time (11-combat.md §5.1). The turn-based engine ignores these.

    /// <summary>Auto attack swing time in ms, or 0 for the size default: 2.5 s for most, 3.0 s for big ones. Quick beasts set QuickSwingMs here.</summary>
    public int AttackMs { get; init; }

    /// <summary>How many attacks a Multiattack swing chains as a combo, in order. 0 for all.</summary>
    public int Combo { get; init; }

    /// <summary>True if a Multiattack swing's later attacks go to someone else in reach when there is someone (the Thornmother's claws swipe whoever's beside her), so one fighter doesn't take the whole combo.</summary>
    public bool SpreadsCombo { get; init; }

    /// <summary>Telegraphed moves it starts with, by SkillCatalog id (foe-trip, foe-blasting-charge).</summary>
    public IReadOnlyList<string> Skills { get; init; } = Array.Empty<string>();

    /// <summary>SkillCatalog id of a move its auto attack uses instead of a plain hit (the hexer's Ashen Bolt), or null.</summary>
    public string AutoSkill { get; init; }

    /// <summary>Boss phases after the first, in order, each at an HP share (11-combat.md §5.2).</summary>
    public IReadOnlyList<FoePhase> Phases { get; init; } = Array.Empty<FoePhase>();

    /// <summary>How it holds its weapon, for animation clips. Null means guess from its first attack's name, or Unarmed for claws and teeth.</summary>
    public WeaponKind? Weapon { get; init; }

    /// <summary>True for undead or fiends, for skills that hurt them more (Divine Smite, Dawnlight).</summary>
    public bool Undead { get; init; }

    /// <summary>True for beasts or swarms, for skills that care (the Hivekeeper's They Know Me).</summary>
    public bool Beast { get; init; }

    /// <summary>Swing time for quick beasts (wolves, wraiths).</summary>
    public const int QuickSwingMs = 2000;

    /// <summary>Swing time for most foes.</summary>
    public const int SwingMs = 2500;

    /// <summary>Swing time for big foes.</summary>
    public const int BigSwingMs = 3000;

    /// <summary>Its swing time: AttackMs, or the size default.</summary>
    public int SwingTimeMs => AttackMs > 0 ? AttackMs : Big ? BigSwingMs : SwingMs;

    /// <summary>Real-time HP as a multiple of average hit dice, since the party lands several hits per turn's worth. DefaultHpScale unless set.</summary>
    /// <remarks>11-combat.md §9.2's main fight-length lever. The turn-based engine ignores it.</remarks>
    public float HpScale { get; init; }

    /// <summary>Real-time HP scale for stat blocks that don't set one.</summary>
    public const float DefaultHpScale = 4.5f;

    /// <summary>Its real-time HP scale: HpScale, or the default.</summary>
    public float RealtimeHpScale => HpScale > 0f ? HpScale : DefaultHpScale;

    /// <summary>Share of rolled damage it deals in real time, since it swings two or three times per turn's worth while party HP stays the same. DefaultDamageScale unless set.</summary>
    /// <remarks>11-combat.md §9.2's damage lever. The turn-based engine ignores it.</remarks>
    public float DamageScale { get; init; }

    /// <summary>Real-time damage scale for stat blocks that don't set one.</summary>
    public const float DefaultDamageScale = 0.23f;

    /// <summary>Its real-time damage scale: DamageScale, or the default.</summary>
    public float RealtimeDamageScale => DamageScale > 0f ? DamageScale : DefaultDamageScale;

    /// <summary>Added to its attack rolls in real time on top of the stat block. DefaultHitShift unless set.</summary>
    /// <remarks>
    /// 11-combat.md §9.2's foe to-hit lever, for how often people go down. More frequent, lighter
    /// hits make armor matter less, so a fight that's fair in plate isn't a rout in leather.
    /// The turn-based engine ignores it.
    /// </remarks>
    public int? HitShift { get; init; }

    /// <summary>Real-time to-hit shift for stat blocks that don't set one.</summary>
    public const int DefaultHitShift = 10;

    /// <summary>Its real-time to-hit shift: HitShift, or the default.</summary>
    public int RealtimeHitShift => HitShift ?? DefaultHitShift;
}
