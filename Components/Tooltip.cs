using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The name of whatever the mouse is over, and an optional line under it, next to the cursor.
/// </summary>
/// <remarks>
/// Shows below-right of the cursor, flipping sides near the screen edge so it's never cut off. Uses
/// the same backing as the toasts (Text.DrawBacking). In combat the second line will be the hit
/// chance and damage.
/// </remarks>
public class Tooltip
{
    /// <summary>Offset from the cursor, in screen pixels.</summary>
    private static readonly Vector2 Offset = new(28f, 30f);

    /// <summary>How far the backing extends past the text, horizontally and vertically.</summary>
    private static readonly Vector2 Spread = new(14f, 8f);

    private static readonly Color BackingColor = new Color(48, 42, 108) * 0.88f;

    private SpriteFont _font;
    private Texture2D _glow;

    /// <summary>Loads the font and the glow texture for the backing.</summary>
    public void LoadContent(ContentManager content)
    {
        _font = content.Load<SpriteFont>("spectral-detail");
        _glow = content.Load<Texture2D>("glow");
    }

    /// <summary>Draws a tooltip by the cursor.</summary>
    /// <param name="spriteBatch">Screen-space, back-to-front, linear-sampled batch.</param>
    /// <param name="mouse">Cursor position, in screen pixels.</param>
    /// <param name="name">Name of the thing.</param>
    /// <param name="detail">Line under the name, or null.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, Point mouse, string name, string detail, float alpha)
    {
        Vector2 nameSize = _font.MeasureString(name);
        Vector2 detailSize = detail is null ? Vector2.Zero : _font.MeasureString(detail);
        float width = MathF.Max(nameSize.X, detailSize.X);
        float height = _font.LineSpacing * (detail is null ? 1 : 2);

        float x = mouse.X + Offset.X, y = mouse.Y + Offset.Y;
        if (x + width + Spread.X * 2f > LegendQuestGame.ScreenWidth) x = mouse.X - Offset.X - width;
        if (y + height + Spread.Y * 2f > LegendQuestGame.ScreenHeight) y = mouse.Y - Offset.Y - height;

        var area = new Rectangle((int)x, (int)(y - Spread.Y), (int)width, (int)(height + Spread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, area, (int)Spread.X, BackingColor * alpha);

        Text.Draw(spriteBatch, _font, name, x, y, Palette.Bone * alpha, Palette.Shadow * alpha);
        if (detail is not null)
            Text.Draw(spriteBatch, _font, detail, x, y + _font.LineSpacing, Palette.Note * alpha, Palette.Shadow * alpha);
    }
}
