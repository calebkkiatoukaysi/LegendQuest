"""
Cuts ChatGPT's painted creature frames (docs/sprites-for-ChatGPT.md §11.2) into the creatures' sheets.

    python tools/pixel/cut_creature.py                 # every creature that has its frames
    python tools/pixel/cut_creature.py gloomfang thornmother
    python tools/pixel/cut_creature.py gloomfang --out <folder>   # anywhere else, nothing is registered

A source is tools/source/pixel/sprites/creatures/creature-<id>.frames.png: 1536 x 1024, flat magenta,
five columns and two rows, the creature ten times facing right in the game's own ten frames (standing,
four steps, wind-up, strike, cast, hurt, downed). For each creature it:

1. takes the picture off its magenta: the backdrop is what's nearly #FF00FF and joined to the picture's
   edge, so a pink inside the creature keeps (the Thornmother's veins are painted in the backdrop's own
   colour, and keep); a gap closed in by the creature (between a wolf's legs and its tail) goes too
   unless the creature's row says to keep them;
2. finds the ten figures (whatever's joined together, by the cell its middle is in), and sizes them all
   by the one scale that makes the standing figure as long or as tall as its row says, so the creature
   is the size in a room that Characters/Creatures.cs gives it;
3. stands each figure in its frame: its bottom on the feet line (two art pixels up, as the people's;
   a floating thing a little higher, and all its frames on its row's line, so it doesn't bob to the
   length of its tail), its weight over the middle;
4. makes the row pixel art the way the rooms are (tools/rooms/cut_pixel_room.py: one palette for the
   creature, every pixel snapped to it, majority colour per cell with the darks weighted, hard alpha,
   strays taken away), at two texels to an art pixel: the same pixel as the people's kit and the rooms,
   which is half the old sheets'. WalkerSprite reads how fine a sheet is from its size;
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
from cut_pixel_room import pixelate  # noqa: E402

SOURCES = os.path.join(sk.ROOT, "tools", "source", "pixel", "sprites", "creatures")
OUT = os.path.join(sk.CONTENT, "Creatures")

#: The source's grid, and the walkers' sheet.
COLS, ROWS = 5, 2
FRAMES = COLS * ROWS
STAND, DOWNED = 0, 9
#: Texels to an art pixel of the frame in Creatures.cs: the kit's and the rooms' pixel.
DENSITY = 2
#: The cutter works at twice the sheet's size and pixelate halves it.
WORK = 2
#: How many art pixels up from the bottom of a frame the feet are (Creatures.FeetLift).
FEET_LIFT = 2
#: How near #FF00FF a pixel is to be backdrop, and how small a speck of paint isn't a figure's.
KEY = np.array([255.0, 0.0, 255.0])
NEAR_KEY = 90.0
SPECK = 12
#: A pixel at the figure's edge that's this pink is the backdrop showing through, and goes.
FRINGE_SPILL = 70.0


class Row:
    """A creature: its sheet's frame in art pixels (Creatures.cs's), how big the standing figure is
    (its length or its height in art pixels), its palette's size, whether the gaps it closes in are
    backdrop, and how far over the feet line it floats."""

    def __init__(self, frame, long=None, tall=None, colours=28, gaps=True, floats=0, what=""):
        self.frame, self.long, self.tall, self.colours, self.gaps, self.floats, self.what = (
            frame, long, tall, colours, gaps, floats, what)


CREATURES = {
    "sea-wraith": Row((48, 56), tall=42, colours=24, floats=3,
                      what="a sea-wraith, a drowned sailor gone sea-blue, kelp for hair, a striped shirt in rags and a "
                           "tail of water where its legs were, dripping"),
    "gloomfang": Row((48, 56), long=38, colours=24,
                     what="the gloomfang, a lean hackled wolf of the Mirewood, violet eyes with black smoke curling up "
                          "off them"),
    "thornmother": Row((104, 88), long=78, colours=32, gaps=False,
                       what="the Thornmother, a huge corrupted she-bear with thorns grown through her fur, black "
                            "crystal out of her shoulders and violet veins under her coat"),
    "vault-construct": Row((72, 68), tall=58, colours=24,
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


def figures(cut):
    """The ten figures: for each cell, the mask (whole picture's size) of what's painted with its middle
    in that cell, specks left out."""
    h, w = cut.shape[:2]
    labels, n = ndi.label(cut[..., 3] > 0, structure=np.ones((3, 3), bool))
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


def cut(ident, row, path):
    """The creature's row of ten frames facing right, uint8 RGBA, DENSITY texels to an art pixel."""
    picture = sk.read_png(path)
    if picture.shape[:2] != (1024, 1536):
        raise sk.SourceError("%s is %dx%d; a frames picture is 1536x1024." % (sk.shown(path), picture.shape[1], picture.shape[0]))
    keyed = key_out(picture, row.gaps)
    masks = figures(keyed)
    for f, m in enumerate(masks):
        if not m.any():
            raise sk.SourceError("%s: nothing's painted in cell %d." % (sk.shown(path), f + 1))
    boxes = [box(m) for m in masks]
    x0, y0, x1, y1 = boxes[STAND]
    # Source pixels to a working pixel.
    per = ((x1 - x0) / row.long if row.long else (y1 - y0) / row.tall) / (DENSITY * WORK)
    fw, fh = row.frame[0] * DENSITY * WORK, row.frame[1] * DENSITY * WORK
    feet = (row.frame[1] - FEET_LIFT - row.floats) * DENSITY * WORK
    # A floating thing's frames hang from their row's line; a standing one's stand on their own soles.
    lines = [float(np.median([boxes[f][3] for f in range(r * COLS, (r + 1) * COLS) if f != DOWNED])) for r in range(ROWS)]
    strip = np.zeros((fh, fw * FRAMES, 4), np.float64)
    for f, (m, (bx0, by0, bx1, by1)) in enumerate(zip(masks, boxes)):
        one = keyed[by0:by1, bx0:bx1].copy()
        one[~m[by0:by1, bx0:bx1]] = 0
        w = max(2, int(round((bx1 - bx0) / per)))
        h = max(2, int(round((by1 - by0) / per)))
        small = sk.resize(sk.premultiply(one), w, h)
        middle = (np.nonzero(m)[1].mean() - bx0) / per
        bottom = by1 if not row.floats or f == DOWNED else lines[f // COLS]
        ground = feet if not (row.floats and f == DOWNED) else (row.frame[1] - FEET_LIFT) * DENSITY * WORK
        left = int(round((fw / 2 - middle) / WORK)) * WORK
        top = int(round((ground - (bottom - by0) / per) / WORK)) * WORK
        if left < 0 or top < 0 or left + w > fw or top + h > fh:
            raise sk.SourceError(
                "%s: frame %d is %dx%d art pixels at (%d, %d), outside its %dx%d frame; give it a bigger one here and in "
                "Characters/Creatures.cs." % (ident, f + 1, -(-w // (DENSITY * WORK)), -(-h // (DENSITY * WORK)),
                                              left // (DENSITY * WORK), top // (DENSITY * WORK), row.frame[0], row.frame[1]))
        sk.over(strip[:, f * fw:(f + 1) * fw], small, left, top)
    return pixelate(sk.unpremultiply(strip), row.colours)


def sheet(right, row):
    """The walkers' sheet from the row facing right: down, left, right and up."""
    fw = row.frame[0] * DENSITY
    left = np.concatenate([right[:, f * fw:(f + 1) * fw][:, ::-1] for f in range(FRAMES)], axis=1)
    return np.concatenate([right, left, right, left], axis=0)


def register(ident, row, source):
    name = "Content/Creatures/%s.png" % ident
    line = ("%s - built by tools/pixel/cut_creature.py from %s, the creature's ten painted frames (%s): %s; standing, "
            "four steps, wind-up, strike, cast, hurt and downed, taken off their magenta, sized to the creature's place "
            "in Characters/Creatures.cs, stood on the feet line and made pixel art at two texels to an art pixel (one "
            "palette of %d colours, majority colour per cell, hard edges), facing right as painted and mirrored to face "
            "left, %dx%d frames of %dx%d texels" % (
                name, sk.relative(source), sk.SUPPLIED + ", made in ChatGPT with built-in image generation", row.what,
                row.colours, row.frame[0], row.frame[1], row.frame[0] * DENSITY, row.frame[1] * DENSITY))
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
