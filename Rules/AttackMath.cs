using System;

namespace LegendQuest.Rules;

/// <summary>
/// Attack math: the d20 with advantage or disadvantage, and whether it hits.
/// </summary>
/// <remarks>
/// From the SRD 5.1. A natural 20 always hits (as a crit), a natural 1 always misses, and anything
/// else hits if roll + attack bonus meets the target's AC. Takes a Random, so a seeded one gives the
/// same rolls every time.
/// </remarks>
public static class AttackMath
{
    /// <summary>The roll that always hits, as a crit.</summary>
    public const int CriticalRoll = Dice.D20;

    /// <summary>The roll that always misses.</summary>
    public const int FumbleRoll = 1;

    /// <summary>Rolls the d20 for an attack.</summary>
    /// <param name="random">Source of the roll.</param>
    /// <param name="advantage">Whether to roll two and keep the higher or lower.</param>
    /// <param name="first">The first d20.</param>
    /// <param name="second">The second d20, or 0 if only one was rolled.</param>
    /// <returns>The roll that counts.</returns>
    public static int D20(Random random, Advantage advantage, out int first, out int second)
    {
        first = Dice.Roll(random, Dice.D20);
        second = advantage == Advantage.Normal ? 0 : Dice.Roll(random, Dice.D20);

        return advantage switch
        {
            Advantage.Advantage => Math.Max(first, second),
            Advantage.Disadvantage => Math.Min(first, second),
            _ => first,
        };
    }

    /// <summary>Combines sources of advantage and disadvantage into one result.</summary>
    /// <remarks>5e rule: any of each cancels out to a normal roll, no matter how many more of one there are.</remarks>
    /// <param name="advantages">How many things give advantage.</param>
    /// <param name="disadvantages">How many things give disadvantage.</param>
    public static Advantage Combine(int advantages, int disadvantages) => (advantages > 0, disadvantages > 0) switch
    {
        (true, false) => Advantage.Advantage,
        (false, true) => Advantage.Disadvantage,
        _ => Advantage.Normal,
    };
}
