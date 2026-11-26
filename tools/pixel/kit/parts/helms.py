"""
Helms, hoods, caps and hats: what's worn on the head in the hair's place (hair and helm are one
slot), so each draws whatever hair shows under it, in the hair's ramp by role. One id is worn on
both bases. Cloth and leather take the player's dyes (Base, and Trim where there's a second
colour); plain steel doesn't.

Each is drawn once on the grown head like a hairstyle, with hair.cap() for what sits on the skull:
the crown is row -14, the brow row -9, the ear x -4..-3 on rows -7..-5, and the face is to the right.
"""

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, limb, lathe, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .hair import SHORT, cap, mass

np = canvas.np

#: Hairlines for what sits on the head: to the brow all the way across, then down over the ear to a row.
OPEN = {-11: 6, -10: -2, -9: -2, -8: -2, -7: -2, -6: -2, -5: -3}
BAND = {-11: 6, -10: 6}


def under_hair(L, head, to=-4, by=-0.05):
    """The hair that shows under a hat: short, at the back and the temple, below the brow line."""
    m = cap(head, SHORT, nape=to, puff=1, top=0) & (PY > -10)
    L.put(mass(m), "hair", by=by)
    L.set(edge(m, "bottom") & m, SHADOW)


def dome(L, head, material, front=OPEN, nape=-5, puff=1, top=1, by=0.0):
    """A helm's or a cap's bowl on the skull."""
    m = cap(head, front, nape=nape, puff=puff, top=top, ear=False)
    f = mass(m, centre=(-1.5, -9.5), rx=9.5, ry=8.5)
    L.put(f, material, by=by)
    return m


def rim(L, m, material, tone=None, sides="bottom"):
    """A helm's rim: the pixels along its lower (and front) edge, in another material."""
    r = edge(m, sides) & m
    L.put(r, material, light=0.62) if tone is None else L.put(r, material, tone=tone)
    return r


def brim(L, y, x0, x1, material, thick=2, droop=0, by=0.0):
    """A hat's brim seen from the side: a long flat band, lit along its top and shaded under, its ends drooping `droop` pixels."""
    m = np.zeros((canvas.HEIGHT, canvas.WIDTH), bool)
    for x in range(x0, x1 + 1):
        d = 0
        if droop:
            edge_far = min(x - x0, x1 - x)
            d = droop if edge_far < 2 else (1 if edge_far < 4 and droop > 1 else 0)
        m[canvas.OY + y + d:canvas.OY + y + d + thick, canvas.OX + x] = True
    L.put(m, material, light=0.6 + by)
    L.set(edge(m, "top") & m, LIGHT)
    if thick > 1:
        L.set(edge(m, "bottom") & m, SHADOW)
    return m


@part("helm-kael-hood", slot="helm", pack="helm")
def kael_hood(p, head):
    """Kael's charcoal hood, worn up: a soft point at the back, the edge of the face in its shadow."""
    L = p["head"]
    p.dye("base", "charcoal")
    # The point, trailing back, and the hood's drape down onto the shoulders.
    L.put(poly([(-7, -14), (-12.5, -11.5), (-8, -7)], light=0.5), "base")
    L.put(lathe([(-6, -9, -2), (-2, -9.5, -2), (1, -9, -1), (3, -8, 0)], front=0.2, roundness=0.8), "base", by=-0.08)
    m = cap(head, {-12: 6, -11: 6, -10: 5, -9: -1, -8: -2, -7: -2, -6: -2, -5: -2, -4: -3}, nape=-4, puff=2, top=2, ear=False)
    L.put(mass(m, centre=(-2.0, -9.5), rx=10.0, ry=9.5), "base")
    # The opening's edge: a lit hem over the brow, deep shade inside it down the cheek.
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m & (PX > -1), SHADOW)
    L.stroke([(-5, -15), (-8, -11), (-9, -6)], "base", SHADOW, over=True)
    L.stroke([(-2, -15), (2, -14)], "base", LIGHT, over=True)


@part("helm-knit-cap", slot="helm", pack="helm")
def knit_cap(p, head):
    """A fisherman's knitted cap, snug, its brim rolled."""
    L = p["head"]
    p.dye("base", "navy")
    under_hair(L, head)
    m = cap(head, {-11: 6, -10: 6, -9: -3, -8: -4}, nape=-8, puff=1, top=1, ear=False)
    L.put(mass(m), "base")
    # The knit's ribs, then the rolled brim: a fat band standing proud of the cap.
    for x in range(-7, 6, 2):
        L.set(m & (np.floor(PX) == x) & (PY < -11), SHADOW)
    roll = m & ~shift(m, 0, -2)
    L.put(roll, "base", light=0.74)
    L.set(roll & edge(roll, "bottom"), SHADOW)
    L.dot(-9, -9, "base", BASE, keep=False)


def _watch(p, head, crest):
    L = p["head"]
    if crest:
        p.dye("base", "crimson")
        comb = poly([(4.5, -14.5), (3, -18.5), (-4, -19.5), (-9.5, -16), (-11, -10), (-8.5, -10), (-7, -14), (-3, -15.5), (2, -15.5)], light=0.6)
        L.put(comb, "base")
        for x in range(-8, 4, 2):
            L.set(comb.mask & (np.floor(PX) == x), SHADOW)
        L.set(comb.mask & edge(comb.mask, "top"), LIGHT)
    m = dome(L, head, "steel")
    rim(L, m, "brass", sides="bottom right")
    L.set(m & (PY > -11) & edge(m, "right"), SHADOW)
    # The glint on the bowl and a rivet at the temple.
    L.stroke([(-4, -14), (-1, -14)], "steel", SHINE, over=True)
    L.stroke([(-5, -13), (-5, -12)], "steel", SHINE, over=True)
    L.dot(-3, -9, "brass", LIGHT)
    if crest:
        L.stroke([(4, -14), (-2, -15), (-7, -13)], "brass", BASE, over=True)


@part("helm-watch", slot="helm", pack="helm")
def watch_helm(p, head):
    """The City Watch's open-faced steel helm, rimmed in brass."""
    _watch(p, head, False)


@part("helm-watch-crest", slot="helm", pack="helm")
def watch_crest(p, head):
    """The Watch captain's helm: the same, with a crest (Base) over the crown."""
    _watch(p, head, True)


@part("helm-leather-cap", slot="helm", pack="helm")
def leather_cap(p, head):
    """A boiled-leather cap with ear flaps, stitched down the crown."""
    L = p["head"]
    p.dye("base", "leather")
    under_hair(L, head)
    m = dome(L, head, "base", front={-11: 6, -10: 5, -9: -2, -8: -2, -7: -2, -6: -2, -5: -3, -4: -3}, nape=-4, top=1)
    L.set(edge(m, "bottom right") & m, SHADOW)
    L.stroke([(0, -15), (-2, -11), (-3, -5)], "base", SHADOW, over=True)
    L.stroke([(-6, -13), (-7, -9)], "base", LIGHT, over=True)
    band = m & (np.floor(PY) == -11) & (PX > -2)
    L.set(band, LIGHT)
    L.dot(-3, -4, "brass", BASE)


@part("helm-iron-helm", slot="helm", pack="helm")
def iron_helm(p, head):
    """A plain iron helm: a round bowl, a riveted brow band and a cheek plate."""
    L = p["head"]
    m = dome(L, head, "iron", front={-11: 6, -10: 6, -9: -1, -8: -1, -7: -2, -6: -2, -5: -2, -4: -2, -3: -2}, nape=-3)
    band = m & ((np.floor(PY) == -11) | (np.floor(PY) == -10)) & (PX > -9)
    L.put(band, "dark-iron", light=0.6)
    L.set(band & (np.floor(PY) == -10), SHADOW)
    for x in (-6, -3, 0, 3):
        L.dot(x, -11, "steel", SHINE)
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m, SHADOW)
    L.stroke([(-4, -14), (-1, -15)], "iron", SHINE, over=True)
    L.stroke([(-6, -13), (-6, -12)], "iron", LIGHT, over=True)


@part("helm-circlet-of-focus", slot="helm", pack="helm")
def circlet_of_focus(p, head):
    """A gold circlet set with a blue stone, worn over short hair."""
    L = p["head"]
    m = cap(head, SHORT, nape=-4, puff=1, top=1)
    L.put(mass(m), "hair")
    L.set(edge(m, "bottom") & m, SHADOW)
    L.stroke([(-3, -13), (1, -13)], "hair", LIGHT, over=True)
    for x in range(-8, 6):
        y = -11 if x > -6 else -10
        L.dot(x, y, "gold", LIGHT if x in (-4, 0) else BASE)
    L.dot(-8, -9, "gold", SHADOW)
    L.dot(4, -11, "gem-blue", LIGHT)
    L.dot(4, -12, "gem-blue", SHINE)
    L.dot(3, -12, "gold", BASE)
    L.dot(5, -12, "gold", BASE)


@part("helm-tricorn", slot="helm", pack="helm")
def tricorn(p, head):
    """A captain's three-cornered hat, its turned-up brim edged in gold, hair tied back under it."""
    L = p["head"]
    p.dye("base", "dark-brown")
    under_hair(L, head)
    L.put(limb((-7, -5), (-9.5, 1), [(0, 1.6), (1, 0.7)]), "hair", by=-0.08)
    crown = lathe([(-19, -4.5, 1.5), (-18, -6.5, 3.5), (-13, -7, 4.5)], front=0.3, roundness=0.9, slope=0.8)
    L.put(crown, "base", by=-0.04)
    # The brim: turned up at the back and the front into corners.
    up = poly([(-12.5, -15), (-9, -11), (7.5, -11), (10, -14), (5, -12.8), (0, -13.8), (-6, -12.8)], light=0.6)
    L.put(up, "base")
    L.set(up.mask & edge(up.mask, "bottom"), DEEP)
    L.put(up.mask & edge(up.mask, "top"), "gold", light=0.62)
    L.dot(-1, -13, "gold", LIGHT)


def _bandana(p, head, colour):
    L = p["head"]
    p.dye("base", colour)
    under_hair(L, head)
    # The knot and its two tails, behind.
    L.put(limb((-9, -9), (-12.5, -6), [(0, 1.2), (1, 0.6)]), "base", by=-0.1)
    L.put(limb((-9, -9), (-11, -3), [(0, 1.2), (1, 0.6)]), "base", by=-0.04)
    m = cap(head, {-11: 6, -10: 5, -9: -4}, nape=-9, puff=1, top=1, ear=False)
    L.put(mass(m), "base")
    L.put(ball((-8.5, -9.5), 1.5), "base", by=0.06)
    L.set(edge(m, "bottom") & m, SHADOW)
    L.stroke([(3, -13), (-3, -12), (-7, -10)], "base", SHADOW, over=True)
    L.stroke([(-4, -15), (0, -15)], "base", LIGHT, over=True)


@part("helm-bandana", slot="helm", pack="helm")
def bandana(p, head):
    """A sailor's bandana, knotted at the back."""
    _bandana(p, head, "teal" if False else "#1e8086")


@part("helm-bandana-red", slot="helm", pack="helm")
def bandana_red(p, head):
    """The Red Gulls' red bandana."""
    _bandana(p, head, "crimson")


@part("helm-kerchief", slot="helm", pack="helm")
def kerchief(p, head):
    """A working woman's kerchief: tied over the hair, its point hanging at the nape, a little hair showing at the brow."""
    L = p["head"]
    p.dye("base", "oatmeal")
    L.put(poly([(-9.5, -7), (-3, -7), (-5, 0), (-9, 1)], light=0.5), "base")
    m = cap(head, {-12: 6, -11: 4, -10: 1, -9: -2, -8: -2, -7: -2, -6: -3, -5: -3}, nape=-5, puff=1, top=1, ear=False)
    L.put(mass(m), "base")
    L.set(edge(m, "right") & m & (PY > -12), SHADOW)
    L.stroke([(2, -13), (-3, -11), (-5, -6)], "base", SHADOW, over=True)
    L.stroke([(-4, -15), (0, -15)], "base", LIGHT, over=True)
    for x, y in ((5, -11), (2, -10), (3, -10), (4, -10)):
        L.dot(x, y, "hair", BASE if y == -11 else SHADOW, keep=False)


@part("helm-flat-cap", slot="helm", pack="helm")
def flat_cap(p, head):
    """A cloth flat cap, its short peak pulled down over the brow."""
    L = p["head"]
    p.dye("base", "brown")
    under_hair(L, head)
    f = lathe([(-16, -4, 2), (-15, -7.5, 4.5), (-13.5, -9, 6), (-11.9, -8.5, 6.5)], front=0.3, roundness=0.9, slope=1.0)
    L.put(f, "base")
    L.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    peak = brim(L, -12, 3, 9, "base", thick=1, by=-0.14)
    L.set(peak, SHADOW)
    L.dot(9, -11, "base", SHADOW, keep=False)
    L.stroke([(-4, -15), (1, -15)], "base", LIGHT, over=True)
    L.dot(-1, -16, "base", SHADOW, keep=False)


@part("helm-straw-hat", slot="helm", pack="helm")
def straw_hat(p, head):
    """A wide straw hat with a cloth band (Trim)."""
    L = p["head"]
    p.colour("straw", "#d9b866")
    p.dye("trim", "brick")
    under_hair(L, head)
    crown = lathe([(-18, -4, 2), (-17, -6.5, 4), (-14, -7.5, 5), (-12, -7.5, 5.5)], front=0.3, roundness=0.9, slope=0.8)
    L.put(crown, "straw")
    for y in (-17, -15):
        L.set(crown.mask & (np.floor(PY) == y) & (np.floor(PX).astype(int) % 2 == 0), SHADOW)
    L.put(crown.mask & (np.floor(PY) == -13), "trim", light=0.6)
    b = brim(L, -12, -13, 11, "straw", thick=2, droop=1)
    for x in range(-12, 11, 3):
        L.set(b & (np.floor(PX) == x) & ~edge(b, "top"), DEEP)


@part("helm-wide-brim", slot="helm", pack="helm")
def wide_brim(p, head):
    """A traveller's wide-brimmed felt hat, dented at the crown, a buckled band round it."""
    L = p["head"]
    p.dye("base", "leather-dark")
    under_hair(L, head)
    crown = lathe([(-19, -5, 0), (-18, -7, 3.5), (-14, -8, 5), (-12, -8, 5.5)], front=0.3, roundness=0.9, slope=0.8)
    L.put(crown, "base")
    L.dot(-2, -19, "base", SHADOW, keep=False)
    L.erase(box(0, -19, 1, -18).mask)
    L.put(crown.mask & (np.floor(PY) == -13), "leather-tan", light=0.6)
    L.dot(1, -13, "brass", LIGHT)
    b = brim(L, -12, -13, 11, "base", thick=2, droop=2)
    L.stroke([(-5, -17), (-6, -15)], "base", LIGHT, over=True)


@part("helm-kettle", slot="helm", pack="helm")
def kettle(p, head):
    """A kettle helm: a round steel bowl with a wide flat brim."""
    L = p["head"]
    bowl = lathe([(-17, -4, 2), (-16, -7, 4.5), (-13, -8.5, 6), (-11.9, -8.5, 6)], front=0.3, roundness=0.95, slope=0.9)
    L.put(bowl, "steel")
    L.stroke([(-5, -16), (-2, -16)], "steel", SHINE, over=True)
    L.stroke([(-6, -15), (-6, -14)], "steel", SHINE, over=True)
    b = brim(L, -12, -11, 9, "steel", thick=2, droop=1, by=-0.06)
    for x in (-8, -4, 0, 4):
        L.dot(x, -12, "iron", SHADOW)
    # The strap under the chin.
    L.stroke([(-3, -10), (-2, -4)], "leather-dark", BASE)


@part("helm-nasal", slot="helm", pack="helm")
def nasal(p, head):
    """An old-pattern conical helm with a nasal bar, a mail curtain at the neck."""
    L = p["head"]
    # The mail at the back of the neck, under the helm.
    aventail = cap(head, {-9: -3, -8: -3, -7: -3, -6: -3, -5: -3, -4: -4, -3: -4}, nape=-3, puff=1, top=0, ear=False) & (PY > -10)
    L.put(mass(aventail), "iron", by=-0.1)
    L.set(aventail & (np.floor(PY).astype(int) % 2 == 0) & (np.floor(PX).astype(int) % 2 == 0), SHADOW)
    bowl = lathe([(-18.5, -2, 0), (-16, -5.5, 3.5), (-13, -8, 5.5), (-9.9, -8.5, 6)], front=0.3, roundness=0.95, slope=0.9)
    L.put(bowl, "steel")
    band = bowl.mask & (np.floor(PY) == -10)
    L.put(band | bowl.mask & (np.floor(PY) == -11) & False, "iron", light=0.55)
    L.stroke([(-2, -18), (-2, -12)], "steel", SHINE, over=True)
    for y in range(-9, -4):
        L.dot(2, y, "iron", BASE if y < -6 else SHADOW)
    L.dot(-4, -10, "steel", SHINE)
    L.dot(0, -10, "steel", SHINE)
