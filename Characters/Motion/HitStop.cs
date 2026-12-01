using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters.Motion;

/// <summary>Which side of a hit a frozen figure is on.</summary>
public enum HitStopRole
{
    /// <summary>The one that got hit: fully frozen and shaking.</summary>
    Victim,

    /// <summary>The one that hit: moves very slowly, no shake.</summary>
    Attacker,
}

/// <summary>
/// Hit-stop for one figure: its clock freezes for a few frames when a hit lands while the rest of
/// the world keeps going.
/// </summary>
/// <remarks>
/// Follows Sakurai's rules from fighting games: the victim shakes and the attacker doesn't. The
/// shake is horizontal on the ground (vertical in the air), tapers off, and only moves the picture,
/// not the position. The attacker keeps creeping forward a little so the hit feels like it pushes
/// through. Only the two fighters freeze. While it's on, the figure's clip, springs, nudges and
/// flash fade are paused (Scale gives how much time they get).
/// </remarks>
public struct HitStop
{
    /// <summary>Time scale for a frozen attacker, enough to creep.</summary>
    public const float Creep = 0.08f;

    /// <summary>Frames the shake holds each side before switching. Two reads well at 60 fps.</summary>
    private const int ShakeFrames = 2;

    private float _left, _length, _clock;
    private float _pixels;
    private Vector2 _axis;

    /// <summary>Whether it's frozen right now.</summary>
    public readonly bool Active => _left > 0f;

    /// <summary>Which side of the hit it's on.</summary>
    public HitStopRole Role { get; private set; }

    /// <summary>
    /// Freezes for a number of frames, or keeps a longer freeze already running. The victim shakes by
    /// up to <paramref name="pixels"/> along <paramref name="axis"/>.
    /// </summary>
    /// <param name="frames">How long, at 60 per second.</param>
    /// <param name="role">Which side of the hit it's on.</param>
    /// <param name="pixels">Starting shake distance for the victim, in world pixels (1 to 2).</param>
    /// <param name="axis">Shake direction: (1, 0) on the ground, (0, 1) in the air.</param>
    public void Start(int frames, HitStopRole role, float pixels = 1.5f, Vector2? axis = null)
    {
        float seconds = Feel.Seconds(Math.Max(0, frames));
        if (seconds <= _left) return;
        _left = _length = seconds;
        _clock = 0f;
        Role = role;
        _pixels = pixels;
        _axis = axis ?? Vector2.UnitX;
    }

    /// <summary>
    /// Advances its own clock in real seconds and returns how many of the figure's seconds pass this
    /// update: none for a frozen victim, a little for a frozen attacker, all of them otherwise.
    /// </summary>
    /// <param name="seconds">Real seconds since the last update.</param>
    public float Scale(float seconds)
    {
        if (_left <= 0f) return seconds;
        float frozen = MathF.Min(seconds, _left);
        _left -= frozen;
        _clock += frozen;
        float free = seconds - frozen;
        return free + frozen * (Role == HitStopRole.Attacker ? Creep : 0f);
    }

    /// <summary>Picture offset from the figure's position: the victim's shake, switching sides every two frames and tapering off. Zero for an attacker or when not frozen.</summary>
    public readonly Vector2 Offset
    {
        get
        {
            if (_left <= 0f || Role != HitStopRole.Victim || _length <= 0f) return Vector2.Zero;
            int frame = (int)(_clock * Feel.FramesPerSecond);
            float side = frame / ShakeFrames % 2 == 0 ? 1f : -1f;
            float taper = _left / _length;
            return _axis * (side * _pixels * (0.35f + 0.65f * taper));
        }
    }
}
