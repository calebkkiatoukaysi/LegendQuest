using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// The light a prop gives, like a torch in a sconce: a flame and its pool of light.
/// </summary>
/// <param name="Flame">Bottom of the flame, from the prop's foot, in art pixels.</param>
/// <param name="Pool">Center of the light pool, from the prop's foot. For a wall torch it's out on the floor in front of the wall, not at the flame.</param>
/// <param name="Reach">How far the light gets before it's mostly gone, in art pixels.</param>
/// <param name="Strength">Brightness at the center, 0 to 1. Overlapping lights add up.</param>
public sealed record PropLight(Vector2 Flame, Vector2 Pool, float Reach, float Strength);
