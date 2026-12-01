using Microsoft.Xna.Framework;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// A door, gate, arch or stair in a room's painting: a box on the back edge of the floor, with a
/// badge over it showing what's inside.
/// </summary>
/// <remarks>Its destination works like a RoomExit's: another room or zone, Back, or nowhere while locked.</remarks>
/// <param name="Id">Id in the zone file, unique in its zone.</param>
/// <param name="Area">Its box in world pixels, bottom on the floor's back edge.</param>
/// <param name="Badge">The badge over it.</param>
/// <param name="Name">The plaque text.</param>
/// <param name="ToZone">Destination zone (this one, for another room in it), RoomExit.Back, or null while locked.</param>
/// <param name="ToRoom">Destination room, or null for Back or locked.</param>
/// <param name="ToSpawn">Destination spawn, or null for Back or locked.</param>
/// <param name="LockedWhy">Why it won't open, or null if it will.</param>
/// <param name="Presence">When it's there.</param>
public sealed record RoomDoor(string Id, BoundingRectangle Area, BadgeKind Badge, string Name,
    string ToZone, string ToRoom, string ToSpawn, string LockedWhy, MapPresence Presence)
{
    /// <summary>Middle of its bottom edge: where you stand to go through.</summary>
    public Vector2 Foot => new(Area.X + Area.Width / 2f, Area.Bottom);
}
