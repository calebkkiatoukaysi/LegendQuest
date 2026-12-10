using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Components;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;

namespace LegendQuest.Screens;

/// <summary>
/// HOW TO PLAY, from the pause menu: all the controls for keyboard, mouse and gamepad, then every
/// tutorial tip, one or two pages per topic, with keys drawn as key caps.
/// </summary>
/// <remarks>
/// The tips are the manual. Every tip in TutorialCatalog is here under its topic, written once, so a
/// tip you closed too fast or never saw (tips off) can always be found again, and the two never
/// disagree. Pages are laid out when the screen opens: the controls take as many pages as they need,
/// and each topic's tips fill the left column, then the right, then go onto a new page if needed.
/// The tab strip at the top jumps to a topic's first page; left/right (or Q/E, or the shoulder
/// buttons) turn pages, wrapping around, and a new page fades in over the last. It's a popup over
/// the pause menu, like the options.
/// </remarks>
public class HelpScreen : MenuScreen
{
    private const string Heading = "HOW TO PLAY";
    private const string BackLabel = "BACK";

    /// <summary>Page counter format, in the bottom left corner.</summary>
    private const string PageCounter = "PAGE {0} OF {1}";

    /// <summary>The first tab, for the controls. Each tip topic gets a tab after it.</summary>
    private const string ControlsTab = "KEYS";

    /// <summary>Headings over the second and third control columns.</summary>
    private const string KeyboardHeading = "KEYBOARD AND MOUSE";
    private const string PadHeading = "GAMEPAD";

    /// <summary>Width of every tab, and the size of BACK in the footer.</summary>
    private const int TabWidth = 190;
    private static readonly Point BackSize = new(150, Ui.RowHeight);

    /// <summary>The two tip columns: the gap between them, and between one tip and the next.</summary>
    private const float ColumnGap = Ui.Padding;
    private const float TipGap = Ui.Small;

    /// <summary>Gap between a tip's title and its keys when they share a row.</summary>
    private const float KeysBeside = Ui.Section;

    /// <summary>X positions of the keys and gamepad columns from the page's left edge, in screen pixels. What a control does wraps to stay left of its keys.</summary>
    private const float KeysColumn = 600f;
    private const float PadColumn = 1000f;

    /// <summary>Gap between control rows, in screen pixels.</summary>
    private const float ControlGap = Ui.Tight;

    private static readonly KeyHint[] Hints = { new("TURN THE PAGE", KeyCaps.Left, KeyCaps.Right), KeyHint.Back };

    /// <summary>Tab label per topic, in TipTopic order.</summary>
    private static readonly Dictionary<TipTopic, string> TopicTabs = new()
    {
        [TipTopic.Exploring] = "WORLD",
        [TipTopic.Story] = "STORY",
        [TipTopic.Party] = "PARTY",
        [TipTopic.Combat] = "FIGHTS",
        [TipTopic.Gear] = "GEAR",
    };

    /// <summary>Every control: what it does, its keys and buttons as caps, and the gamepad equivalent (empty if there's none).</summary>
    /// <remarks>Bag keys are on the bag's own tips page. Fight keys are here as well as on their tips, since there are only a few and they're the same in every fight.</remarks>
    private static readonly (string What, string[] Keys, string Pad)[] Controls =
    {
        ("Walk", new[] { "W", "A", "S", "D", "ARROWS", KeyCaps.Click }, "Left stick or d-pad"),
        ("Talk, or use something", new[] { "E", "SPACE", "ENTER", KeyCaps.Click }, "A"),
        ("Change who you control", new[] { "TAB", "F1-F4", KeyCaps.Click }, "Right shoulder"),
        ("Rest, out of a fight", new[] { "R" }, string.Empty),
        ("The map, and the world", new[] { "M", "TAB" }, "Y, then the shoulders"),
        ("The quest journal", new[] { "J" }, string.Empty),
        ("Every badge, name and way out", new[] { "ALT" }, string.Empty),
        ("Put a tip away", new[] { "ENTER", KeyCaps.Click }, "X"),
        ("Go on, or roll the dice", new[] { "ENTER", "SPACE", KeyCaps.Click }, "A"),
        ("Answer a question", new[] { "1-4", KeyCaps.Click }, "D-pad, then A"),
        ("Fight: target a foe or a friend, or walk", new[] { KeyCaps.Click, "W", "A", "S", "D" }, "Left stick"),
        ("Fight: the auto attack, skills, potion, Soul-Link", new[] { "1-6", "7", KeyCaps.Click }, string.Empty),
        ("Fight: next foe, assist, clear target, the log", new[] { "TAB", "T", "ESC", "L" }, "Right shoulder"),
        ("Pause, or go back", new[] { "ESC" }, "Start, or B"),
        ("Full screen", new[] { "F11" }, string.Empty),
    };

    private readonly InputAction _previousPage = new(
        new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft, Buttons.LeftShoulder },
        new[] { Keys.Left, Keys.A, Keys.Q }, true);
    private readonly InputAction _nextPage = new(
        new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight, Buttons.RightShoulder },
        new[] { Keys.Right, Keys.D, Keys.E }, true);

    private readonly FormPanel _panel = new();
    private readonly KeyCaps _keys = new();
    private readonly HintBar _hintBar = new();
    private readonly List<string> _tabNames = new();
    private TabStrip _tabs;

    /// <summary>Each page, laid out once: its tab, its text (position and color), and its rows of key caps.</summary>
    private readonly List<int> _pageTabs = new();
    private readonly List<List<(string Text, Vector2 At, Color Colour)>> _pageWords = new();
    private readonly List<List<(IReadOnlyList<string> Keys, Vector2 At)>> _pageCaps = new();

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Rectangle _panelBounds;
    private Rectangle _page;
    private int _shown;

    /// <summary>The page being faded out from under the new one, and how far the fade has got, 0 to 1.</summary>
    private int _leaving;
    private float _switched = 1f;

    /// <summary>Checks every topic has a tab.</summary>
    /// <remarks>Throws on purpose, so a topic added to TipTopic but not here fails at startup instead of its tips silently going missing.</remarks>
    static HelpScreen()
    {
        foreach (TipTopic topic in Enum.GetValues<TipTopic>())
            if (!TopicTabs.ContainsKey(topic)) throw new InvalidOperationException($"Tip topic {topic} has no tab on HelpScreen.");
    }

    /// <summary>Builds BACK and the tabs.</summary>
    public HelpScreen()
    {
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        var back = new MenuEntry(BackLabel, Palette.Bone, BackSize);
        back.Plate.LabelScale = 0.7f;
        back.Selected += ExitScreen;
        MenuEntries.Add(back);

        _tabNames.Add(ControlsTab);
        foreach (TipTopic topic in Enum.GetValues<TipTopic>()) _tabNames.Add(TopicTabs[topic]);
        _tabs = new TabStrip(_tabNames, new[] { "Q" }, new[] { "E" }, TabWidth);
        _tabs.Picked += tab =>
        {
            int first = _pageTabs.IndexOf(tab);
            if (first < 0) return;

            Audio.Play(Sfx.MenuMove);
            Show(first);
        };
    }

    /// <summary>Loads the form, fonts, key caps and tabs, and lays out every page.</summary>
    public override void Activate()
    {
        base.Activate();

        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _keys.LoadContent(Content);
        _hintBar.LoadContent(Content);
        _font = Content.Load<SpriteFont>("spectral-ui");
        _detailFont = Content.Load<SpriteFont>("spectral-detail");
        _tabs.LoadContent(Content, ScreenManager.BlankTexture);

        LayOut();
        LayOutControls();
        foreach (TipTopic topic in Enum.GetValues<TipTopic>()) LayOutTopic(topic);
        Show(0);
        _switched = 1f;
    }

    /// <summary>BACK and Escape, then page turning and tabs.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        base.HandleInput(gameTime, input);
        if (IsExiting) return;

        if (_previousPage.Occurred(input)) Turn(-1);
        else if (_nextPage.Occurred(input)) Turn(1);

        _tabs.Update(gameTime, input);
    }

    /// <summary>Runs the transition and the fade between pages.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _switched = MathF.Min(1f, _switched + (float)gameTime.ElapsedGameTime.TotalSeconds / Ui.SwitchSeconds);
    }

    /// <summary>Draws the veil, panel, tab strip and key caps, then the text and hints, then BACK. While a page turns, the last one fades out under the new one.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        float coming = alpha * Ui.EaseOut(_switched), going = alpha - coming;
        Vector2 footer = HintBar.FooterOf(_panelBounds);

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _panel.DrawVeil(spriteBatch, alpha, Ui.FullVeil);
        _panel.Draw(spriteBatch, _panelBounds, alpha);
        _tabs.Opacity = alpha;
        _tabs.DrawPlates(gameTime, spriteBatch);
        if (going > 0f)
            foreach ((IReadOnlyList<string> keys, Vector2 at) in _pageCaps[_leaving]) _keys.DrawCaps(spriteBatch, keys, at, going);
        foreach ((IReadOnlyList<string> keys, Vector2 at) in _pageCaps[_shown]) _keys.DrawCaps(spriteBatch, keys, at, coming);
        _hintBar.DrawCaps(spriteBatch, Hints, footer, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        Text.Draw(spriteBatch, _font, Heading, _panelBounds.Center.X, FormLayout.HeadingTop(_panelBounds, _font),
            Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        _tabs.DrawLabels(spriteBatch);
        if (going > 0f) DrawPage(spriteBatch, _leaving, going);
        DrawPage(spriteBatch, _shown, coming);

        _hintBar.DrawWords(spriteBatch, Hints, footer, alpha);
        string counter = string.Format(CultureInfo.InvariantCulture, PageCounter, _shown + 1, _pageTabs.Count);
        Text.Draw(spriteBatch, _detailFont, counter, _page.Left, Text.CentredOn(_detailFont, footer.Y + KeyCaps.FaceMiddle),
            Palette.Note * alpha, Palette.FormShadow * alpha);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>For the proof run, which can't press keys: shows a page by index from 0, wrapping past the last.</summary>
    internal void ProofPage(int page) => Show(page % _pageTabs.Count);

    /// <summary>Draws one page's text and the letters on its key caps.</summary>
    private void DrawPage(SpriteBatch spriteBatch, int page, float alpha)
    {
        foreach ((string text, Vector2 at, Color colour) in _pageWords[page])
            Text.Draw(spriteBatch, _detailFont, text, at.X, at.Y, colour * alpha, Palette.FormShadow * alpha);
        foreach ((IReadOnlyList<string> keys, Vector2 at) in _pageCaps[page]) _keys.DrawLetters(spriteBatch, keys, at, alpha);
    }

    /// <summary>Turns a page forward or back, wrapping around.</summary>
    /// <param name="step">-1 or 1.</param>
    private void Turn(int step)
    {
        Audio.Play(Sfx.MenuMove);
        Show((_shown + step + _pageTabs.Count) % _pageTabs.Count);
    }

    /// <summary>Shows a page, fading it in over the one that was up, and opens its tab.</summary>
    private void Show(int page)
    {
        if (page != _shown)
        {
            _leaving = _shown;
            _switched = 0f;
        }
        _shown = page;
        _tabs.Open = _pageTabs[page];
    }

    /// <summary>Places the panel, the tab strip under the heading, the hints and BACK in the footer, and the page in between.</summary>
    private void LayOut()
    {
        _panelBounds = FormLayout.Full;

        float tabsTop = _panelBounds.Top + Ui.Padding + FormLayout.HeadHeight(_font, null) + Ui.Section;
        _tabs.LayOut(_panelBounds.Center.X, tabsTop);

        // BACK sits at the right end of the footer, level with the hint bar.
        Vector2 footer = HintBar.FooterOf(_panelBounds);
        ButtonSprite back = MenuEntries[0].Plate;
        back.Center = new Vector2(_panelBounds.Right - Ui.Padding - back.Size.X / 2f, footer.Y + HintBar.Height / 2f);

        int top = (int)(tabsTop + TabStrip.Height + Ui.Section);
        _page = new Rectangle(_panelBounds.Left + Ui.Padding, top,
            _panelBounds.Width - Ui.Padding * 2, (int)(footer.Y - Ui.Section) - top);
    }

    /// <summary>
    /// Lays out the controls pages: what each control does down the left (wrapped if it's long), its key
    /// caps, and the gamepad column, under headings. The controls that don't fit on one page go onto
    /// the next, under the same headings.
    /// </summary>
    private void LayOutControls()
    {
        float keysX = _page.Left + KeysColumn;
        float padX = _page.Left + PadColumn;
        float line = _detailFont.LineSpacing;

        List<(string Text, Vector2 At, Color Colour)> words = null;
        List<(IReadOnlyList<string> Keys, Vector2 At)> caps = null;
        float y = 0f;
        foreach ((string what, string[] keys, string pad) in Controls)
        {
            List<string> rows = Text.Wrap(what.ToUpperInvariant(), _detailFont, KeysColumn - Ui.Padding);
            float height = MathF.Max(KeyCaps.Height, rows.Count * line);

            // A new page, with its headings, at the start and whenever the next control won't fit.
            if (words is null || y + height > _page.Bottom)
            {
                if (words is not null) AddPage(0, words, caps);
                words = new List<(string Text, Vector2 At, Color Colour)>
                {
                    (KeyboardHeading, new Vector2(keysX, _page.Top), Palette.Trim),
                    (PadHeading, new Vector2(padX, _page.Top), Palette.Trim),
                };
                caps = new List<(IReadOnlyList<string> Keys, Vector2 At)>();
                y = _page.Top + line + TipGap;
            }

            // The caps and the gamepad's words sit level with the middle of what the control does.
            float capsY = y + (height - KeyCaps.Height) / 2f;
            float textY = Text.CentredOn(_detailFont, capsY + KeyCaps.FaceMiddle);
            for (int i = 0; i < rows.Count; i++)
                words.Add((rows[i], new Vector2(_page.Left, textY + (i - (rows.Count - 1) / 2f) * line), Palette.Bone));
            caps.Add((keys, new Vector2(keysX, capsY)));
            if (pad.Length > 0) words.Add((pad.ToUpperInvariant(), new Vector2(padX, textY), Palette.Note));
            y += height + ControlGap;
        }

        AddPage(0, words, caps);
    }

    /// <summary>Lays out a topic's pages: each tip's title in gold with its keys beside it (or below if they don't fit) and its text under that, filling the left column, then the right, then a new page.</summary>
    private void LayOutTopic(TipTopic topic)
    {
        int tab = _tabNames.IndexOf(TopicTabs[topic]);
        float width = (_page.Width - ColumnGap) / 2f;
        float rowHeight = MathF.Max(_detailFont.LineSpacing, KeyCaps.Height);

        var words = new List<(string Text, Vector2 At, Color Colour)>();
        var caps = new List<(IReadOnlyList<string> Keys, Vector2 At)>();
        int column = 0;
        float y = _page.Top;

        foreach (TutorialTip tip in TutorialCatalog.All)
        {
            if (tip.Topic != topic) continue;

            string title = tip.Title.ToUpperInvariant();
            List<string> rows = Text.Wrap(tip.Words(), _detailFont, width);
            float keys = _keys.Measure(tip.Keys);
            bool beside = _detailFont.MeasureString(title).X + KeysBeside + keys <= width;
            float height = rowHeight + rows.Count * _detailFont.LineSpacing + (beside || keys == 0f ? 0f : KeyCaps.Height) + TipGap;

            // Past the bottom of this column: go to the next one, or a new page once both are full.
            if (y + height > _page.Bottom && y > _page.Top)
            {
                y = _page.Top;
                if (++column == 2)
                {
                    AddPage(tab, words, caps);
                    words = new List<(string Text, Vector2 At, Color Colour)>();
                    caps = new List<(IReadOnlyList<string> Keys, Vector2 At)>();
                    column = 0;
                }
            }

            float x = _page.Left + column * (width + ColumnGap);
            float capsY = y + (rowHeight - KeyCaps.Height) / 2f;
            words.Add((title, new Vector2(x, Text.CentredOn(_detailFont, capsY + KeyCaps.FaceMiddle)), Palette.Gold));
            if (beside && keys > 0f) caps.Add((tip.Keys, new Vector2(x + width - keys, capsY)));
            y += rowHeight;

            foreach (string line in rows)
            {
                words.Add((line, new Vector2(x, y), Palette.Bone));
                y += _detailFont.LineSpacing;
            }

            if (!beside && keys > 0f)
            {
                caps.Add((tip.Keys, new Vector2(x, y)));
                y += KeyCaps.Height;
            }
            y += TipGap;
        }

        if (words.Count > 0) AddPage(tab, words, caps);
    }

    /// <summary>Adds a laid-out page under a tab.</summary>
    private void AddPage(int tab, List<(string Text, Vector2 At, Color Colour)> words, List<(IReadOnlyList<string> Keys, Vector2 At)> caps)
    {
        _pageTabs.Add(tab);
        _pageWords.Add(words);
        _pageCaps.Add(caps);
    }
}
