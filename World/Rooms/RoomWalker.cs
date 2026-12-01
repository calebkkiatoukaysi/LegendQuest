using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// Walking in a side-on room: where feet can stand on the floor band, moving along it, mouse and
/// follower paths, and finding places to stand.
/// </summary>
/// <remarks>
/// <para>
/// Feet are a point on the floor with a small box over it, same as on the tile maps. The point has
/// to stay on the floor (inside the band, outside its ellipses), and the box has to stay out of the
/// footprints of anything standing in the room: props, closed doors, and anyone standing still.
/// Movement goes one axis at a time like The Black Box's lobby: a footprint pushes the feet back
/// out against its edge, and a step that would leave the floor becomes a slide along the edge by
/// checking a little to each side for floor. So walking into a sloped back edge or around a
/// fountain slides you along instead of stopping you.
/// </para>
/// <para>
/// Paths use a NavGrid of the room in Cell-sized cells. A cell is walkable if its center is on the
/// floor and no footprint, grown by the feet box, covers it. Growing the footprints keeps a path's
/// feet clear of them, so a straight line only needs checking along itself, not to each side.
/// Not from a tutorial.
/// </para>
/// </remarks>
public sealed class RoomWalker
{
    /// <summary>Path grid cell size in world pixels: 32 canvas pixels, so a band is a few dozen cells deep.</summary>
    public const float Cell = 8f;

    /// <summary>The feet box in world pixels, used for collision. Narrower than a person so two can pass in the band.</summary>
    public static readonly Vector2 FeetSize = new(10f, 4f);

    /// <summary>Gap left between feet and a footprint. The tutorial's rectangles count touching as colliding, so it can't be exactly 0.</summary>
    private const float CollisionGap = 0.01f;

    /// <summary>How far to each side of an off-floor step to look for floor to slide onto, as a fraction of the step, and how many tries. A slope steeper than this stops you.</summary>
    private const float SlideReach = 1.5f;
    private const int SlideTries = 4;

    /// <summary>How far inside the floor edge a point moved back onto it goes, in world pixels.</summary>
    private const float EdgeInset = 0.5f;

    /// <summary>How many cells around a non-path point to search for a path cell.</summary>
    private const int AimSearch = 2;

    /// <summary>Extra distance weight for spots deeper or nearer versus along the floor when spreading people around someone, so they line up along the room.</summary>
    private const float DepthWeight = 2f;

    /// <summary>How many tries a stroll gets to land on the floor before staying home.</summary>
    private const int StrollTries = 6;

    /// <summary>Minimum stroll distance from home as a fraction of the range, so a stroll is a walk and not a shuffle.</summary>
    private const float StrollLeast = 0.3f;

    /// <summary>Max stroll depth change as a fraction of the range. The floor is shallow, so strolls go along it.</summary>
    public const float StrollDepth = 0.15f;

    private readonly RoomDefinition _room;
    private readonly NavGrid _nav;
    private readonly bool[,] _floor;
    private readonly List<BoundingRectangle> _standing = new();

    /// <summary>Where the floor starts and ends across the room, in world pixels.</summary>
    private readonly float _left;
    private readonly float _right;

    /// <summary>Lays the path grid over a room's floor. Nothing is standing on it until Rebuild.</summary>
    /// <param name="room">The room.</param>
    public RoomWalker(RoomDefinition room)
    {
        _room = room;

        int width = (int)MathF.Ceiling(room.Width / Cell), height = (int)MathF.Ceiling(ZoneCatalog.RoomHeight / Cell);
        _floor = new bool[width, height];
        var grid = new NavGrid(width, height, Cell, Vector2.Zero, 0f, cell => !_floor[cell.X, cell.Y]);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                _floor[x, y] = room.OnFloor(grid.MiddleOf(new Point(x, y)));
        _nav = grid;
        _nav.Build(Array.Empty<BoundingRectangle>());

        _left = float.MaxValue;
        _right = float.MinValue;
        foreach (Vector2 point in room.Floor)
        {
            _left = MathF.Min(_left, point.X);
            _right = MathF.Max(_right, point.X);
        }
    }

    /// <summary>The feet box with the feet at a point: FeetSize wide, extending up from the point.</summary>
    /// <param name="feet">The point in world pixels.</param>
    public static BoundingRectangle FeetAt(Vector2 feet) =>
        new(feet.X - FeetSize.X / 2f, feet.Y - FeetSize.Y, FeetSize.X, FeetSize.Y);

    /// <summary>Sets what's standing in the room, which nobody walks through and paths go around. Cheap enough to redo whenever a door opens or someone comes or goes.</summary>
    /// <param name="standing">Footprints of everything standing still: props, closed doors, and people who don't move.</param>
    public void Rebuild(IEnumerable<BoundingRectangle> standing)
    {
        _standing.Clear();
        _standing.AddRange(standing);

        var grown = new List<BoundingRectangle>(_standing.Count);
        foreach (BoundingRectangle footprint in _standing)
            grown.Add(new BoundingRectangle(footprint.X - FeetSize.X / 2f, footprint.Y, footprint.Width + FeetSize.X, footprint.Height + FeetSize.Y));
        _nav.Build(grown);
    }

    /// <summary>Whether feet can stand at a point: on the floor and clear of everything standing.</summary>
    /// <param name="feet">The point in world pixels.</param>
    public bool Fits(Vector2 feet) => _room.OnFloor(feet) && Clear(feet, null);

    /// <summary>Moves feet one step, across then in depth, pushed out of anything they hit and slid along the floor edge.</summary>
    /// <remarks>Feet that start off the floor (put there by a scene) move freely until they're back on it, so nobody gets stuck.</remarks>
    /// <param name="from">Current feet position, in world pixels.</param>
    /// <param name="step">Movement, in world pixels.</param>
    /// <param name="avoid">One extra box they can't walk into, or null. Followers use it to stay out of your feet.</param>
    /// <returns>The new position.</returns>
    public Vector2 Move(Vector2 from, Vector2 step, BoundingRectangle? avoid)
    {
        Vector2 at = from;
        if (step.X != 0f) at = Step(at, new Vector2(step.X, 0f), avoid);
        if (step.Y != 0f) at = Step(at, new Vector2(0f, step.Y), avoid);
        return at;
    }

    /// <summary>Finds a path along the floor around everything standing, to a point or to within reach of it.</summary>
    /// <param name="from">Current feet position, in world pixels.</param>
    /// <param name="to">Destination.</param>
    /// <param name="reach">How close is close enough, in world pixels. 0 means the point itself, or as close as a path gets if the feet don't fit there.</param>
    /// <returns>The points to walk through in order, not counting the start; or null if there's no path.</returns>
    public List<Vector2> FindPath(Vector2 from, Vector2 to, float reach)
    {
        if (reach > 0f) return Pathfinder.Find(_nav, from, to, reach);
        if (PathCellNear(to) is not Vector2 aim) return null;

        List<Vector2> path = Pathfinder.Find(_nav, from, aim, 0f);
        if (path is not null && Fits(to)) path[^1] = to;
        return path;
    }

    /// <summary>The nearest floor point: the point itself if on the floor, else straight up or down onto the band, else the center of the nearest floor cell.</summary>
    /// <param name="point">The point in world pixels.</param>
    public Vector2 NearestOnFloor(Vector2 point)
    {
        if (_room.OnFloor(point)) return point;

        float x = Math.Clamp(point.X, _left + EdgeInset, _right - EdgeInset);
        float back = _room.BackEdgeAt(x) + EdgeInset, front = _room.FrontEdgeAt(x) - EdgeInset;
        var onto = new Vector2(x, MathF.Max(back, MathF.Min(point.Y, front)));
        if (_room.OnFloor(onto)) return onto;

        // In a fountain, or around a bend in the band.
        Vector2 best = onto;
        float nearest = float.MaxValue;
        for (int y = 0; y < _nav.Height; y++)
        {
            for (int column = 0; column < _nav.Width; column++)
            {
                if (!_floor[column, y]) continue;
                Vector2 middle = _nav.MiddleOf(new Point(column, y));
                float distance = Vector2.DistanceSquared(middle, point);
                if (distance >= nearest) continue;
                nearest = distance;
                best = middle;
            }
        }
        return best;
    }

    /// <summary>Spots for people to stand around someone: on the floor, clear of everything, spaced from them and each other. Nearest first, behind before in front, along the room before deeper or nearer.</summary>
    /// <param name="at">Their position, in world pixels.</param>
    /// <param name="spacing">Spacing in world pixels.</param>
    /// <param name="count">Number of spots.</param>
    /// <param name="facing">Their facing, so spots go behind them. Only left and right matter.</param>
    /// <param name="taken">Spots already taken, which new ones also keep spacing from, or null.</param>
    /// <returns>Count spots; any that don't fit are on the point itself.</returns>
    public List<Vector2> SpotsNear(Vector2 at, float spacing, int count, Direction facing, IEnumerable<Vector2> taken = null)
    {
        float ahead = facing switch { Direction.Left => -1f, Direction.Right => 1f, _ => 0f };
        float Nearness(Vector2 spot)
        {
            Vector2 to = spot - at;
            return MathF.Abs(to.X) + MathF.Abs(to.Y) * DepthWeight + (to.X * ahead > 0f ? spacing * 2f : 0f);
        }

        // Every free cell close enough along the room that they'd all fit in a line on either side.
        float across = spacing * (count + 2);
        Point first = _nav.CellOf(new Vector2(at.X - across, 0f)), last = _nav.CellOf(new Vector2(at.X + across, 0f));
        var found = new List<Vector2>();
        for (int y = 0; y < _nav.Height; y++)
        {
            for (int x = Math.Max(first.X, 0); x <= Math.Min(last.X, _nav.Width - 1); x++)
            {
                var cell = new Point(x, y);
                if (_nav.IsWalkable(cell)) found.Add(_nav.MiddleOf(cell));
            }
        }
        found.Sort((a, b) => Nearness(a).CompareTo(Nearness(b)));

        var kept = new List<Vector2> { at };
        if (taken is not null) kept.AddRange(taken);
        var spots = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
        {
            Vector2 spot = at;
            foreach (Vector2 middle in found)
            {
                if (!kept.TrueForAll(other => Vector2.Distance(other, middle) >= spacing)) continue;
                spot = middle;
                break;
            }
            kept.Add(spot);
            spots.Add(spot);
        }
        return spots;
    }

    /// <summary>A spot to stroll to from home: mostly along the room, a little deeper or nearer, on the floor and clear.</summary>
    /// <param name="home">Their home spot, in world pixels.</param>
    /// <param name="range">Max stroll distance, in world pixels.</param>
    /// <param name="random">Their own Random, so they stroll the same every time.</param>
    /// <returns>The destination, or home if StrollTries found nothing.</returns>
    public Vector2 Stroll(Vector2 home, float range, Random random)
    {
        for (int i = 0; i < StrollTries; i++)
        {
            float across = range * (StrollLeast + (1f - StrollLeast) * (float)random.NextDouble()) * (random.Next(2) == 0 ? -1f : 1f);
            float deeper = range * StrollDepth * ((float)random.NextDouble() * 2f - 1f);
            Vector2 to = home + new Vector2(across, deeper);
            if (Fits(to)) return to;
        }
        return home;
    }

    /// <summary>Moves feet one step on one axis: out of anything hit, and along the floor edge if the step would leave it.</summary>
    private Vector2 Step(Vector2 from, Vector2 step, BoundingRectangle? avoid)
    {
        Vector2 to = PushOut(from + step, step, avoid);
        if (!_room.OnFloor(from) || _room.OnFloor(to)) return to;

        Vector2 side = step.X != 0f ? Vector2.UnitY : Vector2.UnitX;
        float reach = step.Length() * SlideReach;
        for (int i = 1; i <= SlideTries; i++)
        {
            Vector2 by = side * (reach * i / SlideTries);
            if (_room.OnFloor(to + by) && Clear(to + by, avoid)) return to + by;
            if (_room.OnFloor(to - by) && Clear(to - by, avoid)) return to - by;
        }
        return from;
    }

    /// <summary>Pushes the feet back out of anything they walked into on a step, right against its edge.</summary>
    private Vector2 PushOut(Vector2 at, Vector2 step, BoundingRectangle? avoid)
    {
        foreach (BoundingRectangle solid in Solids(avoid))
        {
            if (!FeetAt(at).CollidesWith(solid)) continue;

            if (step.X > 0f) at.X = solid.Left - FeetSize.X / 2f - CollisionGap;
            else if (step.X < 0f) at.X = solid.Right + FeetSize.X / 2f + CollisionGap;
            else if (step.Y > 0f) at.Y = solid.Top - CollisionGap;
            else at.Y = solid.Bottom + FeetSize.Y + CollisionGap;
        }
        return at;
    }

    /// <summary>Whether the feet box at a point is clear of everything standing, plus an extra box if given.</summary>
    private bool Clear(Vector2 feet, BoundingRectangle? avoid)
    {
        BoundingRectangle box = FeetAt(feet);
        foreach (BoundingRectangle solid in Solids(avoid))
            if (box.CollidesWith(solid)) return false;
        return true;
    }

    /// <summary>Everything standing, plus an extra box if given.</summary>
    private IEnumerable<BoundingRectangle> Solids(BoundingRectangle? avoid)
    {
        foreach (BoundingRectangle footprint in _standing) yield return footprint;
        if (avoid is BoundingRectangle extra) yield return extra;
    }

    /// <summary>Center of the path cell a point is in, or of the nearest one within AimSearch cells. Null if none.</summary>
    private Vector2? PathCellNear(Vector2 point)
    {
        Point centre = _nav.CellOf(point);
        Vector2? best = null;
        float nearest = float.MaxValue;
        for (int dy = -AimSearch; dy <= AimSearch; dy++)
        {
            for (int dx = -AimSearch; dx <= AimSearch; dx++)
            {
                var cell = new Point(centre.X + dx, centre.Y + dy);
                if (!_nav.IsWalkable(cell)) continue;

                Vector2 middle = _nav.MiddleOf(cell);
                float distance = Vector2.DistanceSquared(middle, point);
                if (distance >= nearest) continue;
                nearest = distance;
                best = middle;
            }
        }
        return best;
    }
}
