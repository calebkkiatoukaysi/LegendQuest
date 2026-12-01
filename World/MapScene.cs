namespace LegendQuest.World;

/// <summary>
/// A conversation that plays by itself on a map, the first time it can once you're there.
/// </summary>
/// <remarks>The night deck plays the Prologue's this way as soon as the map loads, and a scene with when= plays the moment its flag is set.</remarks>
/// <param name="Id">Id in the map file. Saved as played under this.</param>
/// <param name="Talk">The conversation's DialogueCatalog id.</param>
/// <param name="Presence">When it can play.</param>
public sealed record MapScene(string Id, string Talk, MapPresence Presence);
