using System;
using System.Globalization;

namespace LegendQuest.Items;

/// <summary>
/// One stat that equipping something would change, and by how much (AC +1, Speed -3 m).
/// </summary>
/// <remarks>Every stat GearComparison lists is better higher, so a rise is good and a drop is bad.</remarks>
/// <param name="Stat">The stat's name as the tooltip shows it.</param>
/// <param name="Amount">The change. Negative means it goes down.</param>
/// <param name="Unit">Text after the number, like " m", or empty.</param>
public readonly record struct GearChange(string Stat, double Amount, string Unit)
{
    /// <summary>Whether it's an improvement.</summary>
    public bool Better => Amount > 0.0;

    /// <summary>Tooltip text: the stat, then the signed amount with at most one decimal, then the unit.</summary>
    public override string ToString() =>
        Stat + " " + (Amount < 0.0 ? "-" : "+") + Math.Abs(Amount).ToString("0.#", CultureInfo.InvariantCulture) + Unit;
}
