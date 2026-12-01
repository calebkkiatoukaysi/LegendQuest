using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Items;

namespace LegendQuest.Components;

/// <summary>
/// Item icons and slots: icons from Content/Items/icons.png, and from slots.png the slot wells, the
/// faint outlines in empty equipment slots, and the uncommon and rare rims.
/// </summary>
/// <remarks>
/// Both sheets use 24x24 art pixel cells, drawn at 3x like the rest of the UI. A slot is drawn in
/// layers: the well (plain, hover or gold), then the empty-slot outline or the rarity rim, then the
/// icon. tools/generate_items.py makes both sheets, and its SLOTS must match the cells here. Use a
/// point-sampled, deferred batch so the layers draw in order.
/// </remarks>
public class ItemIcons
{
    /// <summary>Cell size on both sheets, in art pixels. Must match ICON in tools/generate_items.py.</summary>
    private const int Cell = 24;

    /// <summary>Icons per row in icons.png. Must match COLUMNS in tools/generate_items.py.</summary>
    private const int IconColumns = 16;

    /// <summary>Draw scale. Same as the buttons and the world.</summary>
    private const int Zoom = 3;

    /// <summary>First outline cell in slots.png, after the three wells. One per EquipmentSlot, in order.</summary>
    private const int FirstOutline = 3;

    /// <summary>Slot size on screen, in screen pixels.</summary>
    public const int Size = Cell * Zoom;

    /// <summary>First rim cell in slots.png, after the outlines: uncommon, then rare.</summary>
    private static readonly int FirstRim = FirstOutline + Enum.GetValues<EquipmentSlot>().Length;

    private Texture2D _icons;
    private Texture2D _slots;

    /// <summary>Loads both sheets.</summary>
    public void LoadContent(ContentManager content)
    {
        _icons = content.Load<Texture2D>("Items/icons");
        _slots = content.Load<Texture2D>("Items/slots");
    }

    /// <summary>Draws a slot's well.</summary>
    /// <param name="spriteBatch">Point-sampled, deferred batch.</param>
    /// <param name="slot">Slot area in screen pixels (Size square).</param>
    /// <param name="look">Plain, hover or gold.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    public void DrawWell(SpriteBatch spriteBatch, Rectangle slot, WellLook look, float alpha) =>
        DrawCell(spriteBatch, _slots, (int)look, 0, slot, alpha);

    /// <summary>Draws the faint outline for an empty equipment slot, over its well.</summary>
    /// <param name="spriteBatch">Point-sampled, deferred batch.</param>
    /// <param name="slot">Slot area, in screen pixels.</param>
    /// <param name="equipment">Which equipment slot.</param>
    /// <param name="alpha">Opacity, 0 to 1.</param>
    public void DrawOutline(SpriteBatch spriteBatch, Rectangle slot, EquipmentSlot equipment, float alpha) =>
        DrawCell(spriteBatch, _slots, FirstOutline + (int)equipment, 0, slot, alpha);

    /// <summary>Draws an item over its well: the rarity rim if it's magic, then the icon.</summary>
    /// <param name="spriteBatch">Point-sampled, deferred batch.</param>
    /// <param name="slot">Slot area, in screen pixels.</param>
    /// <param name="item">The item.</param>
    /// <param name="alpha">Opacity, 0 to 1. Lower it to grey out something unavailable.</param>
    public void DrawItem(SpriteBatch spriteBatch, Rectangle slot, ItemDefinition item, float alpha)
    {
        if (item.Rarity != Rarity.Common) DrawCell(spriteBatch, _slots, FirstRim + (int)item.Rarity - 1, 0, slot, alpha);
        DrawCell(spriteBatch, _icons, item.Icon % IconColumns, item.Icon / IconColumns, slot, alpha);
    }

    /// <summary>Draws one sheet cell over a slot.</summary>
    private static void DrawCell(SpriteBatch spriteBatch, Texture2D sheet, int column, int row, Rectangle slot, float alpha) =>
        spriteBatch.Draw(sheet, slot, new Rectangle(column * Cell, row * Cell, Cell, Cell), Color.White * alpha);
}
