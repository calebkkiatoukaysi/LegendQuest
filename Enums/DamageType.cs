namespace LegendQuest;

/// <summary>
/// The SRD 5.1 damage types.
/// </summary>
/// <remarks>The combat log shows it, and resistances and weaknesses will use it later. Add new ones at the end.</remarks>
public enum DamageType
{
    /// <summary>Blades and axes.</summary>
    Slashing,

    /// <summary>Points: daggers, spears, arrows, teeth.</summary>
    Piercing,

    /// <summary>Blunt: maces, hammers, staves, falls.</summary>
    Bludgeoning,

    /// <summary>Flame.</summary>
    Fire,

    /// <summary>Frost and ice.</summary>
    Cold,

    /// <summary>Lightning.</summary>
    Lightning,

    /// <summary>A blast of sound.</summary>
    Thunder,

    /// <summary>Holy light and sunlight.</summary>
    Radiant,

    /// <summary>Life-draining cold.</summary>
    Necrotic,

    /// <summary>Venom and toxins.</summary>
    Poison,

    /// <summary>Attacks on the mind.</summary>
    Psychic,

    /// <summary>Pure magic.</summary>
    Force,

    /// <summary>Corrosive damage.</summary>
    Acid,
}
