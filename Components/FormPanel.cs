using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The panel that forms sit on, its drop shadow, and the veil that dims the screen behind it.
/// </summary>
/// <remarks>Used by the options, save slots and pause menu, so the panel settings live in one place.</remarks>
public class FormPanel
{
    /// <summary>Size of the single frame in panel.png.</summary>
    private const int FrameSize = 32;

    /// <summary>Nine-slice corner size. Must match PANEL_CORNER in tools/generate_ui.py.</summary>
    private const int CornerSize = 12;

    /// <summary>Draw scale. Same as the buttons.</summary>
    private const float Scale = 3f;

    /// <summary>Veil strength. Enough to make the panel stand out without blacking out the room.</summary>
    private const float VeilOpacity = 0.5f;

    /// <summary>Stronger veil for screens that cover most of the canvas (inventory, shop), so map text doesn't show around the edges.</summary>
    public const float FullVeil = 0.86f;

    /// <summary>Shadow drop distance and darkness.</summary>
    private const int ShadowDrop = 8;
    private const float ShadowStrength = 0.38f;

    /// <summary>Padding inside the panel. Forms lay out from this.</summary>
    public const int Padding = 40;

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
    /// <param name="strength">Max darkness: the default veil or FullVeil.</param>
    public void DrawVeil(SpriteBatch spriteBatch, float opacity, float strength = VeilOpacity)
    {
        spriteBatch.Draw(_pixel, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), null,
            Palette.Veil * (strength * opacity), 0f, Vector2.Zero, SpriteEffects.None, Layers.Veil);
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
            FrameSize, CornerSize, Scale, new Color(20, 8, 36) * (ShadowStrength * opacity), Layers.PanelShadow);
        NineSlice.Draw(spriteBatch, _panel, bounds, Point.Zero,
            FrameSize, CornerSize, Scale, Color.White * opacity, Layers.PanelPlate);
    }
}
