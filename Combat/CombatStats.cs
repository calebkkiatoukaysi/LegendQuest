using System;
using System.Linq;
using LegendQuest.Characters;
using LegendQuest.Items;
using LegendQuest.Rules;

namespace LegendQuest.Combat;

/// <summary>
/// A party member's fight numbers from their class, scores and gear: AC, speed, saves,
/// spellcasting, and each hand's attack.
/// </summary>
/// <remarks>
/// Uses 5e rules from the SRD 5.1. Armor AC comes from Rules' ArmourClass. The Defence fighting
/// style is added here since it's a class feature. Heavy armor without enough Strength costs 3 m
/// of movement. Untrained armor gives disadvantage on attacks and STR/DEX saves and blocks spells
/// (spec 6.5). Magic weapons count as their base weapon for training.
/// </remarks>
public static class CombatStats
{
    /// <summary>Movement lost in heavy armor without enough Strength, in meters (10 ft).</summary>
    public const float HeavyArmourPenalty = 3f;

    /// <summary>Unarmed strike damage before Strength (1, per the SRD).</summary>
    private const int UnarmedDamage = 1;

    /// <summary>AC bonus from the Defence fighting style while wearing armor.</summary>
    private const int DefenceBonus = 1;


    /// <summary>Short ability name for the log and dice (STR, DEX).</summary>
    public static string Abbreviation(Ability ability) => ability.ToString()[..3].ToUpperInvariant();

    /// <summary>AC from armor, plus Defence if their class has it (Swordhand and its classes) and they wear armor.</summary>
    public static int ArmourClassOf(PartyMember member)
    {
        int ac = ArmourClass.Of(member);
        bool defence = ClassCatalog.Get(member.Class).InterimKit == ClassId.Fighter;
        return defence && member.WornIn(EquipmentSlot.Body) is { Armour: not ArmourCategory.None } ? ac + DefenceBonus : ac;
    }

    /// <summary>Movement per turn in meters: class speed plus gear bonuses, minus the heavy armor penalty.</summary>
    public static float SpeedOf(PartyMember member)
    {
        float speed = ClassCatalog.Get(member.Class).Speed;
        foreach (ItemDefinition item in member.Worn) speed += item.SpeedBonus;

        if (member.WornIn(EquipmentSlot.Body) is ItemDefinition body && body.StrengthNeeded > member.Scores.Strength)
            speed -= HeavyArmourPenalty;
        return MathF.Max(0f, speed);
    }

    /// <summary>True if they wear armor or a shield their class isn't trained in.</summary>
    public static bool ArmourUntrained(PartyMember member)
    {
        ClassDefinition kind = ClassCatalog.Get(member.Class);
        foreach (ItemDefinition item in member.Worn)
            if (item.Kind is (ItemKind.Armour or ItemKind.Shield) && !kind.Proficient(item)) return true;
        return false;
    }

    /// <summary>Spell attack bonus from gear (the circlet of focus).</summary>
    public static int SpellAttackBonus(PartyMember member)
    {
        int bonus = 0;
        foreach (ItemDefinition item in member.Worn) bonus += item.SpellAttackBonus;
        return bonus;
    }

    /// <summary>Saving throw bonus: the modifier, plus proficiency if their class has the save.</summary>
    public static int SaveBonus(PartyMember member, Ability ability) =>
        member.Scores.Modifier(ability) + (Proficient(member.Class, ability) ? LevelTable.Proficiency(member.Level) : 0);

    /// <summary>True if a class is proficient in a save (one of the two from its ClassDefinition).</summary>
    public static bool Proficient(ClassId id, Ability ability)
    {
        foreach (Ability save in ClassCatalog.Get(id).Saves)
            if (save == ability) return true;
        return false;
    }

    /// <summary>Their class's casting ability, or null if it doesn't cast.</summary>
    public static Ability? CastingAbility(PartyMember member) => ClassCatalog.Get(member.Class).CastingAbility;

    /// <summary>The attack for what's in a hand, or null if it isn't a weapon.</summary>
    /// <remarks>
    /// Finesse uses the better of STR and DEX, ranged uses DEX, the rest STR. Versatile weapons use
    /// the bigger die with the other hand empty. Off-hand damage gets no ability modifier unless
    /// it's negative, as in 5e.
    /// </remarks>
    /// <param name="member">Who.</param>
    /// <param name="slot">MainHand or OffHand.</param>
    public static AttackProfile Weapon(PartyMember member, EquipmentSlot slot)
    {
        if (member.WornIn(slot) is not { Kind: ItemKind.Weapon } item) return null;

        bool ranged = item.Has(WeaponProperty.Ranged);
        bool finesse = item.Has(WeaponProperty.Finesse);
        int strength = member.Scores.Modifier(Ability.Strength), dexterity = member.Scores.Modifier(Ability.Dexterity);
        Ability ability = ranged || finesse && dexterity > strength ? Ability.Dexterity : Ability.Strength;
        int modifier = member.Scores.Modifier(ability);

        int proficiency = ClassCatalog.Get(member.Class).Proficient(item) ? LevelTable.Proficiency(member.Level) : 0;

        bool twoHands = item.Has(WeaponProperty.Versatile) && slot == EquipmentSlot.MainHand && member.WornIn(EquipmentSlot.OffHand) is null;
        DiceExpression dice = twoHands && !item.VersatileDamage.IsNone ? item.VersatileDamage : item.Damage;
        int flat = (slot == EquipmentSlot.OffHand ? Math.Min(0, modifier) : modifier) + item.DamageBonus + WornDamageBonus(member);

        return new AttackProfile(item.Name, modifier + proficiency + item.AttackBonus, dice with { Bonus = dice.Bonus + flat },
            item.DamageType, item.ExtraDamage, item.ExtraDamageType, AttackProfile.ReachOf(item.Properties), item.Properties);
    }

    /// <summary>A fist, for anyone with no weapon: 1 + STR bludgeoning, and everyone's proficient.</summary>
    /// <param name="scores">Their ability scores.</param>
    /// <param name="level">Their level, for proficiency.</param>
    public static AttackProfile Unarmed(AbilityScores scores, int level = 1)
    {
        int strength = scores.Modifier(Ability.Strength);
        int proficiency = LevelTable.Proficiency(level);
        return new AttackProfile("Unarmed Strike", strength + proficiency,
            new DiceExpression(0, 0, Math.Max(UnarmedDamage, UnarmedDamage + strength)), DamageType.Bludgeoning,
            DiceExpression.None, DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None);
    }

    /// <summary>A foe's stat block attack as a profile.</summary>
    public static AttackProfile Of(EnemyAttack attack) =>
        new(attack.Name, attack.Bonus, attack.Damage, attack.DamageType,
            DiceExpression.None, attack.DamageType, attack.Reach, attack.Properties);

    /// <summary>Damage bonus from non-weapon gear (gauntlets of might), added to every weapon hit.</summary>
    private static int WornDamageBonus(PartyMember member)
    {
        int bonus = 0;
        foreach (ItemDefinition item in member.Worn)
            if (item.Kind != ItemKind.Weapon) bonus += item.DamageBonus;
        return bonus;
    }
}
