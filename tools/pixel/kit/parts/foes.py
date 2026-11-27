"""
The enemies, batch F: this module holds what the foes share (a husk's whole body, glowing cracks,
rags that hang in strips, lit joints) and the Hollowed, who are a body, a face and a helm together.
The rest are in foes_dead.py (the other dead), foes_made.py (the constructs, the thornling and
Vorlaith), foes_men.py (the living: bandits, cultists, thralls, knights) and foes_helms.py.

A foe has to read at once against a bright room, so each has one signature colour that nothing in
a town wears (ember orange on ash for the Hollowed, crown violet, drowned sea-green, wine red on
bruise-plum steel for the thralls) and a silhouette of its own. Nothing is black: what the cards
call black is a deep plum or a slate, so the outline still shows round it.

A whole-body foe (a husk, a statue) is drawn over the base body in a material of its own, limb for
limb (husk()), so the wearer's skin never shows, and its face covers the whole head the same way
(skull()).
"""

import math

from .. import canvas
from ..body import SIDE_FOOT
from ..canvas import PX, PY, ball, box, edge, lathe, limb, line_pixels, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import wraps
from .armor_player import IX, IY, below_belt, knee_y, lit_rim, rim, step

np = canvas.np

#: A Hollowed's ash-grey skin, and the dark of a socket, a gap or the inside of a hood (a deep plum, never black).
ASH = "#9a9296"
HOLLOW = "#3d2f47"


# --- what the foes share --------------------------------------------------------------------------

def at(a, b, t, off=0.0):
    """A point `t` of the way from a to b, `off` pixels to the right of the way there."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    n = math.hypot(dx, dy) or 1.0
    return (a[0] + dx * t - dy / n * off, a[1] + dy * t + dx / n * off)


def husk(w, material, grow=0.0, hands=True, feet=True, neck=True):
    """The whole body in a material of the foe's own, over the base body limb for limb: dead skin, bark, stone."""
    p, b, J = w.p, w.b, w.J
    for s in ("far", "near"):
        p["arm_%s_up" % s].put(b.arm_up(s, grow), material)
        p["arm_%s_low" % s].put(b.arm_low(s, grow), material)
        if hands:
            fist = b.fist(s, grow)
            p["hand_%s" % s].put(fist, material)
            p["hand_%s" % s].shade(fist.where(PY > b.fist_centre(s)[1] + 0.6), -0.2)
        p["leg_%s_up" % s].put(b.thigh(s, grow), material)
        p["leg_%s_low" % s].put(b.shin(s, grow), material)
        if feet:
            p["foot_%s" % s].put(b.foot(s, grow), material)
    if feet:
        p[SIDE_FOOT].put(b.foot_side(J["ankle_near"], 1.0, grow), material)
    torso = p["torso"]
    if neck:
        torso.put(b.neck(grow), material, by=-0.1)
    torso.put(b.torso(grow), material)
    if neck:
        torso.shade(b.neck(grow).where(PY < w.fig.neck[1] + 2.5), -0.22)


def crack(L, points, glow, on=None, hot=True, tone=BASE):
    """A glowing crack: a pixel-perfect line of light through points, only on the piece (and only on the material `on`), its middle hottest."""
    want = None if on is None else L.part.material(on)
    index = L.part.material(glow)
    pixels = line_pixels(points)
    for i, (x, y) in enumerate(pixels):
        r, c = canvas.OY + y, canvas.OX + x
        if not (0 <= r < canvas.HEIGHT and 0 <= c < canvas.WIDTH) or not L.mat[r, c]:
            continue
        if want is not None and L.mat[r, c] != want:
            continue
        L.mat[r, c] = index
        L.tone[r, c] = LIGHT if hot and abs(i - len(pixels) // 2) <= 1 else tone
        L.keep[r, c] = False


#: Where a husk's limbs crack: for each bone, places along it and to the side of its middle.
CRACKS = {
    "arm_%s_up": ("shoulder", "elbow", ((0.34, 1.0), (0.52, -0.4), (0.74, 0.6))),
    "arm_%s_low": ("elbow", "wrist", ((0.24, -0.9), (0.46, 0.5), (0.7, -0.5))),
    "leg_%s_up": ("hip", "knee", ((0.3, -1.6), (0.5, 0.4), (0.74, -1.0))),
    "leg_%s_low": ("knee", "ankle", ((0.2, 1.0), (0.42, -0.5), (0.66, 0.7))),
}


def limb_cracks(w, glow, on, keys=None, sides=("far", "near")):
    """The cracks down a husk's bare limbs, wherever `on` still shows."""
    for key, (a, b, places) in CRACKS.items():
        if keys and key not in keys:
            continue
        for s in sides:
            ja, jb = w.J["%s_%s" % (a, s)], w.J["%s_%s" % (b, s)]
            crack(w.p[key % s], [at(ja, jb, t, off) for t, off in places], glow, on)


def chest_cracks(w, glow, on):
    """A crack forking down the chest and one up the neck, wherever `on` shows."""
    b = w.b
    torso = w.p["torso"]
    sy = b.shoulder_y
    cx = b.chest_line()(sy + 3)
    crack(torso, [(cx - 3, sy + 1), (cx - 1, sy + 4), (cx - 3, sy + 8)], glow, on)
    crack(torso, [(cx - 1, sy + 4), (cx + 2, sy + 6)], glow, on, hot=False)
    nk = w.fig.neck
    crack(torso, [(nk[0] - 1, nk[1] + 1), (nk[0], nk[1] + 4)], glow, on, hot=False)


def snapshot(L):
    """A layer as it is now, to put back under rags cut later (tatter's `under`)."""
    return L.mat.copy(), L.light.copy(), L.tone.copy(), L.keep.copy()


def tatter(L, form, cuts=(5, 1, 8, 3, 6, 2, 9, 4), wide=3, slit=4, under=None):
    """
    Rags: the bottom of something that hangs cut into strips of different lengths, a slit running up
    between each. What shows through the cuts is what was on the layer before the rag was laid
    (`under`, a snapshot), or nothing.
    """
    found = form.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    cut = np.zeros_like(form.mask)
    for i, x in enumerate(range(x0, x1, wide)):
        d = cuts[i % len(cuts)]
        cut |= form.mask & (IX >= x) & (IX < x + wide) & (IY >= y1 - d)
        if slit:
            cut |= form.mask & (IX == x) & (IY >= y1 - d - slit)
    if under is None:
        L.erase(cut)
    else:
        for now, was in zip((L.mat, L.light, L.tone, L.keep), under):
            now[cut] = was[cut]


def rag(L, form, material, end=None, by=0.0, **how):
    """Lays a ragged piece of cloth on a layer: the form in a material, its end (`end`, part of the form; all of it if not given) in strips, what was under showing through."""
    under = snapshot(L)
    L.put(form, material, by=by)
    tatter(L, end or form, under=under, **how)


def rings(L, form, every=3.0, by=-1, length=None):
    """A quiet stand-in for mail on a limb: a ring a tone darker every few pixels along it, so it turns with the limb without shimmering."""
    if not form.mask.any():
        return
    if length is None:
        x0, y0, x1, y1 = form.box()
        length = max(x1 - x0, y1 - y0)
    n = max(2.0, length / every)
    band = np.floor(form.t * n).astype(np.int32)
    step(L, form.mask & (band != np.floor((form.t + 1.0 / (n * every)) * n).astype(np.int32)), by)


def sash(w, material, width=2, high="far", by=0.0, layer="torso", drop=0.0):
    """A band across the trunk from one shoulder down to the other hip, lit as what it lies on. Returns its two ends."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    l0, r0 = b.torso_edges(sy + 0.5, 1.2)
    l1, r1 = b.torso_edges(J["hips"][1] - 2.0, 1.2)
    if high == "far":
        a, c = (r0 - 2.5, sy - 2.0), (l1 + 0.5, J["hips"][1] - 2.0 + drop)
    else:
        a, c = (l0 + 2.5, sy - 2.0), (r1 - 0.5, J["hips"][1] - 2.0 + drop)
    w.p[layer].trim(canvas.line([a, c], width), material, by=by)
    return a, c


def claws(w, material, side="both", length=2.2, tone=DEEP):
    """Claws under each fist: three short points."""
    for s in (("far", "near") if side == "both" else (side,)):
        hand = w.p["hand_%s" % s]
        cx, cy = w.b.fist_centre(s)
        r = w.b.r["fist"] * (0.93 if s == "far" else 1.0)
        for dx in (-1.6, 0.0, 1.6):
            x = int(math.floor(cx + dx))
            y = int(math.floor(cy + r - 0.4))
            hand.stroke([(x, y), (x, y + int(round(length)))], material, tone)


def bare_claws(w, material, claw, grow=0.0):
    """Bare feet with clawed toes: the feet as they are, dark points along the toes."""
    b, J = w.b, w.J
    for key, form, front in (("foot_far", b.foot("far", grow), False), ("foot_near", b.foot("near", grow), True), (SIDE_FOOT, b.foot_side(J["ankle_near"], 1.0, grow), False)):
        L = w.p[key]
        L.put(form, material)
        x0, y0, x1, y1 = form.box()
        if front:
            for x in range(x0 + 1, x1 - 1, 2):
                L.dot(x, y1 - 1, claw, DEEP, keep=False)
                L.dot(x, y1, claw, DEEP, keep=False)
        else:
            for dx in (0, 1):
                L.dot(x1 - 1 + dx, y1 - 2 + dx, claw, DEEP, keep=False)
            L.dot(x1 - 3, y1 - 1, claw, DEEP, keep=False)


def joint_glow(w, gap, glow, joints=("shoulder", "elbow", "wrist", "hip", "knee"), grow=0.6):
    """A made thing's joints: at the top of each limb a dark gap with a light inside it."""
    b = w.b
    forms = {
        "shoulder": ("arm_%s_up", lambda s: b.arm_up(s, grow), 0.0, 0.16),
        "elbow": ("arm_%s_low", lambda s: b.arm_low(s, grow), -0.02, 0.15),
        "wrist": ("arm_%s_low", lambda s: b.arm_low(s, grow), 0.86, 1.0),
        "hip": ("leg_%s_up", lambda s: b.thigh(s, grow), 0.04, 0.17),
        "knee": ("leg_%s_low", lambda s: b.shin(s, grow), -0.02, 0.12),
        "ankle": ("leg_%s_low", lambda s: b.shin(s, grow), 0.88, 1.0),
    }
    for name in joints:
        key, make, t0, t1 = forms[name]
        for s in ("far", "near"):
            L = w.p[key % s]
            f = make(s)
            band = f.along(t0, t1)
            L.put(band.mask & L.mask, gap, light=0.3)
            mid = (t0 + t1) / 2.0
            core = f.mask & L.mask & (np.abs(f.t - mid) <= (t1 - t0) * 0.34) & (np.abs(f.u) < 0.86)
            L.put(core, glow, tone=LIGHT)
            L.put(core & (np.abs(f.u) < 0.3), glow, tone=SHINE)


def skull(p, head, material, back=-0.16, jaw=-0.14):
    """A foe's whole head in a material of its own, over the bald head: lit as the head is."""
    L = p["head"]
    f = head.form()
    L.put(f, material)
    L.shade(f.where(PX < head.left + 2.2), back)
    L.shade(f.where(PY > head.bottom - 0.2), jaw)
    return L, f


# --- the Hollowed ---------------------------------------------------------------------------------

def _ash(p):
    p.colour("ash", ASH, "skin")
    p.colour("hollow", HOLLOW)
    p.colour("rag", "#6f5c50")


def _leg_wraps(w, material="rag", top=0.06, to=0.7):
    for s in ("far", "near"):
        w.p["leg_%s_low" % s].put(w.b.shin(s, 0.7).along(top, to), material)
    wraps(w, top=top, to=to, bands=4)


def _broken_boots(w, material="leather-dark", top=0.64):
    """Heavy boots gone to ruin: the near toe split open, the tops slumped."""
    w.boots(material, top=top, grow=0.9, toe=0.5, sole="leather-black")


def _footman(p, fig, glow, crown=False):
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    _ash(p)
    p.dye("base", "#8a3526")              # the rotted tabard
    p.dye("trim", "#726a78", "metal")     # the cuirass
    p.colour("rust", "#b05a2c", "metal")
    p.colour("pad", "#8a7458")
    p.colour("mail", "#77707c", "metal")
    husk(w, "ash")
    _leg_wraps(w)
    _broken_boots(w)
    torso, sk = p["torso"], p["skirt"]

    # The rotting padded coat, its skirt showing under the tabard, and the rusted mail sleeves.
    w.top("pad", neck="round", grow=0.7)
    w.skirt("pad", to=knee_y(w, 0.35), flare=0.8, top=below_belt(w) - 2, grow=1.0, under=False)
    for s in ("far", "near"):
        f = b.arm_up(s, 1.0, cap=0.4).along(-1, 0.92)
        rag(p["arm_%s_up" % s], f, "mail", f.along(0.6, 1.5), cuts=(2, 0, 3, 1), wide=2, slit=0)
        rings(p["arm_%s_up" % s], f.where(p["arm_%s_up" % s].of("mail")), every=3.0)

    # The tabard: what's left of it, hanging from the belt in strips.
    under = snapshot(sk)
    tab = w.skirt("base", to=knee_y(w, 1.08), flare=1.1, top=below_belt(w) - 2, grow=1.4, under=False)
    tatter(sk, tab, under=under)
    w.folds(tab, sk, every=3, depth=-0.14, start=0.2)

    # The cuirass: dented, streaked with rust, a lit rolled edge at the neck.
    c = w.chest("trim", grow=1.5, top=sy - 1.4, to=b.waist_y + 2.0, by=0.02)
    lit_rim(torso, c, "top")
    cx = b.chest_line()(sy + 4)
    torso.shade(ball((cx - 3.0, sy + 5.0), 2.4).mask & c.mask, -0.24)
    for dx, y0, tall in ((-6, 3, 4), (2, 7, 3)):
        m = box(int(cx) + dx, int(sy) + y0, int(cx) + dx + 2, int(sy) + y0 + tall).mask & c.mask
        torso.trim(m, "rust")
    w.belt("leather-dark", "rust", height=2)
    if crown:
        # The Crown's mark on its dead: a violet sash over the old tabard, a gold crown badge on it.
        a, c2 = sash(w, "sash", width=3, high="far")
        mx, my = int((a[0] + c2[0]) / 2), int((a[1] + c2[1]) / 2)
        for dx, dy, tone in ((-1, 0, BASE), (0, 0, LIGHT), (1, 0, BASE), (-1, -1, LIGHT), (1, -1, LIGHT), (0, 1, BASE), (-1, 1, SHADOW), (1, 1, SHADOW)):
            torso.dot(mx + dx, my + dy, "gold", tone, keep=False)
        end = box(int(c2[0]) - 1, int(below_belt(w)), int(c2[0]) + 2, int(below_belt(w)) + 7, light=0.55)
        sk.put(end, "sash")
        step(sk, end.mask & edge(end.mask, "bottom right"), -1)
    limb_cracks(w, glow, "ash")
    chest_cracks(w, glow, "ash")


@part("armor-hollowed-footman", slot="armor", pack="armor-foe")
def hollowed_footman(p, fig):
    """A Hollowed footman: an ash-grey husk cracked with ember light, in a dented rusty cuirass (Trim) over rotten padding, the rags of a red-brown tabard (Base), wrapped legs and broken boots."""
    _footman(p, fig, "ember-glow")


@part("armor-crown-hollowed", slot="armor", pack="armor-foe")
def crown_hollowed(p, fig):
    """The Crown's raised dead: the footman, its cracks lit violet, a violet sash with a gold crown badge across the old tabard."""
    p.colour("sash", "#7a48c0")
    _footman(p, fig, "gem-violet", crown=True)


@part("armor-hollowed-hexer", slot="armor", pack="armor-foe")
def hollowed_hexer(p, fig):
    """A Hollowed hexer: a tattered ash-stained robe to the ground (Base) hanging in strips at hem and sleeve, a cord belt (Trim) with a bone-handled dagger and strings of charms, long bony ember-cracked hands."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    _ash(p)
    p.dye("base", "#5c4a5a")
    p.dye("trim", "rope")
    p.colour("cowl", "#7d5f48")
    husk(w, "ash")
    torso, sk = p["torso"], p["skirt"]
    w.top("base", neck="round", grow=1.0, to=J["hips"][1] + 0.5)
    # A cowl of faded brown over the shoulders, ragged along its edge.
    left, right = b.torso_edges(sy + 0.5, 1.2)
    cowl = b.torso(1.6).where(PY < sy + 4.6)
    rag(torso, cowl, "cowl", cuts=(2, 0, 3, 1, 2, 0), wide=2, slit=0, by=0.03)
    step(torso, torso.of("cowl") & edge(torso.of("cowl"), "bottom"), -1)
    for s in ("far", "near"):
        up, low = p["arm_%s_up" % s], p["arm_%s_low" % s]
        up.put(b.arm_up(s, 1.0, cap=0.5), "base")
        cap = b.arm_up(s, 1.4, cap=0.9).along(-1, 0.3)
        rag(up, cap, "cowl", cuts=(1, 0, 2, 0), wide=2, slit=0, by=0.03)
        f = b.arm_low(s, 1.0, flare=2.2).along(-1, 0.86)
        rag(low, f, "base", f.along(0.45, 1.5), cuts=(4, 1, 6, 2), wide=2, slit=0)
        step(low, low.of("base") & edge(low.of("base"), "bottom"), -1)
    hem = float(-1.0)
    flare = 2.6
    robe = w.skirt("base", to=hem, flare=flare, top=below_belt(w) - 2, grow=1.2, back=2.0, under="hollow")
    tatter(sk, robe, cuts=(7, 2, 10, 4, 6, 1, 9, 3), wide=3, slit=5)
    w.folds(robe, sk, every=4, depth=-0.18, start=0.15)
    # Ash rubbed into the cloth: the hem's strips a tone paler.
    x0, y0, x1, y1 = robe.box()
    step(sk, robe.mask & (IY > y1 - 14) & ((IX // 3) % 2 == 0), +1)
    w.belt("trim", None, height=1)
    # The dagger at the far hip, bone-handled, and a string of charms at the near.
    hy = int(below_belt(w))
    l1, r1 = b.torso_edges(J["hips"][1] + 1.0, 1.2)
    dx = int(r1) - 4
    sk.stroke([(dx, hy - 1), (dx, hy + 1)], "bone", LIGHT)
    sk.stroke([(dx, hy + 2), (dx, hy + 7)], "leather-dark", BASE)
    sk.dot(dx - 1, hy + 2, "bone", BASE, keep=False)
    sk.dot(dx + 1, hy + 2, "bone", BASE, keep=False)
    cxs = int(l1) + 2
    sk.stroke([(cxs, hy), (cxs, hy + 6)], "trim", SHADOW)
    for i, (material, tone) in enumerate((("bone", LIGHT), ("ember-glow", LIGHT), ("bone", BASE))):
        sk.dot(cxs + (i % 2), hy + 1 + i * 2, material, tone, keep=False)
    limb_cracks(w, "ember-glow", "ash")
    claws(w, "hollow", length=2.0)
    for s in ("far", "near"):
        c = b.fist_centre(s)
        crack(p["hand_%s" % s], [(c[0] - 1, c[1] - 2), (c[0], c[1])], "ember-glow", "ash", hot=False)


def _rope_coil(w, high="far"):
    """A coil of rope over one shoulder and across the body: a thick band, its turns marked."""
    a, c = sash(w, "rope", width=3, high=high)
    torso = w.p["torso"]
    m = torso.of("rope")
    step(torso, m & ((IX + IY) % 3 == 0), -1)
    step(torso, m & edge(m, "bottom"), -1)
    return a, c


def _charges(L, places, material="clay", fuse="rope"):
    """Round clay blasting charges, each with a stub of fuse."""
    for x, y in places:
        f = ball((x + 0.5, y + 0.5), 1.7)
        L.put(f, material, by=0.05)
        L.dot(int(x), int(y) - 2, fuse, LIGHT, keep=False)


@part("armor-hollowed-sapper", slot="armor", pack="armor-foe")
def hollowed_sapper(p, fig):
    """A Hollowed sapper: sooty ash skin, a filthy leather jerkin (Base) over a torn shirt (Trim), a heavy belt with a pouch of clay charges and a little lantern glowing at the back, a coil of rope over the shoulder, wrapped legs and broken boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    _ash(p)
    p.dye("base", "#6a4a34", "leather")
    p.dye("trim", "#a39a84")
    p.colour("clay", "#c2714a")
    husk(w, "ash")
    _leg_wraps(w)
    _broken_boots(w)
    torso, sk = p["torso"], p["skirt"]
    w.legs("rag", grow=0.5, to=0.5)
    w.top("trim", neck="v", grow=0.6)
    for s in ("far", "near"):
        f = b.arm_up(s, 0.8, cap=0.3).along(-1, 0.8)
        rag(p["arm_%s_up" % s], f, "trim", f.along(0.4, 1.5), cuts=(3, 0, 4, 1), wide=2, slit=0)
    j = w.chest("base", grow=1.3, top=sy - 1.8, to=J["hips"][1] - 1.5, by=-0.02)
    cx = b.chest_line()(sy + 3)
    torso.erase(j.mask & (np.abs(PX - cx) * 1.3 + (PY - (sy - 3.0)) < 6.0) & False)
    w.front_line(top=sy + 2.0, to=J["hips"][1] - 2.0, tone=DEEP)
    step(torso, j.mask & edge(j.mask, "left right"), -1)
    t = w.skirt("base", to=knee_y(w, 0.36), flare=0.9, top=below_belt(w), grow=1.3, split=below_belt(w), under=False)
    tatter(sk, t, cuts=(1, 0, 2, 0, 1), wide=3, slit=0)
    _rope_coil(w, high="near")
    w.belt("leather-dark", "brass", height=3)
    # The pouch of charges at the near hip, two of them showing, and the lantern hung behind.
    hy = int(below_belt(w))
    l1, r1 = b.torso_edges(J["hips"][1] + 1.0, 1.3)
    bag = box(int(l1), hy + 1, int(l1) + 6, hy + 6, light=0.55)
    sk.put(bag, "leather-dark")
    _charges(sk, [(int(l1) + 1, hy), (int(l1) + 4, hy)])
    lx = int(l1) - 3
    lan = box(lx, hy + 1, lx + 3, hy + 6, light=0.5)
    sk.put(lan, "iron")
    sk.put(box(lx, hy + 2, lx + 3, hy + 5).mask, "ember-glow", tone=LIGHT)
    sk.dot(lx + 1, hy + 3, "ember-glow", SHINE)
    sk.dot(lx + 1, hy, "iron", SHADOW, keep=False)
    limb_cracks(w, "ember-glow", "ash")
    chest_cracks(w, "ember-glow", "ash")
    # Soot: the forearms and hands a tone darker.
    for s in ("far", "near"):
        p["hand_%s" % s].shade(p["hand_%s" % s].of("ash"), -0.14)


@part("armor-hollowed-chief", slot="armor", pack="armor-foe")
def hollowed_chief(p, fig):
    """The sappers' chief: a heavy scorched jerkin (Base) plated with iron (Trim), a bandolier of clay charges across the chest, a wide tool belt, thick gauntlets and heavy boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    _ash(p)
    p.dye("base", "#5e3f30", "leather")
    p.dye("trim", "#7d7682", "metal")
    p.colour("clay", "#c2714a")
    husk(w, "ash")
    torso, sk = p["torso"], p["skirt"]
    w.legs("rag", grow=0.7)
    w.boots("leather-dark", top=0.4, grow=1.2, toe=0.8, cap="trim", sole="leather-black", cuff="base")
    w.top("base", neck="round", grow=1.5, to=J["hips"][1] + 0.5)
    w.sleeve("base", to=0.42, grow=1.3, puff=0.6)
    # Iron plates riveted on: one across the chest, one on each shoulder.
    plate = w.chest("trim", grow=1.9, top=sy + 0.5, to=sy + 8.5, by=-0.06)
    lit_rim(torso, plate, "top")
    for s in ("far", "near"):
        w.pauldron("trim", side=s, size=2.0, drop=0.42)
    l0, r0 = b.torso_edges(sy + 2.0, 1.9)
    for x in (int(l0) + 2, int(r0) - 3):
        torso.dot(x, int(sy) + 2, "trim", SHINE)
        torso.dot(x, int(sy) + 7, "trim", SHINE)
    t = w.skirt("base", to=knee_y(w, 0.5), flare=1.3, top=below_belt(w), grow=1.6, split=below_belt(w) + 1, under=False)
    step(sk, t.mask & edge(t.mask, "bottom"), -1)
    step(sk, t.mask & (IY == t.box()[3] - 3), -1)
    # The bandolier of charges.
    a, c = sash(w, "leather-dark", width=2, high="far", drop=1.0)
    for k in (0.2, 0.42, 0.64, 0.86):
        x, y = at(a, c, k)
        if torso.mat[canvas.OY + int(y), canvas.OX + int(x)]:
            _charges(torso, [(int(x), int(y))])
    w.belt("leather-dark", "brass", height=3)
    hy = int(below_belt(w))
    l1, r1 = b.torso_edges(J["hips"][1] + 1.0, 1.6)
    # Tools on the belt: a hammer's haft and a chisel hanging at the near hip, a pouch at the far.
    sk.stroke([(int(l1) + 2, hy), (int(l1) + 2, hy + 7)], "wood", BASE)
    sk.put(box(int(l1) + 1, hy + 7, int(l1) + 4, hy + 9, light=0.6), "trim")
    sk.stroke([(int(l1) + 5, hy), (int(l1) + 5, hy + 5)], "trim", LIGHT)
    pb = box(int(r1) - 5, hy, int(r1) - 1, hy + 5, light=0.55)
    sk.put(pb, "leather")
    step(sk, pb.mask & edge(pb.mask, "bottom left"), -1)
    # The gauntlets: thick, cuffed, banded with iron.
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        g = b.arm_low(s, 1.4).along(0.42, 1.5)
        low.put(g, "leather-dark")
        low.trim(b.arm_low(s, 1.8).along(0.42, 0.56), "trim")
        hand = p["hand_%s" % s]
        f = b.fist(s, 1.0)
        hand.put(f, "leather-dark")
        hand.shade(f.where(PY > b.fist_centre(s)[1] + 0.8), -0.2)
    limb_cracks(w, "ember-glow", "ash")
    chest_cracks(w, "ember-glow", "ash")


@part("armor-hollowed-climber", slot="armor", pack="armor-foe")
def hollowed_climber(p, fig):
    """A Hollowed wall-climber: lean ember-cracked limbs bound close in strips of dark cloth (Base), a rope and grapnel coiled over the shoulder, iron hooks (Trim) strapped to both forearms, bare clawed feet."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    _ash(p)
    p.dye("base", "#5a4660")
    p.dye("trim", "#807a88", "metal")
    husk(w, "ash", feet=False)
    bare_claws(w, "ash", "hollow")
    torso = p["torso"]
    # The bindings: bands round the chest and hips and down the thighs, skin showing between.
    trunk = b.torso(0.6)
    bands = trunk.where(((PY > sy + 1.5) & (PY < sy + 9.5)) | (PY > J["hips"][1] - 3.0))
    torso.put(bands, "base")
    step(torso, bands.mask & ((IY - int(sy)) % 3 == 0), -1)
    for s in ("far", "near"):
        up = p["leg_%s_up" % s]
        f = b.thigh(s, 0.6).along(-1, 0.72)
        rag(up, f, "base", f.along(0.4, 1.5), cuts=(2, 0, 3, 1), wide=2, slit=0)
        rings(up, f.where(up.of("base")), every=3.0)
        low = p["leg_%s_low" % s]
        g = b.shin(s, 0.5).along(0.5, 0.86)
        low.put(g, "rag")
        rings(low, g, every=2.5)
        arm = p["arm_%s_up" % s]
        h = b.arm_up(s, 0.5).along(0.5, 0.86)
        arm.put(h, "rag")
        # The climbing hooks: a strap round the forearm and an iron hook curving out past the wrist.
        fore = p["arm_%s_low" % s]
        strap = b.arm_low(s, 0.8).along(0.3, 0.86)
        fore.put(strap, "leather-dark")
        rings(fore, strap, every=3.0)
        el, wr = J["elbow_" + s], J["wrist_" + s]
        o = -(b.r["wrist"] + 1.4)
        pts = [at(el, wr, 0.45, o), at(el, wr, 1.12, o), at(el, wr, 1.34, o * 0.2), at(el, wr, 1.2, -o * 0.5)]
        fore.put(canvas.line(pts[:2], 2), "trim", light=0.7)
        fore.put(canvas.line(pts[1:], 2), "trim", light=0.55)
        fore.dot(int(pts[3][0]), int(pts[3][1]), "trim", SHINE)
    a, c = _rope_coil(w, high="far")
    # The grapnel hangs at the hip from the coil's end: a shank and three iron flukes.
    sk = p["skirt"]
    gx, gy = int(c[0]) + 1, int(below_belt(w)) - 1
    sk.stroke([(gx, gy), (gx, gy + 5)], "trim", BASE)
    sk.stroke([(gx - 2, gy + 3), (gx - 2, gy + 5), (gx + 2, gy + 5), (gx + 2, gy + 3)], "trim", LIGHT)
    limb_cracks(w, "ember-glow", "ash")
    chest_cracks(w, "ember-glow", "ash")
    claws(w, "hollow", length=1.6)


# --- the Hollowed's face --------------------------------------------------------------------------

def _hollowed_face(p, head, glow):
    p.colour("ash", ASH, "skin")
    p.colour("hollow", HOLLOW)
    L, f = skull(p, head, "ash")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    # Empty sockets, a point of light in each.
    for x in range(nx - 1, nx + 3):
        for y in (e, e + 1):
            L.dot(x, y, "hollow", DEEP if y == e else SHADOW, keep=False)
    for x in (fx, fx + 1):
        for y in (e, e + 1):
            L.dot(x, y, "hollow", DEEP if y == e else SHADOW, keep=False)
    L.dot(nx + 1, e + 1, glow, SHINE)
    L.dot(fx, e + 1, glow, SHINE)
    # The brow's ridge over them, lit; the cheek fallen in under.
    for x in range(nx - 1, fx + 2):
        L.dot(x, e - 1, "ash", LIGHT, keep=False)
    for x, y in ((nx - 1, e + 3), (nx, e + 3), (nx, e + 4), (nx + 1, e + 4)):
        L.dot(x, y, "ash", DEEP, keep=False)
    # No nose, only its hole; no lips, only teeth.
    px, py = m["nose"]
    L.dot(px - 1, py, "hollow", SHADOW, keep=False)
    L.dot(px - 1, py + 1, "hollow", SHADOW, keep=False)
    my, x0, x1 = m["mouth"]
    for x in range(x0 - 1, x1 + 2):
        L.dot(x, my, "tooth", BASE if (x - x0) % 2 else SHADOW, keep=False)
        L.dot(x, my + 1, "hollow", SHADOW, keep=False)
    # The cracks: one over the skull to the brow, one up the jaw.
    crack(L, [(-4, -13), (-2, -11), (-3, -9)], glow, "ash")
    crack(L, [(-5, -3), (-3, -2), (-2, 0)], glow, "ash", hot=False)
    crack(L, [(2, -13), (3, -11)], glow, "ash", hot=False)
    # A few wisps of scorched hair at the back of the crown.
    L.stroke([(-5, -14), (-6, -15)], "ash", DEEP)
    L.stroke([(-2, -15), (-2, -15)], "ash", DEEP)


@part("face-hollowed", slot="face", pack="face-foe")
def face_hollowed(p, head):
    """A Hollowed: a gaunt lipless head of ash-grey burnt paper, cracked with ember light, an ember point in each empty socket."""
    _hollowed_face(p, head, "ember-glow")


@part("face-crown-hollowed", slot="face", pack="face-foe")
def face_crown_hollowed(p, head):
    """The Crown's raised dead: the same head, lit violet."""
    _hollowed_face(p, head, "gem-violet")
