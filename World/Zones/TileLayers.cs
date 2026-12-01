namespace LegendQuest.World;

/// <summary>
/// A room's tile strip: the ground under its floor band (and an interior's back wall) as tileset
/// ids, plus the detail on top.
/// </summary>
/// <remarks>Indexed [x, y] like a map's layers, so Tilemap draws it the same way. Ids count from 1; 0 in Detail means nothing.</remarks>
/// <param name="Tileset">The tileset the ids refer to.</param>
/// <param name="Ground">Ground tiles, one in every cell.</param>
/// <param name="Detail">Detail on the ground, 0 where there's none.</param>
public sealed record TileLayers(TilesetDefinition Tileset, int[,] Ground, int[,] Detail);
