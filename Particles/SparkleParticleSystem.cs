using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Particles;

/// <summary>
/// Motes of light rising off the lake behind the title screen. They rise slowly, drift, twinkle
/// and fade.
/// </summary>
/// <remarks>
/// A slower, cooler version of the night gate's ember system: same white dot and additive blend (so
/// overlapping motes get brighter), but pale blue, pink or gold.
/// </remarks>
public class SparkleParticleSystem : ParticleSystem
{
    /// <summary>Motes per rise, min and max (exclusive).</summary>
    private const int FewestPerRise = 1;
    private const int MostPerRise = 2;

    /// <summary>Rise and drift speed in screen pixels per second, and how much they wander.</summary>
    private const float RiseMin = 8f;
    private const float RiseMax = 22f;
    private const float Drift = 10f;
    private const float Wander = 6f;

    /// <summary>Lifetime, and draw size (mote.png is 8 pixels across).</summary>
    private const float LifeMin = 3f;
    private const float LifeMax = 6f;
    private const float ScaleMin = 0.4f;
    private const float ScaleMax = 0.9f;

    /// <summary>Twinkle speed in radians per second, and its strength.</summary>
    private const float Twinkle = 7f;
    private const float TwinkleDepth = 0.5f;

    /// <summary>Possible mote colors.</summary>
    private static readonly Color[] Colours = { new(170, 220, 255), new(255, 190, 226), new(255, 230, 170) };

    /// <summary>Makes room for a set number of motes.</summary>
    /// <param name="maxSparkles">Max motes in the air at once.</param>
    public SparkleParticleSystem(int maxSparkles) : base(maxSparkles) { }

    /// <inheritdoc/>
    protected override void InitializeConstants()
    {
        textureFilename = "mote";
        minNumParticles = FewestPerRise;
        maxNumParticles = MostPerRise;
        blendState = Blends.PremultipliedAdditive;
    }

    /// <inheritdoc/>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = new Vector2(RandomHelper.NextFloat(-Drift, Drift), -RandomHelper.NextFloat(RiseMin, RiseMax));
        var acceleration = new Vector2(RandomHelper.NextFloat(-Wander, Wander), 0f);

        p.Initialize(where, velocity, acceleration, Color.Transparent,
            lifetime: RandomHelper.NextFloat(LifeMin, LifeMax),
            scale: RandomHelper.NextFloat(ScaleMin, ScaleMax));
    }

    /// <inheritdoc/>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);

        // The lifetime works as a random number to pick the color and twinkle phase.
        // It fades in and out over its life so nothing pops.
        Color colour = Colours[(int)(particle.Lifetime * 1000f) % Colours.Length];
        float twinkle = 1f - TwinkleDepth * (0.5f + 0.5f * MathF.Sin(particle.TimeSinceStart * Twinkle + particle.Lifetime * 40f));
        float life = MathF.Sin(MathHelper.Pi * particle.Age);
        particle.Color = colour * (twinkle * life);
    }

    /// <summary>Releases a mote or two from somewhere on the water.</summary>
    /// <param name="water">The screen area they rise from.</param>
    public void Rise(Rectangle water) => AddParticles(water);
}
