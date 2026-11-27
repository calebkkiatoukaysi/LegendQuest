"""
The realm's soldiers and the people of the later acts: the abbey's sisters, Aldric and Brenna, Sir
Corwin and his squire, the old relief column and its pikemen, the recruits, the Protectorate's
watchmen, wardens and its Shadow, the prisoner in the cell, and Maleficio in his high-backed robes.

They're told apart by one big shape each, which is what reads at the size the game shows them: a
white tabard with a gold sun, a violet tabard with a gold crown, a violet sash across dark leathers,
one bright pauldron on an ash-grey kit, a fan of collar behind a head, a long grey habit and a white
apron. Mail is drawn quietly (rows of links on the trunk, rings round a limb, both only a tone
under the metal), since a busy weave shimmers when a limb turns.

Base and Trim are each outfit's two biggest colours, as everywhere in the kit.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import cuffs, hip_x, pouch, wraps
from .armor_player import IX, IY, ankle_y, below_belt, hem_back, knee_y, lit_rim, ragged, rim, step
from .armor_town import apron, long_skirt

np = canvas.np

PACK = "armor-realm"


# --- the armourer's and the tailor's pieces this batch is cut from --------------------------------

def _length(a, b):
    return math.hypot(b[0] - a[0], b[1] - a[1])


def links(p, material, keys=("torso", "skirt"), every=3):
    """Mail on the trunk and what hangs from it: rows of links, each row a run of dashes a tone under the metal, the rows half-offset."""
    for key in keys:
        if key not in p.layers:
            continue
        L = p.layers[key]
        m = L.of(material)
        if m.any():
            row = IY // every
            step(L, m & (IY % every == 0) & ((IX + row * 2) % 4 != 3), -1)


def rings(L, form, length, material, every=3):
    """Mail (or quilting) round a limb: a ring a tone darker every few pixels along it, which stays a clean line however the limb turns."""
    m = form.mask & L.of(material) & (np.floor(form.t * length).astype(np.int32) % every == every - 1)
    step(L, m, -1)


def mail_sleeves(w, material, to=0.5, grow=1.2, puff=0.3):
    """Mail sleeves from the shoulder to `to` along the arm, ringed."""
    b, J = w.b, w.J
    w.sleeve(material, to=to, grow=grow, puff=puff)
    for s in ("far", "near"):
        rings(w.p["arm_%s_up" % s], b.arm_up(s, grow, cap=puff), _length(J["shoulder_" + s], J["elbow_" + s]), material)
        if to > 0.5:
            rings(w.p["arm_%s_low" % s], b.arm_low(s, grow), _length(J["elbow_" + s], J["wrist_" + s]), material)


def mail_legs(w, material, grow=0.7):
    """Mail chausses, ringed down each leg."""
    b, J = w.b, w.J
    w.legs(material, grow=grow)
    for s in ("far", "near"):
        rings(w.p["leg_%s_up" % s], b.thigh(s, grow), _length(J["hip_" + s], J["knee_" + s]), material, every=4)
        rings(w.p["leg_%s_low" % s], b.shin(s, grow), _length(J["knee_" + s], J["ankle_" + s]), material, every=4)


def channels(L, mask, cx, every=3, by=-1):
    """Quilting sewn in upright channels: a stitched column every few pixels, counted from the front ridge so it sits the same on every build."""
    step(L, mask & ((IX - int(math.floor(cx))) % every == 0), by)


def plate_arm(w, s, metal, pauldron=None, size=2.0, drop=0.5, lames=2, edging=None, gauntlet=None, upper=True):
    """An arm in plate: a pauldron of lames (in another metal if named, its lames edged in `edging`), a rerebrace, a couter, a vambrace and a gauntlet."""
    p, b, J = w.p, w.b, w.J
    up, low, hand = p["arm_%s_up" % s], p["arm_%s_low" % s], p["hand_%s" % s]
    k = 0.93 if s == "far" else 1.0
    if upper:
        rere = b.arm_up(s, 0.9).along(0.5, 0.86)
        up.put(rere, metal)
        rim(up, rere, "bottom", -1)
    w.pauldron(pauldron or metal, side=s, size=size, drop=drop, layers=lames, rim=edging)
    lit_rim(up, b.arm_up(s, 0.6, cap=size).along(-1, drop), "top")
    vam = b.arm_low(s, 1.0).along(0.26, 0.96)
    low.put(vam, metal, by=0.04)
    rim(low, vam, "bottom", -1)
    e = J["elbow_" + s]
    couter = ball((e[0], e[1] + 0.6), b.r["elbow"] * k + 1.5)
    low.put(couter, metal, by=0.08)
    if edging:
        low.trim(couter.mask & edge(couter.mask, "bottom"), edging)
    else:
        step(low, couter.mask & edge(couter.mask, "bottom"), -1)
    glove = gauntlet or metal
    g = b.fist(s, 0.7)
    hand.put(g, glove)
    cy = b.fist_centre(s)[1]
    step(hand, g.mask & (IY == int(math.floor(cy + 0.8))), -1)
    cuff = b.arm_low(s, 1.5).along(0.86, 1.5)
    low.put(cuff, glove, by=0.06)
    lit_rim(low, cuff, "top")


def plate_legs(w, metal, edging=None, cuisse=True, foot=True):
    """Legs in plate: cuisses, knee cops, greaves and sabatons; `edging` gilds the knee cops' lower edge."""
    p, b, J = w.p, w.b, w.J
    if cuisse:
        w.cuisse(metal, t0=0.08, t1=0.9, grow=1.1)
        for s in ("far", "near"):
            lit_rim(p["leg_%s_up" % s], b.thigh(s, 1.1).along(0.08, 0.2), "top")
    w.greave(metal, t0=0.1, t1=1.3 if foot else 0.82, grow=0.9, knee=metal)
    if edging:
        for s in ("far", "near"):
            kn = J["knee_" + s]
            cop = ball((kn[0] + 0.4, kn[1] + 0.3), b.r["knee"] + 0.9 + 0.5)
            p["leg_%s_low" % s].trim(cop.mask & edge(cop.mask, "bottom"), edging)
    if foot:
        for s in ("far", "near"):
            L = p["foot_%s" % s]
            f = b.foot(s, 0.5, 0.5)
            L.put(f, metal)
            x0, y0, x1, y1 = f.box()
            step(L, f.mask & (IY == y1 - 1), -2)
            step(L, f.mask & (IY == y0 + (y1 - y0) // 2), -1)
        side = b.foot_side(J["ankle_near"], 1.0, 0.5, 0.5)
        L = p["foot_near.side"]
        L.put(side, metal)
        x0, y0, x1, y1 = side.box()
        step(L, side.mask & (IY == y1 - 1), -2)


def breastplate(w, metal, grow=1.5, to=None, glint=True, by=0.08):
    """A breastplate from the collarbone to the waist, a lit line just above its lower edge and one glint high on it."""
    b = w.b
    torso = w.p["torso"]
    sy = b.shoulder_y
    f = w.chest(metal, grow=grow, top=sy - 1.4, to=b.waist_y + 1.0 if to is None else to, by=by)
    low = f.mask & edge(f.mask, "bottom")
    step(torso, shift(low, 0, -1) & f.mask, +1)
    if glint:
        gx, gy = int(b.chest_line()(sy + 2.5)) + 1, int(sy + 2)
        torso.set(f.mask & (np.abs(IX - gx) + np.abs(IY - gy) * 2 <= 2), SHINE)
    return f


def tabard(w, material, to, grow=1.5, v=4.6, flare=1.2, hem=None, split=None, by=0.03):
    """A sleeveless tabard: over the trunk from the shoulders, a shallow V at the neck, and hanging on the skirt's piece to a height."""
    b, J = w.b, w.J
    torso = w.p["torso"]
    sy = b.shoulder_y
    f = b.torso(grow).where((PY > sy - 2.6) & (PY <= J["hips"][1] + 0.5))
    cx = b.chest_line()(sy + 2.0)
    f = f.without(np.abs(PX - cx) * 1.15 + (PY - (sy - 3.0)) < v)
    torso.put(f, material, by=by)
    sk = w.skirt(material, to=to, flare=flare, top=J["hips"][1] - 0.5, grow=grow, hem=hem, split=split)
    return f, sk


def on(L, x, y):
    """Whether a piece has a pixel at a place."""
    r, c = canvas.OY + int(y), canvas.OX + int(x)
    return 0 <= r < canvas.HEIGHT and 0 <= c < canvas.WIDTH and bool(L.mat[r, c])


def sun(L, cx, cy, material, r=2, rays=True):
    """A sun badge: a disc 2r+1 across at a pixel, with eight short rays, only on what's there."""
    disc = ball((cx + 0.5, cy + 0.5), r + 0.5)
    L.trim(disc, material, by=0.1)
    L.set(disc.mask & edge(disc.mask, "bottom") & L.of(material), SHADOW)
    if not rays:
        return
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        for k in (r + 2, r + 3) if r > 2 else (r + 2,):
            if on(L, cx + dx * k, cy + dy * k):
                L.dot(cx + dx * k, cy + dy * k, material, BASE)
    d = r + 1
    for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        if on(L, cx + dx * d, cy + dy * d):
            L.dot(cx + dx * d, cy + dy * d, material, BASE)


def crown(L, x, y, material="gold"):
    """The Protectorate's crown: three points over a band, five pixels wide and three tall, from its top left."""
    for dx in (0, 2, 4):
        L.dot(x + dx, y, material, SHINE if dx == 2 else LIGHT)
    for dx in range(5):
        L.dot(x + dx, y + 1, material, LIGHT, keep=False)
        L.dot(x + dx, y + 2, material, SHADOW if dx in (0, 4) else BASE, keep=False)


def sash(w, material="violet", badge="gold", half=2.2):
    """A sash bound across the body from the near shoulder to the far hip, lit as what it lies on, with a crown badge pinned to it."""
    b, J = w.b, w.J
    torso = w.p["torso"]
    sy, hips = b.shoulder_y, J["hips"][1]
    l, _ = b.torso_edges(sy + 0.5, 1.3)
    _, r = b.torso_edges(hips - 3.0, 1.3)
    a, c = (l + 1.5, sy - 2.5), (r + 1.0, hips - 3.5)
    dx, dy = c[0] - a[0], c[1] - a[1]
    d = ((PX - a[0]) * dy - (PY - a[1]) * dx) / math.hypot(dx, dy)
    m = (np.abs(d) <= half) & torso.mask & (PY <= hips - 1.5)
    torso.trim(m, material, by=0.05)
    step(torso, m & edge(m, "bottom"), -1)
    if badge:
        mx, my = a[0] + dx * 0.42, a[1] + dy * 0.42
        crown(torso, int(round(mx)) - 2, int(round(my)) - 1, badge)
    return m


def scarf_roll(w, material, grow=1.5, top=4.6, to=1.2, by=0.05):
    """Something soft wound round the neck: a scarf, a coif pushed down, a mask pulled off the face."""
    b = w.b
    sy = b.shoulder_y
    torso = w.p["torso"]
    f = b.neck(grow).where((PY > sy - top) & (PY <= sy - to))
    torso.put(f, material, by=by)
    step(torso, f.mask & edge(f.mask, "bottom"), -1)
    return f


def snow(w):
    """Snow on a pair of boots: a white line along the top of each foot."""
    for key in ("foot_far", "foot_near", "foot_near.side"):
        L = w.p[key]
        m = L.mask & edge(L.mask, "top")
        L.trim(m & (shift(m, 1, 0) | shift(m, -1, 0)), "white", tone=LIGHT)


# --- the abbey ------------------------------------------------------------------------------------

def _habit(p, fig, lay):
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    if lay:
        w.shoes("wood-pale", sole="wood", grow=0.7, toe=0.5)
    else:
        w.shoes("leather-dark")
    w.top("base", neck="high", grow=0.9)
    w.sleeve("base", to=1.0, grow=0.9, puff=0.2, flare=0.9)
    w.belt("rope", None, height=1, y=hips - 0.5)
    long_skirt(w, "base", flare=2.6)
    sk = p["skirt"]
    if lay:
        # The work apron, with a bib, and a pocket of seed packets.
        ap = apron(w, "trim", to=ankle_y(w, 0.35), wide=0.74, bib=True)
        cx = int(math.floor(b.chest_line()(hips))) - 1
        py = int(knee_y(w, 0.45))
        pocket = box(cx - 3, py, cx + 2, py + 4)
        step(sk, pocket.mask & ap.mask, -1)
        sk.dot(cx - 2, py - 1, "linen", LIGHT, keep=False)
        sk.dot(cx - 1, py - 1, "linen", BASE, keep=False)
        sk.dot(cx + 1, py - 1, "moss", LIGHT, keep=False)
        sk.dot(cx - 2, py - 2, "linen", LIGHT, keep=False)
        sk.dot(cx + 1, py - 2, "moss", LIGHT, keep=False)
    else:
        # The white collar lying on the shoulders, and the linen apron with its honey stain.
        col = b.torso(1.0).where(PY <= sy + 0.6)
        torso.put(col, "linen", by=0.04)
        step(torso, col.mask & edge(col.mask, "bottom"), -1)
        w.collar("linen", height=1.6, grow=0.6)
        ap = apron(w, "trim", to=ankle_y(w, 0.45), wide=0.7)
        cx = int(math.floor(b.chest_line()(hips)))
        hy = int(knee_y(w, 0.7))
        stain = ball((cx - 1.0, hy + 0.5), 2.6, 1.6)
        sk.trim(stain.mask & ap.mask, "honey", by=0.1)
    # The rope's end and the little carved bee on its cord, at the far hip.
    x = hip_x(w, "far", grow=1.1) - 2
    y = int(below_belt(w)) - 1
    sk.stroke([(x, y), (x, y + 5)], "rope", SHADOW, over=True)
    for dy, tone in ((6, LIGHT), (7, DEEP), (8, BASE)):
        sk.dot(x, y + dy, "wood-pale", tone, keep=False)
        sk.dot(x + 1, y + dy, "wood-pale", tone if tone == DEEP else SHADOW, keep=False)


@part("armor-abbey-habit", slot="armor", pack=PACK)
def abbey_habit(p, fig):
    """The abbey habit: an ankle-length habit of soft grey wool (Base) with a white collar, a rope belt with a carved bee, a white linen apron a little stained with honey (Trim), dark shoes."""
    p.dye("base", "#9a98a6")
    p.dye("trim", "white")
    p.colour("honey", "#e6c98a")
    _habit(p, fig, False)


@part("armor-abbey-lay", slot="armor", pack=PACK)
def abbey_lay(p, fig):
    """A lay sister's habit: undyed oatmeal wool to the ankle (Base), a brown work apron with a pocket of seed packets (Trim), a rope belt with a bee charm, clogs."""
    p.dye("base", "oatmeal")
    p.dye("trim", "#80583a")
    _habit(p, fig, True)


# --- Aldric and Brenna ----------------------------------------------------------------------------

@part("armor-aldric", slot="armor", pack=PACK)
def aldric(p, fig):
    """Aldric's worn plate: a dented steel breastplate, rounded pauldrons, vambraces and greaves that don't quite match (Base), over mail and a faded red padded jack (Trim), a battered sword belt, old boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "steel")
    p.dye("trim", "#a4524a")
    p.colour("worn-steel", "#7f8698", "metal")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("dark-brown")
    w.boots("leather", top=0.5, grow=0.8, toe=0.5, cuff="leather-dark")
    # The jack: its collar, its sleeves and its skirt show round the mail.
    w.top("trim", neck="high", grow=0.7)
    w.sleeve("trim", to=1.0, grow=0.8)
    w.skirt("trim", to=knee_y(w, 0.5) + 2.0, flare=1.1, top=hips - 0.5, grow=1.1)
    # The mail: a shirt to the hips with short sleeves and a skirt to mid-thigh.
    w.top("iron", neck="round", grow=1.2, to=hips + 0.5)
    mail_sleeves(w, "iron", to=0.36, grow=1.2, puff=0.3)
    hem = w.skirt("iron", to=knee_y(w, 0.5), flare=0.9, top=hips - 0.5, grow=1.3)
    links(p, "iron")
    step(sk, hem.mask & edge(hem.mask, "bottom"), -1)
    # The plate: the breastplate, with a dent and a long scratch; greaves and a knee cop each.
    plate = breastplate(w, "base")
    l, r = b.torso_edges(sy + 5.0, 1.5)
    torso.stroke([(int(l) + 3, int(sy) + 5), (int(l) + 6, int(sy) + 8)], "base", DEEP, over=True)
    torso.stroke([(int(r) - 5, int(sy) + 1), (int(r) - 3, int(sy) + 2)], "base", SHADOW, over=True)
    w.greave("base", side="near", t0=0.1, t1=0.6, grow=0.9, knee="worn-steel")
    w.greave("worn-steel", side="far", t0=0.1, t1=0.6, grow=0.9, knee="base")
    # The arms: a rounded pauldron and a vambrace each side, the near pair from another harness.
    for s, metal in (("far", "base"), ("near", "worn-steel")):
        w.pauldron(metal, side=s, size=2.1, drop=0.52, layers=1)
        lit_rim(p["arm_%s_up" % s], b.arm_up(s, 0.6, cap=2.1).along(-1, 0.52), "top")
        w.bracer(metal, side=s, t0=0.16, t1=0.9, grow=1.0)
        lit_rim(p["arm_%s_low" % s], b.arm_low(s, 1.0).along(0.16, 0.3), "top")
    w.glove("leather-dark")
    # The sword belt: one belt at the waist and a second slung low to the far hip, where the scabbard hangs.
    w.belt("leather", "brass", height=2)
    x0, x1 = hip_x(w, "near", grow=1.3), hip_x(w, "far", grow=1.3)
    y = int(below_belt(w))
    sk.stroke([(x0 + 1, y), (x1 - 1, y + 5)], "leather-dark", BASE, over=True)
    sk.stroke([(x0 + 1, y + 1), (x1 - 1, y + 6)], "leather-dark", SHADOW, over=True)


def _brenna(p, fig, sworn):
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#4e4858", "leather")
    p.dye("trim", "#9a97a2")
    p.colour("soot", "#474250")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("soot")
    # Boots wrapped in grey cloth to the knee.
    w.boots("leather-dark", top=0.86, grow=0.8, toe=0.4)
    for s in ("far", "near"):
        g = b.shin(s, 0.9).along(0.04, 0.88)
        p["leg_%s_low" % s].put(g, "trim")
    wraps(w, top=0.04, to=0.88, bands=5, by=-0.2)
    # The mail shirt: its sleeves to the elbow and its hem show round the jerkin.
    w.top("iron", neck="round", grow=0.9, to=hips + 0.5)
    mail_sleeves(w, "iron", to=0.5, grow=0.9, puff=0.2)
    hem = w.skirt("iron", to=knee_y(w, 0.42), flare=0.9, top=hips - 0.5, grow=1.1)
    links(p, "iron")
    step(sk, hem.mask & edge(hem.mask, "bottom"), -1)
    # The jerkin: a stiff sleeveless body with a short skirt, a seam down the front.
    body = b.torso(1.3).where((PY > sy - 2.2) & (PY <= hips + 0.5))
    cx = b.chest_line()
    body = body.without(np.abs(PX - cx(sy + 2.0)) * 1.15 + (PY - (sy - 3.0)) < 4.4)
    torso.put(body, "base", by=0.03)
    flap = w.skirt("base", to=knee_y(w, 0.2), flare=0.8, top=hips - 0.5, grow=1.3, split=below_belt(w))
    step(sk, flap.mask & edge(flap.mask, "left right"), -1)
    w.front_line(top=sy + 2.0, to=hips - 1.5, tone=SHADOW)
    step(torso, body.mask & (IY == int(round(sy + 6.0))), +1)
    w.belt("leather", "iron", height=2)
    w.bracer("leather-dark", t0=0.2, t1=0.92, grow=0.9)
    if sworn:
        sash(w, "violet", "gold")
    else:
        # The strap that holds the pauldron, across the chest to the far ribs.
        l, _ = b.torso_edges(sy + 0.5, 1.3)
        _, r = b.torso_edges(b.waist_y, 1.3)
        w.strap("leather", (int(l) + 2, int(sy) - 2), (int(r) - 1, int(b.waist_y)), tone=BASE)
    # The one knight's pauldron on the near shoulder: finer and brighter than the rest, cracked, a worn gold crest on it.
    size = 2.3
    w.pauldron("silver", "near", size=size, drop=0.58, layers=2)
    up = p["arm_near_up"]
    cap = b.arm_up("near", 0.6, cap=size).along(-1, 0.58)
    lit_rim(up, cap, "top")
    sh = J["shoulder_near"]
    up.stroke([(int(sh[0]) - 3, int(sh[1]) - 1), (int(sh[0]) - 1, int(sh[1]) + 2), (int(sh[0]) - 2, int(sh[1]) + 4)], "silver", DEEP, over=True)
    up.dot(int(sh[0]) + 1, int(sh[1]) + 1, "old-gold", LIGHT)
    up.dot(int(sh[0]) + 1, int(sh[1]) + 2, "old-gold", BASE, keep=False)
    up.dot(int(sh[0]) + 2, int(sh[1]) + 1, "old-gold", BASE, keep=False)


@part("armor-brenna", slot="armor", pack=PACK)
def brenna(p, fig):
    """Brenna's ash-walker kit: a soot-dark leather jerkin (Base) over a mail shirt, one cracked knight's pauldron with a worn crest on the near shoulder, dark trousers, boots wrapped in grey cloth to the knee (Trim)."""
    _brenna(p, fig, False)


@part("armor-brenna-protectorate", slot="armor", pack=PACK)
def brenna_protectorate(p, fig):
    """Brenna, sworn to the Protector: the same kit with a violet sash bound from the near shoulder to the far hip, fixed with a gold crown badge."""
    _brenna(p, fig, True)


# --- Sir Corwin and his squire --------------------------------------------------------------------

@part("armor-corwin", slot="armor", pack=PACK)
def corwin(p, fig):
    """Sir Corwin's gilded plate: polished steel edged in gold leaf, a long white tabard with a large gold sun and a gold hem (Base, Trim), gilded gauntlets, armoured boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "white")
    p.dye("trim", "gold")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("grey", grow=0.5)
    w.top("grey", neck="high", grow=0.6)
    w.sleeve("grey", to=1.0, grow=0.7)
    plate_legs(w, "steel", edging="trim")
    # The gorget and the breast under the tabard's neck.
    under = w.chest("steel", grow=1.4, top=sy - 2.6, to=sy + 3.0, by=0.1)
    gorget = w.collar("steel", height=1.6, grow=1.0, by=0.06)
    torso.trim(gorget.mask & edge(gorget.mask, "top"), "trim")
    # The tabard, long, with its gold hem and the sun on the chest.
    body, tails = tabard(w, "base", to=knee_y(w, 0.92), grow=1.6, v=5.0, flare=1.3, hem="trim")
    w.folds(tails, "skirt", every=5, start=0.3, depth=-0.14)
    step(torso, body.mask & edge(body.mask, "top") & (PY > sy - 1.5), -1)
    w.belt("leather", "trim", height=2, grow=1.6)
    cx = int(math.floor(b.chest_line()(sy + 6.0)))
    sun(torso, cx - 1, int(round(sy + 6.0)), "trim", r=3 if fig.W >= 0.96 else 2)
    # The arms: pauldrons of two lames edged in gold, a small sun on each, gilded gauntlets.
    for s in ("far", "near"):
        plate_arm(w, s, "steel", size=2.3, drop=0.52, lames=2, edging="trim", gauntlet="trim")
        sh = J["shoulder_" + s]
        p["arm_%s_up" % s].dot(int(math.floor(sh[0])), int(math.floor(sh[1])) - 1, "trim", LIGHT)


@part("armor-davin", slot="armor", pack=PACK)
def davin(p, fig):
    """Davin's cut-down tabard: a mail shirt a little big for him, a white tabard with a gold sun cut down from a bigger man's and unevenly re-hemmed (Base, Trim), a brown belt, leather gloves, steel greaves over brown boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "white")
    p.dye("trim", "gold")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("brown")
    w.boots("leather", top=0.5, grow=0.8, toe=0.5)
    w.greave("steel", t0=0.12, t1=0.78, grow=0.9, knee="steel")
    # The mail: too long in the sleeve and the skirt.
    w.top("oatmeal", neck="high", grow=0.6)
    w.top("iron", neck="round", grow=1.3, to=hips + 0.5)
    mail_sleeves(w, "iron", to=0.72, grow=1.3, puff=0.5)
    hem = w.skirt("iron", to=knee_y(w, 0.62), flare=1.2, top=hips - 0.5, grow=1.4)
    links(p, "iron")
    step(sk, hem.mask & edge(hem.mask, "bottom"), -1)
    # The tabard: its hem cut short by hand, a step up and down every few pixels.
    body, tails = tabard(w, "base", to=knee_y(w, 0.34), grow=1.6, v=4.4, flare=1.1)
    x0, y0, x1, y1 = tails.box()
    cut = tails.mask & (IY >= y1 - 1) & (((IX - x0) // 3) % 2 == 0)
    sk.erase(cut & sk.of("base"))
    sk.put(cut & hem.mask, "iron")
    links(p, "iron", keys=("skirt",))
    m = sk.of("base")
    step(sk, m & edge(m, "bottom"), -1)
    step(torso, body.mask & edge(body.mask, "top") & (PY > sy - 1.5), -1)
    w.belt("leather", "brass", height=2, grow=1.6)
    cx = int(math.floor(b.chest_line()(sy + 6.0)))
    sun(torso, cx - 1, int(round(sy + 6.0)), "trim", r=2)
    w.glove("leather", cuff=0.22, grow=0.5)


# --- the old relief column ------------------------------------------------------------------------

@part("armor-old-pattern", slot="armor", pack=PACK)
def old_pattern(p, fig):
    """Old-pattern mail and surcoat: a long mail hauberk to the knees, a padded coif pushed down round the neck, a faded blue surcoat (Base) with a plain gold sun badge (Trim), a plain belt, old riveted boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#465a92")
    p.dye("trim", "old-gold")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    mail_legs(w, "iron", grow=0.6)
    w.boots("leather", top=0.55, grow=0.9, toe=0.5, cuff="leather-dark")
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        an = J["ankle_" + s]
        low.dot(int(math.floor(an[0])), int(an[1]) - 5, "iron", SHINE)
    # The hauberk: long sleeves and a skirt to the knee.
    w.top("iron", neck="round", grow=1.2, to=hips + 0.5)
    mail_sleeves(w, "iron", to=0.86, grow=1.1, puff=0.3)
    coat = w.skirt("iron", to=knee_y(w, 1.0), flare=1.3, top=hips - 0.5, grow=1.3, split=knee_y(w, 0.45))
    links(p, "iron")
    step(sk, coat.mask & edge(coat.mask, "bottom"), -1)
    # The surcoat over it, open down the front below the belt, the sun on the chest.
    body, tails = tabard(w, "base", to=knee_y(w, 0.72), grow=1.6, v=4.2, flare=1.2, split=below_belt(w) + 1.0)
    step(sk, tails.mask & edge(tails.mask, "bottom"), -1)
    w.belt("leather", "iron", height=2, grow=1.6)
    cx = int(math.floor(b.chest_line()(sy + 6.0)))
    sun(torso, cx - 1, int(round(sy + 6.0)), "trim", r=2)
    # The coif, padded, down round the neck.
    scarf_roll(w, "oatmeal", grow=1.9, top=5.0, to=0.6)
    w.glove("leather-dark", cuff=0.2)


@part("armor-pikeman", slot="armor", pack=PACK)
def pikeman(p, fig):
    """A pikeman of the old column: a steel breastplate and tassets over a padded doublet with puffed sleeves (Base), breeches (Trim), pale hose and tall boots, all faded and a little greyed."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#b09a76")
    p.dye("trim", "#a47a6a")
    p.colour("pale-steel", "#a6acb8", "metal")
    p.colour("hose", "#bdb8ac")
    p.colour("old-boot", "#705a4c", "leather")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    # Hose, full breeches gathered at the knee, tall boots turned over at the top.
    w.legs("hose", grow=0.4)
    w.legs("trim", to=0.5, grow=1.5, flare=0.5)
    for s in ("far", "near"):
        up = p["leg_%s_up" % s]
        f = b.thigh(s, 1.5, flare=0.5)
        step(up, f.mask & (f.t >= 0.9), -1)
    w.boots("old-boot", top=0.3, grow=0.8, toe=0.5, cuff="old-boot")
    # The doublet: a high collar, sleeves puffed at the shoulder and banded down the arm.
    w.top("base", neck="high", grow=0.9)
    w.sleeve("base", to=1.0, grow=0.9, puff=1.5)
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 0.9, cap=1.5)
        step(up, f.mask & (f.t > 0.5) & (f.t <= 0.62), -1)
    cuffs(w, "linen", t0=0.88, grow=1.0)
    w.collar("linen", height=1.4, grow=1.0)
    skirt = w.skirt("base", to=knee_y(w, 0.3), flare=1.0, top=hips - 0.5, grow=1.0)
    # The breastplate, a ridge down its middle, and a tasset over each thigh.
    plate = breastplate(w, "pale-steel", grow=1.5, to=b.waist_y + 2.0)
    ridge = w.front_line(top=sy + 1.0, to=b.waist_y + 1.0, tone=LIGHT)
    w.belt("leather", "brass", height=2, y=hips - 2.5, grow=1.4)
    t = w.skirt("pale-steel", to=knee_y(w, 0.42), flare=1.1, top=hips - 0.5, grow=1.5, split=hips + 1.0)
    fx0, fy0, fx1, fy1 = t.box()
    for y in range(fy0 + 3, fy1 - 1, 3):
        step(sk, t.mask & (IY == y), -1)
    step(sk, t.mask & edge(t.mask, "left right"), -1)
    w.glove("old-boot", cuff=0.0)


# --- the recruit and the prisoner -----------------------------------------------------------------

@part("armor-recruit", slot="armor", pack=PACK)
def recruit(p, fig):
    """A recruit's gambeson: quilted blue (Base) with brass buttons, a little too long, a brown belt, grey wool trousers and a grey woollen scarf (Trim), boots with snow on them."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "navy")
    p.dye("trim", "grey")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("trim")
    w.boots("leather", top=0.45, grow=0.9, toe=0.6, cuff="leather-dark")
    snow(w)
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        low.trim(b.shin(s, 1.7).along(0.42, 0.5), "white", tone=LIGHT)
    # The gambeson: too long in the skirt and the sleeve, sewn in upright channels.
    body = w.top("base", neck="high", grow=1.2)
    w.sleeve("base", to=1.0, grow=1.1, puff=0.4)
    for s in ("far", "near"):
        low, up = p["arm_%s_low" % s], p["arm_%s_up" % s]
        long = b.arm_low(s, 1.1).along(0.8, 1.32)
        low.put(long, "base")
        step(low, long.mask & (long.t >= 1.2), -1)
        rings(up, b.arm_up(s, 1.1, cap=0.4), _length(J["shoulder_" + s], J["elbow_" + s]), "base", every=4)
        rings(low, b.arm_low(s, 1.1), _length(J["elbow_" + s], J["wrist_" + s]), "base", every=4)
    tails = w.skirt("base", to=knee_y(w, 0.88), flare=1.4, top=hips - 0.5, grow=1.3)
    cx = b.chest_line()(hips)
    channels(torso, torso.of("base") & (PY > sy + 1.0), cx + 1)
    channels(sk, tails.mask, cx + 1)
    step(sk, tails.mask & edge(tails.mask, "bottom"), -1)
    w.front_line(top=sy - 1.0, to=hips - 1.5, tone=DEEP)
    w.buttons("brass", top=sy + 2.0, to=hips - 3.0, every=4, dx=1.0)
    w.belt("leather", "brass", height=2, grow=1.3)
    # The scarf: wound round the neck, one end down the chest on the near side.
    roll = scarf_roll(w, "trim", grow=1.8, top=5.2, to=0.4, by=0.08)
    nk = J["neck"]
    x = int(math.floor(nk[0])) - 4
    tail = box(x, int(sy) - 1, x + 3, int(sy) + 7, light=0.66)
    torso.trim(tail, "trim")
    step(torso, tail.mask & edge(tail.mask, "left") & torso.mask, -1)
    step(torso, tail.mask & (IY == int(sy) + 6) & ((IX - x) % 2 == 1) & torso.mask, -1)


@part("armor-prisoner", slot="armor", pack=PACK)
def prisoner(p, fig):
    """A prisoner's shirt: a plain stained linen shirt worn loose (Base), dark trousers frayed at the shin (Trim), bare feet, an iron cuff on each wrist with the links of a short chain."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#cdc1a2")
    p.dye("trim", "#5d5466")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("trim", to=0.88, grow=0.6)
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        g = b.shin(s, 0.6).along(0.6, 0.8)
        ragged(low, g, "trim", every=3, depth=2)
    body = w.top("base", neck="v", grow=0.8, to=hips + 0.5)
    w.sleeve("base", to=0.84, grow=0.9, puff=0.2, flare=0.4)
    tails = w.skirt("base", to=knee_y(w, 0.3), flare=0.9, top=hips - 2.0, grow=0.9)
    ragged(sk, tails, "base", every=4, depth=2)
    m = sk.of("base")
    step(sk, m & edge(m, "bottom"), -1)
    # The stains: three blots, a tone under the linen.
    l, r = b.torso_edges(sy + 6.0, 0.8)
    for cx, cy, rx, ry in ((l + 3.5, sy + 7.0, 2.2, 1.6), (r - 3.5, b.waist_y + 2.0, 2.0, 2.4)):
        step(torso, ball((cx, cy), rx, ry).mask & torso.of("base"), -1)
    step(sk, ball((l + 4.5, hips + 4.0), 2.4, 1.8).mask & sk.of("base"), -1)
    # The cuffs, and what's left of the chain hanging from each.
    for s, inward in (("far", -1), ("near", 1)):
        low = p["arm_%s_low" % s]
        f = b.arm_low(s, 1.0).along(0.8, 1.04)
        low.put(f, "iron", by=0.06)
        lit_rim(low, f, "top")
        step(low, f.mask & edge(f.mask, "bottom"), -1)
        wr = J["wrist_" + s]
        x, y = int(math.floor(wr[0])) + inward * 2, int(math.floor(wr[1])) + 2
        for i in range(6):
            low.dot(x + (i // 2) % 2, y + i, "iron", LIGHT if i % 2 == 0 else DEEP, keep=False)
            low.dot(x + 1 - (i // 2) % 2, y + i, "iron", SHADOW, keep=False)


# --- the Protectorate -----------------------------------------------------------------------------

@part("armor-protectorate", slot="armor", pack=PACK)
def protectorate(p, fig):
    """The Protectorate's tabard: the Watch's blue coat with brass buttons, and over it a violet tabard (Base) with a gold border and a gold crown on the chest (Trim), a violet armband, a brown belt with a pouch of papers, black boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "violet")
    p.dye("trim", "gold")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("navy")
    for s in ("far", "near"):
        p["leg_%s_up" % s].shade(b.thigh(s, 0.6).mask, -0.05)
    w.boots("leather-black", top=0.3, grow=0.9, toe=0.6)
    # The Watch's coat: its collar, its sleeves and its skirt show round the tabard.
    w.top("navy", neck="high", grow=1.0)
    w.sleeve("navy", to=1.0, grow=1.0, puff=0.2)
    cuffs(w, "navy", t0=0.86, grow=1.2)
    coat = w.skirt("navy", to=knee_y(w, 0.5) + 2.0, flare=1.5, grow=1.0)
    w.buttons("brass", top=sy - 1.0, to=sy + 1.5, every=2, dx=0.0)
    # The tabard, bordered in gold, the crown on the chest.
    body, tails = tabard(w, "base", to=knee_y(w, 0.5) - 1.0, grow=1.5, v=5.2, flare=1.3, hem="trim")
    torso.trim(body.mask & edge(body.mask, "top") & (PY > sy - 1.8) & (PY < sy + 3.5), "trim")
    w.folds(tails, "skirt", every=6, start=0.35, depth=-0.14)
    cx = int(math.floor(b.chest_line()(sy + 6.0)))
    crown(torso, cx - 3, int(round(sy + 5.0)), "trim")
    w.belt("leather", "brass", height=2, grow=1.5)
    # The pouch of papers on the near hip.
    px = hip_x(w, "near", grow=1.5) + 1
    pouch(w, px, int(hips) + 1, "leather", 4, 4, clasp=None)
    sk.dot(px + 1, int(hips), "linen", LIGHT, keep=False)
    sk.dot(px + 2, int(hips), "linen", BASE, keep=False)
    sk.dot(px + 2, int(hips) - 1, "linen", LIGHT, keep=False)
    # The armband, on both arms so it shows whichever way he stands.
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 1.3).along(0.46, 0.7)
        up.put(f, "base", by=0.05)
        step(up, f.mask & edge(f.mask, "bottom"), -1)
    w.glove("leather-dark", grow=0.4)


@part("armor-protectorate-warden", slot="armor", pack=PACK)
def protectorate_warden(p, fig):
    """A Protectorate warden's plate: heavy steel with violet enamel on the breastplate and pauldrons (Base), gold edging and a gold crown embossed on the chest (Trim), a violet surcoat skirt, heavy gauntlets and sabatons."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7650b4", "metal")
    p.dye("trim", "gold")
    p.colour("surcoat", "#5f409c")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("charcoal", grow=0.5)
    w.top("charcoal", neck="high", grow=0.6)
    w.sleeve("charcoal", to=1.0, grow=0.7)
    plate_legs(w, "steel", edging="trim")
    # The enamelled breastplate, edged in gold, the crown on it; steel at the waist and the throat.
    waist = b.torso(1.5).where((PY > b.waist_y) & (PY <= hips + 0.5))
    torso.put(waist, "steel", by=-0.04)
    step(torso, waist.mask & (IY == int(math.floor(b.waist_y + 3.0))), -1)
    plate = breastplate(w, "base", grow=1.8, to=b.waist_y + 1.0)
    torso.trim(plate.mask & edge(plate.mask, "bottom"), "trim")
    gorget = w.collar("steel", height=1.8, grow=1.2, by=0.06)
    torso.trim(gorget.mask & edge(gorget.mask, "bottom"), "trim")
    cx = int(math.floor(b.chest_line()(sy + 5.0)))
    crown(torso, cx - 3, int(round(sy + 4.0)), "trim")
    # The surcoat's skirt under a short fauld, hemmed in gold and open down the front.
    tails = w.skirt("surcoat", to=knee_y(w, 0.9), flare=1.5, top=hips - 0.5, grow=1.5, hem="trim", split=hips + 4.0)
    w.folds(tails, "skirt", every=5, start=0.4, depth=-0.14)
    fauld = w.skirt("steel", to=knee_y(w, 0.22), flare=0.8, top=hips - 0.5, grow=1.7)
    step(sk, fauld.mask & edge(fauld.mask, "bottom"), -1)
    step(sk, shift(fauld.mask & edge(fauld.mask, "bottom"), 0, -1) & fauld.mask, +1)
    w.belt("leather-dark", "trim", y=hips - 0.5, height=1, grow=1.6)
    # The arms: big enamelled pauldrons of two lames, each lame edged in gold; steel below, heavy gauntlets.
    for s in ("far", "near"):
        plate_arm(w, s, "steel", pauldron="base", size=2.7, drop=0.56, lames=2, edging="trim")
        low = p["arm_%s_low" % s]
        heavy = b.arm_low(s, 1.9).along(0.8, 1.5)
        low.put(heavy, "steel", by=0.06)
        lit_rim(low, heavy, "top")
        hand = p["hand_%s" % s]
        g = b.fist(s, 1.0)
        hand.put(g, "steel")
        step(hand, g.mask & (IY == int(math.floor(b.fist_centre(s)[1] + 0.8))), -1)


@part("armor-kael-shadow", slot="armor", pack=PACK)
def kael_shadow(p, fig):
    """Kael, the Protectorate Shadow: fine dark leathers piped in violet (Base, Trim), a long coat with a high collar, a violet sash with a gold crown badge, a leather half-mask pulled down round the neck, dark gloves, polished boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#40374e", "leather")
    p.dye("trim", "violet")
    p.colour("mask", "#5c4f66", "leather")
    p.colour("polish", "#37323f", "leather")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    w.legs("polish", grow=0.5)
    w.boots("polish", top=0.12, grow=0.8, toe=0.5)
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        g = b.shin(s, 0.8, flare=0.2).along(0.12, 1.2)
        # The polish: one lit line down the front of each boot, and violet piping round its top.
        step(low, g.mask & (np.abs(g.u - 0.35) < 0.2) & (g.t > 0.2) & (g.t < 0.8), +1)
        low.trim(g.mask & (g.t <= 0.2), "trim")
    # The coat: close in the body, long in the skirt, open from the belt down.
    coat = w.top("base", neck="high", grow=0.9)
    w.sleeve("base", to=1.0, grow=0.8)
    hem_y = knee_y(w, 1.0) + 4.0
    tails = w.skirt("base", to=hem_y, flare=1.9, top=hips - 0.5, grow=1.0, split=hips + 2.0, hem="trim", back=1.0, under=False)
    w.folds(tails, "skirt", every=6, start=0.3, depth=-0.14)
    # Layered panels: a lit seam across the chest, a dark one at the ribs, two silver buckles.
    step(torso, coat.mask & (IY == int(round(sy + 5.0))), +1)
    step(torso, coat.mask & (IY == int(round(sy + 6.0))), -1)
    cx = b.chest_line()
    w.front_line(top=sy - 1.0, to=hips - 1.5, tone=DEEP)
    line = w.front_line(top=sy - 1.0, to=hips - 1.5, tone=BASE, dx=1.0)
    torso.trim(line, "trim")
    # The high collar, its edge piped; the half-mask bunched under it.
    col = w.collar("base", height=3.0, grow=1.0)
    torso.trim(col.mask & edge(col.mask, "top"), "trim")
    scarf_roll(w, "mask", grow=1.4, top=3.4, to=0.8, by=0.1)
    cuffs(w, "base", t0=0.84, grow=1.1)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        g = b.arm_low(s, 1.1).along(0.84, 1.5)
        low.trim(g.mask & (g.t <= 0.92), "trim")
    w.belt("polish", "silver", height=2)
    sash(w, "trim", "gold")
    w.glove("polish", grow=0.4)


# --- Maleficio ------------------------------------------------------------------------------------

def _maleficio(p, fig, ascendant):
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#4d4559")
    p.dye("trim", "#7a3140")
    p.colour("under", "#625a70")
    glow = "flame" if ascendant else "ember-glow"
    sy, hips = b.shoulder_y, J["hips"][1]
    torso, sk = p["torso"], p["skirt"]
    nk = J["neck"]
    w.shoes("leather-dark")

    # The fan of the collar, rising stiff behind the head: on the trunk's piece, so the head is drawn over it.
    tall, wide = (25.0, 12.5) if ascendant else (20.5, 10.0)
    fan = lathe([(sy - 2.0, nk[0] - 5.5, nk[0] + 5.0), (sy - tall * 0.5, nk[0] - wide * 0.9, nk[0] + wide * 0.86),
                 (sy - tall * 0.86, nk[0] - wide, nk[0] + wide * 0.96), (sy - tall, nk[0] - wide * 0.62, nk[0] + wide * 0.58)],
                front=0.2, roundness=0.5, slope=0.3)
    torso.put(fan, "base", by=-0.1)
    # Its ribs, spreading from the nape, and its burning edge.
    for k in (-0.8, -0.4, 0.0, 0.4, 0.8):
        rib = canvas.line([(int(nk[0] + k * 2.0), int(sy - 3.0)), (int(nk[0] + k * wide), int(sy - tall + 1))])
        step(torso, rib.mask & fan.mask, -1)
    lip = fan.mask & edge(fan.mask, "top left right") & (PY < sy - 4.0)
    if ascendant:
        lip |= shift(lip, 0, 1) & fan.mask
    torso.put(lip, "ember-glow", light=0.8)
    if ascendant:
        # Flames along the fan's top edge, and sparks streaming up off it.
        top = int(math.floor(sy - tall))
        for i, x in enumerate(range(int(nk[0] - wide * 0.6), int(nk[0] + wide * 0.6), 3)):
            h = 2 + (i * 5) % 3
            torso.put(box(x, top - h, x + 1, top + 1), "flame", light=0.9, keep=True)
            torso.put(box(x + 1, top - h + 1, x + 2, top + 1), "ember-glow", light=0.7)

    # The under-robe to the floor and the heavier robe over it, open down the front.
    w.top("under", neck="high", grow=0.6)
    body = w.top("base", neck="v", grow=1.1, to=hips + 0.5)
    w.sleeve("base", to=0.5, grow=1.0, puff=0.3)
    for s in ("far", "near"):
        # A wide sleeve that hangs open at the wrist, its mouth edged in ember.
        low = p["arm_%s_low" % s]
        e, wr = J["elbow_" + s], J["wrist_" + s]
        k = 0.93 if s == "far" else 1.0
        end = (wr[0] + (wr[0] - e[0]) * 0.08, wr[1] + (wr[1] - e[1]) * 0.08)
        f = limb(e, end, [(0.0, b.r["elbow"] * k + 1.0), (0.35, b.r["fore"] * k + 1.5), (1.0, b.r["wrist"] * k + (3.6 if ascendant else 3.0))], round_end=False)
        low.put(f, "base")
        low.trim(f.along(0.84, 1.5), glow if ascendant else "ember-glow")
        if ascendant:
            low.trim(f.along(0.76, 0.84), "ember-glow")
    lift = 4.0 if ascendant else 0.0
    hem_y = -2.0 - lift
    flare = 4.6 if ascendant else 2.8
    robe = w.skirt("under", to=hem_y, flare=flare, top=below_belt(w) - 2, grow=1.0, back=hem_back(w, hem_y, flare, 1.0) + (1.5 if ascendant else 0.0), under="base")
    over_y = ankle_y(w, 0.5) - lift
    over = w.skirt("base", to=over_y, flare=flare * 0.86, top=below_belt(w) - 2, grow=1.2, back=hem_back(w, over_y, flare * 0.86, 1.2), under=False)
    # The outer robe parts a little down the front, more toward its hem, and the under-robe shows there.
    ocx = b.chest_line()(hips)
    part_ = over.mask & (PY > hips + 3.0) & (np.abs(PX - ocx - 0.5) < 1.0 + (PY - hips) * 0.07)
    sk.put(robe.where(part_), "under")
    step(sk, over.mask & ~part_ & (shift(part_, 1, 0) | shift(part_, -1, 0)), -1)
    w.folds(robe, sk, every=4, depth=-0.2, start=0.22)
    x0, y0, x1, y1 = robe.box()
    if ascendant:
        # The hems lifted in the updraught: scalloped, and burning two pixels deep.
        scallop = robe.mask & (IY >= y1 - 1) & (((IX - x0) // 2) % 3 == 0)
        sk.erase(scallop)
        ox0, oy0, ox1, oy1 = over.box()
        sk.erase(over.mask & (IY >= oy1 - 1) & (((IX - ox0) // 2) % 3 == 1) & sk.of("base"))
    for name in ("under", "base"):
        m = sk.of(name)
        if name == "under":
            last = m & ~shift(sk.mask, 0, -1) & (PY > y1 - 4)
        else:
            oy = over.box()[3]
            last = m & ~shift(over.mask & sk.of("base"), 0, -1) & (PY > oy - 4)
        if ascendant:
            last = last | (shift(last, 0, 1) & m)
        sk.put(last, glow if (ascendant and name == "under") else "ember-glow", light=0.8)
    if ascendant:
        # Sparks streaming up the robe.
        for i in range(9):
            x = x0 + 2 + (i * 7) % max(x1 - x0 - 4, 1)
            y = y1 - 5 - (i * 11) % 23
            if on(sk, x, y) and on(sk, x, y - 1):
                sk.dot(x, y, "flame", LIGHT)
                sk.dot(x, y + 1, "ember-glow", BASE, keep=False)
    # The collar's front edges and the sash with the archivist's keys.
    step(torso, body.mask & edge(body.mask, "top") & (PY > sy - 1.0), +1)
    w.belt("trim", None, height=3, grow=1.3)
    kx, ky = hip_x(w, "near", grow=1.3) + 3, int(below_belt(w)) + 1
    sk.stroke([(kx, ky), (kx, ky + 3)], "brass", SHADOW, over=True)
    sk.dot(kx - 1, ky + 4, "brass", LIGHT, keep=False)
    sk.dot(kx, ky + 4, "brass", BASE, keep=False)
    sk.dot(kx - 1, ky + 5, "brass", BASE, keep=False)
    sk.dot(kx + 1, ky + 5, "brass", LIGHT, keep=False)
    sk.dot(kx + 1, ky + 6, "brass", SHADOW, keep=False)
    if ascendant:
        # Cracks of ember light across the hands.
        for s in ("far", "near"):
            hand = p["hand_%s" % s]
            c = b.fist_centre(s)
            cx, cy = int(math.floor(c[0])), int(math.floor(c[1]))
            hand.dot(cx - 1, cy - 1, "ember-glow", LIGHT)
            hand.dot(cx, cy, "flame", LIGHT)
            hand.dot(cx + 1, cy + 1, "ember-glow", LIGHT)


@part("armor-maleficio", slot="armor", pack=PACK)
def maleficio(p, fig):
    """Maleficio's high-backed robes: long layered charcoal-plum scholar's robes to the floor (Base), a tall stiff fan of collar behind the head, the hems, cuffs and the collar's edge glowing ember, a wine sash with the archivist's keys (Trim), soft dark shoes."""
    _maleficio(p, fig, False)


@part("armor-maleficio-ascendant", slot="armor", pack=PACK)
def maleficio_ascendant(p, fig):
    """Maleficio, the Sovereign: the same robes lifted as if in a hot updraught, the collar taller, every ember edge burning bright with sparks streaming upward, and cracks of ember light across the hands."""
    _maleficio(p, fig, True)
