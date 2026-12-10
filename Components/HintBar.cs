using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>One hint on a hint bar: the keys, drawn as key caps, then what they do.</summary>
/// <param name="Does">What the keys do, in capitals, like "CLOSE".</param>
/// <param name="Keys">The keys, as KeyCaps names them. None for a note that sits among the hints, like why something can't be done right now.</param>
public readonly record struct KeyHint(string Does, params string[] Keys)
{
    /// <summary>The hints most menus share, so they're worded the same everywhere.</summary>
    public static readonly KeyHint Move = new("MOVE", KeyCaps.Up, KeyCaps.Down);
    public static readonly KeyHint Choose = new("CHOOSE", "ENTER");
    public static readonly KeyHint Change = new("CHANGE", KeyCaps.Left, KeyCaps.Right);
    public static readonly KeyHint Back = new("BACK", "ESC");
    public static readonly KeyHint Close = new("CLOSE", "ESC");
}

/// <summary>
/// The row of key hints along the bottom of a panel: each hint's keys as key caps, then what they
/// do. It can also say one line in the same place for a few seconds, like why something can't be
/// done, and then fade back to the hints.
/// </summary>
/// <remarks>
/// Every menu puts it in the same place: centered in the panel's footer, inside the padding
/// (FooterOf). Wording is always the key, then one or two words for what it does. Caps draw in a
/// point-sampled batch and the words in a linear one after, like KeyCaps.
/// </remarks>
public class HintBar
{
    /// <summary>Gap between a hint's caps and its words, and between one hint and the next, in screen pixels.</summary>
    private const float WordGap = Ui.Tight;
    private const float HintGap = Ui.Section;

    /// <summary>How long a line stays in place of the hints, and how long it takes to fade back.</summary>
    private const float SayingSeconds = 3.5f;
    private const float SayingFade = 0.5f;

    private readonly KeyCaps _keys = new();
    private SpriteFont _font;

    /// <summary>The line showing in place of the hints, its color, how long it's been up, and how long it stays.</summary>
    private string _saying;
    private Color _sayingColour;
    private float _sayingAge;
    private float _sayingFor;

    /// <summary>Color of the hints' words. The soft note color on a panel; a bar drawn straight over a scene sets it brighter.</summary>
    public Color Words { get; set; } = Palette.Note;

    /// <summary>Outline thickness round the hints' words, in screen pixels, for a bar drawn straight over a room with nothing behind it. 0 for the usual shadow on a panel.</summary>
    public int Outline { get; set; }

    /// <summary>Height of the bar on screen: one key cap.</summary>
    public static int Height => (int)KeyCaps.Height;

    /// <summary>Space a panel keeps for the bar: the bar and the gap above it.</summary>
    public static int Room => Height + Ui.Section;

    /// <summary>Loads the key caps and the font.</summary>
    public void LoadContent(ContentManager content)
    {
        _keys.LoadContent(content);
        _font = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Where the bar goes on a panel: centered along its bottom, inside the padding.</summary>
    /// <param name="panel">The panel, in screen pixels.</param>
    /// <returns>The bar's center X and its top.</returns>
    public static Vector2 FooterOf(Rectangle panel) => new(panel.Center.X, panel.Bottom - Ui.Padding - Height);

    /// <summary>Shows a line in place of the hints for a few seconds.</summary>
    /// <param name="line">The line.</param>
    /// <param name="colour">Its color: gold for something done, ember for something refused.</param>
    /// <param name="seconds">How long it stays. Longer for an error that needs reading.</param>
    public void Say(string line, Color colour, float seconds = SayingSeconds)
    {
        _saying = line;
        _sayingColour = colour;
        _sayingAge = 0f;
        _sayingFor = seconds;
    }

    /// <summary>Puts the hints back now, if a line is showing.</summary>
    public void Hush() => _saying = null;

    /// <summary>Runs the line's timer.</summary>
    /// <param name="seconds">Frame time, in seconds.</param>
    public void Update(float seconds) => _sayingAge += seconds;

    /// <summary>Width of a row of hints on screen.</summary>
    /// <param name="hints">The hints.</param>
    public float Measure(IReadOnlyList<KeyHint> hints)
    {
        float width = 0f;
        for (int i = 0; i < hints.Count; i++) width += Width(hints[i]) + (i > 0 ? HintGap : 0f);
        return width;
    }

    /// <summary>Draws the key caps. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="hints">The hints, left to right.</param>
    /// <param name="at">X to align to, and the bar's top. FooterOf gives a panel's.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    /// <param name="align">0 to start at the X, 0.5 to center on it, 1 to end at it.</param>
    public void DrawCaps(SpriteBatch spriteBatch, IReadOnlyList<KeyHint> hints, Vector2 at, float alpha, float align = 0.5f)
    {
        if (Saying) return;

        float x = MathF.Round(at.X - Measure(hints) * align);
        foreach (KeyHint hint in hints)
        {
            _keys.DrawCaps(spriteBatch, hint.Keys, new Vector2(x, at.Y), alpha);
            x += Width(hint) + HintGap;
        }
    }

    /// <summary>Draws the letters on the caps and each hint's words, or the line showing in their place. Use a linear-sampled batch, after DrawCaps.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="hints">The hints, left to right.</param>
    /// <param name="at">Same as passed to DrawCaps.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    /// <param name="align">Same as passed to DrawCaps.</param>
    /// <param name="width">Max width of a line said in place of the hints, in screen pixels. 0 for no limit.</param>
    public void DrawWords(SpriteBatch spriteBatch, IReadOnlyList<KeyHint> hints, Vector2 at, float alpha, float align = 0.5f, float width = 0f)
    {
        float wordsY = Text.CentredOn(_font, at.Y + KeyCaps.FaceMiddle);
        if (Saying)
        {
            // The line fades out at the end of its time, then the hints come back.
            float said = MathHelper.Clamp((_sayingFor - _sayingAge) / SayingFade, 0f, 1f) * alpha;
            Text.Draw(spriteBatch, _font, _saying, at.X, wordsY, _sayingColour * said, Palette.FormShadow * said,
                centred: align == 0.5f, rightAligned: align > 0.5f, width: width);
            return;
        }

        float x = MathF.Round(at.X - Measure(hints) * align);
        foreach (KeyHint hint in hints)
        {
            _keys.DrawLetters(spriteBatch, hint.Keys, new Vector2(x, at.Y), alpha);
            float words = hint.Keys.Length == 0 ? x : x + _keys.Measure(hint.Keys) + WordGap;
            Color colour = (hint.Keys.Length == 0 ? Palette.Bone : Words) * alpha;
            if (Outline > 0) Realtime.HudKit.Outlined(spriteBatch, _font, hint.Does, new Vector2(words, wordsY), colour, alpha, reach: Outline);
            else Text.Draw(spriteBatch, _font, hint.Does, words, wordsY, colour, Palette.FormShadow * alpha);
            x += Width(hint) + HintGap;
        }
    }

    /// <summary>Whether a line is showing in place of the hints.</summary>
    private bool Saying => _saying is not null && _sayingAge < _sayingFor;

    /// <summary>Width of one hint: its caps, a gap, and its words.</summary>
    private float Width(KeyHint hint)
    {
        if (hint.Keys.Length == 0) return _font.MeasureString(hint.Does).X;
        float words = string.IsNullOrEmpty(hint.Does) ? 0f : WordGap + _font.MeasureString(hint.Does).X;
        return _keys.Measure(hint.Keys) + words;
    }
}
