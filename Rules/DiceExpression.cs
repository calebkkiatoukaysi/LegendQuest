using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LegendQuest.Rules;

/// <summary>
/// Dice plus a bonus in 5e notation: 2d6+3, 1d8, 1d10-1, or a flat 3. Parsed once from text, then
/// rolled as often as needed.
/// </summary>
/// <remarks>
/// From the SRD 5.1. A crit rolls the dice twice and adds the bonus once, like 5e doubles only a
/// crit's damage dice. The default is None (no dice, no bonus), so an item with no extra damage
/// leaves it unset. Parse throws on anything that isn't dice, and the tables parse in their static
/// constructors, so a typo shows up at startup.
/// </remarks>
/// <param name="Count">Number of dice.</param>
/// <param name="Sides">Sides per die.</param>
/// <param name="Bonus">Added to the roll, or subtracted if negative.</param>
public readonly record struct DiceExpression(int Count, int Sides, int Bonus)
{
    /// <summary>Max dice before a crit doubles them. More than this is a typo.</summary>
    private const int MostDice = 40;

    /// <summary>Fewest sides a die can have: a d2 (a coin).</summary>
    private const int FewestSides = 2;

    /// <summary>Most sides a die can have: a d100.</summary>
    private const int MostSides = 100;

    /// <summary>Largest bonus or penalty.</summary>
    private const int BiggestBonus = 99;

    /// <summary>Dice with an optional bonus (2d6+3), or just a number (3, -1). Spaces are removed before matching.</summary>
    private static readonly Regex Notation = new(
        @"^(?:(?<count>\d+)d(?<sides>\d+)(?<bonus>[+-]\d+)?|(?<flat>-?\d+))$",
        RegexOptions.CultureInvariant);

    /// <summary>No dice and nothing added.</summary>
    public static DiceExpression None => default;

    /// <summary>Whether it's None. A flat number isn't, since it has a bonus.</summary>
    public bool IsNone => this == None;

    /// <summary>Average roll: (sides + 1) / 2 per die, plus the bonus.</summary>
    public double Average => Count * (Sides + 1) / 2.0 + Bonus;

    /// <summary>Parses dice from text.</summary>
    /// <param name="text">Like 2d6+3, 1d8, 1d10-1 or 3. Any case, with or without spaces.</param>
    /// <returns>The dice.</returns>
    /// <exception cref="FormatException">If it isn't dice, or is unreasonable dice: a d1, fifty dice, +500.</exception>
    public static DiceExpression Parse(string text)
    {
        Match match = Notation.Match((text ?? string.Empty).Replace(" ", string.Empty).ToLowerInvariant());
        if (!match.Success) throw Unreadable(text, "they're written like 2d6+3, 1d8 or 3");

        int count = 0, sides = 0, bonus;
        if (match.Groups["flat"].Success) bonus = Number(text, match.Groups["flat"].Value);
        else
        {
            count = Number(text, match.Groups["count"].Value);
            sides = Number(text, match.Groups["sides"].Value);
            bonus = match.Groups["bonus"].Success ? Number(text, match.Groups["bonus"].Value) : 0;

            if (count < 1 || count > MostDice) throw Unreadable(text, $"there have to be 1 to {MostDice} dice");
            if (sides < FewestSides || sides > MostSides) throw Unreadable(text, $"a die has {FewestSides} to {MostSides} sides");
        }

        if (bonus < -BiggestBonus || bonus > BiggestBonus) throw Unreadable(text, $"what's added has to be within {BiggestBonus} either way");
        return new DiceExpression(count, sides, bonus);
    }

    /// <summary>Rolls it.</summary>
    /// <param name="random">Source of the dice.</param>
    /// <param name="critical">Whether it's crit damage, which rolls twice the dice and adds the bonus once.</param>
    /// <returns>The total.</returns>
    public RollResult Roll(Random random, bool critical = false)
    {
        int total = Bonus;
        for (int i = 0; i < (critical ? Count * 2 : Count); i++) total += Dice.Roll(random, Sides);
        return new RollResult { Total = total };
    }

    /// <summary>Writes it the way Parse reads it: 2d6+3, 1d8, 1d10-1, or a flat 3.</summary>
    public override string ToString()
    {
        if (Count == 0) return Bonus.ToString(CultureInfo.InvariantCulture);

        string dice = Count.ToString(CultureInfo.InvariantCulture) + "d" + Sides.ToString(CultureInfo.InvariantCulture);
        return Bonus switch
        {
            > 0 => dice + "+" + Bonus.ToString(CultureInfo.InvariantCulture),
            < 0 => dice + Bonus.ToString(CultureInfo.InvariantCulture),
            _ => dice,
        };
    }

    /// <summary>Parses one number from the text.</summary>
    /// <param name="text">The full text, for the error message.</param>
    /// <param name="digits">The number, with its sign if any.</param>
    private static int Number(string text, string digits) =>
        int.TryParse(digits, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value)
            ? value
            : throw Unreadable(text, $"{digits} is too big a number");

    /// <summary>The error for text that isn't dice.</summary>
    /// <param name="text">The text.</param>
    /// <param name="why">What's wrong with it.</param>
    private static FormatException Unreadable(string text, string why) => new($"\"{text}\" isn't dice: {why}.");
}
