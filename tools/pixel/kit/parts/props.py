"""
What townsfolk carry: tools, wares and keepsakes, in the near hand (weapon-*) and the far
(offhand-*). A painted pair like weapon-tack-hammer and offhand-tack-hammer is two things, one a
hand: the hammer, and the notice it nails up.

Each lies as its painted one does (held.spec): what's swung or pointed runs along that line, what
hangs hangs below the grip, and what's held up sits over the fist. Everything is drawn about the
grip, (0, 0), and sized by the hand (`on.held`), so a child's doll and a grown man's lantern both
fit their hands.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, slab
from ..held import shaft, spec
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .weapons import _sword

np = canvas.np


def _layer(p):
    return p["weapon" if p.definition.slot == "weapon" else "offhand"]


def _px(v):
    return int(math.floor(v[0])), int(math.floor(v[1]))


class Hand:
    """A hand size's ruler: points and lengths scaled from a grown hand's."""

    def __init__(self, on):
        self.k = on.held

    def at(self, x, y):
        return (x * self.k, y * self.k)

    def r(self, radius, least=0.8):
        return max(least, radius * self.k)

    def n(self, length):
        return int(round(length * self.k))


def bail(L, a, b, drop, material, thick=0.55):
    """A handle or a cord hanging in a loop from a down to b, sagging by `drop`."""
    steps = 6
    pts = []
    for i in range(steps + 1):
        t = i / steps
        pts.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t + drop * math.sin(math.pi * t)))
    for p0, p1 in zip(pts[:-1], pts[1:]):
        L.put(limb(p0, p1, thick), material)


def hoop(L, top, left, right, material, thick=0.55):
    """A basket's or a pot's handle: up from each side of the rim to the grip."""
    for end in (left, right):
        mid = ((top[0] + end[0]) / 2.0 + (end[0] - top[0]) * 0.28, (top[1] + end[1]) / 2.0)
        L.put(limb(top, mid, thick), material)
        L.put(limb(mid, end, thick), material)


def wicker(L, form, material="wood-pale"):
    """A basket's body: woven, as rows of shade."""
    L.put(form, material)
    found = form.box()
    if found:
        x0, y0, x1, y1 = found
        for y in range(y0 + 1, y1, 2):
            L.set(form.mask & (np.floor(PY) == y), SHADOW)
        L.set(form.mask & edge(form.mask, "top"), LIGHT)


def loaf_at(L, centre, h, material="crust"):
    """A round loaf: a crusty dome, slashed across the top."""
    f = ball(centre, h.r(6.2), h.r(4.4))
    L.put(f, material)
    cx, cy = centre
    for dx in (-2.5, 0.5, 3.5):
        a, b = (cx + dx * h.k - 1, cy - h.r(2.2)), (cx + dx * h.k + 1, cy - h.r(3.4))
        L.stroke([_px(a), _px(b)], material, LIGHT, over=True)
    L.set(f.mask & edge(f.mask, "bottom"), DEEP)


def _crust(p):
    p.colour("crust", "#c6863c", "wood")


# --- the opening's townsfolk ----------------------------------------------------------------------

@part("weapon-netting-needle", slot="weapon", pack="weapon-prop")
def netting_needle(p, on):
    """Corra's wooden netting needle, threaded with tarred twine."""
    L = p["weapon"]
    h = Hand(on)
    L.put(limb(h.at(0, 3), h.at(1.5, -8), [(0, 1.0), (0.7, 1.3), (1, 0.5)]), "wood-pale")
    L.stroke([_px(h.at(0, 3)), _px(h.at(-1, 7)), _px(h.at(1, 10))], "tar", BASE)
    L.dots([_px(h.at(1, -3)), _px(h.at(1, -4))], "tar", BASE, keep=False)


@part("weapon-telescope", slot="weapon", pack="weapon-prop")
def telescope(p, on):
    """A brass telescope, half extended: a fat tube, a slimmer draw, and the glass at its end."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    far = s.length * 0.82
    L.put(limb(s.at(far * 0.5), s.at(far), h.r(1.25), round_start=False, round_end=False), "old-gold")
    L.put(limb(s.at(-5.5 * h.k), s.at(far * 0.55), h.r(1.9), round_start=False, round_end=False), "brass")
    for a in (-5.5 * h.k, far * 0.52, far - 1.0):
        L.put(limb(s.at(a), s.at(a + 1.2), h.r(2.2 if a < far - 2 else 1.7), round_start=False, round_end=False), "brass", by=0.12)
    L.dot(*_px(s.at(far + 0.4)), "gem-blue", LIGHT)


@part("weapon-tack-hammer", slot="weapon", pack="weapon-prop")
def tack_hammer(p, on):
    """A small tack hammer."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    reach = 11.0 * h.k
    shaft(L, s.at(-3.0), s.at(reach), "wood", 0.8)
    L.put(slab(s.at(reach, -2.6), s.at(reach, 2.2), 1.3, 1.3, light=0.62, bevel=0.1), "iron")
    L.dot(*_px(s.at(reach, -3.2)), "steel", LIGHT, keep=False)


def _clipboard(L, h, centre, paper="linen", scribble=True, seal=None):
    """A board with a sheet on it, held up: lines of writing as scribble."""
    cx, cy = centre
    x0, y0 = int(round(cx - 5.5 * h.k)), int(round(cy - 8 * h.k))
    x1, y1 = int(round(cx + 5.5 * h.k)), int(round(cy + 6 * h.k))
    L.put(box(x0, y0, x1, y1, light=0.5), "wood-dark")
    sheet = box(x0 + 1, y0 + 2, x1 - 1, y1 - 1, light=0.72)
    L.put(sheet, paper)
    if scribble:
        for y in range(y0 + 4, y1 - 2, 2):
            L.stroke([(x0 + 2, y), (x1 - 3 - (y % 3), y)], "grey", SHADOW, over=True)
    L.put(box((x0 + x1) // 2 - 1, y0, (x0 + x1) // 2 + 2, y0 + 2, light=0.7), "iron")
    if seal:
        L.dot(x1 - 3, y1 - 3, seal, BASE)


@part("offhand-tack-hammer", slot="offhand", pack="offhand-prop")
def notice(p, on):
    """A fresh notice on a clipboard, its writing only scribbled lines."""
    h = Hand(on)
    _clipboard(p["offhand"], h, h.at(-0.5, -5.5))


def _loaf(p, on):
    _crust(p)
    h = Hand(on)
    loaf_at(_layer(p), h.at(2.0, -3.0), h)


@part("weapon-loaf", slot="weapon", pack="weapon-prop")
def loaf(p, on):
    """A round loaf of bread, held close."""
    _loaf(p, on)


@part("offhand-peel", slot="offhand", pack="offhand-prop")
def bakers_loaf(p, on):
    """The baker's round loaf, in the far hand (the peel is in the near)."""
    _loaf(p, on)


@part("weapon-rag-doll", slot="weapon", pack="weapon-prop")
def rag_doll(p, on):
    """A battered cloth doll, held by one arm and dangling."""
    L = p["weapon"]
    h = Hand(on)
    p.colour("doll-dress", "#b4565a")
    p.colour("yarn", "#7a4a2a", "hair")
    # The arm it's held by, up to the hand; the other hanging.
    L.put(limb(h.at(0, 0), h.at(-1.5, 6.5), h.r(0.8)), "linen")
    L.put(limb(h.at(-4.5, 9), h.at(-7, 13.5), h.r(0.8)), "linen")
    for x in (-4.5, -1.5):
        L.put(limb(h.at(x, 16.5), h.at(x - 0.6, 22), h.r(0.8)), "linen")
    L.put(lathe([(9.0 * h.k, -4.5 * h.k, -1.0 * h.k), (17.5 * h.k, -6.5 * h.k, 0.6 * h.k)], front=0.2, smooth=False), "doll-dress")
    head = ball(h.at(-3.6, 6.2), h.r(2.9, 2.0))
    L.put(head, "linen")
    L.put(ball(h.at(-4.2, 4.8), h.r(3.0, 2.0), h.r(1.9, 1.3)), "yarn")
    L.dot(*_px(h.at(-3.2, 6.6)), "tar", BASE)
    L.dot(*_px(h.at(-1.6, 6.6)), "tar", BASE)


@part("weapon-flat-cap-held", slot="weapon", pack="weapon-prop")
def flat_cap(p, on):
    """An old flat cap, held by its brim."""
    L = p["weapon"]
    h = Hand(on)
    p.colour("cap", "#6a5642")
    crown = ball(h.at(3.0, -4.6), h.r(5.6), h.r(3.2))
    L.put(crown.where(PY < -2.4 * h.k), "cap")
    L.put(limb(h.at(-1.5, -2.2), h.at(9.5, -2.0), h.r(0.8)), "cap", by=-0.2)
    L.dot(*_px(h.at(3.0, -7.4)), "cap", LIGHT, keep=False)


@part("weapon-lute", slot="weapon", pack="weapon-prop")
def lute(p, on):
    """A small round-backed lute, held by its neck and hanging."""
    L = p["weapon"]
    h = Hand(on)
    L.put(slab(h.at(0.2, -5.5), h.at(0, -1), h.r(1.2), h.r(1.0), light=0.5), "wood-dark")
    for y in (-5, -3):
        L.dot(*_px(h.at(-1.6, y)), "bone", BASE, keep=False)
    L.put(slab(h.at(0, -1), h.at(-0.6, 16), h.r(0.9), h.r(1.0), light=0.55), "wood-dark")
    body = lathe([(13.0 * h.k, -2.2 * h.k, 1.0 * h.k), (18.0 * h.k, -6.0 * h.k, 4.6 * h.k), (25.0 * h.k, -7.6 * h.k, 6.0 * h.k),
                  (30.0 * h.k, -5.6 * h.k, 4.0 * h.k), (32.0 * h.k, -2.6 * h.k, 1.0 * h.k)], front=0.25, roundness=0.8)
    L.put(body, "wood-pale")
    L.put(ball(h.at(-0.8, 24), h.r(1.7, 1.2)), "wood-dark", by=-0.3)
    L.stroke([_px(h.at(-0.6, 2)), _px(h.at(-0.8, 21))], "bone", LIGHT, over=True)
    L.put(box(_px(h.at(-3, 28.4))[0], _px(h.at(-3, 28.4))[1], _px(h.at(1.6, 28.4))[0] + 1, _px(h.at(-3, 28.4))[1] + 1), "wood-dark")


@part("weapon-scrolls", slot="weapon", pack="weapon-prop")
def scrolls(p, on):
    """An armful of rolled scrolls, tied with ribbon and closed with wax seals."""
    L = p["weapon"]
    h = Hand(on)
    for a, b in (((-5.5, 2.0), (5.0, -16.0)), ((-2.0, 4.5), (9.5, -12.5)), ((-0.5, 0.5), (11.0, -8.0))):
        roll = limb(h.at(*a), h.at(*b), h.r(1.9, 1.3), round_start=False, round_end=False)
        L.put(roll, "parchment")
        L.set(roll.mask & (roll.t > 0.92), DEEP)
        band = roll.mask & (roll.t > 0.42) & (roll.t < 0.56)
        L.trim(band, "crimson")
    for x, y in ((0.5, -6.5), (4.5, -3.5), (6.0, -0.5)):
        L.dot(*_px(h.at(x, y)), "gem-red", BASE)


@part("weapon-coin", slot="weapon", pack="weapon-prop")
def coin(p, on):
    """A copper coin, balanced on the knuckles."""
    L = p["weapon"]
    h = Hand(on)
    c = ball(h.at(1.5, -4.2), max(1.6, 2.1 * h.k))
    L.put(c, "copper", by=0.08)
    L.dot(*_px(h.at(1.0, -5.0)), "copper", SHINE)


def _pot(L, h, rim_y, material="dark-iron"):
    """An iron pot hanging by its handle from the grip, its rim at a height."""
    k = h.k
    hoop(L, (0, 0.5), (-5.8 * k, rim_y * k), (5.8 * k, rim_y * k), "iron")
    pot = lathe([(rim_y * k, -6.6 * k, 6.6 * k), ((rim_y + 2) * k, -7.4 * k, 7.4 * k), ((rim_y + 7) * k, -7.0 * k, 7.0 * k), ((rim_y + 10.5) * k, -4.0 * k, 4.0 * k)],
                front=0.25, roundness=0.9)
    L.put(pot, material)
    lip = pot.mask & (PY < (rim_y + 1.2) * k)
    L.set(lip, LIGHT)
    return pot


@part("weapon-stew-pot", slot="weapon", pack="weapon-prop")
def stew_pot(p, on):
    """A steaming iron stew pot hanging by its handle, a cloth wrapped round it."""
    L = p["weapon"]
    h = Hand(on)
    _pot(L, h, 12.0)
    L.put(limb(h.at(-2.2, 0.6), h.at(2.2, 0.6), h.r(1.2)), "linen")
    # Steam: two soft curls rising off the stew.
    for x, y in ((-2.5, 8.5), (2.0, 6.5)):
        a, b = _px(h.at(x, y)), _px(h.at(x + 1, y - 2))
        L.stroke([a, b], "white", SHADOW)


@part("weapon-hammer-tongs", "weapon-mallet", slot="weapon", pack="weapon-prop")
def hammers(p, on):
    """A forging hammer (iron-headed), or a joiner's wooden mallet."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    mallet = p.id == "weapon-mallet"
    reach = (15.0 if mallet else 14.0) * h.k
    shaft(L, s.at(-6.0 * h.k), s.at(reach), "wood", 1.0)
    if mallet:
        L.put(slab(s.at(reach, -5.5 * h.k), s.at(reach, 5.5 * h.k), h.r(3.2), h.r(3.2), light=0.6, bevel=0.1), "wood-pale")
        for side in (-5.5, 5.5):
            L.put(slab(s.at(reach, side * h.k), s.at(reach, (side - math.copysign(1.0, side)) * h.k), h.r(3.2), h.r(3.2), light=0.74), "wood-pale")
    else:
        L.put(slab(s.at(reach, -3.8 * h.k), s.at(reach, 3.2 * h.k), h.r(2.5), h.r(2.5), light=0.6, bevel=0.12), "iron")
        L.put(slab(s.at(reach, -4.6 * h.k), s.at(reach, -3.6 * h.k), h.r(2.8), h.r(2.8), light=0.74), "steel")
    L.put(limb(s.at(-3.0), s.at(3.0), 1.25), "leather")


@part("offhand-hammer-tongs", slot="offhand", pack="offhand-prop")
def tongs(p, on):
    """A smith's tongs, held forward, their jaws a little open."""
    L = p["offhand"]
    s = spec(p.id, on)
    pivot = s.length * 0.66
    for side in (-1.0, 1.0):
        L.put(limb(s.at(-5.0, side * 1.3), s.at(pivot, 0.0), 0.6), "dark-iron")
        L.put(limb(s.at(pivot, 0.0), s.at(s.length, -side * 1.3), 0.6), "dark-iron")
    L.dot(*_px(s.at(pivot)), "iron", LIGHT)


def _blooms(L, h, places, colours):
    for i, (x, y) in enumerate(places):
        material = colours[i % len(colours)]
        f = ball(h.at(x, y), h.r(2.1, 1.5))
        L.put(f, material, by=0.05)
        L.dot(*_px(h.at(x, y)), material, DEEP, keep=False)


@part("weapon-flower-basket", slot="weapon", pack="weapon-prop")
def rose(p, on):
    """A single rose, held up."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    p.colour("rose", "#e0587c")
    top = 13.0 * h.k
    shaft(L, s.at(-4.0 * h.k), s.at(top), "moss", 0.55)
    L.dot(*_px(s.at(top * 0.55, 1.4)), "moss", LIGHT, keep=False)
    L.dot(*_px(s.at(top * 0.55, 2.2)), "moss", BASE, keep=False)
    _blooms(L, Hand(on), [tuple(v / h.k for v in s.at(top + 1.5))], ["rose"])


def _basket(p, on):
    L = _layer(p)
    h = Hand(on)
    k = h.k
    rim = 9.0
    hoop(L, (0, 0.5), (-6.5 * k, rim * k), (6.5 * k, rim * k), "wood")
    wicker(L, lathe([(rim * k, -7.6 * k, 7.6 * k), ((rim + 4) * k, -7.0 * k, 7.0 * k), ((rim + 8.5) * k, -5.4 * k, 5.4 * k)], front=0.2, roundness=0.85, smooth=False))
    if p.id == "offhand-flower-basket":
        p.colour("rose", "#e0587c")
        p.colour("daisy", "#f2d04a")
        for x in (-5.0, -1.0, 3.0):
            L.stroke([_px(h.at(x, rim)), _px(h.at(x + 0.5, rim - 2))], "moss", BASE)
        _blooms(L, h, [(-5.2, rim - 2.2), (-1.6, rim - 3.6), (2.2, rim - 2.4), (5.6, rim - 1.6), (0.6, rim - 0.6)], ["rose", "white", "daisy"])
    else:
        cloth = lathe([((rim - 1.6) * k, -6.0 * k, 6.0 * k), ((rim + 1.6) * k, -8.2 * k, 8.2 * k)], front=0.2, roundness=0.9, smooth=False)
        L.put(cloth, "linen")
        L.set(cloth.mask & edge(cloth.mask, "bottom"), SHADOW)


@part("offhand-flower-basket", slot="offhand", pack="offhand-prop")
def flower_basket(p, on):
    """A wide wicker basket of pink roses, white lilies and daisies, hanging by its handle."""
    _basket(p, on)


@part("weapon-basket", slot="weapon", pack="weapon-prop")
def basket(p, on):
    """A shopper's wicker basket hanging by its handle, a cloth over what's in it."""
    _basket(p, on)


@part("offhand-silk-bolt", slot="offhand", pack="offhand-prop")
def silk_bolt(p, on):
    """A bolt of rose silk, a length of it unrolled and hanging from the hand."""
    L = p["offhand"]
    h = Hand(on)
    k = h.k
    p.dye("base", "#c8506e")
    fall = lathe([(1.0 * k, -5.0 * k, 3.0 * k), (14.0 * k, -5.8 * k, 3.4 * k), (27.0 * k, -7.0 * k, 3.0 * k)], front=0.1, roundness=0.7, smooth=False)
    L.put(fall, "base", by=-0.04)
    found = fall.box()
    if found:
        for x in range(found[0] + 2, found[2] - 1, 3):
            L.shade(fall.mask & (np.floor(PX) == x) & (fall.t > 0.15), -0.2)
    L.set(fall.mask & edge(fall.mask, "bottom"), LIGHT)
    roll = limb(h.at(-6.0, 0.0), h.at(4.0, 0.0), h.r(2.3), round_start=False, round_end=False)
    L.put(roll, "base", by=0.06)
    L.set(roll.mask & edge(roll.mask, "left"), DEEP)


@part("offhand-crate", slot="offhand", pack="offhand-prop")
def crate(p, on):
    """A slatted wooden crate, carried by a rope handle."""
    L = p["offhand"]
    h = Hand(on)
    k = h.k
    x0, y0, x1, y1 = h.n(-8), h.n(6), h.n(8), h.n(19)
    hoop(L, (0, 0.5), (x0 + 2, y0), (x1 - 2, y0), "rope")
    L.put(box(x0, y0, x1, y1, light=0.6), "wood")
    for y in range(y0 + 3, y1 - 1, 4):
        L.set(box(x0 + 1, y, x1 - 1, y + 1).mask, SHADOW)
    for x in (x0, x1 - 2):
        L.put(box(x, y0, x + 2, y1, light=0.5), "wood-dark")
    L.set(box(x0, y0, x1, y0 + 1).mask, LIGHT)
    L.set(box(x0, y1 - 1, x1, y1).mask, DEEP)


# --- the street ------------------------------------------------------------------------------------

def _cane(L, s, material="wood-dark", width=0.85):
    """A stick from just above the grip down the painted line to the ground."""
    shaft(L, s.at(-2.5), s.tip, material, width)
    L.dot(*_px(s.at(s.length - 0.6)), "iron", SHADOW, keep=False)


@part("weapon-walking-stick", slot="weapon", pack="weapon-prop")
def walking_stick(p, on):
    """A plain walking stick with a crooked handle."""
    L = p["weapon"]
    s = spec(p.id, on)
    _cane(L, s, "wood-dark", 0.9)
    a, b, c = s.at(-2.5), s.at(-4.6, -1.6), s.at(-3.8, -4.4)
    L.put(limb(a, b, 0.9), "wood-dark")
    L.put(limb(b, c, 0.9), "wood-dark")


@part("weapon-heron-cane", slot="weapon", pack="weapon-prop")
def heron_cane(p, on):
    """A slim black cane with a silver heron's-head handle."""
    L = p["weapon"]
    s = spec(p.id, on)
    _cane(L, s, "leather-black", 0.7)
    head = s.at(-3.6)
    L.put(ball(head, 1.6), "silver")
    L.put(limb(head, (head[0] + 4.6, head[1] + 0.8), [(0, 1.0), (1, 0.4)]), "silver")
    L.dot(int(math.floor(head[0])), int(math.floor(head[1])) - 1, "tar", BASE)


def _cup(L, h, centre, material, wide=3.2, tall=6.0, handle=True):
    cx, cy = centre
    k = h.k
    f = lathe([(cy - tall * k / 2, cx - wide * k, cx + wide * k), (cy + tall * k / 2, cx - (wide - 0.7) * k, cx + (wide - 0.7) * k)], front=0.2, roundness=0.85, smooth=False)
    L.put(f, material)
    L.set(f.mask & edge(f.mask, "top"), LIGHT)
    if handle:
        x = cx + wide * k
        L.put(limb((x, cy - 1.5 * k), (x + 1.8 * k, cy), 0.55), material)
        L.put(limb((x + 1.8 * k, cy), (x, cy + 1.5 * k), 0.55), material)
    return f


@part("weapon-tin-cup", slot="weapon", pack="weapon-prop")
def tin_cup(p, on):
    """A dented tin cup of water."""
    L = p["weapon"]
    h = Hand(on)
    p.colour("tin", "#a2a8ae", "metal")
    f = _cup(L, h, h.at(0.5, -5.5), "tin", wide=3.0, tall=5.6)
    L.dot(*_px(h.at(-1.5, -4.5)), "tin", SHADOW, keep=False)


@part("weapon-tankard", slot="weapon", pack="weapon-prop")
def tankard(p, on):
    """A wooden tankard, iron-banded, a head of foam on it."""
    L = p["weapon"]
    h = Hand(on)
    f = _cup(L, h, h.at(0.5, -7.0), "wood", wide=4.0, tall=8.6)
    found = f.box()
    if found:
        x0, y0, x1, y1 = found
        for y in (y0 + 2, y1 - 2):
            L.trim(f.mask & (np.floor(PY) == y), "iron")
        foam = box(x0, y0 - 2, x1, y0 + 1, light=0.8)
        L.put(foam, "white")
        L.dot(x0 - 1, y0 - 1, "white", BASE, keep=False)
        L.dot(x0, y0 + 1, "white", SHADOW, keep=False)


@part("weapon-broom", slot="weapon", pack="weapon-prop")
def broom(p, on):
    """A besom: a long handle and a bound sheaf of straw at its foot."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    p.colour("straw", "#d0aa52", "wood")
    back = math.hypot(*s.butt)
    shaft(L, s.at(-back), s.at(s.length - 11 * h.k), "wood", 0.9)
    a = s.length - 12 * h.k
    L.put(poly([s.at(a, -1.6), s.at(s.length, -5.0 * h.k), s.at(s.length, 5.0 * h.k), s.at(a, 1.6)], light=0.6), "straw")
    for c in (-2.4, 0.0, 2.4):
        L.stroke([_px(s.at(a + 4, c * 0.5)), _px(s.at(s.length - 1, c * h.k))], "straw", SHADOW, over=True)
    L.trim(slab(s.at(a + 1.5, -2.6), s.at(a + 1.5, 2.6), 0.8, 0.8), "leather-dark")


@part("weapon-lantern", slot="weapon", pack="weapon-prop")
def lantern(p, on):
    """A lit lantern, hanging from its ring."""
    L = p["weapon"]
    h = Hand(on)
    top = h.n(5)
    L.stroke([(0, 1), (0, top)], "iron", SHADOW)
    w, tall = max(2, h.n(3)), max(5, h.n(8))
    L.put(poly([(-w - 1, top + 3), (0.5, top - 0.5), (w + 2, top + 3)], light=0.6), "iron")
    glass = box(-w, top + 3, w + 1, top + 3 + tall, light=0.8)
    L.put(glass, "flame")
    L.set(glass.mask & edge(glass.mask, "left") | glass.mask & edge(glass.mask, "right"), SHADOW)
    L.put(box(0, top + 4, 1, top + 3 + tall - 1, light=1.0), "flame", tone=SHINE)
    for x in (-w - 1, w + 1):
        L.put(box(x, top + 3, x + 1, top + 3 + tall, light=0.5), "iron")
    L.put(box(-w - 1, top + 3 + tall, w + 2, top + 5 + tall, light=0.5), "iron")


@part("weapon-toy-sword", slot="weapon", pack="weapon-prop")
def toy_sword(p, on):
    """A child's wooden sword."""
    _sword(p, on, width=2.2, guard=2.2, grip=3.5, pommel=None, steel="wood-pale", fittings="wood", point=3.0, grip_material="wood")


def _paper(L, h, centre, wide, tall, lean=0.25, material="linen", seal=None, lines=0):
    """A sheet or a folded letter held up, leaning a little."""
    cx, cy = centre
    w2, t2 = wide * h.k / 2.0, tall * h.k / 2.0
    f = poly([(cx - w2 + lean * t2, cy - t2), (cx + w2 + lean * t2, cy - t2), (cx + w2 - lean * t2, cy + t2), (cx - w2 - lean * t2, cy + t2)], light=0.72)
    L.put(f, material)
    L.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    for i in range(lines):
        y = int(round(cy - t2 + 2 + i * 2))
        L.stroke([(int(round(cx - w2 + 2)), y), (int(round(cx + w2 - 2 - i % 2)), y)], "grey", SHADOW, over=True)
    if seal:
        L.dot(*_px((cx, cy + t2 * 0.2)), seal, BASE)
        L.dot(*_px((cx + 1, cy + t2 * 0.2)), seal, SHADOW)
    return f


def _letter(p, on):
    h = Hand(on)
    if p.id == "offhand-quill-letter":
        p.colour("dark-wax", "#5a1420")
    _paper(_layer(p), h, h.at(1.5, -5.5), 8.5, 6.5, seal="dark-wax" if p.id == "offhand-quill-letter" else "gem-red")


@part("weapon-letter", slot="weapon", pack="weapon-prop")
def letter(p, on):
    """A folded letter with a red wax seal."""
    _letter(p, on)


@part("offhand-quill-letter", slot="offhand", pack="offhand-prop")
def sealed_letter(p, on):
    """A folded letter with a dark wax seal, in the far hand (the quill is in the near)."""
    _letter(p, on)


@part("weapon-letters", slot="weapon", pack="weapon-prop")
def letters(p, on):
    """A bundle of sealed letters, tied with string."""
    L = p["weapon"]
    h = Hand(on)
    cx, cy = h.at(3.0, -5.0)
    for i in range(3):
        _paper(L, h, (cx + i - 1, cy + 2 - i * 2), 10.0, 5.0, lean=0.2)
    x0, x1 = int(round(cx - 5.5 * h.k)), int(round(cx + 5.5 * h.k))
    L.stroke([(int(cx), int(cy - 5 * h.k)), (int(cx), int(cy + 4 * h.k))], "rope", SHADOW, over=True)
    L.stroke([(x0, int(cy)), (x1, int(cy))], "rope", SHADOW, over=True)
    L.dot(int(cx) + 2, int(cy) - 2, "gem-red", BASE)


@part("weapon-coin-purse", slot="weapon", pack="weapon-prop")
def coin_purse(p, on):
    """A fat leather coin purse, drawn shut."""
    L = p["weapon"]
    h = Hand(on)
    bag = ball(h.at(2.5, -4.0), h.r(4.0, 2.6), h.r(4.2, 2.8))
    L.put(bag, "leather-tan")
    L.put(box(h.n(1), h.n(-9) - 1, h.n(4) + 1, h.n(-7), light=0.6), "leather-tan")
    L.stroke([(h.n(0), h.n(-7)), (h.n(5), h.n(-7))], "leather-dark", BASE, over=False)
    L.dot(h.n(3), h.n(-4), "gold", LIGHT)


def _pole(p, on):
    """A long tool's layer and its line with the working end called for: (L, s up, s down)."""
    L = p["weapon"]
    down = spec(p.id, on)
    return L, down.flipped(), down


@part("weapon-pitchfork", slot="weapon", pack="weapon-prop")
def pitchfork(p, on):
    """A hay fork: three iron tines on a long handle."""
    L, s, down = _pole(p, on)
    h = Hand(on)
    top = s.length - 9 * h.k
    shaft(L, s.butt, s.at(top), "wood", 0.9)
    L.put(slab(s.at(top, -3.2 * h.k), s.at(top, 3.2 * h.k), 0.7, 0.7, light=0.6), "iron")
    for c in (-3.0, 0.0, 3.0):
        L.put(limb(s.at(top, c * h.k), s.at(s.length, c * h.k), [(0, 0.7), (1, 0.4)]), "iron")


@part("weapon-spade", slot="weapon", pack="weapon-prop")
def spade(p, on):
    """A spade: an iron blade at the foot, a grip across the top."""
    L, s, down = _pole(p, on)
    h = Hand(on)
    foot = down.length
    shaft(L, s.at(s.length - 1), down.at(foot - 9 * h.k), "wood", 0.9)
    L.put(poly([down.at(foot - 10 * h.k, -3.2 * h.k), down.at(foot - 2, -3.2 * h.k), down.at(foot, 0), down.at(foot - 2, 3.2 * h.k), down.at(foot - 10 * h.k, 3.2 * h.k)], light=0.6), "iron")
    L.set(L.of("iron") & (np.abs(PX * down.n[0] + PY * down.n[1]) < 0.6), LIGHT)
    L.put(slab(s.at(s.length - 1, -2.6 * h.k), s.at(s.length - 1, 2.6 * h.k), 0.9, 0.9, light=0.6), "wood-dark")


@part("weapon-peel", slot="weapon", pack="weapon-prop")
def peel(p, on):
    """A baker's peel: a long handle and a flat wooden blade at the top."""
    L, s, down = _pole(p, on)
    h = Hand(on)
    top = s.length - 11 * h.k
    shaft(L, s.butt, s.at(top + 1), "wood", 0.9)
    L.put(poly([s.at(top, -1.2), s.at(top + 3, -4.2 * h.k), s.at(s.length - 1, -4.2 * h.k), s.at(s.length, -2.5 * h.k), s.at(s.length, 2.5 * h.k),
                s.at(s.length - 1, 4.2 * h.k), s.at(top + 3, 4.2 * h.k), s.at(top, 1.2)], light=0.66), "wood-pale")
    L.set(L.of("wood-pale") & edge(L.of("wood-pale"), "bottom left"), SHADOW)


@part("weapon-pilgrim-staff", slot="weapon", pack="weapon-prop")
def pilgrim_staff(p, on):
    """A pilgrim's staff: a knob at its head and a water gourd slung under it."""
    L, s, down = _pole(p, on)
    h = Hand(on)
    shaft(L, s.butt, s.tip, "wood", 1.0)
    L.put(ball(s.at(s.length - 1), h.r(2.0, 1.5)), "wood-dark")
    hang = s.at(s.length - 7 * h.k, 1.5)
    L.stroke([_px(s.at(s.length - 5 * h.k)), _px(hang)], "rope", SHADOW)
    L.put(ball((hang[0] + 1.5, hang[1] + 2.5 * h.k), h.r(2.3, 1.6), h.r(2.8, 2.0)), "leather-tan")
    L.put(ball((hang[0] + 1.5, hang[1] + 0.2), h.r(1.2, 1.0)), "leather-tan", by=-0.12)


@part("weapon-feather-duster", slot="weapon", pack="weapon-prop")
def feather_duster(p, on):
    """A feather duster: a turned handle and a plume of soft grey feathers."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    reach = 11.0 * h.k
    shaft(L, s.at(-5.0 * h.k), s.at(reach), "wood-dark", 0.8)
    p.colour("plume", "#b4aca6")
    for a, c, r in ((reach + 2, 0, 2.8), (reach + 5, -1.6, 2.6), (reach + 5, 1.8, 2.6), (reach + 8, 0.2, 2.4)):
        L.put(ball(s.at(a * 1.0, c * h.k), h.r(r, 1.8)), "plume")
    L.dot(*_px(s.at(reach + 9.5 * h.k)), "plume", SHINE, keep=False)


@part("weapon-folded-shawl", slot="weapon", pack="weapon-prop")
def folded_shawl(p, on):
    """A folded knitted shawl, held out as if offered."""
    L = p["weapon"]
    h = Hand(on)
    p.dye("base", "cove-blue")
    x0, y0, x1, y1 = h.n(-3), h.n(-8), h.n(9), h.n(-1)
    L.put(lathe([(y0, x0 + 1, x1 - 1), (y0 + 1, x0, x1), (y1, x0, x1)], front=0.2, roundness=0.6, smooth=False), "base")
    for y in range(y0 + 2, y1, 2):
        L.set(box(x0 + 1, y, x1 - 1, y + 1).mask, SHADOW)
    for x in range(x0 + 1, x1, 2):
        L.dot(x, y1, "base", LIGHT, keep=False)


@part("weapon-glass-lamp", slot="weapon", pack="weapon-prop")
def glass_lamp(p, on):
    """A small glass lamp on a brass foot, its flame steady."""
    L = p["weapon"]
    h = Hand(on)
    L.put(box(h.n(-1), h.n(-4), h.n(3) + 1, h.n(-2), light=0.6), "brass")
    globe = ball(h.at(1.5, -7.5), h.r(3.4, 2.4), h.r(3.8, 2.6))
    L.put(globe, "sky", by=0.1)
    L.put(ball(h.at(1.5, -7.0), h.r(1.5, 1.0), h.r(2.0, 1.4)), "flame", by=0.2)
    L.dot(*_px(h.at(1.5, -7.5)), "flame", SHINE)
    L.put(box(h.n(0), h.n(-12), h.n(2) + 1, h.n(-11) + 1, light=0.6), "brass")


@part("weapon-oil-lamp", slot="weapon", pack="weapon-prop")
def oil_lamp(p, on):
    """A low brass oil lamp, a flame at its spout."""
    L = p["weapon"]
    h = Hand(on)
    L.put(ball(h.at(0.0, -5.0), h.r(5.0, 3.4), h.r(2.6, 1.8)), "brass")
    L.put(limb(h.at(3.5, -5.6), h.at(8.0, -7.0), [(0, h.r(1.4, 1.0)), (1, 0.6)]), "brass")
    L.put(limb(h.at(-4.5, -6.0), h.at(-6.8, -4.6), 0.6), "brass")
    L.put(box(h.n(-2), h.n(-3), h.n(2) + 1, h.n(-2) + 1, light=0.5), "brass")
    L.put(ball(h.at(8.6, -9.2), h.r(1.2, 1.0), h.r(1.8, 1.3)), "flame", by=0.2)
    L.dot(*_px(h.at(8.6, -9.0)), "flame", SHINE)


@part("weapon-ledger-pen", "weapon-sketchbook", slot="weapon", pack="weapon-prop")
def pen(p, on):
    """A pen, or a stick of charcoal, held to write."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    if p.id == "weapon-sketchbook":
        shaft(L, s.at(-2.5), s.at(s.length * 0.36), "tar", 0.7)
    else:
        shaft(L, s.at(-2.5), s.at(s.length * 0.5), "wood-dark", 0.55)
        L.dot(*_px(s.at(s.length * 0.5 + 0.6)), "brass", BASE, keep=False)
        L.dot(*_px(s.at(-3.2)), "steel", LIGHT)


@part("weapon-quill-letter", slot="weapon", pack="weapon-prop")
def quill(p, on):
    """A long white quill pen."""
    L = p["weapon"]
    s = spec(p.id, on)
    h = Hand(on)
    # Long enough to stand clear of the forearm it's held along, as the painted one does.
    reach = s.length * 0.66
    L.put(poly([s.at(reach * 0.35, -0.5), s.at(reach * 0.62, -2.4 * h.k), s.at(reach, -0.8), s.at(reach * 0.7, 2.0 * h.k), s.at(reach * 0.35, 0.5)], light=0.72), "white")
    shaft(L, s.at(-3.5), s.at(reach), "bone", 0.5)
    L.dot(*_px(s.at(-4.0)), "tar", BASE, keep=False)


def _book(L, h, centre, wide, tall, cover, lean=0.0):
    """A closed book held up: its cover, the pages' edge along one side, and the spine's shade."""
    cx, cy = centre
    x0, y0 = int(round(cx - wide * h.k / 2)), int(round(cy - tall * h.k / 2))
    x1, y1 = int(round(cx + wide * h.k / 2)), int(round(cy + tall * h.k / 2))
    L.put(lathe([(y0, x0, x1), (y1, x0, x1)], front=0.2, roundness=0.4, smooth=False), cover)
    L.put(box(x1 - 2, y0 + 1, x1, y1 - 1, light=0.74), "linen")
    L.set(box(x0, y0, x0 + 1, y1).mask, DEEP)
    L.set(box(x0, y1 - 1, x1, y1).mask, SHADOW)
    return x0, y0, x1, y1


@part("offhand-ledger-pen", "offhand-sketchbook", slot="offhand", pack="offhand-prop")
def book(p, on):
    """A thick leather-bound ledger with brass corners, or a sketchbook held closed."""
    L = p["offhand"]
    h = Hand(on)
    if p.id == "offhand-ledger-pen":
        x0, y0, x1, y1 = _book(L, h, h.at(0.0, -5.0), 11.0, 13.0, "leather-red")
        for x, y in ((x0 + 1, y0), (x0 + 1, y1 - 1)):
            L.dot(x, y, "brass", BASE)
        L.stroke([(x0 + 3, (y0 + y1) // 2 - 2), (x1 - 4, (y0 + y1) // 2 - 2)], "brass", SHADOW, over=True)
    else:
        x0, y0, x1, y1 = _book(L, h, h.at(3.5, -4.0), 13.0, 9.0, "leather-tan")
        L.stroke([(x0 + 2, y0 + 2), (x0 + 2, y1 - 3)], "leather-dark", BASE, over=True)


@part("weapon-map", slot="weapon", pack="weapon-prop")
def a_map(p, on):
    """A map held open: parchment curling at its ends, a route inked across it."""
    L = p["weapon"]
    h = Hand(on)
    f = _paper(L, h, h.at(1.0, -8.0), 10.0, 12.0, lean=0.12, material="parchment")
    found = f.box()
    if found:
        x0, y0, x1, y1 = found
        L.set(f.mask & (PY < y0 + 1.2), LIGHT)
        L.set(f.mask & (PY > y1 - 1.2), DEEP)
        L.stroke([(x0 + 2, y1 - 4), (x0 + 4, y0 + 5), (x1 - 3, y0 + 4)], "brown", SHADOW, over=True)
        L.dot(x1 - 3, y0 + 3, "gem-red", BASE)


@part("weapon-night-flowers", slot="weapon", pack="weapon-prop")
def night_flowers(p, on):
    """A bunch of night flowers: deep violet blooms with pale hearts."""
    L = p["weapon"]
    h = Hand(on)
    p.colour("nightbloom", "#5c48b8")
    for x in (-2.0, 0.5, 3.0):
        L.stroke([_px(h.at(0.5, 0.0)), _px(h.at(x, -8.0))], "moss", SHADOW)
    for x, y in ((-3.0, -9.5), (1.0, -11.5), (4.5, -9.0), (0.5, -7.5)):
        f = ball(h.at(x, y), h.r(2.2, 1.6))
        L.put(f, "nightbloom", by=0.05)
        L.dot(*_px(h.at(x, y)), "sky", LIGHT, keep=False)


@part("weapon-smoker", slot="weapon", pack="weapon-prop")
def smoker(p, on):
    """A tin beekeeper's smoker with its bellows, a wisp of smoke at the spout."""
    L = p["weapon"]
    h = Hand(on)
    p.colour("tin", "#a2a8ae", "metal")
    can = lathe([(h.n(-11), h.n(-2), h.n(3) + 1), (h.n(-3), h.n(-2), h.n(3) + 1)], front=0.2, roundness=0.85, smooth=False)
    L.put(can, "tin")
    L.put(poly([(h.n(-2), h.n(-11)), (h.n(1), h.n(-14)), (h.n(6), h.n(-15)), (h.n(4), h.n(-11))], light=0.66), "tin")
    L.put(poly([(h.n(-2), h.n(-10)), (h.n(-7), h.n(-8)), (h.n(-7), h.n(-3)), (h.n(-2), h.n(-4))], light=0.5), "leather")
    L.set(can.mask & edge(can.mask, "bottom"), DEEP)
    for x, y in ((7.5, -16.5), (9.0, -19.0)):
        a = _px(h.at(x, y))
        L.stroke([a, (a[0] + 1, a[1] - 1)], "white", SHADOW)


@part("weapon-spindle", slot="weapon", pack="weapon-prop")
def spindle(p, on):
    """A drop spindle hanging on its thread, wound with navy and gold."""
    L = p["weapon"]
    h = Hand(on)
    L.stroke([(0, 1), (0, h.n(13))], "navy", LIGHT)
    L.put(slab(h.at(0.5, 12.0), h.at(0.5, 25.0), 0.6, 0.5, light=0.6), "wood")
    L.put(ball(h.at(0.5, 17.0), h.r(2.2, 1.6), h.r(3.2, 2.2)), "navy")
    L.dot(*_px(h.at(0.5, 16.0)), "gold", BASE)
    L.dot(*_px(h.at(-0.5, 18.0)), "gold", BASE)
    L.put(box(h.n(-3), h.n(21), h.n(3) + 1, h.n(21) + 2, light=0.6), "wood-dark")
