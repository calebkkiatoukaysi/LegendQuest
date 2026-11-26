"""
The hairstyles: each drawn once on the grown head (head.Head), in the hair's ramp by role so the
game dyes it any hair colour, and worn by both bases (the woman's copy is the id and -f).

A style is a cap (cap(): which of the skull it covers, row by row, and how much it stands off it)
and whatever hangs or is tied (a fall, a tail, a bun, a braid: ordinary forms), lit as one mass,
then a shine band and a few locks drawn by hand. The hairline is what tells styles apart at this
size, so each style gives its own `front`: for each row down from the crown, the last pixel of
forehead the hair covers. The back of the head is on the left (the figure faces right), so what
hangs, hangs at x -9 to -3 and falls over the near shoulder.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, limb, lathe, poly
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
PART = {-11: 5, -10: 3, -9: 0, -8: -2, -7: -2, -6: -2}
BALDING = {-14: -1, -13: -1, -12: -2, -11: -3, -10: -3, -9: -3, -8: -4, -7: -4}
SHAVED = {-11: 4, -10: 1, -9: -2, -8: -3, -7: -3}


def _tail(L, a, b, r0, r1, by=0.0):
    L.put(limb(a, b, [(0.0, r0), (1.0, r1)]), "hair", by=by)


def _draw(p, head, front, nape=-4, puff=1, top=1, ear=True, locks=(), shine=None, back=None, by=0.0):
    L = p["head"]
    L.put(mass(cap(head, front, nape, puff, top, ear, back)), "hair", by=by)
    return L


def fall(L, to, left=-9.0, right=-3.0, top=-7.0, taper=0.4, wave=0.0, flare=0.0, by=-0.06, lean=0.0):
    """
    Hair hanging down the back from `top` to the height `to`: so wide at the top, narrowing by
    `taper` of its width at the end, bellying out by `flare`, snaking by `wave`, and drifting
    `lean` pixels to the right by its end (hair brought forward over the shoulder).
    """
    n = max(3, int((to - top) / 2.0))
    rows = []
    for i in range(n + 1):
        t = i / n
        y = top + (to - top) * t
        w = wave * math.sin(t * math.pi * 2.3 + 0.5) + lean * t
        narrow = taper * (right - left) * 0.5 * t * t
        rows.append((y, left - flare * math.sin(t * math.pi * 0.85) + w + narrow * 0.7, right + flare * 0.35 * math.sin(t * math.pi) + w - narrow * 0.3))
    f = lathe(rows, front=0.25, roundness=0.85, slope=0.5)
    L.put(f, "hair", by=by)
    return f


def lock(L, to, x0=-3, x1=-1, top=-9, by=0.0):
    """The lock that hangs in front of the ear, framing the face: columns x0 to x1 (the last left out) down to `to`."""
    f = box(x0, top, x1, to + 1, light=0.6 + by)
    L.put(f, "hair")
    return f


def strands(L, form, every=3, start=0.12, tone=SHADOW):
    """Strands down something that hangs: every so many pixels across, a column a tone darker."""
    found = form.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    for x in range(x0 + 1, x1 - 1, every):
        L.set(form.mask & (np.floor(PX) == x) & (form.t > start) & (np.floor(PY).astype(int) % 5 != 0), tone)


def curls(L, mask, step=3):
    """Curls across a mass: little hooks, a lit pixel over two in shade, staggered row by row."""
    found = canvas.mask_box(mask)
    if not found:
        return
    x0, y0, x1, y1 = found
    for j, y in enumerate(range(y0 + 1, y1, 3)):
        for i, x in enumerate(range(x0 + (j % 2) * (step // 2 + 1), x1, step + 1)):
            L.set(box(x, y, x + 2, y + 1).mask & mask, SHADOW)
            L.set(box(x + 1, y + 1, x + 2, y + 2).mask & mask, SHADOW)
            if (i + j) % 2 == 0:
                L.set(box(x, y - 1, x + 2, y).mask & mask, LIGHT)


def bumps(L, mask, sides="left top"):
    """A scalloped edge, for curls: pixels stood out from the mass's outline in twos."""
    found = canvas.mask_box(mask)
    if not found:
        return
    x0, y0, x1, y1 = found
    if "left" in sides:
        for y in range(y0, y1):
            xs = np.flatnonzero(mask[canvas.OY + y])
            if xs.size and y % 3 != 0:
                L.dot(int(xs[0]) - canvas.OX - 1, y, "hair", BASE, keep=False)
    if "top" in sides:
        for x in range(x0, x1):
            ys = np.flatnonzero(mask[:, canvas.OX + x])
            if ys.size and x % 3 != 0:
                L.dot(x, int(ys[0]) - canvas.OY - 1, "hair", BASE, keep=False)
    if "bottom" in sides:
        for x in range(x0, x1):
            ys = np.flatnonzero(mask[:, canvas.OX + x])
            if ys.size and x % 3 != 0:
                L.dot(x, int(ys[-1]) - canvas.OY + 1, "hair", SHADOW, keep=False)


def jag(L, mask, every=2):
    """A choppy end: every other pixel of the bottom edge cut away."""
    bottom = canvas.edge(mask, "bottom") & mask
    L.erase(bottom & (np.floor(PX).astype(int) % every == 0))


def braid(L, x, y, n, w=3, drift=(), light=0.62, tie="leather", taper=None):
    """A braid hanging from (x, y): `n` plaits two pixels tall, each lit on top and shaded under, stepping right at the plaits in `drift`."""
    taper = n - 2 if taper is None else taper
    for i in range(n):
        ww = w if i < taper else max(2, w - 1)
        L.put(box(x, y, x + ww, y + 2), "hair", light=light)
        L.set(box(x, y + 1, x + ww, y + 2).mask, SHADOW)
        L.dot(x + (i % 2) * (ww - 1), y, "hair", LIGHT, keep=False)
        y += 2
        x += 1 if i in drift else -1 if -i in drift and i else 0
    L.dot(x, y + 1, "hair", BASE, keep=False)
    if tie:
        L.dot(x, y, tie, BASE)
        L.dot(x + 1, y, tie, BASE)
    else:
        L.dot(x, y, "hair", SHADOW, keep=False)
    return x, y


# --- short ------------------------------------------------------------------------------------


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
    m = L.of("hair")
    bumps(L, m)
    L.dots([(6, -12), (6, -11), (4, -9)], "hair", BASE, keep=False)
    curls(L, m)
    finish(L)


@part("hair-05", "hair-05-f", slot="helm", pack="hair")
def side_parting(p, head):
    """SIDE PARTING: combed across from a parting over the near eye."""
    L = _draw(p, head, SWEPT, nape=-4, puff=1, top=1)
    L.dots([(5, -11), (5, -10)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(-1, -14), (-2, -11)]], shine=[[(0, -13), (3, -13)], [(-6, -12), (-4, -13)]])


@part("hair-06", "hair-06-f", slot="helm", pack="hair")
def slicked_back(p, head):
    """SLICKED BACK: off a high forehead, flat to the skull."""
    L = _draw(p, head, HIGH, nape=-3, puff=1, top=0)
    finish(L, lock_rows=[[(1, -13), (-5, -12)], [(0, -11), (-6, -9)]], shine=[[(-2, -13), (2, -14)]])


@part("hair-07", "hair-07-f", slot="helm", pack="hair")
def undercut(p, head):
    """UNDERCUT: the sides and back shaved to a shadow, the top left long and flopped forward."""
    L = p["head"]
    L.put(mass(cap(head, SHAVED, nape=-5, puff=0, top=0)), "hair", by=-0.2)
    top = cap(head, {-12: 6, -11: 6, -10: 5}, nape=-10, puff=1, top=2) & (PY < -10 + (PX + 8) * 0.12)
    L.put(mass(top), "hair", by=0.04)
    L.dots([(6, -10), (5, -9), (4, -9)], "hair", BASE, keep=False)
    L.set(canvas.edge(top, "bottom") & top, SHADOW)
    finish(L, lock_rows=[[(-3, -15), (2, -12)]], shine=[[(-4, -15), (1, -15)], [(2, -14), (4, -13)]])


@part("hair-08", "hair-08-f", slot="helm", pack="hair")
def spiky(p, head):
    """SPIKY: short, and standing up in spikes all over the crown."""
    L = p["head"]
    for tip, a, b in (((-7, -18), (-8, -13), (-4, -14)), ((-3, -19), (-5, -14), (-1, -14)), ((1, -19), (-1, -14), (3, -14)),
                      ((5, -17), (2, -14), (5, -12)), ((-11, -14), (-8, -12), (-8, -9)), ((-11, -8), (-8, -9), (-8, -5)), ((8, -13), (4, -12), (5, -10))):
        L.put(poly([a, (tip[0] + 0.5, tip[1] + 0.5), b], light=0.66), "hair")
    L.put(mass(cap(head, MESSY, nape=-4, puff=1, top=1)), "hair")
    finish(L, lock_rows=[[(-5, -14), (-4, -12)], [(-1, -14), (0, -12)], [(3, -13), (3, -12)]], shine=[[(-6, -16), (-6, -15)], [(-3, -17), (-3, -15)], [(1, -17), (1, -15)]])


@part("hair-09", "hair-09-f", "hair-42", "hair-42-f", slot="helm", pack="hair")
def topknot(p, head):
    """SHORT TOPKNOT / WARRIOR'S TOPKNOT: the sides close, the top tied up in a knot (the warrior's with a tail from it)."""
    L = p["head"]
    warrior = p.id.startswith("hair-42")
    if warrior:
        L.put(limb((-4, -17), (-10, -14), [(0, 1.5), (1, 1.9)]), "hair", by=-0.04)
        L.put(limb((-10, -14), (-11, -6), [(0, 1.9), (1, 0.7)]), "hair", by=-0.08)
        L.put(ball((-3.0, -16.5), 2.4), "hair")
    else:
        L.put(ball((-3.0, -16.0), 2.2), "hair")
    L.put(mass(cap(head, HIGH, nape=-5, puff=0, top=0)), "hair", by=-0.08)
    finish(L, shine=[[(-4, -17), (-3, -17)]])
    L.dot(-3, -14, "leather-red" if warrior else "leather", BASE)
    L.dot(-2, -14, "leather-red" if warrior else "leather", BASE)


@part("hair-10", "hair-10-f", slot="helm", pack="hair")
def receding(p, head):
    """RECEDING: gone from the brow and the temples, still full at the back."""
    L = _draw(p, head, {-13: 2, -12: 0, -11: -2, -10: -3, -9: -3, -8: -4, -7: -4}, nape=-3, puff=1, top=1)
    L.erase(canvas.box(2, -15, 5, -13).mask)
    finish(L, lock_rows=[[(-2, -14), (-6, -11)]], shine=[[(-4, -14), (-2, -15)]])


@part("hair-11", "hair-11-f", slot="helm", pack="hair")
def bald_crown(p, head):
    """BALD CROWN: only a band round the back and the sides."""
    L = p["head"]
    m = cap(head, {-9: -2, -8: -3, -7: -3}, nape=-4, puff=1, top=0)
    m &= PY > -10
    L.put(mass(m), "hair")
    finish(L)


@part("hair-12", "hair-12-f", slot="helm", pack="hair")
def bald_wisps(p, head):
    """BALD WITH WISPS: a bare head with a few thin wisps over the ear and at the back."""
    L = p["head"]
    # Two thin strands combed over the ear and a tuft at the nape; the crown is bare.
    L.stroke([(-8, -8), (-5, -8)], "hair", BASE)
    L.stroke([(-8, -6), (-6, -6)], "hair", BASE)
    L.stroke([(-7, -5), (-6, -4)], "hair", SHADOW)
    L.dots([(-9, -7), (-4, -9)], "hair", BASE, keep=False)
    L.dots([(-3, -15), (-1, -15)], "hair", LIGHT, keep=False)


@part("hair-13", "hair-13-f", slot="helm", pack="hair")
def pixie(p, head):
    """PIXIE CUT: short all over, a long fringe swept across the brow, wisps before the ear."""
    L = _draw(p, head, {-11: 6, -10: 5, -9: 3, -8: -2, -7: -2}, nape=-5, puff=1, top=1)
    L.erase(canvas.box(0, -9, 2, -8).mask)
    L.dots([(-2, -6), (4, -8)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(-3, -14), (3, -10)], [(-6, -12), (-1, -10)]], shine=[[(-3, -15), (1, -14)], [(2, -13), (4, -12)]])


@part("hair-14", "hair-14-f", slot="helm", pack="hair")
def mop(p, head):
    """MOP: a thick, shaggy mop down to the eyes and over the ears."""
    L = _draw(p, head, {-11: 6, -10: 6, -9: 5, -8: 3, -7: -2, -6: -2, -5: -3}, nape=-3, puff=2, top=2, ear=False)
    L.erase(canvas.box(-1, -8, 0, -7).mask | canvas.box(2, -8, 3, -7).mask)
    L.dots([(-10, -6), (-9, -3), (-4, -17), (2, -17)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(-2, -15), (-4, -10)], [(2, -15), (3, -10)], [(-7, -13), (-8, -8)]], shine=[[(-5, -16), (1, -16)]])


@part("hair-15", "hair-15-f", slot="helm", pack="hair")
def fringed_bob(p, head):
    """FRINGED BOB: cut straight at the jaw, a straight fringe to the brows."""
    L = p["head"]
    f = fall(L, -1, left=-9, right=-3, top=-8, taper=0.0, by=-0.04)
    lock(L, -2, -3, -1, -10)
    L.put(mass(cap(head, {-11: 6, -10: 6, -9: 5}, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.erase(canvas.box(-1, -9, 6, -8).mask)
    L.put(canvas.box(-1, -10, 6, -9, light=0.5), "hair")
    finish(L, lock_rows=[[(-6, -10), (-6, -3)], [(-2, -9), (-2, -3)]], shine=[[(-6, -14), (2, -14)]])


@part("hair-16", "hair-16-f", slot="helm", pack="hair")
def choppy(p, head):
    """CHOPPY CUT: jaw length, hacked into uneven ends, the fringe swept to one side."""
    L = p["head"]
    f = fall(L, 1, left=-9, right=-3, top=-8, taper=0.0, by=-0.04)
    jag(L, f.mask)
    lock(L, -3, -3, -1, -10)
    L.dot(-2, -2, "hair", SHADOW, keep=False)
    L.put(mass(cap(head, {-11: 6, -10: 4, -9: 1}, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dots([(5, -10), (-10, -4), (-10, -1)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(-1, -14), (2, -10)], [(-7, -9), (-7, -2)]], shine=[[(-5, -14), (-1, -15)]])


@part("hair-17", "hair-17-f", slot="helm", pack="hair")
def shaggy(p, head):
    """SHAGGY: layered and unkempt down to the collar, tufts every way."""
    L = p["head"]
    f = fall(L, 3, left=-9, right=-4, top=-8, taper=0.2, flare=1.0, by=-0.05)
    jag(L, f.mask, 3)
    L.put(mass(cap(head, MESSY, nape=-4, puff=2, top=1)), "hair")
    L.dots([(-3, -16), (2, -16), (-10, -12), (-11, -7), (-11, -2), (-10, 3), (5, -10), (-2, -7), (-2, -6)], "hair", BASE, keep=False)
    L.dots([(2, -9), (3, -9)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(-4, -13), (-6, -9)], [(0, -13), (2, -11)], [(-8, -6), (-7, 0)], [(-6, -4), (-5, 1)]], shine=[[(-5, -14), (-1, -14)]])


@part("hair-18", "hair-18-f", slot="helm", pack="hair")
def wavy_jaw(p, head):
    """WAVY TO THE JAW: soft waves ending at the jaw."""
    L = p["head"]
    f = fall(L, 0, left=-9, right=-3, top=-8, taper=0.1, wave=1.0, flare=1.2, by=-0.04)
    lock(L, -4, -3, -1, -9)
    L.dot(-1, -3, "hair", SHADOW, keep=False)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dots([(4, -10), (-11, -5), (-10, -1)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(1, -13), (-4, -11)], [(-8, -9), (-9, -6), (-7, -3)], [(-5, -8), (-6, -5), (-5, -2)]], shine=[[(-5, -14), (0, -14)], [(-9, -8), (-10, -6)]])


@part("hair-19", "hair-19-f", slot="helm", pack="hair")
def shoulder_curls(p, head):
    """SHOULDER CURLS: a mass of curls to the shoulders."""
    L = p["head"]
    f = fall(L, 4, left=-10, right=-3, top=-9, taper=0.0, flare=1.6, by=-0.03)
    lock(L, -2, -3, -1, -9)
    L.put(mass(cap(head, PART, nape=-5, puff=2, top=1, ear=False)), "hair")
    m = L.of("hair")
    bumps(L, m, "left top bottom")
    L.dots([(4, -10), (5, -11)], "hair", BASE, keep=False)
    curls(L, m)
    finish(L)


@part("hair-20", "hair-20-f", slot="helm", pack="hair")
def afro(p, head):
    """AFRO: a full round cloud of tight curls."""
    L = p["head"]
    f = ball((-2.0, -10.5), 9.6, 8.8)
    f.mask &= ((PY < -9) | (PX < -2)) & (PY < -1 - np.clip(PX + 9, 0, 3))
    # The hairline: a low arc over the brow.
    f.mask &= ~((PY >= -11) & (PX > 1 - (PY + 11) * 3))
    L.put(f, "hair")
    m = L.of("hair")
    curls(L, m, 2)
    finish(L)


@part("hair-21", "hair-21-f", slot="helm", pack="hair")
def straight_shoulders(p, head):
    """STRAIGHT TO THE SHOULDERS: parted in the middle and hanging straight."""
    L = p["head"]
    f = fall(L, 5, left=-9, right=-3, top=-8, taper=0.15, by=-0.05)
    lk = lock(L, 2, -3, -1, -10)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dot(4, -10, "hair", SHADOW, keep=False)
    strands(L, f, 3)
    finish(L, lock_rows=[[(1, -13), (-3, -10)], [(-2, -8), (-2, 1)]], shine=[[(-6, -14), (0, -14)], [(-8, -9), (-8, -5)]])


@part("hair-22", "hair-22-f", slot="helm", pack="hair")
def short_tail(p, head):
    """SHORT TAIL: drawn back into a short tail at the nape, a soft fringe left loose."""
    L = p["head"]
    _tail(L, (-7, -6), (-10, 1), 2.0, 1.0, by=-0.06)
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=1)), "hair")
    L.dots([(4, -9), (5, -9), (-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(0, -13), (-6, -10)], [(-8, -6), (-8, -5)]], shine=[[(-4, -14), (1, -14)]])
    L.dot(-8, -6, "leather", BASE)


@part("hair-23", "hair-23-f", slot="helm", pack="hair")
def windswept(p, head):
    """WINDSWEPT: blown back off the face, the ends streaming out behind."""
    L = p["head"]
    for a, b, r in (((-6, -13), (-13, -14), 1.7), ((-7, -10), (-13, -10), 1.8), ((-7, -7), (-12, -6), 1.6), ((-6, -4), (-10, -2), 1.2)):
        L.put(limb(a, b, [(0, r), (1, 0.5)]), "hair", by=-0.04)
    L.put(mass(cap(head, HIGH, nape=-4, puff=1, top=2)), "hair")
    L.dots([(5, -13), (6, -13)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(3, -14), (-6, -13)], [(1, -12), (-7, -10)], [(-2, -10), (-8, -7)]], shine=[[(-3, -16), (2, -15)], [(-10, -14), (-12, -14)]])


@part("hair-24", "hair-24-f", slot="helm", pack="hair")
def swept_back(p, head):
    """SWEPT BACK: thick hair combed back from the brow in a wave, to the collar."""
    L = p["head"]
    fall(L, 1, left=-9, right=-5, top=-7, taper=0.3, by=-0.06)
    L.put(mass(cap(head, HIGH, nape=-4, puff=2, top=2)), "hair")
    L.dots([(5, -13), (6, -12), (5, -14)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(4, -14), (-3, -15), (-8, -12)], [(2, -12), (-5, -11), (-9, -7)], [(-3, -9), (-8, -4)]], shine=[[(-2, -16), (3, -15)], [(-7, -14), (-9, -11)]])


@part("hair-25", "hair-25-f", slot="helm", pack="hair")
def half_up(p, head):
    """HALF-UP KNOT: the top tied back in a small knot, the rest loose to the shoulders."""
    L = p["head"]
    f = fall(L, 5, left=-9, right=-3, top=-8, taper=0.45, wave=0.5, by=-0.06)
    L.put(ball((-8.0, -12.5), 2.3), "hair", by=0.02)
    lock(L, -1, -3, -2, -9)
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=1, ear=False)), "hair")
    strands(L, f, 3)
    finish(L, lock_rows=[[(1, -13), (-6, -12)], [(-1, -11), (-6, -11)]], shine=[[(-3, -14), (1, -14)], [(-9, -14), (-8, -14)]])
    L.dot(-6, -12, "leather", BASE)


@part("hair-26", "hair-26-f", slot="helm", pack="hair")
def pulled_back(p, head):
    """PULLED BACK TIGHT: scraped back to a small knot."""
    L = p["head"]
    L.put(ball((-8.5, -7.5), 2.2), "hair", by=-0.05)
    L.put(mass(cap(head, HIGH, nape=-5, puff=0, top=0)), "hair")
    finish(L, lock_rows=[[(2, -12), (-5, -10)]], shine=[[(-3, -13), (1, -13)]])


# --- long -------------------------------------------------------------------------------------


@part("hair-27", "hair-27-f", slot="helm", pack="hair")
def long_straight(p, head):
    """LONG AND STRAIGHT: a smooth sheet down the back."""
    L = p["head"]
    f = fall(L, 15, left=-9, right=-3, top=-8, taper=0.6, by=-0.05)
    lock(L, 4, -3, -1, -10)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dot(4, -10, "hair", SHADOW, keep=False)
    strands(L, f, 3)
    finish(L, lock_rows=[[(1, -13), (-3, -10)], [(-2, -8), (-2, 3)]], shine=[[(-6, -14), (0, -14)], [(-8, -9), (-8, -3)]])


@part("hair-28", "hair-28-f", slot="helm", pack="hair")
def over_one_shoulder(p, head):
    """LONG, OVER ONE SHOULDER: gathered and brought forward over the near shoulder."""
    L = p["head"]
    f = fall(L, 13, left=-8, right=-3, top=-6, taper=0.5, lean=3.0, by=-0.02)
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1, ear=False)), "hair")
    L.dots([(4, -9), (-2, -5), (-2, -4)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-5, -11)], [(-6, -4), (-4, 4), (-3, 10)], [(-4, -3), (-2, 5)]], shine=[[(-5, -14), (0, -14)], [(-7, -3), (-5, 3)]])


@part("hair-29", "hair-29-f", slot="helm", pack="hair")
def long_wavy(p, head):
    """LONG AND WAVY: loose waves down past the shoulders."""
    L = p["head"]
    f = fall(L, 13, left=-9, right=-3, top=-8, taper=0.3, wave=1.3, flare=1.0, by=-0.05)
    lock(L, 0, -3, -1, -9)
    L.dots([(-1, 1), (-2, 2), (-2, 3)], "hair", BASE, keep=False)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dot(4, -10, "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-4, -11)], [(-7, -6), (-9, -2), (-7, 2), (-8, 6), (-6, 10)], [(-5, -6), (-6, -2), (-4, 2), (-5, 6), (-4, 10)]],
           shine=[[(-5, -14), (0, -14)], [(-10, -5), (-10, -3)], [(-9, 3), (-9, 5)]])


@part("hair-30", "hair-30-f", slot="helm", pack="hair")
def long_curls(p, head):
    """LONG CURLS: ringlets tumbling down past the shoulders."""
    L = p["head"]
    f = fall(L, 12, left=-10, right=-3, top=-9, taper=0.1, flare=2.0, by=-0.03)
    lock(L, 1, -3, -1, -9)
    L.put(mass(cap(head, PART, nape=-5, puff=2, top=1, ear=False)), "hair")
    m = L.of("hair")
    bumps(L, m, "left top bottom")
    L.dots([(4, -10), (5, -11)], "hair", BASE, keep=False)
    curls(L, m)
    finish(L)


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


@part("hair-32", "hair-32-f", slot="helm", pack="hair")
def low_tail(p, head):
    """LOW TAIL: tied at the nape, a long tail down the back."""
    L = p["head"]
    L.put(limb((-7.5, -3), (-9, 4), [(0, 1.5), (0.4, 2.0), (1, 1.6)]), "hair", by=-0.05)
    L.put(limb((-9, 4), (-8, 12), [(0, 1.6), (1, 0.5)]), "hair", by=-0.08)
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1)), "hair")
    L.dots([(4, -9), (-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-6, -9)], [(-9, 0), (-9, 8)]], shine=[[(-4, -14), (1, -14)], [(-10, 1), (-10, 4)]])
    L.dot(-8, -3, "leather", BASE)
    L.dot(-7, -3, "leather", SHADOW)


@part("hair-33", "hair-33-f", slot="helm", pack="hair")
def shoulder_braid(p, head):
    """SHOULDER BRAID: one thick braid brought forward over the near shoulder."""
    L = p["head"]
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1, ear=False)), "hair")
    braid(L, -5, -4, 6, 3, drift=(1, 3), taper=4)
    L.dots([(4, -9), (5, -10)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-5, -11)]], shine=[[(-4, -14), (1, -14)]])


@part("hair-34", "hair-34-f", slot="helm", pack="hair")
def back_braid(p, head):
    """BACK BRAID: one long braid straight down the back."""
    L = p["head"]
    L.put(mass(cap(head, HIGH, nape=-4, puff=1, top=1)), "hair")
    braid(L, -9, -4, 9, 3, taper=6)
    L.dots([(-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(2, -13), (-6, -9)], [(-1, -11), (-7, -6)]], shine=[[(-4, -14), (1, -14)]])


@part("hair-35", "hair-35-f", slot="helm", pack="hair")
def two_plaits(p, head):
    """TWO PLAITS: parted in the middle, a plait over each shoulder."""
    L = p["head"]
    braid(L, 3, 1, 4, 2, light=0.42, taper=9)
    L.put(mass(cap(head, PART, nape=-4, puff=1, top=1, ear=False)), "hair")
    braid(L, -6, -4, 7, 3, taper=5)
    L.dot(4, -10, "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -14), (0, -11)], [(-1, -12), (-5, -8)]], shine=[[(-5, -14), (-1, -14)]])


@part("hair-36", "hair-36-f", slot="helm", pack="hair")
def two_bunches(p, head):
    """TWO BUNCHES: tied in a bunch at each side, sticking out."""
    L = p["head"]
    L.put(ball((5.5, -13.5), 1.7), "hair", by=-0.16)
    L.put(limb((-9, -7), (-12, -4), [(0, 2.0), (0.5, 2.6), (1, 1.4)]), "hair", by=-0.02)
    L.put(limb((-12, -4), (-12.5, 0), [(0, 1.5), (1, 0.5)]), "hair", by=-0.06)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1)), "hair")
    L.dots([(4, -10), (-3, -6)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -14), (0, -11)], [(-1, -12), (-7, -9)]], shine=[[(-5, -14), (-1, -14)], [(-12, -8), (-11, -9)]])
    L.dot(-9, -8, "crimson", BASE)
    L.dot(-9, -7, "crimson", SHADOW)


@part("hair-37", "hair-37-f", slot="helm", pack="hair")
def low_bun(p, head):
    """LOW BUN: drawn back smooth into a bun at the nape."""
    L = p["head"]
    L.put(ball((-8.0, -4.0), 2.9), "hair", by=-0.03)
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=0)), "hair")
    L.dots([(-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(2, -12), (-6, -8)], [(-9, -5), (-7, -3)]], shine=[[(-4, -13), (1, -13)], [(-9, -6), (-8, -6)]])


@part("hair-38", "hair-38-f", slot="helm", pack="hair")
def messy_bun(p, head):
    """MESSY BUN: piled up loosely at the back of the crown, strands escaping."""
    L = p["head"]
    L.put(ball((-7.0, -13.0), 3.3, 3.0), "hair")
    L.dots([(-11, -14), (-7, -17), (-10, -11)], "hair", BASE, keep=False)
    L.put(mass(cap(head, SOFT, nape=-4, puff=1, top=1)), "hair")
    L.dots([(4, -9), (-3, -6), (-3, -5), (-8, -3)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(1, -13), (-4, -11)], [(-8, -12), (-6, -11)]], shine=[[(-3, -14), (1, -14)], [(-8, -15), (-6, -15)]])


@part("hair-39", "hair-39-f", slot="helm", pack="hair")
def high_bun(p, head):
    """HIGH BUN: a neat round bun right on top of the head."""
    L = p["head"]
    L.put(ball((-2.5, -17.0), 3.2, 2.9), "hair")
    L.put(mass(cap(head, HIGH, nape=-5, puff=1, top=0)), "hair")
    L.dots([(-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(2, -12), (-2, -14)], [(-5, -10), (-3, -14)], [(-5, -16), (-1, -15)]], shine=[[(-4, -19), (-2, -19)], [(-5, -13), (-3, -13)]])


@part("hair-40", "hair-40-f", slot="helm", pack="hair")
def crown_braid(p, head):
    """CROWN BRAID: a thick braid wound round the head like a crown."""
    L = p["head"]
    L.put(mass(cap(head, SOFT, nape=-5, puff=1, top=0)), "hair", by=-0.06)
    # The braid: fat plaits in a band over the crown, back to front.
    for i, x in enumerate(range(-8, 5, 3)):
        y = -13 if -6 < x < 3 else -12
        L.put(box(x, y - 1, x + 3, y + 1, light=0.66), "hair")
        L.set(box(x, y, x + 3, y + 1).mask, SHADOW)
        L.dot(x + 1, y - 1, "hair", LIGHT, keep=False)
        L.dot(x + 2, y, "hair", DEEP, keep=False)
    L.dots([(-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(-2, -10), (-6, -7)]])


@part("hair-41", "hair-41-f", slot="helm", pack="hair")
def braided_updo(p, head):
    """BRAIDED UPDO: braids swept up and coiled at the back of the head."""
    L = p["head"]
    coil = ball((-8.0, -9.5), 3.6, 3.4)
    L.put(coil, "hair")
    for y in (-11, -9, -7):
        L.set(coil.mask & (np.floor(PY) == y) & (PX < -6), SHADOW)
    L.dots([(-10, -12), (-10, -10), (-9, -8)], "hair", LIGHT, keep=False)
    L.put(mass(cap(head, HIGH, nape=-5, puff=0, top=1)), "hair")
    for x in (-5, -2, 1):
        L.dot(x, -13, "hair", SHADOW, keep=False)
        L.dot(x + 1, -14, "hair", LIGHT, keep=False)
    L.dots([(-3, -6), (-3, -5)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(2, -12), (-5, -11)]])


@part("hair-43", "hair-43-f", slot="helm", pack="hair")
def mohawk(p, head):
    """MOHAWK: the sides shaved, a tall crest from the brow to the nape."""
    L = p["head"]
    L.put(mass(cap(head, SHAVED, nape=-5, puff=0, top=0)), "hair", by=-0.22)
    # The crest: a ridge three or four pixels proud of the skull, from the brow over the crown to the nape.
    crest = poly([(4, -12), (5, -16), (2, -19), (-3, -19.5), (-7.5, -17), (-10.5, -12), (-10.5, -6), (-8, -6), (-8, -12), (-6, -14.5), (-3, -15.5), (1, -15.5), (2.5, -14)], light=0.64)
    L.put(crest, "hair")
    for x, y in ((3, -18), (0, -19), (-3, -19), (-6, -18), (-9, -15), (-10, -11), (-10, -8)):
        L.stroke([(x, y), (x + (0 if x > -4 else 1), y + 2)], "hair", SHADOW, over=True)
    L.set(crest.mask & canvas.edge(crest.mask, "top") & (PX > -7), LIGHT)


@part("hair-44", "hair-44-f", slot="helm", pack="hair")
def locs(p, head):
    """LOCS: thick ropes of hair hanging to the shoulders."""
    L = p["head"]
    for i, (x, to) in enumerate(((-10, 2), (-8, 5), (-6, 4), (-4, 5))):
        L.put(limb((x + 0.5, -7), (x + 0.5 + (0.6 if i % 2 else -0.4), to), 1.0), "hair", by=-0.1 if i % 2 else 0.0)
    L.put(limb((-1.5, -9), (-1.5, 2), 1.0), "hair")
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    for x in (-5, -2, 1):
        L.stroke([(x, -14), (x - 2, -10)], "hair", SHADOW, over=True)
    L.dot(4, -10, "hair", SHADOW, keep=False)
    for x, y in ((-10, -2), (-8, 0), (-6, -1), (-4, 1), (-2, -3)):
        L.dot(x, y, "hair", SHADOW, keep=False)
    finish(L, shine=[[(-6, -14), (-4, -14)], [(-1, -14), (1, -14)]])


@part("hair-45", "hair-45-f", slot="helm", pack="hair")
def many_braids(p, head):
    """MANY BRAIDS: a head of thin braids to the shoulders, beaded at the ends."""
    L = p["head"]
    ends = []
    for i, (x, to) in enumerate(((-10, 3), (-8, 6), (-6, 5), (-4, 6), (-2, 3))):
        top = -8 if x < -3 else -9
        for y in range(top, to + 1):
            L.dot(x, y, "hair", BASE if i % 2 else LIGHT, keep=False)
        ends.append((x, to + 1))
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    for x in (-6, -4, -2, 0, 2):
        L.stroke([(x, -14), (x - 1, -11)], "hair", SHADOW, over=True)
    L.dot(4, -10, "hair", SHADOW, keep=False)
    finish(L)
    for i, (x, y) in enumerate(ends):
        L.dot(x, y, "gold" if i % 2 else "gem-red", BASE)


@part("hair-46", "hair-46-f", slot="helm", pack="hair")
def to_the_waist(p, head):
    """TO THE WAIST: a straight fall all the way down the back."""
    L = p["head"]
    f = fall(L, 28, left=-9, right=-3, top=-8, taper=0.7, by=-0.05)
    lock(L, 5, -3, -1, -10)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    L.dot(4, -10, "hair", SHADOW, keep=False)
    strands(L, f, 3)
    finish(L, lock_rows=[[(1, -13), (-3, -10)], [(-2, -8), (-2, 4)]], shine=[[(-6, -14), (0, -14)], [(-8, -9), (-8, 0)], [(-7, 8), (-7, 14)]])


@part("hair-47", "hair-47-f", slot="helm", pack="hair")
def long_wild(p, head):
    """LONG AND WILD: a great untamed mane, wide and ragged."""
    L = p["head"]
    f = fall(L, 11, left=-11, right=-3, top=-10, taper=0.1, flare=2.6, by=-0.05)
    jag(L, f.mask, 3)
    lock(L, 2, -3, -1, -9)
    L.put(mass(cap(head, MESSY, nape=-4, puff=2, top=2, ear=False)), "hair")
    L.dots([(-4, -17), (1, -17), (5, -15), (-11, -13), (-13, -8), (-14, -3), (-14, 2), (-12, 9), (5, -10), (-1, 3), (-2, 4)], "hair", BASE, keep=False)
    L.dots([(2, -9), (3, -9)], "hair", SHADOW, keep=False)
    finish(L, lock_rows=[[(-3, -14), (-6, -9)], [(1, -14), (2, -11)], [(-9, -8), (-11, -1), (-9, 6)], [(-6, -6), (-7, 1), (-6, 8)], [(-12, -5), (-12, 3)]],
           shine=[[(-6, -15), (-1, -15)], [(-11, -9), (-12, -5)]])


@part("hair-48", "hair-48-f", slot="helm", pack="hair")
def long_wispy(p, head):
    """LONG AND WISPY: thin hair, gone from the brow, hanging in a few long strands."""
    L = p["head"]
    for i, (x, to) in enumerate(((-9, 9), (-7, 12), (-5, 8))):
        L.put(limb((x + 0.5, -6), (x + 0.5 + (0.5 if i % 2 else -0.5), to), [(0, 1.1), (1, 0.5)]), "hair", by=-0.06 * i)
    L.put(mass(cap(head, {-13: 1, -12: -1, -11: -3, -10: -3, -9: -3, -8: -4, -7: -4}, nape=-4, puff=1, top=0)), "hair")
    L.erase(canvas.box(1, -15, 5, -13).mask)
    L.dots([(-2, -8), (-2, -6), (-2, -4)], "hair", BASE, keep=False)
    finish(L, lock_rows=[[(-3, -13), (-6, -9)]], shine=[[(-5, -13), (-3, -14)]])
