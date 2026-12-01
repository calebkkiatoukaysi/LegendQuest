namespace LegendQuest;

/// <summary>
/// Where a room's exit is: off one end of the floor, or a stair up or down somewhere along it.
/// </summary>
public enum ExitSide
{
    /// <summary>Off the left end of the room.</summary>
    West,

    /// <summary>Off the right end of the room.</summary>
    East,

    /// <summary>A stair up, at an x along the floor.</summary>
    Up,

    /// <summary>A stair down, at an x along the floor.</summary>
    Down,
}
