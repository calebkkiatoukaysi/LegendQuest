using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The auto attack swing timer: a thin bar above the hotbar that fills as the swing comes around
/// and flashes when it lands, so you can time skills between swings.
/// </summary>
/// <remarks>
/// It gets the swing progress each frame. When progress drops from near full to near empty, the
/// swing has landed and the bar flashes white. Dimmed when there's no swing (no target, out of range).
/// </remarks>
public class SwingTimer
{
    /// <summary>Fill color, and the landing flash duration and brightness.</summary>
    public static readonly Color Fill = new(170, 186, 222);
    private const float FlashSeconds = 0.22f;
    private const float FlashStrength = 0.9f;

    /// <summary>How big a drop in progress counts as a swing landing.</summary>
    private const float WrapDrop = 0.5f;

    /// <summary>Bar opacity when there's no swing.</summary>
    private const float Idle = 0.35f;

    private float _last = -1f;
    private float _flash;

    /// <summary>Records this frame's swing progress and updates the flash.</summary>
    /// <param name="progress">Swing progress, 0 to 1, or less than 0 for none.</param>
    /// <param name="seconds">Frame time, in seconds.</param>
    public void Update(float progress, float seconds)
    {
        if (progress >= 0f && _last >= 0f && _last - progress > WrapDrop) _flash = FlashSeconds;
        _last = progress;
        _flash = MathF.Max(0f, _flash - seconds);
    }

    /// <summary>Clears the last swing and flash, for a new fight.</summary>
    public void Reset()
    {
        _last = -1f;
        _flash = 0f;
    }

    /// <summary>Draws the bar and its fill. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="area">Bar area, in screen pixels.</param>
    /// <param name="progress">Swing progress, 0 to 1, or less than 0 for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudKit kit, Rectangle area, float progress, float alpha)
    {
        float a = progress < 0f ? alpha * Idle : alpha;
        kit.Bar(spriteBatch, area, MathF.Max(0f, progress), Fill, a);
        if (_flash > 0f)
            spriteBatch.Draw(kit.Pixel, area, Color.White * (FlashStrength * _flash / FlashSeconds * alpha));
    }
}
