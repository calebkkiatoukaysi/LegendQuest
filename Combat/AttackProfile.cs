using LegendQuest.Rules;

namespace LegendQuest.Combat;

/// <summary>
/// One way to attack, worked out once: a party member's weapon with their modifiers, or a foe's attack.
/// </summary>
/// <param name="Name">The weapon's or attack's name.</param>
/// <param name="Bonus">Everything added to the d20.</param>
/// <param name="Damage">Damage on a hit, flat bonuses included.</param>
/// <param name="DamageType">The damage type.</param>
/// <param name="Extra">Extra damage from a magic weapon (the ember dagger's fire), or None.</param>
/// <param name="ExtraType">The extra damage's type.</param>
/// <param name="Reach">Ranged, Reach or Melee.</param>
/// <param name="Properties">The weapon's properties. Finesse and Ranged matter here.</param>
public sealed record AttackProfile(string Name, int Bonus, DiceExpression Damage,
    DamageType DamageType, DiceExpression Extra, DamageType ExtraType, Reach Reach, WeaponProperty Properties)
{
    /// <summary>True for ranged attacks. Prone works the other way against them, and they don't provoke opportunity attacks.</summary>
    public bool Ranged => (Properties & WeaponProperty.Ranged) != 0;

    /// <summary>Average damage including the extra, for the AI.</summary>
    public double AverageDamage => Damage.Average + (Extra.IsNone ? 0.0 : Extra.Average);

    /// <summary>The reach a weapon's properties give it.</summary>
    public static Reach ReachOf(WeaponProperty properties) =>
        (properties & WeaponProperty.Ranged) != 0 ? Reach.Ranged : (properties & WeaponProperty.Reach) != 0 ? Reach.Reach : Reach.Melee;
}
