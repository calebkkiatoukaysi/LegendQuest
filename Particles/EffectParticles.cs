using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Particles;

/// <summary>One fight effect particle: motion, shape, size and color over its life, spin, and whether it's light (additive) or matter (drawn over).</summary>
public struct EffectParticle
{
    /// <summary>Position in world pixels.</summary>
    public Vector2 Position;

    /// <summary>Velocity in world pixels per second.</summary>
    public Vector2 Velocity;

    /// <summary>Gravity in world pixels per second squared (positive is down).</summary>
    public Vector2 Gravity;

    /// <summary>Fraction of its speed lost to air per second.</summary>
    public float Drag;

    /// <summary>Lifetime and current age, in seconds.</summary>
    public float Life, Age;

    /// <summary>Size at birth and at death, in world pixels.</summary>
    public float Size0, Size1;

    /// <summary>Color at birth and at death (not premultiplied). Strength fades out with the square of age.</summary>
    public Color Colour0, Colour1;
    public float Strength;

    /// <summary>Rotation and spin speed, in radians.</summary>
    public float Rotation, Spin;

    /// <summary>Its shape.</summary>
    public EffectShape Shape;

    /// <summary>Stretch along its direction of travel by speed, like a spark streak: world pixels of length per world pixel per second. 0 for none.</summary>
    public float Stretch;

    /// <summary>Delay before it appears, in seconds.</summary>
    public float Delay;

    /// <summary>Whether it's drawn over what's behind it (dust, dark smoke) instead of added as light.</summary>
    public bool Matter;

    /// <summary>Whether it's alive.</summary>
    public readonly bool Alive => Age < Life;
}

/// <summary>
/// The pool for every fight effect particle: sparks, embers, shards, leaves, smoke, dust, rays,
/// rings and motes. Each has its own shape, colors, size over life, drag and gravity, so one pool
/// and two draws (light added, matter drawn over) cover every school's bursts.
/// </summary>
/// <remarks>
/// The old MoteParticleSystem has one color and one behavior per system. A fire burst is rising
/// embers, a flame lick and a flash together, so these store everything per particle. Fixed pool:
/// when it's full the oldest go first. Color blends from birth to death color and strength falls
/// with the square of age, so nothing pops. Drawn in world pixels through the camera, smooth-sampled.
/// </remarks>
public sealed class EffectParticles
{
    private readonly EffectParticle[] _pool;
    private int _next;
    private readonly Random _random;

    /// <summary>A pool of a given size with its own seeded RNG, so proof run bursts come out the same every time.</summary>
    public EffectParticles(int size = 2048, int seed = 11)
    {
        _pool = new EffectParticle[size];
        _random = new Random(seed);
    }

    /// <summary>A random float between two values, from the pool's RNG.</summary>
    public float Range(float least, float most) => least + (float)_random.NextDouble() * (most - least);

    /// <summary>Adds a particle in place of a dead one, or else the next slot in turn.</summary>
    public void Add(in EffectParticle particle)
    {
        for (int tries = 0; tries < _pool.Length; tries++)
        {
            int i = (_next + tries) % _pool.Length;
            if (_pool[i].Alive) continue;
            _pool[i] = particle;
            _next = (i + 1) % _pool.Length;
            return;
        }
        _pool[_next] = particle;
        _next = (_next + 1) % _pool.Length;
    }

    /// <summary>Updates every live particle.</summary>
    /// <param name="seconds">Seconds since the last update.</param>
    public void Update(float seconds)
    {
        for (int i = 0; i < _pool.Length; i++)
        {
            ref EffectParticle p = ref _pool[i];
            if (!p.Alive) continue;
            if (p.Delay > 0f)
            {
                p.Delay -= seconds;
                continue;
            }
            p.Age += seconds;
            p.Velocity += p.Gravity * seconds;
            p.Velocity *= MathF.Max(0f, 1f - p.Drag * seconds);
            p.Position += p.Velocity * seconds;
            p.Rotation += p.Spin * seconds;
        }
    }

    /// <summary>Removes every particle.</summary>
    public void Clear()
    {
        for (int i = 0; i < _pool.Length; i++) _pool[i].Age = _pool[i].Life;
    }

    /// <summary>Draws the live particles of one kind: light ones additive, matter drawn over.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="textures">The shapes.</param>
    /// <param name="world">The camera's matrix.</param>
    /// <param name="matter">Whether to draw matter instead of light.</param>
    public void Draw(SpriteBatch spriteBatch, EffectTextures textures, Matrix world, bool matter)
    {
        bool begun = false;
        foreach (EffectParticle p in _pool)
        {
            if (!p.Alive || p.Delay > 0f || p.Matter != matter) continue;
            if (!begun)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, matter ? BlendState.AlphaBlend : Blends.PremultipliedAdditive, SamplerState.LinearClamp, transformMatrix: world);
                begun = true;
            }
            float u = MathHelper.Clamp(p.Age / p.Life, 0f, 1f);
            float fade = (1f - u) * (1f - u);
            Color colour = Color.Lerp(p.Colour0, p.Colour1, u) * (p.Strength * fade);
            Texture2D texture = textures[p.Shape];
            float size = MathHelper.Lerp(p.Size0, p.Size1, u);
            var scale = new Vector2(size / texture.Width, size / texture.Width);
            float rotation = p.Rotation;
            if (p.Stretch > 0f && p.Velocity.LengthSquared() > 1f)
            {
                rotation = MathF.Atan2(p.Velocity.Y, p.Velocity.X);
                scale.X = MathF.Max(scale.X, (size + p.Velocity.Length() * p.Stretch) / texture.Width);
            }
            spriteBatch.Draw(texture, p.Position, null, colour, rotation, new Vector2(texture.Width, texture.Height) / 2f, scale, SpriteEffects.None, 0f);
        }
        if (begun) spriteBatch.End();
    }
}
