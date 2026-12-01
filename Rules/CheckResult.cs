using System.Collections.Generic;

namespace LegendQuest.Rules;

/// <summary>
/// The result of a check: the d20s rolled, the one kept, each modifier and its source, the total,
/// the DC, and whether it passed.
/// </summary>
/// <remarks>Has everything the on-screen dice show, so the overlay just draws this and never rolls.</remarks>
public sealed class CheckResult
{
    /// <summary>What the check was for, as shown on screen: PERSUADE, INTIMIDATE.</summary>
    public required string Label { get; init; }

    /// <summary>The d20s rolled: one, or two with advantage or disadvantage.</summary>
    public required IReadOnlyList<int> Rolls { get; init; }

    /// <summary>The d20 that counts.</summary>
    public required int Kept { get; init; }

    /// <summary>Each modifier added, with its source.</summary>
    public required IReadOnlyList<(string Source, int Amount)> Modifiers { get; init; }

    /// <summary>The number to meet or beat.</summary>
    public required int Dc { get; init; }

    /// <summary>Whether it was rolled with advantage.</summary>
    public required bool Advantage { get; init; }

    /// <summary>The kept roll plus every modifier.</summary>
    public int Total
    {
        get
        {
            int total = Kept;
            foreach ((_, int amount) in Modifiers) total += amount;
            return total;
        }
    }

    /// <summary>Whether the total meets the DC. A natural 20 always passes and a natural 1 always fails, like 5e attacks.</summary>
    public bool Success => Kept == AbilityCheck.Sides || Kept != 1 && Total >= Dc;
}
