"""
The enemies that were made, not born (batch F): the three constructs (the vault's stone guardian,
the sun temple's stone priest, the Crown's violet war machine), the thornling of living wood,
Vorlaith of living glass, and the Unmade's faceless head. Each is a whole body in its own stuff
with a light inside it: gold in the stone's joints, white gold in the priest's, violet in the
machine's, yellow-green in the thornling's eyes, cold white in the glass.
"""

import math

from .. import canvas
from ..body import SIDE_FOOT
from ..canvas import PX, PY, ball, box, edge, grow, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_player import IX, IY, below_belt, hem_back, knee_y, lit_rim, step
from .foes import HOLLOW, at, claws, crack, husk, joint_glow, skull
from .hair import mass

np = canvas.np

SANDSTONE = "#d6c49c"
BLEACHED = "#e2d6b8"
CROWN_METAL = "#51408e"
BARK = "#6a4c36"
GLASS = "#b4d6e6"
FADED = "#c2a898"


def _blocks(L, form, every=6, by=-1):
    """Dressed stone: the courses' joints across a form, a tone darker."""
    found = form.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    for y in range(y0 + every - 1, y1 - 1, every):
        step(L, form.mask & (IY == y), by)


def _hands3(w, material, grow_by=1.4):
    """Big three-fingered hands: a block of a fist, two dark lines parting the fingers."""
    b = w.b
    for s in ("far", "near"):
        hand = w.p["hand_%s" % s]
        f = b.fist(s, grow_by)
        hand.put(f, material)
        cx, cy = b.fist_centre(s)
        x0, y0, x1, y1 = f.box()
        for dx in (-1.6, 1.4):
            x = int(math.floor(cx + dx))
            hand.stroke([(x, int(cy)), (x, y1 - 1)], material, DEEP, over=True)
        hand.shade(f.where(PY > cy + 1.5), -0.14)


# --- the vault's guardian -------------------------------------------------------------------------

@part("armor-construct-stone", slot="armor", pack="armor-foe")
def construct_stone(p, fig):
    """A vault construct: a guardian statue of pale dressed sandstone (Base), thin gold inlay (Trim) along its blocks, blocky shoulders, a narrow waist, heavy legs and three-fingered hands, a warm gold light in the dark gap of every joint, moss in one crack."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", SANDSTONE)
    p.dye("trim", "gold")
    p.colour("gap", HOLLOW)
    husk(w, "base", grow=0.8, hands=False)
    _hands3(w, "base")
    torso = p["torso"]
    glow = "flame"
    # The trunk: a chest block and a hip block, the waist between them a dark gap with the light in it.
    trunk = b.torso(0.8)
    waist = trunk.where((PY > b.waist_y - 1.5) & (PY < b.waist_y + 3.5))
    torso.put(waist, "gap", light=0.3)
    l, r = b.torso_edges(b.waist_y + 1.0, 0.8)
    torso.put(waist.mask & (PX > l + 3.0) & (PX < r - 3.0), "base", by=0.0, light=0.42)
    torso.put(waist.mask & (IY == int(b.waist_y + 1.0)) & (PX > l + 3.0) & (PX < r - 3.0), glow, tone=LIGHT)
    chest = trunk.where((PY > sy - 0.5) & (PY <= b.waist_y - 1.5))
    step(torso, chest.mask & edge(chest.mask, "bottom"), -1)
    # Gold along the blocks' edges: a line under the collar, a square on the breast, one down the hips.
    cl = b.chest_line()
    cx = int(cl(sy + 5.0)) - 1
    for x, y in [(cx - 3 + i, int(sy) + 2) for i in range(7)] + [(cx - 3 + i, int(sy) + 8) for i in range(7)] + [(cx - 3, int(sy) + 2 + i) for i in range(7)] + [(cx + 3, int(sy) + 2 + i) for i in range(7)]:
        if torso.mat[canvas.OY + y, canvas.OX + x] == p.material("base"):
            torso.dot(x, y, "trim", BASE, keep=False)
    torso.dot(cx, int(sy) + 5, "trim", SHINE)
    hips = trunk.where(PY > b.waist_y + 3.5)
    torso.put(hips.mask & (IY == int(b.waist_y + 5.0)), "trim", light=0.55)
    # A crack down from the far shoulder, moss grown in it; a chip out of the near hip.
    l0, r0 = b.torso_edges(sy + 2.0, 0.8)
    crack(torso, [(r0 - 3, sy - 1), (r0 - 5, sy + 2), (r0 - 4, sy + 6)], "base", "base", hot=False, tone=DEEP)
    crack(torso, [(r0 - 5, sy + 2), (r0 - 4, sy + 5)], "moss", None, hot=False, tone=BASE)
    torso.dot(int(r0) - 6, int(sy) + 3, "moss", LIGHT, keep=False)
    for s in ("far", "near"):
        up, low = p["arm_%s_up" % s], p["arm_%s_low" % s]
        # The shoulder: a squared block capping the arm, gold along its lower edge.
        cap = b.arm_up(s, 1.0, cap=2.4).along(-1, 0.42)
        up.put(cap, "base", by=0.05)
        up.put(cap.mask & (cap.t > 0.33), "trim", light=0.55)
        fore = b.arm_low(s, 1.5).along(0.2, 0.84)
        low.put(fore, "base", by=0.04)
        step(low, fore.mask & edge(fore.mask, "bottom"), -1)
        lu, ll = p["leg_%s_up" % s], p["leg_%s_low" % s]
        th = b.thigh(s, 1.2).along(0.2, 0.9)
        lu.put(th, "base")
        step(lu, th.mask & edge(th.mask, "bottom"), -1)
        sh = b.shin(s, 1.6, flare=1.2).along(0.14, 1.4)
        ll.put(sh, "base", by=0.03)
        ll.put(sh.mask & (np.abs(sh.t - 0.86) < 0.035), "trim", light=0.55)
        _blocks(ll, sh, every=7)
    # The feet: heavy blocks.
    for key, form in (("foot_far", b.foot("far", 1.3, 0.6)), ("foot_near", b.foot("near", 1.3, 0.4)), (SIDE_FOOT, b.foot_side(J["ankle_near"], 1.0, 1.3, 0.6))):
        p[key].put(form, "base")
        x0, y0, x1, y1 = form.box()
        step(p[key], form.mask & (IY == y1 - 1), -1)
    joint_glow(w, "gap", glow, grow=0.8)
    crack(p["leg_near_up"], [at(J["hip_near"], J["knee_near"], 0.45, -2.0), at(J["hip_near"], J["knee_near"], 0.6, 0.0), at(J["hip_near"], J["knee_near"], 0.75, -1.5)], "base", "base", hot=False, tone=DEEP)


@part("face-construct-vault", slot="face", pack="face-foe")
def face_construct_vault(p, head):
    """A vault construct's head: no face, only a flat round disc of polished sun-gold with a sunburst engraved on it."""
    L = p["head"]
    disc = ball((-1.0, -7.5), 8.3, 8.3, squash=0.45)
    disc.mask = disc.mask | head.mask()
    L.put(disc, "gold", by=0.04)
    m = disc.mask
    L.set(m & edge(m, "bottom left"), SHADOW)
    L.set(m & edge(m, "top") & (PX > -4), SHINE)
    # The sunburst: a boss in the middle, eight rays cut round it.
    cx, cy = 0, -8
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        L.stroke([(cx + dx * 3, cy + dy * 3), (cx + dx * 6, cy + dy * 6)], "gold", DEEP, over=True)
    for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        L.stroke([(cx + dx * 3, cy + dy * 3), (cx + dx * 4, cy + dy * 4)], "gold", DEEP, over=True)
    boss = ball((cx + 0.5, cy + 0.5), 2.0)
    L.put(boss, "gold", light=0.8)
    L.set(boss.mask & edge(boss.mask, "bottom left"), DEEP)
    L.dot(cx, cy - 1, "gold", SHINE)


# --- the sun temple's priest ----------------------------------------------------------------------

@part("armor-construct-priest", slot="armor", pack="armor-foe")
def construct_priest(p, fig):
    """A priest-construct: a guardian carved as a robed priest in sun-bleached sandstone (Base), its robes in straight folds to the feet, gold inlay worn thin (Trim), a hot white-gold light in its joints, cracked and sand-scoured, one shoulder broken and bound with old bronze bands."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", BLEACHED)
    p.dye("trim", "old-gold")
    p.colour("gap", HOLLOW)
    p.colour("light", "#fff0b4", "glow")
    husk(w, "base", grow=0.7, hands=False)
    _hands3(w, "base", 1.0)
    torso, sk = p["torso"], p["skirt"]
    w.top("base", neck="high", grow=1.3, to=J["hips"][1] + 0.5)
    # A carved stole: two gold bands down the breast, worn through in places.
    cl = b.chest_line()
    for dx in (-3, 3):
        for y in range(int(sy) - 1, int(J["hips"][1])):
            x = int(cl(y)) - 1 + dx
            if (y + dx) % 5 != 0 and torso.mat[canvas.OY + y, canvas.OX + x]:
                torso.dot(x, y, "trim", BASE if (y % 7) else SHADOW, keep=False)
    for s in ("far", "near"):
        up, low = p["arm_%s_up" % s], p["arm_%s_low" % s]
        up.put(b.arm_up(s, 1.2, cap=1.2), "base")
        el, wr = J["elbow_" + s], J["wrist_" + s]
        k = 0.93 if s == "far" else 1.0
        end = (wr[0] + (wr[0] - el[0]) * 0.05, wr[1] + (wr[1] - el[1]) * 0.05)
        f = limb(el, end, [(0.0, b.r["elbow"] * k + 1.2), (0.4, b.r["fore"] * k + 2.0), (1.0, b.r["wrist"] * k + 3.4)], flat=0.3, round_end=False)
        low.put(f, "base")
        low.put(f.mask & (np.abs(f.t - 0.84) < 0.04), "trim", light=0.5)
        step(low, f.along(0.93, 1.5).mask, -2)
    hem = -1.0
    robe = w.skirt("base", to=hem, flare=2.8, top=below_belt(w) - 2, grow=1.3, back=hem_back(w, hem, 2.8, 1.3), under="gap")
    w.folds(robe, sk, every=3, depth=-0.2, start=0.08)
    x0, y0, x1, y1 = robe.box()
    sk.trim(robe.mask & (IY >= y1 - 5) & (IY < y1 - 3) & (IX % 7 != 0), "trim")
    step(sk, robe.mask & (IY == y1 - 1), -1)
    # A girdle of stone, and the light in the gap under it.
    band = b.torso(1.5).where((PY > J["hips"][1] - 3.5) & (PY <= J["hips"][1] - 0.5))
    torso.put(band, "base", by=0.08)
    torso.put(band.mask & (IY == int(J["hips"][1] - 1.0)), "gap", light=0.3)
    torso.put(band.mask & (IY == int(J["hips"][1] - 1.0)) & (IX % 3 != 0), "light", tone=LIGHT)
    joint_glow(w, "gap", "light", joints=("elbow",), grow=1.2)
    # The near shoulder, broken: a dark break across it, the pieces held by two bronze bands.
    up = p["arm_near_up"]
    arm = b.arm_up("near", 1.2, cap=1.2)
    sh, el = J["shoulder_near"], J["elbow_near"]
    brk = [at(sh, el, 0.12, -4.5), at(sh, el, 0.3, -1.0), at(sh, el, 0.22, 1.5), at(sh, el, 0.42, 4.5)]
    up.put(canvas.line(brk, 2).mask & arm.mask, "gap", light=0.3)
    crack(up, brk, "light", "gap", hot=False, tone=LIGHT)
    for t in (0.02, 0.56):
        up.put(arm.mask & (np.abs(arm.t - t) < 0.05), "bronze", light=0.62)
    # Cracks and sand-scour.
    crack(torso, [(cl(sy + 3) + 5, sy), (cl(sy + 3) + 4, sy + 4), (cl(sy + 3) + 6, sy + 7)], "base", "base", hot=False, tone=DEEP)
    crack(sk, [(x0 + 5, y1 - 22), (x0 + 7, y1 - 16), (x0 + 5, y1 - 11)], "base", "base", hot=False, tone=DEEP)


@part("face-construct-priest", slot="face", pack="face-foe")
def face_construct_priest(p, head):
    """A priest-construct's head: a hood carved in sun-bleached sandstone, and in place of a face a round polished bronze mirror, glinting."""
    L = p["head"]
    p.colour("stone", BLEACHED)
    p.colour("gap", HOLLOW)
    m = grow(head.mask(), 1)
    for y in range(-3, 2):
        m[canvas.OY + y, canvas.OX - 7:canvas.OX + 5] = True
    hood = mass(m, centre=(-2.0, -8.0), rx=10.5, ry=10.5)
    L.put(hood, "stone")
    # The hood's peak and its fall behind, carved in two folds.
    L.put(poly([(-6, -15), (-1, -17.5), (3, -15)], light=0.7), "stone")
    L.stroke([(-4, -14), (-7, -9), (-7, -1)], "stone", SHADOW, over=True)
    L.stroke([(-2, -15), (-5, -12)], "stone", SHADOW, over=True)
    L.set(m & edge(m, "bottom"), SHADOW)
    # The mirror, set in a dark recess.
    L.put(ball((1.5, -6.5), 5.3), "gap", light=0.3)
    mirror = ball((1.5, -6.5), 4.3, squash=0.5)
    L.put(mirror, "bronze", by=0.12)
    L.set(mirror.mask & edge(mirror.mask, "bottom left"), SHADOW)
    L.stroke([(0, -9), (3, -6)], "bronze", SHINE, over=True)
    L.stroke([(-1, -7), (1, -5)], "bronze", LIGHT, over=True)
    L.dot(3, -9, "bronze", SHINE)


# --- the Crown's war machine ----------------------------------------------------------------------

@part("armor-construct-crown", slot="armor", pack="armor-foe")
def construct_crown(p, fig):
    """A crown-construct: a sleek war machine shaped like a knight in polished dark violet metal (Base), gold inlay and gold edges (Trim), broad shoulders over a narrow waist, joints of tight gold rings with violet light inside, and heavy gold-edged blades for forearms."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", CROWN_METAL, "metal")
    p.dye("trim", "gold")
    p.colour("gap", HOLLOW)
    husk(w, "base", grow=0.5, hands=False)
    torso = p["torso"]
    glow = "gem-violet"
    trunk = b.torso(0.5)
    # The breast: a broad plate coming to a point at the waist, edged in gold, a gold crown inlaid on it.
    breast = b.torso(1.6).where((PY > sy - 1.5) & (PY <= b.waist_y + 0.5))
    l, r = b.torso_edges(b.waist_y, 1.6)
    cl = b.chest_line()
    cxw = cl(b.waist_y)
    taper = (PY > sy + 6.0) & (np.abs(PX - cxw + 1.0) > (r - l) / 2.0 - (PY - (sy + 6.0)) * 0.7)
    breast = breast.without(taper)
    torso.put(breast, "base", by=0.08)
    torso.put(breast.mask & edge(breast.mask, "bottom left right") & (PY > sy + 2.0), "trim", light=0.6)
    cx = int(cl(sy + 4.0)) - 1
    for dx, tall in ((-2, 3), (0, 4), (2, 3)):
        torso.stroke([(cx + dx, int(sy) + 6), (cx + dx, int(sy) + 6 - tall)], "trim", LIGHT, over=True)
    torso.stroke([(cx - 2, int(sy) + 7), (cx + 2, int(sy) + 7)], "trim", BASE, over=True)
    torso.set(breast.mask & (np.abs(IX - (cx + 4)) + np.abs(IY - int(sy + 1)) * 2 <= 2), SHINE)
    # The waist: narrow, dark, the violet light in it; the hips a gold-edged girdle.
    waist = trunk.where((PY > b.waist_y + 0.5) & (PY < J["hips"][1] - 2.0)).without(breast.mask)
    torso.put(waist, "gap", light=0.3)
    torso.put(waist.mask & (np.abs(PX - cxw + 1.0) < 2.2), glow, tone=LIGHT)
    girdle = b.torso(1.2).where(PY >= J["hips"][1] - 2.0)
    torso.put(girdle, "base")
    torso.put(girdle.mask & edge(girdle.mask, "top"), "trim", light=0.6)
    collar = w.collar("base", height=2.0, grow=1.0, by=0.06)
    torso.put(collar.mask & edge(collar.mask, "top"), "trim", light=0.6)
    for s in ("far", "near"):
        up, low, hand = p["arm_%s_up" % s], p["arm_%s_low" % s], p["hand_%s" % s]
        # Broad pauldrons, a point rising off each.
        sh = J["shoulder_" + s]
        out = -1.0 if s == "near" else 1.0
        up.put(poly([(sh[0] - 2.5, sh[1] - 2.0), (sh[0] + out * 4.5, sh[1] - 8.0), (sh[0] + 2.5, sh[1] - 2.0)], light=0.72), "base")
        w.pauldron("base", side=s, size=3.2, drop=0.46, rim="trim", layers=1)
        # The forearm is the blade: broad at the elbow, running out past where a hand would be to a point.
        el, wr = J["elbow_" + s], J["wrist_" + s]
        tip = at(el, wr, 1.75)
        blade = canvas.slab(at(el, wr, 0.18), tip, b.r["fore"] + 2.2, 0.4, light=0.62, bevel=0.14)
        low.put(blade.where(blade.t < 0.56), "base")
        low.put(blade.mask & (blade.t < 0.56) & (np.abs(blade.u) > 0.72), "trim", light=0.62)
        hand.put(b.fist(s, 0.2), "base")
        hand.put(blade.where(blade.t >= 0.5), "base")
        hand.put(blade.mask & (blade.t >= 0.5) & (np.abs(blade.u) > 0.6), "trim", light=0.62)
        hand.put(blade.mask & (blade.t >= 0.93), "trim", light=0.8)
        # The legs: fluted greaves, pointed feet.
        lu, ll = p["leg_%s_up" % s], p["leg_%s_low" % s]
        th = b.thigh(s, 1.0).along(0.22, 0.86)
        lu.put(th, "base", by=0.04)
        lu.put(th.mask & (th.t < 0.3), "trim", light=0.6)
        gr = b.shin(s, 1.0).along(0.18, 1.3)
        ll.put(gr, "base", by=0.04)
        step(ll, gr.mask & (np.abs(gr.u - 0.2) < 0.18) & (gr.t > 0.25) & (gr.t < 0.85), +1)
        foot = b.foot(s, 0.5, 1.8)
        p["foot_%s" % s].put(foot, "base")
        x0, y0, x1, y1 = foot.box()
        p["foot_%s" % s].put(foot.mask & (IY == y1 - 1), "trim", light=0.5)
    side = b.foot_side(J["ankle_near"], 1.0, 0.5, 1.8)
    p[SIDE_FOOT].put(side, "base")
    joint_glow(w, "trim", glow, joints=("elbow", "hip", "knee", "ankle"), grow=0.9)


@part("face-construct-crown", slot="face", pack="face-foe")
def face_construct_crown(p, head):
    """A crown-construct's head: polished dark violet metal with no face, in its place a stylised gold crown, violet light glowing in the gaps between its points."""
    p.colour("metal", CROWN_METAL, "metal")
    L, f = skull(p, head, "metal")
    m = grow(head.mask(), 1) & (PY < -12)
    L.put(mass(m, centre=(-1.5, -8.0), rx=10.0, ry=10.0), "metal")
    L.stroke([(-4, -14), (-1, -15)], "metal", SHINE, over=True)
    L.stroke([(-6, -12), (-6, -10)], "metal", LIGHT, over=True)
    # A crest ridge over the skull in gold.
    L.stroke([(4, -14), (-2, -15), (-7, -12), (-8, -6)], "gold", BASE, over=True)
    # The light, then the crown over it: three points and their band.
    for y in range(-11, -4):
        for x in range(-1, 6):
            if L.mat[canvas.OY + y, canvas.OX + x]:
                L.dot(x, y, "gem-violet", LIGHT if y > -9 else SHINE, keep=False)
    for x0, top in ((-1, -9), (2, -11), (5, -9)):
        for y in range(top, -4):
            L.dot(x0, y, "gold", LIGHT if y == top else BASE, keep=False)
            if y > top + 2 and x0 < 5:
                L.dot(x0 + 1 if x0 < 2 else x0 - 1, y, "gold", SHADOW, keep=False)
    for x in range(-2, 6):
        L.dot(x, -4, "gold", LIGHT, keep=False)
        L.dot(x, -3, "gold", SHADOW, keep=False)
    L.dot(2, -4, "gem-violet", SHINE)


# --- the thornling --------------------------------------------------------------------------------

@part("armor-thornling", slot="armor", pack="armor-foe")
def thornling(p, fig):
    """A thornling: a forest sprite of living wood, thin knobbly limbs of rough dark bark (Base) with green moss in the cracks (Trim), long fingers ending in thorns, root-like feet, a few tiny white flowers on one shoulder."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", BARK, "wood")
    p.dye("trim", "#6f9a3c")
    p.colour("thorn", "#3d2a34", "wood")
    husk(w, "base", feet=False)
    torso = p["torso"]
    # Knots at the joints, and the bark's grain down each limb.
    for s in ("far", "near"):
        for key, a, c, r in (("arm_%s_low", "elbow", "wrist", 1.0), ("leg_%s_low", "knee", "ankle", 1.3)):
            L = p[key % s]
            ja, jc = J["%s_%s" % (a, s)], J["%s_%s" % (c, s)]
            L.put(ball((ja[0], ja[1] + 0.4), b.r[a] + r), "base", by=0.1)
            L.stroke([at(ja, jc, 0.35, 0.4), at(ja, jc, 0.9, 0.2)], "base", DEEP, over=True)
        for key, a, c in (("arm_%s_up", "shoulder", "elbow"), ("leg_%s_up", "hip", "knee")):
            L = p[key % s]
            ja, jc = J["%s_%s" % (a, s)], J["%s_%s" % (c, s)]
            L.stroke([at(ja, jc, 0.25, -0.6), at(ja, jc, 0.8, -0.3)], "base", DEEP, over=True)
            crack(L, [at(ja, jc, 0.35, 0.8), at(ja, jc, 0.6, 0.9)], "trim", "base", hot=False)
    cl = b.chest_line()
    cx = cl(sy + 4.0)
    torso.stroke([(cx - 3, sy + 1), (cx - 4, sy + 6), (cx - 2, sy + 11)], "base", DEEP, over=True)
    torso.stroke([(cx + 2, sy + 3), (cx + 1, sy + 9)], "base", DEEP, over=True)
    crack(torso, [(cx - 2, sy + 2), (cx - 3, sy + 6)], "trim", "base", hot=False)
    crack(torso, [(cx - 6, sy + 9), (cx - 4, sy + 13)], "trim", "base", hot=False)
    # A skirt of leaves at the hips.
    sk = p["skirt"]
    leaves = w.skirt("trim", to=J["hips"][1] + 5.0, flare=1.6, top=J["hips"][1] - 2.0, grow=0.8, under=False)
    sk.erase(leaves.mask & (IY >= leaves.box()[3] - 2) & (IX % 3 == 0))
    step(sk, sk.of("trim") & (IX % 3 == 1), -1)
    # Root feet: the foot, and roots running out along the ground.
    for key, form, ankle, way in (("foot_far", b.foot("far", 0.2), J["ankle_far"], 1), ("foot_near", b.foot("near", 0.2), J["ankle_near"], -1), (SIDE_FOOT, b.foot_side(J["ankle_near"], 1.0, 0.2), J["ankle_near"], 1)):
        L = p[key]
        L.put(form, "base")
        x0, y0, x1, y1 = form.box()
        L.stroke([(x1 - 1, y1 - 2), (x1 + 2, y1 - 1)], "base", SHADOW)
        L.stroke([(x0, y1 - 2), (x0 - 2, y1 - 1)], "base", DEEP)
        if key == "foot_near":
            L.stroke([((x0 + x1) // 2, y1 - 1), ((x0 + x1) // 2, y1 + 1)], "base", SHADOW)
    claws(w, "thorn", length=2.6)
    # The flowers on the near shoulder.
    up = p["arm_near_up"]
    sh = J["shoulder_near"]
    for dx, dy in ((-2, -3), (0, -4), (-3, -1)):
        up.dot(int(sh[0]) + dx, int(sh[1]) + dy, "white", LIGHT)
    up.dot(int(sh[0]) - 1, int(sh[1]) - 3, "trim", LIGHT, keep=False)


@part("face-thornling", slot="face", pack="face-foe")
def face_thornling(p, head):
    """A thornling's head: a knot of rough dark bark with a hollow, sly face, two glowing yellow-green eyes, a mouth like a split in a branch, and a crown of twigs and new leaves."""
    p.colour("bark", BARK, "wood")
    p.colour("hollow", HOLLOW)
    p.colour("leaf", "#6f9a3c")
    p.colour("eye", "#c8f03c", "glow")
    L, f = skull(p, head, "bark")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    # The twigs, forking, a leaf or two on each.
    for a, b2, c in (((-3, -14), (-4, -18), (-7, -20)), ((0, -14), (1, -19), (3, -21)), ((3, -13), (6, -16), (7, -19)), ((-7, -11), (-10, -13), (-11, -16))):
        L.stroke([a, b2, c], "bark", SHADOW)
        L.dot(c[0], c[1] - 1, "leaf", LIGHT, keep=False)
        L.dot(c[0] + 1, c[1], "leaf", BASE, keep=False)
    L.stroke([(-4, -17), (-2, -19)], "bark", SHADOW)
    L.dot(-2, -20, "leaf", LIGHT, keep=False)
    # The bark's grain round the knot.
    L.stroke([(-5, -12), (-7, -8), (-6, -3)], "bark", DEEP, over=True)
    L.stroke([(-2, -13), (-3, -11)], "bark", DEEP, over=True)
    # Slanted hollow eyes, lit inside.
    for x, y in ((nx - 1, e - 1), (nx, e), (nx + 1, e), (nx + 2, e + 1), (nx, e + 1), (nx + 1, e + 1), (fx, e + 1), (fx + 1, e), (fx, e), (fx + 1, e - 1)):
        L.dot(x, y, "hollow", DEEP, keep=False)
    L.dot(nx, e, "eye", LIGHT)
    L.dot(nx + 1, e + 1, "eye", SHINE)
    L.dot(fx, e + 1, "eye", SHINE)
    L.dot(fx + 1, e, "eye", LIGHT)
    # The mouth: a split, jagged, turned up at the near corner.
    my, x0, x1 = m["mouth"]
    for x, y in ((x0 - 2, my - 1), (x0 - 1, my), (x0, my + 1), (x0 + 1, my), (x1, my + 1), (x1 + 1, my)):
        L.dot(x, y, "hollow", DEEP, keep=False)


# --- Vorlaith and the Unmade ----------------------------------------------------------------------

def _fracture(L, points, on="glass"):
    """A fracture in glass: a white line with a dark one beside it."""
    crack(L, [(x + 1, y) for x, y in points], on, on, hot=False, tone=DEEP)
    crack(L, points, "light", None, hot=False, tone=LIGHT)


@part("armor-vorlaith", slot="armor", pack="armor-foe")
def vorlaith(p, fig):
    """Vorlaith's body: clear, colourless glass (Base) cracked all over in fine branching fractures, a cold white light (Trim) drifting inside it and brightest in the chest; the glass makes long still robes to the ground and a high collar, and long relaxed fingers."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.dye("base", GLASS)
    p.dye("trim", "#f4fbff", "glow")
    glass, light = "base", "trim"
    husk(w, glass)
    torso, sk = p["torso"], p["skirt"]
    w.top(glass, neck="high", grow=1.2, to=J["hips"][1] + 0.5)
    # The collar: high, flaring up behind the head.
    nk = J["neck"]
    col = lathe([(sy - 9.5, nk[0] - 7.5, nk[0] + 1.0), (sy - 5.0, nk[0] - 6.5, nk[0] + 4.0), (sy - 1.0, nk[0] - 5.0, nk[0] + 5.0)], front=0.4, roundness=0.8, slope=0.6)
    torso.put(col, glass, by=0.06)
    step(torso, col.mask & edge(col.mask, "top right"), +1)
    for s in ("far", "near"):
        up, low = p["arm_%s_up" % s], p["arm_%s_low" % s]
        up.put(b.arm_up(s, 1.1, cap=0.6), glass)
        f = b.arm_low(s, 1.1, flare=2.4)
        low.put(f, glass)
        step(low, f.mask & (f.t > 0.9), -1)
        el, wr = J["elbow_" + s], J["wrist_" + s]
        crack(low, [at(el, wr, 0.2, -1.0), at(el, wr, 0.5, 0.6), at(el, wr, 0.8, -0.6)], light, None, hot=False, tone=LIGHT)
        sh = J["shoulder_" + s]
        crack(up, [at(sh, el, 0.3, 1.0), at(sh, el, 0.6, -0.4)], light, None, hot=False, tone=LIGHT)
    hem = -1.0
    robe = w.skirt(glass, to=hem, flare=3.0, top=below_belt(w) - 2, grow=1.2, back=hem_back(w, hem, 3.0, 1.2))
    w.folds(robe, sk, every=4, depth=-0.18, start=0.1)
    x0, y0, x1, y1 = robe.box()
    step(sk, robe.mask & (IY == y1 - 1), -1)
    # The light inside: a soft glow in the chest, drifting down through the robe like smoke.
    cl = b.chest_line()
    cx = cl(sy + 6.0) - 1.5
    torso.put(ball((cx, sy + 6.5), 5.0, 5.6).mask & torso.mask, glass, light=0.86)
    torso.put(ball((cx, sy + 6.5), 3.2, 3.8).mask & torso.mask, light, tone=BASE)
    torso.put(ball((cx + 0.5, sy + 6.0), 1.7, 2.0).mask & torso.mask, light, tone=SHINE)
    hx = cl(J["hips"][1]) - 2.0
    smoke = [(hx, y0 + 3), (hx - 2, y0 + 9), (hx + 1, y0 + 16), (hx - 1, y0 + 24)]
    sk.put(canvas.line(smoke, 2).mask & robe.mask, glass, light=0.9)
    # The fractures: branching, on the breast and down the robe.
    crack(torso, [(cx + 4, sy - 1), (cx + 5, sy + 3), (cx + 7, sy + 6)], light, None, hot=False, tone=LIGHT)
    crack(torso, [(cx - 5, sy + 9), (cx - 3, sy + 12), (cx - 5, sy + 15)], light, None, hot=False, tone=LIGHT)
    for pts in ([(x0 + 4, y0 + 8), (x0 + 6, y0 + 15), (x0 + 4, y0 + 22), (x0 + 5, y0 + 30)], [(x0 + 6, y0 + 15), (x0 + 9, y0 + 19)],
                [(x1 - 5, y0 + 5), (x1 - 7, y0 + 12), (x1 - 5, y0 + 20)], [(x1 - 7, y0 + 12), (x1 - 10, y0 + 15)], [(x1 - 9, y1 - 14), (x1 - 7, y1 - 6)]):
        crack(sk, pts, light, glass, hot=False, tone=LIGHT)
    w.belt(glass, None, height=1)
    claws(w, glass, length=3.0, tone=LIGHT)


@part("face-vorlaith", slot="face", pack="face-foe")
def face_vorlaith(p, head):
    """Vorlaith's head: clear glass cracked with fine branching fractures, a cold white light inside, smooth calm faintly amused features, two points of white light for eyes."""
    p.colour("glass", GLASS)
    p.colour("light", "#f4fbff", "glow")
    L, f = skull(p, head, "glass")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    # The light inside the skull.
    L.put(ball((-1.0, -9.5), 4.0, 3.2).mask & head.mask(), "glass", light=0.9)
    # The eyes: a point of light each, under a calm lid.
    for x in (nx, nx + 1, nx + 2, fx, fx + 1):
        L.dot(x, e, "glass", DEEP, keep=False)
    L.dot(nx + 1, e + 1, "light", SHINE)
    L.dot(nx + 2, e + 1, "light", LIGHT, keep=False)
    L.dot(fx, e + 1, "light", SHINE)
    # A straight nose, and the mouth: a line turned up at the far corner.
    px, py = m["nose"]
    L.dot(px, py, "glass", LIGHT, keep=False)
    L.dot(px, py + 1, "glass", SHADOW, keep=False)
    L.dot(px - 1, py + 1, "glass", SHADOW, keep=False)
    my, x0, x1 = m["mouth"]
    for x in range(x0, x1 + 1):
        L.dot(x, my, "glass", DEEP, keep=False)
    L.dot(x1 + 1, my - 1, "glass", DEEP, keep=False)
    # The fractures.
    crack(L, [(-5, -13), (-3, -10), (-5, -7), (-4, -4)], "light", "glass", hot=False, tone=LIGHT)
    crack(L, [(-3, -10), (-1, -9)], "light", "glass", hot=False, tone=LIGHT)
    crack(L, [(-2, -3), (0, -1)], "light", "glass", hot=False, tone=LIGHT)


@part("face-unmade", slot="face", pack="face-foe")
def face_unmade(p, head):
    """One of the Unmade: where the face should be, a smooth featureless oval of dark glossy glass with a faint white light on it; the rest of the head faded and greyed, as if not quite here."""
    p.colour("faded", FADED, "skin")
    p.colour("void", "#3a3266", "metal")
    L, f = skull(p, head, "faded")
    oval = ball((2.0, -6.0), 4.3, 5.6)
    oval.mask = oval.mask & grow(head.mask(), 1) & (PX < 6.5)
    L.put(oval, "void", by=-0.1)
    m = oval.mask
    L.set(m & edge(m, "left"), DEEP)
    L.set(m & edge(m, "bottom"), DEEP)
    # The light on the glass: one long glint and its echo.
    L.stroke([(1, -9), (3, -9)], "void", SHINE, over=True)
    L.stroke([(0, -8), (0, -6)], "void", SHINE, over=True)
    L.stroke([(3, -3), (4, -4)], "void", LIGHT, over=True)
