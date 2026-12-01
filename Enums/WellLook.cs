namespace LegendQuest;

/// <summary>
/// How an item's slot background (the well) is drawn.
/// </summary>
/// <remarks>Same order as the first three cells of Content/Items/slots.png.</remarks>
public enum WellLook
{
    /// <summary>Normal.</summary>
    Plain,

    /// <summary>Under the mouse or keyboard cursor: a bronze edge.</summary>
    Hover,

    /// <summary>Highlighted in gold: the slot the selected item would go into.</summary>
    Picked,
}
