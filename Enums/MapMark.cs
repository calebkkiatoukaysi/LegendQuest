namespace LegendQuest;

/// <summary>
/// The marks on map-marks.png, in the order they're drawn there.
/// </summary>
/// <remarks>The map screen uses all of them. The walking map uses the dot and the ring for the path you're about to take.</remarks>
public enum MapMark
{
    /// <summary>A place you've visited, on the world map.</summary>
    Place,

    /// <summary>A place you know about but haven't visited.</summary>
    Unknown,

    /// <summary>The ring around where you are, or where a path ends.</summary>
    Here,

    /// <summary>A waypoint stone.</summary>
    Waypoint,

    /// <summary>The brackets around the place picked to travel to.</summary>
    Selected,

    /// <summary>You, on the local map.</summary>
    You,

    /// <summary>One dot of a road or path.</summary>
    Dot,
}
