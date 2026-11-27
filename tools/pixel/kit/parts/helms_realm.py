"""
The crowns, circlets, hoods and helms of the court, the abbey and the realm's soldiers. Like every
helm they're worn in the hair's place, so each draws the hair that shows under it (in the hair's
ramp by role), and each is drawn once on the grown head: the crown is row -14, the brow row -9, the
face is to the right.

The smaller heads are made by taking out rows -12, -11 and -4 and columns -6, -5 and 2 (head.SEAMS),
so what must survive on every head (a circlet's band, a visor's slit, a gem) is kept off those.

A crown or a circlet shows the wearer's hair: cropped on a man, long down the back on a woman
(head.male), so one id sits right on a king and on a queen.
"""

from .. import canvas
from ..canvas import PX, PY, Form, ball, box, edge, limb, lathe, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .hair import HIGH, PART, SHORT, SOFT, cap, fall, lock, mass
from .hair import finish as hair_finish
from .helms import brim, dome, rim, under_hair

np = canvas.np

#: A helm with cheek plates: to the brow across, then down in front of the ear to the jaw.
CHEEKS = {-11: 6, -10: 6, -9: -1, -8: -1, -7: -2, -6: -2, -5: -2, -4: -2, -3: -2}


def spans(rows):
    """A mask from rows: {y: (first, last)} or {y: [(first, last), ...]}, in pixels from the neck."""
    m = np.zeros((canvas.HEIGHT, canvas.WIDTH), bool)
    for y, row in rows.items():
        for x0, x1 in ([row] if isinstance(row[0], int) else row):
            m[canvas.OY + y, canvas.OX + x0:canvas.OX + x1 + 1] = True
    return m


def cropped(L, head):
    """A man's short hair under a crown."""
    m = cap(head, SHORT, nape=-4, puff=1, top=1)
    L.put(mass(m), "hair")
    L.set(edge(m, "bottom") & m, SHADOW)
    L.stroke([(-6, -12), (-7, -9)], "hair", LIGHT, over=True)


def flowing(L, head, to=6, taper=0.35):
    """A woman's long hair under a crown: parted, a lock before the ear, the rest down the back to `to`."""
    f = fall(L, to, left=-9, right=-3, top=-8, taper=taper, flare=0.8, by=-0.05)
    lock(L, -3, -3, -1, -9)
    L.dot(-2, -2, "hair", SHADOW, keep=False)
    L.put(mass(cap(head, PART, nape=-5, puff=1, top=1, ear=False)), "hair")
    hair_finish(L, lock_rows=[[(-7, -8), (-8, -2), (-7, to - 2)], [(-5, -7), (-5, to - 3)]], shine=[[(-7, -12), (-8, -9)]])
    return f


def worn_hair(L, head, to=6):
    cropped(L, head) if head.male else flowing(L, head, to)


def band(L, material, glints=(-3, 0), y=-10):
    """A circlet's band: one row across the brow, a row lower round the back of the head. Row -10 is on every head size."""
    for x in range(-8, 6):
        L.dot(x, y if x > -6 else y + 1, material, SHINE if x in glints else LIGHT if x > -5 else BASE)
    L.dot(-8, y + 1, material, SHADOW)
    L.set(spans({y + 1: (-5, 5), y + 2: (-8, -6)}), SHADOW)


def circlet(p, head, metal, gem, to):
    L = p["head"]
    worn_hair(L, head, to)
    band(L, metal)
    # The stone at the brow, in a setting: two pixels tall so one is left on the smallest head.
    L.dot(4, -10, gem, LIGHT)
    L.dot(4, -11, gem, SHINE)
    L.dot(3, -11, metal, BASE)
    L.dot(5, -11, metal, BASE)
    L.dot(5, -10, metal, SHADOW)


@part("helm-circlet", slot="helm", pack="helm-realm")
def circlet_gold(p, head):
    """Elara's circlet: a slim gold band with a small sapphire at the brow, over the wearer's own hair."""
    circlet(p, head, "gold", "gem-blue", 6)


@part("helm-circlet-silver", slot="helm", pack="helm-realm")
def circlet_silver(p, head):
    """Valencia's circlet: slender silver with a tiny dark-red stone, over long straight hair."""
    circlet(p, head, "silver", "gem-red", 8)


def crown_band(L, material, y=-14, x0=-6, x1=4):
    """A crown's band, two rows, sat on the top of the head: lit at the front, turning away at the back."""
    for x in range(x0, x1 + 1):
        tone = SHADOW if x < x0 + 2 else LIGHT if x >= x1 - 3 else BASE
        L.dot(x, y - 1, material, tone)
        L.dot(x, y, material, SHADOW if tone != LIGHT else BASE)


@part("helm-crown", slot="helm", pack="helm-realm")
def crown(p, head):
    """A small plain gold crown: a band with four low points and one ruby at the front."""
    L = p["head"]
    worn_hair(L, head)
    crown_band(L, "gold")
    for x in (-6, -3, 0, 3):
        L.dot(x, -16, "gold", BASE if x < 0 else LIGHT)
        L.dot(x + 1, -16, "gold", LIGHT)
        L.dot(x + 1, -17, "gold", SHINE if x >= 0 else LIGHT)
    L.dot(-4, -16, "gold", SHADOW)
    L.dot(-1, -16, "gold", SHADOW)
    L.dot(3, -14, "gem-red", LIGHT)
    L.dot(3, -15, "gem-red", SHINE)


@part("helm-crown-dusk-dawn", slot="helm", pack="helm-realm")
def crown_dusk_dawn(p, head):
    """The crown of dusk and dawn: dusk-dark iron braided with gold glass, tall uneven points, a jagged violet shard alight at the front."""
    L = p["head"]
    p.colour("dusk-iron", "#5a4c6c", "metal")
    p.colour("gold-glass", "#f0c24a", "glow")
    worn_hair(L, head)
    # The points first, so the braid crosses their feet.
    for x, tall in ((-6, 2), (-3, 3), (0, 2)):
        for k in range(tall):
            L.dot(x, -16 - k, "dusk-iron", LIGHT if k == tall - 1 else BASE)
        L.dot(x + 1, -16, "dusk-iron", SHADOW)
    # The braid: iron and glass crossing, two rows.
    for x in range(-6, 5):
        gold = (x % 2 == 0)
        L.dot(x, -15, "gold-glass" if gold else "dusk-iron", LIGHT if gold else BASE)
        L.dot(x, -14, "dusk-iron" if gold else "gold-glass", SHADOW if gold else BASE)
    # The shard: a splinter of crystal leaning forward, brightest at its heart.
    for x, y, tone in ((3, -16, BASE), (4, -16, SHADOW), (3, -17, LIGHT), (4, -17, BASE), (4, -18, LIGHT), (3, -18, SHINE), (4, -19, LIGHT), (5, -20, BASE), (4, -20, SHINE)):
        L.dot(x, y, "gem-violet", tone)
    L.dot(4, -15, "gem-violet", SHINE)
    L.dot(4, -14, "gem-violet", LIGHT)


@part("helm-crown-thorns", slot="helm", pack="helm-realm")
def crown_thorns(p, head):
    """Severin's crown of thorns: a circlet of dusk-dark iron wrought into thorns, over long hair combed straight back."""
    L = p["head"]
    p.colour("thorn-iron", "#544a62", "metal")
    fall(L, 3, left=-9, right=-5, top=-7, taper=0.5, by=-0.06)
    m = cap(head, HIGH, nape=-3, puff=1, top=0)
    L.put(mass(m), "hair")
    hair_finish(L, lock_rows=[[(1, -13), (-5, -12)], [(-7, -8), (-8, 0)]], shine=[[(-2, -13), (2, -14)]])
    for x in range(-8, 6):
        L.dot(x, -10 if x > -6 else -9, "thorn-iron", LIGHT if x in (-2, 3) else BASE)
    # The thorns: hooked, up off the band and back off its end.
    for x in (-7, -3, 0, 4):
        L.dot(x, -11, "thorn-iron", BASE)
        L.dot(x - 1, -12, "thorn-iron", LIGHT)
    L.dot(-4, -13, "thorn-iron", LIGHT)
    L.dot(3, -13, "thorn-iron", LIGHT)
    L.dot(-9, -9, "thorn-iron", BASE)
    L.dot(-10, -10, "thorn-iron", LIGHT)
    L.dot(-9, -8, "thorn-iron", SHADOW)
    L.dot(6, -9, "thorn-iron", SHADOW)


@part("helm-abbey-hood", slot="helm", pack="helm-realm")
def abbey_hood(p, head):
    """The abbey's hood: stiff and square-cornered (Base), standing out over the brow, a white linen band inside it round the face and under the chin (Trim)."""
    L = p["head"]
    p.dye("base", "#8c8a94")
    p.dye("trim", "white")
    hood = {-17: (-9, 6), -11: (-10, 8), 0: (-11, -3), 1: (-11, -3), 2: (-12, -3), 3: (-12, -4)}
    for y in range(-16, -11):
        hood[y] = (-10, 7)
    for y in range(-10, 0):
        hood[y] = (-10, -3)
    m = spans(hood)
    L.put(mass(m, centre=(-3.0, -9.0), rx=12.0, ry=12.5), "base")
    # The linen: across the forehead, down the cheek, and the wimple under the chin.
    linen = spans({-10: (-2, 5), 1: (-2, 3), 2: (-2, 3)}) | spans({y: (-2, -2) for y in range(-9, 1)})
    L.put(linen, "trim", light=0.62)
    L.set(spans({2: (-2, 3)}), SHADOW)
    # Stiff cloth: a lit top, a hard corner at the back, the brow's overhang dark underneath, one long crease.
    L.set(edge(m, "top") & m, LIGHT)
    L.set(spans({-11: (-1, 8)}), DEEP)
    L.set(edge(m, "left") & m & (PY > -15), SHADOW)
    L.set(spans({y: (-3, -3) for y in range(-10, 0)}), SHADOW)
    L.stroke([(-6, -15), (-6, -1), (-7, 2)], "base", SHADOW, over=True)
    L.set(edge(m, "bottom") & m & (PY > 0), DEEP)


@part("helm-hood-charcoal", slot="helm", pack="helm-realm")
def hood_charcoal(p, head):
    """A deep wool hood (Base) worn up and pulled well forward: it hides the whole head, and its edge stands out past the brow and the cheek."""
    L = p["head"]
    p.dye("base", "#706a6e")
    rows = {-17: (-5, 2), -16: (-8, 5), -15: (-9, 7), -14: (-10, 8), -13: (-10, 8), -12: (-10, 8), -11: (-10, 8), -10: (-10, 7),
            -9: [(-10, -1), (6, 7)], -8: [(-10, -2), (7, 7)], -7: [(-10, -2), (7, 7)], -6: (-10, -2), -5: (-10, -2), -4: (-10, -2),
            -3: (-10, -3), -2: (-10, -3), -1: (-10, -3), 0: (-11, -3), 1: (-11, 3), 2: (-12, 4), 3: (-12, 4), 4: (-11, 3)}
    m = spans(rows)
    L.put(mass(m, centre=(-2.5, -9.5), rx=11.5, ry=11.0), "base")
    # The opening: its hem dark over the brow and down the cheek, the far edge of it beyond the face.
    L.set(spans({-10: (-1, 7), -9: [(-1, -1), (6, 7)], -8: (7, 7), -7: (7, 7)}), DEEP)
    L.set(spans({-11: (-1, 8), -12: (8, 8)}), LIGHT)
    L.set(spans({y: (-2, -2) for y in range(-8, -3)}) | spans({y: (-3, -3) for y in range(-3, 0)}), DEEP)
    # Folds: one from the crown down the back, one where it turns onto the shoulder.
    L.stroke([(-4, -16), (-7, -11), (-7, -3), (-8, 2)], "base", SHADOW, over=True)
    L.stroke([(-1, -16), (4, -15)], "base", LIGHT, over=True)
    # The cowl: round the neck under the chin, in the chin's shade.
    L.set(spans({1: (-3, 3)}), DEEP)
    L.stroke([(-4, 1), (-1, 3), (3, 3)], "base", SHADOW, over=True)
    L.set(edge(m, "bottom") & m & (PY > 0), DEEP)


@part("helm-lace-cap", slot="helm", pack="helm-realm")
def lace_cap(p, head):
    """A small white lace cap pinned on top of the head (Base), its edge scalloped, a ribbon at the back (Trim); the hair pinned up in a bun under it."""
    L = p["head"]
    p.dye("base", "white")
    p.dye("trim", "#6f8fae")
    L.put(ball((-8.5, -7.0), 3.2), "hair", by=-0.06)
    m = cap(head, SOFT, nape=-4, puff=1, top=1)
    L.put(mass(m), "hair")
    hair_finish(L, lock_rows=[[(-5, -11), (-7, -7)]])
    capm = spans({-17: (-4, 1), -16: (-6, 3), -15: (-7, 4), -14: (-7, 4), -13: (-7, 4)})
    L.put(mass(capm, centre=(-1.5, -13.0), rx=7.5, ry=5.5), "base")
    L.set(spans({-13: (-7, 4)}), SHADOW)
    # The lace: a scalloped frill below the cap, every other pixel.
    for x in range(-7, 5, 2):
        L.dot(x, -12, "base", LIGHT, keep=False)
    L.dot(4, -12, "base", LIGHT, keep=False)
    # The ribbon's bow.
    L.dots([(-8, -14), (-9, -15), (-9, -13)], "trim", BASE)
    L.dot(-8, -13, "trim", SHADOW)


@part("helm-beret", slot="helm", pack="helm-realm")
def beret(p, head):
    """A soft beret (Base) worn tilted, flopping to the back, with a short white feather pinned at the band."""
    L = p["head"]
    p.dye("base", "navy")
    under_hair(L, head)
    # The feather, behind the cloth: up and back from the band.
    feather = limb((2.0, -15.5), (-5.0, -23.0), [(0, 1.0), (0.55, 2.1), (1, 0.8)])
    L.put(feather, "white", light=0.7)
    L.set(feather.mask & edge(feather.mask, "bottom left"), SHADOW)
    m = cap(head, {-11: 6}, nape=-11, puff=1, top=1, ear=False)
    top = ball((-2.0, -14.6), 8.6, 3.5).mask | ball((-7.5, -12.6), 4.2, 3.3).mask
    whole = m | top
    L.put(mass(whole, centre=(-2.0, -12.0), rx=10.5, ry=7.0), "base")
    # The band tight on the brow, the cloth's sag over it, and the stalk on top.
    L.set(spans({-11: (-7, 6)}), SHADOW)
    L.stroke([(-9, -12), (-11, -11)], "base", SHADOW, over=True)
    L.stroke([(-4, -17), (2, -17)], "base", LIGHT, over=True)
    L.dot(-3, -18, "base", BASE, keep=False)
    L.dot(2, -13, "brass", LIGHT)


@part("helm-bee-veil", slot="helm", pack="helm-realm")
def bee_veil(p, head):
    """A beekeeper's wide straw hat (Base) and its honey-coloured net (Trim): pinned up on the brim at the front so the face shows, hanging to the shoulders at the back."""
    L = p["head"]
    p.dye("base", "#d9b866")
    p.dye("trim", "#f2e2b0")
    p.colour("honey", "#d09a38")
    # It hangs from the brim's edge, not the head: a straight curtain, wider than the skull.
    rows = {y: (-12, -3) for y in range(-11, 4)}
    rows[4] = (-12, -3)
    veil = spans(rows)
    L.put(veil, "trim", light=0.62)
    # The net: a lattice of diamonds a tone down, nothing finer.
    xs, ys = np.floor(PX).astype(int), np.floor(PY).astype(int)
    L.put(veil & (((xs + ys) % 4 == 0) | ((xs - ys) % 4 == 0)), "honey", light=0.6)
    L.put(edge(veil, "bottom") & veil, "honey", light=0.4)
    L.set(edge(veil, "left") & veil, SHADOW)
    crown = lathe([(-18, -4, 2), (-17, -6.5, 4), (-14, -7.5, 5), (-12, -7.5, 5.5)], front=0.3, roundness=0.9, slope=0.8)
    L.put(crown, "base")
    for y in (-17, -15):
        L.set(crown.mask & (ys == y) & (xs % 2 == 0), SHADOW)
    L.put(crown.mask & (ys == -13), "trim", light=0.5)
    b = brim(L, -12, -13, 11, "base", thick=2, droop=1)
    for x in range(-12, 11, 3):
        L.set(b & (xs == x) & ~edge(b, "top"), DEEP)
    # The net rolled up along the front of the brim.
    roll = spans({-13: (1, 10), -14: (3, 9)})
    L.put(roll, "trim", light=0.62)
    L.set(spans({-13: [(2, 2), (5, 5), (8, 8)]}), SHADOW)
    L.set(spans({-14: (3, 9)}), LIGHT)


def plume(L, points, radii, material, by=0.0):
    """A plume through points, so thick at each: a soft, lit mass with a strand or two drawn in."""
    whole = None
    for (a, b), (r0, r1) in zip(zip(points[:-1], points[1:]), zip(radii[:-1], radii[1:])):
        f = limb(a, b, [(0, r0), (1, r1)])
        L.put(f, material, by=by)
        whole = f.mask if whole is None else whole | f.mask
    return whole


@part("helm-corwin", slot="helm", pack="helm-realm")
def corwin_helm(p, head):
    """Sir Corwin's helm: open-faced and gilded, with cheek plates, and a tall white plume rising from its crest and curling back (Base)."""
    L = p["head"]
    p.dye("base", "white")
    pl = plume(L, [(-1.0, -15.0), (-0.5, -21.5), (-4.0, -25.0), (-9.0, -23.0), (-11.5, -18.0)], [1.5, 2.6, 2.8, 2.3, 1.0], "base", by=0.06)
    L.set(pl & edge(pl, "bottom") & (PX < -3), SHADOW)
    L.stroke([(-2, -17), (-2, -22), (-5, -24)], "base", SHADOW, over=True)
    L.stroke([(-7, -22), (-10, -19)], "base", SHADOW, over=True)
    m = dome(L, head, "gold", front=CHEEKS, nape=-3)
    # A raised ridge over the crown, a brow band, the cheek plate's edge.
    L.stroke([(4, -13), (0, -15), (-5, -15), (-8, -12)], "gold", SHADOW, over=True)
    L.set(m & ((np.floor(PY) == -10)) & (PX > -8), SHADOW)
    L.set(m & (np.floor(PY) == -11) & (PX > -8), LIGHT)
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m, SHADOW)
    L.stroke([(-4, -13), (-1, -14)], "gold", SHINE, over=True)
    L.stroke([(-6, -8), (-6, -5)], "gold", LIGHT, over=True)
    L.dot(-1, -16, "gold", LIGHT)
    L.dot(0, -16, "gold", BASE)


@part("helm-royal-guard", slot="helm", pack="helm-realm")
def royal_guard(p, head):
    """The Royal Guard's helm: polished steel with cheek plates, a gold-trimmed peak over the brow (Trim) and a short plume (Base)."""
    L = p["head"]
    p.dye("base", "navy")
    p.dye("trim", "gold", "metal")
    pl = plume(L, [(-1.5, -15.0), (-2.0, -19.0), (-6.0, -19.5), (-8.5, -16.5)], [1.4, 2.3, 2.1, 1.0], "base", by=0.06)
    L.stroke([(-3, -17), (-6, -18)], "base", SHADOW, over=True)
    m = dome(L, head, "steel", front=CHEEKS, nape=-3)
    r = edge(m, "bottom right") & m
    L.put(r, "trim", light=0.62)
    L.set(r & (PY > -4), SHADOW)
    # The peak: a short gold-edged brim standing out over the brow.
    L.put(spans({-11: (5, 9)}), "trim", light=0.72)
    L.put(spans({-10: (5, 8)}), "trim", light=0.3)
    L.set(m & (np.floor(PY) == -11) & (PX > -8) & (PX < 5), LIGHT)
    L.put(m & (np.floor(PY) == -10) & (PX > -8) & (PX < 5), "trim", light=0.55)
    L.stroke([(-4, -14), (-1, -14)], "steel", SHINE, over=True)
    L.stroke([(-5, -13), (-5, -12)], "steel", SHINE, over=True)
    L.dot(-3, -6, "trim", LIGHT)
    L.dot(-1, -16, "trim", LIGHT)
    L.dot(-2, -16, "trim", BASE)


@part("helm-morion", slot="helm", pack="helm-realm")
def morion(p, head):
    """An old crested open helm: a steel bowl with a high comb and a brim swept up to a point front and back, faded and greyed."""
    L = p["head"]
    p.colour("faded-steel", "#aaa8a8", "metal")
    under_hair(L, head)
    comb = poly([(-9.0, -13.0), (-7.0, -19.0), (-2.0, -22.0), (3.0, -20.5), (7.0, -13.0)], light=0.62)
    L.put(comb, "faded-steel")
    L.set(comb.mask & edge(comb.mask, "top right"), LIGHT)
    bowl = lathe([(-16.5, -4.0, 2.0), (-15.5, -7.0, 4.5), (-13, -8.0, 6.0), (-11.9, -8.0, 6.0)], front=0.3, roundness=0.95, slope=0.9)
    L.put(bowl, "faded-steel")
    L.set(bowl.mask & edge(bowl.mask, "top"), DEEP)
    L.stroke([(-5, -15), (-2, -16)], "faded-steel", SHINE, over=True)
    # The brim: low at the ear, swept up to a point over the brow and another at the back.
    sweep = spans({-15: [(-13, -12), (10, 11)], -14: [(-13, -10), (8, 11)], -13: [(-12, -8), (6, 10)], -12: (-11, 8), -11: (-8, 5)})
    L.put(sweep, "faded-steel", light=0.66)
    L.set(edge(sweep, "bottom") & sweep, DEEP)
    L.set(edge(sweep, "top") & sweep & ~bowl.mask, LIGHT)
    L.set(spans({-12: (-8, 6)}), LIGHT)


@part("helm-warden", slot="helm", pack="helm-realm")
def warden(p, head):
    """A Protectorate warden's great helm: closed, enamelled violet (Base) over steel, a narrow visor slit, a gold ridge over the crown and down the face (Trim)."""
    L = p["head"]
    p.dye("base", "#7c5cc0", "metal")
    p.dye("trim", "gold", "metal")
    bucket = lathe([(-18.0, -3.5, 3.5), (-16.5, -6.5, 6.0), (-13.5, -8.0, 7.6), (-9.0, -8.0, 8.0), (-1.0, -8.0, 8.0), (2.0, -7.0, 7.0)], front=0.38, roundness=0.92, slope=0.7)
    L.put(bucket, "base")
    m = bucket.mask
    ys = np.floor(PY)
    # The sights: a dark slit between two steel bars, right across the front.
    L.put(m & (ys == -8) & (PX > -3), "steel", light=0.7)
    L.put(m & (ys == -6) & (PX > -3), "steel", light=0.45)
    L.put(m & (ys == -7) & (PX > -2), "steel", tone=LINE)
    # The ridge: gold over the crown, and down the face to the chin.
    L.put(edge(m, "top") & m & (PX > -7) & (PX < 7), "trim", light=0.7)
    L.put(spans({-19: (-3, 2), -20: (-2, 0)}), "trim", light=0.8)
    for y in range(-17, 2):
        if y not in (-8, -7, -6):
            L.put(m & (ys == y) & (np.floor(PX) == 4), "trim", light=0.66 if y < -8 else 0.5)
    # The steel foot of it, the breaths, a glint on the enamel.
    L.put(edge(m, "bottom") & m, "steel", light=0.4)
    L.dots([(6, -3), (6, -1), (1, -3), (1, -1)], "base", DEEP, keep=False)
    L.stroke([(-5, -14), (-5, -10)], "base", SHINE, over=True)
    L.set(edge(m, "left") & m & (PY > -15), DEEP)
