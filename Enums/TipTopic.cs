namespace LegendQuest;

/// <summary>
/// What a tutorial tip is about. HOW TO PLAY gives each one its own page, in this order.
/// </summary>
/// <remarks>Not saved, so reordering is safe. HelpScreen names each page.</remarks>
public enum TipTopic
{
    /// <summary>Walking, using things, entering places, the map and waypoints.</summary>
    Exploring,

    /// <summary>Talking, choices, dice, markers, objectives and the quest board.</summary>
    Story,

    /// <summary>Who you control, the companions, and who's waiting at camp.</summary>
    Party,

    /// <summary>Turns, moving, attacking, abilities, the Soul-Link and being Downed.</summary>
    Combat,

    /// <summary>The bag, equipping, potions and loot.</summary>
    Gear,
}
