using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Particles;

/// <summary>Shapes used to draw fight effects (EffectTextures makes each).</summary>
public enum EffectShape
{
    /// <summary>A soft round dot of light, brightest in the middle.</summary>
    Dot,

    /// <summary>A soft wide line: a spark's streak, a ray.</summary>
    Streak,

    /// <summary>A sharp four-sided splinter: ice, glass, a thorn.</summary>
    Shard,

    /// <summary>A thin ring: shockwave, ripple, bubble.</summary>
    Ring,

    /// <summary>A four-pointed flare: a glint, the white flash of an impact.</summary>
    Star,

    /// <summary>A crescent with its bright edge outside: the arc a blade cuts when it lands.</summary>
    Slash,

    /// <summary>A soft lumpy puff: smoke, dust, a wisp.</summary>
    Puff,

    /// <summary>A small pointed leaf.</summary>
    Leaf,
}

/// <summary>
/// Textures for fight impacts, bursts and projectiles, generated in code when fight effects load,
/// so there's no art to import or credit. All white (premultiplied, so tinting gives that color),
/// drawn smooth and additive like light.
/// </summary>
/// <remarks>
/// Each pixel comes from a formula: dot is a Gaussian, streak a Gaussian stretched 4:1, shard a
/// hard-edged diamond, ring a thin Gaussian band around a circle, star two crossed streaks and a
/// dot, slash a crescent between two circles (brightest on the outer edge, fading at the tips),
/// puff a few overlapping dots from a fixed seed, leaf a pointed oval. Same result every run.
/// </remarks>
public sealed class EffectTextures : IDisposable
{
    private readonly Texture2D[] _textures;

    /// <summary>Creates every shape on a device.</summary>
    public EffectTextures(GraphicsDevice device)
    {
        _textures = new Texture2D[Enum.GetValues<EffectShape>().Length];
        _textures[(int)EffectShape.Dot] = Make(device, 32, 32, (x, y) => Gauss(Len(x, y), 0.42f));
        _textures[(int)EffectShape.Streak] = Make(device, 64, 16, (x, y) => Gauss(x, 0.55f) * Gauss(y, 0.35f));
        _textures[(int)EffectShape.Shard] = Make(device, 24, 24, (x, y) => Edge(1f - (MathF.Abs(x) * 1.0f + MathF.Abs(y) * 2.2f)) * (0.75f + 0.25f * (1f - MathF.Abs(x))));
        _textures[(int)EffectShape.Ring] = Make(device, 64, 64, (x, y) => Gauss(Len(x, y) - 0.82f, 0.07f));
        _textures[(int)EffectShape.Star] = Make(device, 48, 48, (x, y) =>
            MathF.Min(1f, Gauss(x, 0.9f) * Gauss(y, 0.06f) + Gauss(y, 0.9f) * Gauss(x, 0.06f) + 0.8f * Gauss(Len(x, y), 0.22f)));
        _textures[(int)EffectShape.Slash] = Make(device, 128, 64, Crescent);
        _textures[(int)EffectShape.Puff] = Make(device, 32, 32, Puff);
        _textures[(int)EffectShape.Leaf] = Make(device, 16, 10, (x, y) => Edge(1f - (x * x + MathF.Pow(MathF.Abs(y) / (1f - 0.7f * MathF.Abs(x)), 2f))) * (0.8f + 0.2f * MathF.Sign(-y)));
    }

    /// <summary>A shape's texture.</summary>
    public Texture2D this[EffectShape shape] => _textures[(int)shape];

    /// <summary>Disposes every texture.</summary>
    public void Dispose()
    {
        foreach (Texture2D texture in _textures) texture?.Dispose();
    }

    /// <summary>Makes a texture where each pixel's strength comes from a formula over -1 to 1 in x and y.</summary>
    private static Texture2D Make(GraphicsDevice device, int width, int height, Func<float, float, float> strength)
    {
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f, v = (y + 0.5f) / height * 2f - 1f;
                float a = MathHelper.Clamp(strength(u, v), 0f, 1f);
                byte b = (byte)MathF.Round(a * 255f);
                pixels[y * width + x] = new Color(b, b, b, b);
            }
        }
        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    private static float Len(float x, float y) => MathF.Sqrt(x * x + y * y);

    private static float Gauss(float d, float width) => MathF.Exp(-(d * d) / (2f * width * width)) * (MathF.Abs(d) < 1f ? 1f : 0f);

    /// <summary>A hard edge softened over a pixel or so.</summary>
    private static float Edge(float inside) => MathHelper.Clamp(inside * 8f, 0f, 1f);

    /// <summary>The slash: between a circle and a smaller one below it, bright on the outer edge, fading to each tip.</summary>
    private static float Crescent(float x, float y)
    {
        // In texture pixels (128x64): the outer circle is centered at the bottom middle, the inner one is
        // lower and bigger, so the band between them thins to a point at each end.
        float px = x * 64f, py = (y + 1f) * 32f;
        float outer = Len(px, py - 64f), inner = Len(px, py - 96f);
        if (outer > 62f || inner < 86f) return 0f;
        float rim = MathF.Exp(-MathF.Pow((62f - outer) / 4f, 2f));
        float body = MathHelper.Clamp((inner - 86f) / 8f, 0f, 1f);
        float tips = MathF.Pow(MathHelper.Clamp(1f - MathF.Abs(px) / 62f, 0f, 1f), 0.5f);
        return (0.3f * body + 0.9f * rim) * tips;
    }

    /// <summary>A puff: a few soft dots around the middle, from a fixed seed.</summary>
    private static float Puff(float x, float y)
    {
        float a = 0f;
        var random = new Random(7);
        for (int i = 0; i < 6; i++)
        {
            float cx = (float)random.NextDouble() * 0.8f - 0.4f, cy = (float)random.NextDouble() * 0.8f - 0.4f;
            float r = 0.25f + (float)random.NextDouble() * 0.2f;
            a += 0.45f * Gauss(Len(x - cx, y - cy), r * 0.6f);
        }
        return MathF.Min(1f, a) * Gauss(Len(x, y), 0.6f) * 1.4f;
    }
}
