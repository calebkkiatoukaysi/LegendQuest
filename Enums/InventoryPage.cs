namespace LegendQuest;

/// <summary>
/// Which page the inventory's right panel shows. The member and their gear stay on the left.
/// </summary>
public enum InventoryPage
{
    /// <summary>The party bag, gold and key items. I opens it.</summary>
    Bag,

    /// <summary>The character sheet: scores, saves, attacks and abilities. C opens it.</summary>
    Character,
}
