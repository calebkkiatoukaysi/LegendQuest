namespace LegendQuest;

/// <summary>
/// Whether anyone can use a weapon or it needs training, as the SRD 5.1 sorts them.
/// </summary>
/// <remarks>Every class is trained in simple weapons; ClassDefinition says which can use martial ones.</remarks>
public enum WeaponCategory
{
    /// <summary>Daggers, maces, staves, spears, shortbows. Anyone can use them.</summary>
    Simple,

    /// <summary>Swords, axes, hammers, longbows. These need training.</summary>
    Martial,
}
