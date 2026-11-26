"""
The opening cast's own clothes: the Soul-Bound's coat, the four companions', and the docks' people
(Corra, Old Tomas, Bosun Grell, the Watch). Each is drawn round whatever build wears it, and each
names its two biggest materials Base and Trim so it can be dyed; undyed, it's the character's own
colours.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, limb, lathe, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear

np = canvas.np


# --- the tailor's extras this batch needed ----------------------------------------------------

def knee_y(J):
    return (J["knee_near"][1] + J["knee_far"][1]) / 2.0


def ankle_y(J):
    return (J["ankle_near"][1] + J["ankle_far"][1]) / 2.0


def between(a, b, t):
    return a + (b - a) * t


def mail(L, mask):
    """Chain mail over what's drawn: staggered links, a pixel each, a tone under the metal they sit on."""
    m = mask & L.mask
    xs, ys = np.floor(PX).astype(int), np.floor(PY).astype(int)
    links = m & (ys % 2 == 0) & ((xs + ys // 2) % 2 == 0)
    L.set(links & (L.light >= 0.45), SHADOW)
    L.set(links & (L.light < 0.45), DEEP)


def mantle(w, material, drop=5.0, grow=1.3, cap=0.9, arm=0.42, by=0.0):
    """What lies over the shoulders: a half-cloak, a shawl, a cape's yoke. Down the trunk by `drop` and over the top of each arm."""
    b = w.b
    sy = b.shoulder_y
    torso = w.p["torso"]
    f = b.torso(grow).where(PY <= sy + drop)
    torso.put(f, material, by=by)
    torso.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    for s in ("far", "near"):
        up = w.p["arm_%s_up" % s]
        g = b.arm_up(s, grow - 0.3, cap=cap).along(-1, arm)
        up.put(g, material, by=by)
        up.set(g.mask & (g.t >= arm - 0.1), SHADOW)
    return f


def laces(w, material="leather-dark", top=0.08, side="both", tone=DEEP):
    """Lacing up the front of a tall boot: a dark stitch every other row."""
    for s in (("far", "near") if side == "both" else (side,)):
        low = w.p["leg_%s_low" % s]
        g = w.b.shin(s, 0.8).along(top + 0.08, 0.95)
        ys = np.floor(PY).astype(int)
        low.set(g.mask & (np.abs(g.u - 0.3) < 0.22) & (ys % 2 == 0), tone)


def wraps(w, top=0.1, to=0.9, bands=5, by=-0.16):
    """Cloth bands wound round the shin: alternate bands in shade."""
    for s in ("far", "near"):
        low = w.p["leg_%s_low" % s]
        g = w.b.shin(s, 0.8).along(top, to)
        k = np.floor((g.t - top) / max(to - top, 1e-3) * bands * 2).astype(int)
        low.shade(g.mask & (k % 2 == 1), by)


def pouch(w, x, y, material="leather", wide=4, tall=4, clasp="brass"):
    """A pouch hung on the skirt's piece at a place, so it swings with the hips."""
    L = w.p["skirt"]
    f = box(x, y, x + wide, y + tall, light=0.58)
    L.put(f, material)
    L.set(f.mask & edge(f.mask, "bottom left"), SHADOW)
    L.set(f.mask & edge(f.mask, "top"), LIGHT)
    if clasp:
        L.dot(x + wide // 2, y + 1, clasp, BASE)


def hip_x(w, side, y=None, grow=0.9):
    """The trunk's edge at the hips on the near (left) or far (right) side, as a whole pixel."""
    y = w.J["hips"][1] + 1.0 if y is None else y
    left, right = w.b.torso_edges(y, grow)
    return int(math.floor(left)) if side == "near" else int(math.ceil(right))


def piping(w, layer, form, material, sides="bottom"):
    """A piped edge: the edge pixels of a garment's piece in another material."""
    L = w.p[layer] if isinstance(layer, str) else layer
    L.trim(form.mask & edge(form.mask, sides), material)


def cuffs(w, material, side="both", t0=0.8, grow=0.9):
    """Turned-back cuffs at the wrist."""
    for s in (("far", "near") if side == "both" else (side,)):
        low = w.p["arm_%s_low" % s]
        g = w.b.arm_low(s, grow).along(t0, 1.5)
        low.put(g, material)
        low.set(g.mask & (g.t <= t0 + 0.1), SHADOW)


# --- the Soul-Bound ---------------------------------------------------------------------------

@part("armor-sb-traveller", slot="armor", pack="armor-cast")
def sb_traveller(p, fig):
    """A fitted knee-length coat-tunic in brick crimson (Base) with a high collar and dark trim, cream cuffs, charcoal trousers (Trim), tall boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#a82a32")
    p.dye("trim", "charcoal")
    p.colour("edging", "#3b2a36")
    hips, sy = J["hips"][1], b.shoulder_y
    w.legs("trim")
    w.boots("leather-dark", top=0.06, grow=0.8, toe=0.4)
    w.top("base", neck="high", grow=0.7)
    w.sleeve("base", to=1.0, grow=0.7)
    cuffs(w, "linen", t0=0.84, grow=0.8)
    tails = w.skirt("base", to=knee_y(J) + 1.5, flare=1.6, split=hips + 2.5, hem="edging", grow=0.8)
    w.folds(tails, "skirt", every=5, start=0.3)
    w.front_line(top=sy - 2.0, to=hips - 1.5, tone=SHADOW)
    w.buttons("edging", top=sy + 1.0, to=hips - 3.0, every=3, dx=1.0, tone=BASE)
    w.belt("leather-dark", "brass", height=2)
    pouch(w, hip_x(w, "near") + 1, int(hips) + 1, "leather-dark", 3, 4)
    pouch(w, hip_x(w, "far") - 4, int(hips) + 1, "leather-dark", 3, 3)
    w.glove("leather-dark")
    # The driftwood herring on its cord.
    cx = int(math.floor(b.chest_line()(sy + 2.0)))
    p["torso"].dot(cx, int(sy) + 2, "wood-pale", BASE)


# --- the companions ---------------------------------------------------------------------------

@part("armor-brannock", slot="armor", pack="armor-cast")
def brannock(p, fig):
    """Brannock: a charcoal padded shirt (Base), chain to the hips, a battered iron breastplate edged in tarnished gold (Trim), one heavy pauldron, a smith's leather apron-skirt, iron-capped boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "charcoal")
    p.dye("trim", "old-gold")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("base")
    w.boots("leather-dark", top=0.3, grow=1.0, toe=0.8, cap="iron")
    # The padded shirt, its sleeves pushed up past the elbow, quilted in rows.
    w.sleeve("base", to=0.5, grow=1.0, puff=0.3)
    for s in ("far", "near"):
        g = b.arm_up(s, 1.0, cap=0.3)
        p["arm_%s_up" % s].shade(g.mask & (np.floor(g.t * 6) % 2 == 1) & (g.t > 0.3), -0.12)
    # The mail shirt to the hips.
    shirt = w.top("iron", neck="round", grow=0.9, to=hips + 2.5)
    mail(torso, shirt.mask)
    torso.set(shirt.mask & edge(shirt.mask, "bottom"), DEEP)
    # The breastplate over it, its edge in tarnished gold, a dent and a scratch.
    plate = w.chest("iron", grow=1.3, top=sy - 0.5, to=b.waist_y + 1.0, by=0.1)
    torso.trim(plate.mask & edge(plate.mask, "bottom"), "trim")
    torso.trim(plate.mask & edge(plate.mask, "top") & (np.abs(PX - J["neck"][0]) < 4.5 * fig.W), "trim")
    cx = b.chest_line()
    torso.set(plate.mask & (np.abs(PX - cx(sy + 4.0) - 0.5) < 0.6) & (PY > sy + 1.5), LIGHT)
    left, right = b.torso_edges(sy + 4.0)
    torso.stroke([(int(left) + 3, int(sy) + 3), (int(left) + 5, int(sy) + 6)], "iron", DEEP, over=True)
    # The apron-skirt and the wide belt.
    apron = w.skirt("leather-dark", to=knee_y(J) + 0.5, flare=1.2, grow=1.0, top=hips - 0.5)
    w.folds(apron, "skirt", every=6, start=0.25, depth=-0.14)
    belt = w.belt("leather", "iron", height=3, grow=1.2)
    bx = int(math.floor(cx(hips)))
    for dx, dy, tone in ((-2, 0, SHADOW), (1, 0, SHADOW), (-2, 2, DEEP), (1, 2, DEEP), (-2, 1, SHADOW), (1, 1, BASE)):
        torso.dot(bx + dx, int(round(hips - 1.5)) + dy, "iron", tone)
    # The battered flask at the far hip.
    fx = hip_x(w, "far") - 4
    flask = box(fx, int(hips) + 2, fx + 3, int(hips) + 6, light=0.66)
    p["skirt"].put(flask, "steel")
    p["skirt"].set(flask.mask & edge(flask.mask, "left bottom"), SHADOW)
    p["skirt"].dot(fx + 1, int(hips) + 1, "iron", BASE)
    # One heavy pauldron on the near shoulder, in three lames, and a bracer of leather on each forearm.
    w.pauldron("iron", "near", size=2.4 * (0.6 + 0.4 * fig.W), drop=0.62, layers=3)
    up = p["arm_near_up"]
    lame = b.arm_up("near", 0.6, cap=2.4 * (0.6 + 0.4 * fig.W)).along(-1, 0.62)
    up.trim(lame.mask & (lame.t >= 0.54), "trim")
    w.bracer("leather-dark", t0=0.2, t1=0.95, grow=0.9)


@part("armor-sera", slot="armor", pack="armor-cast")
def sera(p, fig):
    """Sera: a moss-green ranger's coat to mid-thigh (Base), belted, piped in cream, over an oatmeal shirt; olive trousers (Trim); tall laced boots; a bracer and a quiver."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "moss")
    p.dye("trim", "olive")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("trim")
    w.boots("leather-tan", top=0.05, grow=0.8, toe=0.4)
    laces(w, top=0.05)
    w.top("oatmeal", neck="v", grow=0.5)
    coat = w.top("base", neck="v", grow=0.9)
    w.collar("base", height=1.5, grow=0.6, by=-0.05)
    w.sleeve("base", to=1.0, grow=0.8)
    cuffs(w, "linen", t0=0.9, grow=0.85)
    hem_y = between(hips, knee_y(J), 0.5)
    tails = w.skirt("base", to=hem_y, flare=1.4, grow=0.9, hem="linen", split=hips + 3.0)
    w.folds(tails, "skirt", every=5, start=0.35)
    # Cream piping down the coat's closing.
    w.front_line(top=sy + 2.5, to=hips - 1.5, tone=SHADOW, dx=1.0)
    line = w.front_line(top=sy + 2.5, to=hips - 1.5, tone=BASE)
    torso.trim(line, "linen")
    w.belt("leather-tan", "brass", height=2)
    pouch(w, hip_x(w, "near") + 1, int(hips) + 1, "leather-tan", 3, 4)
    # The hunting knife beside it, and the quiver at the far hip with its grey fletchings.
    L = p["skirt"]
    kx = hip_x(w, "near") + 5
    L.put(box(kx, int(hips) + 1, kx + 1, int(hips) + 6, light=0.5), "leather-dark")
    L.dot(kx, int(hips), "bone", BASE)
    qx = hip_x(w, "far") - 2
    quiver = limb((qx + 0.5, hips + 7.0), (qx + 2.0, hips - 5.0), 1.6, round_start=True, round_end=False)
    L.put(quiver, "leather")
    L.set(quiver.mask & edge(quiver.mask, "left"), SHADOW)
    for dx, dy in ((1, -7), (2, -8), (3, -7), (2, -6), (3, -9)):
        L.dot(qx + dx, int(hips) + dy, "grey", LIGHT if dy < -7 else BASE)
    w.bracer("leather", "far", t0=0.15, t1=0.9, grow=1.0)
    w.glove("leather-tan", "far", grow=0.4)


@part("armor-mira", slot="armor", pack="armor-cast")
def mira(p, fig):
    """Mira: a cream blouse with full sleeves pushed up, an ink-blue laced bodice (Base), a long parchment skirt (Trim), and her satchel of scroll tubes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "ink-blue")
    p.dye("trim", "parchment")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.shoes("leather", toe=0.4)
    w.top("linen", neck="wide", grow=0.6)
    w.sleeve("linen", to=0.5, grow=1.0, puff=0.9)
    for s in ("far", "near"):
        g = b.arm_up(s, 1.0, cap=0.9)
        p["arm_%s_up" % s].set(g.mask & (g.t >= g.t[g.mask].max() - 0.12), SHADOW)
    # The bodice: from under the bust to the hips, laced up the front over the blouse.
    bodice = b.torso(1.0).where((PY > sy + 4.0) & (PY <= hips + 0.5))
    torso.put(bodice, "base")
    torso.set(bodice.mask & edge(bodice.mask, "top"), LIGHT)
    gap = w.opening("linen", width=0.6, top=sy + 4.5, to=hips - 1.0)
    ys = np.floor(PY).astype(int)
    torso.trim(gap & (ys % 2 == 0), "leather-dark")
    # The long skirt, worn at the hem.
    gown = w.skirt("trim", to=ankle_y(J) + 4.0, flare=3.2, grow=1.0, top=hips - 0.5)
    w.folds(gown, "skirt", every=5, start=0.25, lean=0.04, depth=-0.13)
    w.belt("leather", "brass", height=2)
    # The satchel across the body: its strap from the far shoulder, the bag at the near hip, three scroll tubes strapped to it.
    left, right = b.torso_edges(sy + 1.0)
    sx = hip_x(w, "near")
    w.strap("leather", (int(right) - 2, int(sy) - 1), (sx + 2, int(hips) - 1), width=1, tone=SHADOW)
    L = p["skirt"]
    bag = box(sx - 1, int(hips) + 1, sx + 6, int(hips) + 8, light=0.56)
    L.put(bag, "leather")
    L.set(bag.mask & edge(bag.mask, "bottom left"), SHADOW)
    flap = box(sx - 1, int(hips) + 1, sx + 6, int(hips) + 4, light=0.7)
    L.put(flap, "leather")
    L.set(flap.mask & edge(flap.mask, "bottom"), DEEP)
    L.dot(sx + 2, int(hips) + 4, "brass", BASE)
    for i in range(3):
        tx = sx - 2 + i * 2
        L.put(box(tx, int(hips) - 2 - (i % 2), tx + 2, int(hips) + 1, light=0.62), "leather-tan")
        L.dot(tx, int(hips) - 2 - (i % 2), "parchment", LIGHT)
        L.dot(tx + 1, int(hips) - 2 - (i % 2), "parchment", BASE)


@part("armor-kael", slot="armor", pack="armor-cast")
def kael(p, fig):
    """Kael: a close dark leather coat in layered panels (Base), a charcoal half-cloak, a wide ember-red sash (Trim), grey trousers, soft boots with wrapped legs."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "leather-black")
    p.dye("trim", "ember")
    p.colour("slate", "#565864")
    p.colour("cloak", "#50505e")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("slate")
    w.boots("leather-black", top=0.82, grow=0.7, toe=0.3, sole="leather-dark")
    for s in ("far", "near"):
        g = b.shin(s, 0.8).along(0.08, 0.84)
        p["leg_%s_low" % s].put(g, "charcoal")
    wraps(w, top=0.08, to=0.84, bands=4)
    coat = w.top("base", neck="high", grow=0.8, to=hips + 3.0)
    torso.set(coat.mask & edge(coat.mask, "bottom"), DEEP)
    w.sleeve("base", to=1.0, grow=0.7)
    # Layered panels: a lit seam across the chest and the ribs; straps and buckles over them.
    for y in (sy + 5.0, sy + 9.0):
        l, r = b.torso_edges(y, 0.8)
        torso.set(coat.mask & (np.floor(PY) == math.floor(y)), SHADOW)
    l, r = b.torso_edges(sy + 2.0, 0.8)
    w.strap("leather", (int(l) + 1, int(sy) + 1), (int(r) - 1, int(sy) + 7), width=1, tone=BASE)
    w.strap("leather", (int(l) + 1, int(sy) + 6), (int(r) - 2, int(sy) + 2), width=1, tone=BASE)
    cx = int(math.floor(b.chest_line()(sy + 4.0)))
    torso.dot(cx, int(sy) + 4, "silver", LIGHT)
    torso.dot(cx - 3, int(sy) + 3, "silver", BASE)
    # The half-cloak over the shoulders, its hood hanging behind the neck.
    nk = J["neck"]
    hood = ball((nk[0] - 4.5, sy - 2.2), 2.9, 2.5)
    torso.put(hood, "cloak", by=-0.08)
    mantle(w, "cloak", drop=2.6, grow=1.2, cap=0.8, arm=0.36)
    # The sash, wound twice, its ends hanging at the far hip.
    sash = b.torso(1.1).where((PY > hips - 4.0) & (PY <= hips + 0.2))
    torso.put(sash, "trim")
    torso.set(sash.mask & (np.floor(PY) == math.floor(hips - 2.0)), SHADOW)
    torso.set(sash.mask & edge(sash.mask, "bottom"), DEEP)
    L = p["skirt"]
    fx = hip_x(w, "far")
    L.put(limb((fx - 2.5, hips - 1.0), (fx - 1.0, hips + 9.0), [(0, 1.5), (1, 1.1)], round_start=False, round_end=False), "trim")
    L.put(limb((fx - 4.5, hips - 1.0), (fx - 5.0, hips + 6.5), [(0, 1.2), (1, 0.9)], round_start=False, round_end=False), "trim", by=-0.14)
    L.set(L.of("trim") & edge(L.of("trim"), "bottom"), DEEP)
    L.put(ball((fx - 3.0, hips - 1.5), 1.7), "trim", by=0.08)
    w.glove("leather-black")
    # Lockpicks in a strap on the near forearm.
    g = b.arm_low("near", 0.8).along(0.35, 0.5)
    p["arm_near_low"].trim(g, "leather")
    p["arm_near_low"].set(g.mask & (g.u > 0.1) & (g.u < 0.5), LIGHT)


# --- the docks --------------------------------------------------------------------------------

@part("armor-corra", slot="armor", pack="armor-cast")
def corra(p, fig):
    """Corra: a cove-blue knitted shawl knotted at the front (Base), an oatmeal blouse, a long oiled-brown apron over a long brown skirt (Trim), a ball of twine at her belt."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "cove-blue")
    p.dye("trim", "brown")
    p.colour("oilcloth", "#8a6a44", "leather")
    p.colour("kerchief", "#8fa6c0")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.shoes("leather-dark", toe=0.4)
    w.top("oatmeal", neck="round", grow=0.7)
    w.sleeve("oatmeal", to=0.56, grow=0.9, puff=0.3)
    gown = w.skirt("trim", to=ankle_y(J) + 3.5, flare=3.0, grow=1.0, top=hips - 0.5)
    w.folds(gown, "skirt", every=5, start=0.25, lean=0.03, depth=-0.13)
    # The apron: a bib on the chest and a long panel down the front of the skirt.
    cx = b.chest_line()
    bib = b.torso(0.9).where((PY > sy + 5.0) & (PY <= hips + 0.5) & (np.abs(PX - cx(sy + 8.0)) < 4.2 * fig.W))
    torso.put(bib, "oilcloth")
    L = p["skirt"]
    c0 = cx(hips)
    panel = gown.where((np.abs(PX - c0 + 0.5 - (PY - hips) * 0.02) < 4.6 * fig.W + (PY - hips) * 0.07) & (PY < ankle_y(J) - 1.5))
    L.put(panel, "oilcloth")
    L.set(panel.mask & edge(panel.mask, "bottom"), SHADOW)
    L.set(panel.mask & edge(panel.mask, "left"), SHADOW)
    w.belt("leather-dark", None, height=1, y=hips - 1.0)
    # The shawl round the shoulders, its ends knotted on the chest, and the kerchief at the throat.
    shawl = mantle(w, "base", drop=5.5, grow=1.4, cap=0.9, arm=0.5)
    ys = np.floor(PY).astype(int)
    torso.shade(shawl.mask & (ys % 2 == 0) & ~edge(shawl.mask, "bottom"), -0.07)
    kx, ky = int(math.floor(cx(sy + 5.0))), int(sy) + 5
    knot = box(kx - 1, ky, kx + 2, ky + 2, light=0.7)
    torso.put(knot, "base")
    torso.set(knot.mask & edge(knot.mask, "bottom"), SHADOW)
    for x in (kx - 1, kx + 1):
        tail = box(x, ky + 2, x + 1, ky + 5, light=0.6)
        torso.put(tail, "base")
        torso.set(tail.mask & edge(tail.mask, "bottom"), SHADOW)
    nk = J["neck"]
    scarf = b.neck(0.5).where((PY > sy - 4.6) & (PY <= sy - 1.6))
    torso.put(scarf, "kerchief")
    # The ball of tarred twine and the wooden needle on a cord.
    tx = hip_x(w, "near") + 2
    L.put(ball((tx + 0.5, hips + 4.5), 2.2), "tar", by=0.1)
    L.dot(tx, int(hips) + 3, "rope", BASE, keep=False)
    L.dot(tx - 1, int(hips) + 1, "rope", SHADOW, keep=False)
    L.dot(tx - 1, int(hips) + 2, "rope", SHADOW, keep=False)


@part("armor-fisher", slot="armor", pack="armor-cast")
def fisher(p, fig):
    """Old Tomas: a thick grey knitted jumper (Trim), a sleeveless mustard oilskin smock over it (Base), canvas trousers rolled at the shin, tall tarred sea boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "mustard", "leather")
    p.dye("trim", "grey")
    p.colour("canvas", "#a89a7c")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("canvas", to=0.72, flare=0.5)
    for s in ("far", "near"):
        g = b.shin(s, 1.1).along(0.3, 0.46)
        p["leg_%s_low" % s].put(g, "canvas", by=0.1)
        p["leg_%s_low" % s].set(g.mask & (g.t >= 0.4), SHADOW)
    w.boots("tar", top=0.42, grow=0.9, toe=0.7, sole="leather-dark")
    w.top("trim", neck="high", grow=0.8)
    w.sleeve("trim", to=1.0, grow=1.0, puff=0.2)
    ys = np.floor(PY).astype(int)
    for s in ("far", "near"):
        for bone, f in (("up", b.arm_up(s, 1.0, cap=0.2)), ("low", b.arm_low(s, 1.0))):
            p["arm_%s_%s" % (s, bone)].shade(f.mask & (np.floor(f.t * 7) % 2 == 1), -0.09)
        cuffs(w, "trim", s, t0=0.86, grow=1.2)
    # The smock: sleeveless, open at the neck, to mid-thigh, cracked and patched.
    smock = b.torso(1.3).where((PY > sy - 1.6) & (PY <= hips + 0.5))
    cx = b.chest_line()
    smock = smock.without((np.abs(PX - cx(sy + 1.0)) * 1.2 + (PY - (sy - 2.5)) < 5.0))
    torso.put(smock, "base")
    hem_y = between(hips, knee_y(J), 0.55)
    tails = w.skirt("base", to=hem_y, flare=1.6, grow=1.3, top=hips - 0.5)
    w.folds(tails, "skirt", every=6, start=0.3, depth=-0.14)
    L = p["skirt"]
    px = hip_x(w, "near") + 2
    patch = box(px, int(hips) + 4, px + 3, int(hips) + 7, light=0.5)
    L.trim(patch, "leather-pale")
    L.set(patch.mask & edge(patch.mask, "bottom left") & L.mask, SHADOW)
    w.front_line(top=sy + 3.0, to=hips, tone=SHADOW)
    w.belt("rope", None, height=1, y=hips - 1.0, grow=1.4)
    # The brass hook on its cord.
    hx = int(math.floor(cx(hips))) + 2
    L.dot(hx, int(hips) + 1, "rope", SHADOW, keep=False)
    L.dot(hx, int(hips) + 2, "brass", LIGHT)
    L.dot(hx, int(hips) + 3, "brass", BASE)
    L.dot(hx - 1, int(hips) + 3, "brass", SHADOW)


@part("armor-grell", slot="armor", pack="armor-cast")
def grell(p, fig):
    """Bosun Grell: an open knee-length coat in raspberry red (Base) with brass buttons, an oatmeal shirt half unlaced, a broad belt, dark canvas trousers (Trim), heavy boots, and a steel hook for his far hand."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "raspberry")
    p.dye("trim", "#3e3a44")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("trim")
    w.boots("leather-dark", top=0.35, grow=1.0, toe=0.8, cuff="leather")
    w.top("oatmeal", neck="v", grow=0.6)
    cx = b.chest_line()
    # The coat, open: its two fronts either side of a wide strip of shirt and belly.
    coat = b.torso(1.2).where(PY > sy - 2.4)
    c = cx(sy + 6.0)
    gap = (np.abs(PX - c - (PY - sy) * 0.03) < 3.4 * fig.W + (PY - sy) * 0.05)
    fronts = coat.without(gap)
    torso.put(fronts, "base")
    torso.set(fronts.mask & edge(fronts.mask, "right") & (PX < c), SHADOW)
    torso.set(fronts.mask & edge(fronts.mask, "left") & (PX > c), LIGHT)
    # Its buttons down the near front.
    for y in np.arange(sy + 3.0, hips - 2.0, 4.0):
        x = int(math.floor(cx(y) - 3.4 * fig.W - (y - sy) * 0.05)) - 1
        torso.dot(x, int(y), "brass", LIGHT)
    w.sleeve("base", to=1.0, grow=1.0, puff=0.3)
    cuffs(w, "base", t0=0.84, grow=1.3)
    for s in ("far", "near"):
        g = b.arm_low(s, 1.3).along(0.84, 1.5)
        p["arm_%s_low" % s].set(g.mask & (g.t >= g.t[g.mask].max() - 0.1), SHADOW)
    w.belt("leather", None, height=3, grow=0.9)
    bx, by = int(math.floor(cx(hips))), int(round(hips - 1.5))
    buckle = box(bx - 2, by, bx + 2, by + 3, light=0.7)
    torso.put(buckle, "brass")
    torso.set(buckle.mask & edge(buckle.mask, "bottom left"), SHADOW)
    torso.dot(bx - 1, by + 1, "leather", SHADOW)
    torso.dot(bx, by + 1, "leather", SHADOW)
    # The coat's skirts to the knee, open down the front.
    tails = w.skirt("base", to=knee_y(J) + 1.0, flare=1.8, grow=1.2, top=hips + 1.5)
    L = p["skirt"]
    open_front = (np.abs(PX - cx(hips) - (PY - hips) * 0.02) < 3.6 * fig.W + (PY - hips) * 0.12)
    L.erase(tails.mask & open_front)
    left_tail = L.mask & (PX < cx(hips))
    L.set(left_tail & edge(L.mask, "right"), SHADOW)
    L.set(L.mask & edge(L.mask, "bottom"), DEEP)
    w.folds(tails, "skirt", every=6, start=0.3, depth=-0.14)
    # The hook: a leather cuff over the stump and a steel hook curling forward.
    hand = p["hand_far"]
    cuff = b.fist("far", 0.5)
    hand.put(cuff, "leather-dark")
    fc = b.fist_centre("far")
    hand.set(cuff.mask & edge(cuff.mask, "bottom"), DEEP)
    pts = [(fc[0], fc[1] + 1.5), (fc[0] + 0.3, fc[1] + 5.0), (fc[0] + 2.2, fc[1] + 6.6), (fc[0] + 4.2, fc[1] + 5.2), (fc[0] + 4.4, fc[1] + 3.2)]
    for a, c2 in zip(pts[:-1], pts[1:]):
        hand.put(limb(a, c2, 0.8), "steel")
    w.glove("leather-dark", "near", grow=0.4)


def _watch(p, fig, captain):
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "navy")
    p.dye("trim", "gold" if captain else "brass")
    hips, sy = J["hips"][1], b.shoulder_y
    torso = p["torso"]
    w.legs("base")
    for s in ("far", "near"):
        p["leg_%s_up" % s].shade(b.thigh(s, 0.6).mask, -0.05)
    w.boots("leather-black", top=0.3, grow=0.9, toe=0.6, cuff="leather-black" if captain else None)
    coat = w.top("base", neck="high", grow=1.0)
    w.sleeve("base", to=1.0, grow=1.0, puff=0.2)
    cuffs(w, "trim" if captain else "base", t0=0.86, grow=1.2)
    hem_y = between(hips, knee_y(J), 0.5)
    tails = w.skirt("base", to=hem_y, flare=1.5, grow=1.0, hem="trim" if captain else None)
    w.folds(tails, "skirt", every=6, start=0.35, depth=-0.14)
    w.front_line(top=sy - 1.0, to=hips - 1.5, tone=SHADOW)
    w.buttons("trim", top=sy + 1.0, to=hips - 2.5, every=3, dx=1.0)
    cx = b.chest_line()
    if captain:
        w.buttons("trim", top=sy + 1.0, to=hips - 2.5, every=3, dx=-2.0)
        # A steel gorget at the throat and a crimson sash from the far shoulder.
        gorget = b.torso(1.2).where((PY > sy - 2.6) & (PY <= sy + 0.6) & (np.abs(PX - J["neck"][0]) < 4.4 * fig.W))
        torso.put(gorget, "steel", by=0.1)
        torso.set(gorget.mask & edge(gorget.mask, "bottom"), SHADOW)
        l, r = b.torso_edges(sy + 1.0, 1.0)
        l2, _ = b.torso_edges(hips - 2.0, 1.0)
        w.strap("crimson", (int(r) - 1, int(sy) + 1), (int(l2) + 1, int(hips) - 2), width=2)
        for s in ("far", "near"):
            g = b.arm_up(s, 1.0, cap=0.5).along(-1, 0.1)
            p["arm_%s_up" % s].put(g, "trim", by=0.1)
    else:
        # The Watch's badge: a small brass lantern on the near breast.
        x, y = int(math.floor(cx(sy + 4.0))) - 4, int(sy) + 3
        torso.dot(x, y, "trim", LIGHT)
        torso.dot(x, y + 1, "trim", BASE)
        torso.dot(x + 1, y + 1, "trim", SHADOW)
    w.belt("leather", "trim", height=2)
    w.glove("leather-black" if captain else "leather-dark", grow=0.4)


@part("armor-watch", slot="armor", pack="armor-cast")
def watch(p, fig):
    """The City Watch: a navy coat to mid-thigh over a padded jack (Base), brass buttons and a lantern badge (Trim), navy trousers, black boots."""
    _watch(p, fig, False)


@part("armor-watch-captain", slot="armor", pack="armor-cast")
def watch_captain(p, fig):
    """The Watch's captain: the same coat, finer, with gold buttons in two rows, gold cuffs and hem, a steel gorget and a crimson sash."""
    _watch(p, fig, True)
