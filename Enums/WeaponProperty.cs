using System;

namespace LegendQuest;

/// <summary>
/// Special weapon properties from the SRD 5.1 weapons table. A weapon can have several.
/// </summary>
/// <remarks>Flags, so a dagger is Finesse | Light | Thrown. ItemDefinition.Has checks for one.</remarks>
[Flags]
public enum WeaponProperty
{
    /// <summary>Nothing special.</summary>
    None = 0,

    /// <summary>Attacks can use Dexterity instead of Strength.</summary>
    Finesse = 1,

    /// <summary>Small enough to dual-wield.</summary>
    Light = 2,

    /// <summary>Too big for small characters to use well.</summary>
    Heavy = 4,

    /// <summary>Needs both hands, so the off hand stays empty.</summary>
    TwoHanded = 8,

    /// <summary>Can be used two-handed for its VersatileDamage.</summary>
    Versatile = 16,

    /// <summary>Shoots out to its Range. An enemy next to you gives disadvantage.</summary>
    Ranged = 32,

    /// <summary>A melee weapon that can be thrown, out to its ThrowRange.</summary>
    Thrown = 64,

    /// <summary>Reaches one tile further than other melee weapons.</summary>
    Reach = 128,

    /// <summary>Slow to load, so only one shot per turn no matter what.</summary>
    Loading = 256,
}
