using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// A short message near the top of the screen for a few seconds, like what was in a chest, what a
/// sign says, or that a door is locked.
/// </summary>
/// <remarks>
/// Shows one at a time, in order. A new one cuts the current one short so a queue doesn't pile up.
/// Long messages (like a room description) wrap onto centered rows. It sits on the soft backing from
/// Text.DrawBacking so it reads over both bright and dark backgrounds.
/// </remarks>
public class Toast
{
    /// <summary>Fade-in and fade-out times, in seconds.</summary>
    private const float FadeInSeconds = 0.2f;
    private const float FadeOutSeconds = 0.5f;

    /// <summary>Base display time, plus extra per letter so long messages can be read.</summary>
    private const float HoldSeconds = 1.6f;
    private const float SecondsPerLetter = 0.04f;

    /// <summary>Top of the text, in screen pixels. Under the map name.</summary>
    private const float Top = 84f;

    /// <summary>Max row width before wrapping, in screen pixels.</summary>
    private const float RowWidth = 1240f;

    /// <summary>How far the backing extends past the text, horizontally and vertically, in screen pixels.</summary>
    private static readonly Vector2 Spread = new(70f, 26f);

    private static readonly Color BackingColor = new Color(48, 42, 108) * 0.88f;

    private readonly Queue<string> _waiting = new();

    private SpriteFont _font;
    private Texture2D _glow;
    private string _line;
    private List<string> _rows;
    private float _clock;

    /// <summary>Loads the font and the glow texture for the backing.</summary>
    public void LoadContent(ContentManager content)
    {
        _font = content.Load<SpriteFont>("spectral-ui");
        _glow = content.Load<Texture2D>("glow");
    }

    /// <summary>Queues a message after the current one.</summary>
    /// <param name="line">The message. It's shown in capitals, so map files can write it normally.</param>
    public void Show(string line)
    {
        _waiting.Enqueue(line.ToUpperInvariant());

        // Start fading out the current one now, if it isn't already.
        if (_line is not null) _clock = MathF.Max(_clock, Length(_line) - FadeOutSeconds);
    }

    /// <summary>Clears the current message and the queue. Used when a fight starts, since old messages no longer apply.</summary>
    public void Clear()
    {
        _waiting.Clear();
        _line = null;
    }

    /// <summary>Advances the current message and shows the next when it's done.</summary>
    public void Update(GameTime gameTime)
    {
        if (_line is null)
        {
            if (_waiting.Count == 0) return;
            _line = _waiting.Dequeue();
            _rows = Text.Wrap(_line, _font, RowWidth);
            _clock = 0f;
        }

        _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_clock >= Length(_line)) _line = null;
    }

    /// <summary>Draws the current message, if any, centered row by row.</summary>
    /// <param name="spriteBatch">Screen-space, back-to-front, linear-sampled batch.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        if (_line is null) return;

        float shown = MathF.Min(1f, MathF.Min(_clock / FadeInSeconds, (Length(_line) - _clock) / FadeOutSeconds)) * alpha;
        float widest = 0f;
        foreach (string row in _rows) widest = MathF.Max(widest, _font.MeasureString(row).X);
        float height = _rows.Count * _font.LineSpacing;

        var area = new Rectangle((int)(LegendQuestGame.ScreenWidth / 2f - widest / 2f), (int)(Top - Spread.Y),
            (int)widest, (int)(height + Spread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, area, (int)Spread.X, BackingColor * shown);

        for (int i = 0; i < _rows.Count; i++)
            Text.DrawCentered(spriteBatch, _font, _rows[i], Top + i * _font.LineSpacing, Palette.Heading * shown, Palette.Shadow * shown);
    }

    /// <summary>Total display time for a message, fades included.</summary>
    private static float Length(string line) => FadeInSeconds + HoldSeconds + line.Length * SecondsPerLetter + FadeOutSeconds;
}
