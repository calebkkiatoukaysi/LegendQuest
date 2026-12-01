using System;

namespace LegendQuest.Dialogue;

/// <summary>
/// Speakers that aren't characters (the narrator and cards), and how voice lines are written.
/// </summary>
public static class Speakers
{
    /// <summary>The narrator: no face, no name, just the line.</summary>
    public const string Narrator = "narrator";

    /// <summary>A card: the line shown big in the middle of the screen, like a title or "fight over".</summary>
    public const string Card = "card";

    /// <summary>A chapter card: the chapter's name big in the middle of the screen under the act, like "Chapter 2  ·  The Rot in the Mirewood".</summary>
    public const string Chapter = "chapter";

    /// <summary>Prefix for a voice speaker id. voice:soulbound is the Soul-Bound heard in your head: tinted face, no name.</summary>
    public const string VoicePrefix = "voice:";

    /// <summary>Whether an id is the narrator, a card or a chapter card. Voices don't count.</summary>
    public static bool Exists(string id) => id is Narrator or Card or Chapter;

    /// <summary>The id after VoicePrefix, or null if the speaker isn't a voice.</summary>
    public static string VoiceOf(string speaker) =>
        speaker is not null && speaker.StartsWith(VoicePrefix, StringComparison.Ordinal) ? speaker[VoicePrefix.Length..] : null;
}
