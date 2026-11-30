using System.Collections.Generic;
using Microsoft.Xna.Framework;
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
        if (FxLog) System.Console.Error.WriteLine($"gesture: {clip} on {speaker} ({expression ?? Expressions.Neutral})");
    }

    /// <summary>How long one of the party stands still before they fidget, at the least, and how much longer at random.</summary>
    private const float FidgetAfter = 6f, FidgetSpread = 6f;

    /// <summary>The small things the party do standing about: a stretch, the weight rocked across, a look up, a scratch of the head.</summary>
    private static readonly string[] PartyFidgets = { "fidget-shrug-off", "fidget-look", "fidget-stretch", "fidget-scratch" };

    /// <summary>How long each of the party has stood still, and when they'll next fidget.</summary>
    private readonly Dictionary<WalkerSprite, (float Still, float Next)> _stillFor = new();

    /// <summary>The party's own dice for fidgets, apart from the room's, so a fidget never changes anything else.</summary>
    private readonly System.Random _fidgetDice = new(29);

    private int _nextFidget;

    /// <summary>Each of the party who's stood still a while does some small thing a body does, now and then, each on their own clock.</summary>
    private void FidgetParty(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (WalkerSprite walker in _walkers)
        {
            (float still, float next) = _stillFor.TryGetValue(walker, out var known) ? known : (0f, FidgetAfter + (float)_fidgetDice.NextDouble() * FidgetSpread);
            bool free = walker.PlaysClips && !walker.IsWalking && !walker.InFight && !walker.Posed && walker.Move is null && walker.Opacity > 0f;
            still = free || walker.Move is not null ? still + seconds : 0f;
            if (free && still >= next)
            {
                walker.PlayMove(PartyFidgets[_nextFidget++ % PartyFidgets.Length]);
                still = 0f;
                next = FidgetAfter + (float)_fidgetDice.NextDouble() * FidgetSpread;
            }
            _stillFor[walker] = (still, next);
        }
    }

    /// <summary>
    /// While a conversation's up the room itself is paused, so only those a cue is walking were moving:
    /// everyone else stood frozen mid-breath, and a gesture or a cue's clip never got past its first
    /// frame. The stage's clock keeps the rest of the room's figures going too: breathing, the clips the
    /// cues and the lines play, the party and the townsfolk alike (but not their strolling and glancing,
    /// which wait for the room).
    /// </summary>
    /// <param name="time">The stage's frame.</param>
    private void KeepFiguresAlive(GameTime time)
    {
        // While the room's running it moves them itself (a conversation going away hands it back).
        if (IsActive) return;
        foreach (WalkerSprite walker in _walkers)
            if (!_cueWalks.ContainsKey(walker)) walker.Update(time);
        foreach (Npc npc in _npcs)
            if (!_cueWalks.ContainsKey(npc.Walker)) npc.Walker.Update(time);
    }
}
