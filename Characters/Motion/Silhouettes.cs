using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters.Motion;

/// <summary>
/// All-white copies of pictures for the hit flash, drawn over the figure's pieces in white or a
/// tint at the flash's strength.
/// </summary>
/// <remarks>
/// Made the first time a picture is asked for (one GetData and one SetData) and kept while the
/// picture exists. Keys are weak, so the copies go away with the pieces. Everything is
/// premultiplied, so a white pixel of alpha a is (a, a, a, a) and tinting it in SpriteBatch gives
/// that color in the picture's shape. Cheaper than a shader, and it works in the room's sorted
/// point-sampled batch so the flash sorts with the figure.
/// </remarks>
public static class Silhouettes
{
    private static readonly ConditionalWeakTable<Texture2D, Texture2D> White = new();

    /// <summary>The white copy of a picture, made now if needed.</summary>
    public static Texture2D Of(Texture2D picture)
    {
        if (picture is null || picture.Format != SurfaceFormat.Color) return null;
        if (White.TryGetValue(picture, out Texture2D white)) return white;
        var pixels = new Color[picture.Width * picture.Height];
        picture.GetData(pixels);
        for (int i = 0; i < pixels.Length; i++)
        {
            byte a = pixels[i].A;
            pixels[i] = new Color(a, a, a, a);
        }
        white = new Texture2D(picture.GraphicsDevice, picture.Width, picture.Height);
        white.SetData(pixels);
        White.AddOrUpdate(picture, white);
        return white;
    }
}
