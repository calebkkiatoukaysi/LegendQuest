using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The thin scroll bar beside a list that has more than fits: a track set into the panel and a gold
/// thumb showing where the visible part is. Shared by the item grids and the journal.
/// </summary>
public static class ScrollBar
{
    /// <summary>Bar width, and its gap from the list, in screen pixels.</summary>
    public const int Width = Ui.Hair;
    public const int Gap = Ui.Tight;

    /// <summary>Draws the track and thumb, if there's more than fits. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="pixel">One white pixel.</param>
    /// <param name="track">The bar's whole area, in screen pixels.</param>
    /// <param name="first">The first thing in view, counted in whatever the list scrolls by.</param>
    /// <param name="shown">How many are in view.</param>
    /// <param name="total">How many there are.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public static void Draw(SpriteBatch spriteBatch, Texture2D pixel, Rectangle track, float first, float shown, float total, float alpha,
        float layerDepth = Layers.RowMarker)
    {
        if (total <= shown) return;

        int thumbTop = track.Top + (int)MathF.Round(track.Height * first / total);
        int thumbHeight = Math.Max(Width * 2, (int)MathF.Round(track.Height * shown / total));
        spriteBatch.Draw(pixel, track, null, Palette.Well * alpha, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
        spriteBatch.Draw(pixel, new Rectangle(track.X, Math.Min(thumbTop, track.Bottom - thumbHeight), track.Width, thumbHeight), null,
            Palette.Trim * alpha, 0f, Vector2.Zero, SpriteEffects.None, layerDepth - 0.005f);
    }
}
