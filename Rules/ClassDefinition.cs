using System;
using System.Collections.Generic;
using LegendQuest.Items;

namespace LegendQuest.Rules;

/// <summary>
/// One class: its name, HP modifier, armor and weapon training, casting ability, speed, and
/// starting kit. Abilities are handled by the combat engine.
/// </summary>
public sealed class ClassDefinition
{
    /// <summary>Default move per turn in meters, unless the class changes it: 5e's 30 feet, six tiles.</summary>
    public const int DefaultSpeed = 9;

    /// <summary>Which class this is.</summary>
    public required ClassId Id { get; init; }

    /// <summary>The in-story name shown on screen. The ClassId is the SRD name.</summary>
    public required string Name { get; init; }

    /// <summary>Code id that starts all its skill ids (fighter, lodge-ranger). The one in backticks after the name in 10-classes.md.</summary>
    public required string Code { get; init; }

    /// <summary>Whether it's one of the sixteen advanced classes or the Hourwarden, learned from someone in the story instead of picked at creation.</summary>
    public bool Advanced { get; init; }

    /// <summary>How it gains Focus in a fight (11-combat.md §4.1).</summary>
    public FocusModel Focus { get; init; }

    /// <summary>Threat in percent: 200 for the Warden, Ironvein Bulwark and Watchblade, whose job is to get hit (11-combat.md §5.1); 100 for the rest.</summary>
    public int ThreatPct { get; init; } = 100;

    /// <summary>The two saving throws it's proficient in. From the SRD for base classes.</summary>
    public required IReadOnlyList<Ability> Saves { get; init; }

    /// <summary>The base class it fights as until SkillCatalog has its own kit (SkillCatalog.Kit), and whose Defence fighting style it shares (CombatStats). Itself for a base class.</summary>
    public ClassId InterimKit { get; init; }

    /// <summary>Short role description for the creation screen.</summary>
    public required string Role { get; init; }

    /// <summary>Max HP change in percent on top of level and Constitution: +20 Warden, -10 Arcanist, 0 for most (10-classes.md §1.4).</summary>
    public int HpModifier { get; init; }

    /// <summary>Where 5e's standard array (15, 14, 13, 12, 10, 8) goes for this class. The creation screen starts with it.</summary>
    public required AbilityScores Recommended { get; init; }

    /// <summary>Heaviest armor it's trained in. ArmourCategory goes lightest to heaviest, so it covers everything lighter too.</summary>
    public ArmourCategory ArmourUpTo { get; init; }

    /// <summary>Whether it's trained with shields.</summary>
    public bool Shields { get; init; }

    /// <summary>Whether it's trained with all martial weapons. Every class is trained with simple ones.</summary>
    public bool MartialWeapons { get; init; }

    /// <summary>Martial weapons it's trained with when not trained with all of them, by item id. A magic one counts if its Base is listed.</summary>
    public IReadOnlyList<string> WeaponsAlso { get; init; } = Array.Empty<string>();

    /// <summary>The ability used for spell attack rolls and save DCs, or null if it doesn't cast.</summary>
    public Ability? CastingAbility { get; init; }

    /// <summary>Starting gear by item id, in equip order. A second light weapon goes in the off hand. ClassCatalog.Kit adds the basics.</summary>
    public required IReadOnlyList<string> StartingKit { get; init; }

    /// <summary>Move per turn in meters, before armor and boots.</summary>
    public int Speed { get; init; } = DefaultSpeed;

    /// <summary>Whether it's trained with an item, so it can use it without a penalty.</summary>
    /// <remarks>Anything that isn't a weapon, armor or shield needs no training.</remarks>
    public bool Proficient(ItemDefinition item) => item.Kind switch
    {
        ItemKind.Weapon => item.Category == WeaponCategory.Simple || MartialWeapons || Trained(item.Id) || Trained(item.Base),
        ItemKind.Armour => item.Armour <= ArmourUpTo,
        ItemKind.Shield => Shields,
        _ => true,
    };

    /// <summary>Why this class can't use a kit, or null if it can.</summary>
    /// <remarks>
    /// Every item must exist, be wearable, be something this class is trained in, and have its own
    /// slot. A second light weapon goes in the off hand, and nothing goes there next to a two-handed weapon.
    /// </remarks>
    /// <param name="kit">Item ids, in equip order.</param>
    public string KitProblem(IReadOnlyList<string> kit)
    {
        var worn = new Dictionary<EquipmentSlot, string>();

        foreach (string id in kit)
        {
            if (!ItemCatalog.Exists(id)) return $"has {id} in it, which isn't an item";

            ItemDefinition item = ItemCatalog.Get(id);
            if (item.SlotOn(worn) is not EquipmentSlot slot) return $"has {id} in it, which isn't something you wear";
            if (!Proficient(item)) return $"has {id} in it, which a {Id} isn't trained with";
            if (!worn.TryAdd(slot, id)) return $"has two things for the {slot} slot";
        }

        bool twoHanded = worn.TryGetValue(EquipmentSlot.MainHand, out string main) && ItemCatalog.Get(main).Has(WeaponProperty.TwoHanded);
        return twoHanded && worn.ContainsKey(EquipmentSlot.OffHand) ? $"has something in the off hand beside the two-handed {main}" : null;
    }

    /// <summary>Whether a weapon id is in WeaponsAlso.</summary>
    /// <param name="id">The id, or null for a weapon with no Base.</param>
    private bool Trained(string id)
    {
        foreach (string weapon in WeaponsAlso)
            if (weapon == id) return true;
        return false;
    }
}
