using System.Collections.Generic;

namespace LegendQuest.Combat;

/// <summary>
/// More foes that arrive mid-fight at the start of a round, or sooner if everyone before them is beaten.
/// </summary>
/// <param name="Round">The round they arrive at. 2 or later.</param>
/// <param name="Foes">Who arrives, each in a slot. None are map npcs.</param>
/// <param name="Bark">What the Soul-Bound shouts when they come, or null.</param>
/// <param name="Interlude">
/// DialogueCatalog id of a conversation played as they arrive, or null. Its fight-add, fight-guest
/// and support-off change the fight. A stub until M7; validation rejects any.
/// </param>
public sealed record EncounterWave(int Round, IReadOnlyList<EncounterFoe> Foes, string Bark, string Interlude = null)
{
    /// <summary>Real-time second they walk in (sooner if the field is clear). Defaults to their Round at 6 s a round.</summary>
    public int AtSeconds { get; init; } = -1;

    /// <summary>The second they walk in at in real time: AtSeconds, or (Round - 1) × 6.</summary>
    public int ArrivesAtSeconds => AtSeconds >= 0 ? AtSeconds : (Round - 1) * EncounterDefinition.SecondsPerRound;
}
