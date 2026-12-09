namespace LegendQuest.Dialogue.Scripts;

/// <summary>
/// The Prologue, "Two Names, One Oath": title card, what brings you, the Soul-Bound remembered, the
/// last night on the Gull's Wager, the sea-wraiths, and Questeria at dawn.
/// </summary>
/// <remarks>
/// The scenes are compiled from Story/04-script-prologue-act1.md into StoryPrologueAct1 by
/// tools/story/compile_scripts.py. This class holds the flag names that maps, fights and code read.
/// The wraith fight (EncounterCatalog's p-05-wraiths) is the guided one that teaches moving,
/// attacking, abilities, the Soul-Link and ending a turn. Winning it plays the dawn scene.
/// </remarks>
public static class Prologue
{

    /// <summary>Set in P-04 when you warn the Soul-Bound about crowns. It opens an answer at the east gate (A1-C4-06), and A1-C6-04 reads it.</summary>
    public const string SbWarned = "sb-warned-p";

    /// <summary>Set when the Prologue ends and you're arriving at Questeria's harbor.</summary>
    public const string Done = "prologue-done";

    /// <summary>Set by the lookout's bell: the sea-wraiths are coming over the rail.</summary>
    public const string WraithsSighted = "wraiths-sighted";

    /// <summary>The sea-wraiths are beaten and gone from the deck.</summary>
    public const string WraithsBeaten = "wraiths-beaten";
}
