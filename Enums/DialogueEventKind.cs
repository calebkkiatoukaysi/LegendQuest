namespace LegendQuest;

/// <summary>
/// Something a conversation did that the screen shows or plays. DialogueRunner returns these.
/// </summary>
public enum DialogueEventKind
{
    /// <summary>A flag was set or cleared. Nothing to show; the world updates when the conversation ends.</summary>
    Flag,

    /// <summary>A meter changed. A companion's approval shows a toast if they're in the party.</summary>
    Meter,

    /// <summary>Gold was given.</summary>
    Gold,

    /// <summary>A key item was given or taken.</summary>
    Item,

    /// <summary>The current objective changed.</summary>
    Objective,

    /// <summary>Someone joined, went to wait at camp, or left.</summary>
    Recruited,

    /// <summary>A check was rolled. The result is on the event.</summary>
    Check,

    /// <summary>The party travels to another map when the conversation ends.</summary>
    Travel,

    /// <summary>A shop opens when the conversation ends. The id is the shop's.</summary>
    Shop,

    /// <summary>A fight starts when the conversation ends. The id is the encounter's.</summary>
    Fight,

    /// <summary>A change to the current fight from an interlude: a support stood down, foes added, or a guest joining. The event's Order goes to Battle.Apply when the conversation ends.</summary>
    FightOrder,

    /// <summary>Everyone got experience. The amount is per person.</summary>
    Experience,

    /// <summary>Someone leveled up. The id is theirs and the amount is the new level. One event per level.</summary>
    LevelUp,

    /// <summary>A trainer's screen opens when the conversation ends. The id is the trainer's.</summary>
    Train,
}
