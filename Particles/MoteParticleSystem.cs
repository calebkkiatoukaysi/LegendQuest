using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Particles;

/// <summary>
/// Colored light motes in fights: warm ones rising off someone healed, spell color gathering around
/// a caster, radiant light falling on a foe, a trail behind a bolt.
/// </summary>
/// <remarks>
/// The Black Box's heal motes scaled to the map, in world pixels, one color per system. They drift
/// up (or down for falling light), sway, and fade in and out over a half sine so none pop.
/// mote.png drawn small and additive, like the sparks.
/// </remarks>
public class MoteParticleSystem : ParticleSystem
{
    /// <summary>Motes per cloud, min and max (exclusive).</summary>
    private const int FewestPerCloud = 8;
    private const int PerCloud = 14;

    /// <summary>Rise/fall speed and sway in world pixels per second, and acceleration per second.</summary>
    private const float SpeedMin = 8f;
    private const float SpeedMax = 26f;
    private const float Sway = 7f;
    private const float Lift = 10f;

    /// <summary>Lifetime in seconds, and draw size (mote.png is 8 pixels across).</summary>
    private const float LifeMin = 0.6f;
    private const float LifeMax = 1.25f;
    private const float ScaleMin = 0.22f;
    private const float ScaleMax = 0.45f;

    /// <summary>The color of every mote.</summary>
    private readonly Color _colour;

    /// <summary>Which way the next cloud drifts: -1 up, 1 down.</summary>
    private float _drift = -1f;

    /// <summary>Makes room for a few clouds of one color at once.</summary>
    /// <param name="maxClouds">Max clouds in the air together.</param>
    /// <param name="colour">Their color.</param>
    public MoteParticleSystem(int maxClouds, Color colour) : base(maxClouds * PerCloud) => _colour = colour;

    /// <inheritdoc/>
    protected override void InitializeConstants()
    {
        textureFilename = "mote";
        minNumParticles = FewestPerCloud;
        maxNumParticles = PerCloud;
        blendState = Blends.PremultipliedAdditive;
    }

    /// <inheritdoc/>
    protected override void InitializeParticle(ref Particle p, Vector2 where)
    {
        var velocity = new Vector2(RandomHelper.NextFloat(-Sway, Sway), _drift * RandomHelper.NextFloat(SpeedMin, SpeedMax));

        p.Initialize(where, velocity, new Vector2(0f, _drift * Lift), Color.Transparent,
            lifetime: RandomHelper.NextFloat(LifeMin, LifeMax),
            scale: RandomHelper.NextFloat(ScaleMin, ScaleMax));
    }

    /// <inheritdoc/>
    protected override void UpdateParticle(ref Particle particle, float dt)
    {
        base.UpdateParticle(ref particle, dt);
        particle.Color = _colour * MathF.Sin(MathF.PI * particle.Age);
    }

    /// <summary>Releases a cloud of motes.</summary>
    /// <param name="area">Where they start, anywhere inside it, in world pixels.</param>
    /// <param name="falling">Whether they drift down instead of up.</param>
    public void Release(Rectangle area, bool falling)
    {
        _drift = falling ? 1f : -1f;
        AddParticles(area);
    }
}
