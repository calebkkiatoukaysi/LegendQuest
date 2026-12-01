using System;
using System.Numerics;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// An area of the floor in world pixels: a ring, a line, a cone, or the whole room. Telegraphs show
/// it as a ground marker, and a hit lands on whoever is inside.
/// </summary>
/// <param name="Shape">The shape.</param>
/// <param name="Center">Center of a ring, apex of a cone, or start of a line.</param>
/// <param name="Radius">Radius of a ring or cone.</param>
/// <param name="To">End of a line, or a point the cone faces toward.</param>
/// <param name="Width">Width of a line, or a cone's full angle in degrees.</param>
public sealed record BattleArea(AreaKind Shape, Vector2 Center, float Radius, Vector2 To = default, float Width = 0f)
{
    /// <summary>The whole room.</summary>
    public static BattleArea Room { get; } = new(AreaKind.Room, Vector2.Zero, 0f);

    /// <summary>A ring around a point.</summary>
    public static BattleArea Ring(Vector2 center, float radius) => new(AreaKind.Ring, center, radius);

    /// <summary>A line between two points with a width.</summary>
    public static BattleArea Line(Vector2 from, Vector2 to, float width) => new(AreaKind.Line, from, 0f, to, width);

    /// <summary>A cone from a point toward another, with a radius and full angle in degrees.</summary>
    public static BattleArea Cone(Vector2 apex, Vector2 towards, float radius, float degrees) => new(AreaKind.Cone, apex, radius, towards, degrees);

    /// <summary>True if a point (someone's feet) is inside, allowing for their size.</summary>
    /// <param name="point">The point.</param>
    /// <param name="size">How far past the edge still counts (a big foe's bulk).</param>
    public bool Contains(Vector2 point, float size = 0f)
    {
        switch (Shape)
        {
            case AreaKind.Room:
                return true;
            case AreaKind.Ring:
                return Vector2.Distance(point, Center) <= Radius + size;
            case AreaKind.Line:
            {
                Vector2 along = To - Center;
                float length = along.Length();
                if (length < 0.001f) return Vector2.Distance(point, Center) <= Width / 2f + size;
                Vector2 unit = along / length;
                float t = Vector2.Dot(point - Center, unit);
                if (t < -size || t > length + size) return false;
                float off = MathF.Abs(Vector2.Dot(point - Center, new Vector2(-unit.Y, unit.X)));
                return off <= Width / 2f + size;
            }
            case AreaKind.Cone:
            {
                Vector2 offset = point - Center;
                float distance = offset.Length();
                if (distance > Radius + size) return false;
                if (distance < 0.001f) return true;
                Vector2 facing = To - Center;
                if (facing.LengthSquared() < 0.0001f) return true;
                float cos = Vector2.Dot(Vector2.Normalize(offset), Vector2.Normalize(facing));
                return cos >= MathF.Cos(Width / 2f * MathF.PI / 180f) - size / MathF.Max(distance, 1f);
            }
            default:
                return false;
        }
    }

    /// <summary>The nearest point just outside the edge from a point inside, for stepping out of a marker.</summary>
    /// <param name="from">Where they stand.</param>
    /// <param name="margin">How far past the edge to go.</param>
    public Vector2 WayOut(Vector2 from, float margin)
    {
        switch (Shape)
        {
            case AreaKind.Ring:
            {
                Vector2 away = from - Center;
                if (away.LengthSquared() < 0.01f) away = new Vector2(-1f, 0.3f);
                return Center + Vector2.Normalize(away) * (Radius + margin);
            }
            case AreaKind.Line:
            {
                Vector2 along = To - Center;
                if (along.LengthSquared() < 0.01f) along = Vector2.UnitX;
                Vector2 unit = Vector2.Normalize(along);
                var normal = new Vector2(-unit.Y, unit.X);
                float side = Vector2.Dot(from - Center, normal);
                float sign = side >= 0f ? 1f : -1f;
                return from + normal * sign * (Width / 2f + margin - MathF.Abs(side));
            }
            case AreaKind.Cone:
            {
                Vector2 away = from - Center;
                if (away.LengthSquared() < 0.01f) away = Center - To;
                return Center + Vector2.Normalize(away) * (Radius + margin);
            }
            default:
                return from;
        }
    }
}

/// <summary>A BattleArea's shape.</summary>
public enum AreaKind
{
    /// <summary>A ring around a point.</summary>
    Ring,

    /// <summary>A line across the floor.</summary>
    Line,

    /// <summary>A cone in front of someone.</summary>
    Cone,

    /// <summary>The whole room.</summary>
    Room,
}
