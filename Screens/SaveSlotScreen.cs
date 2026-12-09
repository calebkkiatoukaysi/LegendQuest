using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The save slots as a popup. Whoever opens it decides what to do with the picked slot.
/// </summary>
/// <remarks>
/// Same as The Black Box's, except it doesn't move the game anywhere itself. It just reports the
/// picked slot, so the title can use it for new games and loading, and the pause menu can later use
/// it for saving.
/// </remarks>
public class SaveSlotScreen : GameScreen
{
    private readonly SaveSlotMenu _menu;

    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _left = new(new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft }, new[] { Keys.Left, Keys.A }, true);
    private readonly InputAction _right = new(new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight }, new[] { Keys.Right, Keys.D }, true);
    private readonly InputAction _select = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space }, true);
    private readonly InputAction _cancel = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.Escape }, true);

    private ContentManager _content;
    private AudioManager _audio;

    /// <summary>Raised once a slot is picked and the form starts fading, with the slot's game.</summary>
    public event Action<int, SaveData> SlotChosen;

    /// <summary>Raised when the form is closed without picking anything.</summary>
    public event Action Closed;

    /// <summary>Sets up the slot picked and closed handlers.</summary>
    /// <param name="purpose">Starting a new game or loading one.</param>
    public SaveSlotScreen(SlotPurpose purpose)
    {
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        _menu = new SaveSlotMenu(purpose);
        _menu.SlotChosen += (slot, game) =>
        {
            _audio.Play(Sfx.MenuConfirm);
            ExitScreen();
            SlotChosen?.Invoke(slot, game);
        };
        _menu.Closed += () =>
        {
            _audio.Play(Sfx.MenuBack);
            ExitScreen();
            Closed?.Invoke();
        };
    }

    /// <summary>Loads the form and fills it with what's on disk right now.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();

        _menu.LoadContent(_content, ScreenManager.GraphicsDevice);
        _menu.Open();
    }

    /// <summary>Unloads the form.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Keyboard navigation, mouse hover, Escape to close, and updating the plates.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (!_menu.IsOpen) return;

        bool moved =
            input.MouseMoved && _menu.FollowMouse(input.MousePosition) ||
            _up.Occurred(input) && _menu.Navigate(-1, 0) ||
            _down.Occurred(input) && _menu.Navigate(1, 0) ||
            _left.Occurred(input) && _menu.Navigate(0, -1) ||
            _right.Occurred(input) && _menu.Navigate(0, 1);

        if (moved) _audio.Play(Sfx.MenuMove);

        if (_select.Occurred(input)) _menu.Press();
        else if (_cancel.Occurred(input)) _menu.Close();

        _menu.Update(gameTime, input);
    }

    /// <summary>Draws the form, faded and risen with the transition: plates point-sampled, then words smooth.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        _menu.Opacity = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _menu.DrawPlates(gameTime, spriteBatch);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        _menu.DrawWords(spriteBatch);
        spriteBatch.End();
    }

    /// <summary>For the proof run, which can't press keys: presses a slot's ERASE.</summary>
    /// <param name="slot">The slot.</param>
    internal void ProofErase(int slot) => _menu.ProofErase(slot);
}
