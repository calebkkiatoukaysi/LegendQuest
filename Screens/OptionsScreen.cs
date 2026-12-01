using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The options form: three volumes, text speed, difficulty, tutorial tips, combat display (screen
/// shake, hit flashes, damage numbers) and full screen, shown over whatever opened it. Left and right
/// change a value.
/// </summary>
/// <remarks>
/// Volume changes are heard right away since AudioManager reads the settings every frame. The file is
/// only written when the form closes, not on every press. Same as The Black Box, plus dialogue text
/// speed and difficulty (Story, Balanced, Tactician). Difficulty can't be changed mid-fight; if opened
/// from the pause menu in a fight, its row says so. The three combat settings (Story/11-combat.md §7.3)
/// apply immediately, even in a fight.
/// </remarks>
public class OptionsScreen : MenuScreen
{
    private const string Heading = "OPTIONS";
    private const string Note = "LEFT AND RIGHT TO CHANGE ONE";
    private const string MasterLabel = "MASTER";
    private const string MusicLabel = "MUSIC";
    private const string SoundLabel = "SOUND";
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

    private const int PanelWidth = 760;
    private static readonly Point EntrySize = new(560, 52);
    private const float EntryGap = 6f;
    private const float HeadingGap = 20f;

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.25);

    private readonly FormPanel _panel = new();
    private readonly MenuEntry _master;
    private readonly MenuEntry _music;
    private readonly MenuEntry _sound;
    private readonly MenuEntry _textSpeed;
    private readonly MenuEntry _difficulty;
    private readonly MenuEntry _tips;
    private readonly MenuEntry _shake;
    private readonly MenuEntry _flashes;
    private readonly MenuEntry _numbers;
    private readonly MenuEntry _display;
    private readonly MenuEntry _look;

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Rectangle _panelBounds;
    private float _noteY;

    /// <summary>Whether difficulty is locked because a fight is on.</summary>
    private readonly bool _lockDifficulty;

    /// <summary>Builds the eleven adjustable entries and BACK.</summary>
    /// <param name="lockDifficulty">Whether a fight is on, so difficulty can't change.</param>
    public OptionsScreen(bool lockDifficulty = false)
    {
        _lockDifficulty = lockDifficulty;
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        _master = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _music = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _sound = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _textSpeed = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _difficulty = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _tips = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _shake = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _flashes = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _numbers = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _display = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        _look = new MenuEntry(string.Empty, Palette.Torch, EntrySize);
        var back = new MenuEntry(BackLabel, Palette.Bone);

        _master.Adjusted += step => ChangeVolume(v => Audio.Settings.MasterVolume = v, Audio.Settings.MasterVolume, step);
        _music.Adjusted += step => ChangeVolume(v => Audio.Settings.MusicVolume = v, Audio.Settings.MusicVolume, step);
        _sound.Adjusted += step => ChangeVolume(v => Audio.Settings.SfxVolume = v, Audio.Settings.SfxVolume, step);
        _textSpeed.Adjusted += ChangeTextSpeed;
        _difficulty.Adjusted += ChangeDifficulty;
        _tips.Adjusted += _ => ToggleTips();
        _shake.Adjusted += ChangeShake;
        _flashes.Adjusted += _ => ToggleFlashes();
        _numbers.Adjusted += _ => ToggleNumbers();
        _display.Adjusted += _ => ToggleFullScreen();
        _look.Adjusted += _ => ToggleLook();
        back.Selected += Close;

        MenuEntries.Add(_master);
        MenuEntries.Add(_music);
        MenuEntries.Add(_sound);
        MenuEntries.Add(_textSpeed);
        MenuEntries.Add(_difficulty);
        MenuEntries.Add(_tips);
        MenuEntries.Add(_shake);
        MenuEntries.Add(_flashes);
        MenuEntries.Add(_numbers);
        MenuEntries.Add(_display);
        if (!Mannequins.On) MenuEntries.Add(_look);
        MenuEntries.Add(back);
    }

    /// <summary>Loads the form and centers it on screen.</summary>
    public override void Activate()
    {
        base.Activate();

        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _font = Content.Load<SpriteFont>("spectral-ui");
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

    /// <summary>Draws the veil, panel, heading and note, then the entries.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, _panelBounds, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        Text.Draw(spriteBatch, _font, Heading, _panelBounds.Center.X, _panelBounds.Top + FormPanel.Padding,
            Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        Text.Draw(spriteBatch, _detailFont, _lockDifficulty ? LockedNote : Note, _panelBounds.Center.X, _noteY,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        spriteBatch.End();

        base.Draw(gameTime);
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

    /// <summary>Updates every entry's label with its value.</summary>
    private void Relabel()
    {
        Settings settings = Audio.Settings;
        _master.Text = Row(MasterLabel, Percent(settings.MasterVolume));
        _music.Text = Row(MusicLabel, Percent(settings.MusicVolume));
        _sound.Text = Row(SoundLabel, Percent(settings.SfxVolume));
        _textSpeed.Text = Row(TextSpeedLabel, settings.Typing.ToString().ToUpperInvariant());
        string mode = settings.Mode.ToString().ToUpperInvariant();
        _difficulty.Text = _lockDifficulty ? DifficultyLabel + "   " + mode : Row(DifficultyLabel, mode);
        _tips.Text = Row(TipsLabel, settings.TutorialTips ? "ON" : "OFF");
        _shake.Text = Row(ShakeLabel, settings.Shake.ToString().ToUpperInvariant());
        _flashes.Text = Row(FlashesLabel, settings.HitFlashes ? "ON" : "OFF");
        _numbers.Text = Row(NumbersLabel, settings.DamageNumbers ? "ON" : "OFF");
        _display.Text = Row(DisplayLabel, settings.FullScreen ? "FULL SCREEN" : "WINDOW");
        _look.Text = Row(LookLabel, settings.Look == ArtLook.Pixel ? "PIXEL ART" : "PAINTED");
    }

    /// <summary>An entry label: the name, then the value between arrows.</summary>
    private static string Row(string name, string value) => name + "   <  " + value + "  >";

    /// <summary>A volume as a whole percent.</summary>
    private static string Percent(float value) =>
        ((int)MathF.Round(value * 100f)).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>Saves the settings and closes the form.</summary>
    private void Close()
    {
        SettingsStore.Save(Audio.Settings);
        ExitScreen();
    }

    /// <summary>Sizes the panel to fit the heading, entries and note, and centers it.</summary>
    private void LayOut()
    {
        float entries = -EntryGap;
        foreach (MenuEntry entry in MenuEntries) entries += entry.Plate.Size.Y + EntryGap;

        int height = (int)MathF.Round(FormPanel.Padding + _font.LineSpacing + HeadingGap
            + entries + HeadingGap + _detailFont.LineSpacing + FormPanel.Padding);

        _panelBounds = new Rectangle(
            (LegendQuestGame.ScreenWidth - PanelWidth) / 2,
            (LegendQuestGame.ScreenHeight - height) / 2,
            PanelWidth,
            height);

        float top = _panelBounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap;
        LayOutColumn(new Vector2(_panelBounds.Center.X, top + entries / 2f), EntryGap);

        _noteY = top + entries + HeadingGap;
    }
}
