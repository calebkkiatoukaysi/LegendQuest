namespace LegendQuest;

/// <summary>
/// What a condition on a conversation line or option checks.
/// </summary>
public enum ConditionKind
{
    /// <summary>A flag is set.</summary>
    Flag,

    /// <summary>A flag isn't set.</summary>
    NotFlag,

    /// <summary>A meter is at or above a number.</summary>
    MeterAtLeast,

    /// <summary>A meter is below a number.</summary>
    MeterBelow,

    /// <summary>You talk in a certain voice.</summary>
    Voice,

    /// <summary>Someone is in the party.</summary>
    InParty,

    /// <summary>You're a certain class.</summary>
    Class,

    /// <summary>Someone isn't in the party: at camp, away, or never recruited.</summary>
    NotInParty,

    /// <summary>One meter is above another, or at or above it.</summary>
    MeterCompare,

    /// <summary>The story is in a certain act.</summary>
    Act,

    /// <summary>A key item is in the bag.</summary>
    HasItem,

    /// <summary>A key item isn't in the bag.</summary>
    LacksItem,

    /// <summary>At least one of several other conditions is true.</summary>
    AnyOf,

    /// <summary>The purse has at least this much gold.</summary>
    GoldAtLeast,
}
