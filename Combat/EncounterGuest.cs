namespace LegendQuest.Combat;

/// <summary>
/// Someone who fights in the party's slots without being in the party: an unjoined companion or a
/// stat block. The AI controls them, and at 0 HP they drop out of the fight, unhurt for the story.
/// </summary>
/// <param name="Id">An origin id or EnemyCatalog id.</param>
/// <param name="Row">Their preferred row.</param>
/// <param name="FromRound">The round they join at. 1 means from the start.</param>
/// <param name="When">A story flag they need to show up, or null for always.</param>
public sealed record EncounterGuest(string Id, Row Row = Row.Front, int FromRound = 1, string When = null)
{
    /// <summary>Real-time join second. Defaults to (FromRound - 1) × 6.</summary>
    public int FromSeconds { get; init; } = -1;

    /// <summary>The second they join in real time.</summary>
    public int JoinsAtSeconds => FromSeconds >= 0 ? FromSeconds : (FromRound - 1) * EncounterDefinition.SecondsPerRound;
}
