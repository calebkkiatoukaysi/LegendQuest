// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0,
// as presented in the CIS 580 textbook (Game Architecture > Game Screens).
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using System;
using Microsoft.Xna.Framework;
using LegendQuest.Components;

namespace LegendQuest.StateManagement;

/// <summary>
/// A screen is one layer of the game with its own update and draw. Screens stack on top of each other.
/// </summary>
public abstract class GameScreen
{
    /// <summary>Whether this screen is a popup.</summary>
    /// <remarks>A popup doesn't make the screen under it transition off, so that one stays drawn. That's how the pause menu sits over the map.</remarks>
    public bool IsPopup { get; protected set; }

    /// <summary>How long the screen takes to transition on.</summary>
    protected TimeSpan TransitionOnTime { get; set; } = TimeSpan.Zero;

    /// <summary>How long the screen takes to transition off.</summary>
    protected TimeSpan TransitionOffTime { get; set; } = TimeSpan.Zero;

    /// <summary>Where the screen is in its transition. 0 is fully on and 1 is fully off.</summary>
    protected float TransitionPosition { get; set; } = 1;

    /// <summary>The alpha for the transition, eased so a screen comes up fast and settles. 1 when fully on, 0 when fully off.</summary>
    public float TransitionAlpha => Ui.EaseOut(1f - TransitionPosition);

    /// <summary>Whether the screen's contents rise into place as it fades in, and sink as it fades out. Popups set it.</summary>
    protected bool Rises { get; set; }

    /// <summary>The transform for the screen's batches while it transitions: moved down by what's left of the rise, in whole pixels so pixel art stays sharp.</summary>
    protected Matrix Rise => Matrix.CreateTranslation(0f, Rises ? MathF.Round((1f - TransitionAlpha) * Ui.Rise) : 0f, 0f);

    /// <summary>The current state of the screen.</summary>
    public ScreenState ScreenState { get; set; } = ScreenState.TransitionOn;

    /// <summary>Whether the screen is leaving for good, not just covered.</summary>
    /// <remarks>If set, the screen removes itself from the manager once it finishes transitioning off.</remarks>
    public bool IsExiting { get; protected internal set; }

    /// <summary>Whether this screen is taking input right now.</summary>
    public bool IsActive => !_otherScreenHasFocus && (
        ScreenState == ScreenState.TransitionOn ||
        ScreenState == ScreenState.Active);

    private bool _otherScreenHasFocus;

    /// <summary>The ScreenManager in charge of this screen.</summary>
    public ScreenManager ScreenManager { get; internal set; }

    /// <summary>Called when the screen gets added to the manager. Load content here.</summary>
    public virtual void Activate() { }

    /// <summary>Called when the screen gets removed from the manager.</summary>
    public virtual void Deactivate() { }

    /// <summary>Unloads content for the screen. Called when it gets removed from the manager.</summary>
    public virtual void Unload() { }

    /// <summary>Runs the transition. This gets called every frame, even when the screen is covered or hidden.</summary>
    /// <param name="gameTime">The game time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above this one is taking input.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top of this one.</param>
    public virtual void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        _otherScreenHasFocus = otherScreenHasFocus;

        if (IsExiting)
        {
            // Leaving for good, so transition off and then remove it from the stack.
            ScreenState = ScreenState.TransitionOff;

            if (!UpdateTransitionPosition(gameTime, TransitionOffTime, 1))
                ScreenManager.RemoveScreen(this);
        }
        else if (coveredByOtherScreen)
        {
            // Something is on top of it, so transition off until it's hidden.
            ScreenState = UpdateTransitionPosition(gameTime, TransitionOffTime, 1)
                ? ScreenState.TransitionOff
                : ScreenState.Hidden;
        }
        else
        {
            // Otherwise transition on and become active.
            ScreenState = UpdateTransitionPosition(gameTime, TransitionOnTime, -1)
                ? ScreenState.TransitionOn
                : ScreenState.Active;
        }
    }

    /// <summary>Moves TransitionPosition along by the elapsed time.</summary>
    /// <remarks>
    /// The textbook version checks >= 0 here when transitioning off, which is always true, so my fade
    /// outs ended on the first frame. Changed it to >= 1 (same fix as in The Black Box).
    /// </remarks>
    /// <param name="gameTime">The game time.</param>
    /// <param name="time">How long the whole transition takes.</param>
    /// <param name="direction">-1 to transition on, 1 to transition off.</param>
    /// <returns>True while still transitioning, false once done.</returns>
    private bool UpdateTransitionPosition(GameTime gameTime, TimeSpan time, int direction)
    {
        float transitionDelta = time == TimeSpan.Zero
            ? 1
            : (float)(gameTime.ElapsedGameTime.TotalMilliseconds / time.TotalMilliseconds);

        TransitionPosition += transitionDelta * direction;

        if (direction < 0 && TransitionPosition <= 0 || direction > 0 && TransitionPosition >= 1)
        {
            TransitionPosition = MathHelper.Clamp(TransitionPosition, 0, 1);
            return false;
        }

        return true;
    }

    /// <summary>Handles input. Only gets called on the screen that has focus.</summary>
    /// <param name="gameTime">The game time.</param>
    /// <param name="input">The keyboard, mouse and gamepads, this frame and last.</param>
    public virtual void HandleInput(GameTime gameTime, InputState input) { }

    /// <summary>Draws the screen. Gets called for every screen that isn't hidden.</summary>
    /// <param name="gameTime">The game time.</param>
    public virtual void Draw(GameTime gameTime) { }

    /// <summary>Tells the screen to exit after it transitions off.</summary>
    public void ExitScreen()
    {
        if (TransitionOffTime == TimeSpan.Zero)
            ScreenManager.RemoveScreen(this);
        else
            IsExiting = true;
    }
}
