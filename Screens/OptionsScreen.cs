using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The options form, shown over whatever opened it, in four sections side by side: SOUND (master,
/// music and effects volumes), GAME (text speed, difficulty, tutorial tips), FIGHTS (screen shake,
/// hit flashes, damage numbers) and SCREEN (full screen, art style). Each row has its name on the left
/// and its value on the right between two arrows. Left and right change a value, and so does clicking it.
/// </summary>
/// <remarks>
/// Volume changes are heard right away since AudioManager reads the settings every frame. The file is
/// only written when the form closes, not on every press. Same as The Black Box, plus dialogue text
/// speed and difficulty (Story, Balanced, Tactician). Difficulty can't be changed mid-fight; if opened
/// from the pause menu in a fight, its row is faded and the note under the heading says why. The three
/// combat settings (Story/11-combat.md §7.3) apply immediately, even in a fight. The keys go down
/// the left column, then the right, then BACK.
/// </remarks>
public class OptionsScreen : MenuScreen
{
    private const string Heading = "OPTIONS";
    private const string MasterLabel = "MASTER";
    private const string MusicLabel = "MUSIC";
    private const string EffectsLabel = "EFFECTS";
    private const string TextSpeedLabel = "TEXT SPEED";
    private const string DifficultyLabel = "DIFFICULTY";
    private const string LockedNote = "THE DIFFICULTY CAN'T CHANGE MID-FIGHT";
    private const string TipsLabel = "TUTORIAL TIPS";
    private const string ShakeLabel = "SCREEN SHAKE";
    private const string FlashesLabel = "HIT FLASHES";
    private const string NumbersLabel = "DAMAGE NUMBERS";
    private const string DisplayLabel = "DISPLAY";
    private const string LookLabel = "ART STYLE";
    private const string BackLabel = "BACK";

    /// <summary>Volume change per press.</summary>
    private const float VolumeStep = 0.1f;

    /// <summary>The gap between the two columns, a row's size (half the panel inside its padding), and the room on it for its name.</summary>
    private const int ColumnGap = Ui.Padding;
    private static readonly Point RowSize = new((Ui.WideWidth - Ui.Padding * 2 - ColumnGap) / 2, Ui.RowHeight);
    private const float NameRoom = 228f;

    /// <summary>Height of a section's heading above its rows, and the gap between its words and the rule beside them.</summary>
    private const int SectionHead = 34;

    private static readonly KeyHint[] Hints = { KeyHint.Move, KeyHint.Change, KeyHint.Back };

    private readonly FormLayout _form = new();
    private readonly MenuEntry _master;
    private readonly MenuEntry _music;
    private readonly MenuEntry _effects;
    private readonly MenuEntry _textSpeed;
    private readonly MenuEntry _difficulty;
    private readonly MenuEntry _tips;
    private readonly MenuEntry _shake;
    private readonly MenuEntry _flashes;
    private readonly MenuEntry _numbers;
    private readonly MenuEntry _display;
    private readonly MenuEntry _look;
    private readonly MenuEntry _back;

    /// <summary>The sections: name, rows, and which column they're in.</summary>
    private readonly List<(string Name, MenuEntry[] Rows, int Column)> _sections = new();

    /// <summary>Where each section's heading is drawn: its words' top left, and the right end of its rule.</summary>
    private readonly List<(string Name, Vector2 At, int RuleRight)> _heads = new();

    private SpriteFont _detailFont;

    /// <summary>Whether difficulty is locked because a fight is on.</summary>
    private readonly bool _lockDifficulty;

    /// <summary>Builds the eleven rows in their sections, and BACK.</summary>
    /// <param name="lockDifficulty">Whether a fight is on, so difficulty can't change.</param>
    public OptionsScreen(bool lockDifficulty = false)
    {
        _lockDifficulty = lockDifficulty;
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        _master = Row(MasterLabel);
        _music = Row(MusicLabel);
        _effects = Row(EffectsLabel);
        _textSpeed = Row(TextSpeedLabel);
        _difficulty = Row(DifficultyLabel);
        _tips = Row(TipsLabel);
        _shake = Row(ShakeLabel);
        _flashes = Row(FlashesLabel);
        _numbers = Row(NumbersLabel);
        _display = Row(DisplayLabel);
        _look = Row(LookLabel);
        _back = new MenuEntry(BackLabel, Palette.Bone);

        _master.Adjusted += step => ChangeVolume(v => Audio.Settings.MasterVolume = v, Audio.Settings.MasterVolume, step);
        _music.Adjusted += step => ChangeVolume(v => Audio.Settings.MusicVolume = v, Audio.Settings.MusicVolume, step);
        _effects.Adjusted += step => ChangeVolume(v => Audio.Settings.SfxVolume = v, Audio.Settings.SfxVolume, step);
        _textSpeed.Adjusted += ChangeTextSpeed;
        _difficulty.Adjusted += ChangeDifficulty;
        _tips.Adjusted += _ => ToggleTips();
        _shake.Adjusted += ChangeShake;
        _flashes.Adjusted += _ => ToggleFlashes();
        _numbers.Adjusted += _ => ToggleNumbers();
        _display.Adjusted += _ => ToggleFullScreen();
        _look.Adjusted += _ => ToggleLook();
        _back.Selected += Close;

        _sections.Add(("SOUND", new[] { _master, _music, _effects }, 0));
        _sections.Add(("GAME", new[] { _textSpeed, _difficulty, _tips }, 0));
        _sections.Add(("FIGHTS", new[] { _shake, _flashes, _numbers }, 1));
        _sections.Add(("SCREEN", Mannequins.On ? new[] { _display } : new[] { _display, _look }, 1));

        // Keyboard order: down the left column, down the right, then BACK.
        foreach ((_, MenuEntry[] rows, _) in _sections)
            foreach (MenuEntry row in rows) MenuEntries.Add(row);
        MenuEntries.Add(_back);
    }

    /// <summary>Loads the form and centers it on screen.</summary>
    public override void Activate()
    {
        base.Activate();

        _form.LoadContent(Content, ScreenManager.GraphicsDevice);
        _detailFont = Content.Load<SpriteFont>("spectral-detail");
        _difficulty.Plate.Enabled = !_lockDifficulty;

        Relabel();
        LayOut();
    }

    /// <summary>Escape works like BACK.</summary>
    protected override void OnCancel()
    {
        Audio.Play(Sfx.MenuBack);
        Close();
    }

    /// <summary>Draws the veil, panel, heading, section headings and hints, then the rows.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _form.DrawPanel(spriteBatch, Hints, alpha);
        foreach ((string name, Vector2 at, int ruleRight) in _heads)
        {
            int left = (int)(at.X + _detailFont.MeasureString(name).X) + Ui.Small;
            int middle = (int)(at.Y + Text.Caps(_detailFont).Top + Text.Caps(_detailFont).Height / 2f);
            _form.Art.Fill(spriteBatch, new Rectangle(left, middle, ruleRight - left, 2), Palette.Trim * (0.4f * alpha));
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        _form.DrawWords(spriteBatch, Heading, _lockDifficulty ? LockedNote : null, Palette.Heading, Hints, alpha);
        foreach ((string name, Vector2 at, _) in _heads)
            Text.Draw(spriteBatch, _detailFont, name, at.X, at.Y, Palette.Trim * alpha, Palette.FormShadow * alpha);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>Makes one row: its name on the left, its value filled in by Relabel.</summary>
    private static MenuEntry Row(string name)
    {
        var row = new MenuEntry(name, Palette.Torch, RowSize);
        row.Plate.Value = string.Empty;
        row.Plate.NameRoom = NameRoom;
        return row;
    }

    /// <summary>Changes a volume by one step and updates its label.</summary>
    /// <param name="set">Writes the new value back to the settings.</param>
    /// <param name="value">The current value.</param>
    /// <param name="step">-1 or 1.</param>
    private void ChangeVolume(Action<float> set, float value, int step)
    {
        // Rounded to the step so it always lands on a clean number (no 69.999%).
        float next = MathF.Round((value + step * VolumeStep) / VolumeStep) * VolumeStep;
        set(Math.Clamp(next, 0f, 1f));
        Relabel();
    }

    /// <summary>Cycles the text speed, wrapping at either end.</summary>
    /// <param name="step">-1 or 1.</param>
    private void ChangeTextSpeed(int step)
    {
        TextSpeed[] speeds = Enum.GetValues<TextSpeed>();
        int next = (Array.IndexOf(speeds, Audio.Settings.Typing) + step + speeds.Length) % speeds.Length;
        Audio.Settings.TextSpeed = speeds[next].ToString();
        Relabel();
    }

    /// <summary>Cycles the difficulty, wrapping at either end. Does nothing during a fight.</summary>
    /// <param name="step">-1 or 1.</param>
    private void ChangeDifficulty(int step)
    {
        if (_lockDifficulty) return;

        Difficulty[] modes = Enum.GetValues<Difficulty>();
        int next = (Array.IndexOf(modes, Audio.Settings.Mode) + step + modes.Length) % modes.Length;
        Audio.Settings.Mode = modes[next];
        Relabel();
    }

    /// <summary>Turns tutorial tips on or off. A showing tip closes once you're back on the map.</summary>
    private void ToggleTips()
    {
        Audio.Settings.TutorialTips = !Audio.Settings.TutorialTips;
        Relabel();
    }

    /// <summary>Cycles combat screen shake (full, reduced, off), wrapping at either end.</summary>
    /// <param name="step">-1 or 1.</param>
    private void ChangeShake(int step)
    {
        ShakeStrength[] strengths = Enum.GetValues<ShakeStrength>();
        int next = (Array.IndexOf(strengths, Audio.Settings.Shake) + step + strengths.Length) % strengths.Length;
        Audio.Settings.Shake = strengths[next];
        Relabel();
    }

    /// <summary>Turns the white hit flash on or off.</summary>
    private void ToggleFlashes()
    {
        Audio.Settings.HitFlashes = !Audio.Settings.HitFlashes;
        Relabel();
    }

    /// <summary>Turns combat damage numbers on or off.</summary>
    private void ToggleNumbers()
    {
        Audio.Settings.DamageNumbers = !Audio.Settings.DamageNumbers;
        Relabel();
    }

    /// <summary>Switches between full screen and windowed, immediately.</summary>
    private void ToggleFullScreen()
    {
        ScreenCanvas canvas = ScreenManager.Game.Services.GetService<ScreenCanvas>();
        canvas.SetFullScreen(!canvas.FullScreen);
        Audio.Settings.FullScreen = canvas.FullScreen;
        Relabel();
    }

    /// <summary>Switches the world between pixel art and painted sprites, immediately.</summary>
    private void ToggleLook()
    {
        Audio.Settings.Look = Audio.Settings.Look == ArtLook.Pixel ? ArtLook.Painted : ArtLook.Pixel;
        ArtSettings.Apply(Audio.Settings.Look);
        Relabel();
    }

    /// <summary>Updates every row's value.</summary>
    private void Relabel()
    {
        Settings settings = Audio.Settings;
        _master.Plate.Value = Percent(settings.MasterVolume);
        _music.Plate.Value = Percent(settings.MusicVolume);
        _effects.Plate.Value = Percent(settings.SfxVolume);
        _textSpeed.Plate.Value = settings.Typing.ToString().ToUpperInvariant();
        _difficulty.Plate.Value = settings.Mode.ToString().ToUpperInvariant();
        _tips.Plate.Value = settings.TutorialTips ? "ON" : "OFF";
        _shake.Plate.Value = settings.Shake.ToString().ToUpperInvariant();
        _flashes.Plate.Value = settings.HitFlashes ? "ON" : "OFF";
        _numbers.Plate.Value = settings.DamageNumbers ? "ON" : "OFF";
        _display.Plate.Value = settings.FullScreen ? "FULL SCREEN" : "WINDOW";
        _look.Plate.Value = settings.Look == ArtLook.Pixel ? "PIXEL ART" : "PAINTED";
    }

    /// <summary>A volume as a whole percent.</summary>
    private static string Percent(float value) =>
        ((int)MathF.Round(value * 100f)).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>Saves the settings and closes the form.</summary>
    private void Close()
    {
        SettingsStore.Save(Audio.Settings);
        ExitScreen();
    }

    /// <summary>Sizes the panel round the two columns and BACK, and places every section's heading and rows.</summary>
    private void LayOut()
    {
        int[] heights = new int[2];
        foreach ((_, MenuEntry[] rows, int column) in _sections)
            heights[column] += (heights[column] > 0 ? Ui.Section : 0) + SectionHead + rows.Length * (RowSize.Y + Ui.Tight) - Ui.Tight;

        int columns = Math.Max(heights[0], heights[1]);
        _form.Fit(Ui.WideWidth, columns + Ui.Section + _back.Plate.Size.Y, note: _lockDifficulty);

        Rectangle body = _form.Body;
        int left = body.Center.X - RowSize.X - ColumnGap / 2;
        float[] y = { body.Top, body.Top };
        _heads.Clear();
        foreach ((string name, MenuEntry[] rows, int column) in _sections)
        {
            int x = left + column * (RowSize.X + ColumnGap);
            if (y[column] > body.Top) y[column] += Ui.Section;
            _heads.Add((name, new Vector2(x + Ui.Hair, y[column] - Text.Caps(_detailFont).Top + Ui.Hair), x + RowSize.X));
            y[column] += SectionHead;
            foreach (MenuEntry row in rows)
            {
                row.Plate.Center = new Vector2(x + RowSize.X / 2f, y[column] + RowSize.Y / 2f);
                y[column] += RowSize.Y + Ui.Tight;
            }
            y[column] -= Ui.Tight;
        }

        _back.Plate.Center = new Vector2(body.Center.X, body.Bottom - _back.Plate.Size.Y / 2f);
    }
}
