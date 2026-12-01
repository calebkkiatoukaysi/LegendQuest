namespace LegendQuest;

/// <summary>
/// What kind of thing the keyboard cursor is on in the inventory.
/// </summary>
public enum InventorySpot
{
    /// <summary>One of the equipment slots around the selected member.</summary>
    Slot,

    /// <summary>A place in the bag.</summary>
    Bag,

    /// <summary>One of the key items under the bag.</summary>
    KeyItem,
}
