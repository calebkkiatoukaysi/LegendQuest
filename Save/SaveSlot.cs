using System;
using System.Globalization;
using LegendQuest.World;

namespace LegendQuest.Save;

/// <summary>
/// One slot as the save slots screen shows it: its index, what's in it, and its summary line.
/// </summary>
/// <remarks>The screen never touches the disk. It gets these from SaveSystem and draws them.</remarks>
public class SaveSlot
{
    /// <summary>Slot index, 0 to SaveSystem.SlotCount - 1. The last two are the quicksave and autosave.</summary>
    public int Index { get; init; }

    /// <summary>What state the slot is in.</summary>
    public SaveSlotState State { get; init; }

    /// <summary>The saved game, or null unless State is Occupied.</summary>
    public SaveData Data { get; init; }

    /// <summary>Whether there's a game here to load or erase.</summary>
    public bool HasGame => State == SaveSlotState.Occupied;

    /// <summary>The slot's name: a numeral for manual slots, or quicksave/autosave for the other two.</summary>
    public string Name => Index switch
    {
        SaveSystem.QuickSlot => "QUICKSAVE",
        SaveSystem.AutoSlot => "AUTOSAVE",
        _ => "SLOT " + Numeral(Index + 1),
    };

    /// <summary>The line under the slot's name: what's in it, or why there's nothing to load.</summary>
    public string Summary => State switch
    {
        SaveSlotState.Occupied =>
            string.Format(CultureInfo.InvariantCulture, "{0}  ·  {1}  ·  {2}",
                Where().ToUpperInvariant(), Clock(Data.Playtime),
                Data.SavedUtc.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant()),

        // Plain wording on purpose. A corrupt slot should just tell the player.
        SaveSlotState.Unreadable => "UNREADABLE  ·  ERASE TO REUSE",

        _ => "EMPTY",
    };

    /// <summary>Where the game is: the zone, plus the room if the zone has more than one (Saltwind Docks  ·  The Harbourside).</summary>
    /// <remarks>Loading the slot already checked both exist.</remarks>
    private string Where()
    {
        ZoneDefinition zone = ZoneCatalog.Get(Data.ZoneId);
        return zone.Rooms.Count > 1 ? zone.Name + "  ·  " + zone.Room(Data.RoomId).Name : zone.Name;
    }

    /// <summary>Formats playtime as hours and minutes.</summary>
    private static string Clock(TimeSpan time) =>
        string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", (int)time.TotalHours, time.Minutes);

    /// <summary>Roman numerals for 1 to 3, the numbered slots.</summary>
    private static string Numeral(int value) => value switch
    {
        1 => "I",
        2 => "II",
        3 => "III",
        _ => value.ToString(CultureInfo.InvariantCulture),
    };
}
