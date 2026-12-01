using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.StateManagement;

namespace LegendQuest.Components;

/// <summary>
/// A clickable menu button with a glowing edge. Every menu entry is one.
/// </summary>
/// <remarks>
/// Based on The Black Box's button. button.png has two bands on the same grid: the plate on top,
/// and a white mask of the edge light under it, tinted with Accent. Frames are nine-sliced so the
/// button can be any size.
/// </remarks>
public class ButtonSprite
{
    /// <summary>Label colors (normal and disabled) and how much it shifts toward the accent when lit.</summary>
    private static readonly Color LabelCold = new(252, 246, 236);
    private static readonly Color LabelDisabled = new(170, 166, 190);
    private const float LabelLitBlend = 0.55f;

    /// <summary>The detail line is dimmer than the label and lights up less.</summary>
    private const float DetailDim = 0.72f;
    private const float DetailLitBlend = 0.35f;
    private const float DetailKindle = 0.7f;

    /// <summary>Width and height of one frame in button.png.</summary>
    private const int FrameSize = 24;

    /// <summary>Corner size of each frame. Must match BUTTON_CORNER in tools/generate_ui.py.</summary>
    private const int CornerSize = 8;

    /// <summary>Space kept between a shrunk label and the corner art, in screen pixels.</summary>
    private const float LabelClearance = 10f;

    /// <summary>Rows in the sheet (one per animation state).</summary>
    private const int SheetRows = 4;

    /// <summary>Offset down the sheet to the light band.</summary>
    private const int AccentBandOffset = FrameSize * SheetRows;

    // Sheet rows.
    private const int RowIdle = 0;
    private const int RowHover = 1;
    private const int RowPress = 2;
    private const int RowDisabled = 3;

    private const int IdleFrames = 4;
    private const int HoverFrames = 6;
    private const int PressFrames = 4;

    /// <summary>Draw scale. A whole number keeps the pixel art crisp.</summary>
    private const float DrawScale = 3f;

    /// <summary>Seconds per idle frame.</summary>
    private const double IdleFrameTime = 0.17;

    /// <summary>How fast the hover animation plays, per second.</summary>
    private const float KindleRate = 6.5f;

    /// <summary>How fast the hover fades out. Slower than it fades in.</summary>
    private const float CoolRate = 4.5f;

    /// <summary>How fast the press animation plays while held, per second.</summary>
    private const float SinkRate = 14f;

    /// <summary>How fast it comes back up on release.</summary>
    private const float RiseRate = 9f;

    /// <summary>How far the plate moves when fully pressed, in screen pixels.</summary>
    private const float SinkDistance = 3f;

    /// <summary>Padding around the label when the button sizes itself.</summary>
    private static readonly Point LabelPadding = new(54, 26);

    /// <summary>Gap between the label and the detail line, in screen pixels.</summary>
    private const float SublabelGap = 4f;

    private Texture2D _texture;
    private SpriteFont _font;
    private SpriteFont _detailFont;

    /// <summary>Hover animation progress, 0 to 1.</summary>
    private float _kindle;

    /// <summary>Press animation progress, 0 to 1.</summary>
    private float _sink;

    private double _idleTimer;
    private bool _hovered;

    /// <summary>Whether the current mouse press started on this button.</summary>
    private bool _armed;

    /// <summary>The button text.</summary>
    public string Label;

    /// <summary>Optional smaller line under the label, like what a save slot holds.</summary>
    public string Sublabel;

    /// <summary>Center of the button in screen space.</summary>
    public Vector2 Center;

    /// <summary>Size in screen pixels. If zero, the button sizes itself to its label in LoadContent.</summary>
    public Point Size;

    /// <summary>Color of the edge light.</summary>
    public Color Accent;

    /// <summary>Whether the button responds to input.</summary>
    public bool Enabled = true;

    /// <summary>Whether the keyboard has this button selected. Looks the same as hover.</summary>
    public bool Focused;

    /// <summary>Opacity, 0 to 1. Screens fade it with their transition.</summary>
    public float Opacity = 1f;

    /// <summary>Fires when a press that started on this button is released on it.</summary>
    public event Action Clicked;

    /// <summary>Whether the button is held down right now.</summary>
    private bool Held => _armed && _hovered;

    /// <summary>The button's area in screen pixels.</summary>
    public Rectangle Bounds => new(
        (int)MathF.Round(Center.X - Size.X / 2f),
        (int)MathF.Round(Center.Y - Size.Y / 2f),
        Size.X,
        Size.Y);

    /// <summary>Creates a button. Leave size unset to fit the label.</summary>
    public ButtonSprite(string label, Vector2 center, Color accent, Point size = default)
    {
        Label = label;
        Center = center;
        Accent = accent;
        Size = size;
    }

    /// <summary>Loads the button sheet and fonts.</summary>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("button");
        _font = content.Load<SpriteFont>("spectral-ui");
        _detailFont = content.Load<SpriteFont>("spectral-detail");

        if (Size == Point.Zero)
        {
            Vector2 measured = MeasureText();
            Size = new Point(
                (int)MathF.Round(measured.X) + LabelPadding.X,
                (int)MathF.Round(measured.Y) + LabelPadding.Y);
        }

        // Never smaller than two corners, or the nine-slice would crop the art.
        int minimum = (int)MathF.Round(CornerSize * 2 * DrawScale);
        Size = new Point(Math.Max(Size.X, minimum), Math.Max(Size.Y, minimum));
    }

    /// <summary>Resets the button to unpressed and unhovered.</summary>
    /// <remarks>Called when a menu gets focus back, so an earlier press can't finish on it.</remarks>
    public void Reset()
    {
        _kindle = 0f;
        _sink = 0f;
        _hovered = false;
        _armed = false;
    }

    /// <summary>Presses the button from the keyboard, same as a click.</summary>
    public void Activate()
    {
        if (!Enabled) return;

        _sink = 1f;
        Clicked?.Invoke();
    }

    /// <summary>Updates the animation and checks for a click.</summary>
    public void Update(GameTime gameTime, InputState input)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _hovered = Enabled && Bounds.Contains(input.MousePosition);

        if (!Enabled)
        {
            // Clear everything so a button disabled mid-press doesn't keep a click.
            _armed = false;
            _kindle = 0f;
            _sink = 0f;
        }
        else
        {
            // A click has to start and end on the same button.
            if (input.IsNewLeftClick && _hovered) _armed = true;

            if (input.IsLeftReleased)
            {
                if (_armed && _hovered) Clicked?.Invoke();
                _armed = false;
            }

            bool lit = _hovered || Focused;
            _kindle = Approach(_kindle, lit ? 1f : 0f, (lit ? KindleRate : CoolRate) * elapsed);
            _sink = Approach(_sink, Held ? 1f : 0f, (Held ? SinkRate : RiseRate) * elapsed);
        }

        _idleTimer += gameTime.ElapsedGameTime.TotalSeconds;
        if (_idleTimer >= IdleFrameTime * IdleFrames) _idleTimer -= IdleFrameTime * IdleFrames;
    }

    /// <summary>Draws the plate, the edge light and the label.</summary>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        Point frame = CurrentFrame();
        Rectangle plate = Bounds;

        // The pressed offset moves the light and label too.
        if (_sink > 0f)
        {
            int travel = (int)MathF.Round(_sink * SinkDistance);
            plate.Offset(travel, travel);
        }

        DrawPlate(spriteBatch, plate, frame, Color.White * Opacity, Layers.ButtonPlate);
        DrawPlate(spriteBatch, plate, new Point(frame.X, frame.Y + AccentBandOffset), Accent * Opacity, Layers.ButtonAccent);
        DrawLabel(spriteBatch, plate);
    }

    /// <summary>Picks the frame to draw (top-left corner in the plate band).</summary>
    /// <remarks>The hover row is a ramp, so running _kindle back down plays it in reverse.</remarks>
    private Point CurrentFrame()
    {
        if (!Enabled) return new Point(0, RowDisabled * FrameSize);

        if (_sink > 0f)
            return new Point(Index(_sink, PressFrames) * FrameSize, RowPress * FrameSize);

        if (_kindle > 0f)
            return new Point(Index(_kindle, HoverFrames) * FrameSize, RowHover * FrameSize);

        int idle = (int)(_idleTimer / IdleFrameTime) % IdleFrames;
        return new Point(idle * FrameSize, RowIdle * FrameSize);
    }

    /// <summary>Draws one sheet frame over the plate, nine-sliced.</summary>
    private void DrawPlate(SpriteBatch spriteBatch, Rectangle destination, Point origin, Color tint, float layerDepth) =>
        NineSlice.Draw(spriteBatch, _texture, destination, origin, FrameSize, CornerSize, DrawScale, tint, layerDepth);

    /// <summary>Measures the label plus the detail line, if any.</summary>
    private Vector2 MeasureText()
    {
        Vector2 size = _font.MeasureString(Label ?? string.Empty);
        if (string.IsNullOrEmpty(Sublabel)) return size;

        Vector2 detail = _detailFont.MeasureString(Sublabel);
        return new Vector2(MathF.Max(size.X, detail.X), size.Y + SublabelGap + detail.Y);
    }

    /// <summary>Draws the label and detail line centered on the plate.</summary>
    private void DrawLabel(SpriteBatch spriteBatch, Rectangle plate)
    {
        if (string.IsNullOrEmpty(Label)) return;

        // The label shifts toward the accent color on hover.
        Color cold = Enabled ? LabelCold : LabelDisabled;
        Color lit = Color.Lerp(cold, Color.Lerp(Accent, Color.White, LabelLitBlend), _kindle);

        // Center both lines together.
        float fit = Fit(_font, Label);
        float detailFit = Fit(_detailFont, Sublabel);
        Vector2 label = _font.MeasureString(Label) * fit;
        float height = string.IsNullOrEmpty(Sublabel) ? label.Y : label.Y + SublabelGap + _detailFont.MeasureString(Sublabel).Y * detailFit;
        float top = MathF.Round(plate.Y + (plate.Height - height) / 2f);

        DrawLine(spriteBatch, _font, Label, plate, top, lit, fit, Opacity);

        if (string.IsNullOrEmpty(Sublabel)) return;

        // Dimmer than the label.
        Color detail = Color.Lerp(cold * DetailDim, Color.Lerp(Accent, Color.White, DetailLitBlend), _kindle * DetailKindle);
        DrawLine(spriteBatch, _detailFont, Sublabel, plate, top + label.Y + SublabelGap, detail, detailFit, Opacity);
    }

    /// <summary>Scale that shrinks a line to fit a fixed-size plate.</summary>
    /// <remarks>Leaves room for the corner art plus a little clearance.</remarks>
    private float Fit(SpriteFont font, string text)
    {
        float room = Size.X - (CornerSize * DrawScale + LabelClearance) * 2;
        float width = font.MeasureString(text ?? string.Empty).X;
        return width > room ? room / width : 1f;
    }

    /// <summary>Draws one line of text centered on the plate, with a shadow.</summary>
    private static void DrawLine(SpriteBatch spriteBatch, SpriteFont font, string text, Rectangle plate, float y, Color color,
        float scale, float opacity)
    {
        Vector2 size = font.MeasureString(text) * scale;
        var position = new Vector2(MathF.Round(plate.X + (plate.Width - size.X) / 2f), MathF.Round(y));

        spriteBatch.DrawString(font, text, position + Palette.ShadowOffset, Palette.LabelShadow * opacity,
            0f, Vector2.Zero, scale, SpriteEffects.None, Layers.ButtonLabelShadow);
        spriteBatch.DrawString(font, text, position, color * opacity,
            0f, Vector2.Zero, scale, SpriteEffects.None, Layers.ButtonLabel);
    }

    /// <summary>Moves value toward target without overshooting.</summary>
    private static float Approach(float value, float target, float step)
    {
        if (value < target) return MathF.Min(target, value + step);
        return MathF.Max(target, value - step);
    }

    /// <summary>Maps 0..1 progress to a frame index, holding on the last frame.</summary>
    private static int Index(float progress, int frames) =>
        Math.Clamp((int)(progress * frames), 0, frames - 1);
}
