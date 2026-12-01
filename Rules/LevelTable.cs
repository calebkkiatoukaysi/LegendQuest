using System;
using System.Text.RegularExpressions;
using LegendQuest.Combat;

namespace LegendQuest.Rules;

/// <summary>
/// Levels: the party's level in each chapter, XP to next level, XP per fight, and proficiency bonus
/// per level.
/// </summary>
/// <remarks>
/// 11-combat.md §6.3. Levels go from 1 to MaxLevel by the end of Act 3. XP counts up to the next
/// level and the leftover carries over, so a member's Xp is always progress toward the next level.
/// A story fight is worth about a third of a level at its tuned level and a random fight a tenth,
/// less if the party is ahead of the story and more if behind, so grinding doesn't break story
/// fights and skipping random ones doesn't either. Leveling gives out the XP.
/// </remarks>
public static class LevelTable
{
    /// <summary>Highest level: Act 3's last chapter.</summary>
    public const int MaxLevel = 12;

    /// <summary>XP to next level per level: ToNext is this times the level.</summary>
    public const int XpPerLevel = 300;

    /// <summary>Story fight XP per tuned level: a third of a level.</summary>
    public const int StoryFightXp = 100;

    /// <summary>Random fight XP per tuned level: a tenth of a level.</summary>
    public const int RandomFightXp = 30;

    /// <summary>XP change in quarters for each level a member is under (more) or over (less) the fight's tuned level.</summary>
    private const int QuartersPerLevel = 1;

    /// <summary>A fight id's act and chapter: p- for the Prologue, aN-cM- for act N chapter M.</summary>
    private static readonly Regex Chapter = new(@"^(?:(?<prologue>p)-|a(?<act>[1-3])-c(?<chapter>\d+)-)", RegexOptions.CultureInvariant);

    /// <summary>The party's level in each chapter, by act and chapter from 1. From §6.3's table, using the low end of each range.</summary>
    private static readonly int[][] ByChapter =
    {
        new[] { 1, 2, 2, 3, 4, 5, 5, 6 },
        new[] { 6, 7, 7, 8, 8, 9 },
        new[] { 9, 10, 10, 11, 12 },
    };

    /// <summary>The Prologue's level.</summary>
    private const int PrologueLevel = 1;

    /// <summary>The party's expected level in a chapter.</summary>
    /// <param name="act">The act, 1 to 3; 0 for the Prologue.</param>
    /// <param name="chapter">The chapter, from 1. Ignored for the Prologue.</param>
    /// <returns>The level, or 0 if there's no such chapter.</returns>
    public static int ForChapter(int act, int chapter)
    {
        if (act == 0) return PrologueLevel;
        if (act < 1 || act > ByChapter.Length || chapter < 1 || chapter > ByChapter[act - 1].Length) return 0;
        return ByChapter[act - 1][chapter - 1];
    }

    /// <summary>The level a fight is tuned for: its ExpectedLevel if set, otherwise the level for the act and chapter its id starts with.</summary>
    /// <param name="encounter">The fight.</param>
    /// <exception cref="InvalidOperationException">Its id doesn't start with a known chapter and it has no ExpectedLevel.</exception>
    public static int Expected(EncounterDefinition encounter)
    {
        if (encounter.ExpectedLevel > 0) return encounter.ExpectedLevel;
        return FromId(encounter.Id)
            ?? throw new InvalidOperationException($"Encounter {encounter.Id}'s id doesn't start with a chapter the level table has (p- or aN-cM-), so it needs an ExpectedLevel.");
    }

    /// <summary>The level for the act and chapter an id starts with, or null if it doesn't start with a known one.</summary>
    public static int? FromId(string id)
    {
        Match match = Chapter.Match(id ?? string.Empty);
        if (!match.Success) return null;
        if (match.Groups["prologue"].Success) return PrologueLevel;

        int level = ForChapter(int.Parse(match.Groups["act"].Value), int.Parse(match.Groups["chapter"].Value));
        return level > 0 ? level : null;
    }

    /// <summary>XP needed to go from this level to the next.</summary>
    public static int ToNext(int level) => XpPerLevel * Math.Max(1, level);

    /// <summary>XP for one member from a fight: StoryFightXp (RandomFightXp for random fights) times the tuned level, a quarter less per level they're over it (min 0), a quarter more per level under.</summary>
    /// <param name="encounter">The fight that was won.</param>
    /// <param name="memberLevel">Their level when it was won.</param>
    public static int FightXp(EncounterDefinition encounter, int memberLevel)
    {
        int expected = Expected(encounter);
        int each = encounter.Kind == EncounterKind.Random ? RandomFightXp : StoryFightXp;
        int quarters = Math.Max(0, 4 + QuartersPerLevel * (expected - memberLevel));
        return each * expected * quarters / 4;
    }

    /// <summary>Proficiency bonus at a level: 2 at levels 1-4, then +1 every four levels.</summary>
    public static int Proficiency(int level) => 2 + (Math.Clamp(level, 1, MaxLevel) - 1) / 4;
}
