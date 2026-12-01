namespace LegendQuest.Items;

/// <summary>
/// One bag entry: an item and how many.
/// </summary>
/// <remarks>
/// Plain settable properties so it saves as-is. Stackable items have one entry no matter how many;
/// anything else has one entry each with a count of 1, so each sword gets its own grid slot.
/// Inventory keeps it that way.
/// </remarks>
public sealed class ItemStack
{
    /// <summary>The item's ItemCatalog id.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>How many.</summary>
    public int Count { get; set; }
}
