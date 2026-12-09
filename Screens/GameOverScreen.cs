using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Game over, after the party falls in a fight they weren't meant to lose. Shows the difficulty's options
/// (RETRY THE FIGHT, RETRY ON STORY, WIN THIS FIGHT) and QUIT TO TITLE over the room.
/// </summary>
/// <remarks>
/// A popup, so the fight stays drawn behind the full veil. Uses the pause menu's form (FormLayout), with the game over
/// sting outside fights (in a fight the defeat jingle already played). RETRY THE FIGHT loads the most
/// recently written slot, which is the autosave from just before the fight unless you've saved since;
/// a save made at a fight's start restarts that fight fresh with the same allies. It's disabled if no
/// slot has a game. RETRY ON STORY does the same with the fight marked for Story (RetryState). WIN
/// THIS FIGHT, offered on Story after two losses, gives the fight to the party and goes back for the
/// win. With no options (outside a fight) it's LOAD LAST SAVE. Escape does nothing, since there's no
/// going back to a lost fight.
/// </remarks>
public class GameOverScreen : MenuScreen
{
    private const string Heading = "THE LIGHT GOES OUT";
    private const string Note = "THE PARTY HAS FALLEN. THE STORY ISN'T OVER YET.";
    private const string LoadLabel = "LOAD LAST SAVE";
    private const string RetryLabel = "RETRY THE FIGHT";
    private const string StoryLabel = "RETRY ON STORY";
    private const string WinLabel = "WIN THIS FIGHT";
    private const string TitleLabel = "QUIT TO TITLE";

    private static readonly KeyHint[] Hints = { KeyHint.Move, KeyHint.Choose };

    private readonly FormLayout _form = new();
    private readonly MenuEntry _load;
    private readonly MenuEntry _story;

    /// <summary>The lost fight's encounter id, or null outside a fight.</summary>
    private readonly string _fight;

    /// <summary>The lost fight, for the proof run.</summary>
    internal string ProofFight => _fight;

    /// <summary>Builds the menu.</summary>
    /// <param name="fight">The lost fight's encounter id, or null.</param>
    /// <param name="options">The difficulty's options (RetryState.Options); None for just LOAD LAST SAVE.</param>
    /// <param name="win">What WIN THIS FIGHT does once the screen closes (gives the fight to the party), or null.</param>
    public GameOverScreen(string fight = null, LossOptions options = LossOptions.None, Action win = null)
    {
        _fight = fight;
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Slow;
        TransitionOffTime = Ui.Slow;

        _load = new MenuEntry(options.HasFlag(LossOptions.Retry) ? RetryLabel : LoadLabel, Palette.Torch);
        _load.Selected += LoadLastSave;
        MenuEntries.Add(_load);

        if (options.HasFlag(LossOptions.RetryOnStory))
        {
            _story = new MenuEntry(StoryLabel, Palette.Torch);
            _story.Selected += RetryOnStory;
            MenuEntries.Add(_story);
        }

        if (options.HasFlag(LossOptions.WinAfterTwoLosses) && win is not null)
        {
            var winning = new MenuEntry(WinLabel, Palette.Gold);
            winning.Selected += () =>
            {
                ExitScreen();
                win();
            };
            MenuEntries.Add(winning);
        }

        var title = new MenuEntry(TitleLabel, Palette.Ember);
        title.Selected += QuitToTitle;
        MenuEntries.Add(title);
    }

    /// <summary>Loads the form, lays it out, disables LOAD LAST SAVE if there's nothing to load, and plays the sting unless it's a fight (the defeat jingle already played).</summary>
    public override void Activate()
    {
        base.Activate();

        _form.LoadContent(Content, ScreenManager.GraphicsDevice);
        _load.Plate.Enabled = SaveSystem.Latest() is not null;
        if (_story is not null) _story.Plate.Enabled = _load.Plate.Enabled;
        if (!_load.Plate.Enabled) SelectedEntry = MenuEntries.Count - 1;

        var plates = new List<ButtonSprite>();
        foreach (MenuEntry entry in MenuEntries) plates.Add(entry.Plate);
        _form.FitColumn(Ui.NarrowWidth, plates);
        if (_fight is null) Audio.Play(Sfx.GameOver);
    }

    /// <summary>Escape does nothing here: there's nothing to go back to.</summary>
    protected override void OnCancel() { }

    /// <summary>Draws the veil, the panel, its text and hints, then the entries.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _form.DrawPanel(spriteBatch, Hints, alpha, Ui.FullVeil);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        _form.DrawWords(spriteBatch, Heading, Note, Palette.Ember, Hints, alpha);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>For the proof run, which can't press keys: RETRY THE FIGHT (or LOAD LAST SAVE).</summary>
    internal void ProofLoadLastSave() => LoadLastSave();

    /// <summary>For the proof run: RETRY ON STORY if offered, otherwise RETRY THE FIGHT.</summary>
    /// <returns>True if it retried on Story.</returns>
    internal bool ProofRetryOnStory()
    {
        if (_story is null)
        {
            LoadLastSave();
            return false;
        }
        RetryOnStory();
        return true;
    }

    /// <summary>Loads the most recently written slot onto its map. If it's gone since the screen opened, LOAD LAST SAVE just gets disabled.</summary>
    private void LoadLastSave()
    {
        SaveSlot latest = SaveSystem.Latest();
        if (latest is null)
        {
            _load.Plate.Enabled = false;
            return;
        }

        SaveData game = latest.Data;
        LoadingScreen.Load(ScreenManager, ZoneCatalog.Get(game.ZoneId).Name.ToUpperInvariant(), new ExploreScreen(game));
    }

    /// <summary>Marks the fight for Story, then loads the save from before it.</summary>
    private void RetryOnStory()
    {
        if (SaveSystem.Latest() is null) return;
        RetryState.PlayOnStory(_fight);
        LoadLastSave();
    }

    /// <summary>Goes back to the title through the loading screen, so everything under this fades out first.</summary>
    private void QuitToTitle() =>
        LoadingScreen.Load(ScreenManager, null, new TitleBackgroundScreen(), new TitleScreen());
}
