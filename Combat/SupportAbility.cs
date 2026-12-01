using LegendQuest.Rules;

namespace LegendQuest.Combat;

/// <summary>
/// What a support does at the end of a round: its targets, damage and condition. It always hits.
/// </summary>
/// <param name="Text">What its banner says it does.</param>
/// <param name="Target">Who it hits.</param>
/// <param name="Damage">Damage rolled on each target, or None.</param>
/// <param name="Type">The damage type.</param>
/// <param name="Condition">A condition applied to each target, or null.</param>
/// <param name="Turns">How many of the target's turns the condition lasts.</param>
/// <param name="Foe">For SupportTarget.Foe, the foe it targets, which must be in this fight. Null otherwise.</param>
public sealed record SupportAbility(string Text, SupportTarget Target, DiceExpression Damage, DamageType Type,
    ConditionId? Condition = null, int Turns = 0, string Foe = null)
{
    /// <summary>Real-time condition length in ms. Defaults to Turns at 3 s per turn.</summary>
    public int ConditionMs { get; init; } = -1;

    /// <summary>How long the condition lasts in real time.</summary>
    public int LastsMs => ConditionMs >= 0 ? ConditionMs : Turns * 3000;
}
