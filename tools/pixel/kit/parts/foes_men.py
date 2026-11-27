"""
The enemies who are still men and women (batch F): bandits and Ashfall raiders, the cube's
cultists, the thralls and their knights, the Gilded, the Unmade's old bronze, and Varkhul in his
Hollow plate, whole and split.

The two knightly orders and Varkhul share one harness (harness()): the same plates, told apart by
their steel, the colour run along every edge, and their outline (a thrall-knight's is all points:
spiked pauldrons, flared tassets, long sabatons).
"""

from .. import canvas
from ..body import SIDE_FOOT
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import wraps
from .armor_player import IX, IY, below_belt, hem_back, ankle_y, knee_y, lit_rim, rim, step, vest
from .armor_town import neckerchief
from .foes import HOLLOW, crack, husk, rag, rings, sash, snapshot, tatter
from .foes_helms import THRALL, WINE

np = canvas.np


# --- bandits and raiders --------------------------------------------------------------------------

@part("armor-bandit", slot="armor", pack="armor-foe")
def bandit(p, fig):
    """A bandit's leathers: a scuffed leather jerkin (Base) over a grubby shirt, one mismatched bracer, dark trousers (Trim), worn boots, a dirty scarf at the neck and a sack of stolen goods at the belt."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", "#7d5230", "leather")
    p.dye("trim", "#4f3d3a")
    p.colour("scarf", "#a8804e")
    p.colour("shirt", "#bca98a")
    p.colour("sack", "#c9b184")
    torso, sk = p["torso"], p["skirt"]
    w.legs("trim")
    w.boots("leather-dark", top=0.5, cuff="leather")
    # A patch on the near knee.
    k = J["knee_near"]
    p["leg_near_up"].trim(box(int(k[0]) - 2, int(k[1]) - 6, int(k[0]) + 2, int(k[1]) - 2).mask, "scarf", by=-0.1)
    w.top("shirt", neck="round", grow=0.5)
    w.sleeve("shirt", to=0.66, grow=0.8)
    j = vest(w, "base", grow=1.3, v=6.0)
    step(torso, j.mask & edge(j.mask, "left right"), -1)
    w.front_line(top=sy + 3.0, to=J["hips"][1] - 1.5, tone=DEEP)
    # Scuffs: the worn places a tone paler.
    cx = b.chest_line()(sy + 6)
    step(torso, j.mask & (box(int(cx) - 7, int(sy) + 5, int(cx) - 4, int(sy) + 7).mask | box(int(cx) + 2, int(sy) + 9, int(cx) + 4, int(sy) + 12).mask), +1)
    under = snapshot(sk)
    t = w.skirt("base", to=knee_y(w, 0.34), flare=0.9, top=below_belt(w), grow=1.3, split=below_belt(w), under=False)
    tatter(sk, t, cuts=(1, 0, 2, 0), wide=3, slit=0, under=under)
    step(sk, sk.of("base") & edge(sk.of("base"), "bottom"), -1)
    w.belt("leather-dark", "brass")
    w.bracer("leather-dark", side="near", grow=1.1)
    for s in ("far",):
        band = b.arm_low(s, 0.8).along(0.7, 0.96)
        p["arm_%s_low" % s].put(band, "scarf")
    # The scarf, pulled down round the neck, its knot and ends on the chest.
    col = b.neck(1.4).where((PY > sy - 6.0) & (PY <= sy - 1.0))
    torso.put(col, "scarf")
    neckerchief(w, "scarf")
    # The sack at the far hip: lumpy, tied at the neck.
    hy = int(below_belt(w))
    l1, r1 = b.torso_edges(J["hips"][1] + 1.0, 1.3)
    sx = r1 - 2.5
    bag = ball((sx, hy + 5.0), 3.6, 4.2)
    sk.put(bag, "sack")
    sk.put(box(int(sx) - 1, hy - 1, int(sx) + 1, hy + 1, light=0.6), "sack")
    sk.stroke([(int(sx) - 2, hy + 1), (int(sx) + 1, hy + 1)], "leather-dark", BASE)
    sk.stroke([(int(sx) - 1, hy + 4), (int(sx), hy + 7)], "sack", SHADOW, over=True)


@part("armor-ashfall-raider", slot="armor", pack="armor-foe")
def ashfall_raider(p, fig):
    """An Ashfall raider: patched ash-grey leather (Base) with slate patches (Trim) over a mail shirt, a violet strip of cloth tied round the near arm, wrapped boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", "#8c8692", "leather")
    p.dye("trim", "#4c4258", "leather")
    p.colour("mail", "#8a8794", "metal")
    p.colour("band", "#8a4fd0")
    p.colour("wrap", "#8d8478")
    torso, sk = p["torso"], p["skirt"]
    w.legs("trim", grow=0.6)
    for s in ("far", "near"):
        p["leg_%s_low" % s].put(b.shin(s, 0.8).along(0.3, 1.4), "wrap")
    wraps(w, top=0.3, to=1.0, bands=4)
    w.shoes("leather-dark")
    # The mail shirt: its short sleeves and its skirt showing.
    w.top("mail", neck="round", grow=0.8)
    for s in ("far", "near"):
        f = b.arm_up(s, 1.0, cap=0.3).along(-1, 0.86)
        p["arm_%s_up" % s].put(f, "mail")
        rings(p["arm_%s_up" % s], f)
    hem = w.skirt("mail", to=knee_y(w, 0.5), flare=0.9, top=below_belt(w) - 2, grow=1.1, under=False)
    step(sk, hem.mask & ((IY - int(below_belt(w))) % 3 == 0), -1)
    # The leather: a cuirass in panels, patched; a shoulder guard on the far side only; short tassets.
    c = w.chest("base", grow=1.4, top=sy - 1.6, to=J["hips"][1] - 1.5, by=0.02)
    cx = int(b.chest_line()(sy + 6))
    for x0, y0, wide, tall in ((cx - 7, int(sy) + 2, 4, 4), (cx + 1, int(sy) + 8, 4, 4), (cx - 4, int(sy) + 12, 3, 3)):
        m = box(x0, y0, x0 + wide, y0 + tall).mask & c.mask
        torso.trim(m, "trim")
        step(torso, m & edge(m, "top left"), +1)
    step(torso, c.mask & edge(c.mask, "left right"), -1)
    t = w.skirt("base", to=knee_y(w, 0.3), flare=0.9, top=below_belt(w), grow=1.4, split=below_belt(w), under=False)
    step(sk, t.mask & edge(t.mask, "bottom"), -1)
    w.pauldron("trim", side="far", size=1.6, drop=0.42)
    w.pauldron("base", side="near", size=1.3, drop=0.36)
    w.bracer("trim", grow=1.0)
    w.belt("leather-dark", "iron")
    w.glove("leather-dark")
    # The violet strip, knotted round the near arm, its ends flying.
    up = p["arm_near_up"]
    tie = b.arm_up("near", 1.3).along(0.5, 0.72)
    up.put(tie, "band", by=0.06)
    a, e = J["shoulder_near"], J["elbow_near"]
    kx, ky = a[0] + (e[0] - a[0]) * 0.62 - b.r["arm"] - 1.0, a[1] + (e[1] - a[1]) * 0.62
    up.put(limb((kx + 1, ky), (kx - 3.0, ky + 3.0), [(0, 1.0), (1, 0.6)]), "band", by=-0.05)
    up.put(limb((kx + 1, ky), (kx - 1.0, ky + 5.0), [(0, 1.0), (1, 0.6)]), "band", by=0.05)


# --- the cube's cultists --------------------------------------------------------------------------

@part("armor-cultist", slot="armor", pack="armor-foe")
def cultist(p, fig):
    """A cube cultist: a plain dark robe to the ankle with a high collar (Base), belted with cord (Trim), a small iron cube on a chain at the chest, a coin pouch, wrapped boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", "#443a58")
    p.dye("trim", "#8d7ea6")
    p.colour("cube", "#5e5a70", "metal")
    torso, sk = p["torso"], p["skirt"]
    w.legs("base", grow=0.4)
    for s in ("far", "near"):
        p["leg_%s_low" % s].put(b.shin(s, 0.7).along(0.4, 1.4), "base", by=-0.1)
    wraps(w, top=0.4, to=1.0, bands=4)
    w.shoes("base", sole="leather-dark")
    w.top("base", neck="high", grow=1.1, to=J["hips"][1] + 0.5)
    col = w.collar("base", height=3.2, grow=1.3, by=0.05)
    step(torso, col.mask & edge(col.mask, "top"), +1)
    w.sleeve("base", to=1.0, grow=1.0, puff=0.3, flare=1.4)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        f = b.arm_low(s, 1.0, flare=1.4)
        step(low, f.mask & (f.t > 0.9), -1)
    hem = ankle_y(w, 0.9)
    robe = w.skirt("base", to=hem, flare=2.4, top=below_belt(w) - 2, grow=1.2, back=hem_back(w, hem, 2.4, 1.2))
    w.folds(robe, sk, every=4, depth=-0.18, start=0.2)
    x0, y0, x1, y1 = robe.box()
    sk.trim(robe.mask & (IY == y1 - 3), "trim", by=-0.1)
    w.front_line(top=sy - 1.0, to=J["hips"][1] - 1.0, tone=DEEP)
    # The cord, knotted, its two ends hanging; the coin pouch beside it.
    w.belt("trim", None, height=1)
    hy = int(below_belt(w))
    cx = int(b.chest_line()(J["hips"][1]))
    sk.stroke([(cx - 2, hy - 1), (cx - 2, hy + 7)], "trim", BASE)
    sk.stroke([(cx, hy - 1), (cx, hy + 5)], "trim", SHADOW)
    l1, r1 = b.torso_edges(J["hips"][1] + 1.0, 1.2)
    pb = box(int(l1) + 2, hy, int(l1) + 6, hy + 4, light=0.5)
    sk.put(pb, "leather-dark")
    sk.dot(int(l1) + 4, hy + 1, "cube", SHINE)
    # The pendant: a chain down from the collar to an iron cube, one face lit.
    px = int(b.chest_line()(sy + 5)) - 1
    torso.stroke([(px - 2, int(sy) - 1), (px, int(sy) + 4)], "trim", SHADOW, over=True)
    torso.stroke([(px + 3, int(sy) - 1), (px + 1, int(sy) + 4)], "trim", SHADOW, over=True)
    cube = box(px - 1, int(sy) + 4, px + 3, int(sy) + 8, light=0.5)
    torso.put(cube, "cube")
    torso.set(cube.mask & (IY == int(sy) + 4), SHINE)
    torso.set(cube.mask & (IX == px + 2) & (IY > int(sy) + 4), DEEP)
    torso.set(cube.mask & (IX < px + 2) & (IY > int(sy) + 4), BASE)


# --- the thralls ----------------------------------------------------------------------------------

@part("armor-thrall", slot="armor", pack="armor-foe")
def thrall(p, fig):
    """A thrall: a wine-red tabard (Base) with a dark thorn on the breast over a dark mail shirt (Trim), a high wool collar, gloves, dark trousers and boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", "#9a1f3a")
    p.dye("trim", "#5d5670", "metal")
    p.colour("dark", "#3f3550")
    p.colour("hide", "#463a50", "leather")
    torso, sk = p["torso"], p["skirt"]
    w.legs("dark")
    w.boots("hide", top=0.45, cuff=None, sole="leather-dark")
    w.top("trim", neck="round", grow=0.9)
    for s in ("far", "near"):
        up, low = p["arm_%s_up" % s], p["arm_%s_low" % s]
        f = b.arm_up(s, 1.0, cap=0.4)
        up.put(f, "trim")
        rings(up, f)
        g = b.arm_low(s, 1.0).along(-1, 0.62)
        low.put(g, "trim")
        rings(low, g)
    mailhem = w.skirt("trim", to=knee_y(w, 0.5), flare=0.9, top=below_belt(w) - 2, grow=1.1, under=False)
    step(sk, mailhem.mask & ((IY - int(below_belt(w))) % 3 == 0), -1)
    # The tabard: over the shoulders, down the chest, and a long panel front and back to the knee.
    body = w.top("base", neck="round", grow=1.5, to=J["hips"][1] + 0.5)
    step(torso, body.mask & edge(body.mask, "left right"), -1)
    panel = w.skirt("base", to=knee_y(w, 0.95), flare=0.2, top=below_belt(w) - 2, grow=0.2, under=False)
    w.folds(panel, sk, every=4, depth=-0.14, start=0.3)
    x0, y0, x1, y1 = panel.box()
    sk.trim(panel.mask & (IY >= y1 - 2), "dark")
    # The thorn: a stem with two barbs.
    cx = int(b.chest_line()(sy + 5)) - 1
    y = int(sy) + 3
    torso.stroke([(cx, y), (cx, y + 7)], "dark", BASE, over=True)
    torso.stroke([(cx - 1, y + 2), (cx - 3, y)], "dark", BASE, over=True)
    torso.stroke([(cx + 1, y + 4), (cx + 3, y + 2)], "dark", BASE, over=True)
    torso.stroke([(cx - 1, y + 6), (cx - 2, y + 5)], "dark", BASE, over=True)
    col = w.collar("dark", height=3.0, grow=1.2, by=0.04)
    step(torso, col.mask & edge(col.mask, "top"), +1)
    w.belt("hide", "trim")
    w.glove("hide", cuff=0.3, grow=0.6)


def harness(p, fig, steel="base", trim="trim", cloth="cloth", toe=0.5, flare=0.9, pauldron=2.2, breast=True, fauld=True, spikes=False):
    """
    A full harness of plate over cloth: cuisses, knee cops, greaves and sabatons; breastplate, waist
    and fauld; gorget; pauldrons, couters, vambraces and gauntlets. Every plate's edge is run in
    `trim`. `toe` lengthens the sabatons to a point, `flare` spreads the fauld, `spikes` puts a
    point on each pauldron; with breast=False the trunk is left in its cloth for the caller.
    """
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    torso = p["torso"]
    w.legs(cloth, grow=0.5)
    w.top(cloth, neck="high", grow=0.6)
    w.sleeve(cloth, to=1.0, grow=0.7)

    for s in ("far", "near"):
        up, low = p["leg_%s_up" % s], p["leg_%s_low" % s]
        cu = b.thigh(s, 1.1).along(0.08, 0.9)
        up.put(cu, steel)
        up.put(b.thigh(s, 1.1).along(0.08, 0.17), trim)
        up.shade(cu.mask & (cu.t >= 0.8), -0.2)
        gr = b.shin(s, 0.9).along(0.1, 1.3)
        low.put(gr, steel, by=0.04)
        k = J["knee_" + s]
        cop = ball((k[0] + 0.4, k[1] + 0.3), b.r["knee"] + 1.5)
        low.put(cop, steel, by=0.08)
        low.put(cop.mask & edge(cop.mask, "bottom"), trim, light=0.5)
        foot = p["foot_%s" % s]
        f = b.foot(s, 0.5, toe)
        foot.put(f, steel)
        x0, y0, x1, y1 = f.box()
        step(foot, f.mask & (IY == y1 - 1), -2)
        foot.put(f.mask & (IY == y0 + (y1 - y0) // 2), trim, light=0.5)
    side = b.foot_side(J["ankle_near"], 1.0, 0.5, toe)
    p[SIDE_FOOT].put(side, steel)
    x0, y0, x1, y1 = side.box()
    step(p[SIDE_FOOT], side.mask & (IY == y1 - 1), -2)

    if breast:
        br = w.chest(steel, grow=1.5, top=sy - 1.4, to=b.waist_y + 1.0, by=0.08)
        waist = b.torso(1.3).where((PY > b.waist_y + 1.0) & (PY <= J["hips"][1] + 0.5))
        torso.put(waist, steel, by=-0.04)
        torso.put(br.mask & edge(br.mask, "bottom"), trim, light=0.5)
        cx = b.chest_line()
        gx, gy = int(cx(sy + 2.5)) + 1, int(sy + 2)
        torso.set(br.mask & (np.abs(IX - gx) + np.abs(IY - gy) * 2 <= 2), SHINE)
        gorget = w.collar(steel, height=1.6, grow=1.0, by=0.06)
        torso.put(gorget.mask & edge(gorget.mask, "top"), trim, light=0.6)
    if fauld:
        w.skirt(cloth, to=knee_y(w, 0.4) + 2.0, flare=flare + 0.1, top=J["hips"][1] - 0.5, grow=1.4, under=False)
        fa = w.skirt(steel, to=knee_y(w, 0.4), flare=flare, top=J["hips"][1] - 0.5, grow=1.5, under=False)
        sk = p["skirt"]
        fx0, fy0, fx1, fy1 = fa.box()
        mid = fy0 + (fy1 - fy0) // 2
        step(sk, fa.mask & (IY == mid), -1)
        step(sk, fa.mask & (IY == mid + 1), +1)
        sk.put(fa.mask & edge(fa.mask, "bottom"), trim, light=0.5)
        fcx = int(np.floor(b.chest_line()(J["hips"][1] + 2)))
        step(sk, fa.mask & (IX == fcx) & (IY > fy0 + 1), -2)

    for s in ("far", "near"):
        up, low, hand = p["arm_%s_up" % s], p["arm_%s_low" % s], p["hand_%s" % s]
        rere = b.arm_up(s, 0.9).along(0.5, 0.86)
        up.put(rere, steel)
        rim(up, rere, "bottom", -1)
        w.pauldron(steel, side=s, size=pauldron, drop=0.5, rim=trim, layers=2)
        if spikes:
            sh = J["shoulder_" + s]
            out = -1.0 if s == "near" else 1.0
            spike = poly([(sh[0] + out * 0.5 - 2.0, sh[1] - pauldron - 1.0), (sh[0] + out * 4.5, sh[1] - pauldron - 8.5), (sh[0] + out * 0.5 + 2.0, sh[1] - pauldron - 1.0)], light=0.72)
            up.put(spike, steel)
            up.put(spike.mask & edge(spike.mask, "left" if out < 0 else "right"), trim, light=0.55)
        vam = b.arm_low(s, 1.0).along(0.26, 0.96)
        low.put(vam, steel, by=0.04)
        e = J["elbow_" + s]
        couter = ball((e[0], e[1] + 0.6), b.r["elbow"] * (0.93 if s == "far" else 1.0) + 1.5)
        low.put(couter, steel, by=0.08)
        low.put(couter.mask & edge(couter.mask, "bottom"), trim, light=0.5)
        g = b.fist(s, 0.7)
        hand.put(g, steel)
        step(hand, g.mask & (IY == int(np.floor(b.fist_centre(s)[1] + 0.8))), -1)
        cuff = b.arm_low(s, 1.5).along(0.84, 1.5)
        low.put(cuff, steel, by=0.06)
        low.put(b.arm_low(s, 1.5).along(0.84, 0.92), trim)
    return w


@part("armor-thrall-knight", "armor-thrall-knight-f", slot="armor", pack="armor-foe")
def thrall_knight(p, fig):
    """A thrall-knight's plate: glossy bruise-dark steel (Base), thin wine red along every edge (Trim), sharp and elegant: spiked pauldrons, flared tassets over layered dark cloth, pointed sabatons."""
    p.dye("base", THRALL, "metal")
    p.dye("trim", WINE, "metal")
    p.colour("cloth", "#3b3048")
    w = harness(p, fig, toe=2.2, flare=2.6, pauldron=2.4, spikes=True)
    b, J = w.b, w.J
    sk, torso = p["skirt"], p["torso"]
    # Layered cloth under the tassets, a second longer fall behind.
    back = snapshot(sk)
    # A wine-red line down the breast's ridge, and a long glint on the near thigh.
    sy = b.shoulder_y
    w.front_line(top=sy + 1.0, to=b.waist_y, tone=DEEP)
    w.belt("cloth", "trim", y=J["hips"][1] - 1.0, height=1)


@part("armor-gilded-knight", slot="armor", pack="armor-foe")
def gilded_knight(p, fig):
    """A Gilded knight: steel plate (Base) with gold-painted edges (Trim), a white tabard with a gold sun on the breast, armoured boots."""
    p.dye("base", "steel")
    p.dye("trim", "gold")
    p.colour("cloth", "#8a6a3c")
    w = harness(p, fig, toe=0.5, flare=0.9, pauldron=2.0, fauld=True)
    b, J = w.b, w.J
    sy = b.shoulder_y
    torso, sk = p["torso"], p["skirt"]
    # The tabard: a white panel down the breast and on to the knee, the sun on it.
    cl = b.chest_line()
    cxs = np.interp(PY[:, 0], np.arange(sy - 4, J["hips"][1] + 4, 1.0), [cl(y) for y in np.arange(sy - 4, J["hips"][1] + 4, 1.0)])[:, None]
    panel = b.torso(1.7).where((np.abs(PX - cxs + 1.5) <= 5.2) & (PY > sy - 0.5) & (PY <= J["hips"][1] + 0.5))
    torso.put(panel, "white", by=0.02)
    step(torso, panel.mask & edge(panel.mask, "left right"), -1)
    fall = w.skirt("white", to=knee_y(w, 0.9), flare=-0.4, top=below_belt(w) - 2, grow=-0.6, under=False)
    w.folds(fall, sk, every=4, depth=-0.12, start=0.3)
    x0, y0, x1, y1 = fall.box()
    sk.trim(fall.mask & (IY >= y1 - 2) & (IY < y1 - 1), "trim")
    w.belt("leather", "trim", height=2)
    sx, sy0 = int(cl(sy + 5.0)) - 1, int(sy) + 5
    torso.put(ball((sx + 0.5, sy0 + 0.5), 2.1).mask & panel.mask, "trim", light=0.7)
    for dx, dy in ((0, -4), (0, 4), (-4, 0), (4, 0), (-3, -3), (3, -3), (-3, 3), (3, 3)):
        if panel.mask[canvas.OY + sy0 + dy, canvas.OX + sx + dx]:
            torso.dot(sx + dx, sy0 + dy, "trim", BASE, keep=False)
    torso.dot(sx, sy0, "trim", SHINE)


# --- the Unmade's bronze --------------------------------------------------------------------------

@part("armor-unmade-bronze", slot="armor", pack="armor-foe")
def unmade_bronze(p, fig):
    """Ancient bronze: a corselet of bronze scale in rows (Base) with shoulder flaps, bronze greaves, a short pleated kilt (Trim) and sandals, all faded and greyed as if not quite here."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", "#a48d6c", "metal")
    p.dye("trim", "#9d8f9c")
    p.colour("faded", "#c2a898", "skin")
    p.colour("strap", "#7d6658", "leather")
    husk(w, "faded")
    torso, sk = p["torso"], p["skirt"]
    w.top("trim", neck="round", grow=0.6)
    w.sleeve("trim", to=0.3, grow=0.8)
    # The kilt: short, in stiff pleats.
    kilt = w.skirt("trim", to=knee_y(w, 0.62), flare=1.8, top=below_belt(w) - 2, grow=1.0, under=False)
    w.folds(kilt, sk, every=2, depth=-0.2, start=0.1)
    x0, y0, x1, y1 = kilt.box()
    sk.trim(kilt.mask & (IY == y1 - 2), "strap")
    # The corselet: rows of scales, read as rows; a lit top edge to each.
    c = w.chest("base", grow=1.4, top=sy - 1.4, to=J["hips"][1] - 1.0, by=0.04)
    for y in range(int(sy) + 2, int(J["hips"][1]) - 1, 3):
        step(torso, c.mask & (IY == y), -1)
        step(torso, c.mask & (IY == y + 1) & (IX % 4 != 0), +1)
    # Hanging strips under it over the kilt, bronze-tipped.
    pt = w.skirt("strap", to=knee_y(w, 0.3), flare=0.6, top=below_belt(w) - 1, grow=1.3, under=False)
    snap_cut = pt.mask & (IX % 3 == 0)
    sk.put(snap_cut, "trim", light=0.3)
    sk.put(pt.mask & edge(pt.mask, "bottom") & ~snap_cut, "base", light=0.7)
    for s in ("far", "near"):
        w.pauldron("base", side=s, size=1.3, drop=0.4)
        g = b.shin(s, 0.9).along(0.02, 0.86)
        low = p["leg_%s_low" % s]
        low.put(g, "base", by=0.05)
        lit_rim(low, g, "top")
        step(low, g.mask & (np.abs(g.u) < 0.2) & (g.t > 0.15), +1)
        w.bracer("strap", side=s, t0=0.5, t1=0.9, grow=0.7)
    w.belt("strap", "base", height=2)
    # Sandals: a sole and two straps over the faded foot.
    for key, form in (("foot_far", b.foot("far", 0.2)), ("foot_near", b.foot("near", 0.2)), (SIDE_FOOT, b.foot_side(J["ankle_near"], 1.0, 0.2))):
        L = p[key]
        L.put(form, "faded")
        x0, y0, x1, y1 = form.box()
        L.trim(form.where(PY > y1 - 1.1), "strap", tone=DEEP)
        L.trim(form.where((IY == y0 + 1) | (IY == y1 - 3)), "strap")


# --- Varkhul --------------------------------------------------------------------------------------

def _varkhul(p, fig, split):
    p.dye("base", "#5a5468", "metal")
    p.dye("trim", "#a39ca4", "metal")
    p.colour("cloth", HOLLOW)
    p.colour("surcoat", "#928a94")
    w = harness(p, fig, toe=0.9, flare=1.2, pauldron=2.8, breast=not split, fauld=not split)
    b, J = w.b, w.J
    sy = b.shoulder_y
    torso, sk = p["torso"], p["skirt"]
    glow = "ember-glow"
    if split:
        # The breast has split along its seams and fallen away: the stained padded jack under it, a half of the plate still hanging at each side.
        p.colour("jack", "#b09a74")
        jack = w.top("jack", neck="round", grow=1.0, to=J["hips"][1] + 0.5)
        for y in range(int(sy) + 2, int(J["hips"][1]), 4):
            step(torso, jack.mask & (IY == y), -1)
        w.front_line(top=sy, to=J["hips"][1], tone=SHADOW)
        cx = int(b.chest_line()(sy + 7))
        stain = ball((cx - 3.0, sy + 8.0), 3.0, 2.4).mask & jack.mask
        torso.shade(stain, -0.22)
        left, right = b.torso_edges(sy + 5.0, 1.5)
        full = b.torso(1.5).where((PY > sy - 1.0) & (PY <= b.waist_y + 3.0))
        halves = full.where((PX < left + 3.4) | (PX > right - 3.0))
        torso.put(halves, "base", by=0.04)
        inner = halves.mask & (shift(~halves.mask, 1, 0) | shift(~halves.mask, -1, 0)) & jack.mask
        torso.put(inner, "trim", tone=LIGHT)
        torso.set(halves.mask & edge(halves.mask, "bottom"), SHADOW)
        skirt = w.skirt("jack", to=knee_y(w, 0.45), flare=1.0, top=below_belt(w) - 2, grow=1.1, under=False)
        step(sk, skirt.mask & edge(skirt.mask, "bottom"), -1)
        w.folds(skirt, sk, every=4, depth=-0.14, start=0.2)
        w.belt("leather-dark", "trim", height=2)
        return w
    # The crest engraved on the breast: a faded shield shape, a tone off the iron.
    cx = int(b.chest_line()(sy + 4)) - 1
    crest = poly([(cx - 2.5, sy + 2.0), (cx + 3.5, sy + 2.0), (cx + 3.5, sy + 5.0), (cx + 0.5, sy + 8.0), (cx - 2.5, sy + 5.0)])
    step(torso, crest.mask & edge(crest.mask, "all") & torso.mask, +1)
    # The surcoat: what's left of it, hanging from the belt in ash-grey strips over the fauld.
    under = snapshot(sk)
    coat = w.skirt("surcoat", to=knee_y(w, 1.25), flare=1.6, top=below_belt(w) - 1, grow=1.7, under=False)
    tatter(sk, coat, cuts=(9, 3, 14, 5, 2, 11, 6, 13), wide=3, slit=5, under=under)
    w.folds(coat, sk, every=3, depth=-0.14, start=0.2)
    w.belt("leather-dark", "trim", height=2)
    # The seams, cracked and leaking ember light: down the breast, under the arm, at knee and elbow.
    crack(torso, [(cx + 5, sy - 1), (cx + 3, sy + 4), (cx + 5, sy + 9), (cx + 4, sy + 13)], glow, "base")
    crack(torso, [(cx - 6, sy + 6), (cx - 4, sy + 9), (cx - 6, sy + 12)], glow, "base", hot=False)
    for s in ("far", "near"):
        h, k, a = J["hip_" + s], J["knee_" + s], J["ankle_" + s]
        crack(p["leg_%s_up" % s], [(h[0] + (k[0] - h[0]) * 0.35 - 1, h[1] + (k[1] - h[1]) * 0.35), (h[0] + (k[0] - h[0]) * 0.55 + 1, h[1] + (k[1] - h[1]) * 0.55), (h[0] + (k[0] - h[0]) * 0.78 - 1, h[1] + (k[1] - h[1]) * 0.78)], glow, "base")
        crack(p["leg_%s_low" % s], [(k[0] + (a[0] - k[0]) * 0.4 + 1, k[1] + (a[1] - k[1]) * 0.4), (k[0] + (a[0] - k[0]) * 0.62 - 1, k[1] + (a[1] - k[1]) * 0.62), (k[0] + (a[0] - k[0]) * 0.8, k[1] + (a[1] - k[1]) * 0.8)], glow, "base", hot=False)
        e, wr = J["elbow_" + s], J["wrist_" + s]
        crack(p["arm_%s_low" % s], [(e[0] + (wr[0] - e[0]) * 0.4 - 1, e[1] + (wr[1] - e[1]) * 0.4), (e[0] + (wr[0] - e[0]) * 0.7 + 1, e[1] + (wr[1] - e[1]) * 0.7)], glow, "base", hot=False)
    return w


@part("armor-varkhul", slot="armor", pack="armor-foe")
def varkhul(p, fig):
    """Varkhul's Hollow plate: old fine plate of slate iron (Base), ash grey along its edges (Trim), a faded crest on the breast, its seams cracked and leaking ember light, a ragged ash-grey surcoat in strips."""
    _varkhul(p, fig, False)


@part("armor-varkhul-split", slot="armor", pack="armor-foe")
def varkhul_split(p, fig):
    """Varkhul with the armour split open: the breast fallen away from a plain stained padded jack, the ember light gone out."""
    _varkhul(p, fig, True)
