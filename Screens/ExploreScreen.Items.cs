using System;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Items;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Item handling on the zone screen: I and C open the inventory and character sheet, a shop opens
/// after the shopkeeper's conversation, loot gets announced, and the party is redressed when gear changes.
/// </summary>
/// <remarks>
/// The inventory and shop are popups over the paused room, like the zone map. The inventory reports
/// gear changes and the sprites are rebaked right away, so the party already wears it when it closes.
/// A conversation that opens a shop only names it; the shop opens once the conversation ends.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Prefix for the names of items taken from a chest.</summary>
    private const string IntoTheBag = "Into the bag  ·  ";

    private readonly InputAction _openBag = new(Array.Empty<Buttons>(), new[] { Keys.I }, true);
    private readonly InputAction _openSheet = new(Array.Empty<Buttons>(), new[] { Keys.C }, true);

    /// <summary>Shop to open when the current conversation ends (set by OnDialogue), or null.</summary>
    private string _shopAfterTalk;

    /// <summary>I opens the bag, C the character sheet. Returns true if one opened.</summary>
    private bool HandleInventoryInput(InputState input)
    {
        if (_openBag.Occurred(input)) OpenInventory(InventoryPage.Bag);
        else if (_openSheet.Occurred(input)) OpenInventory(InventoryPage.Character);
        else return false;
        return true;
    }

    /// <summary>Opens the inventory over the room, which completes the tip about opening it.</summary>
    private void OpenInventory(InventoryPage page)
    {
        Halt();
        TutorialDone(TutorialCatalog.InventoryOpen);

        var inventory = new InventoryScreen(_game, page);
        inventory.Changed += Redress;
        ScreenManager.AddScreen(inventory);
    }

    /// <summary>Redresses every party sprite in its owner's current gear.</summary>
    private void Redress()
    {
        for (int i = 0; i < _walkers.Count; i++)
        {
            _walkers[i].Sheet = SheetFor(_members[i].Look, Paperdoll.GearOf(_members[i]));
            _walkers[i].Art = ImportedArt.For(_members[i]);
        }
    }

    /// <summary>Opens the shop the last conversation asked for, if any. Buying there triggers the bag tip.</summary>
    private void OpenAwaitedShop()
    {
        if (_shopAfterTalk is not string id) return;
        _shopAfterTalk = null;

        Halt();
        var shop = new ShopScreen(ShopCatalog.Get(id), _game);
        shop.Closed += bought =>
        {
            if (bought) ShowTutorial(TutorialCatalog.InventoryOpen);
        };
        ScreenManager.AddScreen(shop);
    }

    /// <summary>
    /// Shows the line for a room event. Chest loot says it went in the bag; the first time, the loot tip
    /// shows (or later the open-the-bag tip, if not seen yet).
    /// </summary>
    private void Announce(WorldEvent happened)
    {
        if (happened.Text is null) return;
        if (happened.Kind != WorldEventKind.ItemsTaken)
        {
            _toast.Show(happened.Text);
            return;
        }

        _toast.Show(IntoTheBag + happened.Text);
        if (!ShowTutorial(TutorialCatalog.Loot)) ShowTutorial(TutorialCatalog.InventoryOpen);
    }
}
