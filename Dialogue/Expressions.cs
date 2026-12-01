using System.Collections.Generic;

namespace LegendQuest.Dialogue;

/// <summary>
/// The 13 expressions a line can use, written in brackets after the speaker in scripts: SB (sad).
/// </summary>
/// <remarks>
/// From the art spec (03-art-overhaul.md section 5.2, plus disgust from docs/pixel-art-brief.md
/// section 4.2), and only these, so a typo shows up at startup instead of a face that never
/// changes. Worried is for someone else and afraid is for yourself, so they're separate. No
/// expression means neutral. Legacy portraits only have one face and ignore it. The pixel portraits
/// (Components/PortraitKit.cs) draw each one, and fall back to the Nearest face they have.
/// </remarks>
public static class Expressions
{
    /// <summary>The default face: eyes open, brows level, mouth closed.</summary>
    public const string Neutral = "neutral";

    /// <summary>A plain smile.</summary>
    public const string Smile = "smile";

    /// <summary>Brows up and a grin, eyes half shut.</summary>
    public const string Grin = "grin";

    /// <summary>Eyes shut, mouth open, head bobbing.</summary>
    public const string Laugh = "laugh";

    /// <summary>One brow up, eyes narrowed.</summary>
    public const string Smirk = "smirk";

    /// <summary>Eyes down and a frown.</summary>
    public const string Sad = "sad";

    /// <summary>Brows knit, mouth flat: worried for someone else.</summary>
    public const string Worried = "worried";

    /// <summary>Eyes wide, mouth open: afraid for yourself.</summary>
    public const string Afraid = "afraid";

    /// <summary>Eyes narrowed, brows knit, teeth gritted.</summary>
    public const string Angry = "angry";

    /// <summary>Eyes narrowed and nothing else moving, not even blinking. The Soul-Bound in Act 3.</summary>
    public const string Cold = "cold";

    /// <summary>Eyes half shut, mouth flat.</summary>
    public const string Tired = "tired";

    /// <summary>Eyes wide, brows up, mouth open.</summary>
    public const string Shock = "shock";

    /// <summary>Eyes narrowed, nose wrinkled, upper lip raised in a sneer.</summary>
    public const string Disgust = "disgust";

    private static readonly HashSet<string> All = new()
    {
        Neutral, Smile, Grin, Laugh, Smirk, Sad, Worried, Afraid, Angry, Cold, Tired, Shock, Disgust,
    };

    /// <summary>For a face a portrait doesn't have, the closest ones, best first. Neutral is always last.</summary>
    private static readonly Dictionary<string, string[]> Near = new()
    {
        [Smile] = new[] { Grin },
        [Grin] = new[] { Smile, Laugh },
        [Laugh] = new[] { Grin, Smile },
        [Smirk] = new[] { Smile, Grin },
        [Sad] = new[] { Worried, Tired },
        [Worried] = new[] { Sad, Afraid },
        [Afraid] = new[] { Shock, Worried },
        [Angry] = new[] { Disgust, Cold },
        [Cold] = new[] { Angry, Disgust },
        [Tired] = new[] { Sad, Worried },
        [Shock] = new[] { Afraid, Worried },
        [Disgust] = new[] { Angry, Cold },
    };

    /// <summary>Whether this expression exists.</summary>
    public static bool Exists(string id) => All.Contains(id ?? string.Empty);

    /// <summary>A face, then its closest faces, then neutral. Used when a portrait doesn't have the face.</summary>
    /// <param name="id">The line's expression, or null for neutral.</param>
    public static IEnumerable<string> Nearest(string id)
    {
        id ??= Neutral;
        yield return id;
        if (Near.TryGetValue(id, out string[] near))
            foreach (string face in near) yield return face;
        if (id != Neutral) yield return Neutral;
    }
}
