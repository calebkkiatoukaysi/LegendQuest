using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// One place in the world, read from its zone file: a chain of side-on rooms, its name, its world
/// map position, and its music.
/// </summary>
/// <remarks>
/// A zone keeps its old tile map's id and every id the map's objects had, so a save's zone/id keys
/// (what's been opened, triggered and found) still mean the same thing. Legacy records which old
/// map tiles each room came from, which is how an old save finds its room.
/// </remarks>
public sealed class ZoneDefinition
{
    /// <summary>Id used by saves and other zones. Must match the file name.</summary>
    public required string Id { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>World map position in map screen pixels, or null if it's not on the map (inside a building, or at sea).</summary>
    public required Point? World { get; init; }

    /// <summary>The music track for this zone.</summary>
    public required Track Music { get; init; }

    /// <summary>The region its random encounters come from (08 §3), or null for none.</summary>
    public required string Region { get; init; }

    /// <summary>Danger meter increase per room entered. Towns and interiors are 0 and never roll.</summary>
    public required int Danger { get; init; }

    /// <summary>Its rooms, left to right as in the file.</summary>
    public required IReadOnlyList<RoomDefinition> Rooms { get; init; }

    /// <summary>Which old map tiles each room came from: a rectangle in old tiles, and the room.</summary>
    public required IReadOnlyList<(Rectangle OldTiles, string Room)> Legacy { get; init; }

    /// <summary>Gets one of its rooms by id.</summary>
    /// <param name="id">The room id.</param>
    /// <returns>The room, or null if there isn't one with that id.</returns>
    public RoomDefinition Room(string id)
    {
        foreach (RoomDefinition room in Rooms)
            if (room.Id == id) return room;
        return null;
    }

    /// <summary>The room a spawn is in.</summary>
    /// <param name="spawn">The spawn name.</param>
    /// <returns>The room, or null if no room has that spawn.</returns>
    public RoomDefinition RoomOfSpawn(string spawn)
    {
        foreach (RoomDefinition room in Rooms)
            if (spawn is not null && room.Spawns.ContainsKey(spawn)) return room;
        return null;
    }
}
