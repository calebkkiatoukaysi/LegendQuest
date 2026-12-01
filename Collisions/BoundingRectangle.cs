namespace LegendQuest.Collisions;

/// <summary>
/// An axis-aligned bounding rectangle, done the way the collision tutorial does it.
/// </summary>
/// <remarks>Used for feet, walls and prop footprints. Copied from The Black Box.</remarks>
public struct BoundingRectangle
{
    /// <summary>The left edge, in world pixels.</summary>
    public float X;

    /// <summary>The top edge, in world pixels.</summary>
    public float Y;

    /// <summary>Width in world pixels.</summary>
    public float Width;

    /// <summary>Height in world pixels.</summary>
    public float Height;

    /// <summary>The left edge.</summary>
    public float Left => X;

    /// <summary>The right edge.</summary>
    public float Right => X + Width;

    /// <summary>The top edge.</summary>
    public float Top => Y;

    /// <summary>The bottom edge.</summary>
    public float Bottom => Y + Height;

    /// <summary>Makes a rectangle from its top-left corner and size, in world pixels.</summary>
    public BoundingRectangle(float x, float y, float width, float height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Whether this rectangle overlaps another.</summary>
    /// <returns>True if they touch or overlap.</returns>
    public bool CollidesWith(BoundingRectangle other) => CollisionHelper.Collides(this, other);
}
