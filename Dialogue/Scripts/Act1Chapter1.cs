namespace LegendQuest.Dialogue.Scripts;

/// <summary>
/// Act 1, Chapter 1, "Saltwind Welcome": the Red Gulls on the docks, Captain Hale, and the quest
/// board in the Lantern Market.
/// </summary>
/// <remarks>
/// A1-C1-01 and A1-C1-02 are compiled from Story/04-script-prologue-act1.md into StoryPrologueAct1.
/// This class holds their flag names and Fennick's follow-up line. A1-C1-01 is two conversations
/// around the Red Gulls fight (EncounterCatalog's a1-c1-01-gulls). Every path ends with Grell
/// sending the thugs at you. The flags update the docks: the thugs leave once beaten, Grell once
/// he's dealt with, and the Watch shows up.
/// </remarks>
public static class Act1Chapter1
{

    /// <summary>The Red Gulls are beaten. The thugs leave the docks.</summary>
    public const string GullsBeaten = "red-gulls-beaten";

    /// <summary>Grell has been dealt with one way or another. He leaves the docks.</summary>
    public const string GrellGone = "grell-gone";

    /// <summary>Set in A1-C1-01 when the Soul-Bound kicks Grell into the harbor.</summary>
    public const string DockCruelty = "sb-dock-cruelty";

    /// <summary>Set in A1-C1-01 when you talk the thugs into giving Tomas's basket back. Tomas tells Captain Hale afterwards.</summary>
    public const string TalkedDown = "gulls-talked-down";

    /// <summary>The docks scene is over.</summary>
    public const string DocksDone = "a1-c1-01";

    /// <summary>The quest board has been read and the Mirewood contract taken.</summary>
    public const string BoardRead = "a1-c1-02";

    /// <summary>Fennick after the contract is taken.</summary>
    public static readonly DialogueScript FennickAfter = new()
    {
        Id = "a1-c1-02-after",
        With = "fennick",
        Needs = new[] { BoardRead },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "fennick", Line = "Still here? City gate, old road, east. Bring yourselves back along with the proof." },
        },
    };
}
