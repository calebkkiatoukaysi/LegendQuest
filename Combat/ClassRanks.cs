using System;
using System.Collections.Generic;
using LegendQuest.Characters;

namespace LegendQuest.Combat;

/// <summary>
/// Class ranks: CP needed per rank, CP per fight, each companion's starting rank, and what ranks unlock.
/// </summary>
/// <remarks>
/// See 10-classes.md §1.3 and §6, and 11-combat.md §4.5. Only the equipped class earns CP.
/// Each person keeps their own points per class (PartyMember.ClassPoints). With no points saved
/// for their own class they're at their joining rank, so companions need nothing set.
/// </remarks>
public static class ClassRanks
{
    /// <summary>The highest rank.</summary>
    public const int MaxRank = 10;

    /// <summary>CP for a random fight.</summary>
    public const int RandomFight = 15;

    /// <summary>CP for a story fight.</summary>
    public const int StoryFight = 35;

    /// <summary>
    /// CP for the tutorial at sea. It's exactly rank 2, so you land with your second skill.
    /// There's no random fight before the docks, and the Red Gulls are tuned for rank 2
    /// (at rank 1 a Shadowstep wins about 1 in 5 on Balanced).
    /// </summary>
    public const int TutorialFight = 40;

    /// <summary>CP for a mini-boss, boss or the Sovereign.</summary>
    public const int BossFight = 80;

    /// <summary>CP for a class trial.</summary>
    public const int Trial = 60;

    /// <summary>The rank each slot opens at. Auto and skill 1 open at rank 1.</summary>
    public const int Skill2Rank = 2, Skill3Rank = 3, PassiveRank = 4, UltimateRank = 5, ToHitRank = 6, FocusRank = 7, DcRank = 8, PowerRank = 9, LastPassiveRank = 10;

    /// <summary>CP total at the start of each rank, rank 1 first (10-classes.md §1.3).</summary>
    private static readonly int[] RankStarts = { 0, 40, 120, 240, 400, 600, 850, 1150, 1500, 2000 };

    /// <summary>Each companion's starting rank in their own class (10-classes.md §6). The hero and the Soul-Bound start at 1.</summary>
    private static readonly Dictionary<string, int> Joining = new(StringComparer.Ordinal)
    {
        ["sera"] = 3,
        ["mira"] = 3,
        ["kael"] = 3,
        ["brannock"] = 4,
        ["valencia"] = 4,
        ["elara"] = 5,
    };

    /// <summary>When true, all skills, the ultimate and both passives are open from rank 1. Rank still raises to-hit, focus, DC and power.</summary>
    public const bool AllAbilitiesOpen = true;

    /// <summary>The rank an ability actually opens at. Always 1 while AllAbilitiesOpen is on.</summary>
    /// <param name="rank">The rank the rules give it (Skill2Rank, UltimateRank...).</param>
    public static int Opens(int rank) => AllAbilitiesOpen ? 1 : rank;

    /// <summary>The rank for a CP total.</summary>
    public static int RankOf(int points)
    {
        int rank = 1;
        for (int i = 1; i < RankStarts.Length; i++)
            if (points >= RankStarts[i]) rank = i + 1;
        return rank;
    }

    /// <summary>The CP total a rank starts at.</summary>
    /// <param name="rank">The rank, 1 to 10.</param>
    public static int PointsFor(int rank) => RankStarts[Math.Clamp(rank, 1, MaxRank) - 1];

    /// <summary>CP for a kind of fight.</summary>
    public static int Award(EncounterKind kind) => kind switch
    {
        EncounterKind.Random => RandomFight,
        EncounterKind.Tutorial => TutorialFight,
        EncounterKind.MiniBoss or EncounterKind.Boss or EncounterKind.Sovereign => BossFight,
        EncounterKind.Trial => Trial,
        _ => StoryFight,
    };

    /// <summary>The rank someone starts at in their class when they join.</summary>
    /// <param name="originId">Their origin id.</param>
    public static int JoiningRank(string originId) => originId is not null && Joining.TryGetValue(originId, out int rank) ? rank : 1;

    /// <summary>Adds a fight's CP to everyone's equipped class.</summary>
    /// <param name="kind">The kind of fight won.</param>
    /// <param name="members">Who fought it.</param>
    /// <returns>A line for each rank gained ("SERA: Wildcaller rank 4").</returns>
    public static IReadOnlyList<string> AwardFight(EncounterKind kind, IEnumerable<PartyMember> members)
    {
        var lines = new List<string>();
        foreach (PartyMember member in members)
        {
            int before = member.Rank;
            member.AddClassPoints(Award(kind));
            if (member.Rank > before) lines.Add($"{member.Name.ToUpperInvariant()}: {Rules.ClassCatalog.Get(member.Class).Name} rank {member.Rank}");
        }
        return lines;
    }

    /// <summary>
    /// The rank a class would have by this encounter, for the simulator. Adds the CP of every earlier
    /// story fight (plus one random fight each) to the joining rank.
    /// </summary>
    public static int ExpectedRank(EncounterDefinition encounter, string originId)
    {
        if (encounter.Kind == EncounterKind.Trial) return 1;
        int points = PointsFor(JoiningRank(originId));
        foreach (EncounterDefinition before in EncounterCatalog.All)
        {
            if (before.Id == encounter.Id) break;
            if (before.Kind == EncounterKind.Trial) continue;
            points += Award(before.Kind) + RandomFight;
        }
        return RankOf(points);
    }

    /// <summary>
    /// Rebuilds someone's class CP from the story flags, for saves from before ranks existed.
    /// Counts the same way as ExpectedRank, using each fight's Victory flag.
    /// </summary>
    public static int PointsFromStory(string originId, ISet<string> flags)
    {
        int points = PointsFor(JoiningRank(originId));
        foreach (EncounterDefinition fight in EncounterCatalog.All)
            if (fight.Kind != EncounterKind.Trial && fight.Victory is string won && flags.Contains(won)) points += Award(fight.Kind) + RandomFight;
        return points;
    }
}
