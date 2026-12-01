namespace LegendQuest;

/// <summary>
/// Which way someone is facing. The value is the row on their sprite sheet.
/// </summary>
/// <remarks>
/// Same order as The Black Box (down, left, right, up) so the sheets match. Saves store it by
/// name, so the order only matters for the sheets.
/// </remarks>
public enum Direction
{
    /// <summary>Facing the screen.</summary>
    Down,

    /// <summary>Facing left.</summary>
    Left,

    /// <summary>Facing right.</summary>
    Right,

    /// <summary>Facing away from the screen.</summary>
    Up,
}
