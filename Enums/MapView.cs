namespace LegendQuest;

/// <summary>
/// Which of the two maps the map screen or zone map shows.
/// </summary>
public enum MapView
{
    /// <summary>The current map, as much as you've seen. On the zone map, the zone's rooms.</summary>
    Here,

    /// <summary>Every place you've visited, and the roads between them.</summary>
    World,
}
