using System;
using System.Collections.Generic;

namespace LegendQuest.Story;

/// <summary>
/// A few lines said in speech bubbles while you keep walking: the party chatting, or two people
/// on the map talking. Flags decide when it can play.
/// </summary>
/// <remarks>
/// A map trigger names one with bark=, and walking into it plays the lines without stopping you.
/// It doesn't change the game. The flags just pick the right moment, so one spot can say one thing
/// before the Red Gulls and another after. A roaming banter has no trigger: it plays once you've
/// walked a while in quiet and everyone with a line is in the party.
/// </remarks>
public sealed class Banter
{
    /// <summary>Its id. Map triggers use this.</summary>
    public required string Id { get; init; }

    /// <summary>Every line, in order.</summary>
    public required IReadOnlyList<BanterLine> Lines { get; init; }

    /// <summary>Flags that must all be set for it to play.</summary>
    public IReadOnlyList<string> Needs { get; init; } = Array.Empty<string>();

    /// <summary>Flags that stop it from playing if any are set.</summary>
    public IReadOnlyList<string> Unless { get; init; } = Array.Empty<string>();

    /// <summary>Whether it's a party banter that plays on its own while walking (once, and only if everyone with a line is in the party).</summary>
    public bool Roaming { get; init; }

    /// <summary>Whether it can play: all of Needs set and none of Unless.</summary>
    public bool CanPlay(ISet<string> flags)
    {
        foreach (string flag in Needs)
            if (!flags.Contains(flag)) return false;
        foreach (string flag in Unless)
            if (flags.Contains(flag)) return false;
        return true;
    }
}
