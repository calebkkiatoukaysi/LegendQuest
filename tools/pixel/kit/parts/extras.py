"""
The extras the creation screen offers for the head: beards, ears, horns, marks on the skin and
jewellery. Each is drawn once on the grown head from its landmarks (head.MARKS): the mouth is row
-2 from x 1 to 3, the jaw runs from under the ear (-3, -4) to the chin (0..3, 0), the ear is at
x -4..-3, rows -7..-5, the near eye at x -1..1 and the nose tip at (5, -5).

Beards and furred ears are the hair's colour by role, pointed ears the skin's. A mark on the skin
(an id starting skin-) is only drawn by the game where the pixel under it is skin, so it never
covers an eye or a brow. Jewellery is a pixel or three, kept through the poser's tidying.
"""

from .. import canvas
from ..canvas import PX, PY, ball, limb, poly
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part

np = canvas.np


def runs(rows):
    """A mask from rows of runs: {y: [(first x, last x), ...]}."""
    m = np.zeros((canvas.HEIGHT, canvas.WIDTH), bool)
    for y, spans in rows.items():
        for x0, x1 in spans:
            m[canvas.OY + y, canvas.OX + x0:canvas.OX + x1 + 1] = True
    return m


# --- beards -----------------------------------------------------------------------------------

MOUSTACHE = {-3: [(1, 4)]}
SHORT_BEARD = {-4: [(-4, -3)], -3: [(-3, 0), (1, 4)], -2: [(-2, 0), (4, 4)], -1: [(-1, 4)], 0: [(0, 3)], 1: [(1, 2)]}
FULL_BEARD = {-5: [(-4, -3)], -4: [(-5, -2)], -3: [(-4, 0), (1, 5)], -2: [(-3, 0), (4, 5)], -1: [(-2, 5)], 0: [(-1, 4)], 1: [(0, 4)], 2: [(0, 3)], 3: [(1, 2)]}

BEARDS = {
    # STUBBLE: a shadow along the jaw and over the lip, a pixel wide.
    "beard-01": dict(rows={-3: [(-2, -2), (2, 3)], -2: [(-1, -1)], -1: [(0, 0), (4, 4)], 0: [(1, 3)]}, tone=LIGHT, flat=True),
    # THIN MOUSTACHE.
    "beard-02": dict(rows={-3: [(2, 4)]}, tone=SHADOW, flat=True),
    # MOUSTACHE: full, under the nose to the corners of the mouth.
    "beard-03": dict(rows={-4: [(3, 4)], -3: [(0, 5)]}, tone=SHADOW, flat=True),
    # DROOPING MOUSTACHE: its ends hanging past the mouth to the chin.
    "beard-04": dict(rows={-3: [(1, 5)], -2: [(0, 0), (4, 5)], -1: [(0, 0), (4, 4)], 0: [(0, 0)]}, tone=SHADOW, flat=True),
    # GOATEE: the chin and the lip, the cheeks bare.
    "beard-05": dict(rows={-3: [(1, 4)], -2: [(0, 0), (4, 4)], -1: [(0, 4)], 0: [(0, 3)], 1: [(1, 3)], 2: [(1, 2)]}),
    # CHIN STRAP: a thin line along the jaw from ear to ear.
    "beard-06": dict(rows={-5: [(-4, -4)], -4: [(-4, -3)], -3: [(-3, -2)], -2: [(-2, -1)], -1: [(-1, 0), (4, 4)], 0: [(0, 3)]}, tone=SHADOW, flat=True),
    # SHORT BEARD.
    "beard-07": dict(rows=SHORT_BEARD),
    # FULL BEARD.
    "beard-08": dict(rows=FULL_BEARD),
    # LONG BEARD: down to the chest.
    "beard-09": dict(rows={**FULL_BEARD, 2: [(0, 4)], 3: [(0, 4)], 4: [(0, 3)], 5: [(1, 3)], 6: [(1, 3)], 7: [(1, 3)], 8: [(1, 2)], 9: [(2, 2)]}, strands=True),
    # BRAIDED BEARD: full, with two braids ringed in gold.
    "beard-10": dict(rows={**FULL_BEARD, 2: [(-1, 4)], 3: [(-1, 4)]}, braids=True),
    # SIDE-WHISKERS: mutton chops, the chin shaved.
    "beard-11": dict(rows={-6: [(-3, -3)], -5: [(-4, -2)], -4: [(-5, -1)], -3: [(-4, 0)], -2: [(-3, 0)], -1: [(-2, -1)]}),
    # SCRUFFY BEARD: short and patchy, a ragged edge.
    "beard-12": dict(rows={-4: [(-4, -3)], -3: [(-3, -1), (2, 4)], -2: [(-2, 0), (4, 4)], -1: [(-1, 1), (3, 4)], 0: [(0, 3)], 1: [(0, 0), (2, 2)]}, scruffy=True),
}


@part(*BEARDS, slot="facial", pack="extra")
def beard(p, head):
    L = p["head"]
    spec = BEARDS[p.id]
    m = runs(spec["rows"])
    if spec.get("flat"):
        ys, xs = np.nonzero(m)
        for y, x in zip(ys, xs):
            L.dot(int(x) - canvas.OX, int(y) - canvas.OY, "hair", spec["tone"])
        return
    L.put(m, "hair", light=0.6)
    # The moustache a tone darker so the mouth still reads under it, the underside in shade, the cheek's edge lit.
    L.set(m & (np.floor(PY) == -3) & (PX > 1), SHADOW)
    L.set(canvas.edge(m, "bottom") & m, SHADOW)
    L.set(canvas.edge(m, "top") & m & (PX < 0), LIGHT)
    if spec.get("strands"):
        for x in (1, 3):
            L.set(m & (np.floor(PX) == x) & (PY > 1), SHADOW)
        L.set(m & (np.floor(PX) == 2) & (PY > 0) & (PY < 7), LIGHT)
    if spec.get("scruffy"):
        L.dots([(-4, -2), (5, -2), (1, 2)], "hair", SHADOW)
        L.dots([(0, -1), (2, 0)], "hair", LIGHT)
    if spec.get("braids"):
        for x, to in ((0, 9), (3, 8)):
            for y in range(4, to):
                L.dot(x, y, "hair", LIGHT if y % 2 else SHADOW)
                L.dot(x + 1, y, "hair", SHADOW if y % 2 else BASE)
            L.dot(x, to, "gold", BASE)
            L.dot(x + 1, to, "gold", LIGHT)
            L.dot(x, to + 1, "hair", SHADOW)


# --- ears -------------------------------------------------------------------------------------


@part("ears-01", "ears-01-f", "ears-06", "ears-06-f", slot="marks", pack="extra")
def pointed_ears(p, head):
    """POINTED EARS (a Sylvan's, long and swept back) and SHORT POINTS."""
    L = p["head"]
    long = p.id.startswith("ears-01")
    L.dots([(-4, -7), (-4, -6), (-5, -8), (-4, -8)], "skin", BASE)
    L.dots([(-3, -7), (-3, -6)], "skin", SHADOW)
    L.dot(-4, -5, "skin", SHADOW)
    L.dot(-5, -7, "skin", DEEP)
    if long:
        L.dots([(-5, -9), (-6, -9), (-6, -10), (-7, -11)], "skin", BASE)
        L.dots([(-5, -8)], "skin", SHADOW)
        L.dots([(-7, -10)], "skin", LIGHT)
    else:
        L.dots([(-5, -9)], "skin", LIGHT)


def _beast_ear(L, tip, base_l, base_r, by=0.0, inner=True, tip_material=None):
    f = poly([(base_l, -13.5), (tip[0] + 0.5, tip[1]), (base_r + 1, -13.5)], light=0.62 + by)
    L.put(f, "hair")
    L.set(f.mask & canvas.edge(f.mask, "left"), SHADOW)
    if inner:
        cx = (base_l + base_r) // 2
        L.dot(cx, -15, "blush", SHADOW, keep=False)
        L.dot(cx, -14, "blush", SHADOW, keep=False)
    if tip_material:
        L.dot(int(tip[0]), int(tip[1]), tip_material, LIGHT)
        L.dot(int(tip[0]), int(tip[1]) + 1, tip_material, BASE)


@part("ears-02", "ears-02-f", slot="marks", pack="extra")
def wolf_ears(p, head):
    """WOLF'S EARS: upright and pointed, on the crown."""
    L = p["head"]
    _beast_ear(L, (3, -18), 1, 4, by=-0.16, inner=False)
    _beast_ear(L, (-5, -19), -7, -3)


@part("ears-03", "ears-03-f", slot="marks", pack="extra")
def bear_ears(p, head):
    """BEAR'S EARS: small and round."""
    L = p["head"]
    L.put(ball((3.5, -15.0), 1.9), "hair", by=-0.16)
    f = ball((-5.0, -15.0), 2.4)
    L.put(f, "hair")
    L.dot(-5, -15, "blush", SHADOW, keep=False)
    L.dot(-6, -15, "blush", SHADOW, keep=False)


@part("ears-04", "ears-04-f", slot="marks", pack="extra")
def fox_ears(p, head):
    """FOX'S EARS: tall, wide at the base, white-tipped."""
    L = p["head"]
    _beast_ear(L, (4, -19), 1, 5, by=-0.16, inner=False, tip_material="white")
    _beast_ear(L, (-5, -21), -8, -3, tip_material="white")


@part("ears-05", "ears-05-f", slot="marks", pack="extra")
def feather_tufts(p, head):
    """FEATHER TUFTS: a hawk's crest of feathers swept back from the temple."""
    L = p["head"]
    for a, b, r in (((-4, -10), (-11, -14), 1.3), ((-4, -9), (-12, -10), 1.2), ((-4, -8), (-10, -6), 1.0)):
        L.put(limb(a, b, [(0, r), (1, 0.45)]), "hair")
    L.dots([(-11, -14), (-12, -10), (-10, -6)], "white", BASE)
    L.dots([(-7, -11), (-8, -9), (-7, -7)], "hair", SHADOW, keep=False)


# --- horns ------------------------------------------------------------------------------------


def _horn(L, points, r0=1.3, r1=0.5, by=0.0, material="horn", tip="bone"):
    n = len(points) - 1
    for i, (a, b) in enumerate(zip(points[:-1], points[1:])):
        ra, rb = r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n
        L.put(limb(a, b, [(0, ra), (1, rb)]), material if i < n - 1 or not tip else tip, by=by)


@part("horns-01", "horns-01-f", slot="marks", pack="extra")
def ram_horns(p, head):
    """RAM'S HORNS: thick, curling back round the ear."""
    L = p["head"]
    _horn(L, [(-2, -13), (-6, -14.5), (-9.5, -12), (-9.5, -8), (-7, -6), (-5, -7.5)], 1.7, 0.6)
    for x, y in ((-4, -14), (-7, -14), (-10, -12), (-10, -9)):
        L.dot(x, y, "horn", SHADOW, keep=False)


@part("horns-02", "horns-02-f", slot="marks", pack="extra")
def swept_horns(p, head):
    """SWEPT HORNS: two long horns from the brow sweeping back over the head."""
    L = p["head"]
    _horn(L, [(4, -13), (2, -17), (-3, -19.5)], 1.1, 0.4, by=-0.16, tip=None)
    _horn(L, [(0, -13), (-3, -17), (-9, -18.5)], 1.4, 0.45, tip=None)
    L.dots([(-9, -19), (-10, -19)], "bone", BASE)
    L.dot(-4, -20, "bone", SHADOW)


@part("horns-03", "horns-03-f", slot="marks", pack="extra")
def short_horns(p, head):
    """SHORT HORNS: two stubs at the hairline."""
    L = p["head"]
    L.put(poly([(3, -13), (4.5, -16.5), (5.5, -13)], light=0.44), "horn")
    L.put(poly([(-2, -13), (-0.5, -17.5), (1.5, -13)], light=0.62), "horn")
    L.dot(-1, -17, "bone", BASE)
    L.dot(4, -16, "bone", SHADOW)


@part("horns-04", "horns-04-f", slot="marks", pack="extra")
def bull_horns(p, head):
    """BULL'S HORNS: out from the sides and up."""
    L = p["head"]
    _horn(L, [(4, -12), (8, -13.5), (9.5, -18)], 1.3, 0.4, by=-0.16)
    _horn(L, [(-5, -12), (-10, -13), (-12, -18.5)], 1.6, 0.45)


@part("horns-05", "horns-05-f", slot="marks", pack="extra")
def antlers(p, head):
    """ANTLERS: a young stag's, branching."""
    L = p["head"]
    _horn(L, [(3, -13), (5, -18), (4, -21.5)], 0.8, 0.4, by=-0.16, material="bone", tip=None)
    _horn(L, [(5, -18), (8, -20)], 0.6, 0.4, by=-0.16, material="bone", tip=None)
    _horn(L, [(-3, -13), (-5.5, -18), (-4.5, -23)], 0.9, 0.4, material="bone", tip=None)
    _horn(L, [(-5.5, -18), (-9, -20.5)], 0.7, 0.4, material="bone", tip=None)
    _horn(L, [(-4.5, -16), (-1.5, -19.5)], 0.7, 0.4, material="bone", tip=None)


@part("horns-06", "horns-06-f", slot="marks", pack="extra")
def curled_horns(p, head):
    """CURLED HORNS: short horns curling forward over the brow."""
    L = p["head"]
    _horn(L, [(3, -13.5), (4.5, -16.5), (7, -16), (7, -13.5)], 1.0, 0.4, by=-0.16)
    _horn(L, [(-2, -13.5), (-3, -17.5), (0, -19), (2.5, -17), (1.5, -15)], 1.3, 0.45)


# --- marks on the skin ------------------------------------------------------------------------

SKIN = {
    # FRECKLES.
    "skin-01": [(-1, -4, "skin", SHADOW), (1, -5, "skin", SHADOW), (3, -4, "skin", SHADOW), (1, -3, "skin", SHADOW)],
    # BROW SCAR: an old cut down through the near brow.
    "skin-02": [(1, -11, "blush", BASE), (1, -10, "blush", BASE), (1, -8, "blush", BASE), (0, -5, "blush", BASE)],
    # NOSE SCAR: across the bridge of the nose.
    "skin-03": [(2, -5, "blush", BASE), (3, -4, "blush", BASE), (1, -5, "blush", BASE)],
    # BURN: a patch of healed skin on the cheek and the jaw.
    "skin-04": [(-1, -4, "blush", SHADOW), (0, -4, "blush", SHADOW), (-1, -3, "blush", SHADOW), (0, -3, "blush", BASE), (1, -4, "blush", BASE), (-2, -4, "blush", BASE), (0, -2, "blush", SHADOW)],
    # TATTOO: a clan's lines on the cheek and the temple.
    "skin-05": [(0, -4, "ink", BASE), (1, -4, "ink", BASE), (0, -3, "ink", BASE), (-1, -3, "ink", BASE), (-1, -11, "ink", BASE), (0, -12, "ink", BASE), (2, -4, "ink", BASE)],
    # ASH: soot smudged on the cheek, the brow and the jaw.
    "skin-06": [(-1, -4, "soot", BASE), (0, -3, "soot", BASE), (1, -3, "soot", LIGHT), (3, -11, "soot", BASE), (2, -11, "soot", LIGHT), (3, -1, "soot", LIGHT), (-2, -3, "soot", LIGHT)],
}


@part(*SKIN, *[k + "-f" for k in SKIN], slot="facial", pack="extra")
def skin_mark(p, head):
    L = p["head"]
    p.colour("ink", "#2f4f6e")
    p.colour("soot", "#5a5560")
    for x, y, material, tone in SKIN[p.id[:7]]:
        L.dot(x, y, material, tone)


# --- jewellery --------------------------------------------------------------------------------

G, S = "gold", "silver"
JEWELS = {
    "jewel-01": [(-4, -4, G, BASE)],                                                                   # SMALL HOOP
    "jewel-02": [(-5, -4, G, BASE), (-5, -3, G, SHADOW), (-4, -2, G, BASE), (-3, -3, G, LIGHT)],       # BIG HOOP
    "jewel-03": [(-4, -5, S, SHINE)],                                                                  # STUD
    "jewel-04": [(-4, -4, G, BASE), (-4, -3, "gem-blue", BASE), (-4, -2, "gem-blue", SHADOW)],         # DROP
    "jewel-05": [(-5, -7, G, BASE), (-5, -5, G, LIGHT)],                                               # EAR RINGS
    "jewel-06": [(-4, -4, G, BASE), (-4, -3, "white", BASE), (-5, -2, "white", SHADOW), (-5, -1, "sky", BASE)],  # FEATHER
    "jewel-07": [(6, -4, G, BASE)],                                                                    # NOSE RING
    "jewel-08": [(-1, -5, "dark-iron", DEEP), (0, -5, "dark-iron", DEEP), (1, -5, "dark-iron", DEEP), (3, -5, "dark-iron", DEEP), (4, -5, "dark-iron", DEEP),
                 (-2, -7, "dark-iron", DEEP), (-3, -7, "dark-iron", DEEP), (-2, -6, "dark-iron", DEEP), (2, -6, "dark-iron", DEEP), (5, -6, "dark-iron", DEEP)],  # SPECTACLES
    "jewel-09": [(-1, -7, "black", SHADOW), (0, -7, "black", BASE), (1, -7, "black", BASE), (-1, -6, "black", SHADOW), (0, -6, "black", SHADOW), (1, -6, "black", BASE), (0, -8, "black", BASE),
                 (-2, -8, "black", SHADOW), (-3, -9, "black", SHADOW), (2, -8, "black", SHADOW), (3, -9, "black", SHADOW), (4, -10, "black", SHADOW)],             # EYEPATCH
    "jewel-10": [(-2, -7, G, BASE), (-2, -6, G, SHADOW), (-1, -5, G, BASE), (0, -5, G, LIGHT), (1, -5, G, BASE), (2, -6, G, BASE), (-2, -4, G, SHADOW), (-3, -3, G, SHADOW), (-3, -1, G, SHADOW)],  # MONOCLE
    "jewel-11": [(-4, -8, "white", SHADOW), (-5, -9, "white", BASE), (-6, -10, "white", BASE), (-6, -11, "white", LIGHT), (-7, -12, "white", BASE), (-3, -7, "charcoal", BASE)],  # QUILL
    "jewel-12": [(-4, -4, "white", SHINE)],                                                            # PEARL
    "jewel-13": [(-4, -7, S, LIGHT), (-4, -5, S, SHINE)],                                              # EAR STUDS
    "jewel-14": [(-5, -6, G, BASE), (-4, -4, G, LIGHT), (-4, -7, S, SHINE)],                           # EAR RINGS AND A STUD
    "jewel-15": [(-5, -7, G, BASE), (-4, -8, G, LIGHT), (-4, -5, S, SHINE)],                           # EAR CUFF AND A STUD
    "jewel-16": [(5, -4, S, LIGHT), (6, -4, S, SHADOW)],                                               # SEPTUM RING
    "jewel-17": [(1, -10, S, SHINE), (3, -1, S, SHINE)],                                               # BROW AND LIP STUDS
    "jewel-18": [(-5, -7, G, BASE), (-5, -6, G, LIGHT), (-5, -5, G, BASE)],                            # RINGS
    "jewel-19": [(-5, -7, G, LIGHT), (-4, -8, G, BASE), (-5, -5, G, LIGHT)],                           # GOLD EAR CUFFS
    "jewel-20": [(-4, -5, "dark-iron", DEEP), (-4, -4, "dark-iron", SHADOW)],                          # EAR PLUG
    "jewel-21": [(-1, -10, S, SHINE), (1, -10, S, SHINE)],                                             # BROW STUDS
    "jewel-22": [(5, -4, G, BASE), (6, -4, "gem-red", BASE), (5, -3, G, SHADOW)],                      # BEADED SEPTUM RING
    "jewel-23": [(1, -1, S, SHINE), (3, -1, S, SHINE)],                                                # LIP STUDS
    "jewel-24": [(-5, -6, G, BASE), (-4, -4, S, SHINE), (1, -10, S, SHINE), (6, -4, G, BASE)],         # MIXED PIERCINGS
}


@part(*[k for k in JEWELS if k != "jewel-11"], *[k + "-f" for k in JEWELS if k != "jewel-11"], slot="facial", pack="extra")
def jewel(p, head):
    L = p["head"]
    for x, y, material, tone in JEWELS[p.id[:8]]:
        L.dot(x, y, material, tone)


@part("jewel-11", "jewel-11-f", slot="marks", pack="extra")
def quill(p, head):
    """QUILL: a pen tucked behind the ear, over the hair."""
    L = p["head"]
    for x, y, material, tone in JEWELS["jewel-11"]:
        L.dot(x, y, material, tone)
