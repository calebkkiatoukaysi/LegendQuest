using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Story;

namespace LegendQuest.Components;

/// <summary>
/// The Lantern Market quest board across the top of the screen: the forms' panel (cream marble, gold
/// and periwinkle enamel) with three columns of paper notes pinned to it, and the main quest glowing gold.
/// </summary>
/// <remarks>
/// Drawn behind the dialogue like a painting, so Fennick can walk you through it. It covers the room's
/// HUD and ends just above the speaker's name tag, so the tag never sits on a note.
/// </remarks>
public class QuestBoardSprite
{
    /// <summary>Board left edge and top, the same as the party cards' left edge so it covers the HUD whole, and the gap left above the name tag.</summary>
    private const int Left = PartyStrip.Left;
    private const int Top = 8;
    private const int TagGap = Ui.Tight;

    /// <summary>Padding inside the panel's rim, and the gap under the column headers.</summary>
    private const int Padding = 30;
    private const int HeaderGap = Ui.Tight;

    /// <summary>Column headers, in PostingColumn order.</summary>
    private static readonly string[] Headers = { "MONSTERS", "BANDITS", "LOST AND FOUND" };

    /// <summary>Gap between notes, text inset, room for the pin over the title, and the gaps under the title and the poster's name.</summary>
    private const int NoteGap = 14;
    private const int NoteInset = 12;
    private const int PinRoom = 6;
    private const int TitleGap = 2;
    private const int GiverGap = 4;

    /// <summary>Colors: paper, its plum shadow, the pin, and the poster's name in a soft plum lighter than the ink.</summary>
    private static readonly Color Paper = new(240, 230, 206);
    private static readonly Color PaperShadow = Palette.Shade * 0.45f;
    private static readonly Color Pin = Palette.Ember;
    private static readonly Color GiverInk = Palette.FadedDeep;

    /// <summary>Main quest glow pulse rate, in pulses per second.</summary>
    private const float PulseRate = 0.8f;

    private readonly FormPanel _panel = new();
    private Texture2D _pixel;
    private SpriteFont _detailFont;
    private float _clock;

    /// <summary>Loads the panel and the font, and makes the pixel for the notes.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice device)
    {
        _panel.LoadContent(content, device);
        _detailFont = content.Load<SpriteFont>("spectral-detail");
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Disposes the pixel.</summary>
    public void Unload() => _pixel?.Dispose();

    /// <summary>Advances the glow pulse.</summary>
    public void Update(GameTime gameTime) => _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;

    /// <summary>Draws the panel, headers and every note. Begins and ends its own batches, so call it between batches.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with.</param>
    /// <param name="alpha">Fade-in amount.</param>
    /// <param name="bottom">Where the board has to end: the top of the speaker's name tag, in screen pixels.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha, int bottom)
    {
        var board = new Rectangle(Left, Top, LegendQuestGame.ScreenWidth - Left * 2, Math.Max(0, bottom - TagGap - Top));
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.Draw(spriteBatch, board, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        var inside = new Rectangle(board.X + Padding, board.Y + Padding, board.Width - Padding * 2, board.Height - Padding * 2);
        int column = inside.Width / Headers.Length;
        for (int c = 0; c < Headers.Length; c++)
            Text.Draw(spriteBatch, _detailFont, Headers[c], inside.X + column * c + column / 2f, inside.Y, Palette.Heading * alpha, Palette.Shadow * alpha, centred: true);

        int noteWidth = column - NoteGap;
        int notesTop = inside.Y + _detailFont.LineSpacing + HeaderGap;
        var down = new int[Headers.Length];
        float pulse = 0.5f + 0.5f * MathF.Sin(_clock * PulseRate * MathHelper.TwoPi);
        foreach (Posting posting in Postings.All)
        {
            int c = (int)posting.Column;
            List<string> rows = Text.Wrap(posting.Text, _detailFont, noteWidth - NoteInset * 2);
            int height = NoteInset + PinRoom + _detailFont.LineSpacing + TitleGap + _detailFont.LineSpacing + GiverGap + rows.Count * _detailFont.LineSpacing + NoteInset;
            var note = new Rectangle(inside.X + column * c + NoteGap / 2, notesTop + down[c], noteWidth, height);
            down[c] += height + NoteGap;

            if (posting.Main) Fill(spriteBatch, Grow(note, 6), Palette.Gold * (alpha * (0.35f + 0.45f * pulse)));
            Fill(spriteBatch, new Rectangle(note.X + 4, note.Y + 5, note.Width, note.Height), PaperShadow * alpha);
            Fill(spriteBatch, note, Paper * alpha);
            Fill(spriteBatch, new Rectangle(note.Center.X - 4, note.Y + 4, 8, 8), Pin * alpha);

            float y = note.Y + NoteInset + PinRoom;
            Text.Draw(spriteBatch, _detailFont, posting.Title, note.X + NoteInset, y, Palette.Ink * alpha, Color.Transparent);
            y += _detailFont.LineSpacing + TitleGap;
            Text.Draw(spriteBatch, _detailFont, posting.Giver, note.X + NoteInset, y, GiverInk * alpha, Color.Transparent);
            y += _detailFont.LineSpacing + GiverGap;
            foreach (string row in rows)
            {
                Text.Draw(spriteBatch, _detailFont, row, note.X + NoteInset, y, Palette.Ink * alpha, Color.Transparent);
                y += _detailFont.LineSpacing;
            }
        }
        spriteBatch.End();
    }

    /// <summary>Fills a rectangle with a flat color.</summary>
    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color colour) => spriteBatch.Draw(_pixel, area, colour);

    /// <summary>Grows a rectangle by some pixels on every side.</summary>
    private static Rectangle Grow(Rectangle area, int by) => new(area.X - by, area.Y - by, area.Width + by * 2, area.Height + by * 2);
}
