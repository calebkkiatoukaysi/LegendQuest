using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components.Realtime;

namespace LegendQuest.Components;

/// <summary>
/// The combat log: every roll written out in full, one line per event, in a plate in the top right
/// corner, where a fight never puts anyone.
/// </summary>
/// <remarks>
/// Spec 6.7's log: "SERA attacks GLOOMFANG: 14 + 5 = 19 vs AC 13 - HIT. 1d8+3 = 9 slashing."
/// Lines are added when the screen shows the event, not when the engine resolves it, so the log
/// never gets ahead of the fight. Long lines wrap and new ones fade in. L toggles it and the mouse
/// wheel scrolls. Its keys are in the left wing of the bottom bar: L and LOG while it's hidden (a
/// click there opens it too), L, HIDE and the wheel while it's open. The plate draws in a
/// point-sampled batch and the text in a linear one after.
/// </remarks>
public class CombatLog
{
    /// <summary>Max rows kept before the oldest are dropped.</summary>
    private const int MostRows = 120;

    /// <summary>Rows visible at once.</summary>
    private const int ShownRows = 9;

    /// <summary>Plate width, and its distance from the screen's top and right, in screen pixels.</summary>
    private const int Width = 388;
    private const int Top = 16;
    private const int Right = 16;

    /// <summary>Text inset, the heading's drop, and the gap under the heading, in screen pixels.</summary>
    private const int Inset = 18;
    private const int HeadingDrop = 10;
    private const int HeadingRoom = 4;

    /// <summary>Fade-in time for a new row, in seconds.</summary>
    private const float FadeInSeconds = 0.25f;

    private const string Heading = "COMBAT LOG";

    /// <summary>The keys in the bottom bar's left wing, hidden and open.</summary>
    private static readonly KeyHint[] ShowHints = { new("L", "LOG") };
    private static readonly KeyHint[] HideHints = { new("L", "HIDE LOG"), new(KeyCaps.Wheel, "SCROLL") };

    /// <summary>The rows, oldest first: text, color and age.</summary>
    private readonly List<(string Text, Color Colour, float Age)> _rows = new();

    private readonly KeyHints _hints = new();

    private SpriteFont _heading;
    private SpriteFont _font;
    private Texture2D _panel;

    /// <summary>How many rows back from the newest the view is scrolled.</summary>
    private int _scroll;

    /// <summary>Whether the full plate is shown, or just its key in the bottom bar.</summary>
    public bool Shown { get; set; }

    /// <summary>Loads the fonts, the plate and the key caps.</summary>
    /// <param name="content">The content manager to load with.</param>
    public void LoadContent(ContentManager content)
    {
        _heading = content.Load<SpriteFont>("spectral-detail");
        _font = content.Load<SpriteFont>(HudKit.SmallFont);
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _hints.LoadContent(content);
    }

    /// <summary>Screen area of the plate, or of its key in the bottom bar while it's hidden, for mouse checks.</summary>
    public Rectangle Bounds
    {
        get
        {
            if (!Shown) return new Rectangle(Hotbar.WingMargin, Hotbar.HintTop, (int)MathF.Ceiling(_hints.Measure(ShowHints)), (int)KeyHints.Height);
            int height = HeadingDrop + _heading.LineSpacing + HeadingRoom + _font.LineSpacing * ShownRows + Inset;
            return new Rectangle(LegendQuestGame.ScreenWidth - Right - Width, Top, Width, height);
        }
    }

    /// <summary>Adds a line, wrapped to the plate, and scrolls to the newest.</summary>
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

    /// <summary>Draws the plate if the log is open, and its key caps in the bottom bar. Use a point-sampled batch, after the HUD's art.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawArt(SpriteBatch spriteBatch, float alpha)
    {
        if (Shown) HudPlate.Draw(spriteBatch, _panel, Bounds, alpha);
        _hints.DrawCaps(spriteBatch, Shown ? HideHints : ShowHints, HintsAt, alpha);
    }

    /// <summary>Draws the heading and rows if the log is open, and its keys' labels. Use a linear-sampled batch, after DrawArt.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        _hints.DrawWords(spriteBatch, Shown ? HideHints : ShowHints, HintsAt, Palette.Note, alpha, outlined: false);
        if (!Shown) return;

        Rectangle bounds = Bounds;
        Text.Draw(spriteBatch, _heading, Heading, bounds.Left + Inset, bounds.Top + HeadingDrop, Palette.Gold * alpha, Palette.Shadow * alpha);

        int last = _rows.Count - _scroll;
        int first = Math.Max(0, last - ShownRows);
        float y = bounds.Top + HeadingDrop + _heading.LineSpacing + HeadingRoom;
        for (int i = first; i < last; i++)
        {
            (string text, Color colour, float age) = _rows[i];
            float shown = MathHelper.Clamp(age / FadeInSeconds, 0f, 1f) * alpha;
            Text.Draw(spriteBatch, _font, text, bounds.Left + Inset, y, colour * shown, Palette.Shadow * shown);
            y += _font.LineSpacing;
        }
    }

    /// <summary>Where the keys start in the bottom bar's left wing.</summary>
    private static Vector2 HintsAt => new(Hotbar.WingMargin, Hotbar.HintTop);
}
