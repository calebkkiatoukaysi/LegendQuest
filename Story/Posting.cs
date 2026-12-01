namespace LegendQuest.Story;

/// <summary>One contract on the quest board.</summary>
/// <param name="Column">Which column it's in.</param>
/// <param name="Title">Its title.</param>
/// <param name="Giver">Who posted it.</param>
/// <param name="Text">One line of description.</param>
/// <param name="Main">Whether it's the main quest. That one glows.</param>
public sealed record Posting(PostingColumn Column, string Title, string Giver, string Text, bool Main);
