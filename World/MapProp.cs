using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// A prop placed on a map, and where its base is.
/// </summary>
/// <param name="Prop">The prop.</param>
/// <param name="Foot">Middle of its bottom edge, in world pixels.</param>
/// <param name="Presence">When it's there.</param>
/// <param name="Id">Id in the zone file, so a cue can show or hide it, or null. Map props are only named by type.</param>
public sealed record MapProp(PropDefinition Prop, Vector2 Foot, MapPresence Presence, string Id = null);
