using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.StateManagement;

namespace LegendQuest.Components;

/// <summary>
/// A clickable menu button with a glowing edge. Every menu entry is one. With a Value it's a row:
/// its name on the left, and the value on the right between two arrows.
/// </summary>
/// <remarks>
/// Based on The Black Box's button. button.png has two bands on the same grid: the plate on top,
/// and a white mask of the edge light under it, tinted with Accent. Frames are nine-sliced so the
/// button can be any size. The plate draws in a point-sampled batch and the label in a linear one
/// after, so a label shrunk to fit stays smooth. Letters are centered by their capitals, not the
/// font's line, which is much taller than they are. A button that can't be used is drawn faded
/// instead of grey.
/// </remarks>
public class ButtonSprite
{
    /// <summary>How much the label shifts toward the accent when lit. It's cream until then, or the note color on a button that can't be used.</summary>
    private const float LabelLitBlend = 0.55f;

    /// <summary>The detail line is dimmer than the label and lights up less.</summary>
    private const float DetailDim = 0.78f;
    private const float DetailLitBlend = 0.35f;
    private const float DetailKindle = 0.7f;

    /// <summary>Width and height of one frame in button.png.</summary>
    private const int FrameSize = 24;

    /// <summary>Corner size of each frame. Must match BUTTON_CORNER in tools/generate_ui.py.</summary>
    private const int CornerSize = 8;

    /// <summary>Space kept between a shrunk label and the corner art, in screen pixels.</summary>
    private const float LabelClearance = 10f;

    /// <summary>The least a label keeps clear of the plate's ends: its rim and the studs in its corners.</summary>
    public const float RimInset = 22f;

    /// <summary>Rows in the sheet (one per animation state).</summary>
    private const int SheetRows = 4;

    /// <summary>Offset down the sheet to the light band.</summary>
    private const int AccentBandOffset = FrameSize * SheetRows;

    // Sheet rows.
    private const int RowIdle = 0;
    private const int RowHover = 1;
    private const int RowPress = 2;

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

    /// <summary>Opacity of a button that can't be used.</summary>
    private const float GhostAlpha = 0.45f;

    /// <summary>Padding each side of the label when the button sizes itself, and the height every such button gets.</summary>
    private const int LabelPadding = 27;
    public const int Height = 66;

    /// <summary>Gap between the label's letters and the detail line's, in screen pixels.</summary>
    private const float SublabelGap = 12f;

    /// <summary>How far the plate's face sits above its middle, in screen pixels. The frame has a lip along the bottom.</summary>
    private const float FaceLift = 2f;

    /// <summary>Row text: inset from the plate's ends, the gap kept between words and an arrow, and the sizes of the name and the value as fractions of the font.</summary>
    private const float RowEnds = 28f;
    private const float RowGap = 8f;
    private const float NameScale = 0.62f;
    private const float ValueScale = 0.78f;

    /// <summary>The row arrows: the gold chevrons in indicators.png. Cell size, their row, the east and west columns, and the draw scale.</summary>
    private const int ArrowCell = 18;
    private const int ArrowRow = 2;
    private const int EastColumn = 0;
    private const int WestColumn = 1;
    private const float ArrowScale = 2f;

    /// <summary>Arrow opacity on a row that isn't lit, and how far the arrow's click area reaches past its art.</summary>
    private const float ArrowDim = 0.55f;
    private const int ArrowReach = 10;

    private Texture2D _texture;
    private Texture2D _arrows;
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

    /// <summary>Which arrow the mouse is over on a row: -1 left, 1 right, 0 neither.</summary>
    private int _arrowUnder;

    /// <summary>The button text.</summary>
    public string Label;

    /// <summary>Optional smaller line under the label, like what a save slot holds.</summary>
    public string Sublabel;

    /// <summary>The value shown on the right between two arrows, which makes this a row. Null for a plain button.</summary>
    public string Value;

    /// <summary>Width kept for a row's name, in screen pixels. The value gets the rest.</summary>
    public float NameRoom = 150f;

    /// <summary>Space kept clear at the left of a row's value, in screen pixels, for a screen to draw a swatch in.</summary>
    public float ValueInset;

    /// <summary>The label's size as a fraction of the font. It still shrinks further if it doesn't fit.</summary>
    public float LabelScale = 1f;

    /// <summary>How far the label keeps from the plate's ends, in screen pixels. Clear of the corner art unless set smaller.</summary>
    public float LabelInset = CornerSize * DrawScale + LabelClearance;

    /// <summary>Center of the button in screen space.</summary>
    public Vector2 Center;

    /// <summary>Size in screen pixels. If zero, the button sizes itself to its label in LoadContent.</summary>
    public Point Size;

    /// <summary>Color of the edge light.</summary>
    public Color Accent;

    /// <summary>Whether the button responds to input.</summary>
    public bool Enabled = true;

    /// <summary>Whether the keyboard has this button selected. Looks the same as hover, since in a menu the mouse moves the selection.</summary>
    public bool Focused;

    /// <summary>Whether it stays lit, like the open tab of a strip.</summary>
    public bool Lit;

    /// <summary>Whether the label is drawn softer until it's lit, like the tabs that aren't open.</summary>
    public bool Quiet;

    /// <summary>Opacity, 0 to 1. Screens fade it with their transition.</summary>
    public float Opacity = 1f;

    /// <summary>Fires when a press that started on this button is released on it.</summary>
    public event Action Clicked;

    /// <summary>Whether the button is held down right now.</summary>
    private bool Held => _armed && _hovered;

    /// <summary>Whether the mouse is over it.</summary>
    public bool Hovered => _hovered;

    /// <summary>The button's area in screen pixels.</summary>
    public Rectangle Bounds => new(
        (int)MathF.Round(Center.X - Size.X / 2f),
        (int)MathF.Round(Center.Y - Size.Y / 2f),
        Size.X,
        Size.Y);

    /// <summary>Where a row's value goes: between the arrows, past the inset. Screens draw swatches against this.</summary>
    public Rectangle ValueArea
    {
        get
        {
            Rectangle plate = Bounds;
            int arrow = (int)(ArrowCell * ArrowScale);
            int left = (int)(plate.Left + RowEnds + NameRoom) + arrow;
            int right = (int)(plate.Right - RowEnds) - arrow;
            return new Rectangle(left, plate.Top, Math.Max(0, right - left), plate.Height);
        }
    }

    /// <summary>Creates a button. Leave size unset to fit the label.</summary>
    public ButtonSprite(string label, Vector2 center, Color accent, Point size = default)
    {
        Label = label;
        Center = center;
        Accent = accent;
        Size = size;
    }

    /// <summary>Loads the button sheet, the arrows and the fonts.</summary>
    public void LoadContent(ContentManager content)
    {
        _texture = content.Load<Texture2D>("button");
        _arrows = content.Load<Texture2D>("indicators");
        _font = content.Load<SpriteFont>("spectral-ui");
        _detailFont = content.Load<SpriteFont>("spectral-detail");

        if (Size == Point.Zero)
            Size = new Point((int)MathF.Round(_font.MeasureString(Label ?? string.Empty).X) + LabelPadding * 2, Height);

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
        _arrowUnder = 0;
    }

    /// <summary>Presses the button from the keyboard, same as a click.</summary>
    public void Activate()
    {
        if (!Enabled) return;

        _sink = 1f;
        Clicked?.Invoke();
    }

    /// <summary>Which way a click at a point changes a row: -1 on its left arrow, 1 anywhere else.</summary>
    /// <param name="point">Screen position (the mouse).</param>
    public int ArrowAt(Point point)
    {
        Rectangle left = ArrowBox(Bounds, WestColumn);
        left.Inflate(ArrowReach, ArrowReach);
        return left.Contains(point) ? -1 : 1;
    }

    /// <summary>Updates the animation and checks for a click.</summary>
    public void Update(GameTime gameTime, InputState input)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _hovered = Enabled && Bounds.Contains(input.MousePosition);
        _arrowUnder = 0;
        if (_hovered && Value is not null)
        {
            Rectangle right = ArrowBox(Bounds, EastColumn);
            right.Inflate(ArrowReach, ArrowReach);
            _arrowUnder = ArrowAt(input.MousePosition) < 0 ? -1 : right.Contains(input.MousePosition) ? 1 : 0;
        }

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

            bool lit = _hovered || Focused || Lit;
            _kindle = Approach(_kindle, lit ? 1f : 0f, (lit ? KindleRate : CoolRate) * elapsed);
            _sink = Approach(_sink, Held ? 1f : 0f, (Held ? SinkRate : RiseRate) * elapsed);
        }

        _idleTimer += gameTime.ElapsedGameTime.TotalSeconds;
        if (_idleTimer >= IdleFrameTime * IdleFrames) _idleTimer -= IdleFrameTime * IdleFrames;
    }

    /// <summary>Draws the plate, the edge light and a row's arrows. Use a point-sampled batch, before DrawLabel.</summary>
    public void DrawPlate(GameTime gameTime, SpriteBatch spriteBatch)
    {
        Rectangle plate = Sunk();
        if (!Enabled)
        {
            // Faded and still, with no light in its edge.
            DrawFrame(spriteBatch, plate, new Point(0, RowIdle * FrameSize), Color.White * (Opacity * GhostAlpha), Layers.ButtonPlate);
            return;
        }

        Point frame = CurrentFrame();
        DrawFrame(spriteBatch, plate, frame, Color.White * Opacity, Layers.ButtonPlate);
        DrawFrame(spriteBatch, plate, new Point(frame.X, frame.Y + AccentBandOffset), Accent * Opacity, Layers.ButtonAccent);
        if (Value is null) return;

        DrawArrow(spriteBatch, plate, WestColumn, _arrowUnder < 0);
        DrawArrow(spriteBatch, plate, EastColumn, _arrowUnder > 0);
    }

    /// <summary>Draws the label and detail line, or a row's name and value. Use a linear-sampled batch, after DrawPlate.</summary>
    public void DrawLabel(SpriteBatch spriteBatch)
    {
        Rectangle plate = Sunk();
        if (Value is not null)
        {
            DrawRow(spriteBatch, plate);
            return;
        }
        if (string.IsNullOrEmpty(Label)) return;

        // The label shifts toward the accent color on hover.
        Color cold = !Enabled ? Palette.Note : Quiet ? Color.Lerp(Palette.Note, Palette.Bone, 0.45f) : Palette.Bone;
        Color lit = Color.Lerp(cold, Color.Lerp(Accent, Color.White, LabelLitBlend), _kindle);
        float fade = Opacity * (Enabled ? 1f : 0.8f);
        float middle = plate.Center.Y - FaceLift;

        float fit = Fit(_font, Label);
        if (string.IsNullOrEmpty(Sublabel))
        {
            DrawLine(spriteBatch, _font, Label, plate.Center.X, Text.CentredOn(_font, middle, fit), lit, fit, fade, 0);
            return;
        }

        // Both lines together, measured by their capitals, centered on the face.
        float detailFit = Fit(_detailFont, Sublabel);
        (float top, float height) = Text.Caps(_font);
        (float detailTop, float detailHeight) = Text.Caps(_detailFont);
        float both = height * fit + SublabelGap + detailHeight * detailFit;
        float y = middle - both / 2f;
        DrawLine(spriteBatch, _font, Label, plate.Center.X, y - top * fit, lit, fit, fade, 0);

        // Dimmer than the label.
        Color detail = Color.Lerp(cold * DetailDim, Color.Lerp(Accent, Color.White, DetailLitBlend), _kindle * DetailKindle);
        DrawLine(spriteBatch, _detailFont, Sublabel, plate.Center.X, y + height * fit + SublabelGap - detailTop * detailFit, detail, detailFit, fade, 0);
    }

    /// <summary>The plate's area this frame: its bounds, moved down and right while it's pressed. The light and label move with it.</summary>
    private Rectangle Sunk()
    {
        Rectangle plate = Bounds;
        if (_sink > 0f)
        {
            int travel = (int)MathF.Round(_sink * SinkDistance);
            plate.Offset(travel, travel);
        }
        return plate;
    }

    /// <summary>Picks the frame to draw (top-left corner in the plate band).</summary>
    /// <remarks>The hover row is a ramp, so running _kindle back down plays it in reverse.</remarks>
    private Point CurrentFrame()
    {
        if (_sink > 0f)
            return new Point(Index(_sink, PressFrames) * FrameSize, RowPress * FrameSize);

        if (_kindle > 0f)
            return new Point(Index(_kindle, HoverFrames) * FrameSize, RowHover * FrameSize);

        int idle = (int)(_idleTimer / IdleFrameTime) % IdleFrames;
        return new Point(idle * FrameSize, RowIdle * FrameSize);
    }

    /// <summary>Draws one sheet frame over the plate, nine-sliced.</summary>
    private void DrawFrame(SpriteBatch spriteBatch, Rectangle destination, Point origin, Color tint, float layerDepth) =>
        NineSlice.Draw(spriteBatch, _texture, destination, origin, FrameSize, CornerSize, DrawScale, tint, layerDepth);

    /// <summary>Where one of a row's arrows is drawn: the west one after the name, the east one at the plate's end.</summary>
    private Rectangle ArrowBox(Rectangle plate, int column)
    {
        int size = (int)(ArrowCell * ArrowScale);
        int left = column == WestColumn ? (int)(plate.Left + RowEnds + NameRoom) : (int)(plate.Right - RowEnds) - size;
        return new Rectangle(left, plate.Center.Y - (int)FaceLift - size / 2, size, size);
    }

    /// <summary>Draws one of a row's arrows: bright while the row is lit, brightest under the mouse.</summary>
    private void DrawArrow(SpriteBatch spriteBatch, Rectangle plate, int column, bool under)
    {
        var source = new Rectangle(column * ArrowCell, ArrowRow * ArrowCell, ArrowCell, ArrowCell);
        float shown = under ? 1f : MathHelper.Lerp(ArrowDim, 0.9f, _kindle);
        spriteBatch.Draw(_arrows, ArrowBox(plate, column), source, Color.White * (shown * Opacity), 0f, Vector2.Zero, SpriteEffects.None, Layers.ButtonGlyph);
    }

    /// <summary>Draws a row's name at the left and its value centered between the arrows.</summary>
    private void DrawRow(SpriteBatch spriteBatch, Rectangle plate)
    {
        float fade = Opacity * (Enabled ? 1f : 0.8f);
        float middle = plate.Center.Y - FaceLift;
        Color name = Color.Lerp(Enabled ? Color.Lerp(Palette.Note, Palette.Bone, 0.5f) : Palette.Note, Palette.Heading, _kindle);
        Color value = Color.Lerp(Enabled ? Palette.Bone : Palette.Note, Color.White, _kindle);

        if (!string.IsNullOrEmpty(Label))
        {
            float fit = MathF.Min(NameScale, (NameRoom - RowGap) / _font.MeasureString(Label).X);
            DrawLine(spriteBatch, _font, Label, plate.Left + RowEnds, Text.CentredOn(_font, middle, fit), name, fit, fade, -1);
        }
        if (string.IsNullOrEmpty(Value)) return;

        // The value sits in the middle of what's left between the arrows, clear of both.
        Rectangle area = ValueArea;
        float room = area.Width - ValueInset - RowGap * 2f;
        if (room <= 0f) return;
        float size = MathF.Min(ValueScale, room / _font.MeasureString(Value).X);
        DrawLine(spriteBatch, _font, Value, area.Left + ValueInset + RowGap + room / 2f + (plate.X - Bounds.X), Text.CentredOn(_font, middle, size), value, size, fade, 0);
    }

    /// <summary>Scale for a line: the label's scale, or smaller if that doesn't fit a fixed-size plate.</summary>
    /// <remarks>Leaves room for the corner art plus a little clearance.</remarks>
    private float Fit(SpriteFont font, string text)
    {
        float room = Size.X - LabelInset * 2;
        float width = font.MeasureString(text ?? string.Empty).X * LabelScale;
        return width > room ? LabelScale * room / width : LabelScale;
    }

    /// <summary>Draws one line of text with a shadow: starting at x (-1), centered on it (0), or ending at it (1).</summary>
    private static void DrawLine(SpriteBatch spriteBatch, SpriteFont font, string text, float x, float y, Color color,
        float scale, float opacity, int align)
    {
        float width = font.MeasureString(text).X * scale;
        var position = new Vector2(MathF.Round(align == 0 ? x - width / 2f : align > 0 ? x - width : x), MathF.Round(y));

        spriteBatch.DrawString(font, text, position + Text.ShadowOffset(scale), Palette.LabelShadow * opacity,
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
