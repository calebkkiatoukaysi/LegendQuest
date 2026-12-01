namespace LegendQuest;

/// <summary>
/// How heavy armor is. Decides how much Dexterity counts and who can wear it.
/// </summary>
/// <remarks>
/// The SRD 5.1 categories, plus None for clothes and robes. Ordered lightest to heaviest because
/// ClassDefinition compares them (trained up to Medium means None, Light and Medium). Keep the order.
/// </remarks>
public enum ArmourCategory
{
    /// <summary>Clothes and robes: 10 + Dexterity, same as no armor.</summary>
    None,

    /// <summary>Padded and leather: full Dexterity.</summary>
    Light,

    /// <summary>Hide, a chain shirt, scale: Dexterity counts up to +2.</summary>
    Medium,

    /// <summary>Chain mail and plate: no Dexterity, and slower without enough Strength.</summary>
    Heavy,
}
