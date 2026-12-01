namespace LegendQuest;

/// <summary>
/// What kind of fight an encounter is. Sets the simulator's target win rate and the rewards.
/// </summary>
/// <remarks>The kinds from 11-combat.md §6.2. Add new ones at the end.</remarks>
public enum EncounterKind
{
    /// <summary>A story fight.</summary>
    Story,

    /// <summary>The first fight: tips play, and it's tuned so nobody loses.</summary>
    Tutorial,

    /// <summary>A random fight on the road, not part of the story.</summary>
    Random,

    /// <summary>A strong foe partway through a chapter.</summary>
    MiniBoss,

    /// <summary>A chapter or act boss. Has its own music.</summary>
    Boss,

    /// <summary>The last fight.</summary>
    Sovereign,

    /// <summary>A class trial (10-classes.md §4.3): fought alone by whoever is learning the class, gives trial class points, and never ends the game. Not part of the story's fights.</summary>
    Trial,
}
