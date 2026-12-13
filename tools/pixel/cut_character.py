"""
Brings ChatGPT's character sprites (docs/characters-for-ChatGPT.md, written by sprites_v2_prompts.py)
into the game: one command, run whenever pictures arrive, in any order.

    python tools/pixel/cut_character.py                # everything there's a picture for
    python tools/pixel/cut_character.py sera tomas     # just these (the rest already cut are kept)
    python tools/pixel/cut_character.py --out <folder> # somewhere else; nothing is registered
    python tools/pixel/cut_character.py --from C:/Users/Owner/Downloads/LegendQuest-character-art
                                                       # copies ChatGPT's bundle's output in first, then cuts

The pictures go under tools/source/pixel/sprites-v2/ with the names the brief's cards give:

- characters/<id>.moves.png and <id>.fight.png: 1536 x 1024, flat magenta, 4 x 2 cells of 384 x 512,
  one figure each facing right, feet 40 px above the cell's bottom, about 400 px tall. Moves: stand,
  breathe, walk A to D, run, talk. Fight: ready, wind-up, strike, special, block, hurt, down, victory.
- npcs/<id>.stand.png: 4 x 1 cells of 384 x 1024: stand, breathe (a blink), talk, step. A townsperson
  who walks about has npcs/<id>.moves.png instead, the 4 x 2 moves sheet (8 frames).
- heroes/hero-<class>-<base>.moves.png and .fight.png: the player's and the Soul-Bound's class
  sprites, bald, the skin near the four fixed tones and blue irises, which the game recolours (and
  the hair goes on top, below).
- hero-hair/<style>-<base>.moves.png and .fight.png: a hairstyle painted in greys on the hair template
  this tool writes (hero-hair/templates/hero-head-<base>.<sheet>.png) once a base's first hero is cut.
- looks/look-<look>-<base>.<moves|fight|fight-bow>.png: an armour look (gear_table.py), bald
  like a hero, holding a cyan rod in the weapon hand and wearing a green badge on the off forearm. Cut
  to look-<look>-<base>.png, 24 frames (walking, then the fight and bow fight sets), with
  each frame's grip point and angle and off-hand point (docs/plans/gear-contract.md).
- weapons/weapons-<n>.png: four weapons or shields, 2 x 2, cut by tools/pixel/cut_weapon.py.
- helmets/helm-<kind>-<base>.moves.png and .fight.png: a helmet painted on the hair template, placed
  like the hair.
- portrait-parts/*.png: the player's portrait layers (tools/pixel/cut_portrait_parts.py, run from here).
- portraits/<id>.png: a new person's dialogue portrait, thirteen expressions on the 4 x 4 grid template;
  converted by tools/pixel/portrait_kit.py (run from here) into Content/Portraits/<id>.png like the cast's.

--from takes the folder ChatGPT's bundle saves into (the bundle itself, its output/ folder, or a
sprites-v2 folder) and copies every picture under its tools/source/pixel/sprites-v2/ into the repo's
before cutting, so one command brings a batch in.

For each figure sheet it:

1. takes the picture off its magenta and finds the figures, one per cell by where their middle is;
2. sizes them all by the one scale that makes the standing figure the character's height: about
   100 art pixels for a grown-up (ImportedArt.RoomHeight, two room pixels to an art pixel) times their
   recipe's height (Content/Characters/Parts/parts.json: Brannock and Grell 0.85, Sera 1.04);
3. stands each on the feet line, placed across as it was placed in its cell, so a lunge stays a lunge;
4. shrinks it to DENSITY texels to an art pixel and keeps every colour and the soft edge the shrink
   gives. Nothing is snapped to a palette, so the faces stay as ChatGPT painted them;
5. writes Content/People/v2/<id>.png (a row of FRAME-sized frames facing right, moves then fight, or
   the four standing frames) and Content/People/v2/people.json, which the game reads
   (Characters/People/PeopleArt.cs): the frame, the feet, how many frames each sheet has, each hero
   frame's head box and the skin tones and iris the game recolours from;
6. rewrites its sections of Content/Content.mgcb and ASSETS.md (the sources' lines too).

A hero or a look also gets <id>-marks.png, the same size: red is how much of a pixel is skin, blue how
much is iris. The game recolours by those marks, so the painted shading, blush and eye stay and only
their colour changes. The skin is moved onto the fixed tones on average (each shade's average lands on
its fixed tone) without being flattened.

The head boxes, and which pixels are skin and iris, are still found on a hard-edged copy snapped to 64
colours with the skin in the four exact tones (pixelate, snap_skin). That copy is only measured, never
written, so the boxes are where they were before the sheets went full colour. The marks add what the
copy misses: the rest of a face painted off the tones, the neck, and the red lines a face is shaded
with (with_blush, with_neck, with_lines). On a look, the hands and arms are found again on the painting
from the face's own colours, the rod and the badge (with_hands), so a cuff or bracelet isn't marked and
an empty or drawing hand is.

A hero's head box is its biggest patch of the fixed skin tones (or the boxes in HEADS_BY_HAND, where that
finds the wrong patch); a hair layer's frames are cut with the
same placement as the hero the template was made from, and the game moves each onto the head of
whichever class it's drawn on. Hair is written in greys with soft edges, as light as it was painted.
Deterministic. Needs numpy, scipy and Pillow.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import argparse
import glob
import json
import math
import os
import sys

import numpy as np
from scipy import ndimage as ndi
from scipy.cluster.vq import kmeans2
from scipy.spatial import ConvexHull, cKDTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "rooms"))
sys.path.insert(0, os.path.join(HERE, ".."))
import sourcekit as sk  # noqa: E402
from cut_creature import key_out  # noqa: E402
from cut_pixel_room import ART, DARK_LUMA, DARK_WEIGHT, SOLID, tidy  # noqa: E402
from import_character import rewrite  # noqa: E402
import gear_table as gt  # noqa: E402

ROOT = sk.ROOT
SOURCES = os.path.join(ROOT, "tools", "source", "pixel", "sprites-v2")
OUT = os.path.join(ROOT, "Content", "People", "v2")
MANIFEST = "people.json"
PARTS = os.path.join(ROOT, "Content", "Characters", "Parts", "parts.json")
MGCB = os.path.join(ROOT, "Content", "Content.mgcb")
ASSETS = os.path.join(ROOT, "ASSETS.md")

#: Texels per art pixel. At 1 a grown-up was 98 texels tall and faces came out as blobs; at 2 a texel is
#: one screen pixel in the game (PeopleArt.Density) and the painting keeps its detail.
DENSITY = 2
#: A frame, in texels, and where the feet are in it. Everything a cell holds at the brief's scale fits,
#: lying down too.
FRAME = (144 * DENSITY, 144 * DENSITY)
FEET = (72 * DENSITY, 140 * DENSITY)
#: A grown-up's height in texels: ImportedArt.RoomHeight (196 room pixels).
STANDARD = 98 * DENSITY
#: Working pixels per texel. The cutter works at two pixels to an art pixel; pixelate only halves that
#: (the majority vote) when a texel is an art pixel. The sheets that are written are the working
#: strip itself, so they need DENSITY 2.
WORK = ART // DENSITY
#: Colours of the hard-edged copy the heads and skin are measured on.
COLOURS = 30 if DENSITY == 1 else 64
#: What a hero's or a look's marks picture is called after its sheet.
MARKS = "-marks"
#: Luma weights.
LUMA = np.array([0.299, 0.587, 0.114])
#: How many texels of a skin tone a sheet needs before that tone's average is trusted, and how far
#: (as a ratio, either way) a tone may be moved to land on its fixed colour.
TONE_TEXELS = 40
TONE_MOVE = 1.8
#: Texels with less light than this (0 to 255) carry no skin mark: too dark for the share to mean anything.
MARK_DARK = 2.0
#: How far in from the backdrop (picture pixels) a pixel can still be part backdrop.
KEY_RIM = 3
#: A cool pixel (blue over red by the first number, and this much saturated) within EYE_GROW picture
#: pixels of an iris is iris too.
EYE_COOL = (30, 0.3)
EYE_GROW = 6
#: The neck's colours against the face's two light tones: how much dimmer its red can be, how much less
#: and more red over green, and how much less and more green over blue.
NECK_DIM = 20
NECK_WARM = (15, 45)
NECK_YELLOW = (20, 25)
#: How far from the face the neck can start (picture pixels: the jaw's outline is between), and the
#: most it can be against the head box: along the body, across it, and its area.
NECK_GAP = 6
NECK_SIZE = (1.6, 0.9, 0.8)
#: The red a face is shaded with: at least this red, this much over green and over blue. And how wide a
#: gap in the skin (picture pixels, each side) a line of it can lie in.
SKIN_RED = (140, 50, 40)
SKIN_LINE = 4

#: The grids, and which cell sets the scale.
MOVES = ("stand", "breathe", "walk-a", "walk-b", "walk-c", "walk-d", "run", "talk")
FIGHT = ("ready", "wind-up", "strike", "special", "block", "hurt", "down", "victory")
STAND = ("stand", "blink", "talk", "step")

#: The heroes' fixed skin tones (light, mid, shade, deep) and the iris they're painted with; the
#: iris is kept exact only inside the head.
SKIN = [(0xF2, 0xC2, 0x9B), (0xD9, 0x9A, 0x6C), (0xB0, 0x6E, 0x4B), (0x7A, 0x45, 0x35)]
IRIS = (0x3C, 0x78, 0xD2)
NEAR_SKIN = 30.0

#: The hair template's colours: the body flat grey, the bald head flat peach, on magenta.
T_BODY = (128, 132, 150)
T_HEAD = (240, 200, 168)
T_KEY = (255, 0, 255)

#: Fewer marker pixels than this in a figure is a speck, not a rod or a badge.
MARKER_SPECK = 20
#: How far round a marker is painted out too, for its blended edge (picture pixels).
MARKER_EDGE = 2
#: An iris's size in picture pixels, and how far round it the ring that has to be face reaches.
EYE_SIZE = (3, 600)
EYE_RING = 3
#: How much of that ring has to be skin, and how much skin, dark outline or the white of the eye; and the
#: white: every channel over the first number, within the second of each other.
EYE_SKIN = 0.2
EYE_FACE = 0.6
EYE_WHITE = (190, 40)
#: The skin snapping: a sheet with this share of its faces already in the exact tones is left alone; how
#: close to a learned skin colour a pixel has to be; how far down the head box the face is learned from;
#: an empty hand's size against the head's and how much of its ring is outline or air.
EXACT_ALREADY = 0.8
SNAP_NEAR = 16
FACE_DEPTH = 0.6
HAND_AREA = (0.08, 0.8)
HAND_RING = 0.5
HAND_LONG = 2.5
#: The face's middle the skin colours are learned from (share of the head box's width and depth), how
#: far (texels) the off hand can be from the badge, and how far down the figure the knees are.
LEARN_WIDTH = 0.7
LEARN_DEPTH = 0.65
OFF_REACH = 14 * DENSITY
KNEES = 0.65
#: How near the grip, and the off-hand point, (texels) a patch of the learned colours joins that hand.
GRIP_JOIN = 6 * DENSITY
OFF_JOIN = 8 * DENSITY
#: How far round a hand (texels) skin grown from it can reach: about a forearm.
HAND_ZONE = 16 * DENSITY
#: How far down the head box eyes can be (lying down, the box is across the face and this still holds).
EYE_DEPTH = 0.65
#: How much round the head its template takes in (texels), so what's beside the head counts too.
HEAD_ROUND = 3 * DENSITY
#: How far (texels) the talk frame's badge can be from the walking frames' before it's taken as on the wrong arm.
TALK_JUMP = 12 * DENSITY
#: How long a gap in the rod a fist makes (picture pixels; the brief's figures are about 400 tall).
FIST_GAP = (8, 60)
#: The kinds cut from gear pictures, and their people.json sections.
GEAR_SECTIONS = ("looks", "weapons", "shields", "helms")
#: A look's bare hands and arms (with_hands). A pixel is skin-coloured within this hue (degrees) and
#: saturation of the face's at its lightness (in bands this wide), down to this much darker than the
#: face's darkest. A patch of them is skin when its middle hue is in this range of the face's and its
#: saturation this close, and its lit part is at most this much dimmer than the face.
HAND_BAND = 12
HAND_PIXEL = (6.0, 0.10)
HAND_DIM = 20
HAND_HUE = (-3.5, 2.5)
HAND_SAT = 0.06
HAND_LIT = 40
#: How far yellower than the face the patch under the badge (within this many pixels) can be, if the
#: measured copy marked it.
HAND_BADGE_HUE = 6.5
HAND_BADGE_ON = 6
#: Patches smaller than this (picture pixels) are specks. Away from the rod's grip a patch needs this
#: thickness (pixels from its middle to its edge, a finger's gaps closed) and this share of a head box.
#: An arm or hand is also this thick and fills this much of its outline (a lace, a placket or a fur roll
#: is thinner), or, thinner, has air in a ring this wide round it (fur and laces sit inside the figure, a
#: hand sticks out): an open hand fills less and has more air, a fist fills more and has less.
HAND_SPECK = 30
HAND_THICK = (3.0, 7.5)
HAND_PATCH = 0.01
HAND_SOLID = (0.45, 0.6, 0.75)
HAND_AIR = (0.25, 0.1)
HAND_RING = 6
#: How near (picture pixels) the rod's grip and the badge a hand's patch reaches, and where the hips are:
#: the share of a standing figure from the top, or of a lying one from the head.
GRIP_REACH = 20
BADGE_REACH = 50
HIPS = (0.5, 0.6)
#: Head boxes (x, y, w, h per frame) set by hand, written to people.json instead of the ones found (the
#: hair goes by them). The netcaster woman's strike lunges so low that the cutter puts her head on her
#: thigh (frame 10).
HEADS_BY_HAND = {
    "hero-netcaster-female": [
        [130, 86, 30, 34], [130, 84, 32, 32], [132, 90, 30, 34], [130, 82, 30, 34], [134, 90, 30, 34],
        [132, 82, 30, 32], [146, 104, 30, 34], [130, 88, 32, 34], [128, 110, 32, 34], [126, 112, 30, 34],
        [118, 120, 30, 34], [90, 110, 30, 34], [138, 116, 32, 34], [82, 96, 32, 34], [40, 218, 32, 34],
        [120, 112, 32, 34]],
}


class Problem(Exception):
    pass


# --------------------------------------------------------------------------- #
# Who's who
# --------------------------------------------------------------------------- #

def heights():
    """Each recipe's height against a grown-up's, from parts.json; 1 for anyone without one."""
    try:
        with open(PARTS, encoding="utf-8") as f:
            recipes = json.load(f)["recipes"]
    except (OSError, KeyError, ValueError):
        return {}
    return {k: float(v["morph"][0]) for k, v in recipes.items() if v.get("morph")}


def height_of(ident, table):
    """How tall a character stands, in art pixels."""
    if ident.startswith("hero-"):
        return STANDARD
    return int(round(STANDARD * table.get(ident, table.get(ident.split(".")[0], 1.0))))


# --------------------------------------------------------------------------- #
# Cutting a sheet
# --------------------------------------------------------------------------- #

def figures(cut, cols, rows):
    """Each cell's figure mask (the whole picture's size): what's painted with its middle in the cell."""
    h, w = cut.shape[:2]
    labels, n = ndi.label(cut[..., 3] > 0, structure=np.ones((3, 3), bool))
    masks = [np.zeros((h, w), bool) for _ in range(cols * rows)]
    if n == 0:
        return masks
    index = np.arange(1, n + 1)
    sizes = ndi.sum(np.ones((h, w)), labels, index)
    centres = ndi.center_of_mass(np.ones((h, w)), labels, index)
    cell_of = np.zeros(n + 1, np.int32) - 1
    for i, (size, (cy, cx)) in enumerate(zip(sizes, centres), 1):
        if size >= 40:
            cell_of[i] = min(rows - 1, int(cy * rows / h)) * cols + min(cols - 1, int(cx * cols / w))
    cells = cell_of[labels]
    for f in range(cols * rows):
        masks[f] = cells == f
    return masks


def box(mask):
    ys, xs = np.nonzero(mask)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def skin_marks(rgb, mask):
    """Which fixed skin tone each pixel is nearest, where it's near enough to one (-1 elsewhere). A patch
    with hardly any of the two light tones in it isn't skin (brown boots or leather near the deep tone)."""
    d = np.stack([np.sqrt(((rgb.astype(np.float64) - np.array(s)) ** 2).sum(axis=2)) for s in SKIN], axis=-1)
    which = np.where(mask & (d.min(axis=-1) < NEAR_SKIN), d.argmin(axis=-1), -1)
    labels, n = ndi.label(which >= 0, structure=np.ones((3, 3), bool))
    if n:
        index = np.arange(1, n + 1)
        total = ndi.sum(np.ones(which.shape), labels, index)
        light = ndi.sum((which == 0) | (which == 1), labels, index)
        dull = np.concatenate([[False], light < total * 0.15])
        which[dull[labels]] = -1
    return which


def head_box(skin):
    """The head's patch of skin as x0, y0, x1, y1, or None: of the patches, the biggest weighted toward
    the top of the figure (so a raised hand or a patch low down loses to the head)."""
    labels, n = ndi.label(skin, structure=np.ones((3, 3), bool))
    if n == 0:
        return None
    index = np.arange(1, n + 1)
    sizes = ndi.sum(np.ones(skin.shape), labels, index)
    ys = np.nonzero(skin.any(axis=1))[0]
    top, tall = ys.min(), max(1, ys.max() - ys.min())
    centres = np.array([c[0] for c in ndi.center_of_mass(np.ones(skin.shape), labels, index)])
    score = sizes * (1.2 - (centres - top) / tall) ** 2
    return box(labels == int(np.argmax(score)) + 1)


def read_sheet(path, cols, rows):
    picture = sk.read_png(path)
    if picture.shape[:2] != (1024, 1536):
        raise Problem("%s is %dx%d; a sprite sheet is 1536x1024 (the fix-up prompts in the brief's section 9 ask again)."
                      % (sk.shown(path), picture.shape[1], picture.shape[0]))
    keyed = key_out(picture, True)
    masks = figures(keyed, cols, rows)
    for f, m in enumerate(masks):
        if not m.any():
            raise Problem("%s: nothing's painted in cell %d." % (sk.shown(path), f + 1))
    return picture, keyed, masks


def place(keyed, masks, per, cols, rows, marks=None):
    """The figures on a strip of frames at the working size (float premultiplied), each stood on the
    feet line and placed across as it was in its cell; and each frame's placement (for the hair), and
    the fixed colours' marks carried along (nearest, so they stay exact)."""
    h, w = keyed.shape[:2]
    fw, fh = FRAME[0] * WORK, FRAME[1] * WORK
    feet_y = FEET[1] * WORK
    n = cols * rows
    strip = np.zeros((fh, fw * n, 4), np.float64)
    marked = np.full((fh, fw * n), -1, np.int32)
    placements = []
    for f, m in enumerate(masks):
        bx0, by0, bx1, by1 = box(m)
        one = keyed[by0:by1, bx0:bx1].astype(np.float64).copy()
        one[~m[by0:by1, bx0:bx1]] = 0
        sw = max(2, int(round((bx1 - bx0) / per)))
        sh = max(2, int(round((by1 - by0) / per)))
        small = sk.resize(sk.premultiply(one), sw, sh)
        cell_cx = (f % cols + 0.5) * w / cols
        left = int(round((fw / 2 + (bx0 - cell_cx) / per) / WORK)) * WORK
        top = int(round((feet_y - (by1 - by0) / per) / WORK)) * WORK
        placements.append([bx0, by0, per, left, top])
        if left < 0 or top < 0 or left + sw > fw or top + sh > fh:
            print("  frame %d reaches outside its %dx%d frame; the edge is cut off" % (f + 1, FRAME[0], FRAME[1]))
        sk.over(strip[:, f * fw:(f + 1) * fw], small, left, top)
        if marks is not None:
            mk = marks[by0:by1, bx0:bx1]
            ys = np.clip(((np.arange(sh) + 0.5) * per).astype(int), 0, by1 - by0 - 1)
            xs = np.clip(((np.arange(sw) + 0.5) * per).astype(int), 0, bx1 - bx0 - 1)
            near = mk[np.ix_(ys, xs)]
            x0, y0 = max(0, left), max(0, top)
            x1, y1 = min(fw, left + sw), min(fh, top + sh)
            if x1 > x0 and y1 > y0:
                region = near[y0 - top:y1 - top, x0 - left:x1 - left]
                target = marked[y0:y1, f * fw + x0:f * fw + x1]
                target[region >= 0] = region[region >= 0]
    return sk.unpremultiply(strip), marked, placements


def pixelate(rgba, colours, fixed=(), marked=None, wins=(), soft=None):
    """pixel art at half the size (cut_pixel_room.pixelate's way), with fixed colours: a pixel marked
    with a fixed colour's number is that colour exactly, and the palette's other colours are chosen
    from the rest, so nothing else ever lands on a fixed one. wins: the fixed colours (by place in fixed)
    that take a pixel whenever any of its block is marked with them, after the tidying too: an iris is a
    pixel or two across, so a majority vote would lose it to the skin round it. soft: where (in the
    output) to shrink smoothly instead, for faces: see soften. Returns uint8 RGBA."""
    block = WORK
    h, w = rgba.shape[:2]
    h -= h % block
    w -= w % block
    rgba = rgba[:h, :w]
    solid = rgba[..., 3] >= SOLID
    free = solid if marked is None else solid & (marked[:h, :w] < 0)
    pixels = rgba[..., :3][free][::4].astype(np.float64)
    count = max(1, colours - len(fixed))
    if len(pixels) == 0:
        pal = np.zeros((1, 3))
    elif len(np.unique(pixels, axis=0)) <= count:
        pal = np.unique(pixels, axis=0)
    else:
        rng = np.random.default_rng(1)
        pick = pixels[rng.choice(len(pixels), size=min(len(pixels), 120000), replace=False)]
        centres, _ = kmeans2(pick, count, iter=12, minit="++", seed=rng)
        pal = np.unique(np.rint(np.clip(centres, 0, 255)), axis=0)
    first_fixed = len(pal)
    if fixed:
        pal = np.concatenate([pal, np.array(fixed, np.float64)])
    _, index = cKDTree(pal[:first_fixed]).query(rgba[..., :3].reshape(-1, 3).astype(np.float64))
    index = index.reshape(h, w).astype(np.int32)
    if marked is not None:
        m = marked[:h, :w]
        index = np.where(m >= 0, first_fixed + m, index)
    index[~solid] = -1
    luma = pal @ LUMA
    weight_of = np.where(luma < DARK_LUMA, DARK_WEIGHT, 1.0)
    cells = [index[dy::block, dx::block] for dy in range(block) for dx in range(block)]
    weights = [np.where(c < 0, 1.0, weight_of[np.maximum(c, 0)]) for c in cells]
    best = cells[0]
    best_score = np.full(best.shape, -1.0)
    for candidate in cells:
        score = sum(np.where(other == candidate, wt, 0.0) for other, wt in zip(cells, weights))
        better = score > best_score
        best = np.where(better, candidate, best)
        best_score = np.where(better, score, best_score)
    if block > 1:
        best = tidy(best)
        # Dark pixels (eyes, outlines) and the fixed colours stay as they are.
        keep = luma < DARK_LUMA
        keep[first_fixed:] = True
        best = chunk(best, keep)
    for k in wins:
        hit = np.zeros(best.shape, bool)
        for c in cells:
            hit |= c == first_fixed + k
        best = np.where(hit, first_fixed + k, best)
    if soft is not None and block > 1:
        best = soften(best, cells, pal, first_fixed, len(fixed), soft[:best.shape[0], :best.shape[1]])
    out = np.zeros(best.shape + (4,), np.uint8)
    ok = best >= 0
    out[..., :3][ok] = pal[best[ok]].astype(np.uint8)
    out[..., 3][ok] = 255
    return out


#: How far (RGB distance) a face pixel's voted colour can be from its block's average before the
#: average is used instead, and how dark a colour has to be to stand for a line on the face.
FACE_LOST = 28
FACE_DARK = 100


def soften(best, cells, pal, first_fixed, n_fixed, soft):
    """Faces shrunk smoothly: each block's colours averaged, then the nearest colour. The vote and the
    tidying wipe out one-pixel features (the white of an eye, a nose, a mouth). With two or more skin
    cells the block stays one of the skin tones, so it still recolours; two or more iris cells make the
    iris. Needs the hero's fixed colours (the skin tones, then the iris)."""
    if n_fixed < len(SKIN) + 1:
        return best
    stack = np.stack(cells)
    iris = stack == first_fixed + len(SKIN)
    iris_cells = iris.sum(axis=0)
    count = (stack >= 0).sum(axis=0)
    # Short of an iris, the blue is left out, or skin beside an eye averages to grey.
    solid = (stack >= 0) & ~iris
    rest = solid.sum(axis=0)
    rgb = pal[np.maximum(stack, 0)] * solid[..., None]
    mean = rgb.sum(axis=0) / np.maximum(rest, 1)[..., None]
    skin_cells = ((stack >= first_fixed) & (stack < first_fixed + len(SKIN))).sum(axis=0)
    free = pal[:first_fixed]
    luma = LUMA
    dark = np.flatnonzero(free @ luma < FACE_DARK)
    hued = np.flatnonzero(skin_hue(free[:, 0], free[:, 1], free[:, 2]))

    def nearest(among):
        if len(among) == 0:
            return np.zeros(best.shape, np.int64)
        _, at = cKDTree(pal[among]).query(mean.reshape(-1, 3))
        return np.asarray(among)[at].reshape(best.shape)

    tones = np.arange(first_fixed, first_fixed + len(SKIN))
    # Skin only turns into a skin tone or a dark line (lash, mouth), never a light colour of the armour's,
    # which wouldn't change with the player's skin. A look painted off the fixed tones has its skin in
    # skin-hued colours here, which snap_skin swaps later.
    on_skin = nearest(np.concatenate([tones, dark]))
    off_tone = nearest(np.unique(np.concatenate([hued, dark])))
    voted_hued = (best >= 0) & (best < first_fixed) & np.isin(best, hued)
    pick = np.where(skin_cells >= 1, on_skin, np.where(voted_hued, off_tone, nearest(np.arange(first_fixed))))
    pick = np.where(iris_cells >= 2, first_fixed + len(SKIN), pick)
    # Only where the vote lost something darker: its colour is far from the block's own average, and the
    # average is darker. Flat skin keeps its tone, and no highlights come back, which would push the
    # skin snapping (snap_skin) a tone darker on looks painted off the fixed tones.
    voted = pal[np.maximum(best, 0)]
    lost = (np.sqrt(((voted - mean) ** 2).sum(axis=-1)) > FACE_LOST) & (mean @ luma < voted @ luma)
    use = soft & (best >= 0) & (count >= 2) & (((rest >= 1) & lost) | (iris_cells >= 2))
    return np.where(use, pick, best)


#: How many of its eight neighbours have to be skin for a warm pixel to count as on the face, not on a
#: collar or strap that touches it (face_tones).
FACE_TONES_AROUND = 4


def face_tones(strip, heads):
    """ChatGPT paints blush and highlights on the cheeks in warm colours that aren't the fixed skin tones,
    so they don't change with the player's skin and show as orange spots on darker skin. A warm pixel in
    the head box that's mostly ringed by skin takes the nearest skin tone. Only for sheets whose skin is
    in the fixed tones."""
    fw = FRAME[0]
    tones = np.array(SKIN, np.float64)
    skin = in_tones(strip, SKIN)
    around = ndi.convolve(skin.astype(int), np.array([[1, 1, 1], [1, 0, 1], [1, 1, 1]]), mode="constant")
    for f, (x, y, w, h) in enumerate(heads):
        box_ = (slice(y, y + h), slice(f * fw + x, f * fw + x + w))
        part = strip[box_]
        rgb = part[..., :3].astype(int)
        warm = (part[..., 3] > 0) & skin_hue(rgb[..., 0], rgb[..., 1], rgb[..., 2]) & ~in_tones(part, SKIN)
        warm &= around[box_] >= FACE_TONES_AROUND
        if warm.any():
            _, near = cKDTree(tones).query(rgb[warm].astype(np.float64))
            part[..., :3][warm] = tones[near].astype(np.uint8)
    return strip


def face_area(strip, heads):
    """The head boxes, a pixel wider, as a mask over the strip."""
    fw = FRAME[0]
    soft = np.zeros(strip.shape[:2], bool)
    for f, (x, y, w, h) in enumerate(heads):
        soft[max(0, y - 1):y + h + 1, f * fw + max(0, x - 1):f * fw + x + w + 1] = True
    return soft


def chunk(index, keep):
    """Makes busy texture a bit chunkier: a pixel that matches none of its four neighbours takes the
    colour most of its eight neighbours share, if at least three do. tidy only does this when three of
    the four sides agree, which ChatGPT's finer detail gets past. keep says which colours never change."""
    h, w = index.shape
    p = np.pad(index, 1, constant_values=-1)
    around = [p[1 + dy:h + 1 + dy, 1 + dx:w + 1 + dx] for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dy or dx]
    alone = index >= 0
    for side in (p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]):
        alone &= side != index
    alone &= ~keep[np.maximum(index, 0)]
    best = np.full(index.shape, -1, np.int32)
    most = np.zeros(index.shape, np.int32)
    for c in around:
        count = sum((o == c).astype(np.int32) for o in around)
        better = (c >= 0) & (count > most)
        best = np.where(better, c, best)
        most = np.where(better, count, most)
    return np.where(alone & (most >= 3), best, index)


def frame_heads(strip, frames, exact_only=False):
    """Each frame's head box (x, y, w, h in the frame). The head comes from the walking frames, where
    nothing's in front of it: their biggest skin patch near the top, the median size. Its skin shape, with
    a little of what's round it, is then matched in every frame (skin on skin, not-skin on not-skin),
    toward the top of the figure. A raised arm or fist joined to the head fills the
    box with skin where the head's round corners and the air beside it should be, so it loses."""
    fw = FRAME[0]
    # Any skin-colored pixel, not only the four exact tones: ChatGPT doesn't always hit them.
    red, green, blue = (strip[..., i].astype(int) for i in range(3))
    solid = strip[..., 3] > 0
    skin = solid & (red > 165) & (green > 95) & (red > green) & (green > blue) & (red - blue > 45)
    # Once a look's skin is snapped to the exact tones, only they count: tan fur or leather beside the head
    # passes the loose test and would widen the box. The three lighter tones only: dark leather sits close
    # to the deepest one.
    if exact_only:
        skin = in_tones(strip, SKIN[:3])
    walking = [(f, head_box(skin[:, f * fw:(f + 1) * fw])) for f in range(min(frames, 8))]
    walking = [(f, b) for f, b in walking if b is not None]
    if not walking:
        return [[fw // 2 - 8 * DENSITY, 8 * DENSITY, 16 * DENSITY, 18 * DENSITY]] * frames
    hw = int(np.median([b[2] - b[0] for _, b in walking]))
    hh = int(np.median([b[3] - b[1] for _, b in walking]))
    head_x = float(np.median([(b[0] + b[2]) / 2 for _, b in walking]))
    # The template: the walking frame whose head is nearest the median size, +1 skin, -1 not.
    signed = np.pad(np.where(skin, 1, -1), ((HEAD_ROUND, HEAD_ROUND), (0, 0)), constant_values=-1)
    f0, b0 = min(walking, key=lambda fb: abs(fb[1][2] - fb[1][0] - hw) + abs(fb[1][3] - fb[1][1] - hh))
    tw, th = hw + 2 * HEAD_ROUND, hh + 2 * HEAD_ROUND
    framed = lambda f: np.pad(signed[:, f * fw:(f + 1) * fw], ((0, 0), (HEAD_ROUND, HEAD_ROUND)), constant_values=-1)
    # Zero mean, so a window that's all one thing (air, or an arm across it) scores nothing.
    template = framed(f0)[b0[1]:b0[1] + th, b0[0]:b0[0] + tw].astype(np.float64)
    template -= template.mean()
    heads = []
    for f in range(frames):
        part = slice(f * fw, (f + 1) * fw)
        s = skin[:, part]
        if not s.any():
            heads.append([fw // 2 - 8 * DENSITY, 8 * DENSITY, 16 * DENSITY, 18 * DENSITY])
            continue
        windows = np.lib.stride_tricks.sliding_window_view(framed(f), (th, tw))
        sums = np.einsum("ijkl,kl->ij", windows, template).astype(np.float64)
        # Only what looks like the head counts; with nothing that does, the biggest skin patch near the top.
        sums = np.maximum(sums, 0)
        if not sums.any():
            b = head_box(s)
            heads.append([b[0], b[1], b[2] - b[0], b[3] - b[1]])
            continue
        # Toward the top of the figure, the way head_box weighs it (a lying figure's all one height).
        ys = np.nonzero(solid[:, part].any(axis=1))[0]
        xs = np.nonzero(solid[:, part].any(axis=0))[0]
        top, tall = ys.min(), max(1, ys.max() - ys.min())
        wide = max(1, xs.max() - xs.min())
        # A window at (y, x) has its head box at (y, x) in the frame (the template's margin is padding).
        across = np.arange(sums.shape[1]) + hw / 2
        if wide > tall:
            # Lying down: the head's at one end.
            sums *= ((0.5 + np.abs(across - (xs.min() + xs.max()) / 2) / wide) ** 2)[None, :]
        else:
            sums *= ((1.2 - (np.arange(sums.shape[0]) + hh / 2 - top) / tall).clip(0.05) ** 2)[:, None]
            # Near where the head is when walking, so a fist out to the side at head height loses.
            sums *= (1 - 0.3 * np.minimum(1, np.abs(across - head_x) / (2 * hw)))[None, :]
        y, x = np.unravel_index(int(np.argmax(sums)), sums.shape)
        inside = s[y:y + hh, x:x + hw]
        if not inside.any():
            heads.append([int(x), int(y), hw, hh])
            continue
        bx0, by0, bx1, by1 = box(inside)
        heads.append([int(x + bx0), int(y + by0), int(bx1 - bx0), int(by1 - by0)])
    return heads


def hand_patches(mask, solid, dark, heads):
    """The patches of a mask shaped like a hand: about hand-sized against the head, roughly round (a
    collar or a strap is long and thin) and ringed mostly by outline or air. Each is (frame, its middle
    (y, x) in the frame, the patch, where it is in the strip)."""
    fw = FRAME[0]
    out = []
    labels, n = ndi.label(mask)
    if n == 0:
        return out
    head_area = float(np.median([w * h for _, _, w, h in heads])) if heads else 100.0
    for i, sl in enumerate(ndi.find_objects(labels), start=1):
        one = labels[sl] == i
        if not HAND_AREA[0] * head_area <= one.sum() <= HAND_AREA[1] * head_area:
            continue
        tall, wide = one.shape
        if max(tall, wide) > HAND_LONG * min(tall, wide) or one.sum() < 0.5 * tall * wide:
            continue
        where = tuple(slice(max(0, s_.start - 1), s_.stop + 1) for s_ in sl)
        one = labels[where] == i
        ring = ndi.binary_dilation(one) & ~one
        if not ring.any() or (dark[where] | ~solid[where])[ring].mean() < HAND_RING:
            continue
        f = sl[1].start // fw
        out.append((f, ((sl[0].start + sl[0].stop) / 2, (sl[1].start + sl[1].stop) / 2 - f * fw), one, where))
    return out


def snap_skin(strip, heads, grips, offhand, learn_from=None):
    """A look painted in its own skin colours, off the fixed tones, gets them: the colours are learned
    from the faces and grouped into four by lightness, and the skin joined to a face or a hand is swapped
    for the fixed tone of the same rank. It grows from the face, the grip and the off-hand point, and
    from hand-sized patches ringed by outline (an empty hand), through the learned colours, so it takes
    in the neck and any bare arm but stops at the outline round leather or fur. A fixed tone the skin
    marking put on anything else (tan fur near a tone) goes back to the nearest colour that isn't skin.
    A sheet already in the exact tones keeps its colours, and only that clean-up runs. learn_from: the
    strip to learn the colours from instead (the plain cut, whose faces have no extra detail)."""
    fw = FRAME[0]
    frames = strip.shape[1] // fw
    rgb = strip[..., :3].astype(int)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    solid = strip[..., 3] > 0
    exact = in_tones(strip, SKIN)
    iris = in_tones(strip, [IRIS])
    hue = solid & skin_hue(r, g, b) & ~iris
    faces = np.zeros(solid.shape, bool)
    middle = np.zeros(solid.shape, bool)
    for f, (x, y, w, h) in enumerate(heads):
        faces[y:y + max(1, int(h * FACE_DEPTH)), f * fw + x:f * fw + x + w] = True
        # The middle of the face down to the chin, where every shade of the skin shows and no collar or
        # fur beside the head does.
        mx = int(w * (1 - LEARN_WIDTH) / 2)
        middle[y:y + max(1, int(h * LEARN_DEPTH)), f * fw + x + mx:f * fw + x + w - mx] = True
    walking = slice(0, min(frames, 8) * fw)
    taught = strip if learn_from is None else learn_from
    t_rgb = taught[..., :3].astype(int)
    t_exact = in_tones(taught, SKIN)
    t_hue = (taught[..., 3] > 0) & skin_hue(t_rgb[..., 0], t_rgb[..., 1], t_rgb[..., 2]) & ~in_tones(taught, [IRIS])
    learn = middle[:, walking] & (t_hue | t_exact)[:, walking]
    if not learn.any():
        return strip
    # Already in the exact tones, nothing is swapped, but the clean-up below still runs.
    sample = t_rgb[:, walking][learn & ~t_exact[:, walking]].astype(np.float64)
    near = np.zeros(solid.shape, bool)
    rank = np.zeros(solid.shape, int)
    deepest = -1
    if t_exact[:, walking][learn].mean() < EXACT_ALREADY and len(sample) >= 8:
        rng = np.random.default_rng(1)
        groups = min(len(SKIN), len(np.unique(sample, axis=0)))
        centres, _ = kmeans2(sample, groups, iter=20, minit="++", seed=rng)
        centres = np.unique(np.rint(centres), axis=0)
        centres = centres[np.argsort(-(centres @ LUMA))]
        dist = np.stack([((rgb - c) ** 2).sum(axis=-1) for c in centres], axis=-1)
        near = solid & ~iris & (dist.min(axis=-1) < SNAP_NEAR ** 2)
        rank = dist.argmin(axis=-1)
        # Only a fourth shade maps to the deepest tone.
        deepest = len(SKIN) - 1 if len(centres) == len(SKIN) else -1
    can = near | exact
    # The deepest shade sits close to dark leather, so it only joins skin it touches; the rest grows.
    deep = (exact & (r == SKIN[-1][0]) & (g == SKIN[-1][1]) & (b == SKIN[-1][2])) | (near & (rank == deepest))
    light = can & ~deep
    seeds = faces & light
    # The weapon hand: the fist round the grip point, and any patch of the learned colours that comes
    # near it, such as a bare forearm above a glove.
    near_labels, _ = ndi.label(near & ~deep if near.any() else light)
    # Skin grown from a hand stays near that hand (a forearm's length), so cloth in a skin tone that
    # touches the hand with no outline between them, like a pale tunic under a resting hand, isn't taken in.
    hands = np.zeros(solid.shape, bool)
    zone = np.zeros(solid.shape, bool)

    def near_point(f, p, reach):
        x, y = f * fw + p[0], p[1]
        return (slice(max(0, y - reach), y + reach + 1), slice(max(f * fw, x - reach), min((f + 1) * fw, x + reach + 1)))

    def join(f, p, reach):
        for k in np.unique(near_labels[near_point(f, p, reach)]):
            if k:
                hands[near_labels == k] = True

    # The weapon hand: the fist round the grip point, and any patch of the learned colours that comes
    # near it, such as a bare forearm above a glove.
    for f, p in enumerate(grips):
        if p is not None:
            box_ = near_point(f, p, 2 * DENSITY)
            hands[box_] |= light[box_]
            join(f, p, GRIP_JOIN)
            zone[near_point(f, p, HAND_ZONE)] = True
    # The off hand: any patch of the skin colours near the off-hand point, which is on the forearm, so a
    # thin bare forearm or a small hand that doesn't pass for a hand on its own shape still joins.
    for f, p in enumerate(offhand):
        if p is not None:
            join(f, p, OFF_JOIN)
            zone[near_point(f, p, HAND_ZONE)] = True
    # A hand: a hand-shaped patch of the learned colours. It's the off hand when it's near the badge,
    # which sits on the forearm (often on armour, so the badge itself is no seed); on a frame with nothing
    # in hand, either hand anywhere above the knees.
    dark = (0.299 * r + 0.587 * g + 0.114 * b) < DARK_LUMA
    for f, (cy, cx), one, where in hand_patches(light, solid, dark, heads):
        off = offhand[f] if f < len(offhand) else None
        by_badge = off is not None and np.hypot(cx - off[0], cy - off[1]) <= OFF_REACH
        rows = np.nonzero(solid[:, f * fw:(f + 1) * fw].any(axis=1))[0]
        above_knees = len(rows) and cy < rows.min() + KNEES * (rows.max() - rows.min())
        empty = f >= len(grips) or grips[f] is None
        if by_badge or (empty and above_knees):
            hands[where] |= one
            zone[where] |= one
    grown = ndi.binary_propagation(seeds, mask=light) | ndi.binary_propagation(hands & zone, mask=light & zone)
    grown |= deep & ndi.binary_dilation(grown)
    out = strip.copy()
    swap = grown & near & ~exact
    out[..., :3][swap] = np.array(SKIN, np.uint8)[rank[swap]]
    stray = exact & ~grown
    if stray.any():
        others = solid & ~exact & ~iris & ~swap
        pal = np.unique(rgb[others].reshape(-1, 3), axis=0)
        if len(pal):
            _, k = cKDTree(pal.astype(np.float64)).query(rgb[stray].astype(np.float64))
            out[..., :3][stray] = pal[k].astype(np.uint8)
    return out


def eye_zone(shape, heads):
    """Where eyes can be, as a mask over the strip: the head's upper part. The head box reaches down past
    the chin, where collars and gems are."""
    fw = FRAME[0]
    allowed = np.zeros(shape, bool)
    for f, (x, y, w, h) in enumerate(heads):
        m = 2 * DENSITY
        allowed[max(0, y - m):y + int(round(h * EYE_DEPTH)) + 1, f * fw + max(0, x - m):f * fw + x + w + m] = True
    return allowed


def clean_iris(strip, heads, pal_fixed_from):
    """The iris colour anywhere but where eyes are goes to the colour round it, so only eyes recolour."""
    iris = in_tones(strip, [IRIS])
    stray = iris & ~eye_zone(iris.shape, heads)
    if stray.any():
        # Each stray takes the nearest colour of a pixel that isn't one.
        keep = ~iris & (strip[..., 3] > 0)
        _, (iy, ix) = ndi.distance_transform_edt(~keep, return_indices=True)
        strip[stray] = strip[iy[stray], ix[stray]]
    return strip


def small_eyes(strip, heads):
    """Redraws each hero eye like the companions' (2 wide): a dark lash row, then the iris and a dark
    pupil. The painted eyes are big, so cutting them leaves 2x3 blue blocks. Thins the brow over each eye
    to one row with skin under it. One iris pixel stays so the game can still recolour the eyes."""
    fw = FRAME[0]
    luma = strip[..., :3].astype(np.float64) @ LUMA
    solid = strip[..., 3] > 0
    skin = in_tones(strip, SKIN)
    for f, (x, y, w, h) in enumerate(heads):
        y0, y1 = max(0, y - 2), y + int(round(h * EYE_DEPTH)) + 1
        x0, x1 = f * fw + max(0, x - 2), f * fw + x + w + 2
        box_ = (slice(y0, y1), slice(x0, x1))
        iris = in_tones(strip[box_], [IRIS])
        labels, n = ndi.label(iris, structure=np.ones((3, 3), bool))
        if n == 0:
            continue
        face = solid[box_] & ~iris
        if not face.any():
            continue
        # The lash: the darkest colour on the face.
        dark_at = np.unravel_index(np.argmin(np.where(face, luma[box_], 999)), face.shape)
        lash = strip[box_][dark_at].copy()
        if luma[box_][dark_at] >= DARK_LUMA:
            continue
        for sl in ndi.find_objects(labels):
            r0, r1 = sl[0].start + y0, sl[0].stop + y0
            c0, c1 = sl[1].start + x0, sl[1].stop + x0
            bh, bw = r1 - r0, c1 - c0
            # Fill the old eye with the skin tone most used round it.
            ring = (slice(max(0, r0 - 2), r1 + 2), slice(max(0, c0 - 2), c1 + 2))
            tones = [int((in_tones(strip[ring], [t]) & skin[ring]).sum()) for t in SKIN]
            fill = np.array(SKIN[int(np.argmax(tones))] if max(tones) else SKIN[0], np.uint8)
            old = in_tones(strip[r0:r1, c0:c1], [IRIS])
            strip[r0:r1, c0:c1, :3][old] = fill
            ew = min(2, bw)
            left = c0 + (bw - ew + 1) // 2
            top = r0 + max(0, bh - 2) // 2
            if bh == 1:
                top = r0 - 1
            cols = slice(left, left + ew)
            # Brow: in the eye's columns, the dark rows just above go; the top one moves up to leave a gap.
            for c in range(left, left + ew):
                above = [r for r in range(max(0, top - 4), top) if solid[r, c] and luma[r, c] < DARK_LUMA]
                if not above:
                    continue
                colour = strip[above[0], c, :3].copy()
                for r in above:
                    strip[r, c, :3] = fill
                    luma[r, c] = 255
                brow = min(top - 2, max(above[0], top - 3))
                if brow >= 0:
                    strip[brow, c, :3] = colour
                    luma[brow, c] = 0
            strip[top, cols, :3] = lash[:3]
            strip[top, cols, 3] = 255
            strip[top + 1, left, :3] = IRIS
            strip[top + 1, left, 3] = 255
            if ew == 2:
                strip[top + 1, left + 1, :3] = lash[:3]
                strip[top + 1, left + 1, 3] = 255
            luma[top, cols] = 0
    return strip


#: How tall a fighting crouch (ready, wind-up, strike, block, hurt) stands against standing, when the
#: fight sheet's drawn at the moves sheet's scale (Valencia's, the bandit's and the Red Gull's are).
CROUCH = 0.92


def fight_scale(moves, fight):
    """How big the fight sheet's figures are drawn against the moves sheet's, so both cut to one size.
    ChatGPT often draws the fight sheet smaller. Neither height (crouches, raised blades) nor painted
    area (swings, spells) says it alone, so it's the mean of the two, and never bigger than 1.05."""
    def tall(m):
        b = box(m)
        return b[3] - b[1]
    stand = tall(moves[0])
    by_height = float(np.median([tall(fight[i]) for i in (0, 1, 2, 4, 5)])) / stand / CROUCH
    by_area = float(np.sqrt(np.median([f.sum() for i, f in enumerate(fight) if i != 6])
                            / np.median([m.sum() for m in moves])))
    return min(1.05, (by_height + by_area) / 2)


def hero_marks(picture, keyed, masks):
    """Which fixed colour each pixel of a hero picture is (the skin tones' numbers, the iris after
    them), -1 elsewhere."""
    rgb = picture[..., :3]
    alpha = keyed[..., 3] > 0
    skin = skin_marks(rgb, alpha)
    m = skin.copy()
    m[eyes_of(rgb, alpha & (skin < 0))] = len(SKIN)
    return m


def in_tones(strip, tones):
    """Where a strip's solid pixels are exactly one of the colours."""
    solid = strip[..., 3] > 0
    found = np.zeros(solid.shape, bool)
    for tone in tones:
        found |= solid & (strip[..., 0] == tone[0]) & (strip[..., 1] == tone[1]) & (strip[..., 2] == tone[2])
    return found


def skin_hue(r, g, b):
    """Skin-coloured: red over green over blue, but not so yellow as gold or brass trim."""
    return (r > 120) & (r - g > 25) & (g > b) & (g - b < 75) & (r - b > 40)


def eyes_of(rgb, where):
    """The irises: small blue patches ringed mostly by face (skin-coloured or dark outline pixels). The ring
    is what tells an eye from a blue gem on armour or a blue robe, wherever the head is."""
    r, g, b = (rgb[..., i].astype(int) for i in range(3))
    blue = where & (b > r + 40) & (b > g + 12)
    labels, n = ndi.label(blue, structure=np.ones((3, 3), bool))
    eyes = np.zeros(blue.shape, bool)
    if n == 0:
        return eyes
    facey = skin_hue(r, g, b)
    dark = (0.299 * r + 0.587 * g + 0.114 * b) < DARK_LUMA
    # The whites of the eyes.
    low, high = np.minimum(np.minimum(r, g), b), np.maximum(np.maximum(r, g), b)
    white = (low > EYE_WHITE[0]) & (high - low < EYE_WHITE[1])
    for i, sl in enumerate(ndi.find_objects(labels), start=1):
        y0, x0 = max(0, sl[0].start - EYE_RING), max(0, sl[1].start - EYE_RING)
        box_ = (slice(y0, sl[0].stop + EYE_RING), slice(x0, sl[1].stop + EYE_RING))
        one = labels[box_] == i
        if not EYE_SIZE[0] <= one.sum() <= EYE_SIZE[1]:
            continue
        ring = ndi.binary_dilation(one, iterations=EYE_RING) & ~one & ~blue[box_]
        if not ring.any():
            continue
        skin_part = (facey[box_] & ring).sum() / ring.sum()
        if skin_part >= EYE_SKIN and ((facey[box_] | dark[box_] | white[box_]) & ring).sum() / ring.sum() >= EYE_FACE:
            eyes[box_] |= one
    return eyes


# --------------------------------------------------------------------------- #
# What's written: the painting in full colour, and a hero's marks
# --------------------------------------------------------------------------- #

def off_backdrop(keyed):
    """The keyed picture with the backdrop's pink taken out of its rim: float, premultiplied. key_out
    cuts a hard edge, and the pixels along it can still be part magenta (a pink spot in a gap between
    hair and cheek). A rim pixel that's pinker than the least pink pixel near it is that much backdrop,
    so that much magenta comes out of its colour and off its alpha. A purple cloak keeps its purple:
    everything near its edge is as purple."""
    rgb = keyed[..., :3].astype(np.float64)
    solid = keyed[..., 3] > 0
    spill = np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1]
    rim = solid & (ndi.distance_transform_edt(solid) <= KEY_RIM)
    least = np.maximum(ndi.minimum_filter(np.where(solid, spill, 255.0), size=2 * KEY_RIM + 1), 0.0)
    share = np.where(rim, np.clip((spill - least) / np.maximum(255.0 - least, 1.0), 0.0, 1.0), 0.0)
    keep = 1.0 - share
    clean = np.clip((rgb - share[..., None] * np.array(T_KEY, np.float64)) / np.maximum(keep, 0.05)[..., None], 0.0, 255.0)
    alpha = keyed[..., 3] * keep
    return np.concatenate([clean * (alpha / 255.0)[..., None], alpha[..., None]], axis=-1)


def shrunk(m, per):
    """A figure's box in the picture and its size on the strip, the way place sizes it."""
    bx0, by0, bx1, by1 = box(m)
    return bx0, by0, bx1, by1, max(2, int(round((bx1 - bx0) / per))), max(2, int(round((by1 - by0) / per)))


def carry(layer, masks, placements):
    """A layer over the picture (float, a value or more per pixel) shrunk onto the strip the way place
    shrinks the figures, so each texel gets what its pixels had."""
    fw, fh = FRAME
    strip = np.zeros((fh, fw * len(masks), layer.shape[2]), np.float64)
    for f, (m, (_, _, per, left, top)) in enumerate(zip(masks, placements)):
        bx0, by0, bx1, by1, sw, sh = shrunk(m, per)
        small = sk.resize(layer[by0:by1, bx0:bx1] * m[by0:by1, bx0:bx1, None], sw, sh)
        x0, y0 = max(0, left), max(0, top)
        x1, y1 = min(fw, left + sw), min(fh, top + sh)
        if x1 > x0 and y1 > y0:
            strip[y0:y1, f * fw + x0:f * fw + x1] = small[y0 - top:y1 - top, x0 - left:x1 - left]
    return strip


def to_picture(texels, masks, placements):
    """A mask over the strip as a mask over the picture: each of a figure's pixels takes its texel's."""
    fw, fh = FRAME
    out = np.zeros(masks[0].shape, bool)
    for f, (m, (_, _, per, left, top)) in enumerate(zip(masks, placements)):
        bx0, by0, bx1, by1, sw, sh = shrunk(m, per)
        xs = left + np.minimum((np.arange(bx1 - bx0) + 0.5) * sw / (bx1 - bx0), sw - 1).astype(int)
        ys = top + np.minimum((np.arange(by1 - by0) + 0.5) * sh / (by1 - by0), sh - 1).astype(int)
        inside = ((ys >= 0) & (ys < fh))[:, None] & ((xs >= 0) & (xs < fw))[None, :]
        part = texels[:, f * fw:(f + 1) * fw][np.ix_(np.clip(ys, 0, fh - 1), np.clip(xs, 0, fw - 1))]
        out[by0:by1, bx0:bx1] |= part & inside & m[by0:by1, bx0:bx1]
    return out


def with_blush(skin, work, heads):
    """The measured skin with the rest of each face: in the head box, the warm texels joined to it.
    That's the blush and the highlights, and on a hero ChatGPT painted warmer than the fixed tones, most
    of the face: the measured copy only has the bits that happen to be near a tone, and the rest stayed
    light on a dark hero. The jaw's dark line and the eyes aren't warm, so it stops at them."""
    fw = FRAME[0]
    rgb = work[..., :3].astype(int)
    warm = (work[..., 3] > 0) & skin_hue(rgb[..., 0], rgb[..., 1], rgb[..., 2])
    inside = np.zeros(skin.shape, bool)
    for f, (x, y, w, h) in enumerate(heads):
        inside[y:y + h, f * fw + x:f * fw + x + w] = True
    return skin | ndi.binary_propagation(skin & inside, mask=(warm | skin) & inside)


def red_shade(rgb):
    """Where a picture is the red a face is shaded with: lips, an eyelid's crease, the chin's shadow on the neck."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (r >= SKIN_RED[0]) & (r - g >= SKIN_RED[1]) & (r - b >= SKIN_RED[2])


def with_neck(painted, rgb, solid, lights, masks, placements, heads):
    """The picture's skin with each figure's neck added. ChatGPT paints the neck a brighter, more orange
    peach than the fixed tones, with the chin's red shadow across the top of it, under the jaw's dark
    line. So the measured copy leaves it out, and it stayed light under a dark face. A patch of those
    colours that starts within NECK_GAP pixels of the face is neck, if it's in line with the head and
    small against it. Leather is the same kind of orange, so a patch that runs on into the armour is
    too big and is left alone, as it was before.
    lights: the face's light colours as painted. heads: each figure's head box in its frame."""
    if not lights:
        return painted
    # The face's colours by how red they are over green and how green over blue. The lit neck is the
    # same peach or a more orange one, and as bright: cream, gold and fur all fall outside.
    warm = [float(t[0] - t[1]) for t in lights]
    yellow = [float(t[1] - t[2]) for t in lights]
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lit = ((r >= min(float(t[0]) for t in lights) - NECK_DIM)
           & (r - g >= min(warm) - NECK_WARM[0]) & (r - g <= max(warm) + NECK_WARM[1])
           & (g - b >= min(yellow) - NECK_YELLOW[0]) & (g - b <= max(yellow) + NECK_YELLOW[1]))
    like = solid & (lit | red_shade(rgb))
    out = painted.copy()
    for m, (_, _, per, left, top), (x, y, w, h) in zip(masks, placements, heads):
        bx0, by0, bx1, by1, sw, sh = shrunk(m, per)
        kx, ky = (bx1 - bx0) / sw, (by1 - by0) / sh
        # The head box in the figure's own box of the picture.
        hx0, hy0 = (x - left) * kx, (y - top) * ky
        hx1, hy1 = (x + w - left) * kx, (y + h - top) * ky
        mine = (slice(by0, by1), slice(bx0, bx1))
        skin = (painted & m)[mine]
        face = np.zeros(skin.shape, bool)
        face[max(0, int(hy0) - NECK_GAP):max(0, int(hy1) + NECK_GAP), max(0, int(hx0) - NECK_GAP):max(0, int(hx1) + NECK_GAP)] = True
        face &= skin
        if not face.any():
            continue
        can = (like & m)[mine] & ~skin
        labels, n = ndi.label(ndi.binary_propagation(ndi.binary_dilation(face, iterations=NECK_GAP) & can, mask=can))
        # Along the body and across it: down and across standing, the other way lying down.
        lying = bx1 - bx0 > by1 - by0
        head_along, head_across = (hx1 - hx0, hy1 - hy0) if lying else (hy1 - hy0, hx1 - hx0)
        for i, sl in enumerate(ndi.find_objects(labels), start=1):
            tall, wide = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
            along, across = (wide, tall) if lying else (tall, wide)
            one = labels[sl] == i
            # In line with the head: under it standing, beside it lying down.
            middle = (sl[0].start + sl[0].stop) / 2 if lying else (sl[1].start + sl[1].stop) / 2
            lo, hi = (hy0, hy1) if lying else (hx0, hx1)
            if (lo <= middle <= hi and along <= NECK_SIZE[0] * head_along and across <= NECK_SIZE[1] * head_across
                    and one.sum() <= NECK_SIZE[2] * head_along * head_across):
                out[mine][sl] |= one
    return out


def with_lines(painted, rgb, solid):
    """The picture's skin with the red lines in it added: lips, an eyelid's crease, the warm line ChatGPT
    paints under the jaw. They're skin in shadow, so they darken with a dark skin instead of staying
    bright red on it. Only a red pixel with skin close on both sides counts (a gap in the skin that
    closes up), so a red collar beside the neck keeps its colour."""
    return painted | (ndi.binary_closing(painted, iterations=SKIN_LINE) & solid & red_shade(rgb))


def hue_sat_value(rgb):
    """Each pixel's hue (degrees, -180 to 180, red at 0), saturation (0 to 1) and value (0 to 255)."""
    c = rgb.astype(np.float64)
    high, low = c.max(axis=-1), c.min(axis=-1)
    hue = np.degrees(np.arctan2(np.sqrt(3) * (c[..., 1] - c[..., 2]), 2 * c[..., 0] - c[..., 1] - c[..., 2]))
    return hue, (high - low) / np.maximum(high, 1), high


def with_hands(painted, rgb, alpha, masks, placements, heads, grips, offs, keep, talk=None):
    """The picture's skin outside the heads, found again: the bare hands and arms, and no gear. The measured
    copy only found a hand by the rod, the badge or the exact tones, so empty hands, the bow's drawing hand
    and bare upper arms stayed light on a dark hero, while a cuff, bracelet or tan robe joined to a marked
    hand took the skin colour.

    The face says what this sheet's skin looks like: its hue and saturation at each lightness. A patch of
    pixels near those (between the outlines) is skin when, all told, it sits on the face's colours, has a
    lit part, and is a hand or arm: the patch round the rod's grip, a patch at the badge the measured copy
    had marked, or a thick or air-edged patch near the badge or above the hips (the bow's drawing hand, an
    upper arm, an open hand). Tan cloth and fur can be painted in the
    skin's own colours, so below the hips only the hands by the rod and badge count, and a patch joined
    to the head keeps only what was marked from the face (the neck and chest, not a fur collar).

    keep: pixels that stay skin whatever (the neck). talk: the talk frame's number on the walking sheet,
    which also looks where the standing frame's hands were. grips, offs: each figure's rod grip and badge
    in the picture, or None."""
    hue, sat, value = hue_sat_value(rgb)
    solid = alpha > 0
    box, face = np.zeros(solid.shape, bool), np.zeros(solid.shape, bool)
    for m, (_, _, per, left, top), (x, y, w, h) in zip(masks, placements, heads):
        bx0, by0, bx1, by1, sw, sh = shrunk(m, per)
        kx, ky = (bx1 - bx0) / sw, (by1 - by0) / sh
        hx0, hy0 = bx0 + (x - left) * kx, by0 + (y - top) * ky
        box[max(0, int(hy0)):int(math.ceil(hy0 + h * ky)), max(0, int(hx0)):int(math.ceil(hx0 + w * kx))] = True
        mx = w * kx * (1 - LEARN_WIDTH) / 2
        face[max(0, int(hy0)):int(hy0 + h * ky * LEARN_DEPTH), max(0, int(hx0 + mx)):int(hx0 + w * kx - mx)] = True
    taught = painted & face & (alpha >= 0.98)
    if taught.sum() < TONE_TEXELS:
        return painted
    # The face's hue and saturation at each lightness, in bands; a band the face doesn't use takes the nearest.
    bands = np.clip(value.astype(int) // HAND_BAND, 0, 255 // HAND_BAND)
    count = np.bincount(bands[taught], minlength=256 // HAND_BAND + 1)
    used = np.flatnonzero(count >= 30)
    if not len(used):
        return painted
    at = np.arange(len(count))
    face_hue = np.interp(at, used, [np.median(hue[taught & (bands == b)]) for b in used])
    face_sat = np.interp(at, used, [np.median(sat[taught & (bands == b)]) for b in used])
    off_hue, off_sat = hue - face_hue[bands], sat - face_sat[bands]
    like = (alpha >= 0.5) & (np.abs(off_hue) <= HAND_PIXEL[0]) & (np.abs(off_sat) <= HAND_PIXEL[1]) \
        & (value >= np.percentile(value[taught], 2) - HAND_DIM)
    lit = np.median(value[taught])
    head_area = box.sum() / max(1, len(masks))
    out = (painted & box) | keep
    rejected = np.zeros(solid.shape, bool)
    for f, m in enumerate(masks):
        ys, xs = np.nonzero(m)
        y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
        lying = x1 - x0 > y1 - y0
        held = [grips[f]] if grips[f] is not None else []
        badges = [offs[f]] if offs[f] is not None else []
        if f == talk:
            # The talk frame stands like the first: its empty hand hangs where the first frame's hands are.
            for p in [grips[0], offs[0]]:
                if p is not None:
                    _, _, per0, left0, top0 = placements[0]
                    bx, by, per, left, top = placements[f]
                    fx, fy = left0 + (p[0] - placements[0][0]) / per0, top0 + (p[1] - placements[0][1]) / per0
                    badges.append((bx + (fx - left) * per, by + (fy - top) * per))
        head_x = np.nonzero((box & m).any(axis=0))[0].mean() if (box & m).any() else x0
        labels, n = ndi.label((like & m & ~box)[y0:y1 + 1, x0:x1 + 1])
        for k, sl in enumerate(ndi.find_objects(labels), start=1):
            one = labels[sl] == k
            if one.sum() < HAND_SPECK:
                continue
            at = (slice(y0 + sl[0].start, y0 + sl[0].stop), slice(x0 + sl[1].start, x0 + sl[1].stop))
            py, px = np.nonzero(one)
            py, px = py + at[0].start, px + at[1].start

            def reach(points):
                return min([np.hypot(px - p[0], py - p[1]).min() for p in points] or [np.inf])

            hue_off = np.median(off_hue[at][one])
            on_face = (HAND_HUE[0] <= hue_off <= HAND_HUE[1] and abs(np.median(off_sat[at][one])) <= HAND_SAT
                       and np.percentile(value[at][one], 90) >= lit - HAND_LIT)
            # The forearm under the badge can be painted yellower than the face (a lit far arm); it was
            # marked from the badge already, so it stays when its hue is only a little off.
            if not on_face and hue_off <= HAND_BADGE_HUE and abs(np.median(off_sat[at][one])) <= HAND_SAT \
                    and reach(badges[:1]) <= HAND_BADGE_ON and painted[at][one].mean() >= 0.5:
                on_face = True
            if not on_face:
                rejected[at] |= one
                continue
            # Fingers split by their lines still make a hand: the shape's thickness with small gaps closed.
            closed = ndi.binary_closing(np.pad(one, 3), iterations=2)
            thick = ndi.distance_transform_edt(closed).max()
            big = one.sum() >= HAND_PATCH * head_area and thick >= HAND_THICK[0]
            try:
                filled = one.sum() / max(1.0, ConvexHull(np.argwhere(np.pad(one, 1))).volume)
            except Exception:
                filled = 1.0
            # A hand or arm is at the edge of the figure, with air round part of it; laces, fur and tunic
            # flaps in the skin's colours sit inside it. The neck and chest join the head.
            r = HAND_RING
            around = (slice(max(0, at[0].start - r), at[0].stop + r), slice(max(0, at[1].start - r), at[1].stop + r))
            grown = np.zeros(solid[around].shape, bool)
            grown[py - around[0].start, px - around[1].start] = True
            ring = ndi.binary_dilation(grown, iterations=r) & ~ndi.binary_dilation(grown, iterations=2)
            air = (~solid[around])[ring].mean() if ring.any() else 0.0
            by_head = (ndi.binary_dilation(grown, iterations=2) & box[around]).any()
            up = abs(px.mean() - head_x) <= HIPS[1] * (x1 - x0) if lying else py.mean() <= y0 + HIPS[0] * (y1 - y0)
            arm = (thick >= HAND_THICK[1] and filled >= HAND_SOLID[0]) or (filled >= HAND_SOLID[1] and air >= HAND_AIR[0]) \
                or (filled >= HAND_SOLID[2] and air >= HAND_AIR[1])
            if by_head and not (arm and air >= HAND_AIR[0]):
                # The neck and chest keep what was found from the face; a fur collar round them isn't added.
                out[at] |= one & painted[at]
            elif reach(held) <= GRIP_REACH or (reach(badges) <= GRIP_REACH and painted[at][one].mean() >= 0.5) \
                    or (big and arm and (up or reach(badges) <= BADGE_REACH)):
                out[at] |= one
            else:
                rejected[at] |= one
    # The lines and shading inside a hand go with it; its edge goes by how much light it has (soft_marks).
    return out | (ndi.binary_fill_holes(out & ~box) & solid & ~rejected & ~box)


def soft_marks(work, measured, heads, sheets):
    """How much of each texel is skin, and how much is iris, 0 to 1. The skin is what the measured copy
    has in the fixed tones, and the blush. In the picture that's the warm pixels of those texels, and
    the warm pixels joined to them in the texels beside (an edge texel the copy took for outline can be
    half skin), the neck (with_neck) and the red lines (with_lines). They're shrunk like the figures and weighed by light: a texel
    half skin and half dark outline gets nearly all its light from the skin, so nearly all of it changes
    with the skin. The iris is the picture's eye pixels, only where eyes can be, weighed by area or by
    light, whichever is more, so no blue is left in a texel that's part eye white or part lash.
    sheets: (first frame, the picture off its backdrop, its marks, figure masks, placements) for each picture;
    a look's also carry each figure's rod grip and badge in the picture, and its hands are found again
    (with_hands)."""
    fw = FRAME[0]
    core = with_blush(in_tones(measured, SKIN), work, heads)
    near = ndi.binary_dilation(core, structure=np.ones((3, 3), bool))
    # The face's two light tones as this sheet paints them.
    lights = []
    for tone in SKIN[:2]:
        band = in_tones(measured, [tone]) & (work[..., 3] == 255)
        if band.sum() >= TONE_TEXELS:
            lights.append(work[..., :3][band].astype(np.float64).mean(axis=0))
    skin, iris = np.zeros(core.shape), np.zeros(core.shape)
    for first, clean, marks, masks, placements, *held in sheets:
        part = slice(first * fw, (first + len(masks)) * fw)
        alpha = clean[..., 3] / 255.0
        rgb = (clean[..., :3] / np.maximum(alpha, 1e-6)[..., None]).astype(int)
        warm = (alpha > 0) & (((marks >= 0) & (marks < len(SKIN))) | skin_hue(rgb[..., 0], rgb[..., 1], rgb[..., 2]))
        painted = ndi.binary_propagation(to_picture(core[:, part], masks, placements) & warm,
                                         mask=to_picture(near[:, part], masks, placements) & warm)
        necked = with_neck(painted, rgb, alpha > 0, lights, masks, placements, heads[first:first + len(masks)])
        if held:
            painted = with_hands(necked, np.clip(rgb, 0, 255), alpha, masks, placements, heads[first:first + len(masks)],
                                 *held, keep=necked & ~painted, talk=MOVES.index("talk") if first == 0 else None)
        else:
            painted = necked
        painted = with_lines(painted, rgb, alpha > 0)
        # The iris as painted runs from navy to cyan, with a cyan glint under the lash. The eye marking
        # only takes the blue, so the cool pixels close by are taken in too, or they stay cyan in a brown eye.
        high, low = rgb.max(axis=-1), rgb.min(axis=-1)
        cool = (alpha > 0) & (rgb[..., 2] - rgb[..., 0] > EYE_COOL[0]) & (high - low > EYE_COOL[1] * high)
        eye = marks == len(SKIN)
        eye |= cool & ndi.binary_dilation(eye, iterations=EYE_GROW)
        light = clean[..., :3] @ LUMA
        got = carry(np.stack([light * painted, light * eye, light, alpha * eye, alpha], axis=-1), masks, placements)
        lit = got[..., 2] >= MARK_DARK
        skin[:, part] = np.where(lit, got[..., 0] / np.maximum(got[..., 2], MARK_DARK), 0.0)
        iris[:, part] = np.maximum(np.where(lit, got[..., 1] / np.maximum(got[..., 2], MARK_DARK), 0.0),
                                   np.where(got[..., 4] > 0.02, got[..., 3] / np.maximum(got[..., 4], 0.02), 0.0))
    solid = work[..., 3] > 0
    skin = np.where(solid, np.clip(skin, 0.0, 1.0), 0.0)
    iris = np.where(solid & eye_zone(solid.shape, heads), np.clip(iris, 0.0, 1.0), 0.0)
    return skin, iris


def even_skin(work, measured, skin):
    """The painted skin moved onto the fixed tones without flattening it. The measured copy says which
    texels are which tone; each tone's average painted colour is moved onto its fixed colour, and the
    colours between go along with it by how light they are. So a look ChatGPT painted warmer than the
    fixed tones ends up on them, like the others, and the game's skin colours come out right. Only as
    much as a texel is skin."""
    rgb = work[..., :3].astype(np.float64)
    nodes = []
    for tone in SKIN:
        band = in_tones(measured, [tone]) & (work[..., 3] == 255) & (skin > 0.9)
        if band.sum() >= TONE_TEXELS:
            mean = rgb[band].mean(axis=0)
            nodes.append((float(mean @ LUMA), np.clip(np.array(tone) / np.maximum(mean, 1.0), 1 / TONE_MOVE, TONE_MOVE)))
    if not nodes:
        return work
    nodes.sort(key=lambda n: n[0])
    light = rgb @ LUMA
    ratio = np.stack([np.interp(light, [n[0] for n in nodes], [n[1][c] for n in nodes]) for c in range(3)], axis=-1)
    out = work.copy()
    out[..., :3] = np.clip(np.rint(rgb * (1 + skin[..., None] * (ratio - 1))), 0, 255).astype(np.uint8)
    return out


def marks_picture(skin, iris):
    """The marks as a picture: red is the skin's share of a texel, blue the iris's."""
    out = np.zeros(skin.shape + (4,), np.uint8)
    out[..., 0] = np.rint(skin * 255)
    out[..., 2] = np.rint(iris * 255)
    out[..., 3] = np.where((out[..., 0] > 0) | (out[..., 2] > 0), 255, 0)
    return out


def cut_figure(ident, paths, kind, table):
    """A character's strip of frames facing right: (rgba, frames, info for people.json, placements, and
    a hero's marks picture)."""
    tall = height_of(ident, table)
    hero = kind == "heroes"
    sheets = []
    if kind == "npcs":
        # A walking townsperson has the moves sheet; a standing one the standing sheet.
        if "moves" in paths:
            sheets.append(("moves", paths["moves"], 4, 2))
        else:
            sheets.append(("stand", paths["stand"], 4, 1))
    else:
        for sheet in ("moves", "fight"):
            if sheet in paths:
                sheets.append((sheet, paths[sheet], 4, 2))
    read = [(name, *read_sheet(p, c, r), c, r) for name, p, c, r in sheets]
    # One scale for the character: the standing figure (moves 1, stand 1), or the fight's ready.
    ref_name, _, _, ref_masks, _, _ = read[0]
    x0, y0, x1, y1 = box(ref_masks[0])
    per = (y1 - y0) / (tall * WORK) * (0.95 if ref_name == "fight" else 1.0)
    strips, marks, placements, drawn, painted = [], [], {}, [], []
    for name, picture, keyed, masks, cols, rows in read:
        sheet_per = per
        if name == "fight" and ref_name == "moves":
            sheet_per = per * fight_scale(ref_masks, masks)
        m = hero_marks(picture, keyed, masks) if hero else None
        work, marked, place_list = place(keyed, masks, sheet_per, cols, rows, m)
        clean = off_backdrop(keyed)
        drawn.append((sum(s.shape[1] for s in strips) // FRAME[0], clean, m, masks, place_list))
        painted.append(carry(clean, masks, place_list))
        strips.append(work)
        marks.append(marked)
        placements[name] = place_list
    # The painting as it's written: every colour, soft edges.
    sheet = sk.unpremultiply(np.concatenate(painted, axis=1))
    frames = sheet.shape[1] // FRAME[0]
    info = {"frames": frames, "sheets": [name for name, *_ in read], "height": tall}
    if not hero:
        return sheet, frames, info, placements, None
    # A hero's heads, skin and eyes are measured on a hard-edged copy in 64 colours and the exact tones.
    work = np.concatenate(strips, axis=1)
    marked = np.concatenate(marks, axis=1)
    fixed = SKIN + [IRIS]
    strip = pixelate(work, COLOURS, fixed, marked, wins=(len(SKIN),))
    # The heads come from the plain cut, so the softer faces don't move them (the hair sits by them).
    heads = frame_heads(strip, frames)
    by_hand = HEADS_BY_HAND.get(ident)
    if by_hand:
        # The hair goes by the boxes set by hand. The face is measured in the box found, which fits the
        # painted eyes, unless that box is off the head.
        heads = [h if abs(h[0] + h[2] / 2 - b[0] - b[2] / 2) <= b[2] / 2 and abs(h[1] + h[3] / 2 - b[1] - b[3] / 2) <= b[3] / 2
                 else b for h, b in zip(heads, by_hand)]
    strip = pixelate(work, COLOURS, fixed, marked, wins=(len(SKIN),), soft=face_area(strip, heads))
    strip = clean_iris(strip, heads, None)
    if DENSITY == 1:
        strip = small_eyes(strip, heads)
    info["heads"] = by_hand or heads
    info["skin"] = ["%02x%02x%02x" % s for s in SKIN]
    info["eyes"] = ["%02x%02x%02x" % IRIS]
    skin, iris = soft_marks(sheet, strip, heads, drawn)
    return even_skin(sheet, strip, skin), frames, info, placements, marks_picture(skin, iris)


# --------------------------------------------------------------------------- #
# Armour looks: the hero's poses in one armour, with the grip marked
# --------------------------------------------------------------------------- #

def marker(rgb, colour):
    """Where a marker colour is painted, within the shared tolerance."""
    return np.sqrt(((rgb.astype(np.float64) - np.array(colour, np.float64)) ** 2).sum(axis=2)) < gt.MARKER_TOLERANCE


def paint_out(arrays, where, source=None):
    """Each pixel in where takes the value of the nearest source pixel (anything outside where, so a rod
    held out in the air goes clear), in every array, the way clean_iris does it."""
    source = ~where if source is None else source
    _, (iy, ix) = ndi.distance_transform_edt(~source, return_indices=True)
    for a in arrays:
        a[where] = a[iy[where], ix[where]]


def fist_gap(t):
    """Where the fist hides the rod, as a distance along it, or None. ChatGPT paints the rod through the
    fist, so it shows on both sides with a gap; the biggest gap of a fist's size is the hand."""
    lo = t.min()
    seen = np.zeros(int(t.max() - lo) + 1, bool)
    seen[(t - lo).astype(int)] = True
    best, i = None, 0
    while i < len(seen):
        j = i
        while j < len(seen) and not seen[j]:
            j += 1
        if FIST_GAP[0] <= j - i <= FIST_GAP[1] and (best is None or j - i > best[1] - best[0]):
            best = (i, j)
        i = j + 1
    return None if best is None else lo + (best[0] + best[1]) / 2


def rod_of(rod, centre, middle=False):
    """A rod's grip (x, y at picture size) and angle in degrees. Through the fist: the middle of the gap
    the fist makes, pointing along the longer side (the blade; the short side is the pommel). Otherwise
    the end nearest the figure's middle, pointing along the rod. middle: with no gap the grip is the rod's
    centre (the bow's short grip stretch, held in the middle)."""
    ys, xs = np.nonzero(rod)
    pts = np.stack([xs + 0.5, ys + 0.5], axis=1)
    mid = pts.mean(axis=0)
    axis = np.linalg.svd(pts - mid, full_matrices=False)[2][0]
    t = (pts - mid) @ axis
    a, b = mid + axis * t.min(), mid + axis * t.max()
    gap = fist_gap(t)
    if gap is not None and not middle:
        grip = mid + axis * gap
        tip = b if t.max() - gap >= gap - t.min() else a
        return grip, math.degrees(math.atan2(tip[1] - grip[1], tip[0] - grip[0])) % 360
    # The bow's angle runs from the end nearest the middle, whatever the gap.
    if np.hypot(*(a - centre)) > np.hypot(*(b - centre)):
        a, b = b, a
    deg = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) % 360
    if middle:
        return (mid + axis * gap if gap is not None else mid), deg
    return a, deg


def without_specks(mask):
    """A marker without its specks: stray cyan highlights far off would stretch the rod."""
    labels, n = ndi.label(mask, structure=np.ones((3, 3), bool))
    if n == 0:
        return mask
    sizes = ndi.sum(np.ones(mask.shape), labels, np.arange(1, n + 1))
    return np.isin(labels, np.arange(1, n + 1)[sizes >= MARKER_SPECK])


def biggest(mask):
    """A mask's biggest patch: a second badge painted in a cell doesn't pull the off hand between them."""
    labels, n = ndi.label(mask, structure=np.ones((3, 3), bool))
    if n < 2:
        return mask
    sizes = ndi.sum(np.ones(mask.shape), labels, np.arange(1, n + 1))
    return labels == int(np.argmax(sizes)) + 1


def find_markers(keyed, masks, bow):
    """Each figure's rod (grip point and angle) and badge centre at picture size, or None; and where the
    markers are, to paint out."""
    rgb, solid = keyed[..., :3], keyed[..., 3] > 0
    red, green, blue = (rgb[..., i].astype(int) for i in range(3))
    # The rod's blended edge: cyan-ish pixels joined to the rod. Not cyan anywhere, since armour has cyan gems.
    rods = marker(rgb, gt.ROD) & solid
    cyanish = solid & (green > 170) & (blue > 170) & (red < np.minimum(green, blue) - 90)
    rods = ndi.binary_propagation(rods, mask=rods | cyanish)
    # The badge: any vivid green. ChatGPT sometimes paints the whole badge yellow-green, far off pure green.
    badges = (marker(rgb, gt.BADGE) | ((green > 190) & (green > red + 90) & (green > blue + 110))) & solid
    grips, offs = [], []
    for m in masks:
        r, g = without_specks(rods & m), biggest(badges & m)
        if r.sum() >= MARKER_SPECK:
            cy, cx = ndi.center_of_mass(m)
            grips.append(rod_of(r, np.array([cx, cy]), bow))
        else:
            grips.append(None)
        if g.sum() >= MARKER_SPECK:
            ys, xs = np.nonzero(g)
            offs.append((xs.mean() + 0.5, ys.mean() + 0.5))
        else:
            offs.append(None)
    return grips, offs, ndi.binary_dilation(rods | badges, iterations=MARKER_EDGE)


def to_frame(point, placement):
    """A picture point in frame texels, placed the way cut_hair places the hair."""
    bx0, by0, per, left, top = placement
    return (int(math.floor((left + (point[0] - bx0) / per) / WORK)),
            int(math.floor((top + (point[1] - by0) / per) / WORK)))


def paint_look(paths):
    """An armour look's pictures off their backdrop, the rod and badge found and painted out, placed on its
    24-frame strip (walking, then the fight and bow fight sets; a set that isn't painted is left empty).
    Returns the sets painted, the working strip and its fixed colours' marks, the painting as it's written
    (before the skin is evened), each picture's (first frame, picture off its backdrop, marks, figure masks,
    placements, rod grips, badges) with the grips and badges in the picture, and each frame's grip and
    off-hand point."""
    read = {}
    for sheet in gt.LOOK_SHEETS:
        if sheet not in paths:
            continue
        picture, keyed, masks = read_sheet(paths[sheet], 4, 2)
        marks = hero_marks(picture, keyed, masks)
        # Find the cyan rod in the hand and the green badge, then paint both out.
        grips, offs, where = find_markers(keyed, masks, sheet == "fight-bow")
        paint_out([keyed, marks], where)
        masks = [m & (keyed[..., 3] > 0) for m in masks]
        missing = [f + 1 for f, g in enumerate(grips) if g is None and f not in gt.EMPTY_HANDED[sheet]]
        if len(missing) > 2:
            raise Problem("%s: %d frames that hold something have no cyan rod (cells %s); the %s sheet needs the rod "
                          "in the weapon hand." % (sk.shown(paths[sheet]), len(missing), ", ".join(map(str, missing)), sheet))
        read[sheet] = (keyed, masks, marks, grips, offs)
    # One scale for the look: the standing figure, or the first fight set's ready.
    ref = next(iter(read))
    x0, y0, x1, y1 = box(read[ref][1][0])
    per = (y1 - y0) / (STANDARD * WORK) * (1.0 if ref == "moves" else 0.95)
    fw, fh = FRAME[0] * WORK, FRAME[1] * WORK
    strips, marks_all, grips_out, offhand, drawn, painted = [], [], [], [], [], []
    for sheet in gt.LOOK_SHEETS:
        if sheet not in read:
            strips.append(np.zeros((fh, fw * 8, 4), np.uint8))
            painted.append(np.zeros((fh, fw * 8, 4), np.float64))
            marks_all.append(np.full((fh, fw * 8), -1, np.int32))
            grips_out += [None] * 8
            offhand += [None] * 8
            continue
        keyed, masks, marks, grips, offs = read[sheet]
        sheet_per = per
        if sheet != "moves" and ref == "moves":
            sheet_per = per * fight_scale(read["moves"][1], masks)
        work, marked, placements = place(keyed, masks, sheet_per, 4, 2, marks)
        clean = off_backdrop(keyed)
        drawn.append((8 * len(strips), clean, marks, masks, placements, [g and g[0] for g in grips], offs))
        painted.append(carry(clean, masks, placements))
        strips.append(work)
        marks_all.append(marked)
        for f in range(8):
            if grips[f] is None:
                grips_out.append(None)
            else:
                point, deg = grips[f]
                grips_out.append(list(to_frame(point, placements[f])) + [int(round(deg)) % 360])
            if offs[f] is None:
                offhand.append(None)
            else:
                offhand.append(list(to_frame(offs[f], placements[f])) + [1 if f in gt.OFFHAND_FRONT[sheet] else 0])
        if sheet == "moves":
            # ChatGPT sometimes moves the badge to the gesturing arm on the talk frame. A shield there would
            # jump arms, so it stays where it is when standing.
            talk = offhand[-8 + MOVES.index("talk")]
            walking = [o[0] for o in offhand[-8:-2] if o is not None]
            if talk is not None and walking and abs(talk[0] - float(np.median(walking))) > TALK_JUMP:
                offhand[-8 + MOVES.index("talk")] = list(offhand[-8]) if offhand[-8] is not None else None
    return (list(read), np.concatenate(strips, axis=1), np.concatenate(marks_all, axis=1),
            sk.unpremultiply(np.concatenate(painted, axis=1)), drawn, grips_out, offhand)


def cut_look(ident, paths):
    """An armour look's 24-frame strip (paint_look), its marks picture, and its people.json entry: the
    hero's heads, skin and eyes, and each frame's grip and off-hand point."""
    sets, work, marked, sheet, drawn, grips_out, offhand = paint_look(paths)
    # The hard-edged copy the heads, skin and eyes are measured on.
    strip = pixelate(work, COLOURS, SKIN + [IRIS], marked, wins=(len(SKIN),))
    frames = strip.shape[1] // FRAME[0]
    first = frame_heads(strip, frames)
    plain = strip.copy()
    snapped = snap_skin(plain, first, grips_out, offhand)
    # Snapped, the exact tones are the skin, and tan fur or leather by the head no longer counts.
    heads = frame_heads(snapped, frames, exact_only=snapped is not plain)
    # Cut again with the faces shrunk smoothly; the heads stay the plain cut's (the hair sits by them).
    strip = pixelate(work, COLOURS, SKIN + [IRIS], marked, wins=(len(SKIN),), soft=face_area(strip, heads))
    strip = snap_skin(strip, first, grips_out, offhand, learn_from=plain)
    strip = clean_iris(strip, heads, None)
    # At two texels to an art pixel the painted eyes survive the cut, and they read better than redrawn ones.
    if DENSITY == 1:
        strip = small_eyes(strip, heads)
    strip = face_tones(strip, heads)
    info = {"frames": frames, "sheets": sets, "height": STANDARD, "heads": heads,
            "skin": ["%02x%02x%02x" % s for s in SKIN], "eyes": ["%02x%02x%02x" % IRIS],
            "grips": grips_out, "offhand": offhand}
    skin, iris = soft_marks(sheet, strip, heads, drawn)
    return even_skin(sheet, strip, skin), marks_picture(skin, iris), info


# --------------------------------------------------------------------------- #
# The heroes' hair: the template, and the hair cut from it
# --------------------------------------------------------------------------- #

def write_template(base, hero, paths, placements, heads):
    """hero-hair/templates/hero-head-<base>.<sheet>.png from a cut hero's own pictures: each figure
    flat grey, its bald head flat peach, on magenta, where the picture has them; and a .json beside it
    with the placement of each frame and the head boxes, for cutting the hair painted on it."""
    folder = os.path.join(SOURCES, "hero-hair", "templates")
    os.makedirs(folder, exist_ok=True)
    written = []
    for sheet, path in paths.items():
        if sheet not in placements:
            continue
        picture, keyed, masks = read_sheet(path, 4, 2)
        alpha = keyed[..., 3] > 0
        skin = skin_marks(picture[..., :3], alpha) >= 0
        out = np.zeros(picture.shape, np.uint8)
        out[..., :3] = T_KEY
        out[..., 3] = 255
        for fm in masks:
            out[fm, :3] = T_BODY
            hb = head_box(skin & fm)
            if hb is None:
                continue
            hx0, hy0, hx1, hy1 = hb
            head = np.zeros(alpha.shape, bool)
            head[hy0:hy1, hx0:hx1] = ndi.binary_fill_holes((skin & fm)[hy0:hy1, hx0:hx1])
            # Only the head's own patch: the eyes and brows inside it go peach too.
            labels, n = ndi.label(head)
            if n:
                sizes = ndi.sum(np.ones(head.shape), labels, np.arange(1, n + 1))
                head = labels == int(np.argmax(sizes)) + 1
            out[head, :3] = T_HEAD
        name = "hero-head-%s.%s.png" % (base, sheet)
        sk.write_png(os.path.join(folder, name), out)
        written.append(os.path.join(folder, name))
    with open(os.path.join(folder, "hero-head-%s.json" % base), "w", encoding="utf-8", newline="\n") as f:
        json.dump({"hero": hero, "frame": list(FRAME), "feet": list(FEET), "placements": placements, "heads": heads},
                  f, indent=1)
        f.write("\n")
    written.append(os.path.join(folder, "hero-head-%s.json" % base))
    return written


def refresh_template(meta, hero, heads):
    """Keeps a hair template's head boxes and frame in step when its own hero is cut again (the hair and
    helmets are placed by them)."""
    with open(meta, encoding="utf-8") as f:
        data = json.load(f)
    if data.get("hero") != hero:
        return
    data.update({"frame": list(FRAME), "feet": list(FEET), "heads": heads})
    with open(meta, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=1)
        f.write("\n")


def hair_mask(rgb, template):
    """Where the hair is in a hair picture: in each cell, everything joined to the painted face that
    isn't skin or background. Above the chin that's all hair; below it, only what differs from the
    template or sticks out of it (long hair over the back). ChatGPT repaints the whole figure and its
    greys come out close to the body's, so a plain difference from the template misses most of it."""
    magenta = np.sqrt(((rgb - np.array(T_KEY)) ** 2).sum(axis=2)) < 90
    outside = np.sqrt(((template - np.array(T_KEY)) ** 2).sum(axis=2)) < 30
    differs = np.abs(rgb - template).sum(axis=2) > 45
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    skin = (r > 140) & (r - b > 45) & (g > b)
    # The body is one flat grey (the template's, as ChatGPT repainted it): its commonest colour.
    colours, counts = np.unique(rgb[~magenta].reshape(-1, 3), axis=0, return_counts=True)
    body = np.abs(rgb - colours[counts.argmax()]).sum(axis=2) < 30
    h, w = magenta.shape
    hair = np.zeros((h, w), bool)
    for row in range(2):
        for col in range(4):
            y0, y1, x0, x1 = row * h // 2, (row + 1) * h // 2, col * w // 4, (col + 1) * w // 4
            cell_skin = skin[y0:y1, x0:x1]
            labels, n = ndi.label(cell_skin, structure=np.ones((3, 3), bool))
            if n == 0:
                continue
            sizes = ndi.sum(np.ones(cell_skin.shape), labels, np.arange(1, n + 1))
            tops = [np.nonzero((labels == i + 1).any(axis=1))[0].min() for i in range(n)]
            # The face: the highest of the big skin patches (a hand can be big too, but it's lower).
            big = [i for i in range(n) if sizes[i] >= max(150, sizes.max() * 0.3)]
            if not big:
                continue
            face = labels == min(big, key=lambda i: tops[i]) + 1
            fy = np.nonzero(face.any(axis=1))[0]
            chin = fy.max()
            band = np.zeros(cell_skin.shape, bool)
            band[:chin + 1] = True
            cand = ~magenta[y0:y1, x0:x1] & ~cell_skin & ~body[y0:y1, x0:x1] & (band | outside[y0:y1, x0:x1] | differs[y0:y1, x0:x1])
            cand = ndi.binary_opening(cand, structure=np.ones((2, 2), bool))
            near = ndi.binary_dilation(face, structure=np.ones((3, 3), bool), iterations=4)
            parts, m = ndi.label(cand, structure=np.ones((3, 3), bool))
            if m == 0:
                continue
            keep = np.unique(parts[near & (parts > 0)])
            hair[y0:y1, x0:x1] = np.isin(parts, keep[keep > 0])
    return hair


def cut_hair(style, base, paths):
    """A hairstyle's strip of frames placed as the template's hero's, or None. Greys only, each pixel as
    light as it was painted, with soft edges: the game tints a grey by its lightness."""
    folder = os.path.join(SOURCES, "hero-hair", "templates")
    meta_path = os.path.join(folder, "hero-head-%s.json" % base)
    if not os.path.isfile(meta_path):
        raise Problem("hero-hair/%s-%s: there's no template for %s yet (cut a %s hero first)." % (style, base, base, base))
    with open(meta_path, encoding="utf-8") as f:
        meta = json.load(f)
    fw, fh = FRAME[0] * WORK, FRAME[1] * WORK
    strips = []
    for sheet in ("moves", "fight"):
        if sheet not in meta["placements"]:
            continue
        template_path = os.path.join(folder, "hero-head-%s.%s.png" % (base, sheet))
        n = len(meta["placements"][sheet])
        strip = np.zeros((fh, fw * n, 4), np.float64)
        if sheet in paths:
            picture = sk.read_png(paths[sheet])
            if picture.shape[:2] != (1024, 1536):
                raise Problem("%s isn't 1536x1024." % sk.shown(paths[sheet]))
            template = sk.read_png(template_path)[..., :3].astype(int)
            rgb = picture[..., :3].astype(int)
            hair = hair_mask(rgb, template)
            light = rgb.mean(axis=2)
            h, w = hair.shape
            for f, (bx0, by0, per, left, top) in enumerate(meta["placements"][sheet]):
                cx0, cy0 = int((f % 4) * w / 4), int((f // 4) * h / 2)
                cell = np.zeros(hair.shape, bool)
                cell[cy0:cy0 + h // 2, cx0:cx0 + w // 4] = True
                mine = hair & cell
                if not mine.any():
                    continue
                hx0, hy0, hx1, hy1 = box(mine)
                one = np.zeros((hy1 - hy0, hx1 - hx0, 4), np.float64)
                sub = mine[hy0:hy1, hx0:hx1]
                one[sub, :3] = light[hy0:hy1, hx0:hx1][sub][:, None]
                one[sub, 3] = 255
                sw, sh = max(1, int(round((hx1 - hx0) / per))), max(1, int(round((hy1 - hy0) / per)))
                small = sk.resize(sk.premultiply(one), sw, sh)
                x = int(round(left + (hx0 - bx0) / per))
                y = int(round(top + (hy0 - by0) / per))
                sk.over(strip[:, f * fw:(f + 1) * fw], small, x, y)
        strips.append(sk.unpremultiply(strip))
    if not strips:
        return None
    out = np.concatenate(strips, axis=1)
    frames = out.shape[1] // FRAME[0]
    return out, {"frames": frames, "hero": meta["hero"], "heads": meta["heads"]}


def helmet_mask(rgb, template, heads):
    """Where the helmet is in a helmet picture: in each cell, what differs from the template or sticks
    out of it, isn't skin, and is joined to that cell's head (heads: x0, y0, x1, y1 in the picture).
    Unlike hair_mask it keeps greys near the template's body grey (steel). The head comes from the
    template's head boxes, not the painted face: a helmet can hide the face, and the male template's
    peach patch isn't on the head."""
    magenta = np.sqrt(((rgb - np.array(T_KEY)) ** 2).sum(axis=2)) < 90
    outside = np.sqrt(((template - np.array(T_KEY)) ** 2).sum(axis=2)) < 30
    differs = np.abs(rgb - template).sum(axis=2) > 45
    # Only the two light tones count as skin here. A brown leather cap touching the face is near the
    # deep tones and joins the face's patch, so it was thrown away as skin (helm-cap-female).
    marks = skin_marks(rgb, ~magenta)
    skin = (marks == 0) | (marks == 1) | (np.sqrt(((rgb - np.array(T_HEAD)) ** 2).sum(axis=2)) < 40)
    h, w = magenta.shape
    helm = np.zeros((h, w), bool)
    for f, (hx0, hy0, hx1, hy1) in enumerate(heads):
        y0, y1, x0, x1 = (f // 4) * h // 2, (f // 4 + 1) * h // 2, (f % 4) * w // 4, (f % 4 + 1) * w // 4
        head = np.zeros((y1 - y0, x1 - x0), bool)
        head[max(0, hy0 - y0):max(0, hy1 - y0), max(0, hx0 - x0):max(0, hx1 - x0)] = True
        cand = ~magenta[y0:y1, x0:x1] & ~skin[y0:y1, x0:x1] & (differs[y0:y1, x0:x1] | outside[y0:y1, x0:x1])
        cand = ndi.binary_opening(cand, structure=np.ones((2, 2), bool))
        parts, m = ndi.label(cand, structure=np.ones((3, 3), bool))
        if m == 0:
            continue
        keep = np.unique(parts[head & (parts > 0)])
        helm[y0:y1, x0:x1] = np.isin(parts, keep[keep > 0])
    return helm


def cut_helmet(ident, paths):
    """A helmet's strip of frames in full colour, placed as the template's hero's like the hair."""
    kind, _, base = ident[len("helm-"):].rpartition("-")
    folder = os.path.join(SOURCES, "hero-hair", "templates")
    meta_path = os.path.join(folder, "hero-head-%s.json" % base)
    if not os.path.isfile(meta_path):
        raise Problem("helmets/%s: there's no template for %s yet (cut a %s hero first)." % (ident, base, base))
    with open(meta_path, encoding="utf-8") as f:
        meta = json.load(f)
    fw, fh = FRAME[0] * WORK, FRAME[1] * WORK
    strips = []
    first = 0
    for sheet in ("moves", "fight"):
        if sheet not in meta["placements"]:
            continue
        n = len(meta["placements"][sheet])
        strip = np.zeros((fh, fw * n, 4), np.float64)
        # The template's head boxes, from frame texels back to the picture.
        heads = []
        for (bx0, by0, per, left, top), (x, y, hw, hh) in zip(meta["placements"][sheet], meta["heads"][first:first + n]):
            sx, sy = bx0 + (x * WORK - left) * per, by0 + (y * WORK - top) * per
            heads.append((int(sx), int(sy), int(math.ceil(sx + hw * WORK * per)), int(math.ceil(sy + hh * WORK * per))))
        first += n
        if sheet in paths:
            picture = sk.read_png(paths[sheet])
            if picture.shape[:2] != (1024, 1536):
                raise Problem("%s isn't 1536x1024." % sk.shown(paths[sheet]))
            template = sk.read_png(os.path.join(folder, "hero-head-%s.%s.png" % (base, sheet)))[..., :3].astype(int)
            helm = helmet_mask(picture[..., :3].astype(int), template, heads)
            h, w = helm.shape
            for f, (bx0, by0, per, left, top) in enumerate(meta["placements"][sheet]):
                cx0, cy0 = int((f % 4) * w / 4), int((f // 4) * h / 2)
                cell = np.zeros(helm.shape, bool)
                cell[cy0:cy0 + h // 2, cx0:cx0 + w // 4] = True
                mine = helm & cell
                if not mine.any():
                    continue
                hx0, hy0, hx1, hy1 = box(mine)
                one = picture[hy0:hy1, hx0:hx1].astype(np.float64).copy()
                one[..., 3] = 255
                one[~mine[hy0:hy1, hx0:hx1]] = 0
                sw, sh = max(1, int(round((hx1 - hx0) / per))), max(1, int(round((hy1 - hy0) / per)))
                small = sk.resize(sk.premultiply(one), sw, sh)
                x = int(round(left + (hx0 - bx0) / per))
                y = int(round(top + (hy0 - by0) / per))
                sk.over(strip[:, f * fw:(f + 1) * fw], small, x, y)
        strips.append(sk.unpremultiply(strip))
    if not strips:
        return None
    out = np.concatenate(strips, axis=1)
    frames = out.shape[1] // FRAME[0]
    return out, {"frames": frames, "hero": meta["hero"], "heads": meta["heads"], "covers_hair": gt.HELMS[kind]}


# --------------------------------------------------------------------------- #
# Finding the pictures, and registering what's cut
# --------------------------------------------------------------------------- #

def known_gear(kind, ident):
    """Whether a look or helmet picture is named for one gear_table.py lists (look-<look>-<base>,
    helm-<kind>-<base>); anything else is."""
    prefix, names = {"looks": ("look-", gt.LOOKS), "helmets": ("helm-", gt.HELMS)}.get(kind, (None, None))
    if prefix is None:
        return True
    name, _, base = ident[len(prefix):].rpartition("-")
    return ident.startswith(prefix) and name in names and base in gt.BASES


def found(sources):
    """{(kind, id): {sheet: path}} for every picture there is."""
    out = {}
    for kind, sheets in (("characters", ("moves", "fight")), ("heroes", ("moves", "fight")), ("npcs", ("stand", "moves")),
                         ("hero-hair", ("moves", "fight")), ("looks", gt.LOOK_SHEETS), ("helmets", ("moves", "fight"))):
        for path in sorted(glob.glob(os.path.join(sources, kind, "*.png"))):
            name = os.path.basename(path)[:-4]
            ident, _, sheet = name.rpartition(".")
            if sheet not in sheets or not ident:
                print("  %s isn't named as the brief says (<id>.%s.png); left out" % (sk.shown(path), "|".join(sheets)))
                continue
            if not known_gear(kind, ident):
                print("  %s isn't named for a look or helmet in gear_table.py; left out" % sk.shown(path))
                continue
            out.setdefault((kind, ident), {})[sheet] = path
    # Weapon pictures are numbered, in gear_table.WEAPON_PICTURES order.
    numbered = ["weapons-%d" % (n + 1) for n in range(len(gt.WEAPON_PICTURES))]
    for path in sorted(glob.glob(os.path.join(sources, "weapons", "*.png"))):
        name = os.path.basename(path)[:-4]
        if name not in numbered:
            print("  %s isn't named as the brief says (weapons-<n>.png); left out" % sk.shown(path))
            continue
        out[("weapons", name)] = {"picture": path}
    return out


M_BEGIN = "#------------ People v2: written by tools/pixel/cut_character.py ------------#"
M_END = "#---------------------------- end People v2 ----------------------------#"
A_BEGIN = "<!-- people v2: written by tools/pixel/cut_character.py; don't edit between these two lines -->"
A_END = "<!-- end people v2 -->"


def register(out):
    """Content.mgcb's and ASSETS.md's sections for everything in Content/People/v2 and its sources."""
    pngs = sorted(os.path.basename(p) for p in glob.glob(os.path.join(out, "*.png")))
    manifest = os.path.join(out, MANIFEST)
    lines = []
    if pngs:
        lines = [M_BEGIN, ""]
        for name in pngs:
            lines += [l.format("People/v2/" + name) for l in sk.TEXTURE_BLOCK] + [""]
        if os.path.isfile(manifest):
            lines += ["#begin People/v2/" + MANIFEST, "/copy:People/v2/" + MANIFEST, ""]
        lines.append(M_END)
    rewrite(MGCB, M_BEGIN, M_END, lines, None)

    sources = sorted(p for p in glob.glob(os.path.join(SOURCES, "**", "*.*"), recursive=True) if os.path.isfile(p))
    a = []
    if pngs or sources:
        a = [A_BEGIN, "## Character sprites (the new art direction)", "",
             "Each character's own sprite, painted whole by ChatGPT in the style of their dialogue portrait "
             "(docs/characters-for-ChatGPT.md), %s, made in ChatGPT with built-in image generation; cut by "
             "tools/pixel/cut_character.py (keyed off magenta, scaled by the standing figure to the character's "
             "height, stood on the feet line, shrunk to two texels to an art pixel in full colour with soft "
             "edges). Released for Legend Quest by its owner." % sk.SUPPLIED, ""]
        for name in pngs:
            if name.endswith(MARKS + ".png"):
                a.append("Content/People/v2/%s - where the skin (red) and the iris (blue) are on %s, for recolouring; "
                         "written with it by tools/pixel/cut_character.py." % (name, name.replace(MARKS, "")))
                continue
            a.append("Content/People/v2/%s - built by tools/pixel/cut_character.py or tools/pixel/cut_portrait_parts.py "
                     "from the pictures in tools/source/pixel/sprites-v2 named for it." % name)
        if os.path.isfile(manifest):
            a.append("Content/People/v2/%s - which sheets there are, their frames, heads and recolourable colours; "
                     "written by tools/pixel/cut_character.py." % MANIFEST)
        for path in sources:
            a.append("%s - %s, made in ChatGPT with built-in image generation (or written by "
                     "tools/pixel/cut_character.py, for the hair templates and the portrait armour offsets). Cut into "
                     "Content/People/v2."
                     % (sk.relative(path), sk.SUPPLIED))
        a.append(A_END)
    rewrite(ASSETS, A_BEGIN, A_END, a, None)


def load_manifest(out):
    path = os.path.join(out, MANIFEST)
    if os.path.isfile(path):
        with open(path, encoding="utf-8") as f:
            return json.load(f)
    return {}


def bring_in(folder):
    """Copies the pictures under a bundle's sprites-v2 folder into the repo's; returns how many changed."""
    folder = os.path.abspath(folder)
    for candidate in (os.path.join(folder, "output", "tools", "source", "pixel", "sprites-v2"),
                      os.path.join(folder, "tools", "source", "pixel", "sprites-v2"),
                      os.path.join(folder, "sprites-v2"), folder):
        if os.path.isdir(candidate):
            break
    else:
        raise SystemExit("cut_character: there's no folder at " + folder)
    if os.path.normcase(candidate) == os.path.normcase(os.path.abspath(SOURCES)):
        return 0
    copied = 0
    for path in sorted(glob.glob(os.path.join(candidate, "**", "*.png"), recursive=True)):
        rel = os.path.relpath(path, candidate)
        if rel.replace("\\", "/").startswith("hero-hair/templates/"):
            continue
        to = os.path.join(SOURCES, rel)
        with open(path, "rb") as f:
            data = f.read()
        if os.path.isfile(to):
            with open(to, "rb") as f:
                if f.read() == data:
                    continue
        os.makedirs(os.path.dirname(to), exist_ok=True)
        with open(to, "wb") as f:
            f.write(data)
        print("brought in " + sk.shown(to))
        copied += 1
    print("cut_character: %d new or changed picture%s from %s" % (copied, "" if copied == 1 else "s", candidate))
    return copied


def main(argv=None):
    ap = argparse.ArgumentParser(description="Cut ChatGPT's character sprites into the game's people sheets.")
    ap.add_argument("only", nargs="*", help="ids to cut (default: every one with pictures)")
    ap.add_argument("--sources", default=SOURCES)
    ap.add_argument("--out", default=OUT)
    ap.add_argument("--no-portraits", action="store_true", help="leave the portrait parts alone")
    ap.add_argument("--from", dest="bundle", help="copy the pictures from ChatGPT's bundle (its output folder) in first")
    args = ap.parse_args(argv)
    if args.bundle:
        bring_in(args.bundle)
    into_content = os.path.normcase(os.path.abspath(args.out)) == os.path.normcase(os.path.abspath(OUT))
    table = heights()
    pictures = found(args.sources)
    manifest = load_manifest(args.out)
    manifest.update({"frame": list(FRAME), "feet": list(FEET), "density": DENSITY})
    sheets = manifest.setdefault("sheets", {})
    hair = manifest.setdefault("hair", {})
    gear = {name: manifest.setdefault(name, {}) for name in GEAR_SECTIONS}
    os.makedirs(args.out, exist_ok=True)
    failed = []

    # Figures first (the hair and helmets need their hero's template), then the hair and helmets.
    order = sorted(pictures, key=lambda k: (k[0] in ("hero-hair", "helmets"), k))
    templated = set()
    for (kind, ident), paths in [(k, v) for k, v in ((k, pictures[k]) for k in order)]:
        if args.only and ident not in args.only:
            continue
        try:
            if kind == "hero-hair":
                style, _, base = ident.rpartition("-")
                result = cut_hair(style, base, paths)
                if result is None:
                    continue
                strip, info = result
                sk.write_png(os.path.join(args.out, "hair-%s.png" % ident), strip)
                hair[ident] = info
                print("%-28s hair, %d frames" % (ident, info["frames"]))
                continue
            if kind == "helmets":
                result = cut_helmet(ident, paths)
                if result is None:
                    continue
                strip, info = result
                sk.write_png(os.path.join(args.out, ident + ".png"), strip)
                gear["helms"][ident[len("helm-"):]] = info
                print("%-28s helmet, %d frames" % (ident, info["frames"]))
                continue
            if kind == "looks":
                strip, marks, info = cut_look(ident, paths)
                sk.write_png(os.path.join(args.out, ident + ".png"), strip)
                sk.write_png(os.path.join(args.out, ident + MARKS + ".png"), marks)
                gear["looks"][ident[len("look-"):]] = info
                print("%-28s look, %d frames (%s), grips %d/%d, off hand %d/%d"
                      % (ident, info["frames"], ", ".join(info["sheets"]), sum(g is not None for g in info["grips"]),
                         info["frames"], sum(o is not None for o in info["offhand"]), info["frames"]))
                continue
            if kind == "weapons":
                import cut_weapon
                results, problems = cut_weapon.cut_picture(paths["picture"], int(ident.split("-")[1]))
                for what, shape, strip, info in results:
                    sk.write_png(os.path.join(args.out, "%s-%s.png" % (what, shape)), strip)
                    gear[what + "s"][shape] = info
                    print("%-28s %s, %dx%d" % (shape, what, info["cell"][0], info["cell"][1]))
                if problems:
                    raise Problem("; ".join(problems))
                continue
            strip, frames, info, placements, marks = cut_figure(ident, paths, kind, table)
            sk.write_png(os.path.join(args.out, ident + ".png"), strip)
            if marks is not None:
                sk.write_png(os.path.join(args.out, ident + MARKS + ".png"), marks)
            info["kind"] = kind[:-1] if kind != "npcs" else "npc"
            sheets[ident] = info
            print("%-28s %2d frames, %d texels tall" % (ident, frames, info["height"]))
            if kind == "heroes":
                base = ident.rsplit("-", 1)[-1]
                meta = os.path.join(SOURCES, "hero-hair", "templates", "hero-head-%s.json" % base)
                if base not in templated and not os.path.isfile(meta) and into_content:
                    write_template(base, ident, paths, placements, info["heads"])
                    templated.add(base)
                    print("  wrote the %s hair template from %s" % (base, ident))
                elif into_content and os.path.isfile(meta):
                    refresh_template(meta, ident, info["heads"])
        except (Problem, sk.SourceError) as e:
            print("  " + str(e))
            failed.append(ident)

    portraits_failed = []
    if not args.no_portraits:
        import cut_portrait_parts
        portraits_failed = cut_portrait_parts.run(os.path.join(args.sources, "portrait-parts"), args.out, manifest)
        # New people's dialogue portraits go where the cast's are, converted the same way.
        grids = sorted(os.path.basename(p)[:-4] for p in glob.glob(os.path.join(args.sources, "portraits", "*.png")))
        grids = [g for g in grids if not args.only or g in args.only]
        if grids and into_content:
            import portrait_kit
            portrait_kit.build(set(grids))

    manifest["sheets"] = dict(sorted(sheets.items()))
    manifest["hair"] = dict(sorted(hair.items()))
    for name, section in gear.items():
        if section:
            manifest[name] = dict(sorted(section.items()))
        else:
            manifest.pop(name, None)
    empty = (not manifest["sheets"] and not manifest["hair"] and not manifest.get("portraits", {}).get("faces")
             and not any(gear.values()))
    path = os.path.join(args.out, MANIFEST)
    if empty:
        if os.path.isfile(path):
            os.remove(path)
    else:
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            json.dump(manifest, f, indent=1)
            f.write("\n")
    if into_content:
        register(args.out)
    if failed or portraits_failed:
        sys.exit("cut_character: failed: " + ", ".join(failed + portraits_failed))


if __name__ == "__main__":
    main()
