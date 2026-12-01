using LegendQuest.Rules;

namespace LegendQuest.Combat;

/// <summary>
/// One attack from a foe's stat block, SRD style: "Bite. +4 to hit, melee. 2d4+2 piercing."
/// </summary>
/// <param name="Name">Name shown in the log.</param>
/// <param name="Bonus">Added to the d20.</param>
/// <param name="Damage">Damage on a hit, bonus included.</param>
/// <param name="DamageType">The damage type.</param>
/// <param name="Reach">Melee for most, Ranged for a bow or bolt.</param>
/// <param name="Properties">Finesse for Sneak Attack, Ranged for the ranged rules. Usually None.</param>
public sealed record EnemyAttack(string Name, int Bonus, DiceExpression Damage, DamageType DamageType, Reach Reach, WeaponProperty Properties);
