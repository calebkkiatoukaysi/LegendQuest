using System;
using System.Collections.Generic;

namespace LegendQuest.World;

/// <summary>
/// Every tileset, by the id map files use.
/// </summary>
/// <remarks>
/// Tile lists are in sheet order: tools/rooms/paint_tiles.py paints every sheet from these lists
/// (read from this file), 64 texels per tile. Tilemap throws when it loads a sheet of the wrong
/// size, which is how a mismatch shows up.
/// </remarks>
public static class TilesetCatalog
{
    /// <summary>Texels per tile on every sheet. All are painted by tools/rooms/paint_tiles.py, one texel per screen pixel.</summary>
    private const int PaintedTexels = 64;

    /// <summary>Seconds per water ripple frame. Same for the harbor and the night sea.</summary>
    private const float WaterFrameSeconds = 0.35f;

    /// <summary>Seconds per frame for the lanterns swinging on the Gull's Wager rail.</summary>
    private const float LanternFrameSeconds = 0.3f;

    /// <summary>Questeria and its harbor: plaza slabs, terrace, cobbles, lawns, sand, water and boardwalk. Everything standing on them is a prop.</summary>
    /// <remarks>
    /// Drawn by tools/generate_harbour.py, which must list them in the same order. Lawns have a curb,
    /// water has a quay wall and coping lip, and the boardwalk has a front beam, all drawn by Tilemap
    /// wherever they meet something else. Water ripples with four frames per variant.
    /// </remarks>
    private static readonly TilesetDefinition Questeria = new()
    {
        Id = "questeria",
        Texture = "Tiles/questeria",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            new() { Name = "plaza", Variants = 6 },
            new() { Name = "terrace", Variants = 2 },
            new() { Name = "cobble", Variants = 3 },
            new() { Name = "grass", Variants = 4, Edged = true, Surface = Surface.Grass },
            new() { Name = "sand", Variants = 2, Surface = Surface.Grass },
            new() { Name = "water", Variants = 3, Frames = 4, FrameSeconds = WaterFrameSeconds, Edged = true, Solid = true },
            new() { Name = "planks", Variants = 4, Edged = true },
        },
    };

    /// <summary>The Gull's Wager: the night sea around her, deck, rails, side, hatch, bow and stern, bowsprit, and the lanterns swinging on her rail.</summary>
    /// <remarks>
    /// Drawn by tools/generate_harbour.py in daylight colors; the deck map is dark and its lanterns
    /// light it. The bow and stern are 9x9 blocks on the detail layer, painted whole so the rails curve
    /// around them; the ground under them says where you can stand. The bowsprit is a block of three
    /// continuing from the bow, and the hatch a block of two.
    /// </remarks>
    private static readonly TilesetDefinition Ship = new()
    {
        Id = "ship",
        Texture = "Tiles/ship",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            new() { Name = "sea", Variants = 3, Frames = 4, FrameSeconds = WaterFrameSeconds, Solid = true },
            new() { Name = "deck", Variants = 3 },
            new() { Name = "rail-n", Variants = 2, Solid = true },
            new() { Name = "rail-s", Variants = 2, Solid = true },
            new() { Name = "hull", Variants = 2, Solid = true },
            new() { Name = "hatch", Block = 2, Solid = true },
            new() { Name = "bow", Block = 9 },
            new() { Name = "stern", Block = 9 },
            new() { Name = "bowsprit", Block = 3 },
            new() { Name = "lantern", Frames = 4, FrameSeconds = LanternFrameSeconds },
        },
    };

    /// <summary>Inside Questeria's buildings: wood and stone floors, the rug, and the walls.</summary>
    /// <remarks>
    /// Drawn by tools/generate_interiors.py. The back wall shows its face, two tiles tall (plaster with
    /// a beam over paneling), and the other walls only show their tops, so the room is open toward
    /// you. The rug has a border drawn wherever it meets the floor.
    /// </remarks>
    private static readonly TilesetDefinition Interior = new()
    {
        Id = "interior",
        Texture = "Tiles/interior",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            new() { Name = "floor-wood", Variants = 3 },
            new() { Name = "floor-stone", Variants = 2 },
            new() { Name = "rug", Edged = true },
            new() { Name = "wall-top", Solid = true },
            new() { Name = "wall-face", Variants = 3, Solid = true },
            new() { Name = "wall-base", Variants = 2, Solid = true },
        },
    };

    /// <summary>The barrow: stone floors, walls seen from above and from the front, and debris.</summary>
    /// <remarks>
    /// Drawn by tools/generate_world.py, which must list them in the same order. Floors are 2x2 blocks
    /// so slabs can vary in size. The worn floor and the shadowed floor next to walls use the same
    /// blocks so they blend into the floor around them, which means they need the same variant count.
    /// </remarks>
    private static readonly TilesetDefinition Crypt = new()
    {
        Id = "crypt",
        Texture = "Tiles/crypt",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground.
            new() { Name = "floor", Variants = 4, Block = 2 },
            new() { Name = "floor-worn", Variants = 4, Block = 2 },
            new() { Name = "floor-shadow", Variants = 4, Block = 2 },
            new() { Name = "steps" },

            // Walls: the top seen from above, then the two rows of its face. The niche and carving go in
            // the upper row.
            new() { Name = "wall-top", Variants = 2, Solid = true },
            new() { Name = "wall-face", Variants = 3, Solid = true },
            new() { Name = "wall-niche", Solid = true },
            new() { Name = "wall-carving", Solid = true },
            new() { Name = "wall-base", Variants = 2, Solid = true },

            // Detail, drawn over the floor. Cobwebs go in a room's top left and top right corners.
            new() { Name = "rubble", Solid = true },
            new() { Name = "bones", Variants = 2 },
            new() { Name = "cobweb" },
            new() { Name = "cobweb-ne" },
        },
    };

    /// <summary>The old road: grass, fallen leaves, the road, undergrowth, and debris on them.</summary>
    /// <remarks>
    /// Drawn by tools/generate_world.py, which must list them in the same order. The leaves, road and
    /// undergrowth have edges that Tilemap draws wherever they meet other ground: grass over the
    /// leaves, a verge along the road, and the undergrowth's top and face. Trees, bushes, stumps and
    /// logs are props standing on their feet, so their crowns overlap and the ones in front hide you.
    /// </remarks>
    private static readonly TilesetDefinition Forest = new()
    {
        Id = "forest",
        Texture = "Tiles/forest",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground. The undergrowth under the deep woods can't be walked through.
            new() { Name = "grass", Variants = 4, Surface = Surface.Grass },
            new() { Name = "leaves", Variants = 4, Edged = true, Surface = Surface.Grass },
            new() { Name = "road", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "undergrowth", Variants = 2, Edged = true, Solid = true },

            // Detail, drawn over the ground. It all stays off its tile's edges so a patch has a ragged edge,
            // except the ruts, which continue along the road.
            new() { Name = "moss", Variants = 2 },
            new() { Name = "tuft", Variants = 2 },
            new() { Name = "fern", Variants = 2 },
            new() { Name = "flowers", Variants = 2 },
            new() { Name = "pebbles", Variants = 2 },
            new() { Name = "roots", Variants = 2 },
            new() { Name = "ruts", Variants = 2 },
            new() { Name = "litter", Variants = 2 },
        },
    };

    /// <summary>The meadows around Questeria, the old road and Thornbridge: grass, long grass, footpaths and road, plowed fields, the stream and its ford, hedges, the top of the city wall, and flowers, clover, crops and other detail.</summary>
    /// <remarks>
    /// Drawn by tools/generate_meadow.py, which must list them in the same order. Grass is the base,
    /// so it has no edges: long grass gets short grass around it, paths and road a verge, fields grass
    /// growing over them, the stream a bank and foam line, the ford wet gravel, hedges a lit top and
    /// shaded face, and the wall its parapet. The stream and ford ripple with four frames per variant,
    /// like the harbor. The ford is shallow enough to wade, so a path can cross without a bridge.
    /// Trees, the farm, the bridge, the gate and the camp are props.
    /// </remarks>
    private static readonly TilesetDefinition Meadow = new()
    {
        Id = "meadow",
        Texture = "Tiles/meadow",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground. The stream, hedges and wall block walking, and the wall blocks sight.
            new() { Name = "grass", Variants = 6, Surface = Surface.Grass },
            new() { Name = "long-grass", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "path", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "road", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "soil", Variants = 2, Edged = true, Surface = Surface.Grass },
            new() { Name = "stream", Variants = 3, Frames = 4, FrameSeconds = WaterFrameSeconds, Edged = true, Solid = true },
            new() { Name = "ford", Variants = 2, Frames = 4, FrameSeconds = WaterFrameSeconds, Edged = true, Surface = Surface.Grass },
            new() { Name = "hedge", Variants = 2, Edged = true, Solid = true },
            new() { Name = "wall", Variants = 2, Edged = true, Solid = true },

            // Detail, drawn over the ground. It all stays off its tile's edges so a patch has a ragged edge,
            // except the ruts and crops, which continue along the road and furrows. Lilies go on the stream
            // and stepping stones on the ford.
            new() { Name = "flowers", Variants = 4 },
            new() { Name = "clover", Variants = 2 },
            new() { Name = "tuft", Variants = 2 },
            new() { Name = "pebbles", Variants = 2 },
            new() { Name = "ruts", Variants = 2 },
            new() { Name = "reeds", Variants = 2 },
            new() { Name = "lilies", Variants = 2 },
            new() { Name = "crops", Variants = 2 },
            new() { Name = "stepping", Variants = 2 },
            new() { Name = "petals", Variants = 2 },
        },
    };

    /// <summary>Seconds per frame for the oil swirling on the tar. Slower than water, since tar is thick.</summary>
    private const float TarFrameSeconds = 0.45f;

    /// <summary>The Mirewood: three grasses from lush to rotten, fallen and rotten leaves, gloom moss, the rangers' trail, the tar-streaked stream, undergrowth, the quarry rock, and detail on them.</summary>
    /// <remarks>
    /// Drawn by tools/generate_mirewood.py, which must list them in the same order. The three grasses
    /// share their lighting, so only the color changes where they meet. Leaves, moss, trail, stream,
    /// undergrowth and the rock top have edges that Tilemap draws wherever they meet other ground:
    /// grass over the leaves and moss, a verge on the trail, stream banks, and the rock's lip where
    /// its face drops off. The stream and the tar on it animate with four frames per variant. The trees
    /// are props, like the old road's.
    /// </remarks>
    private static readonly TilesetDefinition Mirewood = new()
    {
        Id = "mirewood",
        Texture = "Tiles/mirewood",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground, lush at the west edge and rotten near the quarry. Undergrowth and rock block walking.
            new() { Name = "grass", Variants = 4, Surface = Surface.Grass },
            new() { Name = "grass-wilt", Variants = 4, Surface = Surface.Grass },
            new() { Name = "grass-rot", Variants = 4, Surface = Surface.Grass },
            new() { Name = "leaves", Variants = 4, Edged = true, Surface = Surface.Grass },
            new() { Name = "leaves-blackvein", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "gloom-moss", Variants = 2, Edged = true, Surface = Surface.Grass },
            new() { Name = "trail", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "tar-stream", Variants = 3, Frames = 4, FrameSeconds = TarFrameSeconds, Edged = true, Solid = true },
            new() { Name = "undergrowth", Variants = 2, Edged = true, Solid = true },
            new() { Name = "undergrowth-rot", Variants = 2, Edged = true, Solid = true },

            // The rock: its top seen from above, then the two rows of its cut face.
            new() { Name = "cliff-top", Variants = 2, Edged = true, Solid = true },
            new() { Name = "cliff-face", Variants = 2, Solid = true },
            new() { Name = "cliff-base", Variants = 2, Solid = true },

            // Detail, drawn over the ground and kept off its tile's edges. Brambles go over the undergrowth,
            // and the thick tar on the stream animates with it.
            new() { Name = "tuft", Variants = 2 },
            new() { Name = "flowers", Variants = 2 },
            new() { Name = "fern", Variants = 2 },
            new() { Name = "pebbles", Variants = 2 },
            new() { Name = "roots", Variants = 2 },
            new() { Name = "litter", Variants = 2 },
            new() { Name = "veins", Variants = 2 },
            new() { Name = "tuft-dead", Variants = 2 },
            new() { Name = "toadstools", Variants = 2 },
            new() { Name = "tar-spatter", Variants = 2 },
            new() { Name = "brambles", Variants = 2 },
            new() { Name = "tar-slick", Variants = 2, Frames = 4, FrameSeconds = TarFrameSeconds },
        },
    };

    /// <summary>The Old Quarry: cut stone floors, black-veined floor, broken ground full of roots, welling tar, walls, and debris.</summary>
    /// <remarks>
    /// Drawn by tools/generate_mirewood.py, which must list them in the same order. Laid out like the
    /// barrow: floors are 2x2 blocks, and the shadowed floor and black-veined floor use the same
    /// blocks so they blend into the floor around them and need its variant count. Walls show their
    /// top from above and two rows of face, with roots and the crystal in the upper row. The roots and
    /// tar have edges; the tar animates like the Mirewood's.
    /// </remarks>
    private static readonly TilesetDefinition Quarry = new()
    {
        Id = "quarry",
        Texture = "Tiles/quarry",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground.
            new() { Name = "floor", Variants = 4, Block = 2 },
            new() { Name = "floor-shadow", Variants = 4, Block = 2 },
            new() { Name = "black-vein-floor", Variants = 4, Block = 2 },
            new() { Name = "root-floor", Variants = 2, Edged = true, Surface = Surface.Grass },
            new() { Name = "tar-seep", Variants = 2, Frames = 4, FrameSeconds = TarFrameSeconds, Edged = true, Solid = true },
            new() { Name = "ramp", Surface = Surface.Grass },

            // Walls: the top seen from above, then the two rows of its face.
            new() { Name = "wall-top", Variants = 2, Solid = true },
            new() { Name = "wall-face", Variants = 3, Solid = true },
            new() { Name = "wall-roots", Solid = true },
            new() { Name = "wall-crystal", Solid = true },
            new() { Name = "wall-base", Variants = 2, Solid = true },

            // Detail, drawn over the floor.
            new() { Name = "rubble", Solid = true },
            new() { Name = "gravel", Variants = 2 },
            new() { Name = "roots", Variants = 2 },
            new() { Name = "shards", Variants = 2 },
            new() { Name = "fungus", Variants = 2 },
            new() { Name = "tools" },
        },
    };

    /// <summary>Sunspire Keep: polished marble, gold-jointed marble, the royal carpet, the dais and its steps, and three-tile-tall walls with tall windows.</summary>
    /// <remarks>
    /// Drawn by tools/generate_keep.py, which must list them in the same order. The marble squares
    /// line up across tiles, so variants mix with no seams. The carpet's crimson and gold border and
    /// the dais's gold rim (and front riser) are drawn wherever they meet other ground. A wall face is
    /// three rows: cornice, courses, and blue dado. A window is its own two tiles, the arch in the
    /// cornice row and the glass and sill below, so a map can place each one exactly.
    /// </remarks>
    private static readonly TilesetDefinition Keep = new()
    {
        Id = "keep",
        Texture = "Tiles/keep",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Floors.
            new() { Name = "marble", Variants = 3 },
            new() { Name = "marble-gold", Variants = 2 },
            new() { Name = "carpet", Variants = 2, Edged = true },
            new() { Name = "dais", Variants = 2, Edged = true },
            new() { Name = "steps" },

            // Walls: the top seen from above, then the three rows of its face, and the window.
            new() { Name = "wall-top", Variants = 2, Solid = true },
            new() { Name = "wall-high", Variants = 2, Solid = true },
            new() { Name = "wall-face", Variants = 3, Solid = true },
            new() { Name = "wall-base", Variants = 2, Solid = true },
            new() { Name = "window-high", Solid = true },
            new() { Name = "window", Solid = true },
        },
    };

    /// <summary>The Old Crown Vault under the Sunspire: pale polished floors with gold inlay, traps, walls with a gilded cornice, and the earth the Hollowed sappers dug through.</summary>
    /// <remarks>
    /// Drawn by tools/generate_vault.py, which must list them in the same order. Floors are 2x2 blocks
    /// like the barrow's, and the shadowed floor and cracked floor use the same blocks, so they need the
    /// same variant count. The sun crest is a 2x2 block, so it goes on an even column and row. Tilemap
    /// draws the inlay's gold band, the pit's far wall and lips, and the broken slab ends around the
    /// earth wherever they meet other ground.
    /// </remarks>
    private static readonly TilesetDefinition Vault = new()
    {
        Id = "vault",
        Texture = "Tiles/vault",
        TileTexels = PaintedTexels,
        Tiles = new TileDefinition[]
        {
            // Ground. The pit blocks walking but not sight, like rubble.
            new() { Name = "floor", Variants = 4, Block = 2 },
            new() { Name = "floor-shadow", Variants = 4, Block = 2 },
            new() { Name = "floor-cracked", Variants = 4, Block = 2 },
            new() { Name = "inlay", Variants = 3, Edged = true },
            new() { Name = "sun-crest", Block = 2 },
            new() { Name = "pressure-plate", Variants = 2 },
            new() { Name = "pit", Edged = true, Solid = true },
            new() { Name = "earth", Variants = 3, Edged = true, Surface = Surface.Grass },
            new() { Name = "tunnel", Variants = 3, Surface = Surface.Grass },
            new() { Name = "steps" },

            // Walls: the top seen from above, then the two rows of its face, with the crest and niche in
            // the upper row; plus the earth banks where a tunnel broke through.
            new() { Name = "wall-top", Variants = 2, Solid = true },
            new() { Name = "wall-face", Variants = 3, Solid = true },
            new() { Name = "wall-crest", Solid = true },
            new() { Name = "wall-niche", Solid = true },
            new() { Name = "wall-base", Variants = 2, Solid = true },
            new() { Name = "earth-top", Variants = 2, Solid = true },
            new() { Name = "earth-face", Variants = 2, Solid = true },

            // Detail, drawn over the floor. Cobwebs go in a room's top left and top right corners.
            new() { Name = "coins", Variants = 3 },
            new() { Name = "rubble", Variants = 2, Solid = true },
            new() { Name = "debris", Variants = 2 },
            new() { Name = "darts", Variants = 2 },
            new() { Name = "bones" },
            new() { Name = "cobweb" },
            new() { Name = "cobweb-ne" },
        },
    };

    private static readonly Dictionary<string, TilesetDefinition> ById = new();

    /// <summary>Indexes every tileset and checks each one.</summary>
    /// <remarks>Throws on purpose, so a broken tileset is found at startup and not on the map that uses it.</remarks>
    static TilesetCatalog()
    {
        foreach (TilesetDefinition tileset in new[] { Questeria, Ship, Interior, Crypt, Forest, Meadow, Mirewood, Quarry, Keep, Vault })
        {
            tileset.Validate();
            if (!ById.TryAdd(tileset.Id, tileset))
                throw new InvalidOperationException($"Two tilesets are called {tileset.Id}.");
        }
    }

    /// <summary>Looks up a tileset by its map file id.</summary>
    public static bool TryGet(string id, out TilesetDefinition tileset) => ById.TryGetValue(id ?? string.Empty, out tileset);
}
