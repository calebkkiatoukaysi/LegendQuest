namespace LegendQuest.Dialogue;

/// <summary>An option as the dialogue panel shows it.</summary>
/// <param name="Option">The option.</param>
/// <param name="Open">Whether it can be picked.</param>
/// <param name="Reason">What it needs if it's greyed out, or null.</param>
public sealed record ShownOption(DialogueOption Option, bool Open, string Reason);
