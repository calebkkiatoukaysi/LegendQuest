using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

/// <summary>
/// Text helpers used by every screen: drawing a line over its shadow, the dark backing behind text
/// on maps, and word wrapping.
/// </summary>
public static class Text
{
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
    /// <param name="spriteBatch">The SpriteBatch to draw with.</param>
    /// <param name="font">The SpriteFont to measure and draw with.</param>
    /// <param name="text">The text to draw.</param>
    /// <param name="x">The left edge, center, or right edge, depending on the flags.</param>
    /// <param name="y">Top of the line, in screen pixels.</param>
    /// <param name="color">Text color.</param>
    /// <param name="shadow">Shadow color.</param>
    /// <param name="centred">True to center the line on <paramref name="x"/>.</param>
    /// <param name="rightAligned">True to end the line at <paramref name="x"/>.</param>
    /// <param name="width">Max width in screen pixels. Longer lines are scaled down to fit, centered vertically. 0 for no limit.</param>
    public static void Draw(SpriteBatch spriteBatch, SpriteFont font, string text, float x, float y,
        Color color, Color shadow, bool centred = false, bool rightAligned = false, float width = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;

        Vector2 size = font.MeasureString(text);
        float scale = width > 0f && size.X > width ? width / size.X : 1f;
        size *= scale;
        float left = centred ? x - size.X / 2f : rightAligned ? x - size.X : x;
        var position = new Vector2(MathF.Round(left), MathF.Round(y + font.LineSpacing * (1f - scale) / 2f));

        spriteBatch.DrawString(font, text, position + Palette.ShadowOffset, shadow, 0f, Vector2.Zero, scale, SpriteEffects.None, Layers.TextShadow);
        spriteBatch.DrawString(font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, Layers.Text);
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

    /// <summary>Word-wraps a line to fit a width. A word wider than the width gets its own row.</summary>
    /// <param name="text">The line.</param>
    /// <param name="font">The SpriteFont it'll be drawn in.</param>
    /// <param name="width">Max row width in screen pixels.</param>
    public static List<string> Wrap(string text, SpriteFont font, float width)
    {
        var rows = new List<string>();
        var row = new StringBuilder();
        foreach (string word in text.Split(' '))
        {
            string tried = row.Length == 0 ? word : row + " " + word;
            if (row.Length > 0 && font.MeasureString(tried).X > width)
            {
                rows.Add(row.ToString());
                row.Clear().Append(word);
            }
            else
            {
                row.Clear().Append(tried);
            }
        }
        if (row.Length > 0) rows.Add(row.ToString());
        return rows;
    }
}
