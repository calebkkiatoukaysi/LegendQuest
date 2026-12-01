using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Particles;

/// <summary>
/// Blossom petals falling off the trees behind the title screen. They fall slowly, swing side to
/// side, and fade out near the bottom.
/// </summary>
/// <remarks>
/// Uses the tutorial's particle engine like the embers, but falling. The petal is pixel art cut
/// from one of my pictures, so it's point-sampled at the scene's 4x and never rotated (rotated
/// pixel art looks jagged). The swing is a sine on the sideways speed. The lifetime works as a
/// random number to pick each petal's swing speed, starting phase and tint.
/// </remarks>
public class PetalParticleSystem : ParticleSystem
{
    /// <summary>Petals per fall, min and max (exclusive).</summary>
    private const int FewestPerFall = 1;
    private const int MostPerFall = 3;

    /// <summary>Fall speed in screen pixels per second, and swing size and frequency.</summary>
    private const float FallMin = 26f;
    private const float FallMax = 52f;
    private const float SwingSpeed = 22f;
    private const float SwingRateMin = 0.6f;
    private const float SwingRateMax = 1.3f;

    /// <summary>Lifetime. Long enough to fall from a treetop to the terrace.</summary>
    private const float LifeMin = 9f;
    private const float LifeMax = 15f;

    /// <summary>Draw scale. Same 4x as the scene so the pixels match.</summary>
    private const float Scale = 4f;

    /// <summary>Fraction of its life when a petal starts fading.</summary>
    private const float FadeFrom = 0.75f;

    /// <summary>Possible petal tints. White keeps its own pink; the others darken it a little.</summary>
    private static readonly Color[] Tints = { Color.White, new(236, 220, 236), new(214, 196, 220) };

    /// <summary>Makes room for a set number of petals.</summary>
    /// <param name="maxPetals">Max petals in the air at once.</param>
    public PetalParticleSystem(int maxPetals) : base(maxPetals) { }

    /// <inheritdoc/>
    protected override void InitializeConstants()
    {
        textureFilename = "Title/petal";
        minNumParticles = FewestPerFall;
        maxNumParticles = MostPerFall;
        samplerState = SamplerState.PointClamp;
    }

    /// <inheritdoc/>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        float lifetime = RandomHelper.NextFloat(LifeMin, LifeMax);
        p.Initialize(where, new Vector2(0f, RandomHelper.NextFloat(FallMin, FallMax)), Vector2.Zero,
            Tints[(int)(lifetime * 1000f) % Tints.Length], lifetime, Scale);
    }

    /// <inheritdoc/>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        float rate = MathHelper.Lerp(SwingRateMin, SwingRateMax, particle.Lifetime % 1f);
        particle.Velocity.X = MathF.Sin((particle.TimeSinceStart * rate + particle.Lifetime) * MathHelper.TwoPi) * SwingSpeed;
        base.UpdateParticle(ref particle, dt);

        float age = particle.Age;
        Color tint = Tints[(int)(particle.Lifetime * 1000f) % Tints.Length];
        particle.Color = age > FadeFrom ? tint * (1f - (age - FadeFrom) / (1f - FadeFrom)) : tint;
    }

    /// <summary>Releases a petal or two from a tree.</summary>
    /// <param name="tree">The screen area of the tree's blossom.</param>
    public void Fall(Rectangle tree) => AddParticles(tree);
}
