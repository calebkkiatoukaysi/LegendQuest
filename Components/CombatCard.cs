using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The hover card in combat. Shows an ability on the hotbar (cost, range, effect, uses left,
/// and why it can't be used), an aura, or a fighter in the room (health, AC, what they're casting,
/// and what clicking them does).
/// </summary>
/// <remarks>
/// Rebuilt row by row each frame something is hovered, then placed (above a hotbar slot, or
/// below-right of the mouse, flipped to stay on screen and moved off anything in Avoid), then drawn
/// in two passes: the plate point-sampled, the rows linear. It's the same plate, font, gold rule
/// under the title and short fade-in as the room's tooltip and the item tooltip. Call Hide on a frame
/// nothing is hovered, so the next card fades in again.
/// </remarks>
public class CombatCard
{
    /// <summary>Max card width, in screen pixels.</summary>
    private const int MostWidth = 470;

    /// <summary>Height of a gap row, as a fraction of a line.</summary>
    private const float GapShare = 0.4f;

    /// <summary>Distance from the anchor, in screen pixels.</summary>
    private const int Beside = 10;

    /// <summary>The card's rows, top to bottom. Null text means a gap.</summary>
    private readonly List<(string Text, Color Colour)> _rows = new();

    private readonly TipFade _fade = new();

    private SpriteFont _font;
    private Texture2D _panel;
    private Texture2D _pixel;
    private float _width;
    private float _height;

    /// <summary>Where the card is this frame, or null if it isn't showing.</summary>
    public Rectangle? Area { get; private set; }

    /// <summary>Screen areas the card keeps off (a banner across the screen). Set before placing.</summary>
    public List<Rectangle> Avoid { get; } = new();

    /// <summary>Whether the card has any rows.</summary>
    public bool Showing => _rows.Count > 0;

    /// <summary>Loads the font and the plate.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the rule under the title (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>(TipLook.Font);
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _pixel = pixel;
    }

    /// <summary>Clears the card's rows.</summary>
    public void Clear()
    {
        _rows.Clear();
        _width = 0f;
        _height = 0f;
    }

    /// <summary>Clears the card and its place: nothing is hovered this frame.</summary>
    public void Hide()
    {
        Clear();
        Area = null;
        _fade.Hide();
    }

    /// <summary>Adds a line of text, wrapped to fit.</summary>
    public void Line(string text, Color colour)
    {
        if (string.IsNullOrEmpty(text)) return;
        foreach (string row in Text.Wrap(text, _font, MostWidth - TipLook.InsetX * 2))
        {
            _rows.Add((row, colour));
            _width = MathF.Max(_width, _font.MeasureString(row).X);
            _height += _font.LineSpacing;
        }
    }

    /// <summary>Adds a gap, unless the card is empty or already ends in a gap.</summary>
    public void Gap()
    {
        if (_rows.Count == 0 || _rows[^1].Text is null) return;
        _rows.Add((null, Color.Transparent));
        _height += _font.LineSpacing * GapShare;
    }

    /// <summary>Places the card centered above an anchor rectangle, kept on screen.</summary>
    /// <param name="anchor">What the card is about, in screen pixels.</param>
    public void PlaceAbove(Rectangle anchor)
    {
        Point size = Size();
        Place(new Point(anchor.Center.X - size.X / 2, anchor.Top - Beside - size.Y));
    }

    /// <summary>Places the card below-right of the mouse, flipped to stay on screen.</summary>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    public void PlaceByMouse(Point mouse)
    {
        Point size = Size();
        int x = mouse.X + TipLook.FromMouse.X, y = mouse.Y + TipLook.FromMouse.Y;
        if (x + size.X > LegendQuestGame.ScreenWidth - TipLook.Margin) x = mouse.X - TipLook.FromMouse.X - size.X;
        if (y + size.Y > LegendQuestGame.ScreenHeight - TipLook.Margin) y = mouse.Y - TipLook.FromMouse.Y - size.Y;
        Place(new Point(x, y));
    }

    /// <summary>Draws the card's plate and the rule under its title. Use a point-sampled batch, after everything it covers.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawArt(SpriteBatch spriteBatch, float alpha)
    {
        if (Area is not Rectangle area) return;

        float shown = alpha * _fade.Shown;
        HudPlate.Draw(spriteBatch, _panel, area, shown);
        if (_rows.Count > 1) TipLook.DrawRule(spriteBatch, _pixel, area, _font.LineSpacing, shown);
    }

    /// <summary>Draws the card's rows. Use a linear-sampled batch, after DrawArt.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        if (Area is not Rectangle area) return;

        float shown = alpha * _fade.Shown;
        float row = area.Y + TipLook.InsetY;
        for (int i = 0; i < _rows.Count; i++)
        {
            (string text, Color colour) = _rows[i];
            if (text is null)
            {
                row += _font.LineSpacing * GapShare;
                continue;
            }
            Text.Draw(spriteBatch, _font, text, area.X + TipLook.InsetX, row, colour * shown, Palette.Shadow * shown);
            row += _font.LineSpacing + (i == 0 ? TipLook.RuleRoom : 0);
        }
    }

    /// <summary>Card size including insets.</summary>
    private Point Size() => new((int)MathF.Ceiling(_width) + TipLook.InsetX * 2, (int)MathF.Ceiling(_height) + TipLook.InsetY * 2 + (_rows.Count > 1 ? TipLook.RuleRoom : 0));

    /// <summary>Settles the card at a point: clamped onto the screen, moved off anything in Avoid, and its fade stepped.</summary>
    private void Place(Point at)
    {
        if (!Showing)
        {
            Hide();
            return;
        }

        Point size = Size();
        int margin = TipLook.Margin;
        int mostX = Math.Max(margin, LegendQuestGame.ScreenWidth - margin - size.X), mostY = Math.Max(margin, LegendQuestGame.ScreenHeight - margin - size.Y);
        var area = new Rectangle(Math.Clamp(at.X, margin, mostX), Math.Clamp(at.Y, margin, mostY), size.X, size.Y);
        foreach (Rectangle other in Avoid)
        {
            if (!other.Intersects(area)) continue;
            // Under it if there's room, else over it.
            int under = other.Bottom + Beside, over = other.Top - Beside - size.Y;
            area.Y = under <= mostY ? under : Math.Max(margin, over);
        }
        Area = area;
        _fade.Step(_rows[0].Text);
    }
}
