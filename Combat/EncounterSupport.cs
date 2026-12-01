using System;

namespace LegendQuest.Combat;

/// <summary>
/// A helper behind the rows, like archers on a wall or a crew with boat-hooks. Can't be hit, and
/// uses one fixed ability at the end of every round.
/// </summary>
/// <param name="Id">The id fights and scripts use (support-off).</param>
/// <param name="Name">Name shown in the turn order.</param>
/// <param name="Figure">Id of who's drawn behind the party: a room npc, cast member, origin, enemy or look.</param>
/// <param name="Ability">What it does each round, or null if it's only there for the story.</param>
/// <param name="FromRound">First round it acts in.</param>
/// <param name="UntilRound">Last round it acts in, or 0 for no limit.</param>
/// <param name="When">A story flag it needs to show up, or null for always.</param>
/// <param name="Progress">True if its banner shows a ring for progress through EndsAfterRounds.</param>
public sealed record EncounterSupport(string Id, string Name, string Figure, SupportAbility Ability,
    int FromRound = 1, int UntilRound = 0, string When = null, bool Progress = false)
{
    /// <summary>Real-time second it first acts. Defaults to (FromRound - 1) × 6, or 6 if it's there from round 1 (11-combat.md §5.4).</summary>
    public int FromSeconds { get; init; } = -1;

    /// <summary>Real-time seconds between actions. 6 unless set.</summary>
    public int EverySeconds { get; init; } = EncounterDefinition.SecondsPerRound;

    /// <summary>The second it first acts in real time.</summary>
    public int StartsAtSeconds => FromSeconds >= 0 ? FromSeconds : Math.Max(1, FromRound - 1) * EncounterDefinition.SecondsPerRound;

    /// <summary>The last second it acts in real time, or 0 for no limit.</summary>
    public int StopsAtSeconds => UntilRound == 0 ? 0 : UntilRound * EncounterDefinition.SecondsPerRound;
}
