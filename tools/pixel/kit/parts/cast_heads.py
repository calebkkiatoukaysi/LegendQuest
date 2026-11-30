"""
The named cast's own faces and hairstyles (Valencia, Sera, Mira, Corra, Leon, Kael, Brannock), after
ChatGPT's painted sprites of them, as kit pieces on the kit's skull.

The painted ones are drawn nearly full-face with hair hanging both sides of it, on a head far
bigger against its hair than the kit's; laid straight on the kit's three-quarter skull the far
side's hair covers the eyes. So each is fitted, not copied:

- A **face** is a row of the kit's own choices (faces.draw_face) picked to match the painting,
  plus the character's own marks (Valencia's fangs, Mira's woad mark, Brannock's red nose).
- A **hairstyle** takes its outline and its lights and darks from the painting, converted to the
  kit's grid (convert.py, kept in cast_grids.py). `fit` then makes it sit on the kit skull: it is
  cut back to the style's hairline (nothing over the brows, the eyes or the cheek, nothing hanging
  in front of the face or the chest), the skull behind the hairline is covered whole so no scalp
  shows, holes are filled, and the tones are settled into clean clusters. What hangs (a braid, a
  long fall) is drawn the kit's way, down the back.

Every style is in the hair's ramp by role, so it dyes like any other, and is worn by both bases
(`hair-cast-x` and `hair-cast-x-f`), at all four head sizes (head.shrink).
"""

from .. import canvas, cast_grids
from ..canvas import PX, PY, box
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from . import faces, hair

np = canvas.np

# --- the faces ---------------------------------------------------------------------------------

FACES = {
    # Sharp, arched brows over wide eyes, a small mouth and two small fangs.
    "face-cast-valencia": dict(eyes="open", brow=(2, -1, False), nose="snub", mouth="small", lips=True, lashes=True),
    # Level, full brows, a straight nose and a level mouth.
    "face-cast-sera": dict(eyes="open", brow=(2, 0, False), nose="straight", mouth="line", lips=True, lashes=True),
    # Big eyes, soft brows, freckles, and a woad mark on the cheek.
    "face-cast-mira": dict(eyes="big", brow=(1, 1, False), nose="snub", mouth="small", lips=True, marks=("freckles",)),
    # Weathered: heavy low brows, narrow eyes, lined.
    "face-cast-corra": dict(eyes="narrow", brow=(2, 0, True), nose="straight", mouth="set", marks=("lines", "hollow")),
    # Old and tired: heavy brows, hooded eyes, a long nose, lined.
    "face-cast-leon": dict(eyes="lidded", brow=(3, 0, False), nose="long", mouth="thin", marks=("lines", "hollow")),
    # Lean and wary: stern brows, narrow eyes, a flat mouth.
    "face-cast-kael": dict(eyes="narrow", brow=(2, -1, False), nose="straight", mouth="line"),
    # Broad and ruddy: heavy brows, a big red nose, a wide mouth.
    "face-cast-brannock": dict(eyes="open", brow=(3, 0, False), nose="big", mouth="wide", marks=("laugh",)),
}


@part(*FACES, slot="face", pack="face")
def face(p, head):
    L = p["head"]
    faces.draw_face(L, head, FACES[p.id])
    m = head.m
    my, x0, x1 = m["mouth"]
    nx, ny = m["nose"]
    if p.id == "face-cast-valencia":
        # Two small fangs under the lip.
        L.dot(x1 - 1, my + 1, "eye-white", LIGHT, keep=False)
        L.dot(x1 + 1, my + 1, "eye-white", LIGHT, keep=False)
    elif p.id == "face-cast-mira":
        # The woad mark on the cheek, under the far eye.
        p.colour("woad", "#2f62b0")
        L.dot(m["far"] + 1, m["eye"] + 3, "woad", BASE, keep=False)
        L.dot(m["far"], m["eye"] + 3, "woad", SHADOW, keep=False)
    elif p.id == "face-cast-brannock":
        # A drinker's nose and ruddy cheeks.
        L.dot(nx, ny, "blush", BASE, keep=False)
        L.dot(nx + 1, ny, "blush", LIGHT, keep=False)
        L.dot(nx, ny + 1, "blush", SHADOW, keep=False)
        L.dot(m["near"] + 1, m["eye"] + 3, "blush", BASE, keep=False)


# --- the hairstyles ----------------------------------------------------------------------------

#: The furthest right hair may come on a row below the hairline rows: before the ear (covering it) or behind it.
BEFORE_EAR, BEHIND_EAR = -3, -5


def fit(L, head, name, front, side=BEFORE_EAR, to=0, drop=-6, crown=7, nape=-4, grown=0, legend=None):
    """
    A converted hairstyle fitted to the kit skull, laid on the layer. `front` is the hairline, as
    in hair.cap: for each row, the last pixel the hair covers. Below those rows the hair comes no
    further forward than `side` down to the row `to` (the length of the lock by the ear), and no
    further than `drop` below that (what hangs down the back). `crown` is the furthest right the
    hair above the skull may stand. `grown` lets the outline out by so many pixels at the back.
    Returns the hair's mask.
    """
    left, top, rows = cast_grids.HAIR[name]
    legend = legend or {}
    tone = np.zeros((canvas.HEIGHT, canvas.WIDTH), np.int8)
    other = {}
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch == ".":
                continue
            r, c = canvas.OY + top + j, canvas.OX + left + i
            if ch.isdigit():
                tone[r, c] = int(ch)
            else:
                tone[r, c] = 3
                other[(r, c)] = ch
    drawn = tone > 0

    # Where hair may be: behind the hairline on the skull's rows, behind `side` by the cheek, behind `drop` under the chin.
    y = np.floor(PY).astype(int)
    x = np.floor(PX).astype(int)
    limit = np.full(y.shape, crown, int)
    hairline = min(front)
    for row in range(hairline, to + 1):
        limit[y == row] = front[row] if row in front else side
    limit[y > to] = drop
    allowed = x <= limit

    # The skull behind the hairline is covered whole, whatever the painting left open.
    scalp = hair.cap(head, front, nape=nape, puff=0, top=0, ear=side < BEFORE_EAR) & head.mask()
    mask = (drawn & allowed) | scalp
    mask = _fill_holes(mask)
    mask = _largest(mask)

    # Tones: the painting's where it has them, the nearest painted pixel's where the scalp was filled in.
    tone = _spread(tone, mask)
    tone = _settle(tone, mask)
    hair_id = L.part.material("hair")
    L.mat[mask] = hair_id
    L.tone[mask] = np.clip(tone[mask], SHADOW, SHINE)
    # The painting's darkest (its outline's neighbours) stay dark only on the under edges.
    under = canvas.edge(mask, "bottom") & mask
    L.tone[under & (tone <= SHADOW)] = SHADOW
    for (r, c), ch in other.items():
        if mask[r, c] and ch in legend:
            material, t = legend[ch]
            L.mat[r, c] = L.part.material(material)
            L.tone[r, c] = t
    return mask


def _fill_holes(mask):
    """A mask with whatever it wholly surrounds filled in."""
    outside = np.zeros(mask.shape, bool)
    outside[0, :] = outside[-1, :] = outside[:, 0] = outside[:, -1] = True
    outside &= ~mask
    while True:
        grown = outside | ((canvas.shift(outside, 1, 0) | canvas.shift(outside, -1, 0) | canvas.shift(outside, 0, 1) | canvas.shift(outside, 0, -1)) & ~mask)
        if (grown == outside).all():
            return ~outside
        outside = grown


def _largest(mask):
    """Only what's joined to the biggest piece of a mask (corner to corner doesn't join)."""
    best, left = None, mask.copy()
    while left.any():
        r, c = np.argwhere(left)[0]
        blob = np.zeros(mask.shape, bool)
        blob[r, c] = True
        while True:
            grown = blob | ((canvas.shift(blob, 1, 0) | canvas.shift(blob, -1, 0) | canvas.shift(blob, 0, 1) | canvas.shift(blob, 0, -1)) & left)
            if (grown == blob).all():
                break
            blob = grown
        left &= ~blob
        if best is None or blob.sum() > best.sum():
            best = blob
    return best if best is not None else mask


def _spread(tone, mask):
    """Tones carried out to the pixels of a mask that have none, from the nearest that do."""
    tone = np.where(mask, tone, 0).astype(np.int8)
    for _ in range(24):
        empty = mask & (tone == 0)
        if not empty.any():
            break
        for dx, dy in ((0, 1), (1, 0), (-1, 0), (0, -1)):
            near = canvas.shift(tone, dx, dy)
            take = empty & (near > 0) & (tone == 0)
            tone[take] = near[take]
    tone[mask & (tone == 0)] = BASE
    return tone


def _settle(tone, mask, rounds=2):
    """Clean clusters: each pixel takes the tone most common among itself and its eight neighbours (itself counted twice)."""
    for _ in range(rounds):
        counts = np.zeros((8,) + tone.shape, np.int16)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                near = canvas.shift(tone, dx, dy)
                near_mask = canvas.shift(mask, dx, dy)
                for k in range(1, 6):
                    counts[k] += (near == k) & near_mask
        for k in range(1, 6):
            counts[k] += (tone == k) & mask
        best = counts.argmax(axis=0).astype(np.int8)
        tone = np.where(mask, best, 0).astype(np.int8)
    return tone


def _pair(name):
    return "hair-cast-" + name, "hair-cast-" + name + "-f"


@part(*_pair("kael"), slot="helm", pack="hair")
def kael(p, head):
    """ROGUE'S FRINGE: dark, tousled, standing in tufts, a fringe falling between the brows and a lock before the ear."""
    L = p["head"]
    fit(L, head, "kael", {-12: 6, -11: 6, -10: 4, -9: 0, -8: -3, -7: -3}, side=BEFORE_EAR, to=-3, drop=-5)
    # The fringe's points over the brow.
    L.dots([(2, -9), (5, -10)], "hair", SHADOW, keep=False)
    hair.finish(L)


@part(*_pair("brannock"), slot="helm", pack="hair")
def brannock(p, head):
    """THICK CROPPED CURLS: a round mop of tight curls."""
    L = p["head"]
    mask = fit(L, head, "brannock", {-12: 6, -11: 6, -10: 3, -9: -1, -8: -3, -7: -3}, side=BEFORE_EAR, to=-4, drop=-5)
    hair.finish(L)


@part(*_pair("leon"), slot="helm", pack="hair")
def leon(p, head):
    """SWEPT-BACK WAVES: off a high forehead and back in thick waves to the collar."""
    L = p["head"]
    fit(L, head, "leon", {-12: 5, -11: 2, -10: -1, -9: -2, -8: -3, -7: -3}, side=BEFORE_EAR, to=-3, drop=-5)
    hair.finish(L)


@part(*_pair("mira"), slot="helm", pack="hair")
def mira(p, head):
    """TOUSLED HIGH BUN: a wild mass of curls gathered up, locks loose round the face and down to the shoulder."""
    L = p["head"]
    fit(L, head, "mira", {-12: 6, -11: 5, -10: 3, -9: -1, -8: -2, -7: -3}, side=BEFORE_EAR, to=1, drop=-5)
    hair.finish(L)


@part(*_pair("corra"), slot="helm", pack="hair")
def corra(p, head):
    """SILVER-STREAKED BUN: thick hair pulled up and back, a silver streak from each temple."""
    L = p["head"]
    p.colour("streak", "#cfccd4", "hair")
    fit(L, head, "corra", {-12: 5, -11: 4, -10: 1, -9: -2, -8: -3, -7: -3}, side=BEFORE_EAR, to=0, drop=-5,
        legend={"w": ("streak", BASE), "W": ("streak", SHADOW)})
    hair.finish(L)
    # The streak from the temple back over the ear.
    for x, y, t in ((0, -11, LIGHT), (-1, -11, BASE), (-2, -10, BASE), (-3, -10, BASE), (-4, -9, SHADOW), (-5, -9, SHADOW)):
        L.dot(x, y, "streak", t, keep=False)


@part(*_pair("sera"), slot="helm", pack="hair")
def sera(p, head):
    """SHOULDER BRAID: full and parted, drawn back into one thick braid over the shoulder."""
    L = p["head"]
    hair.braid(L, -8, -3, 9, 4, drift=(2, 5), taper=6, tie="leather")
    fit(L, head, "sera", {-12: 6, -11: 5, -10: 2, -9: -1, -8: -2, -7: -3}, side=BEFORE_EAR, to=-2, drop=-6)
    hair.finish(L)


@part(*_pair("valencia"), slot="helm", pack="hair")
def valencia(p, head):
    """LONG MIDNIGHT WAVES: parted, falling in long waves down the back to the waist."""
    L = p["head"]
    f = hair.fall(L, 26, left=-11.0, right=-4.0, top=-6.0, taper=0.5, wave=1.2, flare=1.0)
    hair.strands(L, f, every=3)
    fit(L, head, "valencia", {-12: 6, -11: 5, -10: 2, -9: -1, -8: -2, -7: -3}, side=BEFORE_EAR, to=2, drop=-4)
    hair.finish(L)
