namespace LegendQuest;

/// <summary>
/// Fighting poses a walker can show: the action columns of the paperdoll and creature sheets.
/// </summary>
/// <remarks>
/// In sheet column order after the walk frames, so each pose's column is the walk frame count plus
/// its value: wind-up is column 5, downed is column 9. None means normal walking or standing.
/// </remarks>
public enum WalkerPose
{
    /// <summary>No pose: standing or walking.</summary>
    None,

    /// <summary>Pulling back before a hit: column 5.</summary>
    WindUp,

    /// <summary>The hit landing, lunging forward: column 6.</summary>
    Strike,

    /// <summary>Raising and opening the hands for a spell: column 7.</summary>
    Cast,

    /// <summary>Flinching from a hit: column 8.</summary>
    Hurt,

    /// <summary>Lying on the ground, feet at the anchor: column 9.</summary>
    Downed,
}
