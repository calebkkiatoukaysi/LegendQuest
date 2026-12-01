using System;

namespace LegendQuest.Combat;

/// <summary>
/// Lists the abilities every fighter already has, so EnemyCatalog can reject a foe that lists one.
/// </summary>
/// <remarks>
/// Kits live in SkillCatalog now. A foe's AbilityIds only name what its stat block does in the
/// real-time engine (Multiattack, Pack Tactics, Sneak Attack, its moves).
/// </remarks>
public static class AbilityCatalog
{
    /// <summary>Abilities everyone has: auto attack, dodge, potion, help up, throwables and the Soul-Link.</summary>
    private static readonly AbilityId[] Common =
    {
        AbilityId.Attack, AbilityId.Dodge, AbilityId.DrinkPotion, AbilityId.Help, AbilityId.ThrowAlchemistsFire, AbilityId.DrinkElixir, AbilityId.SoulLinkStrike,
    };

    /// <summary>True if everyone has this ability, so a stat block shouldn't list it.</summary>
    public static bool IsCommon(AbilityId id) => Array.IndexOf(Common, id) >= 0;
}
