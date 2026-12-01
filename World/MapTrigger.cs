using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// A rectangle on a map that does something when you walk into it.
/// </summary>
/// <remarks>
/// It can show a line, set a flag, start a conversation, or start party banter while you keep
/// walking. Starting fights will use this too later.
/// </remarks>
/// <param name="Id">Id in the map file. One-time triggers are saved as used under this.</param>
/// <param name="Area">The rectangle in world pixels.</param>
/// <param name="Once">True if it only fires once; false if it fires every time you walk in.</param>
/// <param name="Say">A line to show, or null.</param>
/// <param name="SetFlag">A flag to set, or null.</param>
/// <param name="Talk">A conversation's DialogueCatalog id, or null.</param>
/// <param name="Bark">A banter's Banters id, played over people's heads, or null.</param>
/// <param name="Mark">Whether a red "!" shows over it until it fires, for important ones.</param>
/// <param name="Presence">When it's there.</param>
public sealed record MapTrigger(string Id, BoundingRectangle Area, bool Once, string Say, string SetFlag, string Talk, string Bark, bool Mark,
    MapPresence Presence)
{
    /// <summary>Whether it only starts a banter. These wait, unused, until the banter can play.</summary>
    public bool OnlyBarks => Bark is not null && Say is null && SetFlag is null && Talk is null;
}
