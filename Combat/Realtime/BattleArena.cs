using System;
using System.Collections.Generic;
using System.Numerics;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// The floor a fight happens on: the walkable band in world pixels, starting spots, and where
/// waves enter.
/// </summary>
/// <remarks>
/// The screen builds one from the room (its floor band and where everyone stands). The simulator
/// uses Default, a 400 px room like the game's. Foes start at their slot unless the setup gives a
/// position (CombatantSetup.At): front row closer to the party, back row behind, lanes across the
/// band's depth.
/// </remarks>
public sealed class BattleArena
{
    /// <summary>The floor's left edge.</summary>
    public float Left { get; init; }

    /// <summary>The floor's right edge.</summary>
    public float Right { get; init; }

    /// <summary>The floor's far edge (top of the band on screen).</summary>
    public float Top { get; init; }

    /// <summary>The floor's near edge (bottom of the band on screen).</summary>
    public float Bottom { get; init; }

    /// <summary>Party starting spots in setup order. Anyone without their own position takes the next one.</summary>
    public IReadOnlyList<Vector2> PartyStarts { get; init; } = Array.Empty<Vector2>();

    /// <summary>Positions of the foes' eight slots (index 0 is slot 1).</summary>
    public IReadOnlyList<Vector2> FoeSlots { get; init; } = Array.Empty<Vector2>();

    /// <summary>Where waves enter from, in turn.</summary>
    public IReadOnlyList<Vector2> Entries { get; init; } = Array.Empty<Vector2>();

    /// <summary>Where supports stand behind the party, for their arrow and net paths.</summary>
    public Vector2 SupportSpot { get; init; }

    /// <summary>The floor's center.</summary>
    public Vector2 Middle => new((Left + Right) / 2f, (Top + Bottom) / 2f);

    /// <summary>Clamps a point to the floor.</summary>
    public Vector2 Clamp(Vector2 point) => new(Math.Clamp(point.X, Left, Right), Math.Clamp(point.Y, Top, Bottom));

    /// <summary>Where a foe in a slot starts.</summary>
    public Vector2 FoeStart(Slot slot)
    {
        int number = slot.Number;
        return number >= 1 && number <= FoeSlots.Count ? FoeSlots[number - 1] : Middle;
    }

    /// <summary>A room like the game's: 400 world pixels wide, floor band from y 165 to 215, party on the left and foes on the right.</summary>
    public static BattleArena Default(float width = 400f)
    {
        const float top = 165f, bottom = 215f;
        float party = width * 0.32f, foes = width * 0.62f;
        float[] lanes = { 172f, 184f, 196f, 208f };
        var partyStarts = new List<Vector2>
        {
            new(party, 184f), new(party, 200f), new(party - 34f, 176f), new(party - 34f, 192f), new(party - 34f, 208f), new(party - 64f, 186f),
        };
        var slots = new List<Vector2>();
        foreach (float y in lanes) slots.Add(new Vector2(foes, y));
        foreach (float y in lanes) slots.Add(new Vector2(foes + 40f, y));
        var entries = new List<Vector2> { new(width - 12f, 180f), new(width - 12f, 200f), new(width - 12f, 190f), new(width - 12f, 172f), new(width - 12f, 208f) };
        return new BattleArena
        {
            Left = 12f, Right = width - 12f, Top = top, Bottom = bottom,
            PartyStarts = partyStarts, FoeSlots = slots, Entries = entries, SupportSpot = new Vector2(24f, 178f),
        };
    }
}
