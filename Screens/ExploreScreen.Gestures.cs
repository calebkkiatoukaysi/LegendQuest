using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Dialogue;

namespace LegendQuest.Screens;

/// <summary>
/// Someone in the room saying their line moves with it: the gesture its face calls for, played on
/// their figure as the line comes up (tools/rig/clips.py's talking()).
/// </summary>
/// <remarks>
/// A plain line goes round a hand that talks, a nod and a still moment, so a long talk isn't all
/// hands; a glad one opens both hands, a laugh shakes the shoulders, a smirk shrugs, a sad or tired
/// one sighs, a worried or afraid one pulls the hands in to the chest, an angry or disgusted one
/// shakes a fist, and a shock starts back. A cold line is said quite still. Nobody walking, lying
/// down, already moving, or posed by one of the line's own cues gestures over it, and only a figure
/// from parts gestures at all (a picture off a sheet has no hands to talk with). Each gesture starts
/// and ends at rest and goes back to the idle when it's done.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>The gesture for each face; a plain line's go round PlainGestures.</summary>
    private static readonly Dictionary<string, string> FaceGestures = new()
    {
        [Expressions.Smile] = "talk-open",
        [Expressions.Grin] = "talk-open",
        [Expressions.Laugh] = "laugh",
        [Expressions.Smirk] = "shrug",
        [Expressions.Sad] = "sigh",
        [Expressions.Tired] = "sigh",
        [Expressions.Worried] = "fret",
        [Expressions.Afraid] = "fret",
        [Expressions.Angry] = "fist-shake",
        [Expressions.Disgust] = "fist-shake",
        [Expressions.Shock] = "gasp",
    };

    /// <summary>What a plain line's speaker does, in turn: talks with a hand, nods, stands still.</summary>
    private static readonly string[] PlainGestures = { "talk", "nod", "talk", null };

    /// <summary>How many plain lines have been said with a gesture, for which comes next.</summary>
    private int _plainLines;

    /// <inheritdoc/>
    public void Gesture(string speaker, string expression)
    {
        if (InCombat || expression == Expressions.Cold) return;
        string clip = expression is not null && FaceGestures.TryGetValue(expression, out string faced)
            ? faced
            : PlainGestures[_plainLines++ % PlainGestures.Length];
        if (clip is null) return;

        if (Figures(speaker) is not [var figure, ..]) return;
        WalkerSprite walker = figure.Walker;
        if (!walker.PlaysClips || walker.IsWalking || walker.Opacity <= 0f || walker.Move is not null || walker.Posed
            || _gestures.Contains(walker) || _downed.Contains(walker) || _cueWalks.ContainsKey(walker))
            return;
        walker.PlayMove(clip);
    }
}
