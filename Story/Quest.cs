using System.Collections.Generic;

namespace LegendQuest.Story;

/// <summary>One step of a quest: the flag that marks it reached, and what to do there.</summary>
/// <param name="Flag">Story flag set once you reach the step.</param>
/// <param name="Objective">What the journal says to do while you're on this step.</param>
public sealed record QuestStep(string Flag, string Objective);

/// <summary>A way a quest can end, for the journal once it's done.</summary>
/// <param name="Flag">The flag this ending sets.</param>
/// <param name="Text">What the journal says about it.</param>
public sealed record QuestOutcome(string Flag, string Text);

/// <summary>
/// A side quest as the journal shows it: giver, location, steps (by story flags), the flag that
/// finishes it, and the reward.
/// </summary>
/// <remarks>Data only. Progress is worked out from the flags every time (Quests.Progress), so the save only needs the flags.</remarks>
public sealed class Quest
{
    /// <summary>Id used in scripts and the registry, like sq-cellar.</summary>
    public required string Id { get; init; }

    /// <summary>Title in the journal, same as on the board.</summary>
    public required string Title { get; init; }

    /// <summary>Who gave it.</summary>
    public required string Giver { get; init; }

    /// <summary>Roughly where it happens.</summary>
    public required string Where { get; init; }

    /// <summary>One line about it, from the hook.</summary>
    public required string Summary { get; init; }

    /// <summary>The steps in order. The first step's flag is the hook, so the quest starts when it's set.</summary>
    public required IReadOnlyList<QuestStep> Steps { get; init; }

    /// <summary>The flag that finishes it.</summary>
    public required string Done { get; init; }

    /// <summary>The reward, as the journal shows it.</summary>
    public required string Reward { get; init; }

    /// <summary>Possible endings. The journal shows the first one whose flag is set.</summary>
    public IReadOnlyList<QuestOutcome> Outcomes { get; init; } = new QuestOutcome[0];
}
