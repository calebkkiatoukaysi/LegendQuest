using System;
using System.Collections.Generic;
using System.Linq;

namespace LegendQuest.Dialogue;

/// <summary>
/// Something that happens on stage before a line shows: someone placed or walking, a clip, a sound,
/// the camera, a fade. One per cue line in a script.
/// </summary>
/// <remarks>
/// Data only, as the script writes it: the verb, then the rest of the words in order. So
/// "place soulbound at bow facing right" is Place("soulbound", "at", "bow", "facing", "right"),
/// and StageDirection is the one place that interprets the words (build plan section 5.3).
/// CutsceneDirector plays a line's cues before it shows, and at startup every cue is checked
/// against the map its script happens on.
/// </remarks>
/// <param name="Verb">The verb as the script writes it: place, walk, fade.</param>
/// <param name="Args">The words after the verb, in order. "×4" is written x4.</param>
/// <param name="Conditions">What must be true for it to play, from an {if …} at the start of its cue line. Empty for always.</param>
public sealed record StageCue(string Verb, IReadOnlyList<string> Args, IReadOnlyList<DialogueCondition> Conditions)
{
    /// <summary>Every verb a cue can have.</summary>
    public static readonly IReadOnlySet<string> KnownVerbs = new HashSet<string>
    {
        "place", "walk", "face", "travel-actor", "anim", "hold", "drop", "light", "sigil", "show", "hide", "swap", "echo",
        "reflection", "trail", "backdrop", "tint", "camera", "fade", "shake", "slow", "sfx", "music", "wait", "board",
    };

    /// <summary>A cue with any verb that always plays. The factories below are this with the verb filled in.</summary>
    /// <param name="verb">The verb.</param>
    /// <param name="args">The words after the verb, in order.</param>
    public static StageCue Of(string verb, params string[] args) => new(verb, args, Array.Empty<DialogueCondition>());

    /// <summary>Places an actor: at a spawn (facing left or right), beside an actor, on/before/over a prop or actor, in the crowd, or four of them (x4) around the spot.</summary>
    public static StageCue Place(params string[] args) => Of("place", args);

    /// <summary>Walks an actor, or the party, to a spawn or actor. Their next cue waits until they arrive.</summary>
    public static StageCue Walk(params string[] args) => Of("walk", args);

    /// <summary>Turns an actor to face another actor, or left or right.</summary>
    public static StageCue Face(params string[] args) => Of("face", args);

    /// <summary>Moves one actor to another map mid-scene, onto a spawn if given. "you" moves the party. Waits for earlier cues to finish.</summary>
    public static StageCue TravelActor(params string[] args) => Of("travel-actor", args);

    /// <summary>Plays a clip on an actor, aimed at a partner or target if given. Their next cue waits for it.</summary>
    public static StageCue Anim(params string[] args) => Of("anim", args);

    /// <summary>Puts an item in one of an actor's sockets: a hand, the belt, the neck.</summary>
    public static StageCue Hold(params string[] args) => Of("hold", args);

    /// <summary>Empties one of an actor's sockets.</summary>
    public static StageCue Drop(params string[] args) => Of("drop", args);

    /// <summary>Sets the light on an item or actor, in a socket if given: on, off, or a custom state.</summary>
    public static StageCue Light(params string[] args) => Of("light", args);

    /// <summary>Sets the Soul-Link sigil for you, the Soul-Bound or both, for one frame if it says so.</summary>
    public static StageCue Sigil(params string[] args) => Of("sigil", args);

    /// <summary>Shows a hidden map object, at a spawn if given.</summary>
    public static StageCue Show(params string[] args) => Of("show", args);

    /// <summary>Hides a map object.</summary>
    public static StageCue Hide(params string[] args) => Of("hide", args);

    /// <summary>Switches an actor to another of their looks.</summary>
    public static StageCue Swap(params string[] args) => Of("swap", args);

    /// <summary>Places a ghostly actor as a memory, playing a clip if given.</summary>
    public static StageCue Echo(params string[] args) => Of("echo", args);

    /// <summary>Gives an actor a reflection that follows them with a delay.</summary>
    public static StageCue Reflection(params string[] args) => Of("reflection", args);

    /// <summary>Leaves a colored trail behind an actor.</summary>
    public static StageCue Trail(params string[] args) => Of("trail", args);

    /// <summary>Shows a backdrop behind the scene, or removes it (off). Waits for earlier cues to finish.</summary>
    public static StageCue Backdrop(params string[] args) => Of("backdrop", args);

    /// <summary>Tints the scene with a 0.6 s fade, or clears it (off).</summary>
    public static StageCue Tint(params string[] args) => Of("tint", args);

    /// <summary>Moves the camera to an actor or spawn. Waits for earlier cues to finish.</summary>
    public static StageCue Camera(params string[] args) => Of("camera", args);

    /// <summary>Fades the screen out or in over some seconds. Waits for earlier cues to finish.</summary>
    public static StageCue Fade(params string[] args) => Of("fade", args);

    /// <summary>Shakes the screen, strength 1 to 3.</summary>
    public static StageCue Shake(params string[] args) => Of("shake", args);

    /// <summary>Slows time by a factor; 1 resets it. Waits for earlier cues to finish.</summary>
    public static StageCue Slow(params string[] args) => Of("slow", args);

    /// <summary>Plays a sound.</summary>
    public static StageCue Sfx(params string[] args) => Of("sfx", args);

    /// <summary>Changes the music to a track, or stops it (none).</summary>
    public static StageCue Music(params string[] args) => Of("music", args);

    /// <summary>Waits some seconds. Waits for earlier cues to finish first.</summary>
    public static StageCue Wait(params string[] args) => Of("wait", args);

    /// <summary>Shows the quest board (on) or hides it (off).</summary>
    public static StageCue Board(params string[] args) => Of("board", args);

    /// <summary>The same cue, only played if these are true as well as any existing conditions. This is what {if …} at the start of a cue line does.</summary>
    /// <param name="conditions">What must be true.</param>
    public StageCue When(params DialogueCondition[] conditions) => this with { Conditions = Conditions.Concat(conditions).ToArray() };

    /// <summary>What's wrong with it, or null if it's valid.</summary>
    /// <remarks>Only checks there's a verb and words. StageDirection reads the words, and DialogueCatalog's check (and whatever plays it) handles whether the named actors, spawns and props exist.</remarks>
    public string Problem()
    {
        if (!KnownVerbs.Contains(Verb ?? string.Empty)) return $"says {Verb}, which isn't a cue's verb";
        if (Args is null || Args.Count == 0) return $"says {Verb} with nothing after it";
        foreach (string arg in Args)
            if (string.IsNullOrWhiteSpace(arg)) return $"says {Verb} with a blank word in it";
        foreach (DialogueCondition condition in Conditions ?? Array.Empty<DialogueCondition>())
            if (condition.Problem() is string problem) return $"only plays on a condition that {problem}";
        return null;
    }
}
