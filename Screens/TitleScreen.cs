using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The title screen, with NEW GAME, CONTINUE, LOAD, OPTIONS and EXIT along the bottom. This is the sample's MainMenuScreen.
/// </summary>
/// <remarks>
/// CONTINUE loads the most recently written slot, and is disabled if there isn't one. Escape on the
/// title closes the game, same as The Black Box.
/// </remarks>
public class TitleScreen : MenuScreen
{
    private const string Title = "Legend Quest";
    private const string NewGameLabel = "NEW GAME";
    private const string ContinueLabel = "CONTINUE";
    private const string LoadLabel = "LOAD";
    private const string OptionsLabel = "OPTIONS";
    private const string ExitLabel = "EXIT";

    private const float TitleY = 48f;

    /// <summary>Y position of the button row (on the terrace, in front of the balustrade) and the gap between buttons.</summary>
    private const float ButtonRowY = 782f;
    private const float ButtonGap = Ui.Section;

    // Title text is the warm gold of the terrace lamps, with a tight plum shadow and its own soft
    // violet backing so the spire and clouds don't swallow it. The serif is thin, so a wider shadow
    // ghosts around the strokes.
    private static readonly Color TitleColor = new(255, 238, 196);
    private static readonly Color TitleBacking = Palette.Veil * 0.55f;
    private static readonly Vector2 TitleSpread = new(80f, 4f);

    /// <summary>The soft violet backing behind the hint bar so it reads on the pale terrace, and how far it extends past the bar.</summary>
    private static readonly Color HintBacking = Palette.Veil * 0.85f;
    private static readonly Vector2 HintSpread = new(34f, 8f);

    private static readonly KeyHint[] Hints = { new("MOVE", KeyCaps.Left, KeyCaps.Right), KeyHint.Choose, new("QUIT", "ESC") };

    private readonly MenuEntry _continue;
    private readonly HintBar _hintBar = new() { Words = Palette.Bone };

    private SpriteFont _titleFont;
    private Texture2D _glow;

    /// <summary>How much of the title, buttons and hint bar shows, 0 to 1. They fade out while a form is open over the title, so nothing peeks out round its edges.</summary>
    private float _shown = 1f;

    /// <summary>Builds the five entries.</summary>
    public TitleScreen()
    {
        TransitionOnTime = Ui.Slow;
        TransitionOffTime = Ui.Slow;

        // Torchlight color goes into the game, ember leaves it, and bone is for the ones that don't commit you to anything.
        var newGame = new MenuEntry(NewGameLabel, Palette.Torch);
        _continue = new MenuEntry(ContinueLabel, Palette.Torch);
        var load = new MenuEntry(LoadLabel, Palette.Bone);
        var options = new MenuEntry(OptionsLabel, Palette.Bone);
        var exit = new MenuEntry(ExitLabel, Palette.Ember);

        newGame.Selected += () => OpenSlots(SlotPurpose.NewGame);
        _continue.Selected += Continue;
        load.Selected += () => OpenSlots(SlotPurpose.Load);
        options.Selected += () => ScreenManager.AddScreen(new OptionsScreen());
        exit.Selected += () => ScreenManager.Game.Exit();

        MenuEntries.Add(newGame);
        MenuEntries.Add(_continue);
        MenuEntries.Add(load);
        MenuEntries.Add(options);
        MenuEntries.Add(exit);
    }

    /// <summary>Loads fonts and entries, centers the row, and enables CONTINUE if there's a save.</summary>
    public override void Activate()
    {
        base.Activate();

        _titleFont = Content.Load<SpriteFont>("spectral-title");
        _glow = Content.Load<Texture2D>("glow");
        _hintBar.LoadContent(Content);

        LayOutRow(new Vector2(LegendQuestGame.ScreenWidth / 2f, ButtonRowY), ButtonGap);
        RefreshContinue();

        // If there's a game to continue, that's the most likely choice.
        if (_continue.Plate.Enabled) SelectedEntry = MenuEntries.IndexOf(_continue);
    }

    /// <summary>Escape on the title closes the game.</summary>
    protected override void OnCancel() => ScreenManager.Game.Exit();

    /// <summary>Runs the transition, and fades the title, buttons and hint bar out while something else has the keys.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        float step = (float)(gameTime.ElapsedGameTime.TotalSeconds / Ui.Quick.TotalSeconds);
        _shown = MathHelper.Clamp(_shown + (IsActive ? step : -step), 0f, 1f);
        EntryFade = _shown;
    }

    /// <summary>Draws the title over the sky, the hint bar along the bottom of the terrace, then the button row.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha * _shown;
        var hintsAt = new Vector2(LegendQuestGame.ScreenWidth / 2f, LegendQuestGame.ScreenHeight - Ui.Margin - HintBar.Height);

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        Vector2 title = _titleFont.MeasureString(Title);
        var titleArea = new Rectangle((int)((LegendQuestGame.ScreenWidth - title.X) / 2f), (int)(TitleY + TitleSpread.Y),
            (int)title.X, (int)(title.Y - TitleSpread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, titleArea, (int)TitleSpread.X, TitleBacking * alpha);
        Text.DrawCentered(spriteBatch, _titleFont, Title, TitleY, TitleColor * alpha, Palette.Plum * alpha);
        float hints = _hintBar.Measure(Hints);
        var backing = new Rectangle((int)(hintsAt.X - hints / 2f), (int)(hintsAt.Y - HintSpread.Y), (int)hints, (int)(HintBar.Height + HintSpread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, backing, (int)HintSpread.X, HintBacking * alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _hintBar.DrawCaps(spriteBatch, Hints, hintsAt, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _hintBar.DrawWords(spriteBatch, Hints, hintsAt, alpha);
        spriteBatch.End();

        base.Draw(gameTime);
    }

    /// <summary>Opens the save slots over the title.</summary>
    /// <remarks>A slot picked for a new game comes back empty; the creation screen fills it.</remarks>
    /// <param name="purpose">New game or load.</param>
    private void OpenSlots(SlotPurpose purpose)
    {
        var slots = new SaveSlotScreen(purpose);
        slots.SlotChosen += (slot, game) =>
        {
            if (game is null) CharacterCreationScreen.Begin(ScreenManager, slot);
            else Begin(game);
        };

        // Something may have been erased while it was open.
        slots.Closed += RefreshContinue;

        ScreenManager.AddScreen(slots);
    }

    /// <summary>CONTINUE: loads the most recently written slot.</summary>
    /// <remarks>Read again here instead of cached, in case the file changed since the title opened. If it's gone, CONTINUE just gets disabled.</remarks>
    private void Continue()
    {
        SaveSlot latest = SaveSystem.Latest();
        if (latest is null)
        {
            RefreshContinue();
            return;
        }

        Begin(latest.Data);
    }

    /// <summary>Goes to the game's map, with its name shown on the plum in between.</summary>
    /// <param name="game">The new or loaded game.</param>
    private void Begin(SaveData game) =>
        LoadingScreen.Load(ScreenManager, ZoneCatalog.Get(game.ZoneId).Name.ToUpperInvariant(), new ExploreScreen(game));

    /// <summary>Enables CONTINUE if any slot has a game, disables it if none do.</summary>
    private void RefreshContinue() => _continue.Plate.Enabled = SaveSystem.Latest() is not null;
}
