using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// A light pool on a dark map with no visible source, like daylight coming down a stair.
/// </summary>
/// <remarks>A torch is a prop with a light instead. This is for light from somewhere you can't see.</remarks>
/// <param name="Pool">Center of the pool in world pixels.</param>
/// <param name="Reach">How far it reaches before it's mostly gone, in world pixels.</param>
/// <param name="Strength">Brightness at the center, 0 to 1.</param>
/// <param name="Id">Id in the zone file, or null. Map lights only had ids for their own checks.</param>
public sealed record MapLight(Vector2 Pool, float Reach, float Strength, string Id = null);
