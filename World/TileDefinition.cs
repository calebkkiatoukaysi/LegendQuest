namespace LegendQuest.World;

/// <summary>
/// One kind of tile in a tileset: its name, how many variants it has, whether it blocks, and its
/// footstep sound.
/// </summary>
/// <remarks>
/// Variants sit side by side on the sheet, and the map picks one per cell from its position so a
/// grass field doesn't repeat, like The Black Box's lobby floor. A tile can also be a block of
/// several tiles each way drawn as one image: each cell shows its part of the block, and the
/// variant is picked per block. A tile can also animate: each variant is then a few frames in a row.
/// </remarks>
public sealed class TileDefinition
{
    /// <summary>Its name. Map files use this in their [legend].</summary>
    public required string Name { get; init; }

    /// <summary>How many variants are on the sheet, side by side.</summary>
    public int Variants { get; init; } = 1;

    /// <summary>Frames per variant, side by side on the sheet. 1 for a still tile.</summary>
    /// <remarks>Water ripples and the ship lanterns swing. Each cell (or block) starts on its own frame so the whole harbor doesn't ripple in sync.</remarks>
    public int Frames { get; init; } = 1;

    /// <summary>Seconds per frame for an animated tile.</summary>
    public float FrameSeconds { get; init; }

    /// <summary>How many tiles across (and down) one image of it is. 1 for a normal tile.</summary>
    /// <remarks>Questeria's ground uses blocks of 3 because the paving and grass were painted three tiles across, and cutting them smaller lost the pattern.</remarks>
    public int Block { get; init; } = 1;

    /// <summary>Whether you can't stand on it: a wall, water, rubble.</summary>
    /// <remarks>tools/rooms/convert_maps.py reads this to put a room's floor band on standable ground and its walls behind.</remarks>
    public bool Solid { get; init; }

    /// <summary>Whether it has edges: four extra frames after its variants, for its north, east, south and west sides where the next ground is different.</summary>
    /// <remarks>Tilemap places them, so a lawn gets a curb and water gets a quay wall wherever a map puts them, without tiles for every corner.</remarks>
    public bool Edged { get; init; }

    /// <summary>Footstep surface.</summary>
    public Surface Surface { get; init; } = Surface.Stone;
}
