namespace LegendQuest;

/// <summary>
/// Where an item is worn. Everyone has one of each.
/// </summary>
/// <remarks>
/// The spec's slots (6.5). Saves store each slot by name, so don't rename values. Reordering is fine.
/// </remarks>
public enum EquipmentSlot
{
    /// <summary>The weapon they attack with.</summary>
    MainHand,

    /// <summary>A shield, or a second light weapon.</summary>
    OffHand,

    /// <summary>Clothes or armor.</summary>
    Body,

    /// <summary>A cap, helm or circlet.</summary>
    Head,

    /// <summary>Gloves or gauntlets.</summary>
    Hands,

    /// <summary>Boots.</summary>
    Feet,

    /// <summary>A cloak.</summary>
    Cloak,

    /// <summary>An amulet. Not drawn.</summary>
    Amulet,

    /// <summary>A ring. Not drawn.</summary>
    Ring,
}
