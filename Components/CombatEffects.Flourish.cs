using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Particles;

namespace LegendQuest.Components;

/// <summary>
/// Extra skill effects: floor waves, light pillars, curse swirls, colored skill arcs, shockwaves,
/// smoke, coins, sparks and colored charge-ups.
/// </summary>
/// <remarks>
/// Class skills use these in the class color (ExploreScreen.CombatFx picks it), so two steel attacks
/// from different classes still look different. Built from the same particles and ribbons as the
/// rest (Particles/EffectTextures): bright and soft-edged, no dark outlines.
/// </remarks>
public partial class CombatEffects
{
    /// <summary>Height of a floor wave as a fraction of its width, so it looks flat on the floor.</summary>
    private const float WaveDepth = 0.28f;

    private readonly List<FloorWave> _waves = new();

    /// <summary>A ring spreading across the floor.</summary>
    private sealed class FloorWave
    {
        public Vector2 At;
        public Color Colour;
        public float Radius, Seconds, Clock, Delay;
    }

    /// <summary>A ring of light spreading across the floor, like a stomp, war cry or area effect.</summary>
    /// <param name="feet">Center on the floor, in world pixels.</param>
    /// <param name="colour">Ring color.</param>
    /// <param name="radius">Final radius, in world pixels.</param>
    /// <param name="seconds">How long it takes to spread and fade.</param>
    /// <param name="delay">Delay before it starts, in seconds.</param>
    public void Wave(Vector2 feet, Color colour, float radius = 28f, float seconds = 0.45f, float delay = 0f) =>
        _waves.Add(new FloorWave { At = feet, Colour = colour, Radius = radius, Seconds = MathF.Max(0.05f, seconds), Delay = delay });

    /// <summary>A pillar of light rising around someone, for blessings, heals and stances.</summary>
    /// <param name="feet">Where they stand, in world pixels.</param>
    /// <param name="height">Their height, in world pixels.</param>
    /// <param name="colour">Pillar color.</param>
    /// <param name="size">Scale, 1 for one person.</param>
    public void Pillar(Vector2 feet, float height, Color colour, float size = 1f)
    {
        if (_textures is null) return;
        float half = 9f * size;
        // The column: a soft vertical band, brightest at the feet.
        Pop(EffectShape.Streak, feet - new Vector2(0f, height * 0.45f), -MathHelper.PiOver2, height * 0.7f, height * 1.25f, colour, 0.45f);
        Pop(EffectShape.Streak, feet - new Vector2(0f, height * 0.3f), -MathHelper.PiOver2, height * 0.4f, height * 0.8f, Color.White, 0.3f);
        for (int i = 0; i < 20; i++)
        {
            _particles.Add(new EffectParticle
            {
                Position = feet + new Vector2(_particles.Range(-half, half), _particles.Range(-4f, 2f)),
                Velocity = new Vector2(0f, -_particles.Range(60f, 120f) * MathF.Sqrt(height / 48f)),
                Drag = 1.2f,
                Life = _particles.Range(0.35f, 0.6f),
                Size0 = 3.4f, Size1 = 1.6f,
                Colour0 = Color.White, Colour1 = colour, Strength = 1f,
                Shape = EffectShape.Streak, Stretch = 0.1f, Delay = _particles.Range(0f, 0.18f),
            });
        }
        for (int i = 0; i < 8; i++)
        {
            _particles.Add(new EffectParticle
            {
                Position = feet - new Vector2(_particles.Range(-half, half), _particles.Range(height * 0.5f, height * 1.05f)),
                Velocity = new Vector2(_particles.Range(-8f, 8f), _particles.Range(-24f, -8f)),
                Drag = 1f, Life = _particles.Range(0.4f, 0.75f),
                Size0 = 3.5f, Size1 = 1f,
                Colour0 = Color.White, Colour1 = colour, Strength = 1f,
                Shape = EffectShape.Star, Spin = _particles.Range(-4f, 4f), Delay = _particles.Range(0.05f, 0.3f),
            });
        }
        Pop(EffectShape.Dot, feet - new Vector2(0f, 3f), 0f, 14f * size, 30f * size, colour, 0.35f);
        Wave(feet, colour, 22f * size, 0.5f);
    }

    /// <summary>A curse closing in on someone: specks pulled inward and a shrinking ring. For hexes and debuffs.</summary>
    /// <param name="centre">Their chest, in world pixels.</param>
    /// <param name="colour">Effect color.</param>
    public void Swirl(Vector2 centre, Color colour)
    {
        if (_textures is null) return;
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * MathHelper.TwoPi;
            var off = new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.8f) * _particles.Range(18f, 24f);
            _particles.Add(new EffectParticle
            {
                Position = centre + off, Velocity = -off / 0.32f + new Vector2(-off.Y, off.X) * 2f,
                Drag = 2f, Life = 0.34f, Size0 = 3f, Size1 = 1f,
                Colour0 = colour, Colour1 = Color.White, Strength = 0.95f,
                Shape = EffectShape.Dot, Delay = i * 0.008f,
            });
        }
        Pop(EffectShape.Ring, centre, 0f, 46f, 10f, colour, 0.32f);
        Pop(EffectShape.Star, centre, 0f, 6f, 20f, Color.Lerp(colour, Color.White, 0.4f), 0.18f, spinning: 5f, delay: 0.28f);
    }

    /// <summary>A skill's slash arc in the class color, with sparks along it.</summary>
    /// <param name="where">Hit point, in world pixels.</param>
    /// <param name="swing">Swing direction.</param>
    /// <param name="colour">Class color.</param>
    /// <param name="size">Scale, 1 for a normal skill.</param>
    public void SkillArc(Vector2 where, Vector2 swing, Color colour, float size = 1f)
    {
        if (_textures is null) return;
        Vector2 dir = swing.LengthSquared() > 1e-4f ? Vector2.Normalize(swing) : Vector2.UnitX;
        float angle = MathF.Atan2(dir.Y, dir.X);
        Pop(EffectShape.Slash, where - dir * 4f, angle, 50f * size, 86f * size, colour, 0.24f);
        Pop(EffectShape.Slash, where - dir * 6f, angle + 0.35f, 40f * size, 66f * size, colour, 0.2f, delay: 0.03f);
        Pop(EffectShape.Slash, where - dir * 2f, angle, 30f * size, 52f * size, Color.White, 0.12f);
        Pop(EffectShape.Ring, where, 0f, 8f * size, 46f * size, Color.Lerp(colour, Color.White, 0.3f), 0.24f);
        for (int i = 0; i < 10; i++)
        {
            float a = angle + _particles.Range(-1f, 1f);
            _particles.Add(new EffectParticle
            {
                Position = where,
                Velocity = new Vector2(MathF.Cos(a), MathF.Sin(a)) * _particles.Range(60f, 150f) * size,
                Gravity = new Vector2(0f, 90f), Drag = 3f,
                Life = _particles.Range(0.3f, 0.5f),
                Size0 = 3.2f, Size1 = 1f,
                Colour0 = Color.White, Colour1 = colour, Strength = 1f,
                Shape = i % 3 == 0 ? EffectShape.Star : EffectShape.Dot, Spin = _particles.Range(-6f, 6f),
            });
        }
    }

    /// <summary>A shockwave: rings spreading out one after another, plus a floor wave. For war cries and stances.</summary>
    /// <param name="centre">Their chest, in world pixels.</param>
    /// <param name="feet">Where they stand.</param>
    /// <param name="colour">Effect color.</param>
    /// <param name="size">Scale, 1 for one person.</param>
    public void Shockwave(Vector2 centre, Vector2 feet, Color colour, float size = 1f)
    {
        if (_textures is null) return;
        Pop(EffectShape.Dot, centre, 0f, 20f * size, 44f * size, colour, 0.25f);
        for (int i = 0; i < 3; i++)
            Pop(EffectShape.Ring, centre, 0f, 8f * size, (48f + 20f * i) * size, i == 0 ? Color.White : colour, 0.32f + 0.05f * i, delay: 0.07f * i);
        Wave(feet, colour, 36f * size, 0.5f);
        Wave(feet, Color.White, 26f * size, 0.4f, 0.08f);
    }

    /// <summary>A puff of grey smoke drifting up.</summary>
    /// <param name="where">Center, in world pixels.</param>
    /// <param name="size">Scale, 1 for one person.</param>
    public void Smoke(Vector2 where, float size = 1f)
    {
        if (_textures is null) return;
        for (int i = 0; i < 12; i++)
            Spray(where + new Vector2(_particles.Range(-8f, 8f) * size, _particles.Range(-6f, 6f) * size), EffectShape.Puff, 10f, 46f * size,
                new Vector2(0f, -26f), 2.2f, 10f * size, 26f * size, 0.55f, 0.95f, new Color(214, 206, 226), new Color(168, 156, 186), matter: true, strength: 0.75f);
    }

    /// <summary>Gold coins tossed up from a hand, falling back down.</summary>
    public void Coins(Vector2 where)
    {
        if (_textures is null) return;
        for (int i = 0; i < 7; i++)
        {
            float a = -MathHelper.PiOver2 + _particles.Range(-0.6f, 0.6f);
            _particles.Add(new EffectParticle
            {
                Position = where,
                Velocity = new Vector2(MathF.Cos(a), MathF.Sin(a)) * _particles.Range(60f, 110f),
                Gravity = new Vector2(0f, 260f), Drag = 0.6f,
                Life = _particles.Range(0.5f, 0.75f),
                Size0 = 4f, Size1 = 3f,
                Colour0 = new Color(255, 240, 160), Colour1 = new Color(240, 180, 50), Strength = 1f,
                Shape = i % 2 == 0 ? EffectShape.Star : EffectShape.Dot, Spin = _particles.Range(-12f, 12f),
            });
        }
        Glint(where, new Color(255, 226, 120));
    }

    /// <summary>A few sparks off steel.</summary>
    /// <param name="where">Position, in world pixels.</param>
    /// <param name="colour">Color they fade to.</param>
    public void Spark(Vector2 where, Color colour)
    {
        if (_textures is null) return;
        for (int i = 0; i < 9; i++)
            Spray(where, EffectShape.Streak, 60f, 150f, new Vector2(0f, 260f), 3f, 2f, 1f, 0.15f, 0.3f, Color.White, colour, stretch: 0.035f);
        Pop(EffectShape.Star, where, 0f, 4f, 16f, Color.White, 0.12f, spinning: 6f);
    }

    /// <summary>A glow building in a hand during a wind-up, in a custom color instead of an element's.</summary>
    /// <param name="where">Hand position, read each frame.</param>
    /// <param name="colour">Glow color.</param>
    /// <param name="seconds">How long it builds.</param>
    public void ChargeIn(Func<Vector2> where, Color colour, float seconds) =>
        _charges.Add(new Charge { Where = where, Element = Element.Physical, Tint = colour, Seconds = MathF.Max(seconds, 0.05f) });

    /// <summary>Updates the floor waves.</summary>
    private void UpdateWaves(float seconds)
    {
        for (int i = _waves.Count - 1; i >= 0; i--)
        {
            FloorWave wave = _waves[i];
            if (wave.Delay > 0f)
            {
                wave.Delay -= seconds;
                continue;
            }
            wave.Clock += seconds;
            if (wave.Clock >= wave.Seconds) _waves.RemoveAt(i);
        }
    }

    /// <summary>Draws the floor waves. Call between the ribbons' Begin and End.</summary>
    private void DrawWaves()
    {
        foreach (FloorWave wave in _waves)
        {
            if (wave.Delay > 0f) continue;
            float u = MathHelper.Clamp(wave.Clock / wave.Seconds, 0f, 1f);
            float grow = 1f - (1f - u) * (1f - u);
            float fade = 1f - u;
            var radii = new Vector2(wave.Radius * (0.25f + 0.75f * grow), wave.Radius * WaveDepth * (0.25f + 0.75f * grow));
            _ribbons.Disc(wave.At, radii, wave.Colour * 0f, wave.Colour * (0.3f * fade), 0.55f, 32);
            _ribbons.SoftRing(wave.At, radii, Color.Lerp(wave.Colour, Color.White, 0.35f) * (0.9f * fade), 0.86f, 48);
        }
    }
}
