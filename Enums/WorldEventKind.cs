namespace LegendQuest;

/// <summary>
/// Something that happened on a map, as WorldState reports it. The map screen picks the sound
/// from this, like The Black Box's table did for a round's lines.
/// </summary>
public enum WorldEventKind
{
    /// <summary>A chest was opened. If it was empty, the line says so.</summary>
    ChestOpened,

    /// <summary>Gold taken from a chest. The line says how much.</summary>
    GoldTaken,

    /// <summary>Items taken from a chest into the party bag. The line names them.</summary>
    ItemsTaken,

    /// <summary>A door opened.</summary>
    DoorOpened,

    /// <summary>Tried a locked door.</summary>
    DoorLocked,

    /// <summary>Tried by hand a door that something else controls.</summary>
    DoorStuck,

    /// <summary>A lever was pulled either way.</summary>
    LeverPulled,

    /// <summary>A sign was read. The line is its text.</summary>
    SignRead,

    /// <summary>A waypoint was used for the first time.</summary>
    WaypointFound,

    /// <summary>Used a waypoint that was already found. Opens the map to travel from it.</summary>
    WaypointUsed,

    /// <summary>A trigger fired with a message.</summary>
    TriggerSaid,

    /// <summary>A trigger fired that starts a conversation. The text is the conversation id.</summary>
    TriggerTalked,
}
