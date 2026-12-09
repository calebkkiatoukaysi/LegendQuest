using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The layout every form shares: a panel centered on the canvas with its heading at the top, a note
/// under it, the form's own body, and the hint bar along the bottom. The pause menu, game over,
/// options and the save slots all use it, so their spacing is the same.
/// </summary>
/// <remarks>
/// Fit sizes the panel round a body of a given height, and Body says where that body goes. A form
/// that's only a column of buttons hands them to FitColumn. Everything is measured from Ui, and
/// from the fonts' capital letters instead of their lines, so the space above the heading matches
/// the space beside and below. The static helpers do the same for the bigger screens that lay out
/// their own panels (inventory, shop, journal, map).
/// </remarks>
public class FormLayout
{
    /// <summary>The narrowest a column of buttons gets, in screen pixels.</summary>
    private const int ColumnLeast = 340;

    private readonly FormPanel _panel = new();
    private readonly HintBar _hints = new();

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private float _headingY;
    private float _noteY;
    private bool _hasHints;

    /// <summary>The panel, in screen pixels.</summary>
    public Rectangle Panel { get; private set; }

    /// <summary>Where the form's own contents go: under the heading and note, above the hint bar.</summary>
    public Rectangle Body { get; private set; }

    /// <summary>The panel art, for a form that draws fills or plates on it.</summary>
    public FormPanel Art => _panel;

    /// <summary>The hint bar, for a form that says a line on it.</summary>
    public HintBar Hints => _hints;

    /// <summary>Loads the panel, the hint bar and the fonts.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice)
    {
        _panel.LoadContent(content, graphicsDevice);
        _hints.LoadContent(content);
        _font = content.Load<SpriteFont>("spectral-ui");
        _detailFont = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Sizes the panel round a body and centers it on the canvas.</summary>
    /// <param name="width">Panel width: one of Ui's.</param>
    /// <param name="bodyHeight">Height of the form's own contents, in screen pixels.</param>
    /// <param name="note">Whether there's a note under the heading.</param>
    /// <param name="hints">Whether there's a hint bar along the bottom.</param>
    public void Fit(int width, int bodyHeight, bool note = true, bool hints = true)
    {
        _hasHints = hints;
        float head = HeadHeight(_font, note ? _detailFont : null);
        int height = (int)MathF.Ceiling(Ui.Padding + head + Ui.Section + bodyHeight + (hints ? HintBar.Room : 0) + Ui.Padding);
        Panel = Centred(width, height);

        _headingY = HeadingTop(Panel, _font);
        _noteY = NoteTop(Panel, _font, _detailFont);
        int bodyTop = (int)MathF.Ceiling(Panel.Top + Ui.Padding + head + Ui.Section);
        Body = new Rectangle(Panel.Left + Ui.Padding, bodyTop, width - Ui.Padding * 2, bodyHeight);
    }

    /// <summary>Sizes the panel round a column of buttons, makes them all one width, and places them down the body.</summary>
    /// <param name="width">Panel width: one of Ui's.</param>
    /// <param name="plates">The buttons, top to bottom.</param>
    /// <param name="above">Height kept at the top of the body for something the form draws itself, like a summary.</param>
    /// <param name="note">Whether there's a note under the heading.</param>
    /// <param name="hints">Whether there's a hint bar along the bottom.</param>
    public void FitColumn(int width, IReadOnlyList<ButtonSprite> plates, int above = 0, bool note = true, bool hints = true)
    {
        int column = -Ui.Small, widest = ColumnLeast;
        foreach (ButtonSprite plate in plates)
        {
            column += plate.Size.Y + Ui.Small;
            widest = Math.Max(widest, plate.Size.X);
        }

        Fit(width, above + column, note, hints);

        float top = Body.Top + above;
        foreach (ButtonSprite plate in plates)
        {
            plate.Size = new Point(widest, plate.Size.Y);
            plate.Center = new Vector2(Body.Center.X, top + plate.Size.Y / 2f);
            top += plate.Size.Y + Ui.Small;
        }
    }

    /// <summary>Draws the veil, the panel and the hint bar's key caps. Use a point-sampled, back-to-front batch, before DrawWords.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="hints">The hints along the bottom, or null for none.</param>
    /// <param name="alpha">Form fade-in, 0 to 1.</param>
    /// <param name="veil">Veil strength: Ui.Veil or Ui.FullVeil.</param>
    public void DrawPanel(SpriteBatch spriteBatch, IReadOnlyList<KeyHint> hints, float alpha, float veil = Ui.Veil)
    {
        _panel.DrawVeil(spriteBatch, alpha, veil);
        _panel.Draw(spriteBatch, Panel, alpha);
        if (_hasHints && hints is not null) _hints.DrawCaps(spriteBatch, hints, HintBar.FooterOf(Panel), alpha);
    }

    /// <summary>Draws the heading, the note and the hint bar's words. Use a linear-sampled batch, after DrawPanel.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="heading">The heading, in capitals.</param>
    /// <param name="note">The line under it, or null for none.</param>
    /// <param name="headingColour">Heading color. Palette.Heading unless the form means something by it.</param>
    /// <param name="hints">The same hints passed to DrawPanel, or null.</param>
    /// <param name="alpha">Form fade-in, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, string heading, string note, Color headingColour, IReadOnlyList<KeyHint> hints, float alpha)
    {
        float room = Panel.Width - Ui.Padding * 2;
        Text.Draw(spriteBatch, _font, heading, Panel.Center.X, _headingY, headingColour * alpha, Palette.FormShadow * alpha, centred: true, width: room);
        if (note is not null)
            Text.Draw(spriteBatch, _detailFont, note, Panel.Center.X, _noteY, Palette.Note * alpha, Palette.FormShadow * alpha, centred: true, width: room);
        if (_hasHints && hints is not null) _hints.DrawWords(spriteBatch, hints, HintBar.FooterOf(Panel), alpha, width: room);
    }

    /// <summary>A panel of a size, centered on the canvas.</summary>
    /// <param name="width">Width in screen pixels.</param>
    /// <param name="height">Height in screen pixels.</param>
    public static Rectangle Centred(int width, int height) => new(
        (LegendQuestGame.ScreenWidth - width) / 2,
        (LegendQuestGame.ScreenHeight - height) / 2,
        width,
        height);

    /// <summary>The panel that fills the canvas inside its margins, for the screens that are a whole page.</summary>
    public static Rectangle Full => new((LegendQuestGame.ScreenWidth - Ui.FullWidth) / 2, Ui.FullTop, Ui.FullWidth, Ui.FullHeight);

    /// <summary>Y to draw a panel's heading at, so its capitals start at the padding.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="font">The heading font.</param>
    public static float HeadingTop(Rectangle panel, SpriteFont font) => panel.Top + Ui.Padding - Text.Caps(font).Top;

    /// <summary>Y to draw the note under a panel's heading at.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="font">The heading font.</param>
    /// <param name="noteFont">The note font.</param>
    public static float NoteTop(Rectangle panel, SpriteFont font, SpriteFont noteFont) =>
        panel.Top + Ui.Padding + Text.Caps(font).Height + Ui.Small - Text.Caps(noteFont).Top;

    /// <summary>Height of a panel's heading and note together, from the top of the heading's capitals to the bottom of the note's.</summary>
    /// <param name="font">The heading font.</param>
    /// <param name="noteFont">The note font, or null if there's no note.</param>
    public static float HeadHeight(SpriteFont font, SpriteFont noteFont) =>
        Text.Caps(font).Height + (noteFont is null ? 0f : Ui.Small + Text.Caps(noteFont).Height);
}
