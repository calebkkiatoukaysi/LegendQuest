using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Dialogue;

namespace LegendQuest.Screens;

/// <summary>
/// Talking gestures: when an NPC in the room says a line, their sprite plays the gesture for the
/// line's expression (talking() in tools/rig/clips.py).
/// </summary>
/// <remarks>
/// Plain lines cycle through a talking hand, a nod and standing still, so long talks aren't all hands.
/// Happy opens both hands, laugh shakes the shoulders, smirk shrugs, sad or tired sighs, worried or
/// afraid pulls the hands to the chest, angry or disgusted shakes a fist, and shock steps back. Cold
/// lines get no gesture. Nobody gestures while walking, lying down, already moving, or posed by the
/// line's cues, and only part-built sprites gesture (sheet sprites have no separate hands). Each
/// gesture starts and ends at rest and goes back to idle.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Gesture per expression. Plain lines cycle through PlainGestures.</summary>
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

    /// <summary>Gestures for plain lines, in turn: talk, nod, talk, stand still.</summary>
    private static readonly string[] PlainGestures = { "talk", "nod", "talk", null };

    /// <summary>How many plain lines have gestured, to pick the next one.</summary>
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

    /// <summary>Minimum time a party member stands still before fidgeting, plus a random extra, in seconds.</summary>
    private const float FidgetAfter = 6f, FidgetSpread = 6f;

    /// <summary>Idle fidgets for the party: shrug, look up, stretch, scratch the head.</summary>
    private static readonly string[] PartyFidgets = { "fidget-shrug-off", "fidget-look", "fidget-stretch", "fidget-scratch" };

    /// <summary>How long each party member has stood still, and when they'll fidget next.</summary>
    private readonly Dictionary<WalkerSprite, (float Still, float Next)> _stillFor = new();

    /// <summary>Separate RNG for fidgets so they never affect anything else.</summary>
    private readonly System.Random _fidgetDice = new(29);

    private int _nextFidget;

    /// <summary>Party members who've stood still a while fidget now and then, each on their own timer.</summary>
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
    /// The room is paused during a conversation, so only sprites moved by a cue were animating and
    /// gestures never got past their first frame. This uses the stage's clock to keep all sprites
    /// animating (breathing, cue clips, line gestures), but not wandering or glancing, which wait for the room.
    /// </summary>
    /// <param name="time">The stage's frame time.</param>
    private void KeepFiguresAlive(GameTime time)
    {
        // When the room is running it animates them itself.
        if (IsActive) return;
        foreach (WalkerSprite walker in _walkers)
            if (!_cueWalks.ContainsKey(walker)) walker.Update(time);
        foreach (Npc npc in _npcs)
            if (!_cueWalks.ContainsKey(npc.Walker)) npc.Walker.Update(time);
    }
}
