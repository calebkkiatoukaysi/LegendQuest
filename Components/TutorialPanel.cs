using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;

namespace LegendQuest.Components;

/// <summary>
/// The card a tutorial tip shows on: the title in gold, the explanation, the keys as key caps, and
/// ENTER · GOT IT in the corner. Placed where the tip says.
/// </summary>
/// <remarks>
/// Shows whatever Tutorials has up and asks for the next one when there's room, with a short gap so
/// two tips don't blur together. It uses the forms' panel at the party card size. A gold edge
/// flares when it appears and then settles, so it catches the eye once. It eases in and out, rising
/// into place (or dropping, at the top of the screen). It doesn't pause anything; the player can
/// keep walking, and it closes by itself after enough time to read it twice, unless the tip blocks
/// until read. Enter, X on a gamepad, or clicking it closes it. While something covers the screen
/// (a conversation, the pause menu) or a fight's banner is across the middle (Wait), it fades out and
/// its timer stops, then it comes back.
/// </remarks>
public class TutorialPanel
{
    /// <summary>Card width and text inset, in screen pixels.</summary>
    private const int CardWidth = 560;
    private const int Inset = 30;

    /// <summary>Gap under the title and above the keys, in screen pixels.</summary>
    private const float TitleGap = Ui.Hair;
    private const float KeysGap = Ui.Small;

    /// <summary>Margin from the screen edges, and the top offset that clears the place's plate and the key hints, in screen pixels.</summary>
    private const int Margin = Ui.Margin;
    private const int UnderObjective = PartyStrip.Top;

    /// <summary>Left edge of a card beside the party cards, which go down the left side under the objective.</summary>
    private const int BesideCards = PartyStrip.Left + PartyStrip.CardWidth + Ui.Gap;

    /// <summary>Fade-in and fade-out times, slide distance, and the pause before the next tip.</summary>
    private const float FadeInSeconds = 0.3f;
    private const float FadeOutSeconds = 0.35f;
    private const float Travel = 12f;
    private const float GapSeconds = 0.8f;

    /// <summary>Auto-close time: a few seconds plus more per letter, so a slow reader can read it twice.</summary>
    private const float HoldSeconds = 6f;
    private const float SecondsPerLetter = 0.07f;

    /// <summary>Gold edge thickness, resting brightness, and how long it takes to settle from full.</summary>
    private const int EdgeThickness = 2;
    private const float EdgeRest = 0.35f;
    private const float EdgeSettleSeconds = 1.2f;

    /// <summary>Text beside the close key.</summary>
    private const string GotIt = "GOT IT";

    /// <summary>The close key, shown on its cap.</summary>
    private static readonly IReadOnlyList<string> GotItKeys = new[] { "ENTER" };

    /// <summary>Gap between the ENTER cap and GOT IT, in screen pixels.</summary>
    private const float GotItGap = Ui.Tight;

    private readonly InputAction _gotIt = new(new[] { Buttons.X }, new[] { Keys.Enter }, true);
    private readonly KeyCaps _keys = new();

    private Texture2D _panel;
    private Texture2D _pixel;
    private SpriteFont _font;

    /// <summary>The current tip, its title in capitals, its wrapped text rows, and the card size.</summary>
    private TutorialTip _tip;
    private string _title;
    private List<string> _rows = new();
    private Point _size;

    /// <summary>Fade-in progress (0 to 1), whether it's leaving, how long it's been up, and the wait before the next tip.</summary>
    private float _shown;
    private bool _leaving;
    private float _age;
    private float _gap;

    /// <summary>Whether the mouse is over the card.</summary>
    private bool _hovered;

    /// <summary>Loads the panel, the font and the key caps.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the edge and veil (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _panel = content.Load<Texture2D>("panel");
        _font = content.Load<SpriteFont>("spectral-detail");
        _keys.LoadContent(content);
        _pixel = pixel;
    }

    /// <summary>
    /// Whether the card should keep out of the way right now, or null for never. While it says so a new
    /// tip waits, and one that's up fades out with its timer stopped, then comes back. A fight uses it
    /// so a tip never covers the fight's banner across the middle.
    /// </summary>
    public Func<bool> Wait { get; set; }

    /// <summary>Whether a card is fully up, so it can be closed.</summary>
    public bool Showing => _tip is not null && !_leaving && _shown > 0f;

    /// <summary>Whether a point is on the current card.</summary>
    /// <param name="point">Screen position.</param>
    public bool Contains(Point point) => Showing && Card().Contains(point);

    /// <summary>Closes the card on Enter, X or a click on it.</summary>
    /// <param name="input">This frame's input.</param>
    /// <param name="tutorials">The tutorial tips.</param>
    /// <returns>True if it used the input: the card closed, or it's a blocking tip.</returns>
    public bool HandleInput(InputState input, Tutorials tutorials)
    {
        _hovered = Contains(input.MousePosition);
        if (!Showing) return false;

        if (_gotIt.Occurred(input) || (_hovered && input.IsNewLeftClick))
        {
            tutorials.Dismiss();
            return true;
        }
        return _tip.Blocking;
    }

    /// <summary>Brings in the next tip when there's room, animates the card, and closes it when its time is up.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="tutorials">The tutorial tips.</param>
    /// <param name="visible">Whether its screen is active (not under a conversation or menu, and not in a cutscene). If not, the card fades out and waits, as it does while Wait says so.</param>
    public void Update(GameTime gameTime, Tutorials tutorials, bool visible)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!tutorials.On) tutorials.Clear();
        if (_tip is not null && tutorials.Current != _tip) _leaving = true;
        visible &= Wait?.Invoke() != true;

        if (_leaving || !visible)
        {
            _shown = MathF.Max(0f, _shown - seconds / FadeOutSeconds);
            if (!_leaving || _shown > 0f) return;

            _tip = null;
            _leaving = false;
            _gap = GapSeconds;
            return;
        }

        if (_tip is null)
        {
            _gap = MathF.Max(0f, _gap - seconds);
            if (_gap > 0f || tutorials.Next() is not TutorialTip next) return;
            Begin(next, tutorials.Words(next));
        }

        _shown = MathF.Min(1f, _shown + seconds / FadeInSeconds);
        _age += seconds;
        if (!_tip.Blocking && !_tip.HoldsFight && _age >= HoldSeconds + _tip.Body.Length * SecondsPerLetter) tutorials.Dismiss();
    }

    /// <summary>Draws the veil behind a blocking tip, the card, its gold edge and the key caps. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, back-to-front batch.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCard(SpriteBatch spriteBatch, float alpha)
    {
        if (_tip is null || _shown <= 0f) return;

        float shown = Eased() * alpha;
        Rectangle card = Card();

        if (_tip.Blocking)
        {
            spriteBatch.Draw(_pixel, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), null,
                Palette.Veil * (Ui.Veil * shown), 0f, Vector2.Zero, SpriteEffects.None, Layers.Veil);
        }

        FormPanel.DrawPlate(spriteBatch, _panel, card, Color.White * shown, Layers.PanelPlate);
        DrawEdge(spriteBatch, card, Palette.Gold * (EdgeBrightness() * shown));

        _keys.DrawCaps(spriteBatch, _tip.Keys, KeysAt(card), shown);
        _keys.DrawCaps(spriteBatch, GotItKeys, GotItAt(card), shown);
    }

    /// <summary>Draws the title, text, key labels and GOT IT. Use a linear-sampled batch, after DrawCard.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, back-to-front batch.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        if (_tip is null || _shown <= 0f) return;

        float shown = Eased() * alpha;
        Rectangle card = Card();
        float x = card.Left + Inset;
        float y = card.Top + Inset;

        Text.Draw(spriteBatch, _font, _title, x, y, Palette.Gold * shown, Palette.Shadow * shown);
        y += _font.LineSpacing + TitleGap;
        foreach (string row in _rows)
        {
            Text.Draw(spriteBatch, _font, row, x, y, Palette.Bone * shown, Palette.Shadow * shown);
            y += _font.LineSpacing;
        }

        _keys.DrawLetters(spriteBatch, _tip.Keys, KeysAt(card), shown);
        Vector2 gotIt = GotItAt(card);
        _keys.DrawLetters(spriteBatch, GotItKeys, gotIt, shown);
        Text.Draw(spriteBatch, _font, GotIt, gotIt.X + _keys.Measure(GotItKeys) + GotItGap, Text.CentredOn(_font, gotIt.Y + KeyCaps.FaceMiddle),
            Palette.Note * shown, Palette.Shadow * shown);
    }

    /// <summary>Shows a tip: title in capitals, text wrapped to fit, and the card sized to match.</summary>
    private void Begin(TutorialTip tip, string words)
    {
        _tip = tip;
        _title = tip.Title.ToUpperInvariant();
        _rows = Text.Wrap(words, _font, CardWidth - Inset * 2);
        _shown = 0f;
        _age = 0f;

        float height = Inset + _font.LineSpacing + TitleGap + _rows.Count * _font.LineSpacing + KeysGap + KeyCaps.Height + Inset;
        _size = new Point(CardWidth, (int)MathF.Ceiling(height));
    }

    /// <summary>The card rectangle on screen, including its slide-in offset.</summary>
    private Rectangle Card()
    {
        int right = LegendQuestGame.ScreenWidth - Margin - _size.X;
        Point at = _tip.Anchor switch
        {
            TipAnchor.TopLeft => new Point(BesideCards, UnderObjective),
            TipAnchor.TopRight => new Point(right, UnderObjective),
            TipAnchor.AboveStrip => new Point(BesideCards, UnderObjective),
            TipAnchor.Right => new Point(right, (LegendQuestGame.ScreenHeight - _size.Y) / 2),
            TipAnchor.Centre => new Point((LegendQuestGame.ScreenWidth - _size.X) / 2, (LegendQuestGame.ScreenHeight - _size.Y) / 2),
            _ => new Point(right, LegendQuestGame.ScreenHeight - Margin - _size.Y),
        };

        // Slides up into place, or down for cards at the top.
        bool fromAbove = _tip.Anchor is TipAnchor.TopLeft or TipAnchor.TopRight or TipAnchor.AboveStrip;
        float away = (1f - Eased()) * Travel * (fromAbove ? -1f : 1f);
        return new Rectangle(at.X, at.Y + (int)MathF.Round(away), _size.X, _size.Y);
    }

    /// <summary>Start of the tip's key row: bottom left of the card.</summary>
    private static Vector2 KeysAt(Rectangle card) => new(card.Left + Inset, card.Bottom - Inset - KeyCaps.Height);

    /// <summary>Start of ENTER · GOT IT, so it ends at the card's right edge on the same row as the keys.</summary>
    private Vector2 GotItAt(Rectangle card)
    {
        float width = _keys.Measure(GotItKeys) + GotItGap + _font.MeasureString(GotIt).X;
        return new Vector2(card.Right - Inset - width, card.Bottom - Inset - KeyCaps.Height);
    }

    /// <summary>Eased fade-in progress, so it slows into place instead of stopping abruptly.</summary>
    private float Eased() => _shown * _shown * (3f - 2f * _shown);

    /// <summary>Gold edge brightness: full when the card appears, settling over about a second, and full again on hover.</summary>
    private float EdgeBrightness()
    {
        if (_hovered) return 1f;
        float settled = MathHelper.Clamp(_age / EdgeSettleSeconds, 0f, 1f);
        return MathHelper.Lerp(1f, EdgeRest, settled);
    }

    /// <summary>Draws a thin edge around the card.</summary>
    private void DrawEdge(SpriteBatch spriteBatch, Rectangle card, Color colour)
    {
        Rectangle edge = card;
        edge.Inflate(EdgeThickness, EdgeThickness);
        Fill(spriteBatch, new Rectangle(edge.Left, edge.Top, edge.Width, EdgeThickness), colour);
        Fill(spriteBatch, new Rectangle(edge.Left, edge.Bottom - EdgeThickness, edge.Width, EdgeThickness), colour);
        Fill(spriteBatch, new Rectangle(edge.Left, edge.Top, EdgeThickness, edge.Height), colour);
        Fill(spriteBatch, new Rectangle(edge.Right - EdgeThickness, edge.Top, EdgeThickness, edge.Height), colour);
    }

    /// <summary>Fills a rectangle with a flat color, on the edge's layer.</summary>
    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color colour) =>
        spriteBatch.Draw(_pixel, area, null, colour, 0f, Vector2.Zero, SpriteEffects.None, Layers.Selection);
}
