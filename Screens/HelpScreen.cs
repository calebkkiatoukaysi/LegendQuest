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
/// disagree. Pages are laid out when the screen opens: each topic's tips fill the left column, then
/// the right, then go onto a new page if needed. The tabs at the top jump to a topic's first page;
/// left/right (or Q/E, or the shoulder buttons) turn pages, wrapping around. It's a popup over the
/// pause menu, like the options.
/// </remarks>
public class HelpScreen : MenuScreen
{
    private const string Heading = "HOW TO PLAY";
    private const string Note = "LEFT AND RIGHT TURN THE PAGE";
    private const string BackLabel = "BACK";

    /// <summary>Page counter format, in the bottom right corner.</summary>
    private const string PageCounter = "{0} / {1}";

    /// <summary>The first tab, for the controls. Each tip topic gets a tab after it.</summary>
    private const string ControlsTab = "KEYS";

    /// <summary>Headings over the second and third control columns.</summary>
    private const string KeyboardHeading = "KEYBOARD AND MOUSE";
    private const string PadHeading = "GAMEPAD";

    /// <summary>Panel inset from the sides and top, in screen pixels. It covers nearly the whole screen.</summary>
    private static readonly Point PanelInset = new(48, 16);

    /// <summary>Tab size, gap between tabs, and space below the heading above them.</summary>
    private static readonly Point TabSize = new(230, 54);
    private const float TabGap = 10f;
    private const float HeadingGap = 10f;

    /// <summary>Gap between the tabs and the page, and between the page and BACK.</summary>
    private const float PageGap = 20f;

    /// <summary>The two tip columns: the gap between them, and between one tip and the next.</summary>
    private const float ColumnGap = 48f;
    private const float TipGap = 12f;

    /// <summary>Gap between a tip's title and its keys when they share a row.</summary>
    private const float KeysBeside = 20f;

    /// <summary>X positions of the three control columns from the page's left edge, in screen pixels.</summary>
    private const float KeysColumn = 440f;
    private const float PadColumn = 880f;

    /// <summary>Min and max gap between control rows, in screen pixels. The actual gap spreads the rows over the page.</summary>
    private const float LeastControlGap = 2f;
    private const float MostControlGap = 12f;

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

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
    private readonly List<ButtonSprite> _tabs = new();

    /// <summary>Each page, laid out once: its tab, its text (position and color), and its rows of key caps.</summary>
    private readonly List<int> _pageTabs = new();
    private readonly List<List<(string Text, Vector2 At, Color Colour)>> _pageWords = new();
    private readonly List<List<(IReadOnlyList<string> Keys, Vector2 At)>> _pageCaps = new();

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Rectangle _panelBounds;
    private Rectangle _page;
    private float _footY;
    private int _shown;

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
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        var back = new MenuEntry(BackLabel, Palette.Bone);
        back.Selected += ExitScreen;
        MenuEntries.Add(back);

        AddTab(ControlsTab);
        foreach (TipTopic topic in Enum.GetValues<TipTopic>()) AddTab(TopicTabs[topic]);
    }

    /// <summary>Loads the form, fonts, key caps and tabs, and lays out every page.</summary>
    public override void Activate()
    {
        base.Activate();

        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _keys.LoadContent(Content);
        _font = Content.Load<SpriteFont>("spectral-ui");
        _detailFont = Content.Load<SpriteFont>("spectral-detail");
        foreach (ButtonSprite tab in _tabs) tab.LoadContent(Content);

        LayOut();
        LayOutControls();
        foreach (TipTopic topic in Enum.GetValues<TipTopic>()) LayOutTopic(topic);
        Show(0);
    }

    /// <summary>BACK and Escape, then page turning and tabs.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        base.HandleInput(gameTime, input);
        if (IsExiting) return;

        if (_previousPage.Occurred(input)) Turn(-1);
        else if (_nextPage.Occurred(input)) Turn(1);

        foreach (ButtonSprite tab in _tabs) tab.Update(gameTime, input);
    }

    /// <summary>Draws the veil, panel, tabs and key caps, then the text, then BACK.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, _panelBounds, alpha);
        foreach (ButtonSprite tab in _tabs)
        {
            tab.Opacity = alpha;
            tab.Draw(gameTime, spriteBatch);
        }
        foreach ((IReadOnlyList<string> keys, Vector2 at) in _pageCaps[_shown]) _keys.DrawCaps(spriteBatch, keys, at, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        Text.Draw(spriteBatch, _font, Heading, _panelBounds.Center.X, _panelBounds.Top + FormPanel.Padding,
            Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        foreach ((string text, Vector2 at, Color colour) in _pageWords[_shown])
            Text.Draw(spriteBatch, _detailFont, text, at.X, at.Y, colour * alpha, Palette.FormShadow * alpha);
        foreach ((IReadOnlyList<string> keys, Vector2 at) in _pageCaps[_shown]) _keys.DrawLetters(spriteBatch, keys, at, alpha);

        Text.Draw(spriteBatch, _detailFont, Note, _page.Left, _footY, Palette.Note * alpha, Palette.FormShadow * alpha);
        string counter = string.Format(CultureInfo.InvariantCulture, PageCounter, _shown + 1, _pageTabs.Count);
        Text.Draw(spriteBatch, _detailFont, counter, _page.Right, _footY, Palette.Note * alpha, Palette.FormShadow * alpha, rightAligned: true);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>For the proof run, which can't press keys: shows a page by index from 0, wrapping past the last.</summary>
    internal void ProofPage(int page) => Show(page % _pageTabs.Count);

    /// <summary>Adds a tab that jumps to its first page when clicked.</summary>
    private void AddTab(string label)
    {
        int index = _tabs.Count;
        var tab = new ButtonSprite(label, Vector2.Zero, Palette.Bone, TabSize);
        tab.Clicked += () =>
        {
            int first = _pageTabs.IndexOf(index);
            if (first < 0 || first == _shown) return;

            Audio.Play(Sfx.MenuMove);
            Show(first);
        };
        _tabs.Add(tab);
    }

    /// <summary>Turns a page forward or back, wrapping around.</summary>
    /// <param name="step">-1 or 1.</param>
    private void Turn(int step)
    {
        Audio.Play(Sfx.MenuMove);
        Show((_shown + step + _pageTabs.Count) % _pageTabs.Count);
    }

    /// <summary>Shows a page and highlights its tab in torchlight color.</summary>
    private void Show(int page)
    {
        _shown = page;
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Accent = i == _pageTabs[page] ? Palette.Torch : Palette.Bone;
            _tabs[i].Focused = i == _pageTabs[page];
        }
    }

    /// <summary>Places the panel, the tabs under the heading, BACK at the bottom, and the page in between.</summary>
    private void LayOut()
    {
        _panelBounds = new Rectangle(PanelInset.X, PanelInset.Y,
            LegendQuestGame.ScreenWidth - PanelInset.X * 2, LegendQuestGame.ScreenHeight - PanelInset.Y * 2);

        float tabsTop = _panelBounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap;
        float row = _tabs.Count * TabSize.X + (_tabs.Count - 1) * TabGap;
        for (int i = 0; i < _tabs.Count; i++)
            _tabs[i].Center = new Vector2(_panelBounds.Center.X - row / 2f + i * (TabSize.X + TabGap) + TabSize.X / 2f, tabsTop + TabSize.Y / 2f);

        ButtonSprite back = MenuEntries[0].Plate;
        float backTop = _panelBounds.Bottom - FormPanel.Padding - back.Size.Y;
        LayOutColumn(new Vector2(_panelBounds.Center.X, backTop + back.Size.Y / 2f), 0f);
        _footY = backTop + (back.Size.Y - _detailFont.LineSpacing) / 2f;

        int top = (int)(tabsTop + TabSize.Y + PageGap);
        _page = new Rectangle(_panelBounds.Left + FormPanel.Padding, top,
            _panelBounds.Width - FormPanel.Padding * 2, (int)(backTop - PageGap) - top);
    }

    /// <summary>Lays out the controls page: actions down the left, their key caps, and the gamepad column, under headings, with rows spread down the page.</summary>
    private void LayOutControls()
    {
        var words = new List<(string Text, Vector2 At, Color Colour)>();
        var caps = new List<(IReadOnlyList<string> Keys, Vector2 At)>();

        float keysX = _page.Left + KeysColumn;
        float padX = _page.Left + PadColumn;
        words.Add((KeyboardHeading, new Vector2(keysX, _page.Top), Palette.Note));
        words.Add((PadHeading, new Vector2(padX, _page.Top), Palette.Note));

        float y = _page.Top + _detailFont.LineSpacing + TipGap;
        float spare = _page.Bottom - y - Controls.Length * KeyCaps.Height;
        float gap = MathHelper.Clamp(spare / Controls.Length, LeastControlGap, MostControlGap);
        foreach ((string what, string[] keys, string pad) in Controls)
        {
            float textY = y + (KeyCaps.Height - _detailFont.LineSpacing) / 2f;
            words.Add((what.ToUpperInvariant(), new Vector2(_page.Left, textY), Palette.Bone));
            caps.Add((keys, new Vector2(keysX, y)));
            if (pad.Length > 0) words.Add((pad.ToUpperInvariant(), new Vector2(padX, textY), Palette.Note));
            y += KeyCaps.Height + gap;
        }

        AddPage(0, words, caps);
    }

    /// <summary>Lays out a topic's pages: each tip's title in gold with its keys beside it (or below if they don't fit) and its text under that, filling the left column, then the right, then a new page.</summary>
    private void LayOutTopic(TipTopic topic)
    {
        int tab = _tabs.FindIndex(each => each.Label == TopicTabs[topic]);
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
            words.Add((title, new Vector2(x, y + (rowHeight - _detailFont.LineSpacing) / 2f), Palette.Gold));
            if (beside && keys > 0f) caps.Add((tip.Keys, new Vector2(x + width - keys, y + (rowHeight - KeyCaps.Height) / 2f)));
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
