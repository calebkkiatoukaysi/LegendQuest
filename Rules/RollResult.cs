namespace LegendQuest.Rules;

/// <summary>
/// The result of a roll: the total.
/// </summary>
public sealed class RollResult
{
    /// <summary>Dice plus bonus.</summary>
    public int Total { get; init; }
}
