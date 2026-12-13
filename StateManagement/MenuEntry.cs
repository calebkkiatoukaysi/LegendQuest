// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;

namespace LegendQuest.StateManagement;

/// <summary>
/// One entry on a MenuScreen. The sample just draws text, but here each entry is one of my button
/// plates so menus match the rest of the game and can be clicked.
/// </summary>
public class MenuEntry
{
    /// <summary>The button plate the entry is drawn as.</summary>
    public ButtonSprite Plate { get; }

    /// <summary>The entry's text.</summary>
    public string Text
    {
        get => Plate.Label;
        set => Plate.Label = value;
    }

    /// <summary>Whether left/right change this entry instead of moving off it. True once something handles Adjusted.</summary>
    public bool IsAdjustable => Adjusted is not null;

    /// <summary>Raised when the entry is picked with Enter or a click.</summary>
    public event Action Selected;

    /// <summary>Raised with -1 or 1 when left or right is pressed on it.</summary>
    public event Action<int> Adjusted;

    /// <summary>Creates an entry.</summary>
    /// <param name="text">Its text.</param>
    /// <param name="accent">The light in its groove. See ButtonSprite.</param>
    /// <param name="size">Its size, or default to fit the text.</param>
    public MenuEntry(string text, Color accent, Point size = default) : this(new ButtonSprite(text, Vector2.Zero, accent, size)) { }

    /// <summary>Creates an entry around a plate something else owns and draws, like a tab on a strip, so the keys can still reach it.</summary>
    /// <param name="plate">The plate.</param>
    public MenuEntry(ButtonSprite plate)
    {
        Plate = plate;
        Plate.Clicked += OnSelectEntry;
    }

    /// <summary>Loads the plate. It measures its label here, so lay out the menu after this.</summary>
    public void LoadContent(ContentManager content) => Plate.LoadContent(content);

    /// <summary>Raises Selected.</summary>
    protected internal virtual void OnSelectEntry() => Selected?.Invoke();

    /// <summary>Raises Adjusted.</summary>
    /// <param name="direction">-1 for left, 1 for right.</param>
    protected internal virtual void OnAdjust(int direction) => Adjusted?.Invoke(direction);

    /// <summary>Updates the plate. Only called while the menu has focus, so you can't click a menu under a popup.</summary>
    /// <param name="isSelected">Whether the keyboard selection is on this entry.</param>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="input">This frame's input, for the mouse.</param>
    public void Update(bool isSelected, GameTime gameTime, InputState input)
    {
        Plate.Focused = isSelected;
        Plate.Update(gameTime, input);
    }

    /// <summary>Draws the plate, faded with the menu's transition and its entry fade. Before DrawLabel.</summary>
    /// <param name="screen">The menu it's on.</param>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="spriteBatch">The SpriteBatch to draw with. Point-sampled.</param>
    public void DrawPlate(MenuScreen screen, GameTime gameTime, SpriteBatch spriteBatch)
    {
        Plate.Opacity = screen.TransitionAlpha * screen.EntryFade;
        Plate.DrawPlate(gameTime, spriteBatch);
    }

    /// <summary>Draws the label. After DrawPlate.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with. Linear-sampled, so a shrunk label stays smooth.</param>
    public void DrawLabel(SpriteBatch spriteBatch) => Plate.DrawLabel(spriteBatch);
}
