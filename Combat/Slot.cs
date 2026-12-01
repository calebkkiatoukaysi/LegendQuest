using System;

namespace LegendQuest.Combat;

/// <summary>
/// A place to stand in a fight: a side, a row, and a lane.
/// </summary>
/// <remarks>
/// Lanes count from 0 on the left. Numbers follow 11-combat.md §1: the party's front row is 1-3 and
/// back row 4-6; the foes' front is 1-4 and back 5-8. So a lane's back slot is one row width after
/// its front slot (your 1 is in front of your 4, a foe's 1 in front of its 5).
/// </remarks>
/// <param name="Side">Its side.</param>
/// <param name="Row">Its row.</param>
/// <param name="Lane">Its lane, from 0 on the left.</param>
public readonly record struct Slot(Side Side, Row Row, int Lane)
{
    /// <summary>Lanes on the party's side: three per row, six slots (five party members and a guest).</summary>
    public const int PartyLanes = 3;

    /// <summary>Lanes on the foes' side: four per row, eight slots.</summary>
    public const int FoeLanes = 4;

    /// <summary>Its number as the story writes it, from 1: the front row left to right, then the back.</summary>
    public int Number => Lane + 1 + (Row == Row.Back ? LanesOf(Side) : 0);

    /// <summary>How many lanes a side has.</summary>
    public static int LanesOf(Side side) => side == Side.Party ? PartyLanes : FoeLanes;

    /// <summary>The slot with a given story number on a side.</summary>
    /// <remarks>Throws if the side has no slot with that number.</remarks>
    /// <param name="side">The side.</param>
    /// <param name="number">From 1: 1-6 for the party, 1-8 for the foes.</param>
    public static Slot Of(Side side, int number)
    {
        int lanes = LanesOf(side);
        if (number < 1 || number > 2 * lanes)
            throw new ArgumentOutOfRangeException(nameof(number), number, $"The {side} side's slots are numbered 1 to {2 * lanes}.");
        return new Slot(side, number > lanes ? Row.Back : Row.Front, (number - 1) % lanes);
    }
}
