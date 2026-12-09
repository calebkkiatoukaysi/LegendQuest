using System;
using System.Collections.Generic;

namespace LegendQuest.Story;

/// <summary>Story items: trinkets, relics and letters.</summary>
/// <remarks>
/// Saved as a list of ids until the inventory exists, then they'll get pictures and stats. Kept as
/// a table so a script giving an item that doesn't exist is caught at startup.
/// </remarks>
public static class KeyItems
{
    private static readonly KeyItem[] Table =
    {
        new("herring-charm", "Driftwood Herring", "A driftwood herring with knife-cut scales, on a waxed cord."),
        new("tomas-hook", "Tomas's Lucky Hook", "A brass fish hook on a cord. Luck, he says."),
        new("courier-letter", "Courier's Letter", "A Doomward courier's letter, sealed with a black cube. It says the rot was sent ahead of an army."),
        new("black-iron-coin", "Black-Iron Coin", "A black coin stamped with a cube."),
        new("sunheart", "The Sunheart", "A gold gem with a warm light inside it."),
        new("edric-ring", "Maud's Ring", "A thin gold wedding ring, worn smooth. Inside it says 'Ring true'."),
        new("osric-ledger", "Osric's Ledger", "A green book with brass corners: fifteen years of sales and debts."),
    };

    private static readonly Dictionary<string, KeyItem> ById = new();

    /// <summary>Builds the lookup.</summary>
    /// <remarks>Throws on purpose so a typo shows up at startup.</remarks>
    static KeyItems()
    {
        foreach (KeyItem item in Table)
            if (!ById.TryAdd(item.Id, item)) throw new InvalidOperationException($"Two key items are called {item.Id}.");
    }

    /// <summary>Whether an item with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>Gets an item by id. The id must exist.</summary>
    public static KeyItem Get(string id) => ById[id];
}
