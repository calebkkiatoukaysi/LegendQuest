using System;
using System.Collections.Generic;
using LegendQuest.Characters;

namespace LegendQuest.Items;

/// <summary>
/// Equipping the party from the bag and drinking potions from it: what goes where, what comes off,
/// and why something can't be used.
/// </summary>
/// <remarks>
/// The hand rules (which slot, what a two-handed weapon removes) are in PartyMember. This is the
/// bag side, so items are never in two places or lost: whatever comes off goes into the bag and
/// whatever goes on comes out of it. Not being trained doesn't block equipping, since 5e lets anyone
/// use anything; GearComparison's warnings show the cost. Draws nothing and takes a Random, like the
/// rest of the rules.
/// </remarks>
public static class Wardrobe
{
    /// <summary>Why someone can't use an item from the bag outside a fight (equip it or drink it), or null if they can.</summary>
    /// <param name="member">Who would use it.</param>
    /// <param name="item">The item.</param>
    /// <returns>A message for the player, or null.</returns>
    public static string WhyNot(PartyMember member, ItemDefinition item)
    {
        if (item.Slot is not null) return null;
        if (item.Kind == ItemKind.Material) return $"{item.Name} is for selling, not wearing.";
        if (!item.ThrownDamage.IsNone) return $"{item.Name} is for throwing, and that's for a fight.";
        if (item.FocusRestored > 0) return $"{item.Name} gives back Focus, and that's for a fight.";
        if (!item.Heals.IsNone && member.Hp >= member.MaxHp) return $"{member.Name} isn't hurt.";
        return null;
    }

    /// <summary>Equips an item from the bag where SlotOn says it goes, and puts whatever it replaces back in the bag.</summary>
    /// <param name="member">Who equips it.</param>
    /// <param name="bag">The party bag. Must have the item.</param>
    /// <param name="id">The item. Must be wearable.</param>
    /// <returns>What came off, now in the bag.</returns>
    public static IReadOnlyList<string> Wear(PartyMember member, Inventory bag, string id)
    {
        EquipmentSlot slot = ItemCatalog.Get(id).SlotOn(member.Equipment) ?? throw new ArgumentException($"{id} isn't something you wear.", nameof(id));
        if (!bag.Remove(id)) throw new InvalidOperationException($"There's no {id} in the bag to put on.");

        List<string> off = member.Equip(id, slot);
        foreach (string each in off) bag.Add(each);
        return off;
    }

    /// <summary>Unequips whatever is in one slot and puts it in the bag.</summary>
    /// <param name="member">Who.</param>
    /// <param name="bag">The party bag.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>What came off, or null if the slot was empty.</returns>
    public static string TakeOff(PartyMember member, Inventory bag, EquipmentSlot slot)
    {
        string id = member.Unequip(slot);
        if (id is not null) bag.Add(id);
        return id;
    }

    /// <summary>Drinks a healing potion from the bag outside a fight. Heals up to max HP.</summary>
    /// <remarks>Check WhyNot first so nothing is wasted. Elixirs aren't drunk here, since Focus only exists in fights.</remarks>
    /// <param name="member">Who drinks it.</param>
    /// <param name="bag">The party bag. Must have the item.</param>
    /// <param name="item">A consumable that heals.</param>
    /// <param name="random">Source of the healing dice.</param>
    /// <returns>HP healed.</returns>
    public static int Drink(PartyMember member, Inventory bag, ItemDefinition item, Random random)
    {
        if (item.Kind != ItemKind.Consumable || item.Heals.IsNone) throw new ArgumentException($"{item.Id} isn't something you drink out of a fight.", nameof(item));
        if (!bag.Remove(item.Id)) throw new InvalidOperationException($"There's no {item.Id} in the bag to drink.");

        int before = member.Hp;
        member.Hp = Math.Min(member.MaxHp, member.Hp + item.Heals.Roll(random).Total);
        return member.Hp - before;
    }
}
