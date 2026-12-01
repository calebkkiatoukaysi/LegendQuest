using System;
using System.Collections.Generic;
using System.Globalization;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Rules;

namespace LegendQuest.Items;

/// <summary>
/// What equipping something would change for someone compared to their current gear: AC, hit
/// chance and damage, speed, max HP and spells, plus any warnings.
/// </summary>
/// <remarks>
/// Doesn't use its own rules. It equips a copy of the member with PartyMember.Equip, so things like
/// a shield knocking a greatsword out of their hands, or a longsword losing its two-handed die, show
/// up in the numbers. The numbers come from CombatStats, same as a fight. Only changes are listed,
/// and every listed stat is better higher. Draws nothing.
/// </remarks>
public static class GearComparison
{
    /// <summary>Two averages closer than this count as equal.</summary>
    private const double Tolerance = 0.001;

    /// <summary>What changes if someone equips an item in a slot.</summary>
    /// <param name="member">The member, with their current gear.</param>
    /// <param name="item">The item to equip.</param>
    /// <param name="slot">Where it goes. It has to fit; ItemDefinition.SlotOn says where.</param>
    /// <returns>Every stat that changes, in tooltip order. Empty if it's already equipped there.</returns>
    public static IReadOnlyList<GearChange> Compare(PartyMember member, ItemDefinition item, EquipmentSlot slot)
    {
        var changes = new List<GearChange>();
        if (member.WornIn(slot)?.Id == item.Id) return changes;

        PartyMember dressed = Dressed(member, item.Id, slot);
        AttackProfile before = MainHand(member), after = MainHand(dressed);

        Note(changes, "AC", CombatStats.ArmourClassOf(member), CombatStats.ArmourClassOf(dressed), string.Empty);
        Note(changes, "To hit", before.Bonus, after.Bonus, string.Empty);
        Note(changes, "Average damage", before.AverageDamage, after.AverageDamage, string.Empty);
        Note(changes, "Off-hand damage", OffHandDamage(member), OffHandDamage(dressed), string.Empty);
        Note(changes, "Speed", CombatStats.SpeedOf(member), CombatStats.SpeedOf(dressed), " m");
        Note(changes, "Max HP", member.MaxHp, dressed.MaxHp, string.Empty);
        if (CombatStats.CastingAbility(member) is not null)
            Note(changes, "Spell attacks", CombatStats.SpellAttackBonus(member), CombatStats.SpellAttackBonus(dressed), string.Empty);
        return changes;
    }

    /// <summary>Warnings before equipping something: not trained with it, or not strong enough.</summary>
    /// <remarks>Neither one blocks it, since 5e lets anyone use anything; it costs them in a fight instead (spec 6.5).</remarks>
    public static IReadOnlyList<string> Warnings(PartyMember member, ItemDefinition item)
    {
        var warnings = new List<string>();
        if (!ClassCatalog.Get(member.Class).Proficient(item))
        {
            warnings.Add(item.Kind == ItemKind.Weapon
                ? $"{member.Name} isn't trained with it: no proficiency bonus to hit."
                : $"{member.Name} isn't trained in it: disadvantage on attacks and STR and DEX saves, and no spells.");
        }

        if (item.StrengthNeeded > member.Scores.Strength)
        {
            warnings.Add($"It wants STR {item.StrengthNeeded.ToString(CultureInfo.InvariantCulture)}, and {member.Name} has "
                + $"{member.Scores.Strength.ToString(CultureInfo.InvariantCulture)}: {ItemReadout.Metres(CombatStats.HeavyArmourPenalty)} m slower in it.");
        }
        return warnings;
    }

    /// <summary>A copy of the member with one more item equipped. Only copies what the stats read.</summary>
    private static PartyMember Dressed(PartyMember member, string id, EquipmentSlot slot)
    {
        var copy = new PartyMember
        {
            Id = member.Id,
            Name = member.Name,
            Class = member.Class,
            Level = member.Level,
            Scores = member.Scores,
            Hp = member.Hp,
            Equipment = new Dictionary<EquipmentSlot, string>(member.Equipment),
        };
        copy.Equip(id, slot);
        return copy;
    }

    /// <summary>The member's main-hand attack: the weapon there, or a fist.</summary>
    private static AttackProfile MainHand(PartyMember member) =>
        CombatStats.Weapon(member, EquipmentSlot.MainHand) ?? CombatStats.Unarmed(member.Scores, member.Level);

    /// <summary>Average damage of the off-hand weapon, or 0 if there isn't one.</summary>
    private static double OffHandDamage(PartyMember member) =>
        CombatStats.Weapon(member, EquipmentSlot.OffHand)?.AverageDamage ?? 0.0;

    /// <summary>Adds a stat to the list if it changed.</summary>
    private static void Note(List<GearChange> changes, string stat, double before, double after, string unit)
    {
        if (Math.Abs(after - before) > Tolerance) changes.Add(new GearChange(stat, after - before, unit));
    }
}
