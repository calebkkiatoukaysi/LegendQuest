using System.Collections.Generic;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Numbers for each Focus model (11-combat.md §4.1): Focus per second, hit, crit, dodge, block,
/// being hit, heal, and over-time tick.
/// </summary>
/// <remarks>
/// Everyone also gets BaseRegen per second. A hit is one that lands (an attack that hits, or a failed
/// save against a skill's damage). A crit pays PerCrit instead of PerHit. Pact pays PerCursedHit for
/// a hit on a target with the user's Hexed (or any of their curses), and PerHit otherwise.
/// </remarks>
public static class FocusModels
{
    /// <summary>Focus everyone gets per second in a fight, before their model's.</summary>
    public const int BaseRegen = 1;

    private static readonly Dictionary<FocusModel, FocusRules> Table = new()
    {
        [FocusModel.Momentum] = new FocusRules { PerHit = 8, PerCrit = 14 },
        [FocusModel.Opportunist] = new FocusRules { PerHit = 8, PerCrit = 16, PerDodge = 12 },
        [FocusModel.Bulwark] = new FocusRules { WhenHit = 6, PerBlock = 10, PerHit = 4, PerCrit = 4 },
        [FocusModel.Wellspring] = new FocusRules { PerSecond = 5 },
        [FocusModel.Devotion] = new FocusRules { PerSecond = 3, PerHeal = 4 },
        [FocusModel.Wild] = new FocusRules { PerSecond = 3, PerTick = 2 },
        [FocusModel.Pact] = new FocusRules { PerSecond = 2, PerHit = 2, PerCrit = 2, PerCursedHit = 8 },
        [FocusModel.Tempo] = new FocusRules { PerHit = 6, PerCrit = 6 },
        [FocusModel.Blood] = new FocusRules { PerSecond = 4 },
    };

    /// <summary>A model's numbers.</summary>
    public static FocusRules Get(FocusModel model) => Table[model];
}

/// <summary>One Focus model's numbers.</summary>
public sealed record FocusRules
{
    /// <summary>Per second, on top of the base 1.</summary>
    public int PerSecond { get; init; }

    /// <summary>Per hit you land.</summary>
    public int PerHit { get; init; }

    /// <summary>Per crit, instead of PerHit.</summary>
    public int PerCrit { get; init; }

    /// <summary>When you dodge.</summary>
    public int PerDodge { get; init; }

    /// <summary>When you're hit.</summary>
    public int WhenHit { get; init; }

    /// <summary>When you block.</summary>
    public int PerBlock { get; init; }

    /// <summary>Per heal you land.</summary>
    public int PerHeal { get; init; }

    /// <summary>Per tick of your damage or healing over time.</summary>
    public int PerTick { get; init; }

    /// <summary>Per hit on a target with your curse (Pact).</summary>
    public int PerCursedHit { get; init; }
}
