using System;
using System.Collections.Generic;
using LegendQuest.Combat;
using LegendQuest.Rules;

namespace LegendQuest.Characters;

/// <summary>
/// Leveling up: giving experience, the level ups it causes, and setting a level directly.
/// </summary>
/// <remarks>
/// The numbers are in LevelTable. Like 5e, a level up raises max HP and current HP by the same
/// amount, so a hurt member stays just as hurt. No drawing here; the screens show the returned lines.
/// </remarks>
public static class Leveling
{
    /// <summary>Gives experience and levels up as many times as it reaches, up to LevelTable.MaxLevel.</summary>
    /// <remarks>At max level the XP still counts up.</remarks>
    /// <param name="member">Who gets it.</param>
    /// <param name="xp">How much. Nothing happens for 0 or less.</param>
    /// <returns>One line per level gained, like "Mira reaches level 2.".</returns>
    public static IReadOnlyList<string> Award(PartyMember member, int xp)
    {
        var lines = new List<string>();
        if (xp <= 0) return lines;

        member.Xp += xp;
        while (member.Level < LevelTable.MaxLevel && member.Xp >= LevelTable.ToNext(member.Level))
        {
            member.Xp -= LevelTable.ToNext(member.Level);
            Raise(member, member.Level + 1);
            lines.Add($"{member.Name} reaches level {member.Level}.");
        }
        return lines;
    }

    /// <summary>Gives everyone the XP for a won fight (LevelTable.FightXp, based on their own level) and levels them up.</summary>
    /// <remarks>The whole party gets it, including whoever is at camp, so nobody falls behind the levels fights are tuned for.</remarks>
    /// <param name="encounter">The fight that was won.</param>
    /// <param name="members">Who gets it.</param>
    /// <returns>One line per level gained, in order.</returns>
    public static IReadOnlyList<string> AwardFight(EncounterDefinition encounter, IEnumerable<PartyMember> members)
    {
        var lines = new List<string>();
        foreach (PartyMember member in members) lines.AddRange(Award(member, LevelTable.FightXp(encounter, member.Level)));
        return lines;
    }

    /// <summary>Sets a level directly, with no XP toward the next. Used for companions joining, old saves and the simulator.</summary>
    /// <remarks>HP changes by the same amount as max HP and stays in range.</remarks>
    /// <param name="member">Who.</param>
    /// <param name="level">The level, clamped from 1 to LevelTable.MaxLevel.</param>
    public static void SetLevel(PartyMember member, int level)
    {
        Raise(member, Math.Clamp(level, 1, LevelTable.MaxLevel));
        member.Xp = 0;
    }

    /// <summary>Changes the level, and HP by as much as max HP changes.</summary>
    private static void Raise(PartyMember member, int level)
    {
        int before = member.MaxHp;
        member.Level = level;
        member.Hp = Math.Clamp(member.Hp + member.MaxHp - before, 0, member.MaxHp);
    }
}
