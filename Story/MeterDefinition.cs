namespace LegendQuest.Story;

/// <summary>A story meter: its start value, its range, and which companion's approval it is, if any.</summary>
/// <param name="Id">Id used by the scripts and the save.</param>
/// <param name="Start">Value in a new game.</param>
/// <param name="Min">Lowest value.</param>
/// <param name="Max">Highest value.</param>
/// <param name="Companion">The companion's origin id for the "approves" toast, or null for a hidden meter or one that isn't anyone's.</param>
public sealed record MeterDefinition(string Id, int Start, int Min, int Max, string Companion);
