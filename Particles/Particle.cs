using Microsoft.Xna.Framework;

namespace LegendQuest.Particles;

/// <summary>
/// One particle in a particle system.
/// </summary>
/// <remarks>
/// Same struct as the particle system tutorial. It's a struct so a whole system is one array with
/// no garbage. Angular acceleration is dropped since nothing uses it (same as The Black Box).
/// </remarks>
public struct Particle
{
    /// <summary>Position in screen (or world) pixels.</summary>
    public Vector2 Position;

    /// <summary>Velocity in pixels per second.</summary>
    public Vector2 Velocity;

    /// <summary>Acceleration in pixels per second squared.</summary>
    public Vector2 Acceleration;

    /// <summary>Rotation in radians. Passed straight to SpriteBatch.Draw.</summary>
    public float Rotation;

    /// <summary>Spin speed in radians per second.</summary>
    public float AngularVelocity;

    /// <summary>Draw scale. 1 is the texture's own size.</summary>
    public float Scale;

    /// <summary>Lifetime in seconds.</summary>
    public float Lifetime;

    /// <summary>Time alive so far, in seconds.</summary>
    public float TimeSinceStart;

    /// <summary>Draw color. The textures are white, so this is the full color.</summary>
    public Color Color;

    /// <summary>Whether it's still alive and should be drawn.</summary>
    public bool Active => TimeSinceStart < Lifetime;

    /// <summary>How far through its life it is, 0 to 1.</summary>
    public float Age => TimeSinceStart / Lifetime;

    /// <summary>Sets up the particle, like the tutorial's Initialize.</summary>
    /// <param name="position">Start position.</param>
    /// <param name="velocity">Start velocity.</param>
    /// <param name="acceleration">Constant acceleration.</param>
    /// <param name="color">Start color.</param>
    /// <param name="lifetime">Lifetime in seconds.</param>
    /// <param name="scale">Start scale.</param>
    /// <param name="rotation">Start rotation.</param>
    /// <param name="angularVelocity">Spin speed.</param>
    public void Initialize(Vector2 position, Vector2 velocity, Vector2 acceleration, Color color,
        float lifetime = 1f, float scale = 1f, float rotation = 0f, float angularVelocity = 0f)
    {
        Position = position;
        Velocity = velocity;
        Acceleration = acceleration;
        Color = color;
        Lifetime = lifetime;
        TimeSinceStart = 0f;
        Scale = scale;
        Rotation = rotation;
        AngularVelocity = angularVelocity;
    }
}
