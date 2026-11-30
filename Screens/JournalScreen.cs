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
/// Popup, from J or the pause menu's JOURNAL. The main story's chapter and what it wants of you next,
/// then every side quest you've heard of, under way or done, down the left; the one picked on the
/// right, with who asked, where, what it's about, its steps so far, what to do now and what it pays.
/// </summary>
/// <remarks>
/// Everything on it is worked out from the game's flags as it opens (Quests), so it's whatever the
/// story says and saves with nothing of its own. It's drawn on the forms' marble-and-enamel panel,
/// the bright storybook look the pause menu has. The arrows or the mouse pick a row; J, Esc or a
/// pad's B close it.
/// </remarks>
public class JournalScreen : GameScreen
{
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    private const int PanelWidth = 1300;
    private const int PanelHeight = 780;

    /// <summary>How wide the list down the left is, and the gap between it and the page on the right, in screen pixels.</summary>
    private const int ListWidth = 430;
    private const int ColumnGap = 50;

    /// <summary>The gap under the heading, and round a row's two lines.</summary>
    private const float HeadingGap = 20f;
    private const int RowPadding = 14;

    /// <summary>How big the line under a row's title is drawn, against the detail font: it gets two lines of its own.</summary>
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

    /// <summary>The rows: null for the main story, then each side quest that's been heard of, under way first.</summary>
    private readonly List<Quest> _rows = new();

    /// <summary>How many side quests are still to be heard of.</summary>
    private int _unknown;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _pixel;
    private Rectangle _bounds;
    private int _selected;

    /// <summary>Builds the journal for a game, as it stands.</summary>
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

        // Open on the first side quest under way, if there is one, since the story's on the HUD already.
        _selected = _rows.Count > 1 ? 1 : 0;
    }

    /// <summary>Which row's picked, for the proof run.</summary>
    internal int ProofSelected { set => _selected = Math.Clamp(value, 0, _rows.Count - 1); }

    /// <summary>Loads the fonts and the panel, and lays it out in the middle of the screen.</summary>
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

    /// <summary>Lets go of the pixel and the content.</summary>
    public override void Unload()
    {
        _pixel?.Dispose();
        _content?.Unload();
    }

    /// <summary>Up and down pick a row, the mouse picks the one it's over, and J, Esc or B close it.</summary>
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

    /// <summary>Draws the veil, the panel, the list and the page of whatever's picked.</summary>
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

    /// <summary>How tall a row of the list is: its title, two lines under it and the room round them.</summary>
    private int RowHeight => _detailFont.LineSpacing + (int)MathF.Ceiling(UnderLine * 2) + RowPadding;

    /// <summary>How far apart the lines under a row's title are.</summary>
    private float UnderLine => _detailFont.LineSpacing * UnderScale;

    /// <summary>Where the list starts, under the heading.</summary>
    private int ListTop => (int)(_bounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap);

    /// <summary>A row of the list's box, in screen pixels.</summary>
    private Rectangle RowBounds(int row) => new(_bounds.Left + FormPanel.Padding, ListTop + row * RowHeight, ListWidth, RowHeight - 6);

    /// <summary>The picked row's plate, the others' fainter, and the rule between the list and the page.</summary>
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

    /// <summary>The rows: the story's, then each quest's title with where it is under it.</summary>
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

    /// <summary>The line under a row's title, a little smaller than the title, on up to two lines, cut short with "..." past that.</summary>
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

    /// <summary>The page on the right: the story's chapter and objective, or a side quest in full.</summary>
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

    /// <summary>A page's title, in the big font.</summary>
    private float Title(SpriteBatch spriteBatch, string text, float x, float y, float width, float alpha)
    {
        Text.Draw(spriteBatch, _font, text, x, y, Palette.Heading * alpha, Palette.FormShadow * alpha, width: width);
        return y + _font.LineSpacing + LineGap;
    }

    /// <summary>A section's label, small and gold.</summary>
    private float Label(SpriteBatch spriteBatch, string text, float x, float y, float alpha)
    {
        Text.Draw(spriteBatch, _detailFont, text, x, y, Palette.Trim * alpha, Palette.FormShadow * alpha);
        return y + _detailFont.LineSpacing;
    }

    /// <summary>Some text wrapped to the page's width, in a colour.</summary>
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
