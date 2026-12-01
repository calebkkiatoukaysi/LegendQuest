namespace LegendQuest;

/// <summary>
/// What kind of thing an item is. Decides where it's worn, if at all.
/// </summary>
/// <remarks>ItemDefinition.Slot maps this to an EquipmentSlot. Add new ones at the end.</remarks>
public enum ItemKind
{
    /// <summary>Held in the main hand, or a light one in the off hand.</summary>
    Weapon,

    /// <summary>Worn on the body: clothes, robes, leather, mail or plate.</summary>
    Armour,

    /// <summary>Carried in the off hand.</summary>
    Shield,

    /// <summary>A cap, helm or circlet.</summary>
    Head,

    /// <summary>Gloves or gauntlets.</summary>
    Hands,

    /// <summary>Boots.</summary>
    Feet,

    /// <summary>Worn over the shoulders.</summary>
    Cloak,

    /// <summary>Worn around the neck. Stats only, not drawn.</summary>
    Amulet,

    /// <summary>Worn on a finger. Stats only, not drawn.</summary>
    Ring,

    /// <summary>Used up: drunk or thrown.</summary>
    Consumable,

    /// <summary>Loot picked up to sell, like pelts and shards.</summary>
    Material,
}
