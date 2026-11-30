using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Combat.Realtime;
using LegendQuest.Items;

namespace LegendQuest.Rules;

/// <summary>
/// Learning a class and switching to one (10-classes.md §1.2): the ranks kept with the class, and the
/// class's own weapons into the hands from the bag, so a Lodge Ranger fights with a bow and a
/// Lanerunner with two knives.
/// </summary>
/// <remarks>
/// A trainer hands over the class's weapons (its StartingKit's weapons and shield) when it's learned,
/// if the party doesn't have them already, the way a trainer would. Switching then takes them out of
/// the bag when what's in the hand is another kind of weapon or one the class isn't trained with, and
/// puts what came off in the bag; a better weapon of the same kind stays where it is. Armour's never
/// changed: a class not trained in what's worn only warns (ArmourWarning), as the design says.
/// </remarks>
public static class ClassChange
{
    /// <summary>Learns a class for someone at rank 1, and puts any of its weapons the party hasn't got in the bag.</summary>
    /// <param name="member">Who learns it.</param>
    /// <param name="id">The class.</param>
    /// <param name="bag">The party's bag.</param>
    /// <param name="party">Everyone, to see whose hands the weapons are in already.</param>
    /// <returns>The names of what went in the bag.</returns>
    public static List<string> Learn(PartyMember member, ClassId id, Inventory bag, IEnumerable<PartyMember> party)
    {
        KeepPoints(member);
        member.Learn(id);

        var given = new List<string>();
        var have = new Dictionary<string, int>();
        foreach (PartyMember each in party)
            foreach (string worn in each.Equipment.Values) have[worn] = have.GetValueOrDefault(worn) + 1;
        foreach (string kit in KitWeapons(id))
        {
            int owned = have.GetValueOrDefault(kit) + bag.Count(kit);
            int wanted = Wanted(id, kit);
            if (owned >= wanted) continue;
            bag.Add(kit);
            given.Add(ItemCatalog.Get(kit).Name);
        }
        return given;
    }

    /// <summary>Switches someone to a class they know: the class they had keeps its points, and the new one's weapons go in their hands from the bag where what they hold doesn't suit it.</summary>
    /// <param name="member">Who.</param>
    /// <param name="id">The class. They have to know it.</param>
    /// <param name="bag">The party's bag.</param>
    /// <returns>The names of what they took up.</returns>
    public static List<string> Equip(PartyMember member, ClassId id, Inventory bag)
    {
        KeepPoints(member);
        member.Class = id;
        member.Learn(id);

        var taken = new List<string>();
        ClassDefinition kind = ClassCatalog.Get(id);
        IReadOnlyList<string> kit = KitWeapons(id);
        if (kit.Count == 0) return taken;

        // The main hand: the kit's first weapon, if what's there is another kind or untrained.
        ItemDefinition main = ItemCatalog.Get(kit[0]);
        ItemDefinition holding = member.WornIn(EquipmentSlot.MainHand);
        bool suits = holding is not null && kind.Proficient(holding) && WeaponKinds.Of(holding) == WeaponKinds.Of(main);
        if (!suits && holding?.Id != main.Id && bag.Count(main.Id) > 0) Put(member, main.Id, EquipmentSlot.MainHand, bag, taken);

        // The off hand: anything untrained there comes off; then the kit's second piece (a shield, a
        // second knife) goes in from the bag if what's there is another sort of thing, or nothing.
        if (member.WornIn(EquipmentSlot.OffHand) is ItemDefinition off && !kind.Proficient(off) && member.Unequip(EquipmentSlot.OffHand) is string removed)
            bag.Add(removed);
        if (kit.Count > 1 && member.WornIn(EquipmentSlot.MainHand)?.Has(WeaponProperty.TwoHanded) != true && bag.Count(kit[1]) > 0)
        {
            ItemDefinition want = ItemCatalog.Get(kit[1]), there = member.WornIn(EquipmentSlot.OffHand);
            if (there is null || there.Kind != want.Kind) Put(member, kit[1], EquipmentSlot.OffHand, bag, taken);
        }
        return taken;
    }

    /// <summary>What's worn that a class isn't trained in, as a warning for before switching to it ("Not trained in chain mail: disadvantage on attacks."), or null if it's all fine.</summary>
    /// <param name="member">Who.</param>
    /// <param name="id">The class they'd switch to.</param>
    public static string ArmourWarning(PartyMember member, ClassId id)
    {
        ClassDefinition kind = ClassCatalog.Get(id);
        foreach (EquipmentSlot slot in new[] { EquipmentSlot.Body, EquipmentSlot.OffHand })
            if (member.WornIn(slot) is ItemDefinition item && item.Kind is ItemKind.Armour or ItemKind.Shield && !kind.Proficient(item))
                return $"Not trained in the {item.Name}: disadvantage on attacks, and no spells.";
        return null;
    }

    /// <summary>A class's weapons and shield from its starting kit, main hand first.</summary>
    /// <param name="id">The class.</param>
    public static IReadOnlyList<string> KitWeapons(ClassId id)
    {
        var weapons = new List<string>();
        foreach (string item in ClassCatalog.Get(id).StartingKit)
            if (ItemCatalog.Get(item).Kind is ItemKind.Weapon or ItemKind.Shield) weapons.Add(item);
        return weapons;
    }

    /// <summary>How many of an item a class's kit has: two daggers for the Lanerunner.</summary>
    private static int Wanted(ClassId id, string item)
    {
        int count = 0;
        foreach (string each in KitWeapons(id))
            if (each == item) count++;
        return count;
    }

    /// <summary>The points of the class they have on written down, so a class they joined with keeps its rank once it's not the one equipped.</summary>
    private static void KeepPoints(PartyMember member)
    {
        if (!member.ClassPoints.ContainsKey(member.Class)) member.ClassPoints[member.Class] = member.PointsIn(member.Class);
    }

    /// <summary>Puts something from the bag on, and what came off in the bag.</summary>
    private static void Put(PartyMember member, string id, EquipmentSlot slot, Inventory bag, List<string> taken)
    {
        bag.Remove(id);
        foreach (string off in member.Equip(id, slot)) bag.Add(off);
        taken.Add(ItemCatalog.Get(id).Name);
    }
}
