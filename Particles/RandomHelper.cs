using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Particles;

/// <summary>
/// Random numbers for particles. A cut-down version of the tutorial's helper.
/// </summary>
/// <remarks>Uses its own Random so particles never use up numbers from the rules' seeded one.</remarks>
public static class RandomHelper
{
    private static readonly Random Generator = new();

    /// <summary>A whole number from min up to (not including) max.</summary>
    public static int Next(int minValue, int maxValue) => Generator.Next(minValue, maxValue);

    /// <summary>A float between min and max.</summary>
    public static float NextFloat(float minValue, float maxValue) =>
        minValue + (float)Generator.NextDouble() * (maxValue - minValue);

    /// <summary>A random point inside a rectangle.</summary>
    public static Vector2 RandomPosition(Rectangle bounds) => new(
        NextFloat(bounds.Left, bounds.Right),
        NextFloat(bounds.Top, bounds.Bottom));
}
