namespace LegendQuest;

/// <summary>
/// Who a support's ability hits at the end of a round.
/// </summary>
/// <remarks>Add new ones at the end.</remarks>
public enum SupportTarget
{
    /// <summary>Nobody: a story-only figure with no ability (Sera at the crystal).</summary>
    None,

    /// <summary>One random standing foe.</summary>
    RandomFoe,

    /// <summary>The foe the ability names, while it's standing.</summary>
    Foe,

    /// <summary>Everyone in one foe row.</summary>
    FoeRow,

    /// <summary>Every standing foe.</summary>
    AllFoes,

    /// <summary>Everyone standing in the party's front row.</summary>
    YourFrontRow,

    /// <summary>Everyone standing on the party's side.</summary>
    AllAllies,
}
