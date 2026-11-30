namespace LegendQuest;

/// <summary>
/// What sort of fight an encounter is: which win rate the simulator holds it to, and what it's
/// worth.
/// </summary>
/// <remarks>11-combat.md §6.2's kinds. New ones go on the end.</remarks>
public enum EncounterKind
{
    /// <summary>A fight the story brings.</summary>
    Story,

    /// <summary>The first fight: the tips play, and it's tuned so nobody loses it.</summary>
    Tutorial,

    /// <summary>A fight met on the road, not written into the story.</summary>
    Random,

    /// <summary>A strong foe partway through a chapter.</summary>
    MiniBoss,

    /// <summary>A chapter's or an act's boss: its own song.</summary>
    Boss,

    /// <summary>The last fight.</summary>
    Sovereign,

    /// <summary>A class trial (10-classes.md §4.3): fought alone by whoever's learning the class, worth a trial's class points, and never game over. Not part of the story's run of fights.</summary>
    Trial,
}
