using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The plate every HUD piece sits on: the forms' panel.png (cream marble, a gold line, periwinkle
/// enamel and a gem in each corner) at the HUD's 2x, over a soft plum shadow.
/// </summary>
/// <remarks>
/// The fight frames, hotbar, log, tooltips, hover cards, the end panel and the party cards all draw
/// this, so the HUD and the menus have one panel look. Pixel art, so use a point-sampled batch.
/// </remarks>
public static class HudPlate
{
    /// <summary>The panel texture's content name.</summary>
    public const string Asset = "panel";

    /// <summary>Draw scale for HUD plates, same as the hud.png pieces. The end panel uses the forms' 3x.</summary>
    public const float Scale = 2f;
    public const float FormScale = 3f;

    /// <summary>From a plate's outside edge to the inside of its gold line, and on to its plain fill, at Scale. Screen pixels.</summary>
    public const int Rim = 10;
    public const int Lip = 14;

    /// <summary>Size of the frame in panel.png and of its nine-slice corner, in art pixels. Same as FormPanel's.</summary>
    private const int FrameSize = 32;
    private const int CornerSize = 12;

    /// <summary>How far the shadow drops, in art pixels.</summary>
    private const int ShadowDrop = 2;

    /// <summary>The gem in the panel's corner: the texel it's centered on, and each of its rows from the top as a first column and a width. Art pixels.</summary>
    private static readonly Point GemCentre = new(5, 5);
    private static readonly (int Column, int Width)[] GemRows = { (5, 1), (4, 3), (3, 5), (2, 7), (3, 5), (4, 3), (5, 1) };
    private const int GemTop = 2;

    /// <summary>Draws a plate over its shadow.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="panel">panel.png.</param>
    /// <param name="area">Plate area, in screen pixels.</param>
    /// <param name="alpha">Opacity.</param>
    /// <param name="scale">Draw scale: Scale, or FormScale for a form-sized panel.</param>
    /// <param name="layer">Sort key for a back-to-front batch. The shadow goes just behind it.</param>
    public static void Draw(SpriteBatch spriteBatch, Texture2D panel, Rectangle area, float alpha, float scale = Scale, float layer = Layers.PanelPlate)
    {
        var shadow = new Rectangle(area.X, area.Y + (int)(ShadowDrop * scale), area.Width, area.Height);
        NineSlice.Draw(spriteBatch, panel, shadow, Point.Zero, FrameSize, CornerSize, scale, Palette.PlateShadow * alpha, layer + (Layers.PanelShadow - Layers.PanelPlate));
        NineSlice.Draw(spriteBatch, panel, area, Point.Zero, FrameSize, CornerSize, scale, Color.White * alpha, layer);
    }

    /// <summary>Draws the sky gem from the panel's corner by itself, as a stud on a plate's edge.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="panel">panel.png.</param>
    /// <param name="centre">Where the gem's middle goes, in screen pixels.</param>
    /// <param name="alpha">Opacity.</param>
    public static void DrawGem(SpriteBatch spriteBatch, Texture2D panel, Point centre, float alpha)
    {
        for (int row = 0; row < GemRows.Length; row++)
        {
            (int column, int width) = GemRows[row];
            var source = new Rectangle(column, GemTop + row, width, 1);
            var at = new Vector2(centre.X + (column - GemCentre.X - 0.5f) * Scale, centre.Y + (GemTop + row - GemCentre.Y - 0.5f) * Scale);
            spriteBatch.Draw(panel, at, source, Color.White * alpha, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
        }
    }
}
