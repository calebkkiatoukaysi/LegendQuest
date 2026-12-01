using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// Something on a map you walk up to and use: a chest, door, lever, sign or waypoint stone.
/// </summary>
/// <remarks>
/// Data only, like the rest of a RoomDefinition. Whether it's open, pulled or found is in the save,
/// and WorldState reads and changes that. Only the settings its kind uses are set; the loader
/// rejects the rest.
/// </remarks>
public sealed class MapInteractable
{
    /// <summary>How close your feet must be to its base to use it, in art pixels. A tile and a half.</summary>
    private const float UseReach = 24f;

    /// <summary>Use range for doors. Further, since a door is two tiles wide and its base point is in the middle.</summary>
    private const float DoorReach = 30f;

    /// <summary>Use range for signs. Further than a chest, since you can read from a distance.</summary>
    private const float ReadReach = 36f;

    /// <summary>Where you stand when arriving at a waypoint: a tile to its right and slightly in front, so you're drawn over it.</summary>
    private static readonly Vector2 BesideOffset = new(Tilemap.TileSize, 2f);

    /// <summary>What kind of thing it is.</summary>
    public required InteractableKind Kind { get; init; }

    /// <summary>Id in the map file. Saves track it by this and the map id.</summary>
    public required string Id { get; init; }

    /// <summary>Middle of its bottom edge in world pixels, same as a prop.</summary>
    public required Vector2 Foot { get; init; }

    /// <summary>Its look. Everything except a sign has two images: closed and open, or up and down.</summary>
    public required PropDefinition Look { get; init; }

    /// <summary>When it's there.</summary>
    public MapPresence Presence { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>Chests: gold inside.</summary>
    public int Gold { get; init; }

    /// <summary>Chests: items inside by ItemCatalog id, one entry per item, so the same id twice means two. Empty for anything else.</summary>
    public IReadOnlyList<string> Items { get; init; } = Array.Empty<string>();

    /// <summary>Doors: whether it's locked. Stays locked until there are keys and checks to open it.</summary>
    public bool Locked { get; init; }

    /// <summary>Levers: the flag it sets and clears. Doors: the flag that opens it, so it can't be opened by hand.</summary>
    public string Flag { get; init; }

    /// <summary>Signs: the text.</summary>
    public string Text { get; init; }

    /// <summary>How close your feet must be to its base to use it, in art pixels.</summary>
    public float Reach => Kind switch
    {
        InteractableKind.Sign => ReadReach,
        InteractableKind.Door => DoorReach,
        _ => UseReach,
    };

    /// <summary>The action word shown next to its name when you're in range.</summary>
    public string Prompt => Kind switch
    {
        InteractableKind.Lever => "PULL",
        InteractableKind.Sign => "READ",
        InteractableKind.Waypoint => "TRAVEL",
        _ => "OPEN",
    };

    /// <summary>Where fast travel puts you: beside it, not in front of it.</summary>
    public Vector2 Beside => Foot + BesideOffset;
}
