using System;
using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Rules;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Who starts a real-time fight: the party (minus anyone sitting out), guests whose flag is set (at
/// their story level), and the encounter's starting foes.
/// </summary>
/// <remarks>
/// Waves, supports and late guests are part of the encounter script, which Battle runs. The screen
/// passes positions (CombatantSetup.At) when it has the room; otherwise the arena places everyone.
/// </remarks>
public static class BattleRoster
{
    /// <summary>The setups for a fight in the order Battle expects: party, guests, foes.</summary>
    /// <param name="encounter">The fight.</param>
    /// <param name="party">The party, leader first. In a solo fight only the first one fights.</param>
    /// <param name="flag">Checks if a story flag is set, or null for none.</param>
    public static List<CombatantSetup> Build(EncounterDefinition encounter, IReadOnlyList<PartyMember> party, Func<string, bool> flag = null)
    {
        var setups = new List<CombatantSetup>();
        var here = new HashSet<string>(StringComparer.Ordinal);
        foreach (PartyMember member in party)
        {
            if (encounter.Alone && setups.Count > 0) break;
            if (member is null || Contains(encounter.SitsOut, member.Id) || !here.Add(member.Id)) continue;
            setups.Add(CombatantSetup.ForMember(member));
        }

        int level = LevelTable.Expected(encounter);
        foreach (EncounterGuest guest in encounter.Guests)
        {
            if (guest.When is not null && (flag is null || !flag(guest.When))) continue;
            if (!here.Add(guest.Id)) continue;
            CombatantSetup setup = CombatantSetup.ForGuest(guest);
            if (setup.Member is PartyMember companion)
            {
                Leveling.SetLevel(companion, Math.Max(companion.Level, level));
                companion.Hp = companion.MaxHp;
            }
            setups.Add(setup);
        }

        setups.AddRange(FightRoster.Foes(encounter));
        return setups;
    }

    /// <summary>True if a list of ids contains one.</summary>
    private static bool Contains(IReadOnlyList<string> list, string id)
    {
        foreach (string each in list)
            if (each == id) return true;
        return false;
    }
}
