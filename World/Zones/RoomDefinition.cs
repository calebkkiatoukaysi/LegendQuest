using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// One room of a zone, read from its zone file: a side-on painted scene you walk along, with its
/// floor band, tile strip, exits, and everything placed in it.
/// </summary>
/// <remarks>
/// Data only, in world pixels. The file is in canvas pixels and ZoneLoader divides by Zoom
/// (ZoneCatalog.RoomScale times People) once, so walkers, props and reaches keep the numbers they
/// had on the maps. A room is Height tall and Width wide and doesn't change after loading, except
/// that ZoneCatalog fills in the arrival room for exits into other zones once every zone is read.
/// </remarks>
public sealed class RoomDefinition
{
    /// <summary>Id in the zone file, unique in its zone. Saves store it with the zone in Visited.</summary>
    public required string Id { get; init; }

    /// <summary>The zone it's in.</summary>
    public required string ZoneId { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>Where its painted layers are under Content/Rooms: zone/room unless the file says otherwise.</summary>
    public required string Paint { get; init; }

    /// <summary>Whether it's a street (with sky and parallax) or an interior.</summary>
    public required RoomKind Kind { get; init; }

    /// <summary>Width in world pixels.</summary>
    public required float Width { get; init; }

    /// <summary>
    /// How many times bigger than the painting's scale people are drawn: 1, or what the zone file
    /// says (people = 1.5 indoors). The room is shown that much more zoomed in and its painting
    /// drawn that much smaller in the world, so the painting looks the same and everyone in it
    /// comes out bigger.
    /// </summary>
    public required float People { get; init; }

    /// <summary>Screen pixels per world pixel, which is also canvas pixels per world pixel: RoomScale times People. Always whole. The camera locks to it.</summary>
    public int Zoom => (int)MathF.Round(ZoneCatalog.RoomScale * People);

    /// <summary>Height in world pixels: the 900 canvas pixels of the painting.</summary>
    public float Height => ZoneCatalog.RoomHeight / People;

    /// <summary>The floor band where feet can stand: a simple polygon, last point joined to the first.</summary>
    public required IReadOnlyList<Vector2> Floor { get; init; }

    /// <summary>Ellipses on the floor that feet can't enter.</summary>
    public required IReadOnlyList<RoomBlock> Blocks { get; init; }

    /// <summary>Left edge of the fight area, in world pixels.</summary>
    public required float FightLeft { get; init; }

    /// <summary>Right edge of the fight area.</summary>
    public required float FightRight { get; init; }

    /// <summary>Its tile strip.</summary>
    public required TileLayers Tiles { get; init; }

    /// <summary>How far down the room the tile strip starts, in world pixels. An interior's starts at the top, with the back wall.</summary>
    public required float TilesTop { get; init; }

    /// <summary>Props standing in its painted layers.</summary>
    public required IReadOnlyList<RoomScenery> Scenery { get; init; }

    /// <summary>Small moving things in it.</summary>
    public required IReadOnlyList<RoomLife> Life { get; init; }

    /// <summary>Whether it's dark, meaning darkness is drawn over it with the lights cut out.</summary>
    public required bool Dark { get; init; }

    /// <summary>Light everywhere in a dark room, from 0 (none) to 1 (as if not dark).</summary>
    public required float Ambient { get; init; }

    /// <summary>Light color, like a map's tint. White unless the file says otherwise.</summary>
    public required Color Tint { get; init; }

    /// <summary>Its states and the flag that turns each on (when protectorate = act3). Read and stored for the acts that use them.</summary>
    public required IReadOnlyDictionary<string, string> States { get; init; }

    /// <summary>Arrival points by name. Spawn names are unique in the zone, so a name also identifies the room.</summary>
    public required IReadOnlyDictionary<string, MapSpawn> Spawns { get; init; }

    /// <summary>Ends and stairs that lead somewhere.</summary>
    /// <remarks>Settable inside World only so ZoneCatalog can fill in the arrival room for exits into other zones.</remarks>
    public IReadOnlyList<RoomExit> Exits { get; internal set; } = Array.Empty<RoomExit>();

    /// <summary>Its doors.</summary>
    /// <remarks>Settable inside World for the same reason as Exits.</remarks>
    public IReadOnlyList<RoomDoor> Doors { get; internal set; } = Array.Empty<RoomDoor>();

    /// <summary>Everyone in it who isn't in the party, plus creatures.</summary>
    public required IReadOnlyList<MapNpc> Npcs { get; init; }

    /// <summary>Strips that do something when you walk into them. Each spans the floor's full depth.</summary>
    public required IReadOnlyList<MapTrigger> Triggers { get; init; }

    /// <summary>Chests, signs, levers and waypoints.</summary>
    public required IReadOnlyList<MapInteractable> Things { get; init; }

    /// <summary>Props on its floor or hung on its back wall.</summary>
    public required IReadOnlyList<MapProp> Props { get; init; }

    /// <summary>Light pools that don't come from a prop.</summary>
    public required IReadOnlyList<MapLight> Lights { get; init; }

    /// <summary>Where people waiting to join the party stand, in order.</summary>
    public required IReadOnlyList<MapCamp> Camp { get; init; }

    /// <summary>Conversations that play by themselves while you're here, once their flags allow.</summary>
    public required IReadOnlyList<MapScene> Scenes { get; init; }

    /// <summary>Where a point in the zone file's canvas pixels is in this room, in world pixels. For feet placed in code, like field foes.</summary>
    /// <param name="canvas">The point in canvas pixels, as a zone file would write it.</param>
    public Vector2 Place(Vector2 canvas) => canvas / Zoom;

    /// <summary>The back of the floor band at x: the smallest y on its edge there. Doors stand on it.</summary>
    /// <param name="x">Position along the room in world pixels. Past either end, uses that end.</param>
    public float BackEdgeAt(float x) => EdgeAt(x, back: true);

    /// <summary>The front of the floor band at x: the largest y on its edge there.</summary>
    /// <param name="x">Position along the room in world pixels. Past either end, uses that end.</param>
    public float FrontEdgeAt(float x) => EdgeAt(x, back: false);

    /// <summary>Whether feet can stand here: inside the floor band and outside every block.</summary>
    /// <param name="feet">The point in world pixels.</param>
    public bool OnFloor(Vector2 feet)
    {
        if (!Inside(Floor, feet)) return false;
        foreach (RoomBlock block in Blocks)
            if (block.Contains(feet)) return false;
        return true;
    }

    /// <summary>Whether a point is inside a polygon, using the even-odd rule. A point on an edge counts as inside.</summary>
    /// <param name="polygon">The polygon, last point joined to the first.</param>
    /// <param name="point">The point.</param>
    internal static bool Inside(IReadOnlyList<Vector2> polygon, Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            Vector2 a = polygon[i], b = polygon[j];
            if (OnSegment(a, b, point)) return true;
            if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < a.X + (point.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y))
                inside = !inside;
        }
        return inside;
    }

    /// <summary>Whether a point lies on the segment from a to b.</summary>
    private static bool OnSegment(Vector2 a, Vector2 b, Vector2 point)
    {
        const float Slack = 0.001f;
        float cross = (b.X - a.X) * (point.Y - a.Y) - (b.Y - a.Y) * (point.X - a.X);
        return MathF.Abs(cross) <= Slack
            && point.X >= MathF.Min(a.X, b.X) - Slack && point.X <= MathF.Max(a.X, b.X) + Slack
            && point.Y >= MathF.Min(a.Y, b.Y) - Slack && point.Y <= MathF.Max(a.Y, b.Y) + Slack;
    }

    /// <summary>The smallest or largest y where a vertical line at x meets the floor edge.</summary>
    private float EdgeAt(float x, bool back)
    {
        float left = float.MaxValue, right = float.MinValue;
        foreach (Vector2 point in Floor)
        {
            left = MathF.Min(left, point.X);
            right = MathF.Max(right, point.X);
        }
        x = Math.Clamp(x, left, right);

        float best = back ? float.MaxValue : float.MinValue;
        for (int i = 0, j = Floor.Count - 1; i < Floor.Count; j = i++)
        {
            Vector2 a = Floor[j], b = Floor[i];
            if (x < MathF.Min(a.X, b.X) || x > MathF.Max(a.X, b.X)) continue;

            // A vertical edge meets the line along its whole length; its ends are the two candidates.
            float y0, y1;
            if (a.X == b.X) (y0, y1) = (a.Y, b.Y);
            else y0 = y1 = a.Y + (x - a.X) / (b.X - a.X) * (b.Y - a.Y);
            best = back ? MathF.Min(best, MathF.Min(y0, y1)) : MathF.Max(best, MathF.Max(y0, y1));
        }
        return best;
    }
}
