namespace LegendQuest;

/// <summary>
/// Whether a prop stands on the floor (sorted with people), hangs on a wall (behind everyone),
/// or lies flat on the ground (under everyone).
/// </summary>
public enum PropPlacement
{
    /// <summary>On the floor. Sorted by how far down the map its base is.</summary>
    Floor,

    /// <summary>On a wall, like a torch in a sconce. Always behind anyone on the floor.</summary>
    Wall,

    /// <summary>Flat on the ground, like a flower patch. Drawn under anyone on it, and doesn't block walking.</summary>
    Ground,
}
