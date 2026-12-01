using System.Collections.Generic;

namespace LegendQuest.Dialogue;

/// <summary>
/// One line of a conversation: speaker, text, delivery, effects, and options if it's a question.
/// </summary>
/// <remarks>
/// A line with no options goes to Next, or the next line in the script if Next is empty, so lines
/// play in order without each naming the next. A line whose conditions fail is skipped the same
/// way, which is how voice-specific lines work. The narrator and cards are speakers too (see
/// Speakers): the narrator has no face, and a card shows the line big in the middle of the screen.
/// </remarks>
public sealed class DialogueNode
{
    /// <summary>Id other lines and options use to point here, or null if nothing does.</summary>
    public string Id { get; init; }

    /// <summary>Who says it: an origin id, a cast id, a map character, one of Speakers, or a voice (Speakers.VoicePrefix plus an origin or cast id) for someone heard but not seen.</summary>
    public required string Speaker { get; init; }

    /// <summary>The text. Can use {name}, {sb} and the other tokens.</summary>
    public required string Line { get; init; }

    /// <summary>How it's said, shown small next to the name (grinning, quietly). Null for none.</summary>
    public string Direction { get; init; }

    /// <summary>The expression, one of Expressions, or null for neutral. Legacy portraits only have one face, so they ignore it.</summary>
    public string Expression { get; init; }

    /// <summary>What has to be true for the line to play.</summary>
    public IReadOnlyList<DialogueCondition> Conditions { get; init; } = new DialogueCondition[0];

    /// <summary>Effects that run when the line plays.</summary>
    public IReadOnlyList<DialogueEffect> Effects { get; init; } = new DialogueEffect[0];

    /// <summary>The options under it (two to four), or none.</summary>
    public IReadOnlyList<DialogueOption> Options { get; init; } = new DialogueOption[0];

    /// <summary>Where it goes when there are no options: a node id, DialogueScript.End, or null for the next line.</summary>
    public string Next { get; init; }

    /// <summary>For a timed question, how many seconds you get. 0 for no timer.</summary>
    public float Seconds { get; init; }

    /// <summary>Where a timed question goes when time runs out.</summary>
    public string Timeout { get; init; }

    /// <summary>A painting id (Paintings) to show behind the line, or null for the scene.</summary>
    public string Painting { get; init; }

    /// <summary>Whether the quest board shows behind the line.</summary>
    public bool Board { get; init; }

    /// <summary>A sound to play when the line appears (a bell, a splash), or null.</summary>
    /// <remarks>For hand-written lines. Compiled story scripts use sfx cues instead.</remarks>
    public Sfx? Sound { get; init; }

    /// <summary>Stage cues that play before the line shows, in order (the cue lines above it in the script).</summary>
    /// <remarks>CutsceneDirector plays them and shows the line once they finish. The script compiler also works out Painting and Board from them, the way Legacy shows a backdrop and the quest board.</remarks>
    public IReadOnlyList<StageCue> Cues { get; init; } = new StageCue[0];
}
