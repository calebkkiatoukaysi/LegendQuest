using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// The shadow under a figure in the pixel look: a flat, hard-edged deep plum oval, one texel per
/// art pixel, instead of the painted look's soft blob. One texture is cached per size.
/// </summary>
public static class PixelShadow
{
    /// <summary>Shadow color: the game's plum used instead of black, semi-transparent.</summary>
    public static readonly Color Colour = new Color(30, 14, 50) * 0.42f;

    private static readonly Dictionary<Point, Texture2D> Kept = new();

    /// <summary>A white oval of a given size, to be drawn in Colour.</summary>
    /// <param name="device">Graphics device.</param>
    /// <param name="width">Width, in art pixels.</param>
    /// <param name="height">Height, in art pixels.</param>
    public static Texture2D Of(GraphicsDevice device, int width, int height)
    {
        var size = new Point(Math.Clamp(width, 2, 256), Math.Clamp(height, 1, 128));
        if (Kept.TryGetValue(size, out Texture2D oval) && !oval.IsDisposed) return oval;
        var pixels = new Color[size.X * size.Y];
        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                float dx = (x + 0.5f) / size.X * 2f - 1f, dy = (y + 0.5f) / size.Y * 2f - 1f;
                if (dx * dx + dy * dy <= 1f) pixels[y * size.X + x] = Color.White;
            }
        }
        oval = new Texture2D(device, size.X, size.Y);
        oval.SetData(pixels);
        Kept[size] = oval;
        return oval;
    }
}
