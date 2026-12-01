using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// Which cells of a grid over the world are walkable for the pathfinder: not solid, and not
/// covered by something standing there.
/// </summary>
/// <remarks>
/// Any square cell size and any origin; RoomWalker lays one over a room's floor band. Solid cells
/// are given when it's made (every cell whose center is off the floor), and Build adds prop and
/// people footprints on top. A footprint only blocks a cell if it covers the cell's center;
/// walking slides around the corners of the rest, same as without a path.
/// </remarks>
public class NavGrid
{
    /// <summary>How far in from a cell's edge its center area starts, as a fraction of the cell. A footprint must reach into the center to block the cell.</summary>
    private const float CoreInset = 0.25f;

    /// <summary>Sample spacing along a straight line, in world pixels.</summary>
    private const float LineStep = 4f;

    private readonly Func<Point, bool> _solid;
    private readonly bool[,] _blocked;

    /// <summary>Cells across.</summary>
    public int Width { get; }

    /// <summary>Cells down.</summary>
    public int Height { get; }

    /// <summary>Cell size in world pixels.</summary>
    public float CellSize { get; }

    /// <summary>Top left of the first cell, in world pixels.</summary>
    public Vector2 Origin { get; }

    /// <summary>Clear space needed on each side of a straight line to walk it, in world pixels.</summary>
    public float Clearance { get; }

    /// <summary>Sets up an empty grid. Build fills it in.</summary>
    /// <param name="width">Cells across.</param>
    /// <param name="height">Cells down.</param>
    /// <param name="cellSize">Cell size in world pixels.</param>
    /// <param name="origin">Top left of the first cell, in world pixels.</param>
    /// <param name="clearance">Clear space needed on each side of a straight line, in world pixels. 0 checks just the line.</param>
    /// <param name="solid">Whether a cell is never walkable, no matter what's standing where.</param>
    public NavGrid(int width, int height, float cellSize, Vector2 origin, float clearance, Func<Point, bool> solid)
    {
        Width = width;
        Height = height;
        CellSize = cellSize;
        Origin = origin;
        Clearance = clearance;
        _solid = solid;
        _blocked = new bool[width, height];
    }

    /// <summary>Works out blocked cells: the solid ones, plus any whose center a footprint covers.</summary>
    /// <remarks>Cheap enough to redo whenever a door opens or closes, or someone comes or goes.</remarks>
    /// <param name="footprints">Everything in the world that can't be walked through.</param>
    public void Build(IEnumerable<BoundingRectangle> footprints)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                _blocked[x, y] = _solid(new Point(x, y));

        float inset = CellSize * CoreInset, core = CellSize - 2f * inset;
        foreach (BoundingRectangle footprint in footprints)
        {
            Point first = CellOf(new Vector2(footprint.Left, footprint.Top));
            Point last = CellOf(new Vector2(footprint.Right, footprint.Bottom));
            for (int y = Math.Max(first.Y, 0); y <= Math.Min(last.Y, Height - 1); y++)
            {
                for (int x = Math.Max(first.X, 0); x <= Math.Min(last.X, Width - 1); x++)
                {
                    var middle = new BoundingRectangle(Origin.X + x * CellSize + inset, Origin.Y + y * CellSize + inset, core, core);
                    if (footprint.CollidesWith(middle)) _blocked[x, y] = true;
                }
            }
        }
    }

    /// <summary>Whether a cell is walkable. Cells off the grid aren't.</summary>
    public bool IsWalkable(Point cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height && !_blocked[cell.X, cell.Y];

    /// <summary>Whether feet could walk straight between two points without leaving walkable cells.</summary>
    /// <remarks>Checks along the line and on each side of it by the clearance, every few pixels.</remarks>
    /// <param name="from">Start, in world pixels.</param>
    /// <param name="to">End, in world pixels.</param>
    public bool LineClear(Vector2 from, Vector2 to)
    {
        Vector2 along = to - from;
        float length = along.Length();
        if (length < 0.001f) return IsWalkable(CellOf(from));

        along /= length;
        var side = new Vector2(-along.Y, along.X) * Clearance;

        for (float d = 0f; d <= length; d += LineStep)
        {
            Vector2 at = from + along * d;
            if (!IsWalkable(CellOf(at))) return false;
            if (Clearance > 0f && (!IsWalkable(CellOf(at + side)) || !IsWalkable(CellOf(at - side)))) return false;
        }

        return IsWalkable(CellOf(to));
    }

    /// <summary>The cell a point is in. A point off the grid gives a cell off the grid.</summary>
    /// <param name="world">The point in world pixels.</param>
    public Point CellOf(Vector2 world) =>
        new((int)MathF.Floor((world.X - Origin.X) / CellSize), (int)MathF.Floor((world.Y - Origin.Y) / CellSize));

    /// <summary>Center of a cell in world pixels.</summary>
    public Vector2 MiddleOf(Point cell) => Origin + new Vector2((cell.X + 0.5f) * CellSize, (cell.Y + 0.5f) * CellSize);
}
