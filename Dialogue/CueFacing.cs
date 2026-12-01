namespace LegendQuest.Dialogue;

/// <summary>Which way a cue turns someone: left or right, the two ways a side-on figure faces.</summary>
/// <remarks>
/// Tile map figures can also face up and down, but cues never ask for those, so a scene looks the
/// same in any room.
/// </remarks>
public enum CueFacing
{
    /// <summary>Facing left.</summary>
    Left,

    /// <summary>Facing right.</summary>
    Right,
}
