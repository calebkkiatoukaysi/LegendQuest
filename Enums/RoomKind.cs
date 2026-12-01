namespace LegendQuest;

/// <summary>
/// What kind of place a room is, which decides how it's drawn. Set in zone files with kind =.
/// </summary>
public enum RoomKind
{
    /// <summary>Outdoors or similar: a sky, a far layer and parallax behind the buildings.</summary>
    Street,

    /// <summary>Indoors: no sky, far layer or parallax, and the tile strip is both the back wall and the floor.</summary>
    Interior,
}
