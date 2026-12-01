using System;

namespace LegendQuest.Characters.Motion;

/// <summary>
/// A second-order follower: a value that chases a target like a weight on a spring. Used for
/// things that hang and swing (a skirt, a cape).
/// </summary>
/// <remarks>
/// The damped-spring form from t3ssel8r's "giving personality to procedural animations":
/// <c>y + k1·y' + k2·y'' = x + k3·x'</c>, with k1 = ζ/(πf), k2 = 1/(2πf)², k3 = rζ/(2πf).
/// f is the speed (hertz), ζ the damping (under 1 overshoots), r the initial response (0 slow,
/// 1 immediate, over 1 anticipates). Stepped semi-implicitly with k2 clamped so a long frame can't
/// blow it up. A zero step leaves it alone, so hit-stop holds it.
/// </remarks>
public sealed class Spring
{
    private readonly float _k1, _k2, _k3;
    private float _x, _y, _v;
    private bool _started;

    /// <summary>Creates a spring.</summary>
    /// <param name="frequency">Speed, in hertz.</param>
    /// <param name="damping">Damping. Under 1 overshoots and swings back.</param>
    /// <param name="response">Initial response: 0 slow, 1 immediate, over 1 anticipates.</param>
    public Spring(float frequency, float damping, float response = 0f)
    {
        float w = MathF.PI * 2f * frequency;
        _k1 = damping / (MathF.PI * frequency);
        _k2 = 1f / (w * w);
        _k3 = response * damping / w;
    }

    /// <summary>Sets it to a value at rest.</summary>
    public void Reset(float value)
    {
        _x = _y = value;
        _v = 0f;
        _started = true;
    }

    /// <summary>Moves it toward the target.</summary>
    /// <param name="seconds">Time since the last update. Nothing happens for zero.</param>
    /// <param name="target">Current target.</param>
    /// <returns>The new value.</returns>
    public float Update(float seconds, float target)
    {
        if (!_started) Reset(target);
        if (seconds <= 0f) return _y;
        float t = MathF.Min(seconds, 1f / 20f);
        float xd = (target - _x) / t;
        _x = target;
        float k2 = MathF.Max(_k2, MathF.Max(t * t / 2f + t * _k1 / 2f, t * _k1));
        _y += t * _v;
        _v += t * (target + _k3 * xd - _y - _k1 * _v) / k2;
        return _y;
    }
}
