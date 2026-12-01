using System;
using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// What a foe or fight can drop: gold in a range, guaranteed items, and a few weighted draws.
/// </summary>
/// <remarks>
/// Each draw picks one of Drops weighted by chance. A Nothing drop is an empty draw, which is how a
/// Hollowed only sometimes has a shard. Takes a Random, so a seeded one gives the same loot every time.
/// </remarks>
public sealed class LootTable
{
    /// <summary>An empty drop. Give it weight to make the others rarer.</summary>
    public const string Nothing = null;

    /// <summary>Id used by encounters and enemies.</summary>
    public required string Id { get; init; }

    /// <summary>Possible draws with weights. Weight 3 comes up three times as often as weight 1.</summary>
    public IReadOnlyList<(string Item, int Weight)> Drops { get; init; } = Array.Empty<(string, int)>();

    /// <summary>How many draws from Drops.</summary>
    public int Rolls { get; init; }

    /// <summary>Minimum gold.</summary>
    public int GoldMin { get; init; }

    /// <summary>Maximum gold.</summary>
    public int GoldMax { get; init; }

    /// <summary>Items always given on top of the draws, by id. Like a boss's prize.</summary>
    public IReadOnlyList<string> Always { get; init; } = Array.Empty<string>();

    /// <summary>Rolls the loot.</summary>
    /// <param name="random">Source of the rolls.</param>
    /// <returns>The gold, then Always and the drawn items, in that order.</returns>
    public LootResult Roll(Random random)
    {
        int totalWeight = 0;
        foreach ((_, int weight) in Drops) totalWeight += weight;

        var items = new List<string>(Always);
        for (int draw = 0; draw < Rolls; draw++)
        {
            int pick = random.Next(totalWeight);
            foreach ((string item, int weight) in Drops)
            {
                if (pick < weight)
                {
                    if (item != Nothing) items.Add(item);
                    break;
                }
                pick -= weight;
            }
        }

        return new LootResult { Gold = random.Next(GoldMin, GoldMax + 1), Items = items };
    }
}
