"""
Cuts ChatGPT's painted creature frames (docs/sprites-for-ChatGPT.md §11.2) into the creatures' sheets.

    python tools/pixel/cut_creature.py                 # every creature that has its frames
    python tools/pixel/cut_creature.py gloomfang thornmother
    python tools/pixel/cut_creature.py gloomfang --out <folder>   # anywhere else, nothing is registered

A source is tools/source/pixel/sprites/creatures/creature-<id>.frames.png: 1536 x 1024, flat magenta,
five columns and two rows, the creature ten times facing right in the game's own ten frames (standing,
four steps, wind-up, strike, cast, hurt, downed). For each creature it:

1. takes the picture off its magenta (key_soft): the backdrop is what's nearly #FF00FF and joined to
   the picture's edge, so a pink inside the creature keeps (the Thornmother's veins are painted in the
   backdrop's own colour, and keep); a gap closed in by the creature (between a wolf's legs and its
   tail) goes too unless the creature's row says to keep them. The two pixels either side of the
   backdrop's edge are un-mixed: one that's part paint and part magenta gets the paint's colour and
   its share of it as alpha, so the edge is soft and has no pink in it;
2. finds the ten figures (whatever's joined together, by the cell its middle is in), and sizes them all
   by the one scale that makes the standing figure as long or as tall as its row says, so the creature
   is the size in a room that Characters/Creatures.cs gives it;
3. stands each figure in its frame: its bottom on the feet line (two art pixels up, as the people's;
   a floating thing a little higher, and all its frames on its row's line, so it doesn't bob to the
   length of its tail), its weight over the middle;
4. resizes each figure once, straight to four texels to an art pixel, which is one texel to a screen
   pixel in a room, the same as the people's sheets. Full colour and soft alpha: no palette and no
   majority colour, which threw the painting's detail away. WalkerSprite reads how fine a sheet is
   from its size;
5. writes Content/Creatures/<id>.png in the walkers' layout, ten columns and four rows (down, left,
   right, up): the painted frames are the right row, mirrored for the left; the game is side-on, so
   the down and up rows, which nothing draws, are the right and left rows again;
6. writes the sheet's line in ASSETS.md.

The frame a creature needs is checked against its row here, which is Characters/Creatures.cs's frame:
change both together. Deterministic. Needs numpy and scipy.
"""

import argparse
import os
import sys

import numpy as np
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "rooms"))
import sourcekit as sk  # noqa: E402

SOURCES = os.path.join(sk.ROOT, "tools", "source", "pixel", "sprites", "creatures")
OUT = os.path.join(sk.CONTENT, "Creatures")

#: The source's grid, and the walkers' sheet.
COLS, ROWS = 5, 2
FRAMES = COLS * ROWS
STAND, DOWNED = 0, 9
#: Texels to an art pixel of the frame in Creatures.cs. A room shows an art pixel as four screen
#: pixels, so this is one texel to a screen pixel.
DENSITY = 4
#: How many art pixels up from the bottom of a frame the feet are (Creatures.FeetLift).
FEET_LIFT = 2
#: How near #FF00FF a pixel is to be backdrop, and how small a speck of paint isn't a figure's.
KEY = np.array([255.0, 0.0, 255.0])
NEAR_KEY = 90.0
SPECK = 12
#: A pixel at the figure's edge that's this pink is the backdrop showing through, and goes.
FRINGE_SPILL = 70.0
#: How many pixels either side of the backdrop's edge can be part paint and part backdrop.
RIM = 2
#: A blended pixel is on the line from its paint's colour to the backdrop's, this near it at most, and
#: its paint is this many pixels away at most.
BLEND_OFF = 40.0
PAINT_REACH = 3.5


class Row:
    """A creature: its sheet's frame in art pixels (Creatures.cs's), how big the standing figure is
    (its length or its height in art pixels), whether the gaps it closes in are backdrop, and how far
    over the feet line it floats."""

    def __init__(self, frame, long=None, tall=None, gaps=True, floats=0, what=""):
        self.frame, self.long, self.tall, self.gaps, self.floats, self.what = frame, long, tall, gaps, floats, what


CREATURES = {
    "sea-wraith": Row((48, 56), tall=42, floats=3,
                      what="a sea-wraith, a drowned sailor gone sea-blue, kelp for hair, a striped shirt in rags and a "
                           "tail of water where its legs were, dripping"),
    "gloomfang": Row((48, 56), long=38,
                     what="the gloomfang, a lean hackled wolf of the Mirewood, violet eyes with black smoke curling up "
                          "off them"),
    "thornmother": Row((104, 88), long=78, gaps=False,
                       what="the Thornmother, a huge corrupted she-bear with thorns grown through her fur, black "
                            "crystal out of her shoulders and violet veins under her coat"),
    "vault-construct": Row((72, 68), tall=58,
                           what="a vault construct, a guardian of dressed stone banded with gold, a gold sun for its "
                                "head"),
}


def key_out(rgba, gaps):
    """The picture off its magenta: uint8 RGBA with hard alpha. The backdrop is what's near the key and
    joined to the picture's edge, and (gaps) whatever else is near it; then the pink fringe goes."""
    rgb = rgba[..., :3].astype(np.float64)
    near = np.sqrt(((rgb - KEY) ** 2).sum(axis=2)) < NEAR_KEY
    labels, _ = ndi.label(near)
    edge = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
    backdrop = np.isin(labels, edge[edge != 0])
    if gaps:
        backdrop |= near
    spill = np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1]
    for _ in range(2):
        beside = ndi.binary_dilation(backdrop, structure=np.ones((3, 3), bool)) & ~backdrop
        backdrop |= beside & (spill >= FRINGE_SPILL) & (gaps | ~near)
    out = rgba.copy()
    out[..., 3] = np.where(backdrop, 0, 255)
    out[backdrop, :3] = 0
    return out


def key_soft(rgba, gaps):
    """The picture off its magenta with a soft edge: float64 premultiplied RGBA, 0..255. The backdrop
    is what's near the key and joined to the picture's edge, and (gaps) whatever else is near it, as
    key_out's. Then the pixels within RIM of its edge are un-mixed, from the inside out. One that's a
    blend of the paint just inside it and the backdrop gets that paint's colour, and its share of it
    as alpha. So does one touching the backdrop that's pink and lighter than the paint under it: the
    painting has a pale halo there that isn't quite a blend. One that's neither (an outline against
    lighter paint) keeps as it is, unless it's pink and pink is backdrop here (gaps), when it goes."""
    rgb = rgba[..., :3].astype(np.float64)
    near = np.sqrt(((rgb - KEY) ** 2).sum(axis=2)) < NEAR_KEY
    labels, _ = ndi.label(near)
    edge = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
    backdrop = np.isin(labels, edge[edge != 0])
    if gaps:
        backdrop |= near
    inside = ndi.distance_transform_cdt(~backdrop, metric="chessboard")
    outside = ndi.distance_transform_cdt(backdrop, metric="chessboard")
    # The backdrop's own colour, measured away from the paint.
    key = np.median(rgb[outside > 2 * RIM], axis=0)
    spill = np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1]
    colour = rgb.copy()
    alpha = np.where(backdrop, 0.0, 1.0)
    # A ring at a time: RIM pixels into the paint, in to out (1 touches the backdrop), then out into the backdrop.
    for depth in list(range(RIM, 0, -1)) + list(range(-1, -RIM - 1, -1)):
        ring = inside == depth if depth > 0 else outside == -depth
        # The paint a ring pixel would be a blend of: the nearest pixel further in that's still there.
        deeper = (inside > max(depth, 0)) & (alpha > 0)
        away, (iy, ix) = ndi.distance_transform_edt(~deeper, return_indices=True)
        paint = colour[iy, ix]
        line = paint - key
        share = np.clip(((rgb - key) * line).sum(axis=2) / np.maximum((line * line).sum(axis=2), 1e-6), 0.0, 1.0)
        off = np.sqrt(((rgb - key - share[..., None] * line) ** 2).sum(axis=2))
        blend = off <= BLEND_OFF
        if depth == 1:
            blend |= (spill >= FRINGE_SPILL) & (rgb.sum(axis=2) > paint.sum(axis=2))
        blend &= ring & (away <= PAINT_REACH)
        alpha[blend] = (share * alpha[iy, ix])[blend]
        colour[blend] = paint[blend]
        if gaps:
            alpha[ring & ~blend & (spill >= FRINGE_SPILL)] = 0.0
    return np.concatenate([colour * alpha[..., None], alpha[..., None] * 255.0], axis=2)


def figures(solid):
    """The ten figures: for each cell, the mask (whole picture's size) of what's solid with its middle
    in that cell, specks left out."""
    h, w = solid.shape
    labels, n = ndi.label(solid, structure=np.ones((3, 3), bool))
    masks = [np.zeros((h, w), bool) for _ in range(FRAMES)]
    if n == 0:
        return masks
    index = np.arange(1, n + 1)
    sizes = ndi.sum(np.ones((h, w)), labels, index)
    centres = ndi.center_of_mass(np.ones((h, w)), labels, index)
    cell_of = np.zeros(n + 1, np.int32) - 1
    for i, (size, (cy, cx)) in enumerate(zip(sizes, centres), 1):
        if size >= SPECK:
            cell_of[i] = min(ROWS - 1, int(cy * ROWS / h)) * COLS + min(COLS - 1, int(cx * COLS / w))
    cells = cell_of[labels]
    for f in range(FRAMES):
        masks[f] = cells == f
    return masks


def box(mask):
    ys, xs = np.nonzero(mask)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def grown(mask, by):
    """Every pixel within by (a square) of one in the mask."""
    return ndi.binary_dilation(mask, structure=np.ones((3, 3), bool), iterations=by)


def cut(ident, row, path):
    """The creature's row of ten frames facing right, uint8 RGBA, DENSITY texels to an art pixel."""
    picture = sk.read_png(path)
    if picture.shape[:2] != (1024, 1536):
        raise sk.SourceError("%s is %dx%d; a frames picture is 1536x1024." % (sk.shown(path), picture.shape[1], picture.shape[0]))
    keyed = key_soft(picture, row.gaps)
    # A figure is measured by what's at least half there. Its soft rim comes along when it's cut out.
    solid = keyed[..., 3] >= 127.5
    masks = figures(solid)
    for f, m in enumerate(masks):
        if not m.any():
            raise sk.SourceError("%s: nothing's painted in cell %d." % (sk.shown(path), f + 1))
    specks = solid & ~np.any(masks, axis=0)
    boxes = [box(m) for m in masks]
    x0, y0, x1, y1 = boxes[STAND]
    # Source pixels to a texel.
    per = ((x1 - x0) / row.long if row.long else (y1 - y0) / row.tall) / DENSITY
    fw, fh = row.frame[0] * DENSITY, row.frame[1] * DENSITY
    feet = (row.frame[1] - FEET_LIFT - row.floats) * DENSITY
    # A floating thing's frames hang from their row's line; a standing one's stand on their own soles.
    lines = [float(np.median([boxes[f][3] for f in range(r * COLS, (r + 1) * COLS) if f != DOWNED])) for r in range(ROWS)]
    pad = RIM + 1
    strip = np.zeros((fh, fw * FRAMES, 4), np.float64)
    for f, (m, (bx0, by0, bx1, by1)) in enumerate(zip(masks, boxes)):
        ax0, ay0 = max(0, bx0 - pad), max(0, by0 - pad)
        ax1, ay1 = min(m.shape[1], bx1 + pad), min(m.shape[0], by1 + pad)
        own = grown(m[ay0:ay1, ax0:ax1], RIM) & ~grown(specks[ay0:ay1, ax0:ax1], RIM)
        one = np.where(own[..., None], keyed[ay0:ay1, ax0:ax1], 0.0)
        w = max(2, int(round((ax1 - ax0) / per)))
        h = max(2, int(round((ay1 - ay0) / per)))
        small = sk.resize(one, w, h)
        middle = (np.nonzero(m)[1].mean() - ax0) / per
        bottom = by1 if not row.floats or f == DOWNED else lines[f // COLS]
        ground = feet if not (row.floats and f == DOWNED) else (row.frame[1] - FEET_LIFT) * DENSITY
        left = int(round(fw / 2 - middle))
        top = int(round(ground - (bottom - ay0) / per))
        # Where the solid figure lands, without the rim.
        fx0, fy0 = left + (bx0 - ax0) / per, top + (by0 - ay0) / per
        fx1, fy1 = left + (bx1 - ax0) / per, top + (by1 - ay0) / per
        if fx0 < 0 or fy0 < 0 or fx1 > fw or fy1 > fh:
            raise sk.SourceError(
                "%s: frame %d is %dx%d art pixels at (%d, %d), outside its %dx%d frame; give it a bigger one here and in "
                "Characters/Creatures.cs." % (ident, f + 1, -(-(fx1 - fx0) // DENSITY), -(-(fy1 - fy0) // DENSITY),
                                              fx0 // DENSITY, fy0 // DENSITY, row.frame[0], row.frame[1]))
        sk.over(strip[:, f * fw:(f + 1) * fw], small, left, top)
    return sk.unpremultiply(strip)


def sheet(right, row):
    """The walkers' sheet from the row facing right: down, left, right and up."""
    fw = row.frame[0] * DENSITY
    left = np.concatenate([right[:, f * fw:(f + 1) * fw][:, ::-1] for f in range(FRAMES)], axis=1)
    return np.concatenate([right, left, right, left], axis=0)


def register(ident, row, source):
    name = "Content/Creatures/%s.png" % ident
    line = ("%s - built by tools/pixel/cut_creature.py from %s, the creature's ten painted frames (%s): %s; standing, "
            "four steps, wind-up, strike, cast, hurt and downed, taken off their magenta with a soft edge, sized to the "
            "creature's place in Characters/Creatures.cs, stood on the feet line and resized once to four texels to an "
            "art pixel (one texel to a screen pixel in a room, full colour, no palette), facing right as painted and "
            "mirrored to face left, %dx%d frames of %dx%d texels" % (
                name, sk.relative(source), sk.SUPPLIED + ", made in ChatGPT with built-in image generation", row.what,
                row.frame[0], row.frame[1], row.frame[0] * DENSITY, row.frame[1] * DENSITY))
    sk.sync_assets([("## Creatures", lambda p: p == name, line, None)])


def main():
    ap = argparse.ArgumentParser(description="Cut the painted creature frames into the creatures' sheets.")
    ap.add_argument("only", nargs="*", help="creature ids (default: every one with its frames)")
    ap.add_argument("--sources", default=SOURCES)
    ap.add_argument("--out", default=OUT)
    args = ap.parse_args()
    for name in args.only:
        if name not in CREATURES:
            sys.exit("No painted creature called '%s' (there are: %s)." % (name, ", ".join(CREATURES)))
    into_content = os.path.normcase(os.path.abspath(args.out)) == os.path.normcase(os.path.abspath(OUT))
    failed = []
    for ident, row in CREATURES.items():
        if args.only and ident not in args.only:
            continue
        source = os.path.join(args.sources, "creature-%s.frames.png" % ident)
        if not os.path.isfile(source):
            continue
        try:
            right = cut(ident, row, source)
        except sk.SourceError as e:
            print("  " + str(e))
            failed.append(ident)
            continue
        os.makedirs(args.out, exist_ok=True)
        sk.write_png(os.path.join(args.out, ident + ".png"), sheet(right, row))
        if into_content:
            register(ident, row, source)
    if failed:
        sys.exit("cut_creature: failed: " + ", ".join(failed))


if __name__ == "__main__":
    main()
