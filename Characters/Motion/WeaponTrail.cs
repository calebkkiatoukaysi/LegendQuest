using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters.Motion;

/// <summary>
/// The fading trail a weapon leaves during the fast part of a swing (a clip's trail windows): the
/// blade base and tip, sampled a few times per frame, joined into a band that fades with age and
/// toward the hilt, plus ghost copies of the weapon at the last few poses.
/// </summary>
/// <remarks>
/// A swing can turn the blade 100+ degrees in two or three frames, so sampling once per frame
/// leaves gaps. The figure samples its clip Samples times per frame instead. Each sample lives
/// Life seconds (about seven frames). The band is a crescent on the outer half of the blade:
/// zero at its inner edge, under half strength a quarter short of the tip, full at the tip, so it
/// looks like the arc the edge cut. The ghosts are the weapon picture redrawn at older poses,
/// fainter each time, like an animator's smear. They're drawn with the figure in its batch.
/// </remarks>
public sealed class WeaponTrail
{
    /// <summary>How long a sample lasts, in seconds.</summary>
    public const float Life = 0.12f;

    /// <summary>Samples per frame during a swing.</summary>
    public const int Samples = 4;

    /// <summary>Number of weapon ghosts drawn, and the first one's strength.</summary>
    public const int Ghosts = 3;
    private const float GhostStrength = 0.4f;

    /// <summary>Trail strength at the inner edge and along the edge line (EdgeAt of the way to the tip) relative to the tip, and the max strength.</summary>
    private const float BaseStrength = 0f;
    private const float EdgeStrength = 0.45f;
    private const float EdgeAt = 0.75f;
    private const float Strength = 0.85f;

    /// <summary>Max samples kept.</summary>
    private const int Most = 48;

    private readonly List<Sample> _samples = new();

    /// <summary>One weapon sample: base, tip and draw position in world pixels, rotation, scale and age.</summary>
    public struct Sample
    {
        public Vector2 Base;
        public Vector2 Tip;
        public Vector2 At;
        public float Turn;
        public Vector2 Scale;
        public float Age;
    }

    /// <summary>Trail color (not premultiplied). Warm white unless the weapon has an element.</summary>
    public Color Colour { get; set; } = new(255, 244, 222);

    /// <summary>Whether there's anything to draw.</summary>
    public bool Live => _samples.Count > 0;

    /// <summary>The samples, oldest first.</summary>
    public IReadOnlyList<Sample> All => _samples;

    /// <summary>Adds a sample that's already some seconds old (from earlier in the frame).</summary>
    public void Add(Vector2 bladeBase, Vector2 tip, Vector2 at, float turn, Vector2 scale, float age)
    {
        if (_samples.Count >= Most) _samples.RemoveAt(0);
        _samples.Add(new Sample { Base = bladeBase, Tip = tip, At = at, Turn = turn, Scale = scale, Age = age });
    }

    /// <summary>Ages every sample and removes old ones.</summary>
    /// <param name="seconds">Time since the last update, on the figure's clock so hit-stop holds it.</param>
    public void Update(float seconds)
    {
        for (int i = _samples.Count - 1; i >= 0; i--)
        {
            Sample s = _samples[i];
            s.Age += seconds;
            if (s.Age >= Life) _samples.RemoveAt(i);
            else _samples[i] = s;
        }
    }

    /// <summary>Draws the trail: a band between each pair of samples, fading with age and toward the hilt, brightest along the tip's path.</summary>
    /// <param name="batch">The ribbon batch, already begun.</param>
    /// <param name="strength">Strength from 0 to 1 (the figure's opacity).</param>
    public void Draw(RibbonBatch batch, float strength)
    {
        for (int i = 1; i < _samples.Count; i++)
        {
            Sample a = _samples[i - 1], b = _samples[i];
            float fa = Fade(a.Age) * strength * Strength, fb = Fade(b.Age) * strength * Strength;
            Vector2 ea = Vector2.Lerp(a.Base, a.Tip, EdgeAt), eb = Vector2.Lerp(b.Base, b.Tip, EdgeAt);
            batch.Quad(a.Base, ea, eb, b.Base, Colour * (fa * BaseStrength), Colour * (fa * EdgeStrength), Colour * (fb * EdgeStrength), Colour * (fb * BaseStrength));
            batch.Quad(ea, a.Tip, b.Tip, eb, Colour * (fa * EdgeStrength), Colour * fa, Colour * fb, Colour * (fb * EdgeStrength));
        }
    }

    /// <summary>Strength of a sample by age, falling off with the square.</summary>
    private static float Fade(float age)
    {
        float f = 1f - MathHelper.Clamp(age / Life, 0f, 1f);
        return f * f;
    }

    /// <summary>Ghost strengths, newest first, each one fainter.</summary>
    public static float GhostAt(int i) => GhostStrength * MathF.Pow(0.55f, i);
}

/// <summary>
/// Where the blade is on a weapon piece's picture: the grip (its pivot), the drawn pixel furthest
/// from it (the tip), and the halfway point used as the trail's base. Worked out once per piece.
/// </summary>
public sealed class WeaponShape
{
    private static readonly ConditionalWeakTable<Texture2D, WeaponShape> Shapes = new();

    /// <summary>How far from grip to tip the trail's base is.</summary>
    private const float BladeStart = 0.5f;

    /// <summary>The grip, on the piece's picture.</summary>
    public Vector2 Grip { get; private init; }

    /// <summary>The tip, on the piece's picture.</summary>
    public Vector2 Tip { get; private init; }

    /// <summary>The trail's base, on the piece's picture.</summary>
    public Vector2 Base => Vector2.Lerp(Grip, Tip, BladeStart);

    /// <summary>Unit direction of the blade from grip to tip.</summary>
    public Vector2 Axis => Tip == Grip ? Vector2.UnitX : Vector2.Normalize(Tip - Grip);

    /// <summary>
    /// How far the other end must be from the grip, relative to the first, to count as held in the
    /// middle; and where along the length the pixels at each end start being counted.
    /// </summary>
    private const float TwoEnded = 0.75f, EndShare = 0.3f;

    /// <summary>A weapon piece's shape, worked out the first time.</summary>
    /// <param name="picture">The piece's picture.</param>
    /// <param name="grip">Its pivot on that picture.</param>
    public static WeaponShape Of(Texture2D picture, Vector2 grip)
    {
        if (Shapes.TryGetValue(picture, out WeaponShape shape)) return shape;
        Vector2 tip = grip;
        if (picture.Format == SurfaceFormat.Color)
        {
            var pixels = new Color[picture.Width * picture.Height];
            picture.GetData(pixels);
            tip = Furthest(pixels, picture.Width, picture.Height, grip, Vector2.Zero);

            // For a weapon held in the middle (spear, staff) the far end of the shaft can be as far as the
            // head. Then the tip is the end with more pixels toward it, which is the head.
            Vector2 other = Furthest(pixels, picture.Width, picture.Height, grip, tip - grip);
            float reach = Vector2.Distance(tip, grip);
            if (other != grip && Vector2.Distance(other, grip) > TwoEnded * reach
                && Mass(pixels, picture.Width, picture.Height, grip, other, reach * EndShare) > Mass(pixels, picture.Width, picture.Height, grip, tip, reach * EndShare))
                tip = other;
        }
        shape = new WeaponShape { Grip = grip, Tip = tip };
        Shapes.AddOrUpdate(picture, shape);
        return shape;
    }

    /// <summary>The drawn pixel furthest from the grip, on the opposite side from a direction (any side if none).</summary>
    private static Vector2 Furthest(Color[] pixels, int width, int height, Vector2 grip, Vector2 awayFrom)
    {
        Vector2 best = grip;
        float far = -1f;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].A < 64) continue;
                var p = new Vector2(x + 0.5f, y + 0.5f);
                if (awayFrom != Vector2.Zero && Vector2.Dot(p - grip, awayFrom) >= 0f) continue;
                float d = Vector2.DistanceSquared(p, grip);
                if (d <= far) continue;
                far = d;
                best = p;
            }
        }
        return best;
    }

    /// <summary>Counts drawn pixels toward an end that are more than a distance from the grip.</summary>
    private static int Mass(Color[] pixels, int width, int height, Vector2 grip, Vector2 end, float beyond)
    {
        Vector2 way = end - grip;
        if (way == Vector2.Zero) return 0;
        way.Normalize();
        int count = 0;
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (pixels[y * width + x].A >= 64 && Vector2.Dot(new Vector2(x + 0.5f, y + 0.5f) - grip, way) > beyond) count++;
        return count;
    }
}
