namespace LegendQuest.World;

/// <summary>
/// A room exit that isn't a door: off one end of the floor, or up or down a stair.
/// </summary>
/// <remarks>
/// Leads to a spawn in another room of the zone, a spawn in another zone, back where you came in
/// (ToZone is Back), or nowhere while locked (LockedWhy is set). A locked exit is usually the twin
/// of an open one, shown until the open one's flag is set.
/// </remarks>
/// <param name="Id">Id in the zone file, unique in its zone.</param>
/// <param name="Side">Which end it's off, or which way the stair goes.</param>
/// <param name="X">Position along the room in world pixels: 0 or the room width for an end, the stair's foot for a stair.</param>
/// <param name="ToZone">Destination zone (this one, for another room in it), Back, or null while locked.</param>
/// <param name="ToRoom">Destination room, or null for Back or locked.</param>
/// <param name="ToSpawn">Destination spawn, or null for Back or locked.</param>
/// <param name="Label">Label text, or null to use the destination's name.</param>
/// <param name="LockedWhy">Why it won't let you through, or null if it will.</param>
/// <param name="Travel">Whether it opens the world map instead of going straight there.</param>
/// <param name="Presence">When it's there.</param>
public sealed record RoomExit(string Id, ExitSide Side, float X, string ToZone, string ToRoom, string ToSpawn,
    string Label, string LockedWhy, bool Travel, MapPresence Presence)
{
    /// <summary>ToZone value for an exit that goes back where you came in. This is how building exits work.</summary>
    public const string Back = "back";

    /// <summary>How close to its end of the room an edge exit triggers, in world pixels (48 canvas pixels).</summary>
    public const float EdgeReach = 12f;
}
