namespace LegendQuest;

/// <summary>
/// How a d20 is rolled: once, or twice keeping the higher or lower.
/// </summary>
/// <remarks>
/// From the SRD 5.1. Any advantage plus any disadvantage cancel out to a normal roll, no matter
/// how many of each. AttackMath.Combine handles that.
/// </remarks>
public enum Advantage
{
    /// <summary>One d20.</summary>
    Normal,

    /// <summary>Two d20s, keeping the higher.</summary>
    Advantage,

    /// <summary>Two d20s, keeping the lower.</summary>
    Disadvantage,
}
