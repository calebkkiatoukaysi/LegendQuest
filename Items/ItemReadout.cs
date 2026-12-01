using System;
using System.Collections.Generic;
using System.Globalization;
using LegendQuest.Combat;

namespace LegendQuest.Items;

/// <summary>
/// Tooltip text for an item: its kind, where it's worn, and its stats in SRD style.
/// </summary>
/// <remarks>
/// Draws nothing, so the inventory, shop and anything else that shows an item say the same thing.
/// Each stat is its own line so a tooltip can stack them. Distances are in meters, like the combat grid.
/// </remarks>
public static class ItemReadout
{
    /// <summary>Separator between the parts of the kind line.</summary>
    private const string Separator = "  ·  ";

    /// <summary>Display names for weapon properties, in list order.</summary>
    private static readonly (WeaponProperty Property, string Name)[] PropertyNames =
    {
        (WeaponProperty.Finesse, "Finesse"),
        (WeaponProperty.Light, "Light"),
        (WeaponProperty.Heavy, "Heavy"),
        (WeaponProperty.TwoHanded, "Two-handed"),
        (WeaponProperty.Versatile, "Versatile"),
        (WeaponProperty.Ranged, "Ranged"),
        (WeaponProperty.Thrown, "Thrown"),
        (WeaponProperty.Reach, "Reach"),
        (WeaponProperty.Loading, "Loading"),
    };

    /// <summary>Kind and slot line, like "Uncommon  ·  Martial weapon  ·  Main hand".</summary>
    public static string Kind(ItemDefinition item)
    {
        var parts = new List<string>();
        if (item.Rarity != Rarity.Common) parts.Add(item.Rarity.ToString());
        parts.Add(KindName(item));
        if (item.Slot is EquipmentSlot slot) parts.Add(item.Fits(EquipmentSlot.OffHand) && slot != EquipmentSlot.OffHand ? "Either hand" : SlotName(slot));
        return string.Join(Separator, parts);
    }

    /// <summary>A slot's tooltip name: "Main hand", "Body".</summary>
    public static string SlotName(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.MainHand => "Main hand",
        EquipmentSlot.OffHand => "Off hand",
        _ => slot.ToString(),
    };

    /// <summary>Its stats, one per line: damage, properties and reach for weapons, AC and requirements for armor, worn bonuses, and what drinking or throwing it does.</summary>
    public static IReadOnlyList<string> Stats(ItemDefinition item)
    {
        var lines = new List<string>();
        switch (item.Kind)
        {
            case ItemKind.Weapon:
                WeaponLines(item, lines);
                break;
            case ItemKind.Armour:
                ArmourLines(item, lines);
                break;
            case ItemKind.Consumable:
                ConsumableLines(item, lines);
                break;
        }

        if (item.Slot is not null) WornLines(item, lines);
        return lines;
    }

    /// <summary>An integer with its sign: +1, -2, +0.</summary>
    public static string Signed(int value) => (value < 0 ? "-" : "+") + Math.Abs(value).ToString(CultureInfo.InvariantCulture);

    /// <summary>A distance in meters without a trailing .0: 1.5, 24.</summary>
    public static string Metres(float metres) => metres.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>The kind name, without rarity or slot.</summary>
    private static string KindName(ItemDefinition item) => item.Kind switch
    {
        ItemKind.Weapon => item.Category + " weapon",
        ItemKind.Armour => item.Armour == ArmourCategory.None ? "Clothes" : item.Armour + " armour",
        ItemKind.Head => "Headgear",
        ItemKind.Hands => "Gloves",
        ItemKind.Feet => "Boots",
        ItemKind.Consumable when !item.Heals.IsNone => "Potion",
        ItemKind.Consumable when !item.ThrownDamage.IsNone => "Thrown flask",
        ItemKind.Consumable => "Elixir",
        ItemKind.Material => "Trade goods",
        _ => item.Kind.ToString(),
    };

    /// <summary>A weapon's damage, magic bonuses, properties and reach.</summary>
    private static void WeaponLines(ItemDefinition item, List<string> lines)
    {
        string damage = item.Damage + " " + Lower(item.DamageType);
        if (!item.VersatileDamage.IsNone) damage += ", " + item.VersatileDamage + " in two hands";
        lines.Add(damage);

        if (item.AttackBonus > 0 && item.AttackBonus == item.DamageBonus) lines.Add(Signed(item.AttackBonus) + " to hit and damage");
        else
        {
            if (item.AttackBonus != 0) lines.Add(Signed(item.AttackBonus) + " to hit");
            if (item.DamageBonus != 0) lines.Add(Signed(item.DamageBonus) + " damage");
        }
        if (!item.ExtraDamage.IsNone) lines.Add("+" + item.ExtraDamage + " " + Lower(item.ExtraDamageType));

        var properties = new List<string>();
        foreach ((WeaponProperty property, string name) in PropertyNames)
            if (item.Has(property)) properties.Add(name);
        if (properties.Count > 0) lines.Add(string.Join(", ", properties));

        string reach = (item.Has(WeaponProperty.Ranged) ? "Range " : "Reach ") + Metres(item.Range) + " m";
        if (item.ThrowRange > 0f) reach += Separator + "thrown " + Metres(item.ThrowRange) + " m";
        lines.Add(reach);
    }

    /// <summary>Body armor's AC, Dexterity cap, and requirements.</summary>
    private static void ArmourLines(ItemDefinition item, List<string> lines)
    {
        string ac = "AC " + item.BaseAc.ToString(CultureInfo.InvariantCulture);
        lines.Add(item.MaxDex switch
        {
            null => ac + " + DEX",
            0 => ac,
            int most => ac + " + DEX (up to " + Signed(most) + ")",
        });

        if (item.StrengthNeeded > 0)
            lines.Add("Needs STR " + item.StrengthNeeded.ToString(CultureInfo.InvariantCulture) + ", or " + Metres(CombatStats.HeavyArmourPenalty) + " m slower");
        if (item.StealthDisadvantage) lines.Add("Disadvantage on Stealth");
    }

    /// <summary>What drinking or throwing it does.</summary>
    private static void ConsumableLines(ItemDefinition item, List<string> lines)
    {
        if (!item.Heals.IsNone)
            lines.Add("Heals " + item.Heals + ", " + item.Heals.Average.ToString("0.#", CultureInfo.InvariantCulture) + " on average");
        if (!item.ThrownDamage.IsNone)
            lines.Add("Thrown " + Metres(item.ThrowRange) + " m: " + item.ThrownDamage + " " + Lower(item.ThrownDamageType));
        if (item.FocusRestored > 0)
            lines.Add("In a fight: +" + item.FocusRestored.ToString(CultureInfo.InvariantCulture) + " Focus");
    }

    /// <summary>Bonuses when worn: AC, damage, speed, HP, spell attacks.</summary>
    private static void WornLines(ItemDefinition item, List<string> lines)
    {
        if (item.AcBonus != 0) lines.Add(Signed(item.AcBonus) + " AC");
        if (item.Kind != ItemKind.Weapon && item.DamageBonus != 0) lines.Add(Signed(item.DamageBonus) + " damage with every weapon");
        if (item.SpeedBonus != 0f) lines.Add("+" + Metres(item.SpeedBonus) + " m speed");
        if (item.MaxHpBonus != 0) lines.Add(Signed(item.MaxHpBonus) + " max HP");
        if (item.SpellAttackBonus != 0) lines.Add(Signed(item.SpellAttackBonus) + " to spell attacks");
    }

    /// <summary>A damage type in lower case, for use in a sentence.</summary>
    private static string Lower(DamageType type) => type.ToString().ToLowerInvariant();
}
