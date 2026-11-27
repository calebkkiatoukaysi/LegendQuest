"""
The clothes of the trades and the travellers: people with a calling of their own who aren't the
townsfolk in the street (a ship's captain, a busker) and those passing through (the refugees'
children). Base and Trim are each outfit's two biggest colours.
"""

from .. import canvas
from ..body import SIDE_FOOT
from ..canvas import PX, PY, ball, box, edge, limb, poly
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import cuffs, hip_x, laces, mantle, pouch
from .armor_player import IX, IY, ankle_y, below_belt, hem_back, knee_y, ragged, step, tassets, vest
from .armor_town import apron, braces, long_skirt, neckerchief, open_coat, patch, satchel, shawl, shirt

np = canvas.np


# --- the pieces these are cut from ----------------------------------------------------------------

def flat_collar(w, material, wide=4.0, drop=3.2):
    """A flat turned-down collar: a band round the neck and a point lying on the chest each side of the front."""
    b = w.b
    sy = b.shoulder_y
    torso = w.p["torso"]
    w.collar(material, height=0.8, grow=0.8)
    cx = b.chest_line()(sy)
    for side in (-1, 1):
        f = poly([(cx + side * 0.1, sy - 3.0), (cx + side * wide, sy - 3.0), (cx + side * (wide - 0.6), sy - 3.0 + drop * 0.6), (cx + side * 0.9, sy - 3.0 + drop)], light=0.74)
        f = f.where(torso.mask)
        torso.put(f, material)
        step(torso, f.mask & edge(f.mask, "bottom"), -1)


def cord_end(w, material, n=4, dx=0):
    """The loose end of a cord or rope belt, hanging at the front."""
    hips = w.J["hips"][1]
    cx = int(np.floor(w.b.chest_line()(hips))) + dx
    y = int(below_belt(w)) - 1
    w.p["skirt"].stroke([(cx, y), (cx, y + n)], material, BASE)
    w.p["skirt"].dot(cx, y + n, material, SHADOW, keep=False)


def key_ring(L, x, y, material="iron"):
    """A ring of keys hanging at a place: the ring, and two keys of different lengths under it."""
    L.dots([(x + 1, y), (x, y + 1), (x + 2, y + 1), (x + 1, y + 2)], material, BASE)
    L.stroke([(x, y + 3), (x, y + 6)], material, LIGHT)
    L.stroke([(x + 2, y + 3), (x + 2, y + 5)], material, BASE)


def coil(L, x, y, material):
    """A coil hung at the belt (a rope, a whip): a ring five pixels across, lit from above."""
    ring = [(1, 0), (2, 0), (3, 0), (0, 1), (4, 1), (0, 2), (4, 2), (0, 3), (4, 3), (1, 4), (2, 4), (3, 4)]
    for dx, dy in ring:
        L.dot(x + dx, y + dy, material, LIGHT if dy == 0 else SHADOW if dy == 4 or (dx == 0 and dy == 3) else BASE, keep=False)
    L.dot(x + 2, y + 2, material, DEEP, keep=False)
    L.dot(x + 1, y + 2, material, DEEP, keep=False)
    L.dot(x + 3, y + 2, material, DEEP, keep=False)
    L.dot(x + 2, y + 1, material, SHADOW, keep=False)
    L.dot(x + 2, y + 3, material, SHADOW, keep=False)


def sandals(w, strap="leather", wrap=None):
    """Sandals: a sole and a strap over the foot and round the ankle; `wrap` is cloth bound round the foot under them."""
    b = w.b
    feet = [(w.p["foot_%s" % s], b.foot(s, 0.3, 0.2)) for s in ("far", "near")]
    feet.append((w.p[SIDE_FOOT], b.foot_side(w.J["ankle_near"], 1.0, 0.3, 0.2)))
    for L, f in feet:
        x0, y0, x1, y1 = f.box()
        if wrap:
            L.put(f, wrap)
        L.put(f.where(PY > y1 - 1.1), "leather-dark", tone=DEEP)
        L.put(f.where((IY >= y1 - 3) & (IY < y1 - 2)), strap)
    for s in ("far", "near"):
        low = w.p["leg_%s_low" % s]
        if wrap:
            g = b.shin(s, 0.5).along(0.72, 1.6)
            low.put(g, wrap)
            low.shade(g.mask & (IY % 2 == 0), -0.14)
        low.put(b.shin(s, 0.6).along(0.9, 1.02), strap)


def scarf(w, material, stripe=None, end=7, grow=1.2):
    """A scarf wound once round the neck with an end hanging down the near side of the chest; `stripe` hoops it in a second colour."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    torso = w.p["torso"]
    wound = w.collar(material, height=2.0, grow=grow, by=0.04)
    nk = J["neck"]
    x = int(nk[0]) - 3
    tail = box(x, int(sy - 2), x + 3, int(sy - 2) + end, light=0.62)
    torso.put(tail, material)
    step(torso, tail.mask & edge(tail.mask, "bottom left"), -1)
    if stripe:
        torso.trim((tail.mask | wound.mask) & torso.of(material) & (IY % 3 == 0), stripe)
    return tail


def pendant(w, cord, material, drop=5.0, tone=BASE, size=1):
    """Something small on a cord round the neck: the cord down each side of the throat to a point on the chest, and the thing at it."""
    b = w.b
    sy = b.shoulder_y
    nk = w.J["neck"]
    torso = w.p["torso"]
    y = int(sy - 3 + drop)
    cx = int(np.floor(b.chest_line()(y)))
    torso.stroke([(int(nk[0]) - 2, int(sy - 3)), (cx, y - 1)], cord, SHADOW, over=True)
    torso.stroke([(int(nk[0]) + 3, int(sy - 3)), (cx + 1, y - 1)], cord, SHADOW, over=True)
    for dx in range(size + 1):
        for dy in range(size + 1):
            torso.dot(cx + dx, y + dy, material, tone if dy == 0 else max(tone - 1, DEEP))
    return cx, y


def hood_roll(w, material, by=-0.04):
    """A hood lying down on the back of the shoulders: a soft roll behind the neck, on the trunk's piece so the head covers its inside."""
    b = w.b
    sy = b.shoulder_y
    nk = w.J["neck"]
    torso = w.p["torso"]
    f = ball((nk[0] - 3.4, sy - 2.2), 4.8, 3.0)
    torso.put(f, material, by=by)
    torso.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    return f


def gown(w, material, to, flare=2.8, top=None, grow=1.1, hem=None, every=4, depth=-0.2):
    """A long robe's skirt from the waist to a height, hanging in soft folds and wide enough at the back to cover the near leg."""
    top = below_belt(w) - 2 if top is None else top
    f = w.skirt(material, to=to, flare=flare, top=top, grow=grow, back=hem_back(w, to, flare, grow), hem=hem)
    w.folds(f, "skirt", every=every, depth=depth, start=0.2)
    return f


def girdle(w, material, buckle=None, height=1, grow=1.2):
    """A belt or a cord over a gown: on the skirt's piece, which covers the trunk's at the waist."""
    return w.belt(material, buckle, height=height, y=w.J["hips"][1] - 1.5, layer=w.p["skirt"], grow=grow)


def bright_cuffs(w, material, t0=0.8, grow=1.0, by=0.22):
    """Turned-back cuffs in a pale cloth, lit so they stay pale on the shaded side of the arm."""
    for s in ("far", "near"):
        low = w.p["arm_%s_low" % s]
        g = w.b.arm_low(s, grow).along(t0, 1.5)
        low.put(g, material, by=by)
        step(low, g.mask & (g.t <= t0 + 0.08), -1)


def rolled(w, material, grow=1.0, at=0.78):
    """The fat roll of a sleeve pushed up above the elbow."""
    for s in ("far", "near"):
        up = w.p["arm_%s_up" % s]
        f = w.b.arm_up(s, grow + 0.6).along(at, 1.0)
        up.put(f, material, by=0.06)
        step(up, f.mask & edge(f.mask, "bottom"), -1)


def pockets(w, layer, form, tall=4, wide=4, drop=3):
    """A deep patch pocket on each tail of a coat: its mouth a dark line, the bag a tone off the cloth."""
    L = w.p[layer]
    hips = w.J["hips"][1]
    cx = w.b.chest_line()(hips)
    l, r = w.b.torso_edges(hips + 1.5, 1.3)
    y = int(hips) + drop
    for x in (int(l) + 1, int(min(r - wide, cx + 3))):
        m = box(x, y, x + wide, y + tall).mask & form.mask
        step(L, m & edge(m, "left right bottom"), -1)
        step(L, m & edge(m, "top"), -2)


@part("armor-odelle", slot="armor", pack="armor-trades")
def odelle(p, fig):
    """Captain Odelle: a long charcoal sea-coat worn open (Base) over a crimson waistcoat (Trim) and a white shirt, charcoal breeches, tall black sea boots, a pistol in a wide belt."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#454552")
    p.dye("trim", "crimson")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("charcoal")
    w.boots("leather-black", top=0.08, grow=0.9, cuff="leather-black", toe=0.6)
    # Salt on the boots: a paler line just above the sole.
    for s in ("far", "near"):
        foot = p["foot_%s" % s]
        step(foot, foot.mask & edge(foot.mask, "top"), 1)
    w.top("white", neck="v", grow=0.5)
    open_coat(w, "base", to=knee_y(w, 1.0) + 1.0, shows="trim", grow=1.3, tails_flare=1.8)
    # The waistcoat showing wide in the open coat, its brass buttons down the front.
    w.opening("trim", width=3.7, top=sy + 2.5, to=hips - 1.0)
    w.opening("white", width=1.7, top=sy - 2.5, to=sy + 2.5)
    w.buttons("brass", top=sy + 4.0, to=hips - 2.5, every=3, dx=0.0)
    cuffs(w, "white", t0=0.84)
    w.belt("leather", "brass", height=2)
    # The flintlock thrust through the belt at the near hip: a dark barrel, a curved wooden butt.
    sk = p["skirt"]
    x = int(round(hip_x(w, "near", hips))) + 2
    y = int(round(hips)) - 2
    sk.put(box(x, y + 1, x + 2, y + 6, light=0.5), "dark-iron")
    sk.put(box(x, y - 2, x + 2, y + 1, light=0.6), "wood-dark")
    sk.dot(x - 1, y - 2, "wood-dark", SHADOW, keep=False)
    sk.dot(x + 1, y + 1, "brass", BASE)


@part("armor-refugee-child", slot="armor", pack="armor-trades")
def refugee_child(p, fig):
    """A refugee child: an oversized oatmeal smock (Base) belted with rope, a small charcoal shawl (Trim), brown stockings, one sagging, and boots far too big."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "oatmeal")
    p.dye("trim", "charcoal")
    p.colour("stocking", "#6a4a34")
    hips = J["hips"][1]
    w.legs("stocking", grow=0.5)
    # One stocking sagging: wrinkles gathered above the near ankle.
    low = p["leg_near_low"]
    sag = b.shin("near", 1.0).along(0.55, 0.8)
    low.put(sag, "stocking", by=0.05)
    step(low, sag.mask & edge(sag.mask, "bottom"), -1)
    w.boots("leather", top=0.74, grow=1.5, toe=1.6, cuff="leather-dark")
    w.top("base", neck="round", grow=1.3)
    w.sleeve("base", to=0.92, grow=1.1, flare=0.7)
    smock = w.skirt("base", to=knee_y(w, 0.7), flare=2.4, top=hips - 0.5, grow=1.4)
    w.folds(smock, "skirt", every=4, start=0.3)
    w.belt("rope", None, y=hips - 1.5, height=1, grow=1.4)
    # The rope's loose end, hanging at the front.
    cx = int(np.floor(b.chest_line()(hips)))
    p["skirt"].stroke([(cx, int(hips)), (cx, int(hips) + 3)], "rope", BASE)
    mantle(w, "trim", drop=4.0, grow=1.5, cap=0.7, arm=0.34)


@part("armor-busker", slot="armor", pack="armor-trades")
def busker(p, fig):
    """A busker: a rose waistcoat (Base) over a blush-pink shirt with billowing sleeves (Trim), sand-coloured trousers and soft boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#c2607e")
    p.dye("trim", "#eeb4b0")
    p.colour("sand", "#c8ac7e")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("sand")
    w.boots("leather-tan", top=0.5, grow=0.6, toe=0.3, cuff="leather-tan", sole="leather")
    # Billowing sleeves: full through the forearm, gathered in at the wrist.
    w.top("trim", neck="v", grow=0.6)
    w.sleeve("trim", to=1.0, grow=1.0, puff=0.2, flare=0.9)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        gather = b.arm_low(s, 0.6).along(0.86, 1.5)
        low.put(gather, "trim", by=-0.14)
    vest(w, "base", to=hips - 0.5)
    w.front_line(top=sy + 4.0, to=hips - 1.5, tone=SHADOW)
    w.buttons("brass", top=sy + 5.0, to=hips - 2.5, every=3, dx=1.0)
    # A soft sash for a belt, knotted at the near hip with its end hanging.
    p.colour("sash", "#7a4c8c")
    w.belt("sash", None, height=2)
    x = int(round(hip_x(w, "near", hips))) + 1
    sk = p["skirt"]
    tail = box(x, int(hips), x + 2, int(hips) + 5, light=0.55)
    sk.put(tail, "sash")
    sk.set(tail.mask & edge(tail.mask, "bottom left"), SHADOW)


# --- the abbey, the temple and the road's faithful ------------------------------------------------

@part("armor-anselle", slot="armor", pack="armor-trades")
def anselle(p, fig):
    """Mother Anselle: a plain ankle-length habit of soft grey wool (Base), a white linen collar and cuffs (Trim), a wide leather belt with a heavy ring of keys and a short mace, a carved wooden bee on a cord, sturdy black shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#8a8a9c")
    p.dye("trim", "white")
    hips = J["hips"][1]
    w.legs("base", to=0.5, grow=0.3)
    w.shoes("leather-black")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=1.0, grow=0.9, puff=0.2)
    bright_cuffs(w, "trim", t0=0.76, grow=1.2)
    gown(w, "base", to=ankle_y(w, 0.92), flare=2.6)
    flat_collar(w, "trim", wide=5.2, drop=4.6)
    girdle(w, "leather", "brass", height=2)
    sk = p["skirt"]
    # The keys at the near hip, and the short mace hung at the far one: a wooden haft, a flanged iron head.
    key_ring(sk, hip_x(w, "near") + 5, int(below_belt(w)))
    mx = hip_x(w, "far") - 3
    my = int(below_belt(w))
    sk.stroke([(mx, my), (mx, my + 5)], "wood-dark", BASE)
    head = box(mx - 1, my + 6, mx + 2, my + 9, light=0.62)
    sk.put(head, "iron")
    sk.set(head.mask & edge(head.mask, "bottom"), SHADOW)
    pendant(w, "leather-dark", "wood-pale", drop=6.5, tone=LIGHT)


@part("armor-temple", slot="armor", pack="armor-trades")
def temple(p, fig):
    """A temple sister: a white blouse, an ochre tabard-tunic with a small gold sun on the chest and an ochre shawl over the shoulders (Base), a long sand-coloured skirt (Trim), plain sandals."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#cf8f2e")
    p.dye("trim", "#d6c193")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    sandals(w, "leather")
    shirt(w, "white", rolled=False, neck="round", full=True)
    long_skirt(w, "trim", flare=2.8)
    # The tabard: a sleeveless body, and a straight panel hanging in front to the knee.
    body = w.top("base", neck="round", grow=1.1, to=hips + 0.5)
    panel = apron(w, "base", to=knee_y(w, 1.05), wide=0.78, top=below_belt(w) - 2, by=0.0)
    step(p["skirt"], panel.mask & edge(panel.mask, "right"), -1)
    girdle(w, "rope")
    # The shawl, lying over the shoulders and the tops of the arms, a tone under the tabard so its edge reads.
    yoke = mantle(w, "base", drop=1.6, grow=1.5, cap=0.8, arm=0.5, by=-0.07)
    # The sun: a gold disc with four short rays.
    y = int(sy + 5)
    cx = int(np.floor(b.chest_line()(y))) - 1
    torso.dots([(cx, y - 2), (cx - 2, y), (cx + 2, y), (cx, y + 2)], "flame", LIGHT)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            torso.dot(cx + dx, y + dy, "flame", SHINE if dy <= 0 and dx <= 0 else LIGHT)
    ring = canvas.grow(box(cx - 1, y - 1, cx + 2, y + 2).mask, 1) & ~box(cx - 1, y - 1, cx + 2, y + 2).mask & torso.of("base")
    step(torso, ring, -1)


@part("armor-pilgrim", slot="armor", pack="armor-trades")
def pilgrim(p, fig):
    """A pilgrim: a long dusty plum-brown travelling robe to the ankle (Base), its hood down, belted with rope; a brass sun token on a cord; sandals over wrapped feet and a cloth bag of bread at the hip (Trim)."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7a4a56")
    p.dye("trim", "oatmeal")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("base", to=0.5, grow=0.3)
    sandals(w, "leather", wrap="trim")
    hood_roll(w, "base")
    w.top("base", neck="v", grow=0.9)
    w.sleeve("base", to=1.0, grow=1.0, puff=0.2, flare=1.0)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        mouth = b.arm_low(s, 1.0, flare=1.0).along(0.9, 1.5)
        step(low, mouth.mask, -1)
    robe = gown(w, "base", to=ankle_y(w, 0.9), flare=2.7)
    sk = p["skirt"]
    # Road dust: the hem a tone paler, climbing unevenly.
    x0, y0, x1, y1 = robe.box()
    step(sk, robe.mask & (IY >= y1 - 3) & (IY < y1), +1)
    step(sk, robe.mask & (IY == y1 - 4) & (IX % 4 < 2), +1)
    girdle(w, "rope")
    cord_end(w, "rope", n=5, dx=-2)
    # The bag at the far hip on its strap, a loaf's end showing.
    left, right = b.torso_edges(sy + 0.5, 0.9)
    bx = hip_x(w, "far") - 5
    by = int(hips) + 1
    w.strap("trim", (int(left) + 2, int(sy - 1)), (bx + 4, int(hips)), layer="torso", tone=SHADOW)
    bag = box(bx, by, bx + 6, by + 6, light=0.66)
    sk.put(bag, "trim")
    sk.set(bag.mask & edge(bag.mask, "bottom left"), SHADOW)
    sk.dots([(bx + 2, by - 1), (bx + 3, by - 1), (bx + 4, by - 1)], "leather-tan", BASE, keep=False)
    pendant(w, "leather-dark", "brass", drop=7.0, tone=SHINE)


@part("armor-shift", slot="armor", pack="armor-trades")
def shift(p, fig):
    """A sick woman's linen shift to the shin (Base), a dark wool shawl round the shoulders (Trim), a linen bandage round the far elbow, bare feet."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#c9c6ba")
    p.dye("trim", "#5e5470")
    hips = J["hips"][1]
    w.top("base", neck="wide", grow=0.7)
    w.sleeve("base", to=0.86, grow=0.9, flare=0.5)
    hem = ankle_y(w, 0.5)
    f = w.skirt("base", to=hem, flare=1.7, top=hips - 1.5, grow=1.0, back=hem_back(w, hem, 1.7, 1.0), under=False)
    w.folds(f, "skirt", every=5, depth=-0.16, start=0.15)
    # The bandage: white round the far elbow, over the sleeve.
    p["arm_far_up"].put(b.arm_up("far", 1.1).along(0.74, 1.0), "white", by=0.08)
    band = b.arm_low("far", 1.1).along(-1, 0.2)
    p["arm_far_low"].put(band, "white", by=0.08)
    step(p["arm_far_low"], band.mask & edge(band.mask, "bottom"), -1)
    shawl(w, "trim", to=b.shoulder_y + 9.0)


# --- the scholars ---------------------------------------------------------------------------------

@part("armor-scholar", slot="armor", pack="armor-trades")
def scholar(p, fig):
    """A scholar: plain brown robes to the ankle with the sleeves pushed up (Base), a charcoal yoke and hem (Trim), a cord belt with a pen case, soft shoes, ink on the fingers."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#86603f")
    p.dye("trim", "#56525f")
    p.colour("ink", "#3a4c8c")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("base", to=0.5, grow=0.3)
    w.shoes("leather", sole="leather-dark")
    w.top("linen", neck="round", grow=0.4)
    w.top("base", neck="v", grow=1.0)
    w.sleeve("base", to=0.6, grow=1.0, puff=0.3)
    rolled(w, "base", grow=1.0, at=0.8)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        g = b.arm_low(s, 1.5).along(-1, 0.3)
        low.put(g, "base", by=0.04)
        step(low, g.mask & edge(g.mask, "bottom"), -1)
    robe = gown(w, "base", to=ankle_y(w, 0.92), flare=2.4, hem="trim")
    mantle(w, "trim", drop=3.5, grow=1.3, cap=0.6, arm=0.36)
    girdle(w, "rope")
    cord_end(w, "rope", n=5, dx=1)
    # The pen case hung from the cord at the near hip: a narrow wooden tube with a brass cap.
    sk = p["skirt"]
    x, y = hip_x(w, "near") + 3, int(below_belt(w))
    case = box(x, y, x + 2, y + 7, light=0.66)
    sk.put(case, "wood-dark")
    sk.set(case.mask & edge(case.mask, "left"), SHADOW)
    sk.dot(x, y, "brass", LIGHT, keep=False)
    sk.dot(x + 1, y, "brass", BASE, keep=False)
    # Ink on the fingers of the near hand.
    cx, cy = b.fist_centre("near")
    fist = b.fist("near")
    p["hand_near"].put(fist.where(PY > cy + 0.8), "ink", tone=BASE)


@part("armor-guild-apprentice", slot="armor", pack="armor-trades")
def guild_apprentice(p, fig):
    """A Guild apprentice: a short cobalt robe to the knee (Base) edged plainly in parchment (Trim) and belted with a cord, grey trousers, soft shoes, a satchel."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#2f62c4")
    p.dye("trim", "parchment")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("grey")
    w.shoes("leather-tan", sole="leather")
    w.top("linen", neck="round", grow=0.4)
    body = w.top("base", neck="v", grow=1.0)
    torso = p["torso"]
    torso.trim(body.mask & edge(body.mask, "top") & (PY > sy - 2.0) & (PY < sy + 4.5), "trim")
    w.sleeve("base", to=1.0, grow=0.9, puff=0.3, flare=0.8)
    cuffs(w, "trim", t0=0.88, grow=1.5)
    robe = w.skirt("base", to=knee_y(w, 1.0), flare=1.8, top=below_belt(w) - 2, grow=1.1, hem="trim")
    w.folds(robe, "skirt", every=5, depth=-0.18, start=0.25)
    girdle(w, "rope")
    cord_end(w, "rope", n=4, dx=-2)
    satchel(w, "leather", "leather-dark", size=5)


@part("armor-mira-apprentice", slot="armor", pack="armor-trades")
def mira_apprentice(p, fig):
    """Mira as a girl: an oversized parchment smock to the knee (Base) with ink-blue cuffs and collar (Trim), belted with a cord; dark stockings; plain shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "parchment")
    p.dye("trim", "#34467e")
    p.colour("stocking", "#55495a")
    hips = J["hips"][1]
    w.legs("stocking", grow=0.4)
    w.shoes("leather", sole="leather-dark")
    w.top("base", neck="round", grow=1.3)
    w.sleeve("base", to=1.0, grow=1.2, puff=0.3, flare=0.8)
    cuffs(w, "trim", t0=0.8, grow=1.6)
    smock = w.skirt("base", to=knee_y(w, 0.95), flare=2.4, top=hips - 0.5, grow=1.4)
    w.folds(smock, "skirt", every=4, start=0.3)
    w.collar("trim", height=0.8, grow=0.9)
    girdle(w, "rope", grow=1.4)
    cord_end(w, "rope", n=4)
    # An ink stain on the smock's front.
    cx = int(b.chest_line()(hips))
    patch(p["skirt"], cx - 4, int(hips) + 5, "trim", 2, 2)


@part("armor-child-dress", slot="armor", pack="armor-trades")
def child_dress(p, fig):
    """A little girl's dress: plain deep blue to the shin (Base) with a white collar and cuffs (Trim), dark stockings, little black shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#34529a")
    p.dye("trim", "white")
    p.colour("stocking", "#55495a")
    hips = J["hips"][1]
    w.legs("stocking", grow=0.3)
    w.shoes("leather-black")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=1.0, grow=0.8, puff=0.8)
    bright_cuffs(w, "trim", t0=0.8, grow=1.0)
    hem = ankle_y(w, 0.42)
    f = w.skirt("base", to=hem, flare=3.2, top=hips - 2.5, grow=1.0, back=hem_back(w, hem, 3.2, 1.0))
    w.folds(f, "skirt", every=4, depth=-0.2, start=0.15)
    w.belt("base", None, height=1, y=hips - 2.5)
    flat_collar(w, "trim", wide=4.2, drop=3.0)


# --- the trades -----------------------------------------------------------------------------------

@part("armor-beekeeper", slot="armor", pack="armor-trades")
def beekeeper(p, fig):
    """A beekeeper: a brown wool habit with the sleeves rolled to the elbow (Trim), a honey-yellow canvas smock-apron over it, sticky at the front (Base), thick gloves tucked in the belt, a hive tool on a cord, heavy clogs."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#e0aa38")
    p.dye("trim", "#7a5236")
    hips = J["hips"][1]
    w.legs("trim", to=0.5, grow=0.3)
    w.shoes("wood-pale", sole="wood", grow=0.9, toe=0.7)
    w.top("trim", neck="round", grow=0.8)
    w.sleeve("trim", to=0.5, grow=1.0, puff=0.2)
    rolled(w, "trim", grow=1.0)
    gown(w, "trim", to=ankle_y(w, 0.8), flare=2.6)
    w.belt("leather-dark", None, height=1, y=hips - 1.5)
    f = apron(w, "base", to=ankle_y(w, 0.32), bib=True, wide=0.9, by=0.0)
    sk = p["skirt"]
    # Honey down the front: a darker, shinier run from the waist.
    x0, y0, x1, y1 = f.box()
    cx = int(b.chest_line()(hips))
    run = f.mask & (IX >= cx - 4) & (IX <= cx - 1) & (IY > y0 + 1) & (IY < y0 + 9 + (IX - cx + 4) * 2)
    step(sk, run, -1)
    # The gloves tucked in at the near hip, and the hive tool hanging on its cord at the far one.
    gx = hip_x(w, "near") + 1
    g = box(gx, int(hips) - 1, gx + 3, int(hips) + 5, light=0.62)
    sk.put(g, "leather-tan")
    sk.set(g.mask & edge(g.mask, "bottom left"), SHADOW)
    sk.set(g.mask & (IY == int(hips) + 2), SHADOW)
    tx = hip_x(w, "far") - 2
    sk.stroke([(tx, int(hips)), (tx, int(hips) + 3)], "rope", SHADOW)
    sk.stroke([(tx, int(hips) + 4), (tx, int(hips) + 8)], "iron", LIGHT)
    sk.dot(tx - 1, int(hips) + 8, "iron", BASE, keep=False)


@part("armor-cider-presser", slot="armor", pack="armor-trades")
def cider_presser(p, fig):
    """A cider-presser: an apple-green work shirt with the sleeves rolled (Base), a heavy stained leather apron, brown trousers (Trim), sturdy boots, an old burn across the back of the near hand."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7fa83e")
    p.dye("trim", "brown")
    p.colour("apron", "#7a5034", "leather")
    p.colour("burn", "#c98478", "skin")
    hips = J["hips"][1]
    w.legs("trim")
    w.boots("leather-dark", top=0.5, cuff=None, cap="leather-black")
    shirt(w, "base", rolled=True, neck="v")
    w.belt("leather-dark", None, height=1, y=hips - 1.5)
    f = apron(w, "apron", to=knee_y(w, 1.12), bib=True, wide=0.92, by=0.0)
    sk = p["skirt"]
    # Juice stains: two dark blots low on the apron.
    x0, y0, x1, y1 = f.box()
    step(sk, f.mask & (IY > y1 - 7) & (IY < y1 - 2) & (IX > x0 + 2) & (IX < x0 + 6), -1)
    step(sk, f.mask & (IY > y0 + 4) & (IY < y0 + 8) & (IX > x1 - 6) & (IX < x1 - 2), -1)
    # The burn: a pale shiny band across the back of the near hand.
    cx, cy = b.fist_centre("near")
    fist = b.fist("near")
    p["hand_near"].put(fist.where((PY > cy - 1.2) & (PY < cy + 0.9) & (PX < cx + 0.6)), "burn", tone=LIGHT)


@part("armor-glassblower", slot="armor", pack="armor-trades")
def glassblower(p, fig):
    """A glassblower: a blush-pink shirt with the sleeves rolled, a teal waistcoat (Trim), a long sand-coloured skirt (Base), a thick scorched leather apron, sturdy boots, both hands bandaged to the wrist."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#d2bc8c")
    p.dye("trim", "#2c8a86")
    p.colour("blush", "#eeb0ac")
    p.colour("apron", "#70482e", "leather")
    hips = J["hips"][1]
    w.legs("base", to=0.5, grow=0.3)
    w.boots("leather-dark", top=0.7, cuff=None)
    shirt(w, "blush", rolled=True, neck="v")
    vest(w, "trim", v=8.0, grow=1.0, to=hips + 0.5)
    long_skirt(w, "base", to=ankle_y(w, 0.8), flare=2.8)
    w.belt("leather-dark", None, height=1, y=hips - 1.5)
    f = apron(w, "apron", to=ankle_y(w, 0.2), bib=True, wide=0.86, by=0.0)
    sk = p["skirt"]
    # Scorched and pitted: a burnt patch low down and two pits higher.
    x0, y0, x1, y1 = f.box()
    step(sk, f.mask & (IY > y1 - 6) & (IX > x0 + 1) & (IX < x0 + 6), -1)
    step(sk, f.mask & (IY > y0 + 5) & (IY < y0 + 8) & (IX > x1 - 5) & (IX < x1 - 2), -1)
    step(sk, f.mask & (IY > y0 + 11) & (IY < y0 + 14) & (IX > x0 + 5) & (IX < x0 + 8), -1)
    # The bandages: both hands and wrists wound in clean linen.
    w.glove("white", cuff=0.24, grow=0.4)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        band = b.arm_low(s, 0.6).along(0.76, 1.5)
        step(low, band.mask & low.of("white") & (band.t < 0.84), -1)


@part("armor-woodcutter", slot="armor", pack="armor-trades")
def woodcutter(p, fig):
    """A woodcutter: a faded brown-and-ochre checked flannel shirt with the sleeves rolled (Base), a leather waistcoat, canvas trousers on braces (Trim), heavy hobnailed boots, a coil of rope at the belt, sawdust on the legs."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#c0843a")
    p.dye("trim", "#b49c6c")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("trim", grow=0.8)
    w.boots("leather-dark", top=0.55, grow=1.0, cuff=None, cap="leather-black")
    shirt(w, "base", rolled=True, neck="v")
    torso = p["torso"]
    # The check: wide, quiet bars a tone down, both ways on the trunk and only as hoops on the arms.
    m = torso.of("base")
    step(torso, m & ((IX % 5 == 0) | (IY % 5 == 0)), -1)
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        step(up, up.of("base") & (IY % 5 == 0), -1)
    braces(w, "leather-dark")
    vest(w, "leather", v=10.5, grow=1.2)
    shows = w.opening("base", width=1.8, top=sy + 4.0, to=hips - 0.5)
    step(torso, shows & (IY % 5 == 0), -1)
    w.belt("leather-dark", "iron", height=2)
    p.colour("hemp", "#8e6a3a")
    coil(p["skirt"], hip_x(w, "near") + 1, int(below_belt(w)), "hemp")
    # Sawdust: pale on the shins above the boots.
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        dust = b.shin(s, 0.8).along(0.3, 0.55)
        step(low, dust.mask & ((IX + IY) % 3 == 0), +1)


# --- the road -------------------------------------------------------------------------------------

@part("armor-road", slot="armor", pack="armor-trades")
def road(p, fig):
    """A traveller's road clothes: a brown tunic belted at the waist (Base), charcoal trousers (Trim), boots worn through at the toes and bound in cloth, a small pack on the back with a bedroll and a tin cup."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#6b4a34")
    p.dye("trim", "#4c4a5a")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("trim")
    w.boots("leather", top=0.55, cuff=None, cap="oatmeal")
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        bind = b.shin(s, 1.0).along(0.84, 0.98)
        low.put(bind, "oatmeal")
    # The pack, behind the near shoulder: only what sticks out past the back shows.
    left, right = b.torso_edges(sy + 4.0, 0.8)
    lx = int(np.floor(left))
    roll = limb((lx - 3.0, sy - 2.6), (lx + 3.0, sy - 2.6), 2.3)
    torso.put(roll, "oatmeal")
    step(torso, roll.mask & (IX % 3 == 0), -1)
    bag = box(lx - 3, int(sy), lx + 3, int(sy) + 10, light=0.56)
    torso.put(bag, "leather")
    torso.set(bag.mask & edge(bag.mask, "bottom left"), SHADOW)
    torso.dots([(lx - 4, int(sy) + 8), (lx - 4, int(sy) + 9), (lx - 5, int(sy) + 9), (lx - 5, int(sy) + 8)], "silver", BASE, keep=False)
    torso.dot(lx - 5, int(sy) + 8, "silver", LIGHT, keep=False)
    w.top("linen", neck="round", grow=0.4)
    w.top("base", neck="v", grow=0.9)
    w.sleeve("base", to=1.0, grow=0.8, puff=0.2)
    cuffs(w, "base", t0=0.88, grow=1.0)
    skirt = w.skirt("base", to=knee_y(w, 0.5), flare=1.3, top=below_belt(w) - 2, grow=1.0)
    w.folds(skirt, "skirt", every=5, start=0.3)
    ragged(p["skirt"], skirt, "base", every=6, depth=1)
    # The pack's strap over the near shoulder.
    w.strap("leather-dark", (lx + 2, int(sy - 2)), (lx + 1, int(sy + 8)), layer="torso")
    w.belt("leather", "brass", height=2)
    pouch(w, hip_x(w, "far") - 5, int(below_belt(w)), "leather-tan", 4, 4)


@part("armor-caravan", slot="armor", pack="armor-trades")
def caravan(p, fig):
    """A caravan master: a long oiled-brown duster to the shin, worn open (Base), a faded grey scarf (Trim), a leather waistcoat over a grey shirt, dark trousers, long riding boots, a coiled whip at the belt."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#a07840")
    p.dye("trim", "#a4a4aa")
    p.colour("trousers", "#4e4048")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("trousers")
    w.boots("leather-dark", top=0.05, grow=0.8, cuff="leather", toe=0.5)
    w.top("grey", neck="round", grow=0.5)
    vest(w, "leather-dark", v=7.0, grow=0.9)
    body, tails = open_coat(w, "base", to=ankle_y(w, 0.45), shows="leather-dark", grow=1.4, tails_flare=1.9)
    w.folds(tails, "skirt", every=5, depth=-0.16, start=0.3)
    w.opening("leather-dark", width=3.2, top=sy + 2.5, to=hips - 1.0)
    w.opening("grey", width=1.4, top=sy - 2.5, to=sy + 3.0)
    w.buttons("brass", top=sy + 5.0, to=hips - 2.5, every=3, dx=0.0)
    w.belt("leather-dark", "brass", height=2)
    coil(p["skirt"], hip_x(w, "near") + 2, int(below_belt(w)), "leather-tan")
    scarf(w, "trim", end=6)
    # Road dust on the duster's hem.
    x0, y0, x1, y1 = tails.box()
    step(p["skirt"], tails.mask & (IY >= y1 - 3) & (IY < y1), +1)


@part("armor-levy", slot="armor", pack="armor-trades")
def levy(p, fig):
    """A levy's coat: patched grey wool to the thigh (Base) over a work shirt, rope for a belt, brown trousers (Trim) mud to the knees, worn boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#8e8e96")
    p.dye("trim", "brown")
    p.colour("mud", "#a48c62")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("trim")
    w.boots("leather-dark", top=0.62, cuff=None)
    # Mud to the knees: the shins and boots caked, its upper edge uneven.
    for s in ("far", "near"):
        low = p["leg_%s_low" % s]
        caked = b.shin(s, 0.9).along(0.12, 1.6)
        low.trim(caked.mask & ((caked.t > 0.24) | (IX % 3 != 0)), "mud")
        foot = p["foot_%s" % s]
        foot.trim(foot.mask & edge(foot.mask, "top"), "mud")
    w.top("oatmeal", neck="round", grow=0.5)
    body = w.top("base", neck="v", grow=1.2)
    w.sleeve("base", to=1.0, grow=1.0, puff=0.3)
    hem = knee_y(w, 0.72)
    tails = w.skirt("base", to=hem, flare=1.3, top=below_belt(w) - 2, grow=1.3, split=hips + 4.0)
    step(p["skirt"], tails.mask & edge(tails.mask, "bottom"), -1)
    w.front_line(top=sy + 3.5, to=hips - 1.5, tone=SHADOW)
    # Patches: the near elbow, the far breast, a tail.
    l, r = b.torso_edges(sy + 8, 1.2)
    patch(torso, int(r) - 5, int(sy + 5), "brown", 3, 4)
    e = J["elbow_near"]
    patch(p["arm_near_up"], int(e[0]) - 2, int(e[1]) - 5, "oatmeal", 3, 3)
    patch(p["skirt"], int(l) + 2, int(hips) + 4, "olive", 4, 3)
    w.belt("rope", None, height=1, y=hips - 1.5, grow=1.3)
    cord_end(w, "rope", n=4, dx=-3)


@part("armor-pedlar", slot="armor", pack="armor-trades")
def pedlar(p, fig):
    """A pedlar: a man's old green coat with deep pockets (Base), a patched mustard-and-brown skirt over trousers (Trim), a striped scarf, stout boots, a holed grey stone on a cord."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#5e7c48")
    p.dye("trim", "mustard")
    p.colour("scarf", "#c2533c")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("brown")
    w.boots("leather-dark", top=0.6, grow=1.0, cuff=None, cap="leather-black")
    w.top("oatmeal", neck="round", grow=0.5)
    # The skirt, short enough to show the trousers, with big brown patches.
    hem = ankle_y(w, 0.3)
    sk = p["skirt"]
    under = w.skirt("trim", to=hem, flare=2.4, top=below_belt(w) - 2, grow=1.1, back=hem_back(w, hem, 2.4, 1.1), under=False)
    w.folds(under, "skirt", every=4, depth=-0.18, start=0.2)
    x0, y0, x1, y1 = under.box()
    cx = int(b.chest_line()(hips))
    patch(sk, cx - 2, y1 - 9, "brown", 4, 4)
    patch(sk, cx + 3, y1 - 5, "brown", 3, 3)
    patch(sk, cx - 7, y1 - 5, "brown", 3, 4)
    body, tails = open_coat(w, "base", to=knee_y(w, 0.95), shows="oatmeal", grow=1.5, tails_flare=1.2)
    # The coat hangs open wide below the belt, so the skirt shows between its tails.
    gap = tails.mask & (np.abs(IX - cx) <= 2 + (IY - int(hips)) // 6) & (PY > hips + 0.5)
    sk.trim(gap, "trim")
    pockets(w, "skirt", tails, tall=5, wide=4, drop=3)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        turn = b.arm_low(s, 1.5).along(0.78, 1.5)
        low.put(turn, "base", by=-0.1)
    w.belt("leather", None, height=1, y=hips - 1.5, grow=1.5)
    pendant(w, "leather-dark", "grey", drop=8.5, tone=LIGHT)
    scarf(w, "scarf", stripe="linen", end=7)


@part("armor-smuggler", slot="armor", pack="armor-trades")
def smuggler(p, fig):
    """A smuggler: a long sea-green oilskin coat, salt-stained (Base), a grey knitted jersey (Trim), a wide belt of pouches, dark trousers, tall sea boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#3f6464")
    p.dye("trim", "#9498a2")
    p.colour("trousers", "#4c4658")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("trousers")
    w.boots("leather-dark", top=0.06, grow=0.9, cuff="leather-dark", toe=0.6)
    w.top("trim", neck="high", grow=0.6)
    body, tails = open_coat(w, "base", to=ankle_y(w, 0.3), shows="trim", grow=1.4, tails_flare=1.7)
    w.folds(tails, "skirt", every=5, depth=-0.16, start=0.3)
    # The jersey showing wide in the open coat, its roll neck ribbed.
    shows = w.opening("trim", width=3.6, top=sy - 2.5, to=hips - 1.0)
    step(torso, shows & (IY % 3 == 0), -1)
    roll = w.collar("trim", height=1.6, grow=1.0, by=0.05)
    # Salt: a pale tide line along the hem and on the cuffs.
    sk = p["skirt"]
    x0, y0, x1, y1 = tails.box()
    step(sk, tails.mask & (IY == y1 - 2), +1)
    step(sk, tails.mask & (IY == y1 - 3) & (IX % 5 < 3), +1)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        cuff = b.arm_low(s, 1.2).along(0.84, 1.5)
        step(low, cuff.mask & low.of("base"), +1)
    # The belt, wide, with a pouch each side of the buckle.
    w.belt("leather", "brass", height=3, y=hips - 2.5)
    cx = int(b.chest_line()(hips))
    for x in (cx - 6, cx + 2):
        m = box(x, int(hips) - 3, x + 3, int(hips) + 1).mask & torso.mask
        torso.trim(m, "leather-tan")
        torso.set(m & edge(m, "bottom"), SHADOW)


# --- people of standing ---------------------------------------------------------------------------

@part("armor-harrow", slot="armor", pack="armor-trades")
def harrow(p, fig):
    """Lord Harrow: a long frock coat in heron green with a grey heron on the breast (Base), a grey silk waistcoat (Trim), a white cravat, grey breeches, white stockings, black buckled shoes, grey kid gloves."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#4c7462")
    p.dye("trim", "#aab0bc")
    p.colour("breeches", "#7e828e")
    p.colour("kid", "#b4b6be", "leather")
    p.colour("heron", "#d4d8e0")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("white", grow=0.4)
    w.legs("breeches", to=0.6)
    w.shoes("leather-black")
    for s in ("far", "near"):
        foot = p["foot_%s" % s]
        x0, y0, x1, y1 = b.foot(s, 0.5, 0.3).box()
        foot.dot((x0 + x1) // 2, y1 - 2, "silver", LIGHT)
    w.top("white", neck="high", grow=0.5)
    vest(w, "trim", v=6.0, grow=0.9)
    body, tails = open_coat(w, "base", to=knee_y(w, 1.08), shows="trim", grow=1.3, tails_flare=1.5)
    w.folds(tails, "skirt", every=5, depth=-0.16, start=0.3)
    w.opening("trim", width=3.0, top=sy + 2.5, to=hips - 0.5)
    w.buttons("silver", top=sy + 4.0, to=hips - 2.0, every=3, dx=0.0)
    cuffs(w, "base", t0=0.78, grow=1.4)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        g = b.arm_low(s, 1.4).along(0.78, 1.5)
        step(low, g.mask, -1)
    w.glove("kid", grow=0.4)
    # The cravat: white at the throat, falling in a soft knot.
    neckerchief(w, "white")
    w.collar("white", height=1.6, grow=0.6)
    # The heron on the near breast: a pale bird standing, its neck an S, one leg.
    l, r = b.torso_edges(sy + 5, 1.3)
    cx = b.chest_line()(sy + 5)
    hx, hy = int((l + cx - 1.7) / 2) - 1, int(sy + 2)
    bird = [(1, 0), (2, 0), (1, 1), (0, 2), (1, 2), (0, 3), (1, 3), (2, 3), (1, 4), (1, 5)]
    for dx, dy in bird:
        torso.dot(hx + dx, hy + dy, "heron", LIGHT if dy < 4 else BASE)


@part("armor-gannet", slot="armor", pack="armor-trades")
def gannet(p, fig):
    """Mother Gannet: a heavy mustard wool shawl round the shoulders pinned with a big brass brooch (Trim), a brown wool dress to the floor (Base), a ring of keys and a fat coin purse at the belt, rings on her fingers."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7c5238")
    p.dye("trim", "#d0a030")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("base", to=0.5, grow=0.3)
    w.shoes("leather-dark")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=1.0, grow=0.9, puff=0.2)
    gown(w, "base", to=ankle_y(w, 1.0) + 1.5, flare=3.0, every=5)
    girdle(w, "leather", "brass", height=2)
    sk = p["skirt"]
    key_ring(sk, hip_x(w, "near") + 2, int(below_belt(w)))
    pouch(w, hip_x(w, "far") - 6, int(below_belt(w)), "leather-tan", 5, 5)
    f = shawl(w, "trim", to=sy + 10.0)
    for s in ("far", "near"):
        cap = b.arm_up(s, 1.4, cap=0.8).along(-1, 0.7)
        up = p["arm_%s_up" % s]
        up.put(cap, "trim", by=0.03)
        step(up, cap.mask & edge(cap.mask, "bottom"), -1)
    # The brooch where the shawl crosses: brass, round, with a glint.
    y = int(sy + 3)
    cx = int(b.chest_line()(y))
    for dx, dy, tone in ((0, 0, SHINE), (1, 0, LIGHT), (0, 1, BASE), (1, 1, SHADOW), (-1, 0, BASE), (0, -1, LIGHT), (1, -1, BASE), (-1, 1, SHADOW), (0, 2, SHADOW)):
        torso.dot(cx + dx, y + dy, "brass", tone)
    # Rings.
    for s in ("far", "near"):
        fx, fy = b.fist_centre(s)
        p["hand_%s" % s].dot(int(fx), int(fy) + 1, "gold", LIGHT)


@part("armor-fencer", slot="armor", pack="armor-trades")
def fencer(p, fig):
    """A fencing master: a fitted quilted doublet in cream (Base) with blue side panels and blue breeches (Trim), brass buckles down one side, leather bracers, a wide belt hung with eight enamel tokens, soft leather boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "linen")
    p.dye("trim", "#3c5ca6")
    sy, hips = b.shoulder_y, J["hips"][1]
    torso = p["torso"]
    w.legs("trim")
    w.boots("leather-tan", top=0.4, grow=0.6, toe=0.3, cuff="leather-tan", sole="leather")
    body = w.top("trim", neck="high", grow=0.9)
    w.sleeve("base", to=1.0, grow=0.7, puff=0.5)
    # The cream front between the blue panels, quilted in a few upright channels.
    front = w.opening("base", width=4.3, top=sy - 4.0, to=hips + 0.5)
    w.collar("base", height=1.4, grow=0.5)
    cx = b.chest_line()
    for y in range(int(sy - 1), int(hips) - 1):
        for dx in (-2, 1):
            x = int(np.floor(cx(y + 0.5))) + dx
            step(torso, front & (IX == x) & (IY == y), -1)
    # The buckles down the near side, where the front closes over the panel.
    for y in range(int(sy + 2), int(hips) - 3, 4):
        x = int(np.floor(cx(y + 0.5) - 4.3))
        torso.dot(x, y, "brass", LIGHT)
        torso.dot(x - 1, y, "brass", BASE)
    skirt = tassets(w, "base", to=knee_y(w, 0.3), grow=1.1, flare=0.9)
    step(p["skirt"], skirt.mask & edge(skirt.mask, "bottom"), -1)
    w.bracer("leather", t0=0.2, t1=0.94, grow=0.9)
    w.belt("leather", "brass", height=2)
    # The tokens: eight small enamels hanging under the belt, each its own colour.
    p.colour("enamel-white", "#f0ece0", "glow")
    tokens = ("gem-red", "flame", "gem-green", "gem-blue", "enamel-white", "gem-violet", "ember-glow", "sky")
    l, r = b.torso_edges(hips, 1.1)
    y = int(below_belt(w))
    span = (r - 2.0) - (l + 1.0)
    sk = p["skirt"]
    for i, name in enumerate(tokens):
        x = int(round(l + 1.0 + span * i / (len(tokens) - 1)))
        sk.dot(x, y, name, LIGHT)
        sk.dot(x, y + 1, name, BASE)


@part("armor-lodge-ranger", slot="armor", pack="armor-trades")
def lodge_ranger(p, fig):
    """The Lodge's ranger: an olive coat to mid-thigh worn open, with a moss collar (Base), a forest-green leather jerkin (Trim) over an oatmeal shirt, olive trousers, tall laced boots, a thick falconer's glove on the far hand, a short sword at the hip."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7c7a40")
    p.dye("trim", "#2f6a48", "leather")
    p.colour("trousers", "#5e5c36")
    sy, hips = b.shoulder_y, J["hips"][1]
    w.legs("trousers")
    w.boots("leather", top=0.05, grow=0.8, toe=0.4)
    laces(w, top=0.05)
    w.top("oatmeal", neck="v", grow=0.5)
    vest(w, "trim", v=6.5, grow=0.9, to=hips + 0.5)
    body, tails = open_coat(w, "base", to=knee_y(w, 0.58), shows="trim", grow=1.3, collar="moss", tails_flare=1.4)
    w.opening("trim", width=3.4, top=sy + 3.0, to=hips - 0.5)
    w.opening("oatmeal", width=1.3, top=sy - 2.5, to=sy + 2.0)
    w.front_line(top=sy + 3.0, to=hips - 1.5, tone=SHADOW)
    cuffs(w, "moss", t0=0.86, grow=1.0)
    w.belt("leather-tan", "brass", height=2)
    # The jerkin's skirt showing between the coat's tails.
    sk = p["skirt"]
    cx = int(b.chest_line()(hips))
    gap = tails.mask & (np.abs(PX - cx - 0.5) < 2.0 + (PY - hips) * 0.12) & (PY > hips + 0.5) & (PY < knee_y(w, 0.36))
    sk.trim(gap, "trim")
    step(sk, gap & edge(gap, "bottom"), -1)
    # The short sword at the near hip: a dark scabbard slanting back, a brass chape, the grip above the belt.
    hx = hip_x(w, "near")
    scab = limb((hx + 3.0, hips - 0.5), (hx - 1.5, hips + 11.0), 1.3, round_start=False)
    sk.put(scab, "leather-dark")
    sk.dot(hx - 2, int(hips) + 11, "brass", BASE, keep=False)
    sk.dot(hx - 1, int(hips) + 11, "brass", LIGHT, keep=False)
    sk.stroke([(hx + 1, int(hips) - 2), (hx + 5, int(hips) - 2)], "brass", LIGHT)
    sk.stroke([(hx + 3, int(hips) - 5), (hx + 3, int(hips) - 3)], "leather-tan", BASE)
    sk.dot(hx + 3, int(hips) - 6, "brass", BASE, keep=False)
    # The falconer's glove: thick, pale, to the middle of the far forearm.
    w.glove("leather-pale", "far", cuff=0.5, grow=0.9)
    g = b.arm_low("far", 1.1).along(0.5, 0.62)
    step(p["arm_far_low"], g.mask, -1)
