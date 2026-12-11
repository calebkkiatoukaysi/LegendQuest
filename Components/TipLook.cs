using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The look every tooltip shares: the room's cursor tooltip, the item tooltip and the fight's hover
/// card. A HudPlate, the detail font, the same insets, and a thin gold rule under the title.
/// </summary>
public static class TipLook
{
    /// <summary>The tooltips' font.</summary>
    public const string Font = "spectral-detail";

    /// <summary>Text inset from the plate's sides, and from its top and bottom, in screen pixels.</summary>
    public const int InsetX = 20;
    public const int InsetY = 12;

    /// <summary>The rule under the title: the room it takes, its thickness and its strength.</summary>
    public const int RuleRoom = 6;
    private const int RuleThickness = 2;
    private const float RuleStrength = 0.55f;

    /// <summary>Distance from the cursor to a tooltip beside it, and from a tooltip to the screen's edges, in screen pixels.</summary>
    public static readonly Point FromMouse = new(26, 28);
    public const int Margin = 12;

    /// <summary>Where a tooltip of a size goes by the mouse: below-right of it, or on the other side where that runs off the screen.</summary>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    /// <param name="size">The tooltip's size.</param>
    public static Point ByMouse(Point mouse, Point size)
    {
        int x = mouse.X + FromMouse.X, y = mouse.Y + FromMouse.Y;
        if (x + size.X > LegendQuestGame.ScreenWidth - Margin) x = mouse.X - FromMouse.X - size.X;
        if (y + size.Y > LegendQuestGame.ScreenHeight - Margin) y = mouse.Y - FromMouse.Y - size.Y;
        return new Point(x, y);
    }

    /// <summary>Draws the rule under a tooltip's one-line title. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="pixel">One white pixel.</param>
    /// <param name="plate">The tooltip's plate, in screen pixels.</param>
    /// <param name="lineSpacing">The font's line spacing.</param>
    /// <param name="alpha">Opacity.</param>
    /// <param name="layer">Sort key for a back-to-front batch.</param>
    public static void DrawRule(SpriteBatch spriteBatch, Texture2D pixel, Rectangle plate, int lineSpacing, float alpha, float layer = Layers.Selection)
    {
        var rule = new Rectangle(plate.X + InsetX, plate.Y + InsetY + lineSpacing + (RuleRoom - RuleThickness) / 2, plate.Width - InsetX * 2, RuleThickness);
        spriteBatch.Draw(pixel, rule, null, Palette.Trim * (RuleStrength * alpha), 0f, Vector2.Zero, SpriteEffects.None, layer);
    }
}
