using System;
using LegendQuest.Items;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Settings for a real-time fight beyond the encounter: difficulty, story flags, who the player
/// controls, the potion bag, and the location.
/// </summary>
/// <param name="Difficulty">Sets foe HP, rolls and telegraphs, and party starting Focus (DifficultyRules).</param>
/// <param name="Flag">Checks if a story flag is set (flag-only allies, soul-bond-broken), or null for none.</param>
/// <param name="LeaderId">Fighter id the player controls, or null for the AI to control everyone (the simulator).</param>
/// <param name="Bag">The party's bag for potions, or null.</param>
public sealed record BattleRules(Difficulty Difficulty, Func<string, bool> Flag = null, string LeaderId = null, Inventory Bag = null)
{
    /// <summary>Flag that turns off the Soul-Link.</summary>
    public const string SoulBondBroken = "soul-bond-broken";

    /// <summary>True if the party AI plays like a person: 0.4 s late and picks its best choice 85% of the time (11-combat.md §9.2). The simulator turns it on.</summary>
    public bool HumanHandicap { get; init; }

    /// <summary>True if the fight is somewhere dark (underground or at night), for skills that care.</summary>
    public bool Dark { get; init; }

    /// <summary>True if the fight is outdoors, for skills that care (Broadside).</summary>
    public bool Outdoors { get; init; } = true;

    /// <summary>True if a story flag is set.</summary>
    public bool Has(string flag) => Flag is not null && Flag(flag);
}
