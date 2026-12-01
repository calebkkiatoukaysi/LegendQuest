using System.Collections.Generic;

namespace LegendQuest.Dialogue;

/// <summary>
/// One reply you can pick: its text, when it shows, what it does, and where it goes.
/// </summary>
/// <remarks>
/// An option whose conditions fail is hidden, unless it's Locked, then it's greyed out with what it
/// needs. A check rolls on screen and goes to OnSuccess or OnFailure. Anything else goes to Next,
/// or to the line after the question if Next is empty (that's how the script's "rejoin" works).
/// </remarks>
public sealed class DialogueOption
{
    /// <summary>What you say. Can use {name} and the other tokens.</summary>
    public required string Text { get; init; }

    /// <summary>What has to be true for it to be available.</summary>
    public IReadOnlyList<DialogueCondition> Conditions { get; init; } = new DialogueCondition[0];

    /// <summary>Whether it shows greyed out instead of hidden when its conditions fail.</summary>
    public bool Locked { get; init; }

    /// <summary>Whether it's a flirt. Shows a heart next to it.</summary>
    public bool Flirt { get; init; }

    /// <summary>Effects that run first when it's picked.</summary>
    public IReadOnlyList<DialogueEffect> Effects { get; init; } = new DialogueEffect[0];

    /// <summary>The check it rolls, or null for none.</summary>
    public DialogueCheck Check { get; init; }

    /// <summary>Next node id, DialogueScript.End, or null for the line after the question.</summary>
    public string Next { get; init; }

    /// <summary>Where it goes if its check passes.</summary>
    public string OnSuccess { get; init; }

    /// <summary>Where it goes if its check fails.</summary>
    public string OnFailure { get; init; }
}
