namespace LegendQuest.Combat;

/// <summary>
/// Stopped time on the field. Each round one slot on a side is marked a round ahead, and whoever
/// is there when it fires is Frozen.
/// </summary>
/// <remarks>A stub until M7 and M8. Validation rejects any encounter that has one.</remarks>
/// <param name="Side">Whose slots it hits.</param>
/// <param name="Row">The row it stays in, or null for either.</param>
/// <param name="Turns">How many turns the target stays Frozen.</param>
public sealed record FreezeZone(Side Side, Row? Row = null, int Turns = 2);
