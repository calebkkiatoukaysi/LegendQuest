using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// The order the bag is shown in: catalog order, so weapons first, then armor, shields and other
/// worn gear, then potions, then sell loot.
/// </summary>
/// <remarks>
/// The save keeps the bag in pickup order, which is hard to browse. An item's Icon is its index
/// in ItemCatalog, which is grouped by kind, so sorting by it groups the bag the same way. Copies
/// of the same item keep pickup order. Only the view is sorted, never the save.
/// </remarks>
public static class BagOrder
{
    /// <summary>Returns a new list of the bag's stacks, sorted for display.</summary>
    public static List<ItemStack> Of(IReadOnlyList<ItemStack> stacks)
    {
        var sorted = new List<(ItemStack Stack, int Place)>(stacks.Count);
        for (int i = 0; i < stacks.Count; i++) sorted.Add((stacks[i], i));
        sorted.Sort((a, b) =>
        {
            int byIcon = ItemCatalog.Get(a.Stack.Id).Icon.CompareTo(ItemCatalog.Get(b.Stack.Id).Icon);
            return byIcon != 0 ? byIcon : a.Place.CompareTo(b.Place);
        });

        var order = new List<ItemStack>(sorted.Count);
        foreach ((ItemStack stack, _) in sorted) order.Add(stack);
        return order;
    }
}
