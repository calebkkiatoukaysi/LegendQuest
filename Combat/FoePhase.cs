using System;
using System.Collections.Generic;

namespace LegendQuest.Combat;

/// <summary>
/// A boss phase after the first: the HP share it starts at and what changes (11-combat.md §5.2).
/// </summary>
/// <remarks>
/// A phase change interrupts the boss, shows the phase name on screen, and can bark, add or remove
/// moves, add haste, summon foes, and change cooldowns.
/// </remarks>
/// <param name="AtShare">HP share it starts below: 0.66 for the Thornmother's second phase.</param>
/// <param name="Name">Name shown on screen ("Thorns", "Enraged").</param>
public sealed record FoePhase(double AtShare, string Name)
{
    /// <summary>What it shouts when the phase starts, or null.</summary>
    public string Bark { get; init; }

    /// <summary>Moves gained, by SkillCatalog id.</summary>
    public IReadOnlyList<string> Adds { get; init; } = Array.Empty<string>();

    /// <summary>Moves lost, by SkillCatalog id.</summary>
    public IReadOnlyList<string> Removes { get; init; } = Array.Empty<string>();

    /// <summary>Haste gained for the rest of the fight, in percent. The Thornmother's enrage is 25.</summary>
    public int HastePct { get; init; }

    /// <summary>EnemyCatalog id of what it summons, or null.</summary>
    public string Summons { get; init; }

    /// <summary>How many it summons.</summary>
    public int SummonCount { get; init; }

    /// <summary>New cooldowns in ms by SkillCatalog id (Thorn Burst every 10 s).</summary>
    public IReadOnlyDictionary<string, int> Cooldowns { get; init; } = new Dictionary<string, int>();
}
