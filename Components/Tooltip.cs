using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The name of whatever the mouse is over, and an optional line under it, next to the cursor.
/// </summary>
/// <remarks>
/// Shows below-right of the cursor, flipping sides near the screen edge and kept on the canvas. It's
/// the same plate, font, rule and short fade-in as the item tooltip and the fight's hover card
/// (TipLook). Call Show or Hide once per frame, then DrawCard in a point-sampled batch and DrawWords
/// in a linear one.
/// </remarks>
public class Tooltip
{
    private readonly TipFade _fade = new();

    private SpriteFont _font;
    private Texture2D _panel;
    private Texture2D _pixel;
    private string _name;
    private string _detail;

    /// <summary>Where the tooltip is this frame, or null if it isn't showing.</summary>
    public Rectangle? Area { get; private set; }

    /// <summary>Loads the font and the plate.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the rule (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>(TipLook.Font);
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _pixel = pixel;
    }

    /// <summary>Shows a tooltip by the cursor this frame.</summary>
    /// <param name="mouse">Cursor position, in screen pixels.</param>
    /// <param name="name">Name of the thing.</param>
    /// <param name="detail">Line under the name, or null.</param>
    /// <param name="avoid">A screen area to keep off (a toast that's up), or null.</param>
    public void Show(Point mouse, string name, string detail, Rectangle? avoid = null)
    {
        _name = name;
        _detail = detail;
        float wide = MathF.Max(_font.MeasureString(name).X, detail is null ? 0f : _font.MeasureString(detail).X);
        int width = (int)MathF.Ceiling(wide) + TipLook.InsetX * 2;
        int height = _font.LineSpacing * (detail is null ? 1 : 2) + TipLook.InsetY * 2 + (detail is null ? 0 : TipLook.RuleRoom);

        int x = mouse.X + TipLook.FromMouse.X, y = mouse.Y + TipLook.FromMouse.Y;
        if (x + width > LegendQuestGame.ScreenWidth - TipLook.Margin) x = mouse.X - TipLook.FromMouse.X - width;
        if (y + height > LegendQuestGame.ScreenHeight - TipLook.Margin) y = mouse.Y - TipLook.FromMouse.Y - height;
        x = Math.Clamp(x, TipLook.Margin, Math.Max(TipLook.Margin, LegendQuestGame.ScreenWidth - TipLook.Margin - width));
        y = Math.Clamp(y, TipLook.Margin, Math.Max(TipLook.Margin, LegendQuestGame.ScreenHeight - TipLook.Margin - height));
        var area = new Rectangle(x, y, width, height);
        if (avoid is Rectangle other && other.Intersects(area)) area.Y = other.Bottom + TipLook.Margin;
        Area = area;
        _fade.Step(name);
    }

    /// <summary>Hides the tooltip: the mouse is over nothing with a name this frame.</summary>
    public void Hide()
    {
        Area = null;
        _fade.Hide();
    }

    /// <summary>Draws the plate and the rule under the name. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCard(SpriteBatch spriteBatch, float alpha)
    {
        if (Area is not Rectangle area) return;

        float shown = alpha * _fade.Shown;
        HudPlate.Draw(spriteBatch, _panel, area, shown);
        if (_detail is not null) TipLook.DrawRule(spriteBatch, _pixel, area, _font.LineSpacing, shown);
    }

    /// <summary>Draws the name and the line under it. Use a linear-sampled batch, after DrawCard.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        if (Area is not Rectangle area) return;

        float shown = alpha * _fade.Shown;
        float x = area.X + TipLook.InsetX, y = area.Y + TipLook.InsetY;
        Text.Draw(spriteBatch, _font, _name, x, y, Palette.Bone * shown, Palette.Shadow * shown);
        if (_detail is not null)
            Text.Draw(spriteBatch, _font, _detail, x, y + _font.LineSpacing + TipLook.RuleRoom, Palette.Note * shown, Palette.Shadow * shown);
    }
}
