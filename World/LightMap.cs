using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.World;

/// <summary>
/// Darkness for a dark room: one texture of darkness with pools of light cut out, drawn over the
/// whole room after everything else, so anyone who walks out of the light goes dark too.
/// </summary>
/// <remarks>
/// Done the way The Black Box's lobby did it, and built once, not every frame. It's low resolution
/// and stretched with smooth sampling, so pool edges are soft. Rooms are side-on, so nothing blocks
/// a lamp from the wall behind it and pools are round. The painted sky and far layer keep their own
/// light (a night sky is already dark), so DrawMasked only darkens where the canvas alpha is up;
/// anything drawn with OutOfTheDark leaves it at zero.
/// </remarks>
public class LightMap
{
    /// <summary>Darkness with no light, 0 to 1. Not quite 1, so walls still show a little.</summary>
    private const float Darkness = 0.94f;

    /// <summary>Art pixels per darkness texel. 4 is plenty with smooth sampling.</summary>
    private const int Cell = 4;

    /// <summary>How fast a pool fades toward its edge. Same curve as the lobby lamps.</summary>
    private const float Falloff = 2.2f;

    /// <summary>Beyond this many times its reach, a light is ignored.</summary>
    private const float Cutoff = 2.5f;

    /// <summary>Color of the dark. Cold, nearly black.</summary>
    private static readonly Color ShadeColor = new(4, 3, 8);

    /// <summary>Normal alpha blending, but leaves the canvas alpha at zero so DrawMasked keeps it lit.</summary>
    public static readonly BlendState OutOfTheDark = new()
    {
        ColorSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.InverseSourceAlpha,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.Zero,
    };

    /// <summary>Multiplies the canvas alpha by each texel's darkness. Touches nothing else.</summary>
    private static readonly BlendState FoldDark = new()
    {
        ColorWriteChannels = ColorWriteChannels.Alpha,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.SourceAlpha,
    };

    /// <summary>Blends a color over the canvas by its alpha, then resets the alpha to full.</summary>
    private static readonly BlendState ApplyDark = new()
    {
        ColorSourceBlend = Blend.DestinationAlpha,
        ColorDestinationBlend = Blend.InverseDestinationAlpha,
        AlphaSourceBlend = Blend.One,
        AlphaDestinationBlend = Blend.Zero,
    };

    private readonly Rectangle _bounds;
    private readonly float _ambient;
    private readonly IReadOnlyList<(Vector2 Pool, float Reach, float Strength)> _lights;

    private Texture2D _shade;
    private Texture2D _pixel;

    /// <summary>Sets up the darkness for a room with nothing blocking the light. Nothing is built until LoadContent.</summary>
    /// <param name="bounds">The room in world pixels.</param>
    /// <param name="ambient">Light everywhere, 0 to 1.</param>
    /// <param name="lights">Every light pool: center in world pixels, reach, and brightness.</param>
    public LightMap(Rectangle bounds, float ambient, IReadOnlyList<(Vector2 Pool, float Reach, float Strength)> lights)
    {
        _bounds = bounds;
        _ambient = ambient;
        _lights = lights;
    }

    /// <summary>Builds the darkness texture and the white pixel DrawMasked uses.</summary>
    /// <param name="graphicsDevice">The device, since the textures are made in code.</param>
    public void LoadContent(GraphicsDevice graphicsDevice)
    {
        _shade = Build(graphicsDevice);
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Disposes the textures, since the content manager didn't load them.</summary>
    public void Unload()
    {
        _shade?.Dispose();
        _pixel?.Dispose();
    }

    /// <summary>Draws the darkness everywhere except where OutOfTheDark drew last, then resets the canvas alpha to full.</summary>
    /// <remarks>
    /// Two passes, since blending can't multiply a color by two alphas at once. The first folds each
    /// texel's darkness into the canvas alpha (so what OutOfTheDark left at zero stays zero), and the
    /// second blends the dark color over the canvas by that alpha. Starts and ends its own batches, after the world.
    /// </remarks>
    /// <param name="spriteBatch">The SpriteBatch to draw with, not begun.</param>
    /// <param name="transform">The camera's world-to-screen matrix.</param>
    public void DrawMasked(SpriteBatch spriteBatch, Matrix transform)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, FoldDark, SamplerState.LinearClamp, transformMatrix: transform);
        spriteBatch.Draw(_shade, _bounds, Color.White);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, ApplyDark, SamplerState.PointClamp, transformMatrix: transform);
        spriteBatch.Draw(_pixel, _bounds, ShadeColor);
        spriteBatch.End();
    }

    /// <summary>Builds the low-res texture of how dark each part of the room is.</summary>
    private Texture2D Build(GraphicsDevice graphicsDevice)
    {
        int width = _bounds.Width / Cell, height = _bounds.Height / Cell;
        var texels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var at = new Vector2(_bounds.X + (x + 0.5f) * Cell, _bounds.Y + (y + 0.5f) * Cell);
                float alpha = Darkness * (1f - MathHelper.Clamp(_ambient + LightAt(at), 0f, 1f));

                // Premultiplied, which SpriteBatch's alpha blend expects.
                texels[y * width + x] = ShadeColor * alpha;
            }
        }

        var shade = new Texture2D(graphicsDevice, width, height);
        shade.SetData(texels);
        return shade;
    }

    /// <summary>Total light reaching a point from every pool.</summary>
    /// <param name="at">The point in world pixels.</param>
    private float LightAt(Vector2 at)
    {
        float light = 0f;

        foreach ((Vector2 pool, float reach, float strength) in _lights)
        {
            float d = Vector2.Distance(at, pool) / reach;
            if (d > Cutoff) continue;

            light += strength / (1f + d * d * d * Falloff);
        }

        return light;
    }
}
