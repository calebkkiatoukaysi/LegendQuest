using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// One kind of prop: its image, how much floor it blocks, whether it's on the floor or a wall, and
/// any light it gives. Chests, doors and levers are props too, with a frame for each state.
/// </summary>
/// <remarks>
/// A prop stands on its foot (the middle of its bottom edge), same as people, so they sort against
/// each other the same way. The footprint is measured up from the foot, like the lobby props in
/// The Black Box.
/// </remarks>
public sealed class PropDefinition
{
    /// <summary>Id used in map files.</summary>
    public required string Id { get; init; }

    /// <summary>Content name of its image.</summary>
    public required string Texture { get; init; }

    /// <summary>Number of frames side by side in the image. Two for anything that opens, closed first.</summary>
    public int Frames { get; init; } = 1;

    /// <summary>Blocked floor, width and depth in art pixels, measured up from the foot. Zero to walk through it.</summary>
    public Point Footprint { get; init; }

    /// <summary>Width of a walkable gap in the middle of the footprint, in art pixels, for arches. Zero for none.</summary>
    public int Gap { get; init; }

    /// <summary>Floor, wall or ground.</summary>
    public PropPlacement Placement { get; init; } = PropPlacement.Floor;

    /// <summary>How far above its foot it sorts against people, in art pixels. Zero for most; the ship sorts from its far rail so people on deck draw on it.</summary>
    public int SortRise { get; init; }

    /// <summary>The light it gives, or null.</summary>
    public PropLight Light { get; init; }
}
