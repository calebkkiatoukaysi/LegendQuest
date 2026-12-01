namespace LegendQuest;

/// <summary>
/// Which enemy rows an attack can hit, and from which of your rows.
/// </summary>
/// <remarks>
/// "The opposing front" is always the other side's effective front row, which is their back row
/// when nobody stands in front of it. Add new ones at the end.
/// </remarks>
public enum Reach
{
    /// <summary>Uses the weapon in hand: Reach for a reach weapon, Ranged for a ranged one, Melee otherwise.</summary>
    Weapon,

    /// <summary>Only from your side's effective front row, and only at the opposing front.</summary>
    Melee,

    /// <summary>Spears and whips: from your front row at either of their rows, from your back row at the opposing front only.</summary>
    Reach,

    /// <summary>Bows and spells: from anywhere, at anyone.</summary>
    Ranged,

    /// <summary>Skills that say so (Backstab): from anywhere, at anyone.</summary>
    AnyRow,
}
