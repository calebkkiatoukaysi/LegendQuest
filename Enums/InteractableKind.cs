namespace LegendQuest;

/// <summary>
/// Things on a map you can walk up to and use. Map files list them in [objects].
/// </summary>
public enum InteractableKind
{
    /// <summary>Opens once and gives its contents.</summary>
    Chest,

    /// <summary>Opens and stays open, unless it's locked or something else controls it.</summary>
    Door,

    /// <summary>Pulled either way to set or clear a flag that other things read.</summary>
    Lever,

    /// <summary>Has something written on it.</summary>
    Sign,

    /// <summary>A stone you can fast travel between once found.</summary>
    Waypoint,
}
