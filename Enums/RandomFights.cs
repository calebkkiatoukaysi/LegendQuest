namespace LegendQuest;

/// <summary>
/// How random road fights work, by difficulty (DifficultyRules.Random). A stub until random
/// fights come in with M10.
/// </summary>
/// <remarks>Add new ones at the end.</remarks>
public enum RandomFights
{
    /// <summary>Can be turned off in the options. Off by default.</summary>
    Optional,

    /// <summary>Always on.</summary>
    On,

    /// <summary>Always on, and ambushes are twice as likely.</summary>
    MoreAmbushes,
}
