using System.Collections.Generic;
using LegendQuest.Combat.Realtime;

namespace LegendQuest.Combat;

/// <summary>
/// The sixteen advanced class kits and the Hourwarden's (10-classes.md §3), converted to real time
/// per 11-combat.md §4.2 and §4.3 like the base kits. Act 1's are in SkillCatalog.ActOne.cs, the rest
/// in SkillCatalog.ActTwo.cs. This file collects them and holds helpers shared between them.
/// </summary>
/// <remarks>
/// The tables were written for turns and rows, and some lines only make sense that way. Each row's
/// Description says what it does in real time, and 10-classes.md §8 lists any that aren't a plain
/// conversion. There's no initiative anymore, so passives that gave it (Weather Eye, Count the
/// Ground, No Procedure) give a head start instead: Focus, or an immediate first swing. Gold and
/// shop prices are data for the screens (Battle.Stolen, Battle.GoldBonusPct, the PricePct stat);
/// the fight only reports them.
/// </remarks>
public static partial class SkillCatalog
{
    /// <summary>Adds the advanced class rows, in 10-classes.md §3's order.</summary>
    static partial void Advanced(List<SkillDefinition> rows)
    {
        rows.AddRange(ActOneClasses());
        rows.AddRange(LaterClasses());
    }

    /// <summary>Knocked down for 1.5 s (the tables' "Prone").</summary>
    private static AuraDefinition Knockdown(string id) => Condition(id, "Knocked Down", ConditionId.Prone, Battle.KnockdownMs);

    /// <summary>A mark with advantage that the next attack on the bearer uses up (the tables' "Marked").</summary>
    private static AuraDefinition MarkedFor(string id, int ms) =>
        new() { Id = id, Name = "Marked", Condition = ConditionId.Marked, DurationMs = ms, UsedBy = AuraUse.AttackTaken };

    /// <summary>The Hivekeeper's honey: 2 HP every 3 s for 9 s. Can't be cleansed.</summary>
    private static readonly AuraDefinition Honey = new()
    {
        Id = "honey-salve", Name = "Honey Salve", Beneficial = true, DurationMs = 3 * Turn, TickDice = D("2"), TickHeals = true, Uncleansable = true,
    };

    /// <summary>Control conditions a foe can apply, which Choose It Yourself removes.</summary>
    private static readonly ConditionId[] ControlConditions =
    {
        ConditionId.Stunned, ConditionId.Frozen, ConditionId.Restrained, ConditionId.Prone, ConditionId.Charmed, ConditionId.Frightened, ConditionId.Blinded,
    };

    /// <summary>A passive's fight-start head start: Focus for the whole party.</summary>
    private static Effect PartyFocus(int amount) => new() { Kind = EffectType.Focus, Amount = amount, On = EffectOn.AllAllies };
}
