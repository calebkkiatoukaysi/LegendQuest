namespace LegendQuest.Collisions;

/// <summary>
/// All the collision tests in one place. Same layout as the collision tutorial.
/// </summary>
/// <remarks>Only rectangles for now. The circle from The Black Box can come back when something round needs it.</remarks>
public static class CollisionHelper
{
    /// <summary>Whether two rectangles overlap. They miss if one is fully to one side of the other.</summary>
    /// <returns>True if they touch or overlap.</returns>
    public static bool Collides(BoundingRectangle a, BoundingRectangle b)
    {
        return !(a.Right < b.Left
            || a.Left > b.Right
            || a.Bottom < b.Top
            || a.Top > b.Bottom);
    }
}
