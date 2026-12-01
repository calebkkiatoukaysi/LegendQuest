using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// An ellipse on a room's floor that feet can't enter: a fountain, a well, a hole.
/// </summary>
/// <param name="Centre">Its center, in world pixels.</param>
/// <param name="Radii">Its horizontal and depth radii, in world pixels.</param>
public sealed record RoomBlock(Vector2 Centre, Vector2 Radii)
{
    /// <summary>Whether a point is inside it.</summary>
    /// <param name="point">The point in world pixels.</param>
    public bool Contains(Vector2 point)
    {
        float x = (point.X - Centre.X) / Radii.X, y = (point.Y - Centre.Y) / Radii.Y;
        return x * x + y * y < 1f;
    }
}
