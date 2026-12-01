using System.Collections.Generic;

namespace LegendQuest.World;

/// <summary>
/// When something on a map is there: only after a flag is set, only until one is, or always.
/// </summary>
/// <remarks>
/// Lets one map show story progress: the Red Gulls on the docks until they're beaten, the Watch only
/// after. One map file instead of a copy for each state.
/// </remarks>
/// <param name="When">A flag that must be set for it to appear, or null.</param>
/// <param name="Unless">A flag that removes it once set, or null.</param>
public readonly record struct MapPresence(string When, string Unless)
{
    /// <summary>Always there.</summary>
    public static MapPresence Always => new(null, null);

    /// <summary>Whether it's there with these flags set.</summary>
    public bool Holds(ISet<string> flags) =>
        (When is null || flags.Contains(When)) && (Unless is null || !flags.Contains(Unless));
}
