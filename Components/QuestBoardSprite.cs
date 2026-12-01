using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Story;

namespace LegendQuest.Components;

/// <summary>
/// The Lantern Market quest board across the top of the screen: a cork board in a wooden frame
/// with three columns of notes, and the main quest glowing gold.
/// </summary>
/// <remarks>Drawn behind the dialogue like a painting, so Fennick can walk you through it.</remarks>
public class QuestBoardSprite
{
    /// <summary>Board area, and frame thickness.</summary>
    private static readonly Rectangle Bounds = new(230, 40, 1140, 540);
    private const int Frame = 18;

    /// <summary>Column headers, in PostingColumn order.</summary>
    private static readonly string[] Headers = { "MONSTERS", "BANDITS", "LOST AND FOUND" };

    /// <summary>Note width (height fits the text), gap between notes, top offset on the board, and text inset.</summary>
    private const int NoteWidth = 352;
    private const int NoteGap = 14;
    private const int NotesTop = 56;
    private const int NoteInset = 12;

    /// <summary>Colors: frame, cork, paper, pin, main quest glow, and a sepia for the poster's name that's lighter than the ink but still readable.</summary>
    private static readonly Color Wood = new(78, 48, 36);
    private static readonly Color WoodLight = new(132, 88, 58);
    private static readonly Color Cork = new(166, 122, 82);
    private static readonly Color Paper = new(236, 226, 198);
    private static readonly Color PaperShadow = new Color(40, 24, 20) * 0.45f;
    private static readonly Color Pin = new(196, 52, 60);
    private static readonly Color Glow = new(255, 214, 110);
    private static readonly Color GiverInk = new(138, 88, 64);

    /// <summary>Main quest glow pulse rate, in pulses per second.</summary>
    private const float PulseRate = 0.8f;

    private Texture2D _pixel;
    private SpriteFont _detailFont;
    private float _clock;

    /// <summary>Loads the font and makes the pixel for drawing.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice device)
    {
        _detailFont = content.Load<SpriteFont>("spectral-detail");
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Disposes the pixel.</summary>
    public void Unload() => _pixel?.Dispose();

    /// <summary>Advances the glow pulse.</summary>
    public void Update(GameTime gameTime) => _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;

    /// <summary>Draws the frame, cork, headers and every note.</summary>
    /// <param name="spriteBatch">Linear-sampled batch, for the text.</param>
    /// <param name="alpha">Fade-in amount.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        Fill(spriteBatch, Bounds, Wood * alpha);
        Fill(spriteBatch, new Rectangle(Bounds.X, Bounds.Y, Bounds.Width, 4), WoodLight * alpha);
        var cork = new Rectangle(Bounds.X + Frame, Bounds.Y + Frame, Bounds.Width - Frame * 2, Bounds.Height - Frame * 2);
        Fill(spriteBatch, cork, Cork * alpha);

        int column = cork.Width / Headers.Length;
        for (int c = 0; c < Headers.Length; c++)
            Text.Draw(spriteBatch, _detailFont, Headers[c], cork.X + column * c + column / 2f, cork.Y + 18f, Palette.Ink * alpha, Color.Transparent, centred: true);

        var down = new int[Headers.Length];
        float pulse = 0.5f + 0.5f * MathF.Sin(_clock * PulseRate * MathHelper.TwoPi);
        foreach (Posting posting in Postings.All)
        {
            int c = (int)posting.Column;
            List<string> rows = Text.Wrap(posting.Text, _detailFont, NoteWidth - NoteInset * 2);
            int height = NoteInset + 6 + _detailFont.LineSpacing + 2 + _detailFont.LineSpacing + 4 + rows.Count * _detailFont.LineSpacing + NoteInset;
            var note = new Rectangle(cork.X + column * c + (column - NoteWidth) / 2, cork.Y + NotesTop + down[c], NoteWidth, height);
            down[c] += height + NoteGap;

            if (posting.Main) Fill(spriteBatch, Grow(note, 6), Glow * (alpha * (0.35f + 0.45f * pulse)));
            Fill(spriteBatch, new Rectangle(note.X + 4, note.Y + 5, note.Width, note.Height), PaperShadow * alpha);
            Fill(spriteBatch, note, Paper * alpha);
            Fill(spriteBatch, new Rectangle(note.Center.X - 4, note.Y + 4, 8, 8), Pin * alpha);

            float y = note.Y + NoteInset + 6f;
            Text.Draw(spriteBatch, _detailFont, posting.Title, note.X + NoteInset, y, Palette.Ink * alpha, Color.Transparent);
            y += _detailFont.LineSpacing + 2f;
            Text.Draw(spriteBatch, _detailFont, posting.Giver, note.X + NoteInset, y, GiverInk * alpha, Color.Transparent);
            y += _detailFont.LineSpacing + 4f;
            foreach (string row in rows)
            {
                Text.Draw(spriteBatch, _detailFont, row, note.X + NoteInset, y, Palette.Ink * alpha, Color.Transparent);
                y += _detailFont.LineSpacing;
            }
        }
    }

    /// <summary>Fills a rectangle with a flat color.</summary>
    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color colour) => spriteBatch.Draw(_pixel, area, colour);

    /// <summary>Grows a rectangle by some pixels on every side.</summary>
    private static Rectangle Grow(Rectangle area, int by) => new(area.X - by, area.Y - by, area.Width + by * 2, area.Height + by * 2);
}
