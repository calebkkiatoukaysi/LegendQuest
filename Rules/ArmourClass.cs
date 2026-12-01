using System;
using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Items;

namespace LegendQuest.Rules;

/// <summary>
/// Works out someone's armor class from their gear.
/// </summary>
/// <remarks>
/// The spec's table (6.5), same as the SRD 5.1: body armor base, plus Dexterity (all of it in light
/// armor or none, up to +2 in medium, none in heavy), plus every worn AcBonus (a shield's +2, a magic
/// cloak or ring's +1). With no body armor it's 10 + Dexterity. Untrained armor doesn't change AC;
/// it costs you in combat instead. Class features that add AC, like the Swordhand's Defence, are
/// handled by the combat engine.
/// </remarks>
public static class ArmourClass
{
    /// <summary>AC with no armor, before Dexterity.</summary>
    public const int Unarmoured = 10;

    /// <summary>Someone's AC with their current gear.</summary>
    public static int Of(PartyMember member) => Of(member.Scores, member.Worn);

    /// <summary>The AC for these scores and gear. Used to compare before equipping something.</summary>
    /// <param name="scores">Their ability scores.</param>
    /// <param name="worn">Everything they'd be wearing and holding.</param>
    public static int Of(AbilityScores scores, IEnumerable<ItemDefinition> worn)
    {
        int dexterity = scores.Modifier(Ability.Dexterity);
        int body = Unarmoured + dexterity;
        int bonuses = 0;

        foreach (ItemDefinition item in worn)
        {
            if (item.Kind == ItemKind.Armour) body = item.BaseAc + DexterityIn(item, dexterity);
            bonuses += item.AcBonus;
        }

        return body + bonuses;
    }

    /// <summary>How much of someone's Dexterity modifier counts in a suit of armor.</summary>
    /// <remarks>Heavy armor's MaxDex is 0, and it ignores a Dexterity penalty as well as a bonus.</remarks>
    private static int DexterityIn(ItemDefinition armour, int dexterity) => armour.MaxDex switch
    {
        null => dexterity,
        0 => 0,
        int most => Math.Min(dexterity, most),
    };
}
