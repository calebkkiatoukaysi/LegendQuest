using System;
using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// The party bag: adding, removing and counting items.
/// </summary>
/// <remarks>
/// Wraps the save's list (SaveData.Inventory) instead of copying it, so changes go straight into
/// the save. Stackable items share one ItemStack; anything else gets its own entry, in pickup order.
/// Story key items aren't here; they stay in SaveData.Items.
/// </remarks>
public sealed class Inventory
{
    private readonly List<ItemStack> _stacks;

    /// <summary>Wraps a list of stacks.</summary>
    /// <param name="stacks">Usually SaveData.Inventory. It's changed in place.</param>
    public Inventory(List<ItemStack> stacks)
    {
        _stacks = stacks ?? throw new ArgumentNullException(nameof(stacks));
    }

    /// <summary>Every bag entry, in order.</summary>
    public IReadOnlyList<ItemStack> Stacks => _stacks;

    /// <summary>Adds an item to the bag.</summary>
    /// <param name="id">The item. Must exist.</param>
    /// <param name="count">How many, 1 or more.</param>
    public void Add(string id, int count = 1)
    {
        if (!ItemCatalog.Exists(id)) throw new ArgumentException($"There's no item called {id}.", nameof(id));
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "Add at least one.");

        if (!ItemCatalog.Get(id).Stacks)
        {
            for (int i = 0; i < count; i++) _stacks.Add(new ItemStack { Id = id, Count = 1 });
            return;
        }

        ItemStack stack = _stacks.Find(each => each.Id == id);
        if (stack is null) _stacks.Add(new ItemStack { Id = id, Count = count });
        else stack.Count += count;
    }

    /// <summary>Removes an item from the bag if there are enough, newest first.</summary>
    /// <param name="id">The item.</param>
    /// <param name="count">How many, 1 or more.</param>
    /// <returns>True if removed; false, with nothing removed, if there weren't enough.</returns>
    public bool Remove(string id, int count = 1)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), count, "Remove at least one.");
        if (Count(id) < count) return false;

        for (int i = _stacks.Count - 1; i >= 0 && count > 0; i--)
        {
            ItemStack stack = _stacks[i];
            if (stack.Id != id) continue;

            int taken = Math.Min(stack.Count, count);
            stack.Count -= taken;
            count -= taken;
            if (stack.Count == 0) _stacks.RemoveAt(i);
        }

        return true;
    }

    /// <summary>How many of an item are in the bag.</summary>
    public int Count(string id)
    {
        int total = 0;
        foreach (ItemStack stack in _stacks)
            if (stack.Id == id) total += stack.Count;
        return total;
    }
}
