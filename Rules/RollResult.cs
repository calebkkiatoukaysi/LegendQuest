namespace LegendQuest.Rules;

/// <summary>
/// How a roll went: the total.
/// </summary>
public sealed class RollResult
{
    /// <summary>The dice and the bonus, added up.</summary>
    public int Total { get; init; }
}
