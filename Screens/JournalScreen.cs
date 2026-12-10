using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;

namespace LegendQuest.Screens;

/// <summary>
/// The quest journal popup (J, or JOURNAL in the pause menu). The left side lists the main story's
/// chapter and objective, then every side quest you've found, active or done. The right side shows the
/// selected one: who gave it, where, what it's about, steps so far, current task and reward.
/// </summary>
/// <remarks>
/// Everything is worked out from the game's flags when it opens (Quests), so it stores nothing of its
/// own. It uses the forms' marble-and-enamel panel, the same bright storybook look as the pause menu.
/// Arrows select a row and the mouse lights the one it's over, which a click selects; J, Esc or
/// gamepad B closes it. A list longer than the panel scrolls (the keys keep the selection in view,
/// the wheel scrolls it), and so does a page with more on it than fits (the wheel over the page,
/// Page Up and Page Down, or the right stick). A new page fades in over the last.
/// </remarks>
public class JournalScreen : GameScreen
{
    private const int PanelHeight = 780;

    /// <summary>Width of the list on the left, and the gap between it and the page on the right, in screen pixels.</summary>
    private const int ListWidth = 440;
    private const int ColumnGap = Ui.Padding + Ui.Tight;

    /// <summary>Padding around a row's lines, and the gap between rows.</summary>
    private const int RowPadding = Ui.Small;
    private const int RowGap = Ui.Hair + 2;

    /// <summary>Scale of the line under a row's title, relative to the detail font. It gets two lines.</summary>
    private const float UnderScale = 0.85f;
    private const float LineGap = 6f;
    private const float SectionGap = Ui.Section - 2f;

    /// <summary>The scroll cue at the foot of a list or page with more below: a gold chevron from indicators.png. Cell size, row and column, and draw scale.</summary>
    private const int CueCell = 18;
    private const int CueRow = 2;
    private const int CueDown = 3;
    private const int CueUp = 2;
    private const float CueScale = 2f;

    private const string Heading = "JOURNAL";
    private const string StoryRow = "THE STORY";
    private const string MoreWork = "More work on Fennick's board, and townsfolk with a gold \"!\"";
    private const string Nothing = "No side quests yet. Townsfolk with a gold \"!\" over them have work.";

    private static readonly KeyHint[] Hints = { KeyHint.Move, new("CLOSE", "J", "ESC") };
    private static readonly KeyHint[] LongHints = { KeyHint.Move, new("READ ON", KeyCaps.Wheel), new("CLOSE", "J", "ESC") };

    private readonly SaveData _game;
    private readonly FormPanel _panel = new();
    private readonly HintBar _hintBar = new();

    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _pageUp = new(new[] { Buttons.RightThumbstickUp }, new[] { Keys.PageUp }, true);
    private readonly InputAction _pageDown = new(new[] { Buttons.RightThumbstickDown }, new[] { Keys.PageDown }, true);
    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.J, Keys.Escape }, true);

    /// <summary>The rows: null for the main story, then each known side quest, active ones first.</summary>
    private readonly List<Quest> _rows = new();

    /// <summary>How many side quests haven't been found yet.</summary>
    private int _unknown;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _cues;
    private Rectangle _bounds;
    private int _selected;

    /// <summary>The row the mouse is over, or -1, and the first row in view.</summary>
    private int _hovered = -1;
    private int _scroll;

    /// <summary>How far down the page is scrolled, in screen pixels, and how tall the page's contents were when last drawn.</summary>
    private float _pageScroll;
    private float _pageHeight;

    /// <summary>The row whose page is fading out under the new one, how far down it was scrolled, and how far the fade has got, 0 to 1.</summary>
    private int _leaving;
    private float _leavingScroll;
    private float _switched = 1f;

    /// <summary>While a page draws: how far down it's shifted, and the lowest Y anything on it reached.</summary>
    private float _shift;
    private float _pageEnd;

    /// <summary>Builds the journal from the game's current state.</summary>
    /// <param name="game">The game whose flags it reads.</param>
    public JournalScreen(SaveData game)
    {
        _game = game;
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        _rows.Add(null);
        foreach (QuestState state in new[] { QuestState.Active, QuestState.Done })
        {
            foreach (Quest quest in Quests.All)
                if (Quests.Progress(quest, game.Flags).State == state) _rows.Add(quest);
        }
        foreach (Quest quest in Quests.All)
            if (Quests.Progress(quest, game.Flags).State == QuestState.Unknown) _unknown++;

        // Open on the first active side quest if there is one, since the story is already on the HUD.
        _selected = _rows.Count > 1 ? 1 : 0;
    }

    /// <summary>Selected row, for the proof run.</summary>
    internal int ProofSelected
    {
        set
        {
            _selected = Math.Clamp(value, 0, _rows.Count - 1);
            _pageScroll = 0f;
            Reveal();
        }
    }

    /// <summary>Loads the fonts and panel, and centers it on screen.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _hintBar.LoadContent(_content);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _cues = _content.Load<Texture2D>("indicators");

        _bounds = FormLayout.Centred(Ui.WideWidth, PanelHeight);
        Reveal();
        _audio?.Play(Sfx.MenuConfirm);
    }

    /// <summary>Unloads the content.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Up and down select a row, the mouse lights the row it's over and a click selects it, the wheel scrolls what it's over, and J, Esc or B close.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_close.Occurred(input))
        {
            _audio?.Play(Sfx.MenuBack);
            ExitScreen();
            return;
        }

        int was = _selected;
        if (_up.Occurred(input)) _selected = (_selected + _rows.Count - 1) % _rows.Count;
        if (_down.Occurred(input)) _selected = (_selected + 1) % _rows.Count;
        if (_selected != was) Reveal();

        Point mouse = input.MousePosition;
        _hovered = -1;
        for (int i = _scroll; i < _rows.Count && i < _scroll + RowsShown; i++)
            if (RowBounds(i).Contains(mouse)) _hovered = i;
        if (input.IsNewLeftClick && _hovered >= 0) _selected = _hovered;

        float line = _detailFont.LineSpacing;
        if (input.WheelTurn != 0)
        {
            if (mouse.X < PageLeft) _scroll = Math.Clamp(_scroll - input.WheelTurn, 0, Math.Max(0, _rows.Count - RowsShown));
            else _pageScroll -= input.WheelTurn * line * 2f;
        }
        if (_pageUp.Occurred(input)) _pageScroll -= line * 4f;
        if (_pageDown.Occurred(input)) _pageScroll += line * 4f;

        if (_selected != was)
        {
            _leaving = was;
            _leavingScroll = _pageScroll;
            _switched = 0f;
            _pageScroll = 0f;
            _audio?.Play(Sfx.MenuMove);
        }
        _pageScroll = MathHelper.Clamp(_pageScroll, 0f, MathF.Max(0f, _pageHeight - PageArea.Height));
    }

    /// <summary>Runs the transition and the fade between pages.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _switched = MathF.Min(1f, _switched + (float)gameTime.ElapsedGameTime.TotalSeconds / Ui.SwitchSeconds);
    }

    /// <summary>Draws the veil, the panel, the list, the selected entry's page, and the hints.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        float coming = alpha * Ui.EaseOut(_switched), going = alpha - coming;
        Vector2 footer = HintBar.FooterOf(_bounds);
        bool longPage = _pageHeight > PageArea.Height;
        KeyHint[] hints = longPage ? LongHints : Hints;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _panel.DrawVeil(spriteBatch, alpha, Ui.FullVeil);
        _panel.Draw(spriteBatch, _bounds, alpha);
        DrawRowPlates(spriteBatch, alpha);
        DrawCues(spriteBatch, alpha);
        _hintBar.DrawCaps(spriteBatch, hints, footer, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        Text.Draw(spriteBatch, _font, Heading, _bounds.Center.X, FormLayout.HeadingTop(_bounds, _font), Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        DrawList(spriteBatch, alpha);
        if (going > 0f)
        {
            _shift = -_leavingScroll;
            DrawPage(spriteBatch, _rows[Math.Clamp(_leaving, 0, _rows.Count - 1)], going);
        }
        _shift = -_pageScroll;
        _pageEnd = ListTop;
        DrawPage(spriteBatch, _rows[_selected], coming);
        _pageHeight = _pageEnd + _pageScroll - ListTop;
        _hintBar.DrawWords(spriteBatch, hints, footer, alpha);
        spriteBatch.End();
    }

    /// <summary>Row height: the title, two lines under it, and padding.</summary>
    private int RowHeight => _detailFont.LineSpacing + (int)MathF.Ceiling(UnderLine * 2) + RowPadding;

    /// <summary>Line spacing for the lines under a row's title.</summary>
    private float UnderLine => _detailFont.LineSpacing * UnderScale;

    /// <summary>Y of the gold rule under the heading, and where the list and the page start below it.</summary>
    private int RuleTop => (int)(_bounds.Top + Ui.Padding + FormLayout.HeadHeight(_font, null) + Ui.Gap);
    private int ListTop => RuleTop + Ui.Gap;

    /// <summary>Y where the list and the page end, above the hint bar.</summary>
    private int ListBottom => (int)HintBar.FooterOf(_bounds).Y - Ui.Section;

    /// <summary>How many rows fit in the list.</summary>
    private int RowsShown => Math.Max(1, (ListBottom - ListTop + RowGap) / RowHeight);

    /// <summary>X where the page starts, right of the list.</summary>
    private int PageLeft => _bounds.Left + Ui.Padding + ListWidth + ColumnGap;

    /// <summary>The page's area, in screen pixels.</summary>
    private Rectangle PageArea => new(PageLeft, ListTop, _bounds.Right - Ui.Padding - PageLeft, ListBottom - ListTop);

    /// <summary>A list row's box at the current scroll, in screen pixels.</summary>
    private Rectangle RowBounds(int row) => new(_bounds.Left + Ui.Padding, ListTop + (row - _scroll) * RowHeight, ListWidth, RowHeight - RowGap);

    /// <summary>Scrolls the list just enough to show the selected row.</summary>
    private void Reveal()
    {
        if (_detailFont is null) return;
        if (_selected < _scroll) _scroll = _selected;
        else if (_selected >= _scroll + RowsShown) _scroll = _selected - RowsShown + 1;
    }

    /// <summary>Draws each row in view's fill (bright with a gold marker for the selected one, faint for the one under the mouse), the scroll bar, the divider between the list and the page, and the rule under the heading.</summary>
    private void DrawRowPlates(SpriteBatch spriteBatch, float alpha)
    {
        for (int i = _scroll; i < _rows.Count && i < _scroll + RowsShown; i++)
            _panel.DrawRow(spriteBatch, RowBounds(i), i == _selected, i == _hovered, alpha);

        int listRight = _bounds.Left + Ui.Padding + ListWidth;
        ScrollBar.Draw(spriteBatch, ScreenManager.BlankTexture, new Rectangle(listRight + ScrollBar.Gap, ListTop, ScrollBar.Width, ListBottom - ListTop),
            _scroll, RowsShown, _rows.Count, alpha);

        _panel.Fill(spriteBatch, new Rectangle(listRight + ColumnGap / 2, ListTop, 2, ListBottom - ListTop), Palette.Trim * (0.5f * alpha));
        _panel.Fill(spriteBatch, new Rectangle(_bounds.Left + Ui.Padding, RuleTop, _bounds.Width - Ui.Padding * 2, 2), Palette.Trim * (0.5f * alpha));
    }

    /// <summary>Draws the gold chevrons that say the page goes on above or below what's showing.</summary>
    private void DrawCues(SpriteBatch spriteBatch, float alpha)
    {
        Rectangle page = PageArea;
        float size = CueCell * CueScale;
        if (_pageScroll > 0f) Cue(spriteBatch, CueUp, new Vector2(page.Right - size, page.Top), alpha);
        if (_pageHeight - _pageScroll > page.Height) Cue(spriteBatch, CueDown, new Vector2(page.Right - size, page.Bottom - size), alpha);
    }

    /// <summary>Draws one chevron from indicators.png.</summary>
    private void Cue(SpriteBatch spriteBatch, int column, Vector2 at, float alpha) =>
        spriteBatch.Draw(_cues, at, new Rectangle(column * CueCell, CueRow * CueCell, CueCell, CueCell), Color.White * alpha,
            0f, Vector2.Zero, CueScale, SpriteEffects.None, Layers.RowMarker);

    /// <summary>Draws the rows in view: the story, then each quest's title with its objective under it.</summary>
    private void DrawList(SpriteBatch spriteBatch, float alpha)
    {
        int last = Math.Min(_rows.Count, _scroll + RowsShown);
        for (int i = _scroll; i < last; i++)
        {
            Rectangle row = RowBounds(i);
            float x = row.Left + Ui.RowInset + Ui.Hair;
            float y = row.Top + Ui.Hair;
            Quest quest = _rows[i];
            string title = quest is null ? StoryRow : quest.Title.ToUpperInvariant();
            QuestProgress progress = quest is null ? default : Quests.Progress(quest, _game.Flags);
            bool done = quest is not null && progress.State == QuestState.Done;

            string tag = quest is null ? "MAIN" : done ? "DONE" : "SIDE";
            float tagWidth = _detailFont.MeasureString(tag).X;
            Text.Draw(spriteBatch, _detailFont, title, x, y, (done ? Palette.Note : Palette.Heading) * alpha, Palette.FormShadow * alpha,
                width: row.Right - Ui.RowInset - tagWidth - Ui.Small - x);
            Text.Draw(spriteBatch, _detailFont, tag, row.Right - Ui.RowInset, y, (done ? Palette.Note : quest is null ? Palette.Ember : Palette.Gold) * alpha,
                Palette.FormShadow * alpha, rightAligned: true);

            string under = quest is null ? Quests.Chapter(_game.Flags) : done ? "Finished" : progress.Objective;
            DrawUnder(spriteBatch, under, x, y + _detailFont.LineSpacing, row.Right - Ui.RowInset - x, Palette.Note * (0.9f * alpha), Palette.FormShadow * alpha);
        }

        // Under the last row, if the list ends with room to spare.
        float footY = RowBounds(_rows.Count).Top + Ui.Tight;
        string foot = _rows.Count == 1 ? Nothing : _unknown > 0 ? MoreWork : null;
        if (foot is null || last < _rows.Count) return;
        foreach (string line in Text.Wrap(foot, _detailFont, ListWidth - Ui.Small))
        {
            if (footY + _detailFont.LineSpacing > ListBottom) break;
            Text.Draw(spriteBatch, _detailFont, line, _bounds.Left + Ui.Padding + Ui.Hair, footY, Palette.Note * (0.85f * alpha), Palette.FormShadow * alpha);
            footY += _detailFont.LineSpacing;
        }
    }

    /// <summary>Draws the line under a row's title, a bit smaller, on up to two lines, cut off with dots after that.</summary>
    private void DrawUnder(SpriteBatch spriteBatch, string text, float x, float y, float width, Color colour, Color shadow)
    {
        List<string> lines = Text.Wrap(text ?? string.Empty, _detailFont, width / UnderScale);
        if (lines.Count == 0) return;

        Text.Draw(spriteBatch, _detailFont, lines[0], x, y, colour, shadow, scale: UnderScale);
        if (lines.Count == 1) return;

        // Everything after the first line goes on the second, and what doesn't fit is cut.
        string rest = string.Join(" ", lines.GetRange(1, lines.Count - 1));
        Text.Draw(spriteBatch, _detailFont, rest, x, y + UnderLine, colour, shadow, width: width, dots: true, scale: UnderScale);
    }

    /// <summary>Draws the right-hand page: the story chapter, what's happened so far and the objective, or a side quest's full details. Lines scrolled out of the page aren't drawn.</summary>
    private void DrawPage(SpriteBatch spriteBatch, Quest quest, float alpha)
    {
        float left = PageLeft;
        float width = PageArea.Width - CueCell * CueScale;
        float y = ListTop + _shift;

        if (quest is null)
        {
            y = Title(spriteBatch, "THE STORY", left, y, width, alpha);
            y = Line(spriteBatch, Quests.Chapter(_game.Flags), left, y, width, Palette.Note, alpha) + SectionGap;
            y = Label(spriteBatch, "SO FAR", left, y, alpha);
            y = Line(spriteBatch, Quests.SoFar(_game), left, y, width, Palette.Bone, alpha) + SectionGap;
            y = Label(spriteBatch, "NOW", left, y, alpha);
            y = Line(spriteBatch, Quests.MainObjective(_game), left, y, width, Palette.Torch, alpha) + SectionGap;
            Line(spriteBatch, "Side quests never stand in the story's way. Take them when you like, and the story will wait.", left, y, width, Palette.Bone, alpha);
            return;
        }

        QuestProgress progress = Quests.Progress(quest, _game.Flags);
        y = Title(spriteBatch, quest.Title.ToUpperInvariant(), left, y, width, alpha);
        y = Line(spriteBatch, quest.Giver + "   ·   " + quest.Where, left, y, width, Palette.Note, alpha) + LineGap;
        y = Line(spriteBatch, quest.Summary, left, y, width, Palette.Bone, alpha) + SectionGap;

        if (progress.State == QuestState.Done)
        {
            y = Label(spriteBatch, "DONE", left, y, alpha);
            y = Line(spriteBatch, progress.Objective, left, y, width, Palette.Torch, alpha) + SectionGap;
        }
        else
        {
            y = Label(spriteBatch, "NOW", left, y, alpha);
            y = Line(spriteBatch, progress.Objective, left, y, width, Palette.Torch, alpha) + SectionGap;
            if (progress.Step > 0)
            {
                y = Label(spriteBatch, "SO FAR", left, y, alpha);
                for (int i = 0; i < progress.Step; i++)
                    y = Line(spriteBatch, "·  " + quest.Steps[i].Objective, left, y, width, Palette.Note, alpha);
                y += SectionGap;
            }
        }

        y = Label(spriteBatch, "REWARD", left, y, alpha);
        Line(spriteBatch, quest.Reward, left, y, width, Palette.Gold, alpha);
    }

    /// <summary>Whether a line at a Y is inside the page, so it's drawn. Lines scrolled off the top or past the bottom aren't. Also notes how far down the page has got.</summary>
    private bool OnPage(float y, float height)
    {
        _pageEnd = MathF.Max(_pageEnd, y + height);
        return y >= ListTop - 1f && y + height <= ListBottom + 1f;
    }

    /// <summary>Draws a page title in the big font.</summary>
    private float Title(SpriteBatch spriteBatch, string text, float x, float y, float width, float alpha)
    {
        if (OnPage(y, _font.LineSpacing))
            Text.Draw(spriteBatch, _font, text, x, y - Text.Caps(_font).Top + Text.Caps(_detailFont).Top, Palette.Heading * alpha, Palette.FormShadow * alpha, width: width);
        return y + _font.LineSpacing + LineGap - Text.Caps(_font).Top + Text.Caps(_detailFont).Top;
    }

    /// <summary>Draws a small gold section label.</summary>
    private float Label(SpriteBatch spriteBatch, string text, float x, float y, float alpha)
    {
        if (OnPage(y, _detailFont.LineSpacing))
            Text.Draw(spriteBatch, _detailFont, text, x, y, Palette.Trim * alpha, Palette.FormShadow * alpha);
        return y + _detailFont.LineSpacing;
    }

    /// <summary>Draws text wrapped to the page width, in a color.</summary>
    private float Line(SpriteBatch spriteBatch, string text, float x, float y, float width, Color colour, float alpha)
    {
        foreach (string line in Text.Wrap(text ?? string.Empty, _detailFont, width))
        {
            if (OnPage(y, _detailFont.LineSpacing))
                Text.Draw(spriteBatch, _detailFont, line, x, y, colour * alpha, Palette.FormShadow * alpha);
            y += _detailFont.LineSpacing;
        }
        return y;
    }
}
