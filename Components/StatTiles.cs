using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// A small tile showing one stat: a label on top, the number in big text, and an optional line
/// under it (like a modifier). Used for the inventory's HP, AC and speed, and the character
/// sheet's six ability scores.
/// </summary>
/// <remarks>
/// Uses the forms' panel at the party card size, like the tutorial card, so it looks like its own
/// plate on the big panel. Tiles draw in a point-sampled batch and text in a linear one after.
/// </remarks>
public class StatTiles
{
    /// <summary>Panel nine-slice settings, same as PartyStrip's cards: frame size, corner size, and a smaller scale than the forms.</summary>
    private const int PanelFrame = 32;
    private const int PanelCorner = 12;
    private const float PanelScale = 2f;

    /// <summary>Label top offset, and how far the number and the under line are pulled up, in screen pixels. The fonts' line spacing has extra space below the letters.</summary>
    private const float NameTop = 8f;
    private const float NumberTuck = 6f;
    private const float UnderTuck = 10f;

    private Texture2D _panel;
    private SpriteFont _font;
    private SpriteFont _detailFont;

    /// <summary>Height of a tile with a label and a number.</summary>
    public int Height => (int)(NameTop * 2f + _detailFont.LineSpacing + _font.LineSpacing - NumberTuck);

    /// <summary>Height of a tile with an under line too.</summary>
    public int TallHeight => Height + (int)(_detailFont.LineSpacing - UnderTuck);

    /// <summary>Loads the panel and both fonts.</summary>
    public void LoadContent(ContentManager content)
    {
        _panel = content.Load<Texture2D>("panel");
        _font = content.Load<SpriteFont>("spectral-ui");
        _detailFont = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Draws a tile. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="tile">Tile area, in screen pixels.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawTile(SpriteBatch spriteBatch, Rectangle tile, float alpha) =>
        NineSlice.Draw(spriteBatch, _panel, tile, Point.Zero, PanelFrame, PanelCorner, PanelScale, Color.White * alpha, Layers.PanelPlate);

    /// <summary>Draws a tile's label, number and under line, centered. Use a linear-sampled batch, after DrawTile.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="tile">Same area passed to DrawTile.</param>
    /// <param name="name">Small label, like "AC".</param>
    /// <param name="number">The big number.</param>
    /// <param name="under">Line under the number, or null.</param>
    /// <param name="underColour">Under line color.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, Rectangle tile, string name, string number, string under, Color underColour, float alpha)
    {
        float y = tile.Top + NameTop;
        Text.Draw(spriteBatch, _detailFont, name, tile.Center.X, y, Palette.Note * alpha, Palette.Shadow * alpha, centred: true);

        y += _detailFont.LineSpacing - NumberTuck;
        Text.Draw(spriteBatch, _font, number, tile.Center.X, y, Palette.Heading * alpha, Palette.Shadow * alpha, centred: true);

        if (under is null) return;
        y += _font.LineSpacing - UnderTuck;
        Text.Draw(spriteBatch, _detailFont, under, tile.Center.X, y, underColour * alpha, Palette.Shadow * alpha, centred: true);
    }
}
