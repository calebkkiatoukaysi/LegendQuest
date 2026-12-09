using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The pause menu (Escape while playing): RESUME, INVENTORY, JOURNAL, OPTIONS, HOW TO PLAY, or QUIT
/// TO TITLE. It's a popup so the paused screen still draws underneath.
/// </summary>
/// <remarks>
/// The screen underneath pauses itself while this has focus (the IsActive check in its Update), same
/// as The Black Box. SAVE and LOAD go here once there's a game to save. It's laid out by FormLayout,
/// like every form.
/// </remarks>
public class PauseMenuScreen : MenuScreen
{
    private const string Heading = "PAUSED";
    private const string Note = "THE ROAD WILL WAIT.";
    private const string ResumeLabel = "RESUME";
    private const string InventoryLabel = "INVENTORY";
    private const string JournalLabel = "JOURNAL";
    private const string OptionsLabel = "OPTIONS";
    private const string HelpLabel = "HOW TO PLAY";
    private const string TitleLabel = "QUIT TO TITLE";

    private static readonly KeyHint[] Hints = { KeyHint.Move, KeyHint.Choose, new("RESUME", "ESC") };

    private readonly FormLayout _form = new();

    /// <summary>The line under the heading: the usual one, or why something is missing (no saving mid-fight).</summary>
    private readonly string _note;

    /// <summary>Builds the menu.</summary>
    /// <param name="inventory">What INVENTORY does after the menu closes, or null to leave it out.</param>
    /// <param name="note">The line under the heading, or null for the usual one. Fights use it to explain there's no saving.</param>
    /// <param name="lockDifficulty">Whether a fight is on, so OPTIONS locks the difficulty.</param>
    /// <param name="journal">What JOURNAL does after the menu closes, or null to leave it out.</param>
    public PauseMenuScreen(Action inventory = null, string note = null, bool lockDifficulty = false, Action journal = null)
    {
        _note = note ?? Note;
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        // Torchlight color continues the game, ember color leaves.
        var resume = new MenuEntry(ResumeLabel, Palette.Torch);
        var options = new MenuEntry(OptionsLabel, Palette.Bone);
        var help = new MenuEntry(HelpLabel, Palette.Bone);
        var title = new MenuEntry(TitleLabel, Palette.Ember);

        resume.Selected += ExitScreen;
        options.Selected += () => ScreenManager.AddScreen(new OptionsScreen(lockDifficulty));
        help.Selected += () => ScreenManager.AddScreen(new HelpScreen());
        title.Selected += QuitToTitle;

        MenuEntries.Add(resume);
        if (inventory is not null)
        {
            var bag = new MenuEntry(InventoryLabel, Palette.Bone);
            bag.Selected += () =>
            {
                ExitScreen();
                inventory();
            };
            MenuEntries.Add(bag);
        }
        if (journal is not null)
        {
            var book = new MenuEntry(JournalLabel, Palette.Bone);
            book.Selected += () =>
            {
                ExitScreen();
                journal();
            };
            MenuEntries.Add(book);
        }
        MenuEntries.Add(options);
        MenuEntries.Add(help);
        MenuEntries.Add(title);
    }

    /// <summary>Loads the form, lays its buttons out in a column and plays the pause sound.</summary>
    public override void Activate()
    {
        base.Activate();

        _form.LoadContent(Content, ScreenManager.GraphicsDevice);
        var plates = new List<ButtonSprite>();
        foreach (MenuEntry entry in MenuEntries) plates.Add(entry.Plate);
        _form.FitColumn(Ui.NarrowWidth, plates);
        Audio.Play(Sfx.Pause);
    }

    /// <summary>Escape again works like RESUME.</summary>
    protected override void OnCancel()
    {
        Audio.Play(Sfx.MenuBack);
        ExitScreen();
    }

    /// <summary>Draws the veil, the panel, its text and hints, then the entries.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _form.DrawPanel(spriteBatch, Hints, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        _form.DrawWords(spriteBatch, Heading, _note, Palette.Heading, Hints, alpha);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>For the proof run, which can't press keys: QUIT TO TITLE.</summary>
    internal void ProofQuitToTitle() => QuitToTitle();

    /// <summary>Goes back to the title through the loading screen, so everything under this fades out first.</summary>
    private void QuitToTitle() =>
        LoadingScreen.Load(ScreenManager, null, new TitleBackgroundScreen(), new TitleScreen());
}
