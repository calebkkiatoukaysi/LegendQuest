using System.Collections.Generic;

namespace LegendQuest.Story;

/// <summary>One step of a quest: the flag that says you've got to it, and what you're to do there.</summary>
/// <param name="Flag">The story flag that's set once you've reached the step.</param>
/// <param name="Objective">What the journal says to do next, while it's the step you're on.</param>
public sealed record QuestStep(string Flag, string Objective);

/// <summary>How a quest ended, for the journal once it's done: the flag that says it went this way, and a line saying so.</summary>
/// <param name="Flag">The flag the ending set.</param>
/// <param name="Text">What the journal says about it.</param>
public sealed record QuestOutcome(string Flag, string Text);

/// <summary>
/// A side quest as the journal shows it: who gave it, where, its steps by the flags the story sets
/// as you go, the flag that finishes it, and what it pays.
/// </summary>
/// <remarks>Data only. Where you are in one is worked out from the game's flags every time (Quests.Progress), so it's saved with the flags and nothing else.</remarks>
public sealed class Quest
{
    /// <summary>What it's called in the scripts and the registry: sq-cellar.</summary>
    public required string Id { get; init; }

    /// <summary>What the journal calls it, the board's title.</summary>
    public required string Title { get; init; }

    /// <summary>Who asked.</summary>
    public required string Giver { get; init; }

    /// <summary>Where it's done, roughly.</summary>
    public required string Where { get; init; }

    /// <summary>A line on what it's about, from the hook.</summary>
    public required string Summary { get; init; }

    /// <summary>The steps in order. The first one's flag is the hook's: the quest starts when it's set.</summary>
    public required IReadOnlyList<QuestStep> Steps { get; init; }

    /// <summary>The flag that finishes it.</summary>
    public required string Done { get; init; }

    /// <summary>What it pays, as the journal says it.</summary>
    public required string Reward { get; init; }

    /// <summary>How it can end, the first whose flag is set being the one the journal tells.</summary>
    public IReadOnlyList<QuestOutcome> Outcomes { get; init; } = new QuestOutcome[0];
}
