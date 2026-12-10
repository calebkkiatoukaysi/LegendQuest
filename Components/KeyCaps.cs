using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// Draws a row of keys as key caps with their labels, and the mouse as a mouse with the right
/// button lit. Used by the tutorial cards, HOW TO PLAY, the tab strips and the hint bars.
/// </summary>
/// <remarks>
/// keycaps.png has one cap (nine-sliced to fit its label) and three mice: left button lit, right,
/// and wheel. A key's name is the text on its cap ("E", "TAB", "F1-F4"); Click, RightClick and
/// Wheel are the mouse; Up, Down, Left and Right are the arrow keys, drawn as a cap with an arrow on
/// it (the font's ">" turned to point the right way, since the font has no arrows). Caps draw in a
/// point-sampled batch and labels in a linear one after. Labels are ink with no shadow, like the
/// d20's numbers, since a shadow on ivory just smudges.
/// </remarks>
public class KeyCaps
{
    /// <summary>Key name for a left click, drawn as the mouse with the left button lit.</summary>
    public const string Click = "CLICK";

    /// <summary>Key name for a right click.</summary>
    public const string RightClick = "RIGHT CLICK";

    /// <summary>Key name for the mouse wheel.</summary>
    public const string Wheel = "WHEEL";

    /// <summary>Key names for the arrow keys.</summary>
    public const string Up = "UP";
    public const string Down = "DOWN";
    public const string Left = "LEFT";
    public const string Right = "RIGHT";

    /// <summary>Width of an arrow key's cap on screen, and the character its arrow is made from, in the heavier menu font so it's as bold as the letters.</summary>
    private const float ArrowCap = 39f;
    private const char ArrowGlyph = '>';

    /// <summary>Frame size in keycaps.png (art pixels) and the cap's nine-slice corner. Must match KEYCAP and KEYCAP_CORNER in tools/generate_ui.py.</summary>
    private const int FrameSize = 14;
    private const int CornerSize = 5;

    /// <summary>Draw scale. Same as the buttons and the world.</summary>
    private const float Scale = 3f;

    /// <summary>Top and bottom rows of the cap face, in art pixels. Labels center on this, not on the lip below.</summary>
    private const int FaceTop = 1;
    private const int FaceBottom = 9;

    /// <summary>Padding beside the label on a cap, and the gap between caps, in screen pixels.</summary>
    private const float LetterRoom = 12f;
    private const float Gap = 8f;

    /// <summary>Mouse frame indexes in keycaps.png, after the cap.</summary>
    private static readonly Dictionary<string, int> MouseFrames = new()
    {
        [Click] = 1,
        [RightClick] = 2,
        [Wheel] = 3,
    };

    /// <summary>How far each arrow key's arrow is turned from pointing right, in radians.</summary>
    private static readonly Dictionary<string, float> ArrowTurns = new()
    {
        [Right] = 0f,
        [Down] = MathHelper.PiOver2,
        [Left] = MathHelper.Pi,
        [Up] = MathHelper.Pi + MathHelper.PiOver2,
    };

    private Texture2D _sheet;
    private SpriteFont _font;

    /// <summary>The texture the arrow's character is on, and where.</summary>
    private Texture2D _arrowSheet;
    private Rectangle _arrow;

    /// <summary>Cap height on screen.</summary>
    public static float Height => FrameSize * Scale;

    /// <summary>Middle of the cap's face below its top, on screen. Words beside a cap center on this, so they share its letters' line.</summary>
    public static float FaceMiddle => (FaceTop + FaceBottom + 1) * Scale / 2f;

    /// <summary>Loads the cap sheet and the label font.</summary>
    public void LoadContent(ContentManager content)
    {
        _sheet = content.Load<Texture2D>("keycaps");
        _font = content.Load<SpriteFont>("spectral-detail");
        SpriteFont heavy = content.Load<SpriteFont>("spectral-ui");
        _arrowSheet = heavy.Texture;
        _arrow = heavy.GetGlyphs()[ArrowGlyph].BoundsInTexture;
    }

    /// <summary>Width of a row of caps on screen, gaps included.</summary>
    /// <param name="keys">Key labels.</param>
    /// <returns>The width, or 0 for no keys.</returns>
    public float Measure(IReadOnlyList<string> keys)
    {
        float width = 0f;
        for (int i = 0; i < keys.Count; i++) width += Width(keys[i]) + (i > 0 ? Gap : 0f);
        return width;
    }

    /// <summary>Draws the caps and mice. Use a point-sampled batch, before DrawLetters.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, back-to-front batch.</param>
    /// <param name="keys">Key labels.</param>
    /// <param name="at">Top left of the row, in screen pixels.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    public void DrawCaps(SpriteBatch spriteBatch, IReadOnlyList<string> keys, Vector2 at, float alpha)
    {
        float x = MathF.Round(at.X);
        foreach (string key in keys)
        {
            float width = Width(key);
            if (MouseFrames.TryGetValue(key, out int frame))
            {
                var source = new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize);
                spriteBatch.Draw(_sheet, new Vector2(x, MathF.Round(at.Y)), source, Color.White * alpha,
                    0f, Vector2.Zero, Scale, SpriteEffects.None, Layers.ButtonPlate);
            }
            else
            {
                var cap = new Rectangle((int)x, (int)MathF.Round(at.Y), (int)width, (int)Height);
                NineSlice.Draw(spriteBatch, _sheet, cap, Point.Zero, FrameSize, CornerSize, Scale, Color.White * alpha, Layers.ButtonPlate);
            }
            x += width + Gap;
        }
    }

    /// <summary>Draws each key's label on its cap. Use a linear-sampled batch, after DrawCaps.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, back-to-front batch.</param>
    /// <param name="keys">Key labels.</param>
    /// <param name="at">Top left of the row, same as passed to DrawCaps.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    public void DrawLetters(SpriteBatch spriteBatch, IReadOnlyList<string> keys, Vector2 at, float alpha)
    {
        float x = MathF.Round(at.X);
        float top = MathF.Round(Text.CentredOn(_font, MathF.Round(at.Y) + FaceMiddle));
        foreach (string key in keys)
        {
            float width = Width(key);
            if (ArrowTurns.TryGetValue(key, out float turn))
            {
                // The arrow is the character's own picture, turned about its middle on the cap's face.
                var middle = new Vector2(MathF.Round(x + width / 2f), MathF.Round(at.Y) + FaceMiddle);
                spriteBatch.Draw(_arrowSheet, middle, _arrow, Palette.Ink * alpha, turn, new Vector2(_arrow.Width / 2f, _arrow.Height / 2f),
                    1f, SpriteEffects.None, Layers.ButtonLabel);
            }
            else if (!MouseFrames.ContainsKey(key))
            {
                Vector2 size = _font.MeasureString(key);
                var position = new Vector2(MathF.Round(x + (width - size.X) / 2f), top);
                spriteBatch.DrawString(_font, key, position, Palette.Ink * alpha, 0f, Vector2.Zero, 1f, SpriteEffects.None, Layers.ButtonLabel);
            }
            x += width + Gap;
        }
    }

    /// <summary>Width of one key on screen. A mouse is its frame width; an arrow key is a fixed size; any other cap is its label plus padding, at least two corners wide.</summary>
    private float Width(string key)
    {
        if (MouseFrames.ContainsKey(key)) return FrameSize * Scale;
        if (ArrowTurns.ContainsKey(key)) return ArrowCap;
        return MathF.Max(MathF.Round(_font.MeasureString(key).X + LetterRoom * 2f), CornerSize * 2 * Scale);
    }
}
