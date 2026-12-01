namespace LegendQuest.World;

/// <summary>
/// Something that happened on a map, as returned by WorldState: its kind and the line to show.
/// </summary>
/// <param name="Kind">What happened. The screen picks the sound from this.</param>
/// <param name="Text">The line to show, or null if the sound is enough.</param>
public sealed record WorldEvent(WorldEventKind Kind, string Text);
