using System;
using System.Diagnostics;

namespace LegendQuest.Components;

/// <summary>
/// The short fade-in every tooltip and hover card shares. It starts again when what the tip is about
/// changes, or after the tip has been hidden.
/// </summary>
/// <remarks>
/// Step it once per drawn frame (the game draws at 60 a second), then read Shown in each draw pass.
/// A tip that wasn't stepped for a moment was hidden, so it fades in again even if nobody called Hide.
/// </remarks>
public sealed class TipFade
{
    /// <summary>Fade-in time, and the length of one drawn frame, in seconds.</summary>
    private const float Seconds = 0.12f;
    private const float Frame = 1f / 60f;

    /// <summary>How long without a step counts as having been hidden, in seconds.</summary>
    private const double GapSeconds = 0.15;

    private object _about;
    private float _clock;
    private long _stepped;

    /// <summary>How visible the tip is, 0 to 1.</summary>
    public float Shown => Math.Clamp(_clock / Seconds, 0f, 1f);

    /// <summary>Advances the fade one frame, restarting it if the tip is about something new or was hidden.</summary>
    /// <param name="about">What the tip is about: any value that changes when the subject does.</param>
    /// <returns>How visible the tip is now, 0 to 1.</returns>
    public float Step(object about)
    {
        long now = Stopwatch.GetTimestamp();
        if (!Equals(about, _about) || Stopwatch.GetElapsedTime(_stepped, now).TotalSeconds > GapSeconds)
        {
            _about = about;
            _clock = 0f;
        }
        _stepped = now;
        _clock = MathF.Min(Seconds, _clock + Frame);
        return Shown;
    }

    /// <summary>Forgets the subject, so the next tip fades in again.</summary>
    public void Hide()
    {
        _about = null;
        _clock = 0f;
    }
}
