using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// A* over a NavGrid: the shortest path between two points, or to anywhere close enough.
/// </summary>
/// <remarks>
/// Standard A*, not from a tutorial. Eight directions, but never diagonally past a blocked cell's
/// corner, since the feet would catch. A straight step costs 1 and a diagonal √2, so paths look
/// natural. The heuristic is octile distance, which never overestimates, so the path is the
/// shortest. The open list is a BinaryHeap. The cell path is then straightened wherever the feet
/// could walk a straight line, so you don't zigzag across open floor. The grid is a room's floor in
/// small cells; everything here is in grid cells.
/// </remarks>
public static class Pathfinder
{
    /// <summary>Cost of a diagonal step.</summary>
    private static readonly float Diagonal = MathF.Sqrt(2f);

    /// <summary>The eight steps from a cell: four straight ones first, then the diagonals.</summary>
    private static readonly Point[] Steps =
    {
        new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
        new(1, 1), new(-1, 1), new(1, -1), new(-1, -1),
    };

    /// <summary>Finds a path from one point to another, or to within reach of it.</summary>
    /// <param name="grid">The walkable grid.</param>
    /// <param name="from">Current foot position, in world pixels.</param>
    /// <param name="to">Destination, in world pixels.</param>
    /// <param name="reach">How close is close enough, in world pixels. 0 means its cell, which must be walkable.</param>
    /// <returns>The points to walk through in order, not counting the start; or null if there's no path or you're off the grid.</returns>
    public static List<Vector2> Find(NavGrid grid, Vector2 from, Vector2 to, float reach)
    {
        Point start = grid.CellOf(from), target = grid.CellOf(to);
        if (start.X < 0 || start.Y < 0 || start.X >= grid.Width || start.Y >= grid.Height) return null;
        if (reach <= 0f && !grid.IsWalkable(target)) return null;

        bool Arrived(Point cell) => reach <= 0f ? cell == target : Vector2.Distance(grid.MiddleOf(cell), to) <= reach;
        float Guess(Point cell)
        {
            int dx = Math.Abs(cell.X - target.X), dy = Math.Abs(cell.Y - target.Y);
            float octile = Math.Max(dx, dy) + (Diagonal - 1f) * Math.Min(dx, dy);
            return MathF.Max(0f, octile - reach / grid.CellSize);
        }

        int width = grid.Width, height = grid.Height;
        var cost = new float[width * height];
        var came = new int[width * height];
        var closed = new bool[width * height];
        Array.Fill(cost, float.MaxValue);

        var open = new BinaryHeap<Point>();
        cost[start.Y * width + start.X] = 0f;
        came[start.Y * width + start.X] = -1;
        open.Push(start, Guess(start));

        while (open.Count > 0)
        {
            Point cell = open.Pop();
            int here = cell.Y * width + cell.X;
            if (closed[here]) continue;
            closed[here] = true;

            if (Arrived(cell)) return Smooth(grid, from, Walk(came, here, width));

            for (int i = 0; i < Steps.Length; i++)
            {
                Point step = Steps[i];
                var next = new Point(cell.X + step.X, cell.Y + step.Y);
                if (!grid.IsWalkable(next)) continue;

                // No corner cutting: a diagonal needs both straight cells next to it clear.
                bool diagonal = step.X != 0 && step.Y != 0;
                if (diagonal && (!grid.IsWalkable(new Point(cell.X + step.X, cell.Y)) || !grid.IsWalkable(new Point(cell.X, cell.Y + step.Y))))
                    continue;

                int there = next.Y * width + next.X;
                float through = cost[here] + (diagonal ? Diagonal : 1f);
                if (closed[there] || through >= cost[there]) continue;

                cost[there] = through;
                came[there] = here;
                open.Push(next, through + Guess(next));
            }
        }

        return null;
    }

    /// <summary>Follows the came-from links back from the end, then reverses the list.</summary>
    private static List<Point> Walk(int[] came, int end, int width)
    {
        var cells = new List<Point>();
        for (int i = end; i >= 0; i = came[i]) cells.Add(new Point(i % width, i / width));
        cells.Reverse();
        return cells;
    }

    /// <summary>Straightens a cell path: from each point, skip to the furthest point ahead the feet could walk straight to.</summary>
    private static List<Vector2> Smooth(NavGrid grid, Vector2 from, List<Point> cells)
    {
        var points = new List<Vector2>();
        Vector2 at = from;
        int i = 0;

        while (i < cells.Count - 1)
        {
            int furthest = i + 1;
            for (int j = cells.Count - 1; j > i + 1; j--)
            {
                if (grid.LineClear(at, grid.MiddleOf(cells[j])))
                {
                    furthest = j;
                    break;
                }
            }

            at = grid.MiddleOf(cells[furthest]);
            points.Add(at);
            i = furthest;
        }

        // Already in the end cell, so just go to its center.
        if (points.Count == 0) points.Add(grid.MiddleOf(cells[^1]));
        return points;
    }
}
