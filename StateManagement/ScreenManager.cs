// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0,
// as presented in the CIS 580 textbook (Game Architecture > Game Screens).
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.StateManagement;

/// <summary>
/// Holds the stack of screens, updates and draws them, and sends input to the top one.
/// </summary>
public class ScreenManager : DrawableGameComponent
{
    private readonly List<GameScreen> _screens = new();
    private readonly List<GameScreen> _tmpScreensList = new();

    private bool _isInitialized;

    /// <summary>A SpriteBatch shared by every screen.</summary>
    public SpriteBatch SpriteBatch { get; private set; }

    /// <summary>One white pixel, stretched for fades and veils.</summary>
    public Texture2D BlankTexture { get; private set; }

    /// <summary>Keyboard, mouse and gamepads, read once a frame and passed to the top screen.</summary>
    public InputState Input { get; } = new();

    /// <summary>Whether the top screen still gets input when the window isn't focused.</summary>
    /// <remarks>Off in normal play. The proof run turns it on since it plays itself, usually behind other windows.</remarks>
    public bool IgnoreWindowFocus { get; set; }

    /// <summary>Constructs a new ScreenManager.</summary>
    /// <param name="game">The game this ScreenManager belongs to.</param>
    public ScreenManager(Game game) : base(game) { }

    /// <summary>Initializes the ScreenManager.</summary>
    public override void Initialize()
    {
        base.Initialize();
        _isInitialized = true;
    }

    /// <summary>Loads the shared batch and pixel, then loads any screens already added.</summary>
    protected override void LoadContent()
    {
        SpriteBatch = new SpriteBatch(GraphicsDevice);

        BlankTexture = new Texture2D(GraphicsDevice, 1, 1);
        BlankTexture.SetData(new[] { Color.White });

        foreach (GameScreen screen in _screens)
            screen.Activate();
    }

    /// <summary>Unloads every screen's content.</summary>
    protected override void UnloadContent()
    {
        foreach (GameScreen screen in _screens)
            screen.Unload();
    }

    /// <summary>Updates every screen and lets the top active one handle input.</summary>
    /// <param name="gameTime">The game time.</param>
    public override void Update(GameTime gameTime)
    {
        Input.Update();

        // Copy the list first, since a screen can add or remove screens while it updates.
        _tmpScreensList.Clear();
        _tmpScreensList.AddRange(_screens);

        bool otherScreenHasFocus = !Game.IsActive && !IgnoreWindowFocus;
        bool coveredByOtherScreen = false;

        while (_tmpScreensList.Count > 0)
        {
            GameScreen screen = _tmpScreensList[^1];
            _tmpScreensList.RemoveAt(_tmpScreensList.Count - 1);

            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            screen.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
            LegendQuestGame.NoteSince(screen.GetType().Name + " update", started);

            if (screen.ScreenState == ScreenState.TransitionOn || screen.ScreenState == ScreenState.Active)
            {
                // The first active screen gets the input.
                if (!otherScreenHasFocus)
                {
                    long handling = System.Diagnostics.Stopwatch.GetTimestamp();
                    screen.HandleInput(gameTime, Input);
                    LegendQuestGame.NoteSince(screen.GetType().Name + " input", handling);
                    otherScreenHasFocus = true;
                }

                // An active non-popup covers everything under it.
                if (!screen.IsPopup) coveredByOtherScreen = true;
            }
        }
    }

    /// <summary>Draws every screen that isn't hidden, bottom of the stack first.</summary>
    /// <param name="gameTime">The game time.</param>
    public override void Draw(GameTime gameTime)
    {
        foreach (GameScreen screen in _screens)
        {
            if (screen.ScreenState == ScreenState.Hidden) continue;

            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            screen.Draw(gameTime);
            LegendQuestGame.NoteSince(screen.GetType().Name + " draw", started);
        }
    }

    /// <summary>Adds a screen to the top of the stack.</summary>
    /// <param name="screen">The screen to add.</param>
    public void AddScreen(GameScreen screen)
    {
        screen.ScreenManager = this;
        screen.IsExiting = false;

        // If the graphics device is ready, the screen can load right away.
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_isInitialized) screen.Activate();
        LegendQuestGame.NoteSince(screen.GetType().Name + " opened", started);

        _screens.Add(screen);
    }

    /// <summary>Removes a screen from the stack right away. Screens usually call ExitScreen instead so they fade out first.</summary>
    /// <param name="screen">The screen to remove.</param>
    public void RemoveScreen(GameScreen screen)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_isInitialized)
        {
            screen.Deactivate();
            screen.Unload();
        }
        LegendQuestGame.NoteSince(screen.GetType().Name + " closed", started);

        _screens.Remove(screen);
        _tmpScreensList.Remove(screen);
    }

    /// <summary>Every screen on the stack, bottom first.</summary>
    /// <returns>A copy, so it's safe to exit screens while looping over it.</returns>
    public GameScreen[] GetScreens() => _screens.ToArray();

    /// <summary>Draws plum over the whole screen. Used for fades between rooms, fights and the title, so nothing fades to black.</summary>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    public void FadeBackBufferToPlum(float alpha)
    {
        if (alpha <= 0f) return;

        SpriteBatch.Begin();
        SpriteBatch.Draw(BlankTexture, GraphicsDevice.Viewport.Bounds, Palette.Fade * alpha);
        SpriteBatch.End();
    }
}
