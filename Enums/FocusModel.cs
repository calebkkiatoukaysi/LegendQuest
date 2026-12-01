namespace LegendQuest;

/// <summary>
/// How a class gains Focus in a fight, on top of the 1 per second everyone gets. The nine models
/// from 11-combat.md §4.1. FocusModels has the numbers.
/// </summary>
/// <remarks>Add new ones at the end.</remarks>
public enum FocusModel
{
    /// <summary>+8 per hit, +14 on a crit.</summary>
    Momentum,

    /// <summary>+5 per hit, +16 per crit, +12 when you dodge.</summary>
    Opportunist,

    /// <summary>+6 when you're hit, +10 when you block, +4 per hit.</summary>
    Bulwark,

    /// <summary>+5 per second.</summary>
    Wellspring,

    /// <summary>+3 per second, +4 per heal you land.</summary>
    Devotion,

    /// <summary>+3 per second, +2 per tick of your damage or healing over time.</summary>
    Wild,

    /// <summary>+6 per hit on a target with your curse, +2 otherwise; +1 per second.</summary>
    Pact,

    /// <summary>Starts every fight at 80; +6 per hit.</summary>
    Tempo,

    /// <summary>+4 per second; some skills also cost HP.</summary>
    Blood,
}
