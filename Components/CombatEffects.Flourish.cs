using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Particles;

namespace LegendQuest.Components;

/// <summary>
/// The skills' own flourishes, over the blows' and the schools' effects: a wave across the floor, a
/// pillar of light rising round someone, a curse closing in, a skill's coloured arc, a shockwave, a
/// puff of smoke, a scatter of coins, a spark off the steel, and a glow gathering in the hand in a
/// colour of its own.
/// </summary>
/// <remarks>
/// A fight's skills say what they do with these: a class's moves are drawn in its colour
/// (ExploreScreen.CombatFx picks it), so a Swordhand's Cleave and a Lightbearer's smite don't land
/// alike even though both are steel. Everything is made of the same particles and ribbons as the rest
/// (Particles/EffectTextures), all light and soft-edged, never a dark outline.
/// </remarks>
public partial class CombatEffects
{
    /// <summary>How flat a wave on the floor is drawn, as a share of how wide: the floor seen from the side.</summary>
    private const float WaveDepth = 0.28f;

    private readonly List<FloorWave> _waves = new();

    /// <summary>A ring going out across the floor: where, its colour, how far it goes, how long it takes and how long it's been.</summary>
    private sealed class FloorWave
    {
        public Vector2 At;
        public Color Colour;
        public float Radius, Seconds, Clock, Delay;
    }

    /// <summary>A ring of light going out across the floor from someone's feet: a stamp, a war cry, a blessing landing, an area going off.</summary>
    /// <param name="feet">Its middle, on the floor, in world pixels.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="radius">How far it goes, in world pixels across.</param>
    /// <param name="seconds">How long it takes to get there and fade.</param>
    /// <param name="delay">How long it waits before it starts.</param>
    public void Wave(Vector2 feet, Color colour, float radius = 28f, float seconds = 0.45f, float delay = 0f) =>
        _waves.Add(new FloorWave { At = feet, Colour = colour, Radius = radius, Seconds = MathF.Max(0.05f, seconds), Delay = delay });

    /// <summary>A pillar of light rising round someone from the floor: streaks going up through the body, sparkles off the top, and a glow at the feet. A blessing, a heal, a stance taken.</summary>
    /// <param name="feet">Where they stand, in world pixels.</param>
    /// <param name="height">How tall they are, in world pixels.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="size">How big, 1 for one person's.</param>
    public void Pillar(Vector2 feet, float height, Color colour, float size = 1f)
    {
        if (_textures is null) return;
        float half = 9f * size;
        // The column itself: a soft upright band of light swelling and going, brightest at the feet.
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

    /// <summary>A curse closing in on someone: specks drawn in from a ring round them, and a ring shrinking onto them. A hex, a mark, a debuff.</summary>
    /// <param name="centre">Their chest, in world pixels.</param>
    /// <param name="colour">Its colour.</param>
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

    /// <summary>A skill's arc where its blow lands, in the class's colour: a broad crescent along the swing with a white edge inside it, and coloured sparks fanned out along it.</summary>
    /// <param name="where">Where it lands, in world pixels.</param>
    /// <param name="swing">Which way the blow was going.</param>
    /// <param name="colour">The class's colour.</param>
    /// <param name="size">How big, 1 for a plain skill.</param>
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

    /// <summary>A shockwave out of someone: rings going out one after another, and a ring on the floor. A war cry, a stance slammed down, a shield raised.</summary>
    /// <param name="centre">Their chest, in world pixels.</param>
    /// <param name="feet">Where they stand.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="size">How big, 1 for one person's.</param>
    public void Shockwave(Vector2 centre, Vector2 feet, Color colour, float size = 1f)
    {
        if (_textures is null) return;
        Pop(EffectShape.Dot, centre, 0f, 20f * size, 44f * size, colour, 0.25f);
        for (int i = 0; i < 3; i++)
            Pop(EffectShape.Ring, centre, 0f, 8f * size, (48f + 20f * i) * size, i == 0 ? Color.White : colour, 0.32f + 0.05f * i, delay: 0.07f * i);
        Wave(feet, colour, 36f * size, 0.5f);
        Wave(feet, Color.White, 26f * size, 0.4f, 0.08f);
    }

    /// <summary>A puff of smoke: soft lilac-grey clouds rolling out and up, laid over what's behind them.</summary>
    /// <param name="where">Its middle, in world pixels.</param>
    /// <param name="size">How big, 1 for one person's.</param>
    public void Smoke(Vector2 where, float size = 1f)
    {
        if (_textures is null) return;
        for (int i = 0; i < 12; i++)
            Spray(where + new Vector2(_particles.Range(-8f, 8f) * size, _particles.Range(-6f, 6f) * size), EffectShape.Puff, 10f, 46f * size,
                new Vector2(0f, -26f), 2.2f, 10f * size, 26f * size, 0.55f, 0.95f, new Color(214, 206, 226), new Color(168, 156, 186), matter: true, strength: 0.75f);
    }

    /// <summary>Coins flipped up out of a hand: gold glints that tumble and fall.</summary>
    /// <param name="where">The hand, in world pixels.</param>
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

    /// <summary>A few sparks struck off steel: a scrape, a whetted edge, a flint.</summary>
    /// <param name="where">Where, in world pixels.</param>
    /// <param name="colour">Their colour as they cool.</param>
    public void Spark(Vector2 where, Color colour)
    {
        if (_textures is null) return;
        for (int i = 0; i < 9; i++)
            Spray(where, EffectShape.Streak, 60f, 150f, new Vector2(0f, 260f), 3f, 2f, 1f, 0.15f, 0.3f, Color.White, colour, stretch: 0.035f);
        Pop(EffectShape.Star, where, 0f, 4f, 16f, Color.White, 0.12f, spinning: 6f);
    }

    /// <summary>A glow gathering in a hand (or on a blade) through a wind-up, in a colour of its own rather than a school's: a Swordhand's steel, a Lightbearer's gold.</summary>
    /// <param name="where">Where the hand is, asked each frame.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="seconds">How long it gathers before it goes.</param>
    public void ChargeIn(Func<Vector2> where, Color colour, float seconds) =>
        _charges.Add(new Charge { Where = where, Element = Element.Physical, Tint = colour, Seconds = MathF.Max(seconds, 0.05f) });

    /// <summary>Moves the waves on.</summary>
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

    /// <summary>Draws the waves on the floor, between the ribbons' Begin and End.</summary>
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
