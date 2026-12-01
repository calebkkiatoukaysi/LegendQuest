using System;
using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// Loot dropped by the story's foes, plus what the Old Crown Vault holds.
/// </summary>
/// <remarks>
/// One table per enemy, named after it, so an EnemyDefinition's LootTable is usually its own id;
/// old-crown-vault is for the vault fight as a whole. Wolves drop pelts, the Hollowed a few coins
/// and sometimes a black crystal shard, the Red Gulls thug gear, and bosses something good: the
/// Thornmother drops the bow grown from her den, and the vault has gold and the Sunsteel Blade.
/// Kael's duel gives nothing, since you don't loot a friend.
/// </remarks>
public static class LootTableCatalog
{
    private static readonly LootTable[] Table =
    {
        // The Prologue sea-wraiths: a few coins.
        new() { Id = "sea-wraith", GoldMin = 0, GoldMax = 3 },

        // The Red Gulls on the docks, and Bosun Grell.
        new()
        {
            Id = "red-gull-thug", GoldMin = 3, GoldMax = 8, Rolls = 1,
            Drops = new[] { (LootTable.Nothing, 4), ("dagger", 1), (ItemCatalog.HealingPotion, 1) },
        },
        new()
        {
            Id = "bosun-grell", GoldMin = 15, GoldMax = 25, Rolls = 2,
            Drops = new[] { ("scimitar", 1), (ItemCatalog.HealingPotion, 2), ("alchemists-fire", 1) },
        },

        // The Mirewood: gloomfang wolves, and the Thornmother in her den.
        new()
        {
            Id = "gloomfang", Rolls = 1,
            Drops = new[] { ("wolf-pelt", 3), (LootTable.Nothing, 1) },
        },
        new() { Id = "thornmother", Always = new[] { "thornwood-bow", "black-crystal-shard" } },

        // The Hollowed: a few coins, sometimes a shard, and whatever each one carries.
        new()
        {
            Id = "hollowed-footman", GoldMin = 1, GoldMax = 6, Rolls = 1,
            Drops = new[] { (LootTable.Nothing, 6), ("black-crystal-shard", 1), (ItemCatalog.HealingPotion, 1) },
        },
        new()
        {
            Id = "hollowed-hexer", GoldMin = 2, GoldMax = 8, Rolls = 1,
            Drops = new[] { (LootTable.Nothing, 5), ("black-crystal-shard", 2), ("elixir-of-focus", 1) },
        },
        new()
        {
            Id = "hollowed-sapper", GoldMin = 1, GoldMax = 6, Rolls = 1,
            Drops = new[] { (LootTable.Nothing, 5), ("black-crystal-shard", 1), ("alchemists-fire", 2) },
        },
        new()
        {
            Id = "sapper-chief", GoldMin = 10, GoldMax = 20, Rolls = 1, Always = new[] { "alchemists-fire" },
            Drops = new[] { ("black-crystal-shard", 2), ("greater-healing-potion", 1) },
        },

        // The Old Crown Vault: gold leaf from the constructs, and the vault's treasure for the fight there.
        new() { Id = "vault-construct", GoldMin = 5, GoldMax = 15 },
        new()
        {
            Id = "old-crown-vault", GoldMin = 40, GoldMax = 60, Rolls = 1, Always = new[] { "sunsteel-blade" },
            Drops = new[] { (ItemCatalog.HealingPotion, 2), ("greater-healing-potion", 1) },
        },
    };

    private static readonly Dictionary<string, LootTable> ById = new();

    /// <summary>Indexes the table and checks every row.</summary>
    /// <remarks>Throws on purpose, so a loot table with a missing item shows up at startup.</remarks>
    static LootTableCatalog()
    {
        foreach (LootTable table in Table)
        {
            if (Problem(table) is string problem) throw new InvalidOperationException($"Loot table {table.Id} {problem}.");
            if (!ById.TryAdd(table.Id, table)) throw new InvalidOperationException($"Two loot tables are called {table.Id}.");
        }
    }

    /// <summary>Every loot table. Reading it checks the table, which the game does at startup.</summary>
    public static IEnumerable<LootTable> All => ById.Values;

    /// <summary>Whether a loot table with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>Gets one loot table. The id must exist.</summary>
    public static LootTable Get(string id) => ById[id];

    /// <summary>What's wrong with a row, or null if nothing.</summary>
    private static string Problem(LootTable table)
    {
        if (table.GoldMin < 0 || table.GoldMax < table.GoldMin) return $"gives {table.GoldMin} to {table.GoldMax} gold";
        if (table.Rolls < 0) return $"draws {table.Rolls} times";
        if (table.Rolls > 0 != table.Drops.Count > 0) return "has to have drops if and only if it draws";
        if (table.GoldMax == 0 && table.Rolls == 0 && table.Always.Count == 0) return "never gives anything";

        foreach ((string item, int weight) in table.Drops)
        {
            if (weight < 1) return $"weights a drop {weight}, and a weight's from 1 up";
            if (item != LootTable.Nothing && !ItemCatalog.Exists(item)) return $"drops {item}, which isn't an item";
        }

        foreach (string item in table.Always)
            if (!ItemCatalog.Exists(item)) return $"always gives {item}, which isn't an item";

        return null;
    }
}
