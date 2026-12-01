using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// Every prop a map can place, by the id map files use.
/// </summary>
/// <remarks>
/// Each image is Content/Props/(id).png. Most are cut from my pictures by tools/cut_supplied.py
/// (Questeria, the harbor, furniture, and houses assembled from parts) or tools/generate_world.py
/// (the old road's trees, the barrow's urns and chests). The rest are drawn to match: the barrow's
/// sarcophagus, sconces and doors and the camp by generate_world.py, the ship by
/// generate_harbour.py, and the bed by generate_interiors.py.
/// </remarks>
public static class PropCatalog
{
    /// <summary>Sconce torch light reach. Four tiles, so a hall needs one about every eight.</summary>
    private const float TorchReach = 64f;

    /// <summary>How far the smithy forge lights the street outside its arch.</summary>
    private const float ForgeReach = 72f;

    /// <summary>Ship lantern reach: a bit over two tiles, so the deck between them stays dark.</summary>
    private const float LanternReach = 40f;

    /// <summary>Hearth reach: most of a tavern.</summary>
    private const float HearthReach = 120f;

    /// <summary>Candle stand reach.</summary>
    private const float CandleReach = 52f;

    /// <summary>Campfire reach. Further than a torch, since it's in the open.</summary>
    private const float FireReach = 88f;

    private static readonly PropDefinition[] Table =
    {
        new() { Id = "barrel", Texture = "Props/barrel", Footprint = new Point(12, 6) },
        new() { Id = "crate", Texture = "Props/crate", Footprint = new Point(14, 7) },
        new() { Id = "urn", Texture = "Props/urn", Footprint = new Point(8, 4) },
        new() { Id = "sarcophagus", Texture = "Props/sarcophagus", Footprint = new Point(30, 14) },
        new() { Id = "bedroll", Texture = "Props/bedroll" },
        new() { Id = "campfire", Texture = "Props/campfire", Footprint = new Point(16, 6),
            Light = new PropLight(new Vector2(0f, -4f), new Vector2(0f, -2f), FireReach, 1f) },

        // Usable props. Each has its closed (or up, or asleep) frame first.
        new() { Id = "chest", Texture = "Props/chest", Frames = 2, Footprint = new Point(14, 6) },
        new() { Id = "door", Texture = "Props/door", Frames = 2, Footprint = new Point(32, 6) },
        new() { Id = "gate", Texture = "Props/gate", Frames = 2, Footprint = new Point(32, 6) },
        new() { Id = "lever", Texture = "Props/lever", Frames = 2, Placement = PropPlacement.Wall },
        new() { Id = "sign", Texture = "Props/sign", Footprint = new Point(4, 3) },
        new() { Id = "waypoint", Texture = "Props/waypoint", Frames = 2, Footprint = new Point(12, 5) },

        // The flame is at the top of the handle, 14 art pixels above the mount. Sconces go on the lower
        // row of a wall's face, so the floor starts half a tile below.
        new()
        {
            Id = "sconce", Texture = "Props/sconce", Placement = PropPlacement.Wall,
            Light = new PropLight(new Vector2(0f, -14f), new Vector2(0f, 14f), TorchReach, 1f),
        },

        // A blue urn for the barrow, from my props sheet like the other one.
        new() { Id = "urn-blue", Texture = "Props/urn-blue", Footprint = new Point(12, 5) },

        // The old road's woods: trees and undergrowth tools/generate_world.py cuts from my trees sheet,
        // some in a darker green for the back of the woods, plus logs and mushrooms it draws to match.
        // Trees only block their trunk, so you walk under the crown. The fallen tree across the road
        // blocks it from verge to verge. Ferns, long grass and mushrooms don't block.
        new() { Id = "oak-deep", Texture = "Props/oak-deep", Footprint = new Point(18, 7) },
        new() { Id = "oak-light", Texture = "Props/oak-light", Footprint = new Point(18, 7) },
        new() { Id = "oak-pale", Texture = "Props/oak-pale", Footprint = new Point(18, 7) },
        new() { Id = "oak-amber", Texture = "Props/oak-amber", Footprint = new Point(18, 7) },
        new() { Id = "fir", Texture = "Props/fir", Footprint = new Point(9, 4) },
        new() { Id = "fir-deep", Texture = "Props/fir-deep", Footprint = new Point(9, 4) },
        new() { Id = "stump", Texture = "Props/stump", Footprint = new Point(30, 10) },
        new() { Id = "snag", Texture = "Props/snag", Footprint = new Point(12, 6) },
        new() { Id = "dead-tree", Texture = "Props/dead-tree", Footprint = new Point(12, 6) },
        new() { Id = "bush", Texture = "Props/bush", Footprint = new Point(26, 10) },
        new() { Id = "bush-deep", Texture = "Props/bush-deep", Footprint = new Point(30, 10) },
        new() { Id = "bush-small", Texture = "Props/bush-small", Footprint = new Point(16, 7) },
        new() { Id = "fern", Texture = "Props/fern" },
        new() { Id = "grass-tall", Texture = "Props/grass-tall" },
        new() { Id = "rocks-mossy", Texture = "Props/rocks-mossy", Footprint = new Point(28, 10) },
        new() { Id = "log", Texture = "Props/log", Footprint = new Point(42, 10) },
        new() { Id = "fallen-tree", Texture = "Props/fallen-tree", Footprint = new Point(44, 72) },
        new() { Id = "mushrooms", Texture = "Props/mushrooms" },
        new() { Id = "mushrooms-pale", Texture = "Props/mushrooms-pale" },
    };

    /// <summary>Questeria and harbor props. Buildings block most of their width and a few tiles deep,
    /// so you can walk around but not into them, and their roof hides you when you walk behind. The
    /// gate and flower arch have a gap in the middle to walk through. The ship sorts from its far rail
    /// instead of the water, so people on deck draw on it, and the gangplank from its top end, so
    /// people walking down it draw on it too.</summary>
    private static readonly PropDefinition[] Questeria =
    {
        new() { Id = "palace", Texture = "Props/palace", Footprint = new Point(280, 112) },
        new() { Id = "temple", Texture = "Props/temple", Footprint = new Point(166, 100) },
        new() { Id = "guildhall", Texture = "Props/guildhall", Footprint = new Point(210, 100) },
        new() { Id = "city-gate", Texture = "Props/city-gate", Footprint = new Point(190, 34), Gap = 56 },
        new() { Id = "inn", Texture = "Props/inn", Footprint = new Point(176, 84) },
        new() { Id = "house-ivy", Texture = "Props/house-ivy", Footprint = new Point(124, 78) },
        new() { Id = "house-shop", Texture = "Props/house-shop", Footprint = new Point(162, 78) },
        new() { Id = "house-awning", Texture = "Props/house-awning", Footprint = new Point(140, 78) },
        new() { Id = "house-rose", Texture = "Props/house-rose", Footprint = new Point(132, 78) },
        // Buildings assembled from the parts on my houses sheet. Each one's foot is under the middle of
        // its walls, ignoring anything hanging off the side. The door position (middle of its bottom
        // edge) is given from the foot in art pixels, for the map's entrance.
        // Door 16 right of the foot.
        new() { Id = "townhouse", Texture = "Props/townhouse", Footprint = new Point(58, 84) },
        // Door 2 right of the foot.
        new() { Id = "cottage", Texture = "Props/cottage", Footprint = new Point(80, 62) },
        // Door 15 right of the foot, turret on the left.
        new() { Id = "turret-house", Texture = "Props/turret-house", Footprint = new Point(78, 84) },
        // Door 24 right of the foot, awning on the left, sign off the left corner.
        new() { Id = "bakery", Texture = "Props/bakery", Footprint = new Point(86, 80) },
        // Door on the foot.
        new() { Id = "chapel", Texture = "Props/chapel", Footprint = new Point(130, 70) },
        // Arch 8 left of the foot, with the fire 4 up inside it. Sign off the right corner.
        new()
        {
            Id = "forge", Texture = "Props/forge", Footprint = new Point(62, 70),
            Light = new PropLight(new Vector2(-8f, -4f), new Vector2(-8f, 14f), ForgeReach, 1f),
        },
        // Door 3 left of the foot, tower on the left, banner stand off the right.
        new() { Id = "watch-post", Texture = "Props/watch-post", Footprint = new Point(94, 78) },
        // Door 3 left of the foot, plus an open doorway at the right end.
        new() { Id = "warehouse", Texture = "Props/warehouse", Footprint = new Point(114, 80) },
        // Door 45 right of the foot, under the front gable. Sign off the left corner.
        new() { Id = "gilded-flagon", Texture = "Props/gilded-flagon", Footprint = new Point(138, 82) },
        // Door 19 right of the foot. Sign off the right corner.
        new() { Id = "rusty-anvil", Texture = "Props/rusty-anvil", Footprint = new Point(90, 82) },
        // Door 1 right of the foot, under the awning. Sign off the left corner.
        new() { Id = "fishmonger", Texture = "Props/fishmonger", Footprint = new Point(58, 56) },
        // The Flagon's sign on its own post, for the street. Its foot is the post.
        new() { Id = "gilded-flagon-sign", Texture = "Props/gilded-flagon-sign", Footprint = new Point(6, 4) },
        new() { Id = "garden-wall", Texture = "Props/garden-wall", Footprint = new Point(84, 12) },
        new() { Id = "fountain", Texture = "Props/fountain", Footprint = new Point(118, 56) },
        new() { Id = "statue", Texture = "Props/statue", Footprint = new Point(34, 16) },
        new() { Id = "crystal-pillar", Texture = "Props/crystal-pillar", Footprint = new Point(14, 8) },
        new() { Id = "lamp", Texture = "Props/lamp", Footprint = new Point(7, 4) },
        new() { Id = "banner-pink", Texture = "Props/banner-pink", Footprint = new Point(32, 4) },
        new() { Id = "banner-blue", Texture = "Props/banner-blue", Footprint = new Point(32, 4) },
        new() { Id = "bench", Texture = "Props/bench", Footprint = new Point(42, 8) },
        new() { Id = "table", Texture = "Props/table", Footprint = new Point(42, 10) },
        new() { Id = "planter", Texture = "Props/planter", Footprint = new Point(30, 14) },
        new() { Id = "cypress-pot", Texture = "Props/cypress-pot", Footprint = new Point(16, 8) },
        new() { Id = "flower-cart", Texture = "Props/flower-cart", Footprint = new Point(46, 12) },
        new() { Id = "well-roofed", Texture = "Props/well-roofed", Footprint = new Point(42, 18) },
        new() { Id = "cask", Texture = "Props/cask", Footprint = new Point(10, 6) },
        new() { Id = "water-barrel", Texture = "Props/water-barrel", Footprint = new Point(16, 8) },
        new() { Id = "stall-blue", Texture = "Props/stall-blue", Footprint = new Point(66, 28) },
        new() { Id = "stall-pink", Texture = "Props/stall-pink", Footprint = new Point(64, 28) },
        new() { Id = "stall-teal", Texture = "Props/stall-teal", Footprint = new Point(62, 28) },
        new() { Id = "stall-cloth", Texture = "Props/stall-cloth", Footprint = new Point(64, 28) },
        new() { Id = "cherry-tree", Texture = "Props/cherry-tree", Footprint = new Point(16, 7) },
        new() { Id = "cherry-tree-small", Texture = "Props/cherry-tree-small", Footprint = new Point(12, 6) },
        new() { Id = "oak", Texture = "Props/oak", Footprint = new Point(18, 7) },
        new() { Id = "blossom-tree", Texture = "Props/blossom-tree", Footprint = new Point(16, 7) },
        new() { Id = "cypress", Texture = "Props/cypress", Footprint = new Point(9, 4) },
        new() { Id = "topiary", Texture = "Props/topiary", Footprint = new Point(26, 10) },
        new() { Id = "flower-arch", Texture = "Props/flower-arch", Footprint = new Point(48, 6), Gap = 30 },
        new() { Id = "bush-flowers", Texture = "Props/bush-flowers", Footprint = new Point(28, 10) },
        new() { Id = "bush-pink", Texture = "Props/bush-pink", Footprint = new Point(28, 10) },
        new() { Id = "rocks", Texture = "Props/rocks", Footprint = new Point(26, 10) },
        new() { Id = "flowers-pink", Texture = "Props/flowers-pink", Placement = PropPlacement.Ground },
        new() { Id = "flowers-white", Texture = "Props/flowers-white", Placement = PropPlacement.Ground },
        new() { Id = "flowers-mixed", Texture = "Props/flowers-mixed", Placement = PropPlacement.Ground },
        // The harbor.
        new() { Id = "cargo-crate", Texture = "Props/cargo-crate", Footprint = new Point(20, 10) },
        new() { Id = "cargo-barrel", Texture = "Props/cargo-barrel", Footprint = new Point(16, 8) },
        new() { Id = "sacks", Texture = "Props/sacks", Footprint = new Point(32, 12) },
        new() { Id = "rope-posts", Texture = "Props/rope-posts", Footprint = new Point(38, 6) },
        new() { Id = "bollard", Texture = "Props/bollard", Footprint = new Point(8, 5) },
        new() { Id = "lantern-post", Texture = "Props/lantern-post", Footprint = new Point(6, 4) },
        new() { Id = "signpost", Texture = "Props/signpost", Footprint = new Point(8, 4) },
        // More docks props. The bell hangs from its gallows, so the whole width under it is blocked.
        new() { Id = "harbour-bell", Texture = "Props/harbour-bell", Footprint = new Point(22, 6) },
        new() { Id = "fish-stall", Texture = "Props/fish-stall", Footprint = new Point(54, 26) },
        new() { Id = "net-rack", Texture = "Props/net-rack", Footprint = new Point(38, 4) },
        new() { Id = "washing-line", Texture = "Props/washing-line", Footprint = new Point(38, 4) },
        new() { Id = "crate-open", Texture = "Props/crate-open", Footprint = new Point(18, 9) },
        new() { Id = "crate-apples", Texture = "Props/crate-apples", Footprint = new Point(16, 8) },
        new() { Id = "crate-onions", Texture = "Props/crate-onions", Footprint = new Point(14, 7) },
        new() { Id = "crate-stack", Texture = "Props/crate-stack", Footprint = new Point(26, 12) },
        new() { Id = "barrel-water", Texture = "Props/barrel-water", Footprint = new Point(17, 8) },
        new() { Id = "barrel-salt", Texture = "Props/barrel-salt", Footprint = new Point(15, 7) },
        new() { Id = "sack-pile", Texture = "Props/sack-pile", Footprint = new Point(26, 12) },
        new() { Id = "water-pump", Texture = "Props/water-pump", Footprint = new Point(18, 6) },
        new() { Id = "trough", Texture = "Props/trough", Footprint = new Point(32, 12) },
        new() { Id = "washtub", Texture = "Props/washtub", Footprint = new Point(21, 9) },
        new() { Id = "well-flowers", Texture = "Props/well-flowers", Footprint = new Point(48, 20) },
        // More street props. Lamps with an arm have the post to one side, so they block under the
        // lantern too. None of the lamps give light: prop light comes with a torch-sized flame, which is
        // bigger than a lantern's glass, same as the old lamps.
        new() { Id = "quest-board", Texture = "Props/quest-board", Footprint = new Point(40, 8) },
        new() { Id = "signpost-arrows", Texture = "Props/signpost-arrows", Footprint = new Point(8, 4) },
        new() { Id = "lamp-arm", Texture = "Props/lamp-arm", Footprint = new Point(32, 4) },
        new() { Id = "lamp-double", Texture = "Props/lamp-double", Footprint = new Point(24, 4) },
        new() { Id = "lantern-small", Texture = "Props/lantern-small", Footprint = new Point(10, 5) },
        new() { Id = "planter-stone", Texture = "Props/planter-stone", Footprint = new Point(21, 10) },
        new() { Id = "planter-long", Texture = "Props/planter-long", Footprint = new Point(36, 12) },
        new() { Id = "planter-pink", Texture = "Props/planter-pink", Footprint = new Point(32, 12) },
        new() { Id = "flower-box", Texture = "Props/flower-box", Footprint = new Point(15, 8) },
        new() { Id = "barrel-flowers", Texture = "Props/barrel-flowers", Footprint = new Point(18, 8) },
        new() { Id = "bench-iron", Texture = "Props/bench-iron", Footprint = new Point(37, 8) },
        new() { Id = "bench-plain", Texture = "Props/bench-plain", Footprint = new Point(37, 8) },
        new() { Id = "handcart", Texture = "Props/handcart", Footprint = new Point(29, 10) },
        new() { Id = "fence-iron", Texture = "Props/fence-iron", Footprint = new Point(68, 5) },
        new() { Id = "chalkboard", Texture = "Props/chalkboard", Footprint = new Point(15, 5) },
        new() { Id = "sewer-grate", Texture = "Props/sewer-grate", Placement = PropPlacement.Ground },
        new() { Id = "ship", Texture = "Props/ship", Frames = 7, SortRise = 70 },
        new() { Id = "gangplank", Texture = "Props/gangplank", Frames = 6, SortRise = 48 },
        // The Gull's Wager deck. The lanterns light it; their glass is 26 art pixels up the post.
        new() { Id = "mast", Texture = "Props/mast", Footprint = new Point(14, 6) },
        new()
        {
            Id = "lantern-hanging", Texture = "Props/lantern-hanging", Footprint = new Point(4, 3),
            Light = new PropLight(new Vector2(3f, -24f), new Vector2(0f, 6f), LanternReach, 1f),
        },
        new() { Id = "ship-wheel", Texture = "Props/ship-wheel", Footprint = new Point(14, 6) },
        new() { Id = "rope-coil", Texture = "Props/rope-coil", Placement = PropPlacement.Ground },
        // Interiors: the Gilded Flagon, cottages, shops and warehouses, all from my props sheet except
        // the bed. The hearth and candle stands light the dim rooms. The hearth fire is low in its oven,
        // 20 up; candles are at the top of their stand.
        new() { Id = "bar-counter", Texture = "Props/bar-counter", Footprint = new Point(100, 12) },
        new() { Id = "round-table", Texture = "Props/round-table", Footprint = new Point(22, 9) },
        new() { Id = "stool", Texture = "Props/stool", Footprint = new Point(8, 4) },
        new()
        {
            Id = "hearth", Texture = "Props/hearth", Footprint = new Point(40, 10),
            Light = new PropLight(new Vector2(1f, -20f), new Vector2(0f, 14f), HearthReach, 1f),
        },
        new() { Id = "keg-stack", Texture = "Props/keg-stack", Footprint = new Point(34, 12) },
        new() { Id = "bed", Texture = "Props/bed", Footprint = new Point(30, 34) },
        new() { Id = "wardrobe", Texture = "Props/wardrobe", Footprint = new Point(26, 10) },
        new() { Id = "bookshelf", Texture = "Props/bookshelf", Footprint = new Point(40, 10) },
        new() { Id = "shop-counter", Texture = "Props/shop-counter", Footprint = new Point(56, 12) },
        new()
        {
            Id = "candle-stand", Texture = "Props/candle-stand", Footprint = new Point(6, 4),
            Light = new PropLight(new Vector2(0f, -30f), new Vector2(0f, 4f), CandleReach, 0.8f),
        },
        new() { Id = "chair", Texture = "Props/chair", Footprint = new Point(18, 8) },
        new() { Id = "armchair", Texture = "Props/armchair", Footprint = new Point(22, 10) },
        new() { Id = "desk", Texture = "Props/desk", Footprint = new Point(43, 14) },
        new() { Id = "side-table", Texture = "Props/side-table", Footprint = new Point(24, 10) },
        new() { Id = "book-crate", Texture = "Props/book-crate", Footprint = new Point(19, 8) },
        new() { Id = "potted-plant", Texture = "Props/potted-plant", Footprint = new Point(12, 6) },
        new() { Id = "utensil-rack", Texture = "Props/utensil-rack", Footprint = new Point(29, 10) },
        new() { Id = "tool-rack", Texture = "Props/tool-rack", Footprint = new Point(26, 8) },
        new() { Id = "anvil", Texture = "Props/anvil", Footprint = new Point(27, 12) },
        new() { Id = "tapestry", Texture = "Props/tapestry", Placement = PropPlacement.Wall },
        new() { Id = "rowboat", Texture = "Props/rowboat", Placement = PropPlacement.Ground },
        // Questeria's sign and waypoint: the notice board, and the crystal on its plinth, dim then lit.
        new() { Id = "notice-board", Texture = "Props/notice-board", Footprint = new Point(36, 8) },
        new() { Id = "crystal-stone", Texture = "Props/crystal-stone", Frames = 2, Footprint = new Point(14, 6) },

        // The meadows around Questeria, from tools/generate_meadow.py. The farm: the farmhouse (the
        // cottage with a red roof, so it blocks the same, door 2 right of the foot), the windmill (blocks
        // its tower, not its sails), hay, and fences: a two-tile length with its post at the left end,
        // a single post to end a run, and a one-tile piece running up the screen for a field's side.
        // Wheat and wildflowers don't block, and the scarecrow only blocks its post.
        new() { Id = "farmhouse", Texture = "Props/farmhouse", Footprint = new Point(80, 62) },
        new() { Id = "windmill", Texture = "Props/windmill", Footprint = new Point(52, 22) },
        new() { Id = "hay-bale", Texture = "Props/hay-bale", Footprint = new Point(22, 9) },
        new() { Id = "haystack", Texture = "Props/haystack", Footprint = new Point(42, 14) },
        new() { Id = "fence-wood", Texture = "Props/fence-wood", Footprint = new Point(32, 4) },
        new() { Id = "fence-wood-post", Texture = "Props/fence-wood-post", Footprint = new Point(6, 4) },
        new() { Id = "fence-wood-side", Texture = "Props/fence-wood-side", Footprint = new Point(6, 16) },
        new() { Id = "wheat", Texture = "Props/wheat" },
        new() { Id = "scarecrow", Texture = "Props/scarecrow", Footprint = new Point(6, 4) },
        new() { Id = "wildflowers", Texture = "Props/wildflowers" },
        new() { Id = "wildflowers-yellow", Texture = "Props/wildflowers-yellow" },
        new() { Id = "wildflowers-blue", Texture = "Props/wildflowers-blue" },
        // The great oak by the fork blocks its wide trunk; you walk under its crown.
        new() { Id = "great-oak", Texture = "Props/great-oak", Footprint = new Point(36, 12) },
        // The stone bridge carries the road over the stream. Its deck is three tiles deep, the road's
        // width, and the water on either side keeps you on it. It blocks its two ends on the banks in
        // front of the deck, and like the ship it sorts from its far side, 78 up from its foot, so people
        // on it draw on it.
        new() { Id = "stone-bridge", Texture = "Props/stone-bridge", Footprint = new Point(80, 30), Gap = 48, SortRise = 78 },
        // Thornbridge: Questeria's east gate, which blocks its towers back to the wall with the way
        // through in the middle, and a wall section for either side of it, which sorts from its own foot
        // so people in front draw in front. Then the refugee camp. The cooking fire's flame is under its pot.
        new() { Id = "east-gate", Texture = "Props/east-gate", Footprint = new Point(184, 84), Gap = 44 },
        new() { Id = "city-wall", Texture = "Props/city-wall", Footprint = new Point(68, 8) },
        new() { Id = "tent-ragged", Texture = "Props/tent-ragged", Footprint = new Point(56, 20) },
        new() { Id = "tent-ragged-2", Texture = "Props/tent-ragged-2", Footprint = new Point(62, 20) },
        new()
        {
            Id = "cookfire", Texture = "Props/cookfire", Footprint = new Point(18, 6),
            Light = new PropLight(new Vector2(0f, -6f), new Vector2(0f, -2f), FireReach, 1f),
        },
        new() { Id = "cot", Texture = "Props/cot", Footprint = new Point(32, 8) },
        new() { Id = "healer-station", Texture = "Props/healer-station", Footprint = new Point(46, 10) },
        new() { Id = "refugee-bundle", Texture = "Props/refugee-bundle", Footprint = new Point(22, 6) },

        // The Mirewood: trees tools/generate_mirewood.py cuts from my trees sheet and recolors, with
        // black veins in the bark and grey leaves (only the oak recolors), and the rest drawn to match.
        // Trees only block their trunk, like the road's. Tar pools and bones lie flat under everyone;
        // you can't walk into a pool. The bridge crosses the stream over the trail, so you walk across
        // it. The quarry entrance is an arch: its two posts block, and the dark between them is the way in.
        new() { Id = "tree-blackvein", Texture = "Props/tree-blackvein", Footprint = new Point(18, 7) },
        new() { Id = "tree-blackvein-pale", Texture = "Props/tree-blackvein-pale", Footprint = new Point(18, 7) },
        new() { Id = "tree-blackvein-bare", Texture = "Props/tree-blackvein-bare", Footprint = new Point(12, 6) },
        new() { Id = "oak-turning", Texture = "Props/oak-turning", Footprint = new Point(18, 7) },
        new() { Id = "tar-pool", Texture = "Props/tar-pool", Footprint = new Point(38, 16), Placement = PropPlacement.Ground },
        new() { Id = "gloom-mushroom", Texture = "Props/gloom-mushroom", Footprint = new Point(12, 5) },
        new() { Id = "gloom-mushroom-small", Texture = "Props/gloom-mushroom-small" },
        new() { Id = "ranger-sign", Texture = "Props/ranger-sign", Footprint = new Point(6, 4) },
        new() { Id = "woodcutter-stump", Texture = "Props/woodcutter-stump", Footprint = new Point(32, 10) },
        new() { Id = "ranger-bridge", Texture = "Props/ranger-bridge", Placement = PropPlacement.Ground },
        new() { Id = "quarry-mouth", Texture = "Props/quarry-mouth", Footprint = new Point(72, 8), Gap = 36 },
        new() { Id = "bones", Texture = "Props/bones", Placement = PropPlacement.Ground },

        // The Old Quarry. A root wall is a door with roots tangled across it, then parted, two tiles wide
        // like the barrow doors; Sera parts them, which sets its flag. The crystal is a spike in three
        // states (whole, smashed, cleansed), each in the same spot. Its glow is painted around it, and its
        // light comes from the map, since prop light comes with a torch flame. The courier and his
        // satchel lie flat under everyone.
        new() { Id = "root-wall", Texture = "Props/root-wall", Frames = 2, Footprint = new Point(32, 6) },
        new() { Id = "black-crystal", Texture = "Props/black-crystal", Footprint = new Point(28, 10) },
        new() { Id = "black-crystal-shattered", Texture = "Props/black-crystal-shattered", Footprint = new Point(28, 8) },
        new() { Id = "black-crystal-purified", Texture = "Props/black-crystal-purified", Footprint = new Point(28, 10) },
        new() { Id = "courier-body", Texture = "Props/courier-body", Placement = PropPlacement.Ground },
        new() { Id = "satchel", Texture = "Props/satchel", Placement = PropPlacement.Ground },

        // Sunspire Keep, drawn by tools/generate_keep.py. The throne blocks its step, so the King stands
        // in front of it. Banners hang on the wall and window sunlight lies on the floor, so neither
        // blocks. The arch between the throne room and great hall has the way through in the middle.
        // Brazier coals are 21 up.
        new() { Id = "sun-throne", Texture = "Props/sun-throne", Footprint = new Point(44, 14) },
        new() { Id = "sun-banner", Texture = "Props/sun-banner", Placement = PropPlacement.Wall },
        new() { Id = "pillar-marble", Texture = "Props/pillar-marble", Footprint = new Point(18, 8) },
        new() { Id = "guard-statue", Texture = "Props/guard-statue", Footprint = new Point(26, 10) },
        new()
        {
            Id = "brazier", Texture = "Props/brazier", Footprint = new Point(14, 6),
            Light = new PropLight(new Vector2(0f, -21f), new Vector2(0f, 6f), FireReach, 1f),
        },
        new() { Id = "keep-arch", Texture = "Props/keep-arch", Footprint = new Point(72, 8), Gap = 40 },
        new() { Id = "light-shaft", Texture = "Props/light-shaft", Placement = PropPlacement.Ground },
        new() { Id = "sun-inlay", Texture = "Props/sun-inlay", Placement = PropPlacement.Ground },
        new() { Id = "war-table", Texture = "Props/war-table", Footprint = new Point(62, 14) },
        new() { Id = "royal-desk", Texture = "Props/royal-desk", Footprint = new Point(48, 14) },
        new() { Id = "wine-table", Texture = "Props/wine-table", Footprint = new Point(22, 8) },
        // The stair down to the Old Crown Vault, in the terrace next to the palace: gate shut, and open.
        // The whole stairwell blocks; the way down is the map entrance at its foot.
        new() { Id = "vault-stair-shut", Texture = "Props/vault-stair-shut", Footprint = new Point(48, 38) },
        new() { Id = "vault-stair", Texture = "Props/vault-stair", Footprint = new Point(48, 38) },
        // Tavern furniture missing from my props sheet, drawn by tools/generate_interiors.py: a table
        // with tankards, and a high-backed booth. Whoever sits in the booth stands just in front of its
        // seat, with a table in front of them.
        new() { Id = "tankard-table", Texture = "Props/tankard-table", Footprint = new Point(28, 9) },
        new() { Id = "booth", Texture = "Props/booth", Footprint = new Point(56, 12) },

        // The Old Crown Vault, drawn by tools/generate_vault.py. Gilded lamps go on the lower row of a
        // wall's face like the barrow sconces, flame 14 up, with dart traps next to them. Braziers stand
        // on the floor, coals 20 up. The great doors are four tiles wide and three tall, and only block
        // outside the two-tile way through in the middle. Relic shelves stand against a wall and sort 16
        // up, so Kael can stand on the lowest shelf and still draw in front of it. The sun mosaic and the
        // sappers' hole lie flat under everyone, and nobody can walk into the hole. The relic cases are a
        // crown and an orb under glass, each on a plinth.
        new()
        {
            Id = "vault-sconce", Texture = "Props/vault-sconce", Placement = PropPlacement.Wall,
            Light = new PropLight(new Vector2(0f, -14f), new Vector2(0f, 14f), TorchReach, 1f),
        },
        new()
        {
            Id = "vault-brazier", Texture = "Props/vault-brazier", Footprint = new Point(12, 5),
            Light = new PropLight(new Vector2(0f, -20f), new Vector2(0f, 2f), FireReach, 1f),
        },
        new() { Id = "vault-door", Texture = "Props/vault-door", Frames = 2, Footprint = new Point(32, 6) },
        new() { Id = "vault-lever", Texture = "Props/vault-lever", Frames = 2, Placement = PropPlacement.Wall },
        new() { Id = "vault-chest", Texture = "Props/vault-chest", Frames = 2, Footprint = new Point(16, 6) },
        new() { Id = "relic-shelf", Texture = "Props/relic-shelf", Footprint = new Point(44, 10), SortRise = 16 },
        new() { Id = "gold-pile", Texture = "Props/gold-pile", Footprint = new Point(34, 10) },
        new() { Id = "gold-pile-small", Texture = "Props/gold-pile-small", Footprint = new Point(20, 6) },
        new() { Id = "dart-trap", Texture = "Props/dart-trap", Placement = PropPlacement.Wall },
        new() { Id = "sunheart-pedestal", Texture = "Props/sunheart-pedestal", Footprint = new Point(22, 8) },
        new() { Id = "sun-mosaic", Texture = "Props/sun-mosaic", Placement = PropPlacement.Ground },
        new() { Id = "rubble-heap", Texture = "Props/rubble-heap", Footprint = new Point(42, 12) },
        new() { Id = "sapper-hole", Texture = "Props/sapper-hole", Placement = PropPlacement.Ground, Footprint = new Point(30, 20) },
        new() { Id = "relic-case", Texture = "Props/relic-case", Footprint = new Point(16, 6) },
        new() { Id = "relic-case-orb", Texture = "Props/relic-case-orb", Footprint = new Point(16, 6) },
    };

    /// <summary>Roof colors a house can have. The original is its plain id; the others are
    /// (id)-(color), recolored by tools/cut_supplied.py.</summary>
    private static readonly string[] RoofColours = { "blue", "pink", "teal", "plum" };

    /// <summary>Houses that also come in the other roof colors, and the color each is drawn in.
    /// The shop's roof is half pink, half blue, so it comes in all four.</summary>
    private static readonly (string Id, string Drawn)[] Reroofed =
    {
        ("house-ivy", "blue"), ("house-awning", "blue"), ("house-rose", "pink"), ("house-shop", null),
        ("townhouse", "blue"), ("cottage", "blue"), ("turret-house", "blue"), ("bakery", "blue"),
        ("chapel", "blue"), ("forge", "blue"), ("warehouse", "blue"), ("gilded-flagon", "blue"),
        ("rusty-anvil", "blue"), ("fishmonger", "blue"),
    };

    private static readonly Dictionary<string, PropDefinition> ById = new();

    /// <summary>Indexes the table and checks every row.</summary>
    /// <remarks>Throws on purpose, so a bad row shows up at startup.</remarks>
    static PropCatalog()
    {
        foreach (PropDefinition prop in Table.Concat(Questeria).Concat(OtherRoofs()))
        {
            if (prop.Footprint.X < 0 || prop.Footprint.Y < 0)
                throw new InvalidOperationException($"Prop {prop.Id} has a negative footprint.");
            if (prop.Gap != 0 && (prop.Gap < 0 || prop.Gap >= prop.Footprint.X))
                throw new InvalidOperationException($"Prop {prop.Id} has a gap of {prop.Gap} in a footprint {prop.Footprint.X} wide.");
            if (prop.Frames < 1)
                throw new InvalidOperationException($"Prop {prop.Id} has {prop.Frames} pictures. It needs at least one.");
            if (prop.Light is { } light && (light.Reach <= 0f || light.Strength <= 0f))
                throw new InvalidOperationException($"Prop {prop.Id} gives off a light that reaches nowhere.");
            if (!ById.TryAdd(prop.Id, prop))
                throw new InvalidOperationException($"Two props are called {prop.Id}.");
        }
    }

    /// <summary>Every recolorable house in each of its other roof colors, with the same footprint
    /// and light.</summary>
    /// <returns>A prop for each house in each roof color it isn't drawn in.</returns>
    private static IEnumerable<PropDefinition> OtherRoofs()
    {
        foreach ((string id, string drawn) in Reroofed)
        {
            PropDefinition house = Questeria.Single(prop => prop.Id == id);
            foreach (string colour in RoofColours.Where(other => other != drawn))
            {
                yield return new PropDefinition
                {
                    Id = $"{id}-{colour}", Texture = $"{house.Texture}-{colour}",
                    Footprint = house.Footprint, Gap = house.Gap, Light = house.Light,
                };
            }
        }
    }

    /// <summary>Looks up a prop by its map file id.</summary>
    public static bool TryGet(string id, out PropDefinition prop) => ById.TryGetValue(id ?? string.Empty, out prop);
}
