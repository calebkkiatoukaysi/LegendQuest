using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// One spot at a map's camp where someone waiting to join the party stands, like a table seat in
/// the Gilded Flagon.
/// </summary>
/// <remarks>The first person in SaveData.Camp stands at the first spot, the next at the second, and so on.</remarks>
/// <param name="Id">Id in the map file.</param>
/// <param name="Feet">Where they stand, in world pixels.</param>
/// <param name="Facing">Which way they face when idle.</param>
public sealed record MapCamp(string Id, Vector2 Feet, Direction Facing);
