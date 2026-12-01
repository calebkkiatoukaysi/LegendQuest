namespace LegendQuest;

/// <summary>What a save slot on disk contains.</summary>
public enum SaveSlotState
{
    /// <summary>Nothing has been saved here.</summary>
    Empty,

    /// <summary>Has a readable game.</summary>
    Occupied,

    /// <summary>Has a file that couldn't be read. SaveSystem.LastError says why.</summary>
    Unreadable,
}
