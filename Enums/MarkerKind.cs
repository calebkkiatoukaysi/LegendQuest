namespace LegendQuest;

/// <summary>
/// The marker over someone with something for you, or over a place where something will happen.
/// The value is the row in markers.png, counting None.
/// </summary>
/// <remarks>
/// Yellow for quest givers, red for big story moments, like other RPGs. A conversation sets it
/// with its Marker; a trigger gets the red one with mark=yes.
/// </remarks>
public enum MarkerKind
{
    /// <summary>No marker.</summary>
    None,

    /// <summary>A gold "!": someone with a quest for you, or waiting to hear how it went.</summary>
    Quest,

    /// <summary>A red "!": something important happens here or with them.</summary>
    Event,
}
