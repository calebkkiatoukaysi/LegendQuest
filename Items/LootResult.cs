using System;
using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// What a loot table dropped: some gold and some items.
/// </summary>
/// <remarks>The victory screen shows it and adds it to the party's gold and bag. Empty instead of null when there's nothing.</remarks>
public sealed class LootResult
{
    /// <summary>The gold.</summary>
    public int Gold { get; init; }

    /// <summary>Item ids, one entry per item, so two pelts appear twice.</summary>
    public IReadOnlyList<string> Items { get; init; } = Array.Empty<string>();
}
