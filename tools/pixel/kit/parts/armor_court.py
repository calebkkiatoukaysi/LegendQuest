"""
The court and the great houses: the palace's people (King Leon, Elara, the Royal Guard, the
livery, the courtiers), the Soul-Bound's later selves (the Champion, the Lord Protector, the
Sovereign), the Guild's Archmage, Crane, and the Morvaine valley (Severin, Valencia, Isadora, their
household and the valley's people).

These are told apart by their big shapes and two colours each: a tabard with a sun, a coat to the
floor, a gown and its train, an ermine collar, a collar that stands up round the jaw. Patterns are
kept quiet (a band, a border, a few fur tips), because a busy one shimmers when a limb turns.
The card's blacks and navies are drawn as deep violets and royal blues: nothing here is black.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import cuffs, hip_x, mantle, pouch
from .armor_player import IX, IY, ankle_y, below_belt, hem_back, knee_y, lit_rim, rim, step, vest
from .armor_town import long_skirt, satchel, shawl, shirt

np = canvas.np

PACK = "armor-court"

#: The court's own colours, by name, so the houses share them.
ROYAL = "#2f4fa8"      # Elara's royal blue
PALACE = "#30458e"     # the palace's navy, kept a blue
SUN = "gold"
MIDNIGHT = "#35407f"
VELVET = "#40364c"     # Morvaine "black" velvet: a deep violet-grey
WINE = "#8e2440"
BONE = "#e9e1d0"
IVORY = "#ece5d3"
ERMINE = "#f7f4ec"
COBALT = "#2c58ba"


# --- the tailor's extras this batch needed --------------------------------------------------------

def stand_collar(w, material, height=4.0, spread=1.2, lining=None, grow=0.8, by=0.0, rim_of=None):
    """A stiff standing collar round the neck, wider at its top by `spread`; the head is drawn in front of it, so it frames the jaw. `lining` shows in its open front."""
    b = w.b
    torso = w.p["torso"]
    sy = b.shoulder_y
    nk = w.J["neck"]
    r = (2.55 if b.male else 2.0) * (0.5 + 0.5 * b.lw) + grow
    cx = nk[0] - 0.3
    y1 = sy - 1.4
    y0 = y1 - height * w.fig.H
    f = lathe([(y0, cx - r - spread, cx + r + spread * 0.8), (y1, cx - r - 0.5, cx + r + 0.5)], front=0.3, roundness=0.9, slope=0.3, smooth=False)
    torso.put(f, material, by=by)
    if lining:
        fx = b.chest_line()(sy - 2.0)
        torso.trim(f.mask & (np.abs(PX - fx) < 0.9 + (y1 - PY) * 0.4), lining, by=-0.08)
    if rim_of:
        torso.trim(f.mask & edge(f.mask, "top"), rim_of)
    else:
        step(torso, f.mask & edge(f.mask, "top"), +1)
    return f


def coat(w, material, to, grow=0.8, flare=1.6, split=None, hem=None, sleeves=True, back=None, folds=5, neck="high", lining=None, sleeve_grow=None, gape=0.2):
    """A fitted coat: the body, the sleeves and skirts down to the height `to`, open from `split` down the front by `gape` a row (showing `lining`, if it has one, else the legs)."""
    J = w.J
    hips = J["hips"][1]
    body = w.top(material, neck=neck, grow=grow, to=hips + 0.5)
    if sleeves:
        w.sleeve(material, to=1.0, grow=(grow - 0.1) if sleeve_grow is None else sleeve_grow)
    if back is None:
        back = hem_back(w, to, flare, grow + 0.1) if to > knee_y(w, 1.0) + 3.0 else 0.0
    tails = w.skirt(material, to=to, flare=flare, top=hips - 0.5, grow=grow + 0.1, hem=hem, back=back)
    L = w.p["skirt"]
    if folds:
        w.folds(tails, "skirt", every=folds, start=0.3, depth=-0.15)
    if split is not None:
        cx = w.b.chest_line()(hips)
        wedge = tails.mask & (PY > split) & (np.abs(PX - cx - 0.5) < 0.6 + (PY - split) * gape)
        if lining:
            L.trim(wedge, lining, by=-0.1)
            step(L, wedge & edge(wedge, "bottom"), -1)
        else:
            L.erase(wedge)
        tails = tails.without(wedge)
        tails.wedge = wedge
    return body, tails


def double_buttons(w, material, top, to, every=3, tone=LIGHT):
    w.buttons(material, top=top, to=to, every=every, dx=-2.0, tone=tone)
    w.buttons(material, top=top, to=to, every=every, dx=1.0, tone=tone)


def sun(L, x, y, material="trim", big=True):
    """A sun worked in thread or metal: a disc and its rays. Big is nine pixels across, small five."""
    x, y = int(x), int(y)
    if big:
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                if abs(dx) + abs(dy) <= 3:
                    L.dot(x + dx, y + dy, material, LIGHT if dx + dy > -2 else SHINE, keep=False)
        L.dot(x - 1, y - 1, material, SHINE, keep=False)
        L.dot(x + 1, y + 1, material, BASE, keep=False)
        L.dot(x + 1, y + 2, material, BASE, keep=False)
        L.dot(x + 2, y + 1, material, BASE, keep=False)
        for dx, dy in ((0, -4), (0, 4), (-4, 0), (4, 0), (-3, -3), (3, -3), (-3, 3), (3, 3)):
            L.dot(x + dx, y + dy, material, LIGHT if dy < 0 else BASE)
    else:
        for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
            L.dot(x + dx, y + dy, material, SHINE if (dx, dy) == (0, 0) else LIGHT if dy <= 0 else BASE, keep=False)
        for dx, dy in ((0, -2), (0, 2), (-2, 0), (2, 0)):
            L.dot(x + dx, y + dy, material, BASE)


def tabard(w, material, to, border=None, grow=1.3):
    """A tabard: a panel over the trunk, front and back, hanging to a height, belted; its edges in `border`."""
    b, J = w.b, w.J
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = w.p["torso"]
    f = b.torso(grow).where((PY > sy - 2.6) & (PY <= hips + 0.5))
    f = f.without((PY < sy - 0.8) & (np.abs(PX - J["neck"][0]) < 3.0))
    torso.put(f, material)
    if border:
        torso.trim(f.mask & edge(f.mask, "top") & (PY < sy + 0.5), border)
    flare = 0.9
    tails = w.skirt(material, to=to, flare=flare, top=hips - 0.5, grow=grow, under=False)
    sk = w.p["skirt"]
    w.folds(tails, "skirt", every=6, start=0.3, depth=-0.13)
    if border:
        last = tails.mask & edge(tails.mask, "bottom")
        band = last | (shift(last, 0, -1) & tails.mask)
        sk.trim(band, border)
        # The linked rings, as quietly as they'll go: every third stitch of the band a tone down.
        step(sk, shift(last, 0, -1) & tails.mask & (IX % 3 == 0), -1)
        side = tails.mask & edge(tails.mask, "left right") & (PY > hips + 3.0)
        sk.trim(side, border)
    return f, tails


def hip_sword(w, grip="leather-dark", guard="steel", scabbard="leather-dark", chape="steel", length=24.0, mark=None, pommel=None):
    """A sword in its scabbard at the near hip, on the skirt's piece so it swings with the hips: the scabbard back and down, the hilt forward and up."""
    L = w.p["skirt"]
    hips = w.J["hips"][1]
    k = w.fig.H
    x = hip_x(w, "near") + 2
    top = (x + 0.5, hips + 0.5)
    tip = (x - 7.5 * k, hips + length * k)
    sc = limb(top, tip, [(0.0, 1.35), (1.0, 0.85)], round_start=False)
    L.put(sc, scabbard, by=0.06)
    L.set(sc.mask & edge(sc.mask, "bottom"), SHADOW)
    if chape:
        L.trim(sc.along(0.88, 1.5), chape)
    n = math.hypot(top[0] - tip[0], top[1] - tip[1])
    ux, uy = (top[0] - tip[0]) / n, (top[1] - tip[1]) / n
    end = (top[0] + ux * 5.5 * k, top[1] + uy * 5.5 * k)
    L.put(limb(top, end, 0.85), grip, by=0.05)
    px, py = -uy, ux
    L.put(canvas.line([(top[0] - px * 3.0, top[1] - py * 3.0), (top[0] + px * 3.0, top[1] + py * 3.0)], 1), guard, light=0.78)
    if mark:
        L.dot(int(math.floor(top[0])), int(math.floor(top[1])), mark, LIGHT)
    if pommel:
        L.dot(int(math.floor(end[0])), int(math.floor(end[1])), pommel, LIGHT)


def back_hilt(w, grip, guard="steel", mark=None):
    """A long sword strapped across the back: only its hilt shows, over the near shoulder."""
    torso = w.p["torso"]
    b = w.b
    sn = w.J["shoulder_near"]
    sy = b.shoulder_y
    k = w.fig.H
    a = (sn[0] + 2.0, sy - 2.0)
    c = (sn[0] - 3.2 * k, sy - 2.0 - 8.5 * k)
    torso.put(limb(a, c, 0.85), grip, by=0.05)
    g = (sn[0] + 1.0, sy - 3.2)
    torso.put(canvas.line([(g[0] - 2.6, g[1] + 1.3), (g[0] + 2.4, g[1] - 1.5)], 1), guard, light=0.78)
    if mark:
        torso.dot(int(math.floor(g[0])), int(math.floor(g[1])), mark, LIGHT)
    torso.dot(int(math.floor(c[0])), int(math.floor(c[1])), guard, LIGHT)
    # Its strap across the chest.
    left, right = b.torso_edges(sy + 1.0, 0.8)
    l2, r2 = b.torso_edges(w.J["hips"][1] - 3.0, 0.8)
    w.strap("leather-dark", (int(left) + 1, int(sy)), (int(r2) - 1, int(w.J["hips"][1]) - 4), width=1)


def fur_tips(L, mask, material, every=4, rows=3):
    """Ermine's dark tips: a few, in half-offset rows, well inside the fur."""
    inside = canvas.shrink(mask & L.mask, 1)
    at = inside & (IY % rows == 0) & ((IX + (IY // rows % 2) * (every // 2)) % every == 0)
    ys, xs = np.nonzero(at)
    for y, x in zip(ys, xs):
        L.dot(int(x) - canvas.OX, int(y) - canvas.OY, material, BASE)


def ermine(w, fur, tip, drop=6.0, grow=1.7, cap=1.5, arm=0.5):
    """A broad collar of ermine over the shoulders."""
    f = mantle(w, fur, drop=drop, grow=grow, cap=cap, arm=arm, by=0.05)
    torso = w.p["torso"]
    fur_tips(torso, f.mask & (PY > w.b.shoulder_y - 1.0), tip)
    up = w.p["arm_near_up"]
    g = w.b.arm_up("near", grow - 0.3, cap=cap).along(-1, arm - 0.12)
    fur_tips(up, g.mask, tip, every=4, rows=4)
    return f


def slashes(w, material, grow=0.9, puff=0.6, t0=0.12, t1=0.8):
    """Slashed sleeves: two long cuts down each upper arm showing the silk under."""
    for s in ("far", "near"):
        up = w.p["arm_%s_up" % s]
        g = w.b.arm_up(s, grow, cap=puff)
        cut = g.mask & (g.t > t0) & (g.t < t1) & (((g.u > -0.62) & (g.u < -0.22)) | ((g.u > 0.2) & (g.u < 0.6)))
        up.trim(cut, material, by=0.06)


def banded(p, material, every=3):
    """Polished mail, kept quiet: a darker row every few, never a weave that crawls when the arm turns."""
    for key, L in list(p.layers.items()):
        m = L.of(material)
        if m.any():
            step(L, m & (IY % every == 0), -1)


def long_gloves(w, material, up_to=0.7, grow=0.45):
    """Gloves to above the elbow."""
    w.glove(material, grow=grow)
    for s in ("far", "near"):
        low = w.p["arm_%s_low" % s]
        low.put(w.b.arm_low(s, grow), material)
        up = w.p["arm_%s_up" % s]
        g = w.b.arm_up(s, grow + 0.2).along(up_to, 1.5)
        up.put(g, material)
        step(up, g.mask & (g.t <= up_to + 0.1), -1)


def square_neck(w, depth=3.0, half=3.6):
    """Cuts a square neckline out of what's on the trunk."""
    torso = w.p["torso"]
    sy = w.b.shoulder_y
    nk = w.J["neck"]
    k = w.fig.W
    cut = (PY < sy + depth * w.fig.H - 1.0) & (np.abs(PX - nk[0] - 0.4) < half * (0.5 + 0.5 * k))
    torso.erase(cut & torso.mask)
    return cut


def train(w, gown, material, reach=8.0, rise=15.0):
    """A train: the back of a gown's hem drawn out along the ground behind."""
    found = gown.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    k = w.fig.H
    f = poly([(x0 + 3.0, y1 - rise * k), (x0 - reach * k, y1 - 0.2), (x0 - reach * k + 1.5, y1), (x0 + 4.0, y1)], light=0.42)
    L = w.p["skirt"]
    L.put(f.where(~L.mask), material)
    L.set(f.mask & edge(L.mask, "bottom") & L.mask, SHADOW)
    return f


def bell_sleeves(w, material, band=None, wide=2.6, grow=0.9):
    """Wide sleeves: they open from the elbow to a hanging mouth, a band of trim near the edge."""
    b, J = w.b, w.J
    w.sleeve(material, to=0.5, grow=grow, puff=0.3)
    for s in ("far", "near"):
        low = w.p["arm_%s_low" % s]
        e, wr = J["elbow_" + s], J["wrist_" + s]
        k = 0.93 if s == "far" else 1.0
        end = (wr[0] + (wr[0] - e[0]) * 0.08, wr[1] + (wr[1] - e[1]) * 0.08)
        f = limb(e, end, [(0.0, b.r["elbow"] * k + grow), (0.35, b.r["fore"] * k + grow + 0.5), (1.0, b.r["wrist"] * k + wide)], round_end=False)
        low.put(f, material)
        if band:
            low.trim(f.along(0.62, 0.74), band)
            low.trim(f.along(0.84, 0.93), band)
        step(low, f.along(0.94, 1.5).mask, -2)


def edging(w, tails, material, layer="skirt"):
    """Narrow edging down both sides of a coat's front opening."""
    L = w.p[layer]
    wedge = getattr(tails, "wedge", None)
    if wedge is None:
        return
    L.trim(tails.mask & canvas.grow(wedge, 1) & L.mask, material)


def key_ring(L, x, y, material="brass", keys=2):
    """A ring of keys hanging at the belt."""
    L.dots([(x, y), (x + 1, y)], material, LIGHT, keep=False)
    for i in range(keys):
        L.dots([(x + i, y + 1), (x + i, y + 2), (x + i, y + 3 + i)], material, BASE if i else LIGHT, keep=False)


# --- the Soul-Bound's later selves ----------------------------------------------------------------

@part("armor-champion", "armor-champion-f", slot="armor", pack=PACK)
def champion(p, fig):
    """The Champion: the traveller's shirt, trousers and boots under a knee-length navy tabard (Base), belted, a gold sun on the chest and a sun-gold border (Trim)."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", PALACE)
    p.dye("trim", SUN)
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("brown")
    w.boots("leather", top=0.42, cuff="leather-dark")
    shirt(w, "linen", rolled=True, neck="v")
    body, tails = tabard(w, "base", to=knee_y(w, 0.96), border="trim")
    cx = b.chest_line()
    sun(p["torso"], math.floor(cx(sy + 6.0)) - 1, math.floor(sy + 6.5), "trim", big=True)
    w.belt("leather", "brass", height=2, grow=1.4)
    # Fingerless gloves: a band of leather at each wrist; and the herring on its cord.
    w.bracer("leather-dark", t0=0.72, t1=1.1, grow=0.5)
    p["torso"].dot(int(math.floor(cx(sy - 1.0))) - 1, int(sy) - 1, "wood-pale", BASE)


@part("armor-lord-protector", slot="armor", pack=PACK)
def lord_protector(p, fig):
    """The Lord Protector: a long navy coat to mid-calf (Base), stiff collar, two rows of gold buttons, a violet lining at the opening and the cuffs (Trim), black knee boots, a gold key at the hip."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#2e4390")
    p.dye("trim", "violet")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("charcoal")
    w.boots("leather-black", top=0.04, grow=0.8, toe=0.4)
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        g = b.shin(s, 0.8, flare=0.2).along(0.04, 0.7)
        step(low, g.mask & (np.abs(g.u - 0.35) < 0.2), +1)
    to = ankle_y(w, 0.42)
    body, tails = coat(w, "base", to=to, grow=0.9, flare=3.0, split=hips + 2.0, lining="trim", hem="gold")
    edging(w, tails, "gold")
    stand_collar(w, "base", height=4.2, spread=1.2, lining="linen", rim_of="gold")
    # The cravat in the collar's opening, and the herring under it.
    cx = b.chest_line()
    x = int(math.floor(cx(sy - 1.0)))
    torso.dot(x, int(sy) - 2, "charcoal", BASE, keep=False)
    torso.dot(x, int(sy) - 1, "charcoal", SHADOW, keep=False)
    torso.dot(x, int(sy) + 1, "wood-pale", BASE)
    w.front_line(top=sy + 2.0, to=hips - 1.5, tone=SHADOW)
    double_buttons(w, "gold", top=sy + 3.0, to=hips - 3.0, every=3)
    cuffs(w, "trim", t0=0.8, grow=1.1)
    for s in ("far", "near"):
        g = b.arm_low(s, 1.1).along(0.8, 1.5)
        p["arm_%s_low" % s].trim(g.mask & (g.t <= 0.88), "gold")
    w.belt("leather-black", "gold", height=2, grow=1.0)
    # The outer key on the near hip, and the pouch with the shard's light in it on the far.
    L = p["skirt"]
    kx, ky = hip_x(w, "near") + 2, int(hips) + 1
    L.dots([(kx, ky), (kx + 1, ky), (kx - 1, ky + 1), (kx + 2, ky + 1), (kx, ky + 2), (kx + 1, ky + 2)], "gold", LIGHT, keep=False)
    L.dots([(kx, ky + 3), (kx, ky + 4), (kx, ky + 5), (kx, ky + 6), (kx + 1, ky + 6), (kx + 1, ky + 4)], "gold", BASE, keep=False)
    fx = hip_x(w, "far") - 5
    pouch(w, fx, int(hips) + 1, "leather-black", 4, 4, clasp=None)
    L.dot(fx + 2, int(hips) + 1, "gem-violet", SHINE)
    L.dot(fx + 1, int(hips) + 1, "gem-violet", LIGHT)
    L.dot(fx + 2, int(hips) + 2, "gem-violet", BASE)
    w.glove("leather-black", grow=0.4)


@part("armor-sovereign", slot="armor", pack=PACK)
def sovereign(p, fig):
    """The Sovereign: close plate of violet-dark steel (Base) edged in gold and violet (Trim) over the long navy coat, its stiff collar turned up round the jaw, its violet lining at the split; armoured boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#4f4a72", "metal")
    p.dye("trim", "violet")
    p.colour("coat", "#2e4390")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("charcoal")
    to = ankle_y(w, 0.3)
    body, tails = coat(w, "coat", to=to, grow=0.8, flare=2.6, split=hips + 2.0, lining="trim")
    edging(w, tails, "gold")
    # The legs: greaves, knee cops and sabatons.
    w.greave("base", t0=0.1, t1=1.3, grow=0.9, knee="base")
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        k = J["knee_" + s]
        cop = ball((k[0] + 0.4, k[1] + 0.3), b.r["knee"] + 1.4)
        low.trim(cop.mask & edge(cop.mask, "bottom"), "gold")
        foot = p["foot_%s" % s]
        f = b.foot(s, 0.5, 0.5)
        foot.put(f, "base")
        x0, y0, x1, y1 = f.box()
        step(foot, f.mask & (IY == y1 - 1), -2)
    side = b.foot_side(J["ankle_near"], 1.0, 0.5, 0.5)
    p["foot_near.side"].put(side, "base")
    x0, y0, x1, y1 = side.box()
    step(p["foot_near.side"], side.mask & (IY == y1 - 1), -2)
    # The breastplate and a short fauld, every edge in gold with violet inside it.
    breast = w.chest("base", grow=1.4, top=sy - 1.2, to=b.waist_y + 1.0, by=0.08)
    low_edge = breast.mask & edge(breast.mask, "bottom")
    torso.trim(low_edge, "gold")
    torso.trim(shift(low_edge, 0, -1) & breast.mask, "trim")
    waist = b.torso(1.2).where((PY > b.waist_y + 1.0) & (PY <= hips + 0.5))
    torso.put(waist, "base", by=-0.05)
    cx = b.chest_line()
    gx, gy = int(cx(sy + 2.5)) + 1, int(sy + 2)
    torso.set(breast.mask & (IY == gy) & (np.abs(IX - gx) <= 1), SHINE)
    fauld = w.skirt("base", to=knee_y(w, 0.3), flare=0.8, top=hips - 0.5, grow=1.3, under=False, split=hips + 1.5)
    sk = p["skirt"]
    last = fauld.mask & edge(fauld.mask, "bottom")
    sk.trim(last, "gold")
    sk.trim(shift(last, 0, -1) & fauld.mask, "trim")
    fx0, fy0, fx1, fy1 = fauld.box()
    step(sk, fauld.mask & (IY == fy0 + (fy1 - fy0) // 2), -1)
    w.belt("leather-black", "gold", y=hips - 0.5, height=1, grow=1.3)
    # The arms: pauldrons of two lames, vambraces, gauntlets.
    for s in ("far", "near"):
        up, low, hand = p["arm_%s_up" % s], p["arm_%s_low" % s], p["hand_%s" % s]
        w.pauldron("base", side=s, size=2.0, drop=0.52, layers=2)
        pf = b.arm_up(s, 0.6, cap=2.0).along(-1, 0.52)
        up.trim(pf.mask & (pf.t > 0.43), "gold")
        up.trim(pf.mask & (pf.t > 0.34) & (pf.t <= 0.43), "trim")
        lit_rim(up, pf, "top")
        vam = b.arm_low(s, 1.0).along(0.2, 0.96)
        low.put(vam, "base", by=0.04)
        low.trim(vam.mask & (vam.t <= 0.3), "gold")
        cuff = b.arm_low(s, 1.4).along(0.86, 1.5)
        low.put(cuff, "base", by=0.06)
        low.trim(cuff.mask & (cuff.t <= 0.93), "trim")
        g = b.fist(s, 0.7)
        hand.put(g, "base")
        cy = b.fist_centre(s)[1]
        step(hand, g.mask & (IY == int(np.floor(cy + 0.8))), -1)
    # The coat's collar, kept: tall and stiff, turned up round the jaw.
    stand_collar(w, "coat", height=5.6, spread=2.2, lining="trim", rim_of="gold", grow=1.0)


# --- the palace -----------------------------------------------------------------------------------

def _elara(p, fig, cape="shoulder", sword="slim", worn=False):
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#3a528f" if worn else ROYAL)
    p.dye("trim", "old-gold" if worn else SUN)
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("ink-blue")
    w.boots("leather-black", top=0.04, grow=0.8, toe=0.4)
    to = knee_y(w, 1.0) + 1.0
    body, tails = coat(w, "base", to=to, grow=0.8, flare=1.9, split=hips + 3.0, hem=None if worn else "trim")
    sk = p["skirt"]
    if worn:
        # Months in a forest: the hem torn, mud up the skirts and the boots.
        x0, y0, x1, y1 = tails.box()
        sk.erase(tails.mask & (IY >= y1 - 2) & ((IX * 3 + IY) % 5 < 2) & sk.mask)
        sk.erase(tails.mask & (IY >= y1 - 1) & (IX % 4 == 1) & sk.mask)
        p.colour("mud", "#7a6248")
        sk.trim(tails.mask & (IY >= y1 - 6) & (((IX // 3) * 7 + IY) % 5 < 2) & (IY > y1 - 4 - (IX % 3)), "mud")
        for s in ("far", "near"):
            low = p["leg_%s_low" % s]
            g = b.shin(s, 0.8, flare=0.2).along(0.62, 1.6)
            low.trim(g.mask & (g.u < 0.1), "mud")
    stand_collar(w, "base", height=3.6, spread=0.9, lining="white", rim_of="trim")
    w.front_line(top=sy + 1.0, to=hips - 1.5, tone=SHADOW)
    double_buttons(w, "trim", top=sy + 2.5, to=hips - 3.0, every=3)
    cuffs(w, "trim", t0=0.86, grow=1.0)
    w.belt("leather-dark" if worn else "leather", "trim", height=2, grow=0.9)
    w.glove("leather", grow=0.4)
    p.colour("grip-blue", "#8fa8cc", "leather")
    if sword == "slim":
        hip_sword(w, grip="leather", guard="gold", scabbard="leather-black", chape="gold", length=22.0, pommel="gold")
    elif sword == "plain":
        hip_sword(w, grip="leather-dark", guard="steel", scabbard="leather-dark", chape="iron", length=22.0)
    elif sword == "leon":
        hip_sword(w, grip="grip-blue", guard="steel", scabbard="leather", chape="iron", length=26.0, mark="gold")
    elif sword == "back":
        back_hilt(w, "grip-blue", "steel", mark="gold")
    cx = b.chest_line()
    if cape == "shoulder":
        # The short cape over the near shoulder only, to the elbow, its sun clasp at the collarbone.
        up = p["arm_near_up"]
        sn, en = J["shoulder_near"], J["elbow_near"]
        r = b.r
        g = limb(sn, en, [(0.0, r["shoulder"] + 2.2), (0.5, r["arm"] + 2.8), (1.0, r["elbow"] + 3.4)], round_end=False).along(-1, 0.94)
        up.put(g, "base", by=-0.2)
        up.trim(g.mask & (g.t >= 0.74), "trim", by=0.2)
        step(up, g.mask & (np.abs(g.u - 0.1) < 0.12) & (g.t > 0.25) & (g.t < 0.74), -1)
        yoke = b.torso(1.2).where((PY <= sy + 3.0) & (PY > sy - 2.6) & (PX < J["neck"][0] - 2.0 + (sy + 3.0 - PY) * 0.5))
        torso.put(yoke, "base", by=-0.07)
        sun(torso, math.floor(J["neck"][0]) - 3, math.floor(sy) + 1, "trim", big=False)
    elif cape == "mantle":
        # Crowned: a short white mantle over both shoulders, edged in gold.
        p.colour("mantle", "#f3efe4")
        f = mantle(w, "mantle", drop=5.5, grow=1.5, cap=1.3, arm=0.62, by=0.04)
        torso.trim(f.mask & edge(f.mask, "bottom"), "trim")
        for s in ("far", "near"):
            up = p["arm_%s_up" % s]
            g = b.arm_up(s, 1.2, cap=1.3).along(-1, 0.62)
            up.trim(g.mask & (g.t >= 0.52), "trim")
        sun(torso, math.floor(cx(sy + 1.0)), math.floor(sy), "trim", big=False)
        stand_collar(w, "base", height=3.6, spread=0.9, lining="white", rim_of="trim")
    return w


@part("armor-elara", slot="armor", pack=PACK)
def elara(p, fig):
    """Elara: a royal-blue riding coat to the knee (Base), high collar, two rows of gold buttons and gold at hem, cuffs and collar (Trim); a short cape on the near shoulder with a sun clasp; black riding boots; a slim sword."""
    _elara(p, fig)


@part("armor-elara-field", slot="armor", pack=PACK)
def elara_field(p, fig):
    """Elara after months of war: the same coat faded, torn at the hem and muddied, the gold dulled, no cape or hip sword; her father's sword on her back, its blue grip over the near shoulder."""
    _elara(p, fig, cape=None, sword="back", worn=True)


@part("armor-elara-queen", slot="armor", pack=PACK)
def elara_queen(p, fig):
    """Elara crowned: the riding coat under a short white-and-gold mantle over both shoulders, her father's old sword at her hip."""
    _elara(p, fig, cape="mantle", sword="leon")


@part("armor-elara-disguise", slot="armor", pack=PACK)
def elara_disguise(p, fig):
    """Elara in disguise: no gold anywhere. A plain charcoal waistcoat (Base) over a white shirt, dark breeches (Trim), scuffed riding boots, a plain sword."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#4c4a5a")
    p.dye("trim", "#5a4a44")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("trim")
    w.boots("leather", top=0.06, grow=0.8, toe=0.4)
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        g = b.shin(s, 0.8, flare=0.2).along(0.5, 1.2)
        step(low, g.mask & (g.u > -0.2) & (g.u < 0.3) & (IY % 4 == 0), +1)
    shirt(w, "white", rolled=False, neck="v", full=True)
    vest(w, "base", v=8.0, grow=1.0, to=hips + 0.5)
    w.front_line(top=sy + 4.5, to=hips, tone=SHADOW)
    w.buttons("horn", top=sy + 5.5, to=hips - 2.0, every=3, dx=1.0, tone=LIGHT)
    w.belt("leather-dark", "iron", height=2)
    hip_sword(w, grip="leather-dark", guard="iron", scabbard="leather-dark", chape="iron", length=22.0)


def _leon_sword(w):
    w.p.colour("grip-blue", "#9fb2cc", "leather")
    hip_sword(w, grip="grip-blue", guard="steel", scabbard="leather", chape="iron", length=27.0, mark="gold")


@part("armor-leon", slot="armor", pack=PACK)
def leon(p, fig):
    """King Leon: a long white robe-coat to the ankles (Base) with sun gold at hem, cuffs and sash (Trim), a broad ermine collar, soft white boots, the old sword at his hip."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", IVORY)
    p.dye("trim", SUN)
    p.colour("ermine", ERMINE)
    p.colour("tip", "#4a4254")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("base", grow=0.5)
    w.boots("white", top=0.5, grow=0.7, toe=0.4, sole="leather-pale")
    to = ankle_y(w, 0.86)
    body, tails = coat(w, "base", to=to, grow=1.0, flare=2.6, hem="trim", folds=5)
    sk = p["skirt"]
    # A second, narrow band of gold above the hem.
    x0, y0, x1, y1 = tails.box()
    sk.trim(tails.mask & (IY == y1 - 5), "trim")
    w.front_line(top=sy + 4.0, to=hips - 2.0, tone=SHADOW)
    cuffs(w, "trim", t0=0.82, grow=1.2)
    # The sash, its knot and ends at the far hip.
    sash = b.torso(1.2).where((PY > hips - 4.0) & (PY <= hips + 0.4))
    torso = p["torso"]
    torso.put(sash, "trim")
    step(torso, sash.mask & edge(sash.mask, "bottom"), -1)
    fx = hip_x(w, "far")
    sk.put(limb((fx - 3.0, hips), (fx - 2.0, hips + 9.0), [(0, 1.5), (1, 1.1)], round_start=False, round_end=False), "trim")
    sk.set(sk.of("trim") & edge(sk.of("trim"), "bottom") & (PY < hips + 11.0), SHADOW)
    ermine(w, "ermine", "tip", drop=6.5, grow=1.7, cap=1.6, arm=0.5)
    _leon_sword(w)


@part("armor-leon-furs", slot="armor", pack=PACK)
def leon_furs(p, fig):
    """King Leon, ill: a heavy navy robe (Base) lined and collared in white fur (Trim), a woollen blanket round the shoulders, the old sword still at his hip."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#34488c")
    p.dye("trim", "#efe8d8")
    p.colour("blanket", "#b0604a")
    p.colour("stripe", "#e0c890")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("base", grow=0.5)
    w.boots("leather-pale", top=0.55, grow=0.9, toe=0.5, sole="leather")
    to = ankle_y(w, 0.9)
    body, tails = coat(w, "base", to=to, grow=1.5, flare=2.8, folds=6, sleeve_grow=1.4)
    sk = p["skirt"]
    # The fur lining turned out: down the front, round the hem and at the cuffs.
    w.opening("trim", width=1.6, top=sy + 3.0, to=hips + 0.5)
    cx = b.chest_line()(hips)
    sk.trim(tails.mask & (np.abs(PX - cx - 0.3) < 1.7), "trim")
    last = tails.mask & edge(tails.mask, "bottom")
    sk.trim(last | (shift(last, 0, -1) & tails.mask) | (shift(last, 0, -2) & tails.mask), "trim")
    step(sk, last, -1)
    cuffs(w, "trim", t0=0.76, grow=2.0)
    w.belt("leather", "brass", height=2, grow=1.6)
    # The blanket round the shoulders, striped near its edge, over a thick fur collar.
    f = mantle(w, "blanket", drop=8.0, grow=2.0, cap=1.8, arm=0.66, by=0.02)
    torso.trim(f.mask & (IY == int(math.floor(sy + 5.0))), "stripe")
    for s in ("far", "near"):
        g = b.arm_up(s, 1.7, cap=1.8).along(-1, 0.66)
        p["arm_%s_up" % s].trim(g.mask & (g.t > 0.4) & (g.t <= 0.5), "stripe")
    nk = J["neck"]
    fur = lathe([(sy - 5.2, nk[0] - 4.8, nk[0] + 4.2), (sy - 2.6, nk[0] - 6.6, nk[0] + 5.8), (sy - 0.2, nk[0] - 5.4, nk[0] + 4.8)], front=0.3, roundness=0.9, slope=0.6)
    torso.put(fur, "trim", by=0.05)
    step(torso, fur.mask & edge(fur.mask, "bottom"), -1)
    _leon_sword(w)


@part("armor-royal-guard", slot="armor", pack=PACK)
def royal_guard(p, fig):
    """The Royal Guard: a navy tabard (Base) with a large gold sun over polished mail, steel pauldrons edged in gold (Trim), a white sash, navy trousers, steel-capped black boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", PALACE)
    p.dye("trim", SUN)
    p.colour("mail", "#a9b2c4", "metal")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("base")
    for s in ("far", "near"):
        p["leg_%s_up" % s].shade(b.thigh(s, 0.6).mask, -0.05)
    w.boots("leather-black", top=0.34, grow=0.9, toe=0.6, cap="steel")
    # The mail: sleeves to the wrist, a collar of it at the throat, and its skirt showing under the tabard.
    w.top("mail", neck="high", grow=0.8)
    w.sleeve("mail", to=1.0, grow=0.8)
    w.skirt("mail", to=knee_y(w, 0.62), flare=1.2, top=hips - 0.5, grow=1.2, under=False)
    banded(p, "mail")
    body, tails = tabard(w, "base", to=knee_y(w, 0.5), border="trim", grow=1.4)
    cx = b.chest_line()
    sun(torso, math.floor(cx(sy + 6.0)) - 1, math.floor(sy + 6.0), "trim", big=True)
    # The white sash at the waist.
    sash = b.torso(1.5).where((PY > hips - 3.2) & (PY <= hips + 0.2))
    torso.put(sash, "white")
    step(torso, sash.mask & edge(sash.mask, "bottom"), -1)
    # Pauldrons edged in gold, steel bracers and gauntlets.
    for s in ("far", "near"):
        w.pauldron("steel", side=s, size=2.0, drop=0.5, layers=1, rim="trim")
        lit_rim(p["arm_%s_up" % s], b.arm_up(s, 0.6, cap=2.0).along(-1, 0.5), "top")
    w.bracer("steel", t0=0.3, t1=0.95, grow=1.0)
    w.glove("leather-black", grow=0.5)


@part("armor-royal-livery", slot="armor", pack=PACK)
def royal_livery(p, fig):
    """The palace livery: a navy tunic to mid-thigh (Base) piped in gold with a sun badge (Trim), white collar and cuffs, navy breeches, soft brown boots, a dispatch pouch on a strap."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", PALACE)
    p.dye("trim", SUN)
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("base")
    for s in ("far", "near"):
        p["leg_%s_up" % s].shade(b.thigh(s, 0.6).mask, -0.06)
    w.boots("leather", top=0.4, grow=0.8, toe=0.4, cuff="leather-tan")
    body, tails = coat(w, "base", to=knee_y(w, 0.5), grow=0.9, flare=1.4, hem="trim", neck="round")
    w.collar("white", height=1.6, grow=0.6)
    line = w.front_line(top=sy - 1.0, to=hips - 1.5, tone=BASE)
    torso.trim(line, "trim")
    cuffs(w, "white", t0=0.88, grow=0.9)
    cx = b.chest_line()
    sun(torso, math.floor(cx(sy + 4.5)) - 4, math.floor(sy + 4.5), "trim", big=False)
    w.belt("leather", "trim", height=2)
    satchel(w, "leather-tan", strap="leather", size=5, flap="leather")


def _doublet_legs(w, breeches, hose):
    """Paned breeches to the knee, hose below, buckled shoes."""
    b, J = w.b, w.J
    p = w.p
    w.legs(hose, grow=0.4)
    w.legs(breeches, grow=1.5, to=0.46, flare=0.6)
    for s in ("far", "near"):
        up = p["leg_%s_up" % s]
        g = b.thigh(s, 1.5, flare=0.6).along(-1, 0.92)
        step(up, g.mask & (g.t >= 0.78), -1)
    w.shoes("leather-black", toe=0.4)
    for s in ("far", "near"):
        foot = p["foot_%s" % s]
        f = b.foot(s, 0.5, 0.4)
        x0, y0, x1, y1 = f.box()
        foot.dot((x0 + x1) // 2 + (1 if s == "far" else 0), y0 + 1, "silver", LIGHT)


@part("armor-noble", slot="armor", pack=PACK)
def noble(p, fig):
    """A courtier: a fitted teal velvet doublet (Base), its sleeves slashed with cream silk, a lace collar, dark paned breeches (Trim), hose, buckled shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#1f7c84")
    p.dye("trim", "#46486a")
    p.colour("silk", "#f0e6c8")
    p.colour("hose", "#6a6480")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    _doublet_legs(w, "trim", "hose")
    body = w.top("base", neck="round", grow=0.9, to=hips + 0.5)
    w.sleeve("base", to=1.0, grow=0.9, puff=0.9)
    slashes(w, "silk", grow=0.9, puff=0.9)
    cuffs(w, "silk", t0=0.88, grow=0.9)
    # The doublet's short skirt, in tabs.
    peplum = w.skirt("base", to=knee_y(w, 0.24), flare=1.2, top=hips - 0.5, grow=1.1, under=False)
    sk = p["skirt"]
    x0, y0, x1, y1 = peplum.box()
    step(sk, peplum.mask & (IX % 4 == (x0 + 1) % 4) & (IY > y0 + 3), -1)
    w.front_line(top=sy + 2.0, to=hips - 1.5, tone=SHADOW)
    w.buttons("gold", top=sy + 3.0, to=hips - 2.5, every=3, dx=1.0)
    w.belt("leather-dark", "gold", height=1, y=hips - 1.0, grow=1.1)
    # The lace collar: a wide flat fall over the shoulders.
    nk = J["neck"]
    left, right = b.torso_edges(sy + 0.4, 0.9)
    lace = lathe([(sy - 3.6, nk[0] - 3.4, nk[0] + 3.0), (sy - 1.4, left + 1.0, right - 1.0), (sy + 1.8, left + 0.4, right - 0.2)], front=0.3, roundness=0.9, slope=0.7, smooth=False)
    torso.put(lace, "white", by=0.04)
    torso.erase(lace.mask & edge(lace.mask, "bottom") & (IX % 2 == 0))
    torso.put(lace.mask & edge(lace.mask, "bottom") & (IX % 2 == 0), "base", light=0.5)
    step(torso, shift(lace.mask & edge(lace.mask, "bottom"), 0, 1) & torso.of("base"), -1)
    # A ring.
    c = b.fist_centre("near")
    p["hand_near"].dot(int(math.floor(c[0])), int(math.floor(c[1])) + 1, "gold", LIGHT)


def _gown(w, material, to=None, flare=4.2, under=None, hem=None, grow=1.0):
    """A gown's skirt from the waist to the floor: wide, in folds, the legs under it lost in its shade."""
    to = -2.6 if to is None else to
    return long_skirt(w, material, to=to, flare=flare, hem=hem, under=under, top=w.J["hips"][1] - 2.5)


@part("armor-noble-gown", slot="armor", pack=PACK)
def noble_gown(p, fig):
    """A lady of the court: a dusty-rose silk gown (Base), square neck, long sleeves slashed with cream, an embroidered bodice (Trim), a full skirt to the floor, pearls."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#d18c98")
    p.dye("trim", "#a8506e")
    p.colour("silk", "#f4ead2")
    p.colour("pearl", "#fbf8f0")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.shoes("leather-pale", toe=0.3)
    body = w.top("base", neck="round", grow=0.8, to=hips + 0.5)
    square_neck(w, depth=3.4)
    w.sleeve("base", to=1.0, grow=0.7, puff=0.9)
    slashes(w, "silk", grow=0.7, puff=0.9, t1=0.7)
    cuffs(w, "silk", t0=0.9, grow=0.8)
    # The embroidered bodice: a stomacher down the front, pointed at the waist, its edge picked out.
    cx = b.chest_line()
    c = cx(sy + 6.0)
    span = hips + 1.0 - (sy + 2.4)
    panel = body.mask & (PY > sy + 2.4) & (np.abs(PX - c) < 3.3 * (0.5 + 0.5 * fig.W) * (1.0 - (PY - sy - 2.4) / span * 0.72) + 0.4)
    torso.trim(panel, "trim")
    step(torso, panel & edge(panel, "left right"), +1)
    step(torso, panel & (IY % 3 == 0) & ~edge(panel, "left right"), -1)
    gown = _gown(w, "base", flare=4.6)
    sk = p["skirt"]
    # The skirt parts over a front panel of the bodice's silk.
    x0, y0, x1, y1 = gown.box()
    c0 = cx(hips)
    front = gown.mask & (np.abs(PX - c0 - 0.3) < 0.8 + (PY - hips) * 0.085) & (PY > hips + 1.0)
    sk.trim(front, "trim")
    step(sk, front & edge(front, "left right"), +1)
    step(sk, gown.mask & (IY == y1 - 1), -1)
    # Pearls: a short string at the throat.
    nk = J["neck"]
    y = int(math.floor(sy - 1.6))
    for i, dx in enumerate((-2, -1, 0, 1, 2)):
        torso.dot(int(math.floor(nk[0])) + dx, y + (1 if abs(dx) < 2 else 0), "pearl", LIGHT, keep=(dx == 0))


# --- the Guild, and Crane -------------------------------------------------------------------------

@part("armor-thessaly", slot="armor", pack=PACK)
def thessaly(p, fig):
    """Archmage Thessaly: an A-line cobalt robe to the ankle (Base), wide sleeves, two bands of pale silver at hem and cuffs (Trim), a short mantle with a high collar, a dark sash with keys and a book on a chain."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", COBALT)
    p.dye("trim", "#cfd6e4")
    p.colour("sash", "#3e3a5c")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("base", grow=0.4)
    w.boots("leather-dark", top=0.7, grow=0.6, toe=0.3)
    w.top("base", neck="high", grow=0.9, to=hips + 0.5)
    bell_sleeves(w, "base", band="trim", wide=2.8)
    hem_y = ankle_y(w, 0.9)
    flare = 3.6
    robe = w.skirt("base", to=hem_y, flare=flare, top=below_belt(w) - 2, grow=1.1, back=hem_back(w, hem_y, flare, 1.1))
    sk = p["skirt"]
    w.folds(robe, sk, every=5, depth=-0.17, start=0.22)
    x0, y0, x1, y1 = robe.box()
    sk.trim(robe.mask & (IY >= y1 - 3) & (IY < y1 - 1), "trim")
    sk.trim(robe.mask & (IY >= y1 - 7) & (IY < y1 - 5), "trim")
    # The motif: a plain key pattern, the upper band's lower row broken every fourth stitch.
    step(sk, robe.mask & (IY == y1 - 6) & (IX % 4 < 2), -1)
    step(sk, robe.mask & (IY == y1 - 1), -1)
    # The sash, the keys and the slim book on its chain.
    sash = b.torso(1.1).where((PY > hips - 3.4) & (PY <= hips + 0.4))
    torso.put(sash, "sash")
    step(torso, sash.mask & edge(sash.mask, "bottom"), -1)
    kx = hip_x(w, "near") + 3
    key_ring(sk, kx, int(hips) + 1, "brass", keys=2)
    fx = hip_x(w, "far") - 5
    sk.dots([(fx + 2, int(hips) + 1), (fx + 2, int(hips) + 2)], "brass", SHADOW, keep=False)
    book = box(fx, int(hips) + 3, fx + 4, int(hips) + 8, light=0.6)
    sk.put(book, "leather-red")
    sk.set(book.mask & edge(book.mask, "bottom left"), SHADOW)
    sk.trim(box(fx + 3, int(hips) + 3, fx + 4, int(hips) + 8), "parchment")
    # The mantle and its high collar.
    f = mantle(w, "base", drop=5.0, grow=1.5, cap=1.2, arm=0.5, by=0.07)
    torso.trim(f.mask & edge(f.mask, "bottom"), "trim")
    for s in ("far", "near"):
        g = b.arm_up(s, 1.2, cap=1.2).along(-1, 0.5)
        p["arm_%s_up" % s].trim(g.mask & (g.t >= 0.4), "trim")
    stand_collar(w, "base", height=3.8, spread=1.2, rim_of="trim")
    cx = b.chest_line()
    torso.dot(int(math.floor(cx(sy + 0.5))), int(math.floor(sy)), "trim", SHINE)


@part("armor-crane", slot="armor", pack=PACK)
def crane(p, fig):
    """Crane: a floor-length plum coat (Base), close in the chest, high standing collar, a column of small silver buttons and silver trim (Trim), a white stock, narrow black boots, silver rings."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7c3470")
    p.dye("trim", "silver")
    p.colour("inside", "#54244e")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("charcoal")
    w.boots("leather-black", top=0.5, grow=0.6, toe=0.7)
    to = -3.4
    body, tails = coat(w, "base", to=to, grow=0.8, flare=2.2, split=hips + 5.0, hem="trim", lining="inside", folds=5, gape=0.1)
    edging(w, tails, "trim")
    stand_collar(w, "base", height=4.6, spread=1.0, lining="white", rim_of="trim")
    cx = b.chest_line()
    # The white stock at the throat.
    x = int(math.floor(cx(sy - 1.0)))
    torso.dots([(x, int(sy) - 2), (x - 1, int(sy) - 1), (x, int(sy) - 1), (x, int(sy))], "white", LIGHT, keep=False)
    w.front_line(top=sy + 1.0, to=hips + 0.5, tone=SHADOW)
    w.buttons("trim", top=sy + 2.0, to=hips - 0.5, every=2, dx=1.0, tone=SHINE)
    cuffs(w, "base", t0=0.84, grow=1.0)
    for s in ("far", "near"):
        g = b.arm_low(s, 1.0).along(0.84, 1.5)
        p["arm_%s_low" % s].trim(g.mask & (g.t <= 0.9), "trim")
    # Rings that catch the light, and the signet with its dark cube.
    c = b.fist_centre("near")
    hx, hy = int(math.floor(c[0])), int(math.floor(c[1]))
    p["hand_near"].dot(hx - 1, hy + 1, "silver", SHINE)
    p["hand_near"].dot(hx + 1, hy + 1, "silver", LIGHT)
    c = b.fist_centre("far")
    hx, hy = int(math.floor(c[0])), int(math.floor(c[1]))
    p["hand_far"].dot(hx, hy + 1, "silver", SHINE)
    p["hand_far"].dot(hx + 1, hy + 1, "tar", BASE)


# --- the Morvaine valley --------------------------------------------------------------------------

@part("armor-severin", slot="armor", pack=PACK)
def severin(p, fig):
    """Lord Severin: a long close coat of dark velvet to the ankles (Base), a high collar lined in wine red, a wine waistcoat (Trim), tarnished silver clasps, a dark cravat with a red stone, long boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", VELVET)
    p.dye("trim", WINE)
    p.colour("clasp", "#aab0b8", "metal")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("charcoal")
    w.boots("leather-black", top=0.05, grow=0.7, toe=0.6)
    to = ankle_y(w, 0.9)
    body, tails = coat(w, "base", to=to, grow=0.8, flare=2.0, split=hips + 3.0, lining="trim", folds=5, gape=0.15)
    sk = p["skirt"]
    step(sk, sk.of("base") & edge(sk.mask, "bottom"), -1)
    # The waistcoat in the coat's open chest, and the cravat with its stone.
    cx = b.chest_line()
    c = cx(sy + 3.0)
    vee = body.mask & (PY > sy - 1.0) & (PY < sy + 7.0) & (np.abs(PX - c) < 2.6 - (PY - sy + 1.0) * 0.3)
    torso.trim(vee, "trim")
    x = int(math.floor(cx(sy - 1.0)))
    torso.dots([(x - 1, int(sy) - 1), (x, int(sy) - 1), (x, int(sy))], "charcoal", SHADOW, keep=False)
    torso.dot(x, int(sy) + 1, "gem-red", LIGHT)
    # Three silver clasps across the closing.
    for y in np.arange(sy + 8.0, hips - 1.0, 3.5 * max(fig.H, 0.7)):
        fx = int(math.floor(cx(y)))
        torso.dots([(fx - 2, int(y)), (fx - 1, int(y)), (fx, int(y)), (fx + 1, int(y))], "clasp", LIGHT, keep=False)
        torso.dot(fx - 2, int(y), "clasp", SHINE, keep=False)
    stand_collar(w, "base", height=5.2, spread=2.0, lining="trim", grow=0.9)
    # The collar's wine lining shows all along its top edge.
    w.glove("leather-black", grow=0.4)
    cuffs(w, "base", t0=0.86, grow=1.0)
    for s in ("far", "near"):
        g = b.arm_low(s, 1.0).along(0.86, 1.5)
        p["arm_%s_low" % s].trim(g.mask & (g.t <= 0.91), "trim")


@part("armor-valencia", slot="armor", pack=PACK)
def valencia(p, fig):
    """Lady Valencia: a fitted bone-white gown (Base), long-sleeved, a very high stiff collar framing the jaw, a wine-red underskirt at the front split and wine seams (Trim), long dark-wine gloves, black heeled boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", BONE)
    p.dye("trim", WINE)
    p.colour("glove", "#6a1e38", "leather")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.boots("leather-black", top=0.6, grow=0.5, toe=0.5)
    body = w.top("base", neck="high", grow=0.7, to=hips + 0.5)
    w.sleeve("base", to=1.0, grow=0.6)
    to = -3.0
    flare = 3.4
    back = hem_back(w, to, flare, 1.0)
    gown = w.skirt("base", to=to, flare=flare, top=hips - 1.5, grow=1.0, back=back)
    sk = p["skirt"]
    w.folds(gown, "skirt", every=5, start=0.3, depth=-0.14)
    step(sk, gown.mask & edge(gown.mask, "bottom"), -1)
    c0 = b.chest_line()(hips)
    wedge = gown.mask & (PY > hips + 6.0) & (np.abs(PX - c0 - 0.5) < 0.6 + (PY - hips - 6.0) * 0.15)
    sk.trim(wedge, "trim", by=-0.06)
    step(sk, wedge & edge(wedge, "left"), -1)
    # Wine seams: down the bodice's front and round the waist.
    line = w.front_line(top=sy + 0.5, to=hips - 1.0, tone=BASE)
    torso.trim(line, "trim")
    waist = body.mask & (IY == int(math.floor(hips - 1.0)))
    torso.trim(waist, "trim")
    long_gloves(w, "glove", up_to=0.62)
    stand_collar(w, "base", height=6.0, spread=2.6, lining="trim", grow=0.9, by=0.04)


@part("armor-isadora", slot="armor", pack=PACK)
def isadora(p, fig):
    """Lady Isadora: a long midnight-blue gown (Base) with fitted sleeves, a square neck and a train, silver night-flowers worked at the hem (Trim); gardening gloves in her belt, small silver shears on a chain."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", MIDNIGHT)
    p.dye("trim", "silver")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.shoes("leather-dark", toe=0.3)
    body = w.top("base", neck="round", grow=0.8, to=hips + 0.5)
    square_neck(w, depth=3.0)
    cut_edge = body.mask & torso.mask & edge(torso.of("base"), "top") & (PY < sy + 3.0) & (PY > sy - 0.5)
    torso.trim(cut_edge, "trim")
    w.sleeve("base", to=1.0, grow=0.6)
    for s in ("far", "near"):
        g = b.arm_low(s, 0.6).along(0.9, 1.5)
        p["arm_%s_low" % s].trim(g, "trim")
    gown = _gown(w, "base", flare=3.8)
    sk = p["skirt"]
    train(w, gown, "base", reach=9.0, rise=16.0)
    # Night-flowers at the hem: a silver line, and above it small flowers a few stitches apart.
    x0, y0, x1, y1 = gown.box()
    skirt_now = sk.of("base")
    sk.trim(skirt_now & (IY == y1 - 2), "trim")
    flowers = skirt_now & (IY >= y1 - 6) & (IY <= y1 - 5) & (IX % 5 < 2)
    sk.trim(flowers & (IX > x0 - 20), "trim")
    step(sk, skirt_now & (IY == y1 - 1), -1)
    w.belt("leather-dark", "silver", height=1, y=hips - 1.5)
    # The gloves tucked in the belt, and the shears on their chain.
    gx = hip_x(w, "near") + 2
    gl = box(gx, int(hips) - 1, gx + 3, int(hips) + 4, light=0.62)
    sk.put(gl, "leather-pale")
    sk.set(gl.mask & edge(gl.mask, "bottom left"), SHADOW)
    fx = hip_x(w, "far") - 4
    sk.dots([(fx, int(hips) + 1), (fx, int(hips) + 2), (fx, int(hips) + 3)], "silver", SHADOW, keep=False)
    sk.dots([(fx - 1, int(hips) + 4), (fx + 1, int(hips) + 4), (fx, int(hips) + 5), (fx, int(hips) + 6), (fx - 1, int(hips) + 7), (fx + 1, int(hips) + 7)], "silver", LIGHT, keep=False)


@part("armor-morvaine-livery", slot="armor", pack=PACK)
def morvaine_livery(p, fig):
    """A blood-house's livery: a dark coat with a high collar (Base) piped in wine red (Trim), a white stock and gloves, breeches and stockings, polished shoes, a ring of keys."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#453b52")
    p.dye("trim", WINE)
    p.colour("stocking", "#6c667c")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("stocking", grow=0.3)
    w.legs("base", grow=0.8, to=0.5)
    for s in ("far", "near"):
        g = b.thigh(s, 0.8)
        step(p["leg_%s_up" % s], g.mask & (g.t >= 0.9), -1)
    w.shoes("leather-black", toe=0.4)
    to = knee_y(w, 0.7)
    body, tails = coat(w, "base", to=to, grow=0.9, flare=1.5, split=hips + 1.0, hem="trim")
    edging(w, tails, "trim")
    stand_collar(w, "base", height=3.6, spread=0.8, lining="white", rim_of="trim")
    line = w.front_line(top=sy + 0.5, to=hips - 0.5, tone=BASE)
    torso.trim(line, "trim")
    w.buttons("silver", top=sy + 2.0, to=hips - 2.5, every=3, dx=2.0)
    cuffs(w, "trim", t0=0.9, grow=0.9)
    w.belt("leather-black", "silver", height=1, y=hips - 1.0)
    w.glove("white", grow=0.4)
    key_ring(p["skirt"], hip_x(w, "near") + 2, int(hips) + 1, "brass", keys=3)


@part("armor-morvaine-man", slot="armor", pack=PACK)
def morvaine_man(p, fig):
    """A valley man: a thin coat of dark grey wool buttoned to the chin (Base), a black knitted scarf (Trim), patched charcoal trousers, worn boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#6a6a78")
    p.dye("trim", "#3f3a4a")
    p.colour("trousers", "#4e4c5c")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("trousers")
    k = J["knee_near"]
    kn = box(int(k[0]) - 1, int(k[1]) - 4, int(k[0]) + 2, int(k[1]) - 1)
    p["leg_near_up"].trim(kn.mask & p["leg_near_up"].mask, "base")
    w.boots("leather-dark", top=0.55, grow=0.8, toe=0.5)
    body, tails = coat(w, "base", to=knee_y(w, 0.55), grow=0.8, flare=1.2, split=hips + 2.0)
    step(p["skirt"], tails.mask & edge(tails.mask, "bottom"), -1)
    w.front_line(top=sy - 1.0, to=hips - 0.5, tone=SHADOW)
    w.buttons("horn", top=sy + 2.0, to=hips - 2.0, every=3, dx=1.0, tone=BASE)
    # The scarf: wound round the neck, one end hanging down the chest.
    nk = J["neck"]
    wrap = lathe([(sy - 5.0 * fig.H, nk[0] - 4.2, nk[0] + 3.8), (sy - 2.6, nk[0] - 5.0, nk[0] + 4.6), (sy - 0.6, nk[0] - 4.0, nk[0] + 3.8)], front=0.3, roundness=0.9, slope=0.5)
    torso.put(wrap, "trim", by=-0.18)
    step(torso, wrap.mask & (IY == int(math.floor(sy - 2.6))), -1)
    cx = b.chest_line()
    ex = int(math.floor(cx(sy + 2.0))) - 3
    end = box(ex, int(sy) - 1, ex + 3, int(sy + 9.0 * fig.H), light=0.55)
    torso.put(end.mask, "trim", light=0.42)
    step(torso, end.mask & edge(end.mask, "left"), -1)
    torso.erase(end.mask & edge(end.mask, "bottom") & (IX % 2 == 0))


@part("armor-morvaine-woman", slot="armor", pack=PACK)
def morvaine_woman(p, fig):
    """A valley woman: a high-collared dress of dark grey wool to the ankle (Base), a black wool shawl pinned with a pewter brooch (Trim), a dark apron, black boots, a pewter cup on a chain."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#74727e")
    p.dye("trim", "#413b4c")
    p.colour("apron", "#565068")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.boots("leather-black", top=0.6, grow=0.6, toe=0.4)
    w.top("base", neck="high", grow=0.8)
    w.sleeve("base", to=1.0, grow=0.8, puff=0.2)
    w.belt("leather-dark", None, height=1, y=hips - 0.5)
    gown = long_skirt(w, "base", flare=2.8)
    # The apron: a dark panel down the front of the skirt.
    sk = p["skirt"]
    cx = b.chest_line()
    c0 = cx(hips)
    panel = gown.where((np.abs(PX - c0 + 0.5) < 4.2 * fig.W + (PY - hips) * 0.06) & (PY < ankle_y(w, 0.55)) & (PY > hips + 0.5))
    sk.put(panel, "apron")
    sk.set(panel.mask & edge(panel.mask, "bottom left"), SHADOW)
    # The pewter cup on its chain at the far hip.
    fx = hip_x(w, "far") - 3
    sk.dots([(fx, int(hips) + 1), (fx, int(hips) + 2), (fx, int(hips) + 3)], "silver", SHADOW, keep=False)
    cup = box(fx - 1, int(hips) + 4, fx + 2, int(hips) + 7, light=0.7)
    sk.put(cup, "silver")
    sk.set(cup.mask & edge(cup.mask, "bottom"), SHADOW)
    f = shawl(w, "trim", fringe=True)
    x, y = int(math.floor(cx(sy + 3.0))), int(math.floor(sy + 3.0))
    torso.dots([(x, y), (x + 1, y)], "silver", LIGHT)
    torso.dots([(x, y + 1), (x + 1, y + 1)], "silver", BASE, keep=False)
