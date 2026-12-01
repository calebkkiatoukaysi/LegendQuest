using System.Collections.Generic;

namespace LegendQuest.Combat;

/// <summary>
/// A fight's starting foes and their fight ids. BattleRoster sets up the party and guests and gets
/// the foes from here, for the game and the simulator.
/// </summary>
/// <remarks>
/// 11-combat.md §2.1. Each foe keeps its encounter slot, which only matters if it isn't already
/// standing in the room (BattleArena.FoeStart).
/// </remarks>
public static class FightRoster
{
    /// <summary>A fight's starting foes, each in its slot, with their fight ids.</summary>
    public static IReadOnlyList<CombatantSetup> Foes(EncounterDefinition encounter)
    {
        var setups = new List<CombatantSetup>();
        for (int i = 0; i < encounter.Foes.Count; i++)
        {
            EncounterFoe foe = encounter.Foes[i];
            setups.Add(CombatantSetup.ForFoe(foe, FoeId(foe, i)));
        }
        return setups;
    }

    /// <summary>A starting foe's fight id: the map npc's id, or else its stat block id and 1-based position (hollowed-footman-2).</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="index">Its 0-based index in the encounter's Foes.</param>
    public static string FoeId(EncounterFoe foe, int index) => foe.Npc ?? $"{foe.Enemy}-{index + 1}";
}
