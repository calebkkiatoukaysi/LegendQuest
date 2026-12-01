using System.Collections.Generic;
using LegendQuest.Rules;

namespace LegendQuest.Items;

/// <summary>
/// One kind of item: its name, look, value and what it does.
/// </summary>
/// <remarks>
/// One shape for every kind, like The Black Box's ItemDefinition. Only the settings its Kind uses
/// are set; ItemCatalog rejects the rest at startup. Weapon and armor numbers are from the SRD 5.1.
/// Distances are in meters, since the combat grid uses them: a tile is 1.5 m.
/// </remarks>
public sealed class ItemDefinition
{
    /// <summary>Id used by tables, maps and saves.</summary>
    public required string Id { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>What kind of item it is. Decides its Slot.</summary>
    public required ItemKind Kind { get; init; }

    /// <summary>One or two sentences for its tooltip.</summary>
    public required string Description { get; init; }

    /// <summary>Value in gold. Shops sell it for this times their markup and buy it for half.</summary>
    public int Value { get; init; }

    /// <summary>How rare it is. Anything magic is at least Uncommon.</summary>
    public Rarity Rarity { get; init; }

    /// <summary>Which 24x24 icon in Content/Items/icons.png, counting along rows of 16 from the top left. Same as its index in ItemCatalog.</summary>
    public int Icon { get; init; }

    /// <summary>The paperdoll gear layer it draws on the wearer, or null if none.</summary>
    public string Layer { get; init; }

    /// <summary>Whether copies share one bag slot. Consumables and materials do; wearables each get their own.</summary>
    public bool Stacks { get; init; }

    /// <summary>The plain item a magic one is based on (the thornwood bow's is the shortbow), or null. Training with the base counts for this one.</summary>
    public string Base { get; init; }

    /// <summary>Weapons: simple or martial.</summary>
    public WeaponCategory Category { get; init; }

    /// <summary>Weapons: one-handed damage.</summary>
    public DiceExpression Damage { get; init; }

    /// <summary>Versatile weapons: two-handed damage. None otherwise.</summary>
    public DiceExpression VersatileDamage { get; init; }

    /// <summary>Weapons: damage type.</summary>
    public DamageType DamageType { get; init; }

    /// <summary>Weapons: special properties.</summary>
    public WeaponProperty Properties { get; init; }

    /// <summary>Weapons: reach in meters. 1.5 for melee (the next tile), 3 for Reach, or a Ranged weapon's normal range.</summary>
    public float Range { get; init; }

    /// <summary>Thrown weapons and consumables: normal throw range in meters. 0 if not thrown.</summary>
    public float ThrowRange { get; init; }

    /// <summary>Weapons: bonus to the attack roll. A +1 weapon adds 1.</summary>
    public int AttackBonus { get; init; }

    /// <summary>Bonus to damage. A +1 weapon adds 1 to its own; other worn items (the gauntlets of might) add it to every weapon attack.</summary>
    public int DamageBonus { get; init; }

    /// <summary>Weapons: extra damage of ExtraDamageType, like the ember dagger's 1d4 fire. None for most.</summary>
    public DiceExpression ExtraDamage { get; init; }

    /// <summary>Weapons: the damage type of ExtraDamage.</summary>
    public DamageType ExtraDamageType { get; init; }

    /// <summary>Body armor: how heavy it is. Decides how much Dexterity counts and who's trained in it.</summary>
    public ArmourCategory Armour { get; init; }

    /// <summary>Body armor: AC before Dexterity. 0 for anything else.</summary>
    public int BaseAc { get; init; }

    /// <summary>Body armor: max Dexterity bonus, 2 for medium and 0 for heavy, or null for no limit.</summary>
    public int? MaxDex { get; init; }

    /// <summary>Heavy armor: Strength needed, or the wearer moves 3 m less.</summary>
    public int StrengthNeeded { get; init; }

    /// <summary>Armor: whether it gives disadvantage on stealth.</summary>
    public bool StealthDisadvantage { get; init; }

    /// <summary>AC added when worn: a shield's 2, a cloak or ring of protection's 1.</summary>
    public int AcBonus { get; init; }

    /// <summary>Worn items: meters added to the wearer's speed.</summary>
    public float SpeedBonus { get; init; }

    /// <summary>Worn items: added max HP.</summary>
    public int MaxHpBonus { get; init; }

    /// <summary>Worn items: bonus to spell attack rolls, like the circlet of focus's 1.</summary>
    public int SpellAttackBonus { get; init; }

    /// <summary>Consumables: HP restored when drunk. None if it doesn't heal.</summary>
    public DiceExpression Heals { get; init; }

    /// <summary>Consumables: damage where it lands when thrown, out to ThrowRange. None if not thrown.</summary>
    public DiceExpression ThrownDamage { get; init; }

    /// <summary>Thrown consumables: the damage type of ThrownDamage.</summary>
    public DamageType ThrownDamageType { get; init; }

    /// <summary>Consumables: Focus restored when drunk in a fight, capped at the max (an elixir's 30). 0 for most. Focus only exists in fights, so it can't be drunk outside one.</summary>
    public int FocusRestored { get; init; }

    /// <summary>Where it's worn, based on Kind: weapon in the main hand, shield in the off hand, armor on the body, and so on. Null if not worn.</summary>
    /// <remarks>A light weapon can also go in the off hand. Fits says where it can go, SlotOn says where it should.</remarks>
    public EquipmentSlot? Slot => Kind switch
    {
        ItemKind.Weapon => EquipmentSlot.MainHand,
        ItemKind.Shield => EquipmentSlot.OffHand,
        ItemKind.Armour => EquipmentSlot.Body,
        ItemKind.Head => EquipmentSlot.Head,
        ItemKind.Hands => EquipmentSlot.Hands,
        ItemKind.Feet => EquipmentSlot.Feet,
        ItemKind.Cloak => EquipmentSlot.Cloak,
        ItemKind.Amulet => EquipmentSlot.Amulet,
        ItemKind.Ring => EquipmentSlot.Ring,
        _ => null,
    };

    /// <summary>Whether it has a weapon property, or all of several.</summary>
    public bool Has(WeaponProperty property) => (Properties & property) == property;

    /// <summary>Whether it can go in a slot: its own, or the off hand for a light weapon.</summary>
    public bool Fits(EquipmentSlot slot) =>
        slot == Slot || slot == EquipmentSlot.OffHand && Kind == ItemKind.Weapon && Has(WeaponProperty.Light);

    /// <summary>Where it goes given the current gear. This is where clicking it in the bag puts it.</summary>
    /// <remarks>
    /// Its own slot, except a light weapon goes in the off hand when the main hand is full and the
    /// off hand is empty, so a second dagger is added instead of swapped. Not next to a two-handed
    /// weapon though; then it takes the main hand.
    /// </remarks>
    /// <param name="worn">Current gear by slot, as item ids.</param>
    /// <returns>The slot, or null if it isn't worn.</returns>
    public EquipmentSlot? SlotOn(IReadOnlyDictionary<EquipmentSlot, string> worn)
    {
        if (Slot != EquipmentSlot.MainHand || !Fits(EquipmentSlot.OffHand)) return Slot;
        if (!worn.TryGetValue(EquipmentSlot.MainHand, out string main) || worn.ContainsKey(EquipmentSlot.OffHand)) return EquipmentSlot.MainHand;
        return ItemCatalog.Get(main).Has(WeaponProperty.TwoHanded) ? EquipmentSlot.MainHand : EquipmentSlot.OffHand;
    }
}
