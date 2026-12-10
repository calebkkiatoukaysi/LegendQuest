using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components.Realtime;

namespace LegendQuest.Components;

/// <summary>One key hint: the key on its cap and what it does.</summary>
/// <param name="Key">The key as KeyCaps names it ("TAB", KeyCaps.Wheel).</param>
/// <param name="Label">What it does, in capitals.</param>
public sealed record KeyHint(string Key, string Label)
{
    /// <summary>The key as a one-key row, for KeyCaps.</summary>
    public string[] Keys { get; } = new[] { Key };
}

/// <summary>
/// A row of key hints on the HUD: a key cap, then what it does ("[TAB] SWITCH   [ESC] PAUSE").
/// </summary>
/// <remarks>
/// Used in the room's top corner, the fight's bottom bar, the prompt over what you're next to, the log
/// and the end panel. Caps draw in a point-sampled batch and the labels in a linear one after. Over
/// the world the labels get the HUD's outline so they read on any room; on a plate they get the usual
/// shadow.
/// </remarks>
public class KeyHints
{
    /// <summary>Gap between a cap and its label, and between one hint and the next, in screen pixels.</summary>
    private const float LabelGap = 8f;
    private const float HintGap = 24f;

    /// <summary>How far down a cap its face's middle is, in screen pixels. Labels center on it.</summary>
    private const float FaceMiddle = 16f;

    /// <summary>Outline thickness for labels over the world, in screen pixels. Thick, since a room can be busy behind them.</summary>
    private const int OutlineReach = 2;

    private readonly KeyCaps _caps = new();
    private SpriteFont _font;

    /// <summary>Height of a row, in screen pixels.</summary>
    public static float Height => KeyCaps.Height;

    /// <summary>Loads the caps and the label font.</summary>
    public void LoadContent(ContentManager content)
    {
        _caps.LoadContent(content);
        _font = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Width of a row of hints, in screen pixels.</summary>
    public float Measure(IReadOnlyList<KeyHint> hints)
    {
        float width = 0f;
        for (int i = 0; i < hints.Count; i++) width += Width(hints[i]) + (i > 0 ? HintGap : 0f);
        return width;
    }

    /// <summary>Draws the caps. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="hints">The hints, left to right.</param>
    /// <param name="at">Top left of the row, in screen pixels.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawCaps(SpriteBatch spriteBatch, IReadOnlyList<KeyHint> hints, Vector2 at, float alpha)
    {
        float x = at.X;
        foreach (KeyHint hint in hints)
        {
            _caps.DrawCaps(spriteBatch, hint.Keys, new Vector2(x, at.Y), alpha);
            x += Width(hint) + HintGap;
        }
    }

    /// <summary>Draws the letters on the caps and the labels beside them. Use a linear-sampled batch, after DrawCaps.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="hints">The hints, left to right.</param>
    /// <param name="at">Top left of the row, same as passed to DrawCaps.</param>
    /// <param name="colour">Label color.</param>
    /// <param name="alpha">Opacity.</param>
    /// <param name="outlined">Whether the labels are over the world (outlined) instead of on a plate (shadowed).</param>
    public void DrawWords(SpriteBatch spriteBatch, IReadOnlyList<KeyHint> hints, Vector2 at, Color colour, float alpha, bool outlined)
    {
        float x = at.X;
        foreach (KeyHint hint in hints)
        {
            _caps.DrawLetters(spriteBatch, hint.Keys, new Vector2(x, at.Y), alpha);
            float label = x + _caps.Measure(hint.Keys) + LabelGap;
            float middle = at.Y + FaceMiddle;
            if (outlined) HudKit.Outlined(spriteBatch, _font, hint.Label, new Vector2(label, middle), colour * alpha, alpha, middle: true, reach: OutlineReach);
            else Text.Draw(spriteBatch, _font, hint.Label, label, middle - _font.LineSpacing / 2f, colour * alpha, Palette.Shadow * alpha);
            x += Width(hint) + HintGap;
        }
    }

    /// <summary>Width of one hint: its cap, the gap and its label.</summary>
    private float Width(KeyHint hint) =>
        _caps.Measure(hint.Keys) + (string.IsNullOrEmpty(hint.Label) ? 0f : LabelGap + _font.MeasureString(hint.Label).X);
}
