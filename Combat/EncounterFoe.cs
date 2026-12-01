namespace LegendQuest.Combat;

/// <summary>
/// One foe in an encounter: its stat block, the map npc that turns on you (if any), and its slot.
/// </summary>
/// <remarks>
/// An npc foe walks from where it stands to its slot; others appear in their slot. A big foe
/// (EnemyDefinition.Big) takes its slot and the one to its right. In a wave, if its slot is taken
/// it goes to the nearest free slot in that row, then the other row, or waits.
/// </remarks>
/// <param name="Enemy">EnemyCatalog id of its stat block.</param>
/// <param name="Npc">Id of the map npc that becomes it, or null if it isn't already there.</param>
/// <param name="Slot">Its slot, always on the foes' side. Slot.Of uses 11-combat.md §1's numbers.</param>
public sealed record EncounterFoe(string Enemy, string Npc, Slot Slot);
