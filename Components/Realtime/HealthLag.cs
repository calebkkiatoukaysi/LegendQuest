using System;
using System.Collections.Generic;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The pale section at the end of a health bar showing damage just taken. It holds briefly after a
/// hit, then drains down to the current health, so big hits look big.
/// </summary>
/// <remarks>Tracked per character id by each component that draws a health bar, and stepped once per frame.</remarks>
public class HealthLag
{
    /// <summary>Hold time after a hit, and drain rate (fraction of the bar per second).</summary>
    private const float HoldSeconds = 0.4f;
    private const float DrainRate = 0.7f;

    /// <summary>Per-character lag: its end, hold time left, and last frame's health.</summary>
    private readonly Dictionary<string, (float Shown, float Hold, float Last)> _lags = new(StringComparer.Ordinal);

    /// <summary>Updates a character's lag for this frame. Never below their health; holds after each hit, then catches up.</summary>
    /// <param name="id">Character id.</param>
    /// <param name="share">Current health, 0 to 1.</param>
    /// <param name="seconds">Frame time, in seconds.</param>
    /// <returns>The lag's end, 0 to 1.</returns>
    public float Step(string id, float share, float seconds)
    {
        string key = id ?? string.Empty;
        if (!_lags.TryGetValue(key, out (float Shown, float Hold, float Last) lag) || share >= lag.Shown)
        {
            _lags[key] = (share, 0f, share);
            return share;
        }

        if (share < lag.Last) lag.Hold = HoldSeconds;
        else if (lag.Hold > 0f) lag.Hold -= seconds;
        else lag.Shown = MathF.Max(share, lag.Shown - DrainRate * seconds);
        lag.Last = share;
        _lags[key] = lag;
        return lag.Shown;
    }

    /// <summary>Sets a character's lag directly, for a screenshot of a hit just taken.</summary>
    /// <param name="id">Character id.</param>
    /// <param name="shown">Lag end, 0 to 1.</param>
    /// <param name="share">Current health, 0 to 1.</param>
    public void Set(string id, float shown, float share) => _lags[id ?? string.Empty] = (shown, HoldSeconds * 100f, share);

    /// <summary>Clears all lags, for a new fight.</summary>
    public void Clear() => _lags.Clear();
}
