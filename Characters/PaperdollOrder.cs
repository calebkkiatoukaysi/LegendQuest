using System;
using System.Collections.Generic;

namespace LegendQuest.Characters;

/// <summary>
/// Draw order of the paperdoll layers, bottom first, for each facing.
/// </summary>
/// <remarks>
/// <para>
/// The cloak (and tails) are behind someone facing you and in front when walking away. So each
/// comes as two sheets: the back half hangs behind (all of a cape facing you, none facing away)
/// and the front half shows on top (shoulder drape and clasp facing you, all of it facing away).
/// Back halves go under the body and front halves over it.
/// </para>
/// <para>
/// The weapon is in the right hand from the front and back. From the side it's in the near hand,
/// since the side rows are mirrors of each other. So the weapon always goes on top. The shield is
/// on the other arm: facing you it's out in front and goes over everything but the weapon. From the
/// side and back it's on the far side, so it goes under everything and only the rim shows.
/// </para>
/// <para>
/// Boots go under a skirt, armor over the skirt (a robe or hauberk covers it), gloves over the
/// sleeves, and a beard over the chest. Hair goes over the cloak so long hair falls down the back,
/// and the hat goes over the hair. A helm replaces the hat.
/// </para>
/// </remarks>
public static class PaperdollOrder
{
    private static readonly Dictionary<Direction, PaperdollSlot[]> Orders = new()
    {
        [Direction.Down] = new[]
        {
            PaperdollSlot.CapeBack, PaperdollSlot.TailBack, PaperdollSlot.Body, PaperdollSlot.Boots, PaperdollSlot.Legs,
            PaperdollSlot.Armour, PaperdollSlot.Hands, PaperdollSlot.Face, PaperdollSlot.Beard, PaperdollSlot.CapeFront,
            PaperdollSlot.Hair, PaperdollSlot.Hat, PaperdollSlot.Ears, PaperdollSlot.Horns, PaperdollSlot.TailFront,
            PaperdollSlot.Shield, PaperdollSlot.Weapon,
        },
        [Direction.Left] = new[]
        {
            PaperdollSlot.Shield, PaperdollSlot.CapeBack, PaperdollSlot.TailBack, PaperdollSlot.Body, PaperdollSlot.Boots,
            PaperdollSlot.Legs, PaperdollSlot.Armour, PaperdollSlot.Hands, PaperdollSlot.Face, PaperdollSlot.Beard,
            PaperdollSlot.CapeFront, PaperdollSlot.Hair, PaperdollSlot.Hat, PaperdollSlot.Ears, PaperdollSlot.Horns,
            PaperdollSlot.TailFront, PaperdollSlot.Weapon,
        },
        [Direction.Right] = new[]
        {
            PaperdollSlot.Shield, PaperdollSlot.CapeBack, PaperdollSlot.TailBack, PaperdollSlot.Body, PaperdollSlot.Boots,
            PaperdollSlot.Legs, PaperdollSlot.Armour, PaperdollSlot.Hands, PaperdollSlot.Face, PaperdollSlot.Beard,
            PaperdollSlot.CapeFront, PaperdollSlot.Hair, PaperdollSlot.Hat, PaperdollSlot.Ears, PaperdollSlot.Horns,
            PaperdollSlot.TailFront, PaperdollSlot.Weapon,
        },
        [Direction.Up] = new[]
        {
            PaperdollSlot.Shield, PaperdollSlot.CapeBack, PaperdollSlot.TailBack, PaperdollSlot.Body, PaperdollSlot.Boots,
            PaperdollSlot.Legs, PaperdollSlot.Armour, PaperdollSlot.Hands, PaperdollSlot.Face, PaperdollSlot.Beard,
            PaperdollSlot.CapeFront, PaperdollSlot.Hair, PaperdollSlot.Hat, PaperdollSlot.Ears, PaperdollSlot.Horns,
            PaperdollSlot.TailFront, PaperdollSlot.Weapon,
        },
    };

    /// <summary>Checks every direction has an order with every slot exactly once.</summary>
    /// <remarks>Throws on purpose so a missing slot (which would never be drawn) shows up at startup.</remarks>
    static PaperdollOrder()
    {
        foreach (Direction facing in Enum.GetValues<Direction>())
        {
            if (!Orders.TryGetValue(facing, out PaperdollSlot[] order))
                throw new InvalidOperationException($"PaperdollOrder has no order for facing {facing}.");

            var seen = new HashSet<PaperdollSlot>();
            foreach (PaperdollSlot slot in order)
            {
                if (!seen.Add(slot))
                    throw new InvalidOperationException($"PaperdollOrder has {slot} twice facing {facing}.");
            }
            foreach (PaperdollSlot slot in Enum.GetValues<PaperdollSlot>())
            {
                if (!seen.Contains(slot))
                    throw new InvalidOperationException($"PaperdollOrder leaves {slot} out facing {facing}.");
            }
        }
    }

    /// <summary>Layer order for one facing, bottom first.</summary>
    /// <param name="facing">The facing, which is the sheet row.</param>
    public static IReadOnlyList<PaperdollSlot> Of(Direction facing) => Orders[facing];
}
