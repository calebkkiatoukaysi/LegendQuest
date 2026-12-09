using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// A chip: a few words set in a small well with a thin rim, with an optional icon before them. Used
/// for an answer's skill check (the die and "PERSUADE 12"), what a locked answer needs, and the DC on
/// the dice popup.
/// </summary>
/// <remarks>The well and icon draw in a point-sampled batch and the words in a linear one after.</remarks>
public class Chip
{
    /// <summary>Chip height, the padding beside its words, and the gap after its icon, in screen pixels.</summary>
    public const int Height = 28;
    private const int Padding = 10;
    private const int IconGap = 6;

    /// <summary>Icon size on screen: a 12 art pixel dialogue icon at 2x.</summary>
    private const int IconSize = 24;

    /// <summary>Size of the words, as a fraction of the detail font.</summary>
    private const float WordScale = 0.85f;

    private Texture2D _pixel;
    private SpriteFont _font;

    /// <summary>Loads the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _font = content.Load<SpriteFont>("spectral-detail");
        _pixel = pixel;
    }

    /// <summary>Width of a chip on screen.</summary>
    /// <param name="words">Its words.</param>
    /// <param name="icon">Whether it has an icon.</param>
    public int Measure(string words, bool icon) =>
        Padding * 2 + (int)MathF.Ceiling(_font.MeasureString(words).X * WordScale) + (icon ? IconSize + IconGap - Padding / 2 : 0);

    /// <summary>Draws the well, its rim and the icon. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="at">Top left of the chip, in screen pixels.</param>
    /// <param name="words">Its words, to size it.</param>
    /// <param name="rim">Rim color.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    /// <param name="icons">Sheet the icon is on, or null for no icon.</param>
    /// <param name="icon">The icon's cell on the sheet.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public void DrawPlate(SpriteBatch spriteBatch, Vector2 at, string words, Color rim, float alpha,
        Texture2D icons = null, Rectangle icon = default, float layerDepth = Layers.Selection)
    {
        var box = new Rectangle((int)at.X, (int)at.Y, Measure(words, icons is not null), Height);
        Fill(spriteBatch, box, Palette.Well * alpha, layerDepth);
        Fill(spriteBatch, new Rectangle(box.X, box.Y, box.Width, 1), rim * alpha, layerDepth - 0.01f);
        Fill(spriteBatch, new Rectangle(box.X, box.Bottom - 1, box.Width, 1), rim * alpha, layerDepth - 0.01f);
        Fill(spriteBatch, new Rectangle(box.X, box.Y + 1, 1, box.Height - 2), rim * alpha, layerDepth - 0.01f);
        Fill(spriteBatch, new Rectangle(box.Right - 1, box.Y + 1, 1, box.Height - 2), rim * alpha, layerDepth - 0.01f);

        if (icons is null) return;
        var well = new Rectangle(box.X + Padding / 2, box.Y + (Height - IconSize) / 2, IconSize, IconSize);
        spriteBatch.Draw(icons, well, icon, Color.White * alpha, 0f, Vector2.Zero, SpriteEffects.None, layerDepth - 0.02f);
    }

    /// <summary>Draws the chip's words. Use a linear-sampled batch, after DrawPlate.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="at">Same as passed to DrawPlate.</param>
    /// <param name="words">Its words.</param>
    /// <param name="colour">Word color.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    /// <param name="icon">Whether it has an icon, which the words start after.</param>
    public void DrawWords(SpriteBatch spriteBatch, Vector2 at, string words, Color colour, float alpha, bool icon = false)
    {
        float x = (int)at.X + (icon ? Padding / 2 + IconSize + IconGap : Padding);
        float y = Text.CentredOn(_font, (int)at.Y + Height / 2f, WordScale);
        Text.Draw(spriteBatch, _font, words, x, y, colour * alpha, Palette.FormShadow * alpha, scale: WordScale);
    }

    /// <summary>Fills a rectangle with a flat color.</summary>
    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color colour, float layerDepth) =>
        spriteBatch.Draw(_pixel, area, null, colour, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
}
