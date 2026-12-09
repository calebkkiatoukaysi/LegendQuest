using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The panel that forms sit on, its drop shadow, the veil that dims the screen behind it, and the
/// smaller plate cut from the same art for cards, tiles and name plates.
/// </summary>
/// <remarks>Used by every menu and popup, so the panel settings live in one place. Sizes come from Ui.</remarks>
public class FormPanel
{
    /// <summary>Size of the single frame in panel.png.</summary>
    private const int FrameSize = 32;

    /// <summary>Nine-slice corner size. Must match PANEL_CORNER in tools/generate_ui.py.</summary>
    private const int CornerSize = 12;

    /// <summary>Draw scale. Same as the buttons.</summary>
    private const float Scale = 3f;

    /// <summary>Draw scale of a plate: the party card size, smaller than a form.</summary>
    private const float PlateScale = 2f;

    /// <summary>Smallest plate that doesn't squash its corners, in screen pixels.</summary>
    public const int PlateLeast = (int)(CornerSize * 2 * PlateScale);

    /// <summary>Width of a plate's marble and gold edge, in screen pixels. Text keeps clear of it.</summary>
    public const int PlateEdge = 12;

    /// <summary>Shadow drop distance and darkness.</summary>
    private const int ShadowDrop = 8;
    private const float ShadowStrength = 0.38f;

    /// <summary>How far the veil reaches past the canvas, so a popup rising into place doesn't show its edge.</summary>
    private const int VeilSpill = 64;

    /// <summary>Padding inside the panel. Forms lay out from this.</summary>
    public const int Padding = Ui.Padding;

    private Texture2D _panel;
    private Texture2D _pixel;

    /// <summary>Loads the panel texture and makes the pixel for the veil.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice)
    {
        _panel = content.Load<Texture2D>("panel");

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Dims the whole screen behind the form.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="opacity">Form fade-in, 0 to 1.</param>
    /// <param name="strength">Max darkness: Ui.Veil or Ui.FullVeil.</param>
    public void DrawVeil(SpriteBatch spriteBatch, float opacity, float strength = Ui.Veil)
    {
        var area = new Rectangle(-VeilSpill, -VeilSpill, LegendQuestGame.ScreenWidth + VeilSpill * 2, LegendQuestGame.ScreenHeight + VeilSpill * 2);
        spriteBatch.Draw(_pixel, area, null, Palette.Veil * (strength * opacity), 0f, Vector2.Zero, SpriteEffects.None, Layers.Veil);
    }

    /// <summary>Draws the panel, nine-sliced so it can be any size.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="bounds">Panel area, in screen pixels.</param>
    /// <param name="opacity">Form fade-in, 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, Rectangle bounds, float opacity)
    {
        // The shadow is the panel itself tinted dark and shifted down, so it has the same rounded corners.
        var shadow = new Rectangle(bounds.X, bounds.Y + ShadowDrop, bounds.Width, bounds.Height);
        NineSlice.Draw(spriteBatch, _panel, shadow, Point.Zero,
            FrameSize, CornerSize, Scale, Palette.Shade * (ShadowStrength * opacity), Layers.PanelShadow);
        NineSlice.Draw(spriteBatch, _panel, bounds, Point.Zero,
            FrameSize, CornerSize, Scale, Color.White * opacity, Layers.PanelPlate);
    }

    /// <summary>Draws a plate: the panel at the party card size, for something that sits on or beside a panel.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="bounds">Plate area, in screen pixels. At least PlateLeast each way.</param>
    /// <param name="opacity">Opacity, 0 to 1.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public void DrawPlate(SpriteBatch spriteBatch, Rectangle bounds, float opacity, float layerDepth = Layers.PanelPlate) =>
        DrawPlate(spriteBatch, _panel, bounds, Color.White * opacity, layerDepth);

    /// <summary>Draws a plate from a panel texture someone else loaded.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="panel">panel.png.</param>
    /// <param name="bounds">Plate area, in screen pixels.</param>
    /// <param name="tint">Tint, premultiplied.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public static void DrawPlate(SpriteBatch spriteBatch, Texture2D panel, Rectangle bounds, Color tint, float layerDepth) =>
        NineSlice.Draw(spriteBatch, panel, bounds, Point.Zero, FrameSize, CornerSize, PlateScale, tint, layerDepth);

    /// <summary>Fills a rectangle with a flat color, for row fills, wells and rules on a panel.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="area">Area in screen pixels.</param>
    /// <param name="colour">Color, premultiplied.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public void Fill(SpriteBatch spriteBatch, Rectangle area, Color colour, float layerDepth = Layers.Selection) =>
        spriteBatch.Draw(_pixel, area, null, colour, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);

    /// <summary>Draws a list row's fill, with the gold marker down its left side when the keys are on it.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="row">Row area in screen pixels.</param>
    /// <param name="picked">Whether the keyboard selection is on it.</param>
    /// <param name="hovered">Whether the mouse is over it.</param>
    /// <param name="opacity">Opacity, 0 to 1.</param>
    public void DrawRow(SpriteBatch spriteBatch, Rectangle row, bool picked, bool hovered, float opacity)
    {
        Color fill = picked ? Palette.RowPicked : hovered ? Palette.RowHover : Palette.RowPlain;
        Fill(spriteBatch, row, fill * opacity);
        if (picked) Fill(spriteBatch, new Rectangle(row.Left, row.Top, Ui.Marker, row.Height), Palette.Trim * opacity, Layers.RowMarker);
        else if (hovered) Frame(spriteBatch, row, 1, Palette.Bone * (0.5f * opacity), Layers.RowMarker);
    }

    /// <summary>Draws a frame just inside a rectangle.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="box">Area in screen pixels.</param>
    /// <param name="thickness">Line width in screen pixels.</param>
    /// <param name="colour">Color, premultiplied.</param>
    /// <param name="layerDepth">Sort key for a sorted batch. See Layers.</param>
    public void Frame(SpriteBatch spriteBatch, Rectangle box, int thickness, Color colour, float layerDepth = Layers.RowMarker)
    {
        Fill(spriteBatch, new Rectangle(box.X, box.Y, box.Width, thickness), colour, layerDepth);
        Fill(spriteBatch, new Rectangle(box.X, box.Bottom - thickness, box.Width, thickness), colour, layerDepth);
        Fill(spriteBatch, new Rectangle(box.X, box.Y + thickness, thickness, Math.Max(0, box.Height - thickness * 2)), colour, layerDepth);
        Fill(spriteBatch, new Rectangle(box.Right - thickness, box.Y + thickness, thickness, Math.Max(0, box.Height - thickness * 2)), colour, layerDepth);
    }
}
