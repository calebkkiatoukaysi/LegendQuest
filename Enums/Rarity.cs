namespace LegendQuest;

/// <summary>
/// How rare an item is. Anything magic is at least Uncommon. The icons show it with a glint.
/// </summary>
/// <remarks>The DMG's scale goes higher, but Act 1 doesn't need it. Add new ones at the end.</remarks>
public enum Rarity
{
    /// <summary>Sold everywhere.</summary>
    Common,

    /// <summary>Magic, or well made.</summary>
    Uncommon,

    /// <summary>Close to one of a kind.</summary>
    Rare,
}
