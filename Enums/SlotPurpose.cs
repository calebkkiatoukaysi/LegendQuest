namespace LegendQuest;

/// <summary>
/// Why the save slots are open. Decides which slots can be picked.
/// </summary>
public enum SlotPurpose
{
    /// <summary>Picking where a new game saves. Only the numbered slots, and a full one asks first.</summary>
    NewGame,

    /// <summary>Picking a game to continue. Any slot with a game, including the quicksave and autosave.</summary>
    Load,
}
