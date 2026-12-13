// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;

namespace LegendQuest.StateManagement;

/// <summary>
/// A screen with a list of entries you can move through with the keyboard or a gamepad, or click.
/// </summary>
/// <remarks>
/// Up and down always move. Left and right move too since the title's entries are in a row,
/// unless the entry is adjustable, then they change it instead (that's how the volume sliders work).
/// Clicking an adjustable entry changes it too: back on its left arrow, on anywhere else. Enter
/// steps it on.
/// </remarks>
public abstract class MenuScreen : GameScreen
{
    private readonly List<MenuEntry> _menuEntries = new();
    private int _selectedEntry;

    private readonly InputAction _menuUp = new(
        new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp },
        new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _menuDown = new(
        new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown },
        new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _menuLeft = new(
        new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft },
        new[] { Keys.Left, Keys.A }, true);
    private readonly InputAction _menuRight = new(
        new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight },
        new[] { Keys.Right, Keys.D }, true);
    private readonly InputAction _menuSelect = new(
        new[] { Buttons.A, Buttons.Start },
        new[] { Keys.Enter, Keys.Space }, true);
    private readonly InputAction _menuCancel = new(
        new[] { Buttons.B, Buttons.Back },
        new[] { Keys.Escape }, true);

    /// <summary>Whether the menu had focus last frame. When focus comes back the plates reset so an old click can't land.</summary>
    private bool _wasActive;

    /// <summary>This screen's own content, unloaded with it.</summary>
    protected ContentManager Content { get; private set; }

    /// <summary>The audio manager. Taken from the game's services when the screen activates.</summary>
    protected AudioManager Audio { get; private set; }

    /// <summary>The entries, in keyboard order.</summary>
    protected IList<MenuEntry> MenuEntries => _menuEntries;

    /// <summary>The entries' plates in order, for laying them out as a column.</summary>
    protected List<Components.ButtonSprite> Plates => _menuEntries.ConvertAll(entry => entry.Plate);

    /// <summary>A fade on the entries, 0 to 1, on top of the transition. The title fades its buttons out while a form is open over it.</summary>
    protected internal float EntryFade { get; protected set; } = 1f;

    /// <summary>The entry the keyboard selection is on.</summary>
    protected int SelectedEntry
    {
        get => _selectedEntry;
        set => _selectedEntry = MathHelper.Clamp(value, 0, _menuEntries.Count - 1);
    }

    /// <summary>Creates the content manager, gets the audio and loads every entry. Lay out the menu after this.</summary>
    public override void Activate()
    {
        Content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        Audio = ScreenManager.Game.Services.GetService<AudioManager>();

        foreach (MenuEntry entry in _menuEntries)
        {
            entry.LoadContent(Content);

            // An adjustable entry steps when it's pressed: back if the mouse is on its left arrow, otherwise on.
            entry.Plate.Clicked += () =>
            {
                if (!entry.IsAdjustable) Audio?.Play(Sfx.MenuConfirm);
                else Adjust(entry, entry.Plate.ArrowAt(ScreenManager.Input.MousePosition));
            };
        }
    }

    /// <summary>Unloads this screen's content.</summary>
    public override void Unload() => Content?.Unload();

    /// <summary>Moves the selection, adjusts, selects and backs out, then updates the plates.</summary>
    /// <remarks>
    /// The plates update here instead of in Update (The Black Box did it in Update) because they need
    /// the mouse and this is where input comes in. It's only called while the menu has focus, so a menu
    /// under a popup can't be clicked.
    /// </remarks>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="input">This frame's input.</param>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_menuEntries.Count == 0) return;

        if (!_wasActive)
        {
            foreach (MenuEntry entry in _menuEntries) entry.Plate.Reset();
            _wasActive = true;
        }

        // The mouse selects whatever it's over, but only on frames it moved. Otherwise a mouse resting on a
        // plate fights the keyboard.
        if (input.MouseMoved)
        {
            for (int i = 0; i < _menuEntries.Count; i++)
            {
                if (i != _selectedEntry && _menuEntries[i].Plate.Enabled
                    && _menuEntries[i].Plate.Bounds.Contains(input.MousePosition))
                {
                    _selectedEntry = i;
                    Audio?.Play(Sfx.MenuMove);
                }
            }
        }

        MenuEntry selected = _menuEntries[_selectedEntry];

        if (_menuUp.Occurred(input)) Move(-1);
        else if (_menuDown.Occurred(input)) Move(1);
        else if (_menuLeft.Occurred(input))
        {
            if (selected.IsAdjustable) Adjust(selected, -1);
            else Move(-1);
        }
        else if (_menuRight.Occurred(input))
        {
            if (selected.IsAdjustable) Adjust(selected, 1);
            else Move(1);
        }
        else if (_menuSelect.Occurred(input))
        {
            // Goes through the plate so it presses in like it was clicked. A row just steps on.
            if (!selected.Plate.Enabled) { }
            else if (selected.IsAdjustable) Adjust(selected, 1);
            else selected.Plate.Activate();
        }
        else if (_menuCancel.Occurred(input))
        {
            OnCancel();
        }

        for (int i = 0; i < _menuEntries.Count; i++)
            _menuEntries[i].Update(i == _selectedEntry, gameTime, input);
    }

    /// <summary>Runs the transition and notices when the menu loses focus.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has the input.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        if (!IsActive) _wasActive = false;
    }

    /// <summary>Draws the entries: plates point-sampled, then labels smooth. Screens draw their own stuff first and then call this.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        foreach (MenuEntry entry in _menuEntries) entry.DrawPlate(this, gameTime, spriteBatch);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        foreach (MenuEntry entry in _menuEntries) entry.DrawLabel(spriteBatch);
        spriteBatch.End();
    }

    /// <summary>What Escape does. Exits the menu unless a screen overrides it.</summary>
    protected virtual void OnCancel()
    {
        Audio?.Play(Sfx.MenuBack);
        ExitScreen();
    }

    /// <summary>Lays the entries out in a column centered on a point.</summary>
    /// <param name="centre">The center of the column.</param>
    /// <param name="gap">The gap between plates.</param>
    protected void LayOutColumn(Vector2 centre, float gap)
    {
        float total = -gap;
        foreach (MenuEntry entry in _menuEntries) total += entry.Plate.Size.Y + gap;

        float top = centre.Y - total / 2f;
        foreach (MenuEntry entry in _menuEntries)
        {
            entry.Plate.Center = new Vector2(centre.X, top + entry.Plate.Size.Y / 2f);
            top += entry.Plate.Size.Y + gap;
        }
    }

    /// <summary>Lays the entries out in a row centered on a point.</summary>
    /// <param name="centre">The center of the row.</param>
    /// <param name="gap">The gap between plates.</param>
    protected void LayOutRow(Vector2 centre, float gap)
    {
        float total = -gap;
        foreach (MenuEntry entry in _menuEntries) total += entry.Plate.Size.X + gap;

        float left = centre.X - total / 2f;
        foreach (MenuEntry entry in _menuEntries)
        {
            entry.Plate.Center = new Vector2(left + entry.Plate.Size.X / 2f, centre.Y);
            left += entry.Plate.Size.X + gap;
        }
    }

    /// <summary>Moves the selection, wrapping around and skipping entries that can't be picked.</summary>
    /// <param name="step">-1 or 1.</param>
    private void Move(int step)
    {
        int count = _menuEntries.Count;
        int next = _selectedEntry;

        for (int tries = 0; tries < count; tries++)
        {
            next = (next + step + count) % count;
            if (_menuEntries[next].Plate.Enabled) break;
        }

        if (next == _selectedEntry) return;

        _selectedEntry = next;
        Audio?.Play(Sfx.MenuMove);
    }

    /// <summary>Changes an adjustable entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="direction">-1 or 1.</param>
    private void Adjust(MenuEntry entry, int direction)
    {
        entry.OnAdjust(direction);
        Audio?.Play(Sfx.OptionChange);
    }
}
