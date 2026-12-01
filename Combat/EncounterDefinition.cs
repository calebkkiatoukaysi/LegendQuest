using System;
using System.Collections.Generic;

namespace LegendQuest.Combat;

/// <summary>
/// One story fight: the foes and their slots, helpers, music, how it ends, and the flag it sets on a win.
/// </summary>
/// <remarks>
/// Ids are the story's scene ids, so the conversation that starts a fight can name it. Foes already
/// on the map use their npc ids; anyone else appears in their slot. XP comes from
/// LevelTable.FightXp using Kind and the party's expected level.
/// </remarks>
public sealed class EncounterDefinition
{
    /// <summary>The story's id for it.</summary>
    public required string Id { get; init; }

    /// <summary>Display name (simulator table, toast).</summary>
    public required string Name { get; init; }

    /// <summary>Foes at the start, each in a slot.</summary>
    public required IReadOnlyList<EncounterFoe> Foes { get; init; }

    /// <summary>The kind of fight. Sets the simulator's target win rate and the reward.</summary>
    public EncounterKind Kind { get; init; } = EncounterKind.Story;

    /// <summary>The music track.</summary>
    public Track Music { get; init; } = Track.Battle;

    /// <summary>True for mini-boss, boss and Sovereign fights. Their start card is ember colored.</summary>
    public bool Boss => Kind is EncounterKind.MiniBoss or EncounterKind.Boss or EncounterKind.Sovereign;

    /// <summary>True for the tutorial fight. Tips play, and it's tuned so nobody loses.</summary>
    public bool Tutorial => Kind == EncounterKind.Tutorial;

    /// <summary>Extra loot table (LootTableCatalog id) on top of foe drops, like the vault's treasure, or null.</summary>
    public string LootTable { get; init; }

    /// <summary>Flag set on a win, or null if the conversation after it sets it.</summary>
    public string Victory { get; init; }

    /// <summary>DialogueCatalog id of the conversation played right after a win, or null.</summary>
    public string Then { get; init; }

    /// <summary>For fights you're allowed to lose, the DialogueCatalog id played instead of game over. Null means a loss is game over.</summary>
    public string Lost { get; init; }

    /// <summary>Foes that arrive later, in round order.</summary>
    public IReadOnlyList<EncounterWave> Waves { get; init; } = Array.Empty<EncounterWave>();

    /// <summary>Guests who fight in the party's slots without being in the party: an unjoined companion or a stat block.</summary>
    public IReadOnlyList<EncounterGuest> Guests { get; init; } = Array.Empty<EncounterGuest>();

    /// <summary>Helpers behind the rows. They act at the end of every round and can't be hit.</summary>
    public IReadOnlyList<EncounterSupport> Supports { get; init; } = Array.Empty<EncounterSupport>();

    /// <summary>
    /// Party members (origin ids) who sit this fight out, like Sera drawing the rot out of the crystal.
    /// FightRoster and the simulator skip them, and they stay on the map. Never the hero or the Soul-Bound.
    /// </summary>
    public IReadOnlyList<string> SitsOut { get; init; } = Array.Empty<string>();

    /// <summary>True if only the controlled character fights and the rest stand back, for solo class trials (10-classes.md §4.3).</summary>
    public bool Alone { get; init; }

    /// <summary>HP share at which a foe gives up and leaves the fight, or 0 to fight to the end.</summary>
    public float YieldsAt { get; init; }

    /// <summary>True if nobody dies: anyone at 0 HP is knocked out and stable, and foes ignore them.</summary>
    public bool Nonlethal { get; init; }

    /// <summary>For survival fights: reach the end of this round with anyone standing to win. 0 for a normal fight.</summary>
    public int EndsAfterRounds { get; init; }

    /// <summary>Seconds per round in real time, for rows with no seconds of their own (11-combat.md §5.4: "every 6 s").</summary>
    public const int SecondsPerRound = 6;

    /// <summary>Real-time survival length in seconds. 0 for none, or EndsAfterRounds × 6 if that's set.</summary>
    public int EndsAfterSeconds { get; init; }

    /// <summary>Real-time survival length in seconds, or 0.</summary>
    public int SurviveSeconds => EndsAfterSeconds > 0 ? EndsAfterSeconds : EndsAfterRounds * SecondsPerRound;

    /// <summary>HP share at which the fight is won, for foes too big to kill (a fifth for the Hungering). Uses EndsAtFoe, or all foes together. 0 for none.</summary>
    public float EndsAtHealthShare { get; init; }

    /// <summary>The foe EndsAtHealthShare watches, by npc id (or EnemyCatalog id if no npc). Null for all foes together.</summary>
    public string EndsAtFoe { get; init; }

    /// <summary>The party's tuned level for it, or 0 to look it up by act and chapter (LevelTable.Expected).</summary>
    public int ExpectedLevel { get; init; }

    /// <summary>Slots where time stops, a round ahead. A stub until M8; validation rejects any.</summary>
    public IReadOnlyList<FreezeZone> FreezeZones { get; init; } = Array.Empty<FreezeZone>();

    /// <summary>For multi-room fights, the room ids in order. A stub until M8; validation rejects any.</summary>
    public IReadOnlyList<string> Rooms { get; init; } = Array.Empty<string>();
}
