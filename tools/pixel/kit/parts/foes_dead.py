"""
The other dead (batch F): the blood-wight, the drowned and the sun-scorched, each a whole body and
the face that goes on it. Each has its own dead skin and its own light: a red heart under the
wight's ribs, milk-white eyes over sea-green for the drowned, hot gold in the cracks of the burned.
"""

from .. import canvas
from ..body import SIDE_FOOT
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_player import IX, IY, below_belt, knee_y, step
from .foes import HOLLOW, at, chest_cracks, claws, crack, husk, limb_cracks, rag, skull, snapshot, tatter

np = canvas.np

PAPER = "#aca8b6"      # the wight's papery skin
SODDEN = "#8eaa90"     # the drowned's
CHAR = "#5a433e"       # the burned's


# --- the blood-wight ------------------------------------------------------------------------------

@part("armor-blood-wight", slot="armor", pack="armor-foe")
def blood_wight(p, fig):
    """A blood-wight: all bone under taut ash-grey papery skin, a deep red glow beating under the ribs, the rotted strips of a dark noble's coat (Base) and its lining (Trim), long fingers ending in claws."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.colour("paper", PAPER, "skin")
    p.colour("hollow", HOLLOW)
    p.dye("base", "#55284a")
    p.dye("trim", "#8c2a3a")
    husk(w, "paper")
    torso, sk = p["torso"], p["skirt"]
    # The heart's glow, then the ribs across it: the light shows between them.
    cl = b.chest_line()
    cx = cl(sy + 6.0) - 2.0
    torso.put(ball((cx, sy + 6.5), 4.6, 4.0).mask & torso.mask, "gem-red", tone=SHADOW)
    torso.put(ball((cx, sy + 6.5), 3.2, 2.8).mask & torso.mask, "gem-red", tone=BASE)
    torso.put(ball((cx + 0.5, sy + 6.5), 1.6, 1.4).mask & torso.mask, "gem-red", tone=LIGHT)
    left, right = b.torso_edges(sy + 6.0)
    for i, y in enumerate(range(int(sy) + 3, int(sy) + 12, 2)):
        row = torso.mask & (IY == y) & (PX > left + 1.5) & (PX < right - 1.0)
        torso.put(row, "paper", light=0.66 if i < 3 else 0.5)
    # The breastbone, and the belly fallen in under the ribs.
    torso.put(torso.mask & (IX == int(cl(sy + 5.0))) & (PY > sy + 1.0) & (PY < sy + 11.0), "paper", light=0.74)
    torso.shade(b.torso().where((PY > sy + 12.0) & (PY < J["hips"][1] - 2.0)), -0.2)
    # Collarbones.
    torso.stroke([(int(left) + 3, int(sy) + 1), (int(cl(sy)) - 1, int(sy) + 2)], "paper", DEEP, over=True)
    # The coat: only its shoulders, the sides of its body and its tails are left, in strips.
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 1.0, cap=0.9).along(-1, 0.95)
        rag(up, f, "base", f.along(0.45, 1.5), cuts=(4, 1, 6, 2), wide=2, slit=0)
        step(up, up.of("base") & edge(up.of("base"), "bottom"), -1)
        # The bones of the forearm: a dark line between the two.
        el, wr = J["elbow_" + s], J["wrist_" + s]
        p["arm_%s_low" % s].stroke([at(el, wr, 0.25), at(el, wr, 0.85)], "paper", DEEP, over=True)
        hp, kn, an = J["hip_" + s], J["knee_" + s], J["ankle_" + s]
        p["leg_%s_low" % s].stroke([at(kn, an, 0.3, 0.6), at(kn, an, 0.85, 0.4)], "paper", DEEP, over=True)
        p["leg_%s_up" % s].stroke([at(hp, kn, 0.45, -1.2), at(hp, kn, 0.9, -0.8)], "paper", DEEP, over=True)
    coat = b.torso(1.2).where((PY > sy - 2.6) & (PY <= J["hips"][1] + 0.5))
    lcx = np.interp(PY[:, 0], np.arange(sy - 4, J["hips"][1] + 4, 1.0), [cl(y) for y in np.arange(sy - 4, J["hips"][1] + 4, 1.0)])[:, None]
    open_front = (PX > lcx - 8.2 - (PY - sy) * 0.05) & (PX < lcx + 3.6)
    sides = coat.without(open_front)
    torso.put(sides, "base")
    lapel = sides.mask & (shift(~sides.mask, 1, 0) | shift(~sides.mask, -1, 0)) & coat.mask
    torso.put(lapel, "trim", light=0.5)
    under = snapshot(sk)
    tails = w.skirt("base", to=knee_y(w, 1.5), flare=1.6, top=J["hips"][1] - 2.5, grow=1.3, back=1.5, under=False)
    hcx = cl(J["hips"][1])
    gap = tails.mask & (PX > hcx - 6.0) & (PX < hcx + 2.5) & (PY > J["hips"][1] + 4.0)
    for now, was in zip((sk.mat, sk.light, sk.tone, sk.keep), under):
        now[gap] = was[gap]
    tatter(sk, tails, cuts=(10, 3, 14, 6, 2, 12, 5, 9), wide=3, slit=6, under=under)
    w.folds(tails, sk, every=3, depth=-0.16, start=0.15)
    step(sk, sk.of("base") & edge(sk.of("base"), "right"), +1)
    band = b.torso(1.3).where((PY > J["hips"][1] - 3.0) & (PY <= J["hips"][1] - 1.0))
    torso.put(band, "trim", by=-0.1)
    claws(w, "hollow", length=3.2)


@part("face-blood-wight", slot="face", pack="face-foe")
def face_blood_wight(p, head):
    """A blood-wight's head: a skull under taut papery ash-grey skin, sunken red eyes, long fangs, a few strands of thin grey hair."""
    p.colour("paper", PAPER, "skin")
    p.colour("hollow", HOLLOW)
    p.colour("strand", "#d2cfda", "hair")
    L, f = skull(p, head, "paper")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    # Thin hair: a few long strands from the crown down the back.
    L.stroke([(-4, -14), (-8, -10), (-9, -2)], "strand", BASE)
    L.stroke([(-6, -13), (-9, -8), (-10, -3)], "strand", SHADOW)
    L.stroke([(-2, -14), (-5, -13)], "strand", LIGHT)
    # Sunken sockets, a red ember deep in each; the brow and cheekbone standing out.
    for x in range(nx - 1, nx + 3):
        L.dot(x, e, "hollow", DEEP, keep=False)
        L.dot(x, e + 1, "hollow", SHADOW, keep=False)
    for x in (fx, fx + 1):
        L.dot(x, e, "hollow", DEEP, keep=False)
        L.dot(x, e + 1, "hollow", SHADOW, keep=False)
    L.dot(nx + 1, e + 1, "gem-red", SHINE)
    L.dot(nx, e + 1, "gem-red", BASE, keep=False)
    L.dot(fx, e + 1, "gem-red", SHINE)
    for x in range(nx - 1, fx + 2):
        L.dot(x, e - 1, "paper", LIGHT, keep=False)
    for x, y in ((nx - 1, e + 3), (nx, e + 3), (nx, e + 4), (nx + 1, e + 5), (nx - 2, e + 1)):
        L.dot(x, y, "paper", DEEP, keep=False)
    px, py = m["nose"]
    L.dot(px - 1, py, "hollow", SHADOW, keep=False)
    # The mouth: a dark line, and two long fangs down over it.
    my, x0, x1 = m["mouth"]
    for x in range(x0 - 1, x1 + 2):
        L.dot(x, my, "hollow", SHADOW, keep=False)
    for x in (x0, x1):
        L.dot(x, my, "tooth", BASE, keep=False)
        L.dot(x, my + 1, "tooth", BASE, keep=False)
    L.dot(x1, my + 2, "tooth", SHADOW, keep=False)


# --- the drowned ----------------------------------------------------------------------------------

@part("armor-drowned", slot="armor", pack="armor-foe")
def drowned(p, fig):
    """A drowned corpse: bloated grey-green skin, barnacles on one shoulder, the soaked torn rags of a fisherman's jersey (Base) and canvas trousers (Trim) tangled in net, one boot and one bare foot, water running off it."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.colour("sodden", SODDEN, "skin")
    p.dye("base", "#3d5d6e")
    p.dye("trim", "#7d7862")
    p.colour("net", "#b9a77a")
    p.colour("boot", "#54403e", "leather")
    husk(w, "sodden", grow=0.5)
    torso, sk = p["torso"], p["skirt"]
    # The belly, swollen: a paler round on the trunk.
    cl = b.chest_line()
    torso.shade(ball((cl(b.waist_y) - 1.5, b.waist_y + 1.0), 5.5, 4.5).mask, +0.1)
    # Trousers: one leg torn off at the knee, the other at the shin.
    seat = b.torso(0.9).where(PY > J["hips"][1] - 1.5)
    torso.put(seat, "trim")
    for s, to in (("far", 0.74), ("near", 1.0)):
        up, low = p["leg_%s_up" % s], p["leg_%s_low" % s]
        f = b.thigh(s, 1.0)
        if to < 1.0:
            g = f.along(-1, to)
            rag(up, g, "trim", g.along(to - 0.3, 2.0), cuts=(3, 0, 4, 1), wide=2, slit=0)
        else:
            up.put(f, "trim")
            g = b.shin(s, 0.9).along(-1, 0.55)
            rag(low, g, "trim", g.along(0.2, 1.5), cuts=(4, 1, 6, 2), wide=2, slit=0)
    # One sea boot, on the far foot.
    low = p["leg_far_low"]
    boot = b.shin("far", 1.1, flare=0.2).along(0.45, 1.6)
    low.put(boot, "boot")
    low.set(boot.mask & (boot.t <= 0.55), SHADOW)
    foot = b.foot("far", 0.8, 0.6)
    p["foot_far"].put(foot, "boot")
    p["foot_far"].trim(foot.where(PY > foot.box()[3] - 1.1), "boot", tone=DEEP)
    # The jersey: heavy with water, torn at the hem and one sleeve gone.
    body = b.torso(1.3).where((PY > sy - 2.2) & (PY <= J["hips"][1] + 2.5))
    body = body.without((PY < sy - 1.2) & (np.abs(PX - J["neck"][0]) < 3.4))
    rag(torso, body, "base", body.where(PY > J["hips"][1] - 4.0), cuts=(4, 1, 6, 2, 5, 0), wide=3, slit=0)
    step(torso, torso.of("base") & (IY % 3 == 0), -1)
    step(torso, torso.of("base") & edge(torso.of("base"), "bottom"), -1)
    for s, to in (("far", 0.9), ("near", 0.45)):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 1.2, cap=0.4).along(-1, to)
        rag(up, f, "base", f.along(to - 0.3, to + 0.5), cuts=(3, 0, 4, 1), wide=2, slit=0)
        step(up, up.of("base") & edge(up.of("base"), "bottom"), -1)
    # The net: caught over the far shoulder and across the body, its meshes open.
    l0, r0 = b.torso_edges(sy + 0.5, 1.3)
    l1, r1 = b.torso_edges(J["hips"][1] - 1.0, 1.3)
    a, c = (r0 - 3.0, sy - 2.0), (l1 + 2.0, J["hips"][1] + 1.0)
    dxn, dyn = c[0] - a[0], c[1] - a[1]
    along = ((PX - a[0]) * dxn + (PY - a[1]) * dyn) / (dxn * dxn + dyn * dyn)
    off = ((PX - a[0]) * dyn - (PY - a[1]) * dxn) / np.hypot(dxn, dyn)
    swathe = torso.mask & (np.abs(off) < 4.2) & (along > -0.1) & (along < 1.1)
    mesh = swathe & (((IX + IY) % 4 == 0) | ((IX - IY) % 4 == 0))
    torso.put(mesh, "net", tone=BASE)
    torso.put(mesh & (np.abs(off) > 3.2), "net", tone=SHADOW)
    hang = box(int(c[0]) - 2, int(c[1]), int(c[0]) + 3, int(c[1]) + 7).mask
    sk.put(hang & (((IX + IY) % 4 == 0) | ((IX - IY) % 4 == 0)), "net", tone=BASE)
    # Barnacles crusted on the near shoulder.
    sh = J["shoulder_near"]
    up = p["arm_near_up"]
    for dx, dy in ((-2, -2), (0, -3), (-3, 0), (-1, 0), (1, -1)):
        x, y = int(sh[0]) + dx, int(sh[1]) + dy
        if up.mat[canvas.OY + y, canvas.OX + x]:
            up.dot(x, y, "bone", LIGHT if (dx + dy) % 2 else BASE, keep=False)
    up.dot(int(sh[0]) - 1, int(sh[1]) - 1, "bone", DEEP, keep=False)
    # Water running off: drops under the hands and the jersey's rags.
    for s in ("far", "near"):
        c0 = b.fist_centre(s)
        r = b.r["fist"] + 0.5
        p["hand_%s" % s].dot(int(c0[0]), int(c0[1] + r + 1), "sky", SHINE)
        p["hand_%s" % s].dot(int(c0[0]), int(c0[1] + r + 2), "sky", LIGHT)
    # The fingers, wrinkled: pale tips.
    for s in ("far", "near"):
        hand = p["hand_%s" % s]
        fist = b.fist(s, 0.5)
        hand.shade(fist.where(PY > b.fist_centre(s)[1] + 1.2), +0.3)


@part("face-drowned", slot="face", pack="face-foe")
def face_drowned(p, head):
    """A drowned face: puffy, slack and grey-green, milk-white eyes, the mouth hanging open, barnacles on the jaw."""
    p.colour("sodden", SODDEN, "skin")
    p.colour("hollow", HOLLOW)
    L, f = skull(p, head, "sodden")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    # Wet strands of weed plastered over the skull.
    L.stroke([(-2, -14), (-6, -11), (-7, -6)], "sodden", DEEP, over=True)
    L.stroke([(1, -14), (2, -11)], "sodden", DEEP, over=True)
    # Milky eyes, no iris, heavy lids over them and bags under.
    for x in (nx, nx + 1, nx + 2, fx, fx + 1):
        L.dot(x, e, "sodden", DEEP, keep=False)
    for x in (nx, nx + 1, nx + 2):
        L.dot(x, e + 1, "eye-white", LIGHT if x != nx else BASE)
    for x in (fx, fx + 1):
        L.dot(x, e + 1, "eye-white", LIGHT if x == fx else BASE)
    for x in (nx, nx + 1, nx + 2, fx, fx + 1):
        L.dot(x, e + 2, "sodden", SHADOW, keep=False)
    # The swollen cheek, lit; the nose's shadow.
    for x, y in ((nx - 1, e + 3), (nx, e + 3), (nx - 1, e + 4)):
        L.dot(x, y, "sodden", LIGHT, keep=False)
    px, py = m["nose"]
    L.dot(px, py + 1, "sodden", SHADOW, keep=False)
    L.dot(px - 1, py + 1, "sodden", SHADOW, keep=False)
    # The mouth, hanging open.
    my, x0, x1 = m["mouth"]
    for x in range(x0, x1 + 1):
        L.dot(x, my, "hollow", DEEP, keep=False)
        L.dot(x, my + 1, "hollow", SHADOW, keep=False)
    L.dot(x0, my, "tooth", SHADOW, keep=False)
    # Barnacles on the jaw.
    for x, y, tone in ((-3, -2, LIGHT), (-2, -1, BASE), (-4, -3, BASE), (-1, 0, LIGHT)):
        L.dot(x, y, "bone", tone, keep=False)


# --- the sun-scorched -----------------------------------------------------------------------------

@part("armor-sun-scorched", slot="armor", pack="armor-foe")
def sun_scorched(p, fig):
    """One of the burned dead: charred skin cracked like dried mud, hot gold in the cracks, what's left of a priest's white (Base) and gold (Trim) robes burned onto the body, the hems charred away, a melted gold sun fused to the chest."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    sy = b.shoulder_y
    p.colour("char", CHAR, "skin")
    p.dye("base", "#d8ccb2")
    p.dye("trim", "gold")
    p.colour("hollow", HOLLOW)
    husk(w, "char")
    torso, sk = p["torso"], p["skirt"]
    glow = "flame"
    # The robe's remains: over the far shoulder and down the body, and a strip of skirt, all burnt at the edges.
    body = b.torso(0.8).where((PY > sy - 2.4) & (PY <= J["hips"][1] + 0.5))
    cl = b.chest_line()
    lcx = np.interp(PY[:, 0], np.arange(sy - 4, J["hips"][1] + 4, 1.0), [cl(y) for y in np.arange(sy - 4, J["hips"][1] + 4, 1.0)])[:, None]
    gone = (PX < lcx - 3.0 - (PY - sy) * 0.35) | ((PY < sy - 1.2) & (np.abs(PX - J["neck"][0]) < 3.2))
    left_on = body.without(gone)
    torso.put(left_on, "base")
    burnt = left_on.mask & (shift(~left_on.mask, 1, 0) | shift(~left_on.mask, 0, -1)) & torso.mask
    torso.put(burnt, "char", light=0.3)
    torso.put(left_on.mask & shift(burnt, -1, 0) & ~burnt, "trim", light=0.55)
    up = p["arm_far_up"]
    f = b.arm_up("far", 0.8, cap=0.3).along(-1, 0.7)
    rag(up, f, "base", f.along(0.35, 1.5), cuts=(3, 0, 5, 1), wide=2, slit=0)
    up.put(up.of("base") & edge(up.of("base"), "bottom"), "char", light=0.3)
    under = snapshot(sk)
    skirt = w.skirt("base", to=knee_y(w, 0.95), flare=1.2, top=below_belt(w) - 2, grow=1.0, under=False)
    tatter(sk, skirt, cuts=(12, 4, 16, 7, 2, 14, 6, 10), wide=3, slit=4, under=under)
    w.folds(skirt, sk, every=4, depth=-0.14, start=0.2)
    left_skirt = sk.of("base")
    sk.put(left_skirt & edge(left_skirt, "bottom"), "char", light=0.3)
    sk.put(left_skirt & shift(left_skirt & edge(left_skirt, "bottom"), 0, -1) & ~edge(left_skirt, "bottom"), "trim", light=0.5)
    belt = b.torso(1.0).where((PY > J["hips"][1] - 2.5) & (PY <= J["hips"][1] - 0.5))
    torso.put(belt, "trim", by=-0.12)
    # The cracks, everywhere the skin shows.
    limb_cracks(w, glow, "char")
    chest_cracks(w, glow, "char")
    for s in ("far", "near"):
        kn, an = J["knee_" + s], J["ankle_" + s]
        crack(p["leg_%s_low" % s], [at(kn, an, 0.72, -0.8), at(kn, an, 0.9, 0.6)], glow, "char", hot=False)
        el, wr = J["elbow_" + s], J["wrist_" + s]
        crack(p["arm_%s_low" % s], [at(el, wr, 0.8, 0.8), at(el, wr, 0.98, -0.4)], glow, "char", hot=False)
        c0 = b.fist_centre(s)
        crack(p["hand_%s" % s], [(c0[0] - 1, c0[1] - 1), (c0[0] + 1, c0[1] + 1)], glow, "char", hot=False)
    # The sun pendant, melted and run down the chest.
    sx, sy0 = int(cl(sy + 5.0)), int(sy) + 4
    torso.put(ball((sx + 0.5, sy0 + 0.5), 2.2), "trim", light=0.7)
    torso.stroke([(sx, sy0 + 2), (sx - 1, sy0 + 5)], "trim", BASE)
    torso.dot(sx, sy0, "trim", SHINE)
    torso.stroke([(sx - 2, int(sy) - 2), (sx, sy0 - 2)], "trim", SHADOW, over=True)
    claws(w, "hollow", length=1.6)


@part("face-sun-scorched", slot="face", pack="face-foe")
def face_sun_scorched(p, head):
    """A sun-scorched face: charred and cracked like dried mud, hot gold in the cracks, the features half gone, two pale blazing eyes, the mouth open on the fire inside."""
    p.colour("char", CHAR, "skin")
    p.colour("hollow", HOLLOW)
    L, f = skull(p, head, "char")
    m = head.m
    e, nx, fx = m["eye"], m["near"], m["far"]
    glow = "flame"
    crack(L, [(-5, -13), (-3, -11), (-4, -9), (-2, -8)], glow, "char")
    crack(L, [(1, -14), (2, -12), (1, -10)], glow, "char", hot=False)
    crack(L, [(-6, -6), (-4, -4), (-4, -2)], glow, "char", hot=False)
    crack(L, [(-1, -4), (0, -3)], glow, "char", hot=False)
    # The eyes: blazing, a dark rim round each.
    for x in range(nx - 1, nx + 3):
        L.dot(x, e - 1, "char", DEEP, keep=False)
    for x in (fx, fx + 1):
        L.dot(x, e - 1, "char", DEEP, keep=False)
    for x in (nx, nx + 1):
        L.dot(x, e, glow, SHINE)
        L.dot(x, e + 1, glow, LIGHT)
    L.dot(nx + 2, e + 1, glow, BASE, keep=False)
    L.dot(fx, e, glow, SHINE)
    L.dot(fx, e + 1, glow, LIGHT)
    L.dot(fx + 1, e + 1, glow, BASE, keep=False)
    # The mouth, open.
    my, x0, x1 = m["mouth"]
    for x in range(x0, x1 + 1):
        L.dot(x, my, glow, BASE if x != x0 + 1 else LIGHT, keep=False)
        L.dot(x, my + 1, "char", DEEP, keep=False)
        L.dot(x, my - 1, "char", DEEP, keep=False)
