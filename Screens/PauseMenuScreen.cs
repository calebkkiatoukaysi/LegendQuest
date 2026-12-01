using System;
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
/// as The Black Box. SAVE and LOAD go here once there's a game to save.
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

    private const int PanelWidth = 700;
    private const float EntryGap = 16f;
    private const float HeadingGap = 26f;

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    private readonly FormPanel _panel = new();

    /// <summary>The line under the heading: the usual one, or why something is missing (no saving mid-fight).</summary>
    private readonly string _note;

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Rectangle _panelBounds;
    private float _noteY;

    /// <summary>Builds the menu.</summary>
    /// <param name="inventory">What INVENTORY does after the menu closes, or null to leave it out.</param>
    /// <param name="note">The line under the heading, or null for the usual one. Fights use it to explain there's no saving.</param>
    /// <param name="lockDifficulty">Whether a fight is on, so OPTIONS locks the difficulty.</param>
    /// <param name="journal">What JOURNAL does after the menu closes, or null to leave it out.</param>
    public PauseMenuScreen(Action inventory = null, string note = null, bool lockDifficulty = false, Action journal = null)
    {
        _note = note ?? Note;
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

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

    /// <summary>Loads the form, lays it out and plays the pause sound.</summary>
    public override void Activate()
    {
        base.Activate();

        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _font = Content.Load<SpriteFont>("spectral-ui");
        _detailFont = Content.Load<SpriteFont>("spectral-detail");

        LayOut();
        Audio.Play(Sfx.Pause);
    }

    /// <summary>Escape again works like RESUME.</summary>
    protected override void OnCancel()
    {
        Audio.Play(Sfx.MenuBack);
        ExitScreen();
    }

    /// <summary>Draws the veil, the panel and its text, then the entries.</summary>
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
        Text.Draw(spriteBatch, _detailFont, _note, _panelBounds.Center.X, _noteY,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>For the proof run, which can't press keys: QUIT TO TITLE.</summary>
    internal void ProofQuitToTitle() => QuitToTitle();

    /// <summary>Goes back to the title through the loading screen, so everything under this fades out first.</summary>
    private void QuitToTitle() =>
        LoadingScreen.Load(ScreenManager, null, new TitleBackgroundScreen(), new TitleScreen());

    /// <summary>Sizes the panel to fit everything and centers it.</summary>
    private void LayOut()
    {
        float entries = -EntryGap;
        foreach (MenuEntry entry in MenuEntries) entries += entry.Plate.Size.Y + EntryGap;

        int height = (int)MathF.Round(FormPanel.Padding + _font.LineSpacing + HeadingGap / 2f
            + _detailFont.LineSpacing + HeadingGap + entries + FormPanel.Padding);

        _panelBounds = new Rectangle(
            (LegendQuestGame.ScreenWidth - PanelWidth) / 2,
            (LegendQuestGame.ScreenHeight - height) / 2,
            PanelWidth,
            height);

        _noteY = _panelBounds.Top + FormPanel.Padding + _font.LineSpacing + HeadingGap / 2f;

        float top = _noteY + _detailFont.LineSpacing + HeadingGap;
        LayOutColumn(new Vector2(_panelBounds.Center.X, top + entries / 2f), EntryGap);
    }
}
