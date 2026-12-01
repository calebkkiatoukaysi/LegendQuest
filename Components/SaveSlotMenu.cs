using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Components;

/// <summary>
/// The save slots form: every slot, what's in it, and an ERASE button beside each one that has
/// something to erase.
/// </summary>
/// <remarks>
/// Adapted from The Black Box's. All the file handling is in SaveSystem; this just draws what it
/// returns. What can be picked depends on why it was opened: a new game only goes in a numbered
/// slot, and a full slot asks before it's overwritten. SaveSlotScreen puts it on the screen stack
/// and handles the keyboard.
/// </remarks>
public class SaveSlotMenu
{
    private const string NewGameHeading = "START A NEW GAME";
    private const string LoadHeading = "LOAD A GAME";
    private const string BackLabel = "BACK";
    private const string EraseLabel = "ERASE";

    /// <summary>Erase button text while waiting for the second click.</summary>
    private const string ConfirmLabel = "SURE?";

    /// <summary>Full slot text while waiting for the second click to start a new game over it.</summary>
    private const string ReplaceNote = "PICK IT AGAIN TO START OVER IT";

    private const int PanelWidth = 940;
    private const int SlotWidth = 620;
    private const int EraseWidth = 170;

    /// <summary>Height of a slot button.</summary>
    /// <remarks>Spectral's line height is much taller than its letters, so at 84 the name and summary touched the edges.</remarks>
    private const int SlotHeight = 100;

    /// <summary>Gap between a slot and its erase button.</summary>
    private const int EraseGap = 16;

    /// <summary>Gap between slot rows. Tighter than The Black Box's, since there are five rows now.</summary>
    private const int RowGap = 10;

    /// <summary>Gap under the heading, and above the back button.</summary>
    private const int HeadingGap = 22;

    /// <summary>Gap between the back button and the error line.</summary>
    private const int StatusGap = 12;

    /// <summary>Keyboard row index for the back button, under the slots.</summary>
    private const int BackRow = SaveSystem.SlotCount;

    private readonly FormPanel _panel = new();
    private readonly SlotPurpose _purpose;

    private SpriteFont _font;
    private SpriteFont _detailFont;

    private SaveSlot[] _slots;
    private ButtonSprite[] _slotButtons;
    private ButtonSprite[] _eraseButtons;
    private ButtonSprite _backButton;

    private Rectangle _panelBounds;

    /// <summary>Top of the error line, set in LayOut.</summary>
    private float _statusY;

    /// <summary>Slot whose erase button is waiting for a second click, or -1.</summary>
    private int _confirmingErase = -1;

    /// <summary>Full slot waiting for a second click to start a new game over it, or -1.</summary>
    private int _confirmingReplace = -1;

    /// <summary>Error from the last action, or null.</summary>
    private string _status;

    /// <summary>Keyboard selection: the row (a slot or the back button) and column (slot or its erase button).</summary>
    private int _focusRow;
    private int _focusColumn;

    /// <summary>Whether the form is open and taking input.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Fade-in amount, 0 to 1.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>Fires when the player picks a slot, with its save data to load, or null for a new game (the creation screen creates and saves it).</summary>
    public event Action<int, SaveData> SlotChosen;

    /// <summary>Fires when the player backs out without picking anything.</summary>
    public event Action Closed;

    /// <summary>Creates the form for one purpose.</summary>
    /// <param name="purpose">New game or load.</param>
    public SaveSlotMenu(SlotPurpose purpose)
    {
        _purpose = purpose;
    }

    /// <summary>Loads the panel, fonts and every control.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice)
    {
        _panel.LoadContent(content, graphicsDevice);
        _font = content.Load<SpriteFont>("spectral-ui");
        _detailFont = content.Load<SpriteFont>("spectral-detail");

        _slotButtons = new ButtonSprite[SaveSystem.SlotCount];
        _eraseButtons = new ButtonSprite[SaveSystem.SlotCount];

        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            int slot = i;

            _slotButtons[i] = new ButtonSprite(string.Empty, Vector2.Zero, Palette.Bone, new Point(SlotWidth, SlotHeight));
            _slotButtons[i].Clicked += () => Choose(slot);

            _eraseButtons[i] = new ButtonSprite(EraseLabel, Vector2.Zero, Palette.Ember, new Point(EraseWidth, SlotHeight));
            _eraseButtons[i].Clicked += () => Erase(slot);

            _slotButtons[i].LoadContent(content);
            _eraseButtons[i].LoadContent(content);
        }

        _backButton = new ButtonSprite(BackLabel, Vector2.Zero, Palette.Bone);
        _backButton.Clicked += Close;
        _backButton.LoadContent(content);

        LayOut();
    }

    /// <summary>Opens the form, reading the slots from disk.</summary>
    /// <remarks>Read here, not at startup, so it shows the current state after an erase.</remarks>
    public void Open()
    {
        Refresh();

        _confirmingErase = -1;
        _confirmingReplace = -1;
        _status = null;
        IsOpen = true;

        // Start on the first row with something to do.
        _focusRow = 0;
        _focusColumn = 0;
        SettleFocus();

        // Reset every control so the click that opened this doesn't land on a slot.
        foreach (ButtonSprite button in _slotButtons) button.Reset();
        foreach (ButtonSprite button in _eraseButtons) button.Reset();
        _backButton.Reset();
    }

    /// <summary>Closes the form and fires Closed.</summary>
    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        Closed?.Invoke();
    }

    /// <summary>Updates every control.</summary>
    public void Update(GameTime gameTime, InputState input)
    {
        if (!IsOpen) return;

        for (int i = 0; i < _slotButtons.Length; i++)
        {
            _slotButtons[i].Focused = _focusRow == i && _focusColumn == 0;
            _eraseButtons[i].Focused = _focusRow == i && _focusColumn == 1;

            _slotButtons[i].Update(gameTime, input);
            if (_eraseButtons[i].Enabled) _eraseButtons[i].Update(gameTime, input);
        }

        _backButton.Focused = _focusRow == BackRow;
        _backButton.Update(gameTime, input);
    }

    /// <summary>Moves the keyboard selection. Up and down go through the slots and BACK; left and right switch between a slot and its erase button.</summary>
    /// <remarks>Rows with nothing to press are skipped.</remarks>
    /// <param name="rows">-1, 0 or 1.</param>
    /// <param name="columns">-1, 0 or 1.</param>
    /// <returns>True if the selection moved.</returns>
    public bool Navigate(int rows, int columns)
    {
        int row = _focusRow;
        for (int steps = 0; rows != 0 && steps <= BackRow; steps++)
        {
            int next = Math.Clamp(row + rows, 0, BackRow);
            if (next == row) break;
            row = next;
            if (RowIsLive(row)) break;
        }

        // Nothing live in that direction, so stay put.
        if (!RowIsLive(row)) row = _focusRow;

        int column = row == BackRow ? 0 : Math.Clamp(_focusColumn + columns, 0, 1);
        if (row < BackRow && column == 1 && !_eraseButtons[row].Enabled) column = 0;
        if (row < BackRow && column == 0 && !_slotButtons[row].Enabled) column = _eraseButtons[row].Enabled ? 1 : 0;

        return FocusOn(row, column);
    }

    /// <summary>Moves the keyboard selection to whatever the mouse is over, so the two never highlight different buttons.</summary>
    /// <param name="mouse">Mouse position.</param>
    /// <returns>True if the selection moved.</returns>
    public bool FollowMouse(Point mouse)
    {
        for (int i = 0; i < _slotButtons.Length; i++)
        {
            if (_slotButtons[i].Enabled && _slotButtons[i].Bounds.Contains(mouse)) return FocusOn(i, 0);
            if (_eraseButtons[i].Enabled && _eraseButtons[i].Bounds.Contains(mouse)) return FocusOn(i, 1);
        }

        return _backButton.Bounds.Contains(mouse) && FocusOn(BackRow, 0);
    }

    /// <summary>Presses the selected button, same as clicking it.</summary>
    public void Press()
    {
        if (_focusRow == BackRow) _backButton.Activate();
        else if (_focusColumn == 0) _slotButtons[_focusRow].Activate();
        else _eraseButtons[_focusRow].Activate();
    }

    /// <summary>For the proof run, which can't press keys: selects a slot's ERASE and presses it.</summary>
    /// <param name="slot">Slot index.</param>
    internal void ProofErase(int slot)
    {
        FocusOn(slot, 1);
        Press();
    }

    /// <summary>Draws the veil, the panel and everything on it. Call it in its own batch.</summary>
    /// <remarks>Still draws when closed so it can fade out after a slot is picked. The screen decides when it's open.</remarks>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        _panel.DrawVeil(spriteBatch, Opacity);
        _panel.Draw(spriteBatch, _panelBounds, Opacity);

        string heading = _purpose == SlotPurpose.NewGame ? NewGameHeading : LoadHeading;
        Text.Draw(spriteBatch, _font, heading, _panelBounds.Center.X, _panelBounds.Top + FormPanel.Padding,
            Palette.Heading * Opacity, Palette.FormShadow * Opacity, centred: true);

        for (int i = 0; i < _slotButtons.Length; i++)
        {
            _slotButtons[i].Opacity = Opacity;
            _eraseButtons[i].Opacity = Opacity;

            _slotButtons[i].Draw(gameTime, spriteBatch);
            if (_eraseButtons[i].Enabled) _eraseButtons[i].Draw(gameTime, spriteBatch);
        }

        _backButton.Opacity = Opacity;
        _backButton.Draw(gameTime, spriteBatch);

        // The status row always has space in the layout, so an error doesn't shift the form.
        if (_status is not null)
        {
            Text.Draw(spriteBatch, _detailFont, _status, _panelBounds.Center.X, _statusY,
                Palette.Ember * Opacity, Palette.FormShadow * Opacity, centred: true);
        }
    }

    /// <summary>Whether a slot can be picked for this form's purpose.</summary>
    private bool CanPick(SaveSlot slot) => _purpose switch
    {
        SlotPurpose.NewGame => slot.Index < SaveSystem.NumberedSlots && slot.State != SaveSlotState.Unreadable,
        _ => slot.HasGame,
    };

    /// <summary>Whether a row has anything the keyboard can press.</summary>
    private bool RowIsLive(int row) => row == BackRow || _slotButtons[row].Enabled || _eraseButtons[row].Enabled;

    /// <summary>Re-reads the slots and updates the buttons.</summary>
    private void Refresh()
    {
        _slots = SaveSystem.ReadAll();

        for (int i = 0; i < _slots.Length; i++)
        {
            SaveSlot slot = _slots[i];

            _slotButtons[i].Label = slot.Name;
            _slotButtons[i].Sublabel = slot.Summary;

            // Torch color for a saved game, bone for an empty slot, and disabled if it can't be picked.
            _slotButtons[i].Accent = slot.HasGame ? Palette.Torch : Palette.Bone;
            _slotButtons[i].Enabled = CanPick(slot);

            // An unreadable slot keeps its erase button, since that's the only way to fix it.
            _eraseButtons[i].Enabled = slot.State != SaveSlotState.Empty;
            _eraseButtons[i].Label = EraseLabel;
            _eraseButtons[i].Reset();
        }
    }

    /// <summary>Picks a slot. A full slot asks first when starting a new game.</summary>
    /// <param name="slot">Slot index.</param>
    private void Choose(int slot)
    {
        bool confirmed = _confirmingReplace == slot;
        CancelConfirm();

        SaveSlot picked = _slots[slot];

        if (_purpose == SlotPurpose.Load)
        {
            IsOpen = false;
            SlotChosen?.Invoke(slot, picked.Data);
            return;
        }

        if (picked.HasGame && !confirmed)
        {
            _confirmingReplace = slot;
            _slotButtons[slot].Sublabel = ReplaceNote;
            _status = null;
            return;
        }

        // A new game isn't saved until a character exists. The creation screen saves it and reports
        // there if the slot can't be written.
        IsOpen = false;
        SlotChosen?.Invoke(slot, null);
    }

    /// <summary>Erases a slot on the second click.</summary>
    /// <remarks>The button itself changes to "SURE?". Simpler than a confirm form, and just as hard to hit by accident.</remarks>
    /// <param name="slot">Slot index.</param>
    private void Erase(int slot)
    {
        bool confirmed = _confirmingErase == slot;
        CancelConfirm();

        if (!confirmed)
        {
            _confirmingErase = slot;
            _eraseButtons[slot].Label = ConfirmLabel;
            _status = null;
            return;
        }

        if (!SaveSystem.Delete(slot))
        {
            _status = "COULD NOT ERASE " + _slots[slot].Name + " -- " + SaveSystem.LastError;
            return;
        }

        _status = null;
        Refresh();

        // The erase button is gone now that the slot is empty, so move the selection off it.
        SettleFocus();
    }

    /// <summary>Moves the selection to something pressable: the same row if possible, otherwise the next live row down.</summary>
    /// <remarks>BACK is always live, so going down always finds something.</remarks>
    private void SettleFocus()
    {
        if (RowIsLive(_focusRow)) Navigate(0, 0);
        else Navigate(1, 0);
    }

    /// <summary>Cancels any pending erase or overwrite and restores the button text.</summary>
    private void CancelConfirm()
    {
        if (_confirmingErase >= 0) _eraseButtons[_confirmingErase].Label = EraseLabel;
        if (_confirmingReplace >= 0) _slotButtons[_confirmingReplace].Sublabel = _slots[_confirmingReplace].Summary;

        _confirmingErase = -1;
        _confirmingReplace = -1;
    }

    /// <summary>Moves the keyboard selection to one button.</summary>
    /// <param name="row">A slot row, or the back button's row.</param>
    /// <param name="column">0 for the slot, 1 for its erase button.</param>
    /// <returns>True if the selection moved.</returns>
    private bool FocusOn(int row, int column)
    {
        if (_focusRow == row && _focusColumn == column) return false;

        _focusRow = row;
        _focusColumn = column;
        return true;
    }

    /// <summary>Sizes the panel to its contents and places every control.</summary>
    /// <remarks>Must run after LoadContent, because the back button sizes itself to its label.</remarks>
    private void LayOut()
    {
        int rows = _slotButtons.Length;
        int rowsHeight = rows * SlotHeight + (rows - 1) * RowGap;

        int headingHeight = _font.LineSpacing;
        int statusHeight = _detailFont.LineSpacing;

        int panelHeight = FormPanel.Padding + headingHeight + HeadingGap
            + rowsHeight + HeadingGap + _backButton.Size.Y + StatusGap + statusHeight + FormPanel.Padding;

        _panelBounds = new Rectangle(
            (LegendQuestGame.ScreenWidth - PanelWidth) / 2,
            (LegendQuestGame.ScreenHeight - panelHeight) / 2,
            PanelWidth,
            panelHeight);

        // Each row is a slot plus its erase button, centered as a pair.
        int rowWidth = SlotWidth + EraseGap + EraseWidth;
        int left = _panelBounds.Center.X - rowWidth / 2;
        int top = _panelBounds.Top + FormPanel.Padding + headingHeight + HeadingGap;

        for (int i = 0; i < rows; i++)
        {
            float centreY = top + i * (SlotHeight + RowGap) + SlotHeight / 2f;

            _slotButtons[i].Center = new Vector2(left + SlotWidth / 2f, centreY);
            _eraseButtons[i].Center = new Vector2(left + SlotWidth + EraseGap + EraseWidth / 2f, centreY);
        }

        float backTop = top + rowsHeight + HeadingGap;
        _backButton.Center = new Vector2(_panelBounds.Center.X, backTop + _backButton.Size.Y / 2f);

        _statusY = backTop + _backButton.Size.Y + StatusGap;
    }
}
