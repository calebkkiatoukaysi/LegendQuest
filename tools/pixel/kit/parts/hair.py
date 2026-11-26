"""
The hairstyles: each drawn once on the grown head (head.Head), in the hair's ramp by role so the
game dyes it any hair colour, and worn by both bases (the woman's copy is the id and -f).

A style is a cap (cap(): which of the skull it covers, row by row, and how much it stands off it)
and whatever hangs or is tied (a tail, a bun, a braid: ordinary forms), lit as one mass, then a
shine band and a few locks drawn by hand. The hairline is what tells styles apart at this size, so
each style gives its own `front`: for each row down from the crown, the last pixel of forehead the
hair covers.
"""

from .. import canvas
from ..canvas import PX, PY, ball, limb, lathe
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part

np = canvas.np


def cap(head, front, nape=-4, puff=1, top=1, ear=True, back=None):
    """
    The hair on the skull as a mask. `front` maps a row to the last pixel across the hair covers
    (rows not named: the whole row down to the brow line, then only behind the ear). `nape` is the
    last row it covers at the back; `puff` how far it stands off the back of the skull and `top`
    off the crown; `ear` False covers the ear. `back` maps a row to the first pixel (to pull the
    back in, for hair drawn tight).
    """
    m = np.zeros((canvas.HEIGHT, canvas.WIDTH), bool)
    back = back or {}
    for y in range(head.top - top, nape + 1):
        row = head.row(max(y, head.top))
        if row is None:
            row = head.row(head.bottom)
        l, r = row
        if y < head.top:
            # Above the crown: the crown's row, narrowing as it rises.
            k = head.top - y
            l, r = l - 1 + (k - 1) * 2, r + 1 - (k - 1) * 2
            if l > r:
                continue
        else:
            l -= puff
            if y in front:
                r = front[y]
            elif y <= head.top + 2:
                r = r + (1 if top else 0)
            elif y < head.m["brow"]:
                r = r
            else:
                r = -5 if ear else -3
            if y > -5:
                # The nape tucks in under the skull.
                l = max(l, -7 + (y + 5))
        l = back.get(y, l)
        if l <= r:
            m[canvas.OY + y, canvas.OX + l:canvas.OX + r + 1] = True
    return m


def mass(mask, centre=(-1.5, -8.5), rx=9.0, ry=9.0):
    """A hair mask lit as one round mass about the skull."""
    f = ball(centre, rx, ry)
    f.mask = mask
    return f


def finish(L, lock_rows=(), shine=None):
    """The hand-drawn part: the under edge of the fringe and of the mass darkened, a few locks, and the shine band."""
    mask = L.of("hair")
    L.set(canvas.edge(mask, "bottom") & mask, SHADOW)
    for points in lock_rows:
        L.stroke(points, "hair", SHADOW, over=True)
    if shine:
        for points in shine:
            L.stroke(points, "hair", LIGHT, over=True)


# The usual hairlines, by row: the crown rows cover everything; these say where the forehead shows.
SHORT = {-11: 5, -10: 2, -9: -2, -8: -3, -7: -3}
MESSY = {-11: 6, -10: 4, -9: 0, -8: -3, -7: -3}
SWEPT = {-11: 4, -10: 1, -9: -2, -8: -3, -7: -3}
HIGH = {-12: 5, -11: 2, -10: -1, -9: -2, -8: -3, -7: -3}
FRINGE = {-11: 6, -10: 5, -9: 4, -8: -3, -7: -3}
SOFT = {-11: 5, -10: 3, -9: -1, -8: -2, -7: -3, -6: -3}


def _tail(L, a, b, r0, r1, by=0.0):
    L.put(limb(a, b, [(0.0, r0), (1.0, r1)]), "hair", by=by)


def _draw(p, head, front, nape=-4, puff=1, top=1, ear=True, locks=(), shine=None, back=None, by=0.0):
    L = p["head"]
    L.put(mass(cap(head, front, nape, puff, top, ear, back)), "hair", by=by)
    return L


@part("hair-01", "hair-01-f", slot="helm", pack="hair")
def buzz(p, head):
    """BUZZ: a shadow of stubble close to the skull."""
    L = _draw(p, head, SHORT, nape=-5, puff=0, top=0, by=-0.12)
    finish(L)


@part("hair-02", "hair-02-f", slot="helm", pack="hair")
def crop(p, head):
    """CROP: short and neat."""
    L = _draw(p, head, SHORT, nape=-4, puff=1, top=1)
    finish(L, shine=[[(-3, -13), (1, -13)]])


@part("hair-03", "hair-03-f", slot="helm", pack="hair")
def short_messy(p, head):
    """SHORT AND MESSY: a tousled fringe over the brow and tufts at the crown and the back."""
    L = _draw(p, head, MESSY, nape=-3, puff=1, top=1)
    # Tufts: breaking the outline at the crown and the back, and locks falling over the forehead.
    L.dots([(-2, -16), (-1, -16), (3, -15), (-8, -13), (-9, -8), (-8, -3)], "hair", BASE, keep=False)
    L.dots([(5, -10), (2, -9), (3, -9)], "hair", SHADOW, keep=False)
    L.erase(canvas.box(3, -10, 4, -9).mask)
    finish(L, lock_rows=[[(-4, -12), (-6, -9)], [(0, -13), (2, -11)]], shine=[[(-4, -14), (0, -14)], [(-5, -13), (-4, -13)]])


@part("hair-04", "hair-04-f", slot="helm", pack="hair")
def short_curls(p, head):
    """SHORT CURLS: a tight cap of curls, its edge scalloped."""
    L = _draw(p, head, MESSY, nape=-4, puff=1, top=1)
    for x, y in [(-6, -15), (-2, -16), (2, -16), (5, -14), (-9, -11), (-9, -7), (6, -12), (-8, -4)]:
        L.dot(x, y, "hair", BASE, keep=False)
        L.dot(x + 1, y, "hair", BASE, keep=False)
    # Curls: little hooks of shade and light across the mass.
    for x, y in [(-5, -12), (-1, -13), (3, -12), (-6, -8), (-3, -10), (1, -11)]:
        L.set(canvas.box(x, y, x + 2, y + 1).mask, SHADOW)
        L.set(canvas.box(x, y - 1, x + 1, y).mask, LIGHT)
    finish(L)


@part("hair-05", "hair-05-f", slot="helm", pack="hair")
def side_parting(p, head):
    """SIDE PARTING: combed across from a parting over the near eye."""
    L = _draw(p, head, SWEPT, nape=-4, puff=1, top=1)
    finish(L, lock_rows=[[(-1, -14), (-2, -11)]], shine=[[(0, -13), (3, -13)], [(-6, -12), (-4, -13)]])


@part("hair-06", "hair-06-f", slot="helm", pack="hair")
def slicked_back(p, head):
    """SLICKED BACK: off a high forehead, flat to the skull."""
    L = _draw(p, head, HIGH, nape=-3, puff=1, top=0)
    finish(L, lock_rows=[[(1, -13), (-5, -12)], [(0, -11), (-6, -9)]], shine=[[(-2, -13), (2, -14)]])


@part("hair-11", "hair-11-f", slot="helm", pack="hair")
def bald_crown(p, head):
    """BALD CROWN: only a band round the back and the sides."""
    L = p["head"]
    m = cap(head, {-9: -2, -8: -3, -7: -3}, nape=-4, puff=1, top=0)
    m &= PY > -10
    L.put(mass(m), "hair")
    finish(L)


@part("hair-22", "hair-22-f", slot="helm", pack="hair")
def short_tail(p, head):
    """SHORT TAIL: drawn back into a short tail at the nape, a soft fringe left loose."""
    L = p["head"]
    _tail(L, (-7, -6), (-10, 1), 2.0, 1.0, by=-0.06)
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=1)), "hair")
    L.dots([(4, -9), (5, -9), (-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(0, -13), (-6, -10)], [(-8, -6), (-8, -5)]], shine=[[(-4, -14), (1, -14)]])
    L.dot(-8, -6, "leather", BASE)


@part("hair-26", "hair-26-f", slot="helm", pack="hair")
def pulled_back(p, head):
    """PULLED BACK TIGHT: scraped back to a small knot."""
    L = p["head"]
    L.put(ball((-8.5, -7.5), 2.2), "hair", by=-0.05)
    L.put(mass(cap(head, HIGH, nape=-5, puff=0, top=0)), "hair")
    finish(L, lock_rows=[[(2, -12), (-5, -10)]], shine=[[(-3, -13), (1, -13)]])


@part("hair-31", "hair-31-f", slot="helm", pack="hair")
def high_ponytail(p, head):
    """HIGH PONYTAIL: tied high at the back, the tail swinging down past the shoulder."""
    L = p["head"]
    # The tail: up from the tie, over, and down the back.
    L.put(limb((-7, -13), (-11, -10), [(0, 1.8), (1, 2.6)]), "hair")
    L.put(limb((-11, -10), (-12, -1), [(0, 2.6), (0.6, 2.2), (1, 1.0)]), "hair", by=-0.05)
    L.put(limb((-12, -1), (-10.5, 5), [(0, 1.2), (1, 0.5)]), "hair", by=-0.1)
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=1)), "hair")
    L.dots([(4, -9), (-3, -6), (-3, -5), (-3, -4)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-5, -12)], [(-11, -8), (-12, -3)]], shine=[[(-3, -14), (1, -14)], [(-12, -9), (-13, -6)]])
    L.dot(-8, -13, "crimson", BASE)
    L.dot(-8, -12, "crimson", SHADOW)


@part("hair-33", "hair-33-f", slot="helm", pack="hair")
def shoulder_braid(p, head):
    """SHOULDER BRAID: one thick braid brought forward over the near shoulder."""
    L = p["head"]
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1, ear=False)), "hair")
    # The braid: fat plaits stepping down, each lit on top and shaded under.
    x, y = -5, -4
    for i in range(6):
        w = 3 if i < 4 else 2
        L.put(canvas.box(x, y, x + w, y + 2), "hair", light=0.62)
        L.set(canvas.box(x, y + 1, x + w, y + 2).mask, SHADOW)
        L.dot(x + (i % 2) * (w - 1), y, "hair", LIGHT, keep=False)
        y += 2
        x += 1 if i in (1, 3) else 0
    L.dot(x, y, "hair", BASE, keep=False)
    L.dot(x, y - 1, "leather", BASE)
    L.dot(x + 1, y - 1, "leather", BASE)
    L.dots([(4, -9), (5, -10)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-5, -11)]], shine=[[(-4, -14), (1, -14)]])


@part("hair-38", "hair-38-f", slot="helm", pack="hair")
def messy_bun(p, head):
    """MESSY BUN: piled up loosely at the back of the crown, strands escaping."""
    L = p["head"]
    L.put(ball((-7.0, -13.0), 3.3, 3.0), "hair")
    L.dots([(-11, -14), (-7, -17), (-10, -11)], "hair", BASE, keep=False)
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1)), "hair")
    L.dots([(4, -9), (-3, -6), (-3, -5), (-8, -3)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-4, -11)], [(-8, -12), (-6, -11)]], shine=[[(-3, -14), (1, -14)], [(-8, -15), (-6, -15)]])


@part("hair-09", "hair-09-f", "hair-42", "hair-42-f", slot="helm", pack="hair")
def topknot(p, head):
    """SHORT TOPKNOT / WARRIOR'S TOPKNOT: the sides close, the top tied up in a knot (the warrior's with a tail from it)."""
    L = p["head"]
    L.put(ball((-3.0, -16.0), 2.2), "hair")
    if p.id.startswith("hair-42"):
        L.put(limb((-4, -16), (-9, -11), [(0, 1.4), (1, 0.8)]), "hair", by=-0.05)
    L.put(mass(cap(head, HIGH, nape=-5, puff=0, top=0)), "hair", by=-0.08)
    finish(L, shine=[[(-4, -17), (-3, -17)]])
    L.dot(-3, -14, "leather-red" if p.id.startswith("hair-42") else "leather", BASE)
    L.dot(-2, -14, "leather-red" if p.id.startswith("hair-42") else "leather", BASE)
