using System;

namespace LegendQuest.Rules;

/// <summary>
/// Rolls one die.
/// </summary>
/// <remarks>
/// Every roll in the rules goes through here and takes its Random from the caller, so a seeded one
/// gives the same rolls every time and --simulate is repeatable. Dice with a bonus are a
/// DiceExpression, parsed once and rolled with this.
/// </remarks>
public static class Dice
{
    /// <summary>The die for every attack, check and save.</summary>
    public const int D20 = 20;

    /// <summary>Rolls one die.</summary>
    /// <param name="random">Source of the roll.</param>
    /// <param name="sides">Number of sides.</param>
    /// <returns>1 to sides.</returns>
    public static int Roll(Random random, int sides)
    {
        if (sides < 1) throw new ArgumentOutOfRangeException(nameof(sides), sides, "A die needs at least one side.");
        return random.Next(1, sides + 1);
    }
}
