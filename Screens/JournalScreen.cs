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
/// Arrows or the mouse select a row; J, Esc or gamepad B closes it.
/// </remarks>
public class JournalScreen : GameScreen
{
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    private const int PanelWidth = 1300;
    private const int PanelHeight = 780;

    /// <summary>Width of the list on the left, and the gap between it and the page on the right, in screen pixels.</summary>
    private const int ListWidth = 430;
    private const int ColumnGap = 50;

    /// <summary>Gap below the heading, and padding around a row's two lines.</summary>
    private const float HeadingGap = 20f;
    private const int RowPadding = 14;

    /// <summary>Scale of the line under a row's title, relative to the detail font. It gets two lines.</summary>
    private const float UnderScale = 0.85f;
    private const float LineGap = 6f;
    private const float SectionGap = 22f;

    private const string Heading = "JOURNAL";
    private const string Hint = "UP AND DOWN PICK   ·   J OR ESC CLOSES";
    private const string StoryRow = "THE STORY";
    private const string MoreWork = "More work on Fennick's board, and townsfolk with a gold \"!\"";
    private const string Nothing = "No side quests yet. Townsfolk with a gold \"!\" over them have work.";

    private readonly SaveData _game;
    private readonly FormPanel _panel = new();

    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.J, Keys.Escape }, true);

    /// <summary>The rows: null for the main story, then each known side quest, active ones first.</summary>
    private readonly List<Quest> _rows = new();

    /// <summary>How many side quests haven't been found yet.</summary>
    private int _unknown;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _pixel;
    private Rectangle _bounds;
    private int _selected;

    /// <summary>Builds the journal from the game's current state.</summary>
    /// <param name="game">The game whose flags it reads.</param>
    public JournalScreen(SaveData game)
    {
        _game = game;
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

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
    internal int ProofSelected { set => _selected = Math.Clamp(value, 0, _rows.Count - 1); }

    /// <summary>Loads the fonts and panel, and centers it on screen.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _pixel = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        _bounds = new Rectangle((LegendQuestGame.ScreenWidth - PanelWidth) / 2, (LegendQuestGame.ScreenHeight - PanelHeight) / 2, PanelWidth, PanelHeight);
        _audio?.Play(Sfx.MenuConfirm);
    }

    /// <summary>Releases the pixel texture and the content.</summary>
    public override void Unload()
    {
        _pixel?.Dispose();
        _content?.Unload();
    }

    /// <summary>Up and down select a row, the mouse selects what it's over, and J, Esc or B close.</summary>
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

        if (input.MouseMoved || input.IsNewLeftClick)
        {
            for (int i = 0; i < _rows.Count; i++)
                if (RowBounds(i).Contains(input.MousePosition)) _selected = i;
        }
        if (_selected != was) _audio?.Play(Sfx.MenuMove);
    }

    /// <summary>Draws the veil, the panel, the list, and the selected entry's page.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha, FormPanel.FullVeil * 0.85f);
        _panel.Draw(spriteBatch, _bounds, alpha);
        DrawRowPlates(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        Text.Draw(spriteBatch, _font, Heading, _bounds.Center.X, _bounds.Top + FormPanel.Padding, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        DrawList(spriteBatch, alpha);
        DrawPage(spriteBatch, alpha);
        Text.Draw(spriteBatch, _detailFont, Hint, _bounds.Center.X, _bounds.Bottom - FormPanel.Padding - _detailFont.LineSpacing,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        spriteBatch.End();
    }

    /// <summary>Row height: the title, two lines under it, and padding.</summary>
    private int RowHeight => _detailFont.LineSpacing + (int)MathF.Ceiling(UnderLine * 2) + RowPadding;

    /// <summary>Line spacing for the lines under a row's title.</summary>
    private float UnderLine => _detailFont.LineSpacing * UnderScale;

    /// <summary>Y where the list starts, under the heading.</summary>
    private int ListTop => (int)(_bounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap);

    /// <summary>A list row's box, in screen pixels.</summary>
    private Rectangle RowBounds(int row) => new(_bounds.Left + FormPanel.Padding, ListTop + row * RowHeight, ListWidth, RowHeight - 6);

    /// <summary>Draws the selected row's plate, fainter plates for the others, and the divider between the list and the page.</summary>
    private void DrawRowPlates(SpriteBatch spriteBatch, float alpha)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            Color plate = i == _selected ? Palette.EnamelLight * 0.75f : Palette.EnamelDeep * 0.45f;
            spriteBatch.Draw(_pixel, RowBounds(i), null, plate * alpha, 0f, Vector2.Zero, SpriteEffects.None, Layers.Selection);
            if (i == _selected)
            {
                Rectangle row = RowBounds(i);
                spriteBatch.Draw(_pixel, new Rectangle(row.Left, row.Top, 6, row.Height), null, Palette.Trim * alpha, 0f, Vector2.Zero, SpriteEffects.None, Layers.ButtonAccent);
            }
        }

        int x = _bounds.Left + FormPanel.Padding + ListWidth + ColumnGap / 2;
        int bottom = Math.Max(_bounds.Bottom - FormPanel.Padding * 2 - _detailFont.LineSpacing, RowBounds(_rows.Count - 1).Bottom);
        spriteBatch.Draw(_pixel, new Rectangle(x, ListTop, 2, bottom - ListTop), null,
            Palette.Trim * (0.6f * alpha), 0f, Vector2.Zero, SpriteEffects.None, Layers.ButtonAccent);
    }

    /// <summary>Draws the rows: the story, then each quest's title with its location under it.</summary>
    private void DrawList(SpriteBatch spriteBatch, float alpha)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            Rectangle row = RowBounds(i);
            float x = row.Left + 20f;
            float y = row.Top + 4f;
            Quest quest = _rows[i];
            string title = quest is null ? StoryRow : quest.Title.ToUpperInvariant();
            QuestProgress progress = quest is null ? default : Quests.Progress(quest, _game.Flags);
            bool done = quest is not null && progress.State == QuestState.Done;

            Text.Draw(spriteBatch, _detailFont, title, x, y, (done ? Palette.Note : Palette.Heading) * alpha, Palette.FormShadow * alpha, width: ListWidth - 140);
            string tag = quest is null ? "MAIN" : done ? "DONE" : "SIDE";
            Text.Draw(spriteBatch, _detailFont, tag, row.Right - 14f, y, (done ? Palette.Note : quest is null ? Palette.Ember : Palette.Gold) * alpha,
                Palette.FormShadow * alpha, rightAligned: true);

            string under = quest is null ? Quests.Chapter(_game.Flags) : done ? "Finished" : progress.Objective;
            DrawUnder(spriteBatch, under, x, y + _detailFont.LineSpacing, ListWidth - 34, Palette.Note * (0.9f * alpha), Palette.FormShadow * alpha);
        }

        float footY = RowBounds(_rows.Count).Top + 10f;
        string foot = _rows.Count == 1 ? Nothing : _unknown > 0 ? MoreWork : null;
        if (foot is null) return;
        foreach (string line in Text.Wrap(foot, _detailFont, ListWidth - 10))
        {
            Text.Draw(spriteBatch, _detailFont, line, _bounds.Left + FormPanel.Padding + 6, footY, Palette.Note * (0.85f * alpha), Palette.FormShadow * alpha);
            footY += _detailFont.LineSpacing;
        }
    }

    /// <summary>Draws the line under a row's title, a bit smaller, on up to two lines, cut off with "..." after that.</summary>
    private void DrawUnder(SpriteBatch spriteBatch, string text, float x, float y, float width, Color colour, Color shadow)
    {
        List<string> lines = Text.Wrap(text ?? string.Empty, _detailFont, width / UnderScale);
        if (lines.Count > 2)
        {
            string last = lines[1];
            while (last.Length > 0 && _detailFont.MeasureString(last + "...").X * UnderScale > width)
            {
                int space = last.LastIndexOf(' ');
                last = last[..(space > 0 ? space : last.Length - 1)];
            }
            lines = new List<string> { lines[0], last.TrimEnd(',', ';', ' ') + "..." };
        }
        for (int i = 0; i < lines.Count; i++)
        {
            var position = new Vector2(MathF.Round(x), MathF.Round(y + i * UnderLine));
            spriteBatch.DrawString(_detailFont, lines[i], position + Palette.ShadowOffset, shadow, 0f, Vector2.Zero, UnderScale, SpriteEffects.None, Layers.TextShadow);
            spriteBatch.DrawString(_detailFont, lines[i], position, colour, 0f, Vector2.Zero, UnderScale, SpriteEffects.None, Layers.Text);
        }
    }

    /// <summary>Draws the right-hand page: the story chapter and objective, or a side quest's full details.</summary>
    private void DrawPage(SpriteBatch spriteBatch, float alpha)
    {
        float left = _bounds.Left + FormPanel.Padding + ListWidth + ColumnGap;
        float width = _bounds.Right - FormPanel.Padding - left;
        float y = ListTop;
        Quest quest = _rows[_selected];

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

    /// <summary>Draws a page title in the big font.</summary>
    private float Title(SpriteBatch spriteBatch, string text, float x, float y, float width, float alpha)
    {
        Text.Draw(spriteBatch, _font, text, x, y, Palette.Heading * alpha, Palette.FormShadow * alpha, width: width);
        return y + _font.LineSpacing + LineGap;
    }

    /// <summary>Draws a small gold section label.</summary>
    private float Label(SpriteBatch spriteBatch, string text, float x, float y, float alpha)
    {
        Text.Draw(spriteBatch, _detailFont, text, x, y, Palette.Trim * alpha, Palette.FormShadow * alpha);
        return y + _detailFont.LineSpacing;
    }

    /// <summary>Draws text wrapped to the page width, in a color.</summary>
    private float Line(SpriteBatch spriteBatch, string text, float x, float y, float width, Color colour, float alpha)
    {
        foreach (string line in Text.Wrap(text ?? string.Empty, _detailFont, width))
        {
            Text.Draw(spriteBatch, _detailFont, line, x, y, colour * alpha, Palette.FormShadow * alpha);
            y += _detailFont.LineSpacing;
        }
        return y;
    }
}
