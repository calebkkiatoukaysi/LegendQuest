namespace LegendQuest;

/// <summary>
/// How hard fights are. Set in the options and can be changed any time outside a fight.
/// DifficultyRules has what each one changes.
/// </summary>
/// <remarks>11-combat.md §6.1. Add new ones at the end.</remarks>
public enum Difficulty
{
    /// <summary>Story mode: weaker foes, more Focus, a full heal after story fights, and a way to skip a fight lost twice.</summary>
    Story,

    /// <summary>Fights as tuned. The default.</summary>
    Balanced,

    /// <summary>Tougher foes that hit more often, less Focus, and no healing between fights.</summary>
    Tactician,
}
