namespace LegendQuest.Combat;

/// <summary>
/// A change to a running fight from a mid-fight conversation (support-off, fight-add, fight-guest).
/// The screen passes it to Battle.Apply after the conversation ends.
/// </summary>
/// <param name="Kind">What changes.</param>
/// <param name="Id">The support id for SupportOff, the EnemyCatalog id for AddFoes, the guest id for AddGuest.</param>
/// <param name="Count">How many foes for AddFoes. Ignored otherwise.</param>
public sealed record FightOrder(FightOrderKind Kind, string Id, int Count);
