using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The combat log: every roll written out in full, one line per event, in a panel on the left side.
/// </summary>
/// <remarks>
/// Spec 6.7's log: "SERA attacks GLOOMFANG: 14 + 5 = 19 vs AC 13 - HIT. 1d8+3 = 9 slashing."
/// Lines are added when the screen shows the event, not when the engine resolves it, so the log
/// never gets ahead of the fight. Long lines wrap and new ones fade in. L toggles it and the mouse
/// wheel scrolls. When hidden it shrinks to a small tab.
/// </remarks>
public class CombatLog
{
    /// <summary>Max rows kept before the oldest are dropped.</summary>
    private const int MostRows = 120;

    /// <summary>Rows visible at once.</summary>
    private const int ShownRows = 9;

    /// <summary>Panel left edge, width and bottom, in screen pixels.</summary>
    private const int Left = 24;
    private const int Width = 660;
    private const int Bottom = 708;

    /// <summary>Text inset and heading space, in screen pixels.</summary>
    private const int Inset = 12;
    private const int HeadingRoom = 6;

    /// <summary>Fade-in time for a new row, in seconds.</summary>
    private const float FadeInSeconds = 0.25f;

    /// <summary>Heading and hint text for the open panel and the hidden tab.</summary>
    private const string Heading = "COMBAT LOG";
    private const string HideHint = "L  ·  HIDE      WHEEL  ·  SCROLL";
    private const string ShowHint = "L  ·  COMBAT LOG";

    /// <summary>The rows, oldest first: text, color and age.</summary>
    private readonly List<(string Text, Color Colour, float Age)> _rows = new();

    private SpriteFont _font;
    private Texture2D _pixel;

    /// <summary>How many rows back from the newest the view is scrolled.</summary>
    private int _scroll;

    /// <summary>Whether the full panel is shown, or just the tab.</summary>
    public bool Shown { get; set; }

    /// <summary>Loads the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the panel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>("spectral-detail");
        _pixel = pixel;
    }

    /// <summary>Screen area of the panel (or the tab), for mouse hover checks.</summary>
    public Rectangle Bounds
    {
        get
        {
            int height = Shown ? Inset * 2 + HeadingRoom + _font.LineSpacing * (ShownRows + 1) : Inset * 2 + _font.LineSpacing;
            int width = Shown ? Width : (int)_font.MeasureString(ShowHint).X + Inset * 2;
            return new Rectangle(Left, Bottom - height, width, height);
        }
    }

    /// <summary>Adds a line, wrapped to the panel, and scrolls to the newest.</summary>
    public void Add(string line, Color colour)
    {
        if (string.IsNullOrEmpty(line)) return;
        foreach (string row in Text.Wrap(line, _font, Width - Inset * 2)) _rows.Add((row, colour, 0f));
        if (_rows.Count > MostRows) _rows.RemoveRange(0, _rows.Count - MostRows);
        _scroll = 0;
    }

    /// <summary>Clears the log for a new fight.</summary>
    public void Clear()
    {
        _rows.Clear();
        _scroll = 0;
    }

    /// <summary>Scrolls through the rows.</summary>
    /// <param name="steps">Rows to scroll. Positive goes back to older ones.</param>
    public void Scroll(int steps) => _scroll = Math.Clamp(_scroll + steps, 0, Math.Max(0, _rows.Count - ShownRows));

    /// <summary>Updates the fade-in of new rows.</summary>
    public void Update(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        for (int i = Math.Max(0, _rows.Count - ShownRows); i < _rows.Count; i++)
        {
            (string text, Color colour, float age) = _rows[i];
            if (age < FadeInSeconds) _rows[i] = (text, colour, age + seconds);
        }
    }

    /// <summary>Draws the panel and rows, or the tab if hidden.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        Rectangle bounds = Bounds;
        CombatStyle.DrawPanel(spriteBatch, _pixel, bounds, alpha);

        if (!Shown)
        {
            Text.Draw(spriteBatch, _font, ShowHint, bounds.Left + Inset, bounds.Top + Inset, Palette.Note * alpha, Palette.Shadow * alpha);
            return;
        }

        Text.Draw(spriteBatch, _font, Heading, bounds.Left + Inset, bounds.Top + Inset, Palette.Gold * alpha, Palette.Shadow * alpha);
        Text.Draw(spriteBatch, _font, HideHint, bounds.Right - Inset, bounds.Top + Inset, Palette.Note * alpha, Palette.Shadow * alpha, rightAligned: true);

        int last = _rows.Count - _scroll;
        int first = Math.Max(0, last - ShownRows);
        float y = bounds.Top + Inset + HeadingRoom + _font.LineSpacing;
        for (int i = first; i < last; i++)
        {
            (string text, Color colour, float age) = _rows[i];
            float shown = MathHelper.Clamp(age / FadeInSeconds, 0f, 1f) * alpha;
            Text.Draw(spriteBatch, _font, text, bounds.Left + Inset, y, colour * shown, Palette.Shadow * shown);
            y += _font.LineSpacing;
        }
    }
}
