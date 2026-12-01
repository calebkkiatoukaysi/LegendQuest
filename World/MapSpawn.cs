using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// A spot on a map where the party can arrive, and which way they face.
/// </summary>
/// <param name="Feet">Foot position in world pixels.</param>
/// <param name="Facing">Facing on arrival. Usually into the map.</param>
public sealed record MapSpawn(Vector2 Feet, Direction Facing);
