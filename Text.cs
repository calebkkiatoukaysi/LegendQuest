using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

/// <summary>
/// Text helpers used by every screen: drawing a line over its shadow, the soft backing behind text
/// on maps, cutting a line short with dots, and word wrapping.
/// </summary>
public static class Text
{
    /// <summary>What a line that's cut short ends with. The fonts have no single-character ellipsis.</summary>
    public const string Dots = "...";

    /// <summary>Each font's capital letter top and height, looked up once. Fonts unload with their screen, so the table doesn't keep them alive.</summary>
    private static readonly ConditionalWeakTable<SpriteFont, StrongBox<(float Top, float Height)>> CapsOf = new();

    /// <summary>Draws a line centered across the screen, over a hard offset shadow.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with.</param>
    /// <param name="font">The SpriteFont to measure and draw with.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="y">Top of the line, in screen pixels.</param>
    /// <param name="color">Text color.</param>
    /// <param name="shadow">Shadow color.</param>
    public static void DrawCentered(SpriteBatch spriteBatch, SpriteFont font, string text, float y, Color color, Color shadow) =>
        Draw(spriteBatch, font, text, LegendQuestGame.ScreenWidth / 2f, y, color, shadow, centred: true);

    /// <summary>Draws a line aligned to a point, over a hard offset shadow.</summary>
    /// <remarks>The shadow's offset shrinks with the text, so small text doesn't get a shadow as heavy as its letters.</remarks>
    /// <param name="spriteBatch">The SpriteBatch to draw with.</param>
    /// <param name="font">The SpriteFont to measure and draw with.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="x">The left edge, center, or right edge, depending on the flags.</param>
    /// <param name="y">Top of the line, in screen pixels.</param>
    /// <param name="color">Text color.</param>
    /// <param name="shadow">Shadow color.</param>
    /// <param name="centred">True to center the line on <paramref name="x"/>.</param>
    /// <param name="rightAligned">True to end the line at <paramref name="x"/>.</param>
    /// <param name="width">Max width in screen pixels. Longer lines are scaled down to fit, centered vertically, or cut short if <paramref name="dots"/> is set. 0 for no limit.</param>
    /// <param name="dots">True to cut a line that's too wide and end it with dots instead of shrinking it.</param>
    /// <param name="scale">Size of the text, as a fraction of the font. The line's top stays at <paramref name="y"/>.</param>
    public static void Draw(SpriteBatch spriteBatch, SpriteFont font, string text, float x, float y,
        Color color, Color shadow, bool centred = false, bool rightAligned = false, float width = 0f, bool dots = false, float scale = 1f)
    {
        if (string.IsNullOrEmpty(text)) return;

        if (dots && width > 0f) text = Fit(text, font, width / scale);
        Vector2 size = font.MeasureString(text) * scale;
        float fit = width > 0f && size.X > width ? width / size.X : 1f;
        size *= fit;
        float drawn = scale * fit;
        float left = centred ? x - size.X / 2f : rightAligned ? x - size.X : x;
        var position = new Vector2(MathF.Round(left), MathF.Round(y + font.LineSpacing * scale * (1f - fit) / 2f));

        spriteBatch.DrawString(font, text, position + ShadowOffset(drawn), shadow, 0f, Vector2.Zero, drawn, SpriteEffects.None, Layers.TextShadow);
        spriteBatch.DrawString(font, text, position, color, 0f, Vector2.Zero, drawn, SpriteEffects.None, Layers.Text);
    }

    /// <summary>How far a shadow sits from text drawn at a scale: the usual offset shrunk with it, in whole pixels, never less than one.</summary>
    /// <param name="scale">The text's scale.</param>
    public static Vector2 ShadowOffset(float scale) => new(
        MathF.Max(1f, MathF.Round(Palette.ShadowOffset.X * scale)),
        MathF.Max(1f, MathF.Round(Palette.ShadowOffset.Y * scale)));

    /// <summary>Top and height of a font's capital letters inside its line, in font pixels.</summary>
    /// <remarks>Spectral's line is much taller than its letters, so centering the line on a plate puts the letters low. Screens center on this instead.</remarks>
    /// <param name="font">The font.</param>
    public static (float Top, float Height) Caps(SpriteFont font) => CapsOf.GetValue(font, measured =>
    {
        SpriteFont.Glyph letter = measured.GetGlyphs()['H'];
        return new StrongBox<(float, float)>((letter.Cropping.Y, letter.BoundsInTexture.Height));
    }).Value;

    /// <summary>The Y to draw a line at so its capital letters are centered on a point.</summary>
    /// <param name="font">The font.</param>
    /// <param name="middle">Y to center the letters on, in screen pixels.</param>
    /// <param name="scale">The text's scale.</param>
    public static float CentredOn(SpriteFont font, float middle, float scale = 1f)
    {
        (float top, float height) = Caps(font);
        return middle - (top + height / 2f) * scale;
    }

    /// <summary>Cuts a line to fit a width, ending it with dots. A line that already fits comes back as is.</summary>
    /// <param name="text">The line.</param>
    /// <param name="font">The SpriteFont it'll be drawn in.</param>
    /// <param name="width">Max width in font pixels.</param>
    public static string Fit(string text, SpriteFont font, float width)
    {
        if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= width) return text;

        int keep = text.Length;
        while (keep > 0 && font.MeasureString(text[..keep].TrimEnd(' ', ',', ';', '.', ':') + Dots).X > width) keep--;
        return text[..keep].TrimEnd(' ', ',', ';', '.', ':') + Dots;
    }

    /// <summary>Draws a soft smudge behind text so it's readable over bright grass or dark ground.</summary>
    /// <remarks>
    /// The glow texture in the backing color, cut in three: a round cap on each side and the middle
    /// stretched between, so long lines don't fade at the ends like one stretched glow would. Needs a
    /// linear-sampled batch or the soft edge shows steps.
    /// </remarks>
    /// <param name="spriteBatch">The SpriteBatch to draw with, linear-sampled, back to front.</param>
    /// <param name="glow">The glow texture.</param>
    /// <param name="area">The text plus padding, in screen pixels. The round caps go outside this.</param>
    /// <param name="ends">Width of each round cap, in screen pixels.</param>
    /// <param name="color">Backing color, premultiplied, so scale it down to fade it.</param>
    public static void DrawBacking(SpriteBatch spriteBatch, Texture2D glow, Rectangle area, int ends, Color color)
    {
        int half = glow.Width / 2;
        spriteBatch.Draw(glow, new Rectangle(area.Left - ends, area.Top, ends, area.Height), new Rectangle(0, 0, half, glow.Height),
            color, 0f, Vector2.Zero, SpriteEffects.None, Layers.TextBacking);
        spriteBatch.Draw(glow, area, new Rectangle(half - 1, 0, 2, glow.Height),
            color, 0f, Vector2.Zero, SpriteEffects.None, Layers.TextBacking);
        spriteBatch.Draw(glow, new Rectangle(area.Right, area.Top, ends, area.Height), new Rectangle(half, 0, half, glow.Height),
            color, 0f, Vector2.Zero, SpriteEffects.None, Layers.TextBacking);
    }

    /// <summary>Word-wraps text to fit a width. A line break in the text starts a new row, and a word wider than the width is cut across rows.</summary>
    /// <param name="text">The text.</param>
    /// <param name="font">The SpriteFont it'll be drawn in.</param>
    /// <param name="width">Max row width in screen pixels.</param>
    public static List<string> Wrap(string text, SpriteFont font, float width)
    {
        var rows = new List<string>();
        string[] paragraphs = text.Split('\n');
        for (int i = 0; i < paragraphs.Length; i++)
        {
            var row = new StringBuilder();
            foreach (string word in paragraphs[i].Split(' '))
            {
                string rest = word;

                // A word that can't fit on a row of its own is cut into pieces that do.
                while (rest.Length > 1 && font.MeasureString(rest).X > width)
                {
                    if (row.Length > 0)
                    {
                        rows.Add(row.ToString());
                        row.Clear();
                    }
                    int take = 1;
                    while (take < rest.Length && font.MeasureString(rest[..(take + 1)]).X <= width) take++;
                    rows.Add(rest[..take]);
                    rest = rest[take..];
                }

                string tried = row.Length == 0 ? rest : row + " " + rest;
                if (row.Length > 0 && font.MeasureString(tried).X > width)
                {
                    rows.Add(row.ToString());
                    row.Clear().Append(rest);
                }
                else
                {
                    row.Clear().Append(tried);
                }
            }

            // An empty line between two others keeps its row. Empty text has no rows.
            if (row.Length > 0 || i < paragraphs.Length - 1 && rows.Count > 0) rows.Add(row.ToString());
        }
        return rows;
    }
}
