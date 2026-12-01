using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The tooltip card in combat. Shows an ability on the hotbar (cost, range, effect, uses left,
/// and why it can't be used) or a creature on the map (health, AC, conditions, and what the
/// selected ability would do to it).
/// </summary>
/// <remarks>
/// Rebuilt row by row each frame, then drawn as a panel sized to its widest row (up to a limit).
/// Goes above hotbar items, and below-right of the mouse on the map, flipped to stay on screen.
/// </remarks>
public class CombatCard
{
    /// <summary>Max card width and text inset, in screen pixels.</summary>
    private const int MostWidth = 470;
    private const int Inset = 14;

    /// <summary>Height of a gap row, as a fraction of a line.</summary>
    private const float GapShare = 0.4f;

    /// <summary>Distance from the anchor, offset from the mouse, and screen-edge margin, in screen pixels.</summary>
    private const int Beside = 10;
    private static readonly Point FromMouse = new(26, 28);
    private const int Margin = 12;

    /// <summary>The card's rows, top to bottom. Null text means a gap.</summary>
    private readonly List<(string Text, Color Colour)> _rows = new();

    private SpriteFont _font;
    private Texture2D _pixel;
    private float _width;
    private float _height;

    /// <summary>Whether the card has any rows.</summary>
    public bool Showing => _rows.Count > 0;

    /// <summary>Loads the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the panel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>("spectral-detail");
        _pixel = pixel;
    }

    /// <summary>Clears the card.</summary>
    public void Clear()
    {
        _rows.Clear();
        _width = 0f;
        _height = 0f;
    }

    /// <summary>Adds a line of text, wrapped to fit.</summary>
    public void Line(string text, Color colour)
    {
        if (string.IsNullOrEmpty(text)) return;
        foreach (string row in Text.Wrap(text, _font, MostWidth - Inset * 2))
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

    /// <summary>Draws the card centered above an anchor rectangle, kept on screen.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="anchor">What the card is about, in screen pixels.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawAbove(SpriteBatch spriteBatch, Rectangle anchor, float alpha)
    {
        Point size = Size();
        Draw(spriteBatch, new Point(anchor.Center.X - size.X / 2, anchor.Top - Beside - size.Y), alpha);
    }

    /// <summary>Draws the card below-right of the mouse, flipped to stay on screen.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawByMouse(SpriteBatch spriteBatch, Point mouse, float alpha)
    {
        Point size = Size();
        int x = mouse.X + FromMouse.X, y = mouse.Y + FromMouse.Y;
        if (x + size.X > LegendQuestGame.ScreenWidth - Margin) x = mouse.X - FromMouse.X - size.X;
        if (y + size.Y > LegendQuestGame.ScreenHeight - Margin) y = mouse.Y - FromMouse.Y - size.Y;
        Draw(spriteBatch, new Point(x, y), alpha);
    }

    /// <summary>Card size including insets.</summary>
    private Point Size() => new((int)MathF.Ceiling(_width) + Inset * 2, (int)MathF.Ceiling(_height) + Inset * 2);

    /// <summary>Draws the panel and rows at a point, clamped onto the screen.</summary>
    private void Draw(SpriteBatch spriteBatch, Point at, float alpha)
    {
        if (!Showing) return;

        Point size = Size();
        int x = Math.Clamp(at.X, Margin, LegendQuestGame.ScreenWidth - Margin - size.X);
        int y = Math.Clamp(at.Y, Margin, LegendQuestGame.ScreenHeight - Margin - size.Y);
        CombatStyle.DrawPanel(spriteBatch, _pixel, new Rectangle(x, y, size.X, size.Y), alpha);

        float row = y + Inset;
        foreach ((string text, Color colour) in _rows)
        {
            if (text is null)
            {
                row += _font.LineSpacing * GapShare;
                continue;
            }
            Text.Draw(spriteBatch, _font, text, x + Inset, row, colour * alpha, Palette.Shadow * alpha);
            row += _font.LineSpacing;
        }
    }
}
