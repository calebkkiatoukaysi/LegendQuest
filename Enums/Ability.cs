namespace LegendQuest;

/// <summary>
/// The six ability scores, same as 5e.
/// </summary>
/// <remarks>Saves store scores by these names, so don't rename them. Reordering is fine.</remarks>
public enum Ability
{
    /// <summary>Strength: hitting hard, lifting, forcing doors.</summary>
    Strength,

    /// <summary>Dexterity: balance, aim, quick hands, light armour.</summary>
    Dexterity,

    /// <summary>Constitution: toughness. It adds to hit points.</summary>
    Constitution,

    /// <summary>Intelligence: learning and reasoning. A wizard casts with it.</summary>
    Intelligence,

    /// <summary>Wisdom: noticing things and reading people. A cleric casts with it.</summary>
    Wisdom,

    /// <summary>Charisma: persuading people.</summary>
    Charisma,
}
