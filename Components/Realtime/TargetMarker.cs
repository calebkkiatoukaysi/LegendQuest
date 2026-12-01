using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// Target markers in the world: a soft ellipse under the target's feet (red for enemies, gold for
/// allies) and a small chevron bobbing over its nameplate.
/// </summary>
/// <remarks>
/// The ring draws under the characters (DrawRing, with other ground marks, before the characters)
/// and the chevron on top (DrawChevron, with the nameplates). Both are in screen space, using the
/// feet and plate positions from the screen.
/// </remarks>
public static class TargetMarker
{
    /// <summary>Minimum ellipse width, in screen pixels.</summary>
    private const float RingWidth = 64f;

    /// <summary>Minimum ellipse width relative to the figure's width.</summary>
    private const float RingWiden = 1.15f;

    /// <summary>Chevron width, height, gap above the plate, and bob distance and speed.</summary>
    private const int ChevronWidth = 14;
    private const int ChevronHeight = 8;
    private const int ChevronLift = 6;
    private const float BobReach = 3f;
    private const float BobRate = 1.6f;

    /// <summary>How far above the plate top the chevron reaches at the top of its bob, in screen pixels, so other overlays can stay clear.</summary>
    public const int ChevronRoom = ChevronLift + ChevronHeight + (int)BobReach + 1;

    /// <summary>Draws the ellipse under the target's feet. Use a linear-sampled batch, before the characters.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="feet">Feet position, in screen pixels.</param>
    /// <param name="width">Figure width, in screen pixels.</param>
    /// <param name="foe">Whether it's an enemy.</param>
    /// <param name="alpha">Opacity.</param>
    public static void DrawRing(SpriteBatch spriteBatch, HudKit kit, Vector2 feet, float width, bool foe, float alpha)
    {
        float wide = MathF.Max(RingWidth, width * RingWiden), high = wide * .42f;
        var at = new Vector2(MathF.Round(feet.X - wide / 2f), MathF.Round(feet.Y - high / 2f));
        Color colour = (foe ? HudKit.FoeHealth : Palette.Gold) * (alpha * kit.Pulse(.8f, .85f));
        spriteBatch.Draw(kit.TargetRing, at, null, colour, 0f, Vector2.Zero,
            new Vector2(wide / kit.TargetRing.Width, high / kit.TargetRing.Height), SpriteEffects.None, 0f);
    }

    /// <summary>Draws the chevron above the target's plate, pointing down. Use a point-sampled batch, after the plates.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="over">Top center of the plate, in screen pixels.</param>
    /// <param name="foe">Whether it's an enemy (red) or an ally (gold).</param>
    /// <param name="alpha">Opacity.</param>
    public static void DrawChevron(SpriteBatch spriteBatch, HudKit kit, Vector2 over, bool foe, float alpha)
    {
        float bob = MathF.Round(BobReach * (0.5f + 0.5f * MathF.Sin(kit.Clock * BobRate * MathHelper.TwoPi)));
        int top = (int)(over.Y - ChevronLift - ChevronHeight - bob);
        int left = (int)MathF.Round(over.X - ChevronWidth / 2f);
        Color fill = (foe ? HudKit.FoeHealth : Palette.Gold) * alpha;
        Color edge = HudKit.BarEdge * alpha;
        for (int row = -1; row <= ChevronHeight; row++)
        {
            int half = ChevronWidth / 2 - row * ChevronWidth / 2 / ChevronHeight;
            if (half <= 0) half = 1;
            int width = half * 2;
            int x = left + ChevronWidth / 2 - half;
            spriteBatch.Draw(kit.Pixel, new Rectangle(x - 1, top + row, width + 2, 1), edge);
            if (row >= 0 && row < ChevronHeight)
                spriteBatch.Draw(kit.Pixel, new Rectangle(x, top + row, width, 1), row == 0 ? Color.Lerp(fill, Color.White * alpha, 0.5f) : fill);
        }
    }
}
