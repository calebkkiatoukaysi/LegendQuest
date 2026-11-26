"""
What the townsfolk wear: the villagers, sailors, tradespeople, children and refugees of the docks
and Questeria. Plain working clothes, told apart by their big shapes (an apron, a long skirt, a
shawl, a striped jersey, a long coat) rather than by detail.

Base is each outfit's biggest dyed garment and Trim its second, because a crowd is dressed in
these with a random Base and Trim: shirts, aprons and leather stay as they are so nobody comes out
in a purple apron.
"""

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_player import IX, IY, ankle_y, below_belt, hem_back, knee_y, ragged, rim, step, vest

np = canvas.np


# --- the pieces these are cut from ----------------------------------------------------------------

def shirt(w, material="linen", rolled=True, neck="v", grow=0.6, puff=0.2, to=None, full=False):
    """A shirt: the body and the sleeves, rolled to the elbow or down to the wrist (`full` for a blouse's gathered sleeve)."""
    w.top(material, neck=neck, grow=grow, to=to)
    if rolled:
        w.sleeve(material, to=0.5, grow=grow + 0.4, puff=puff)
        for s in ("far", "near"):
            # The roll: a fat band just above the elbow.
            up = w.p["arm_%s_up" % s]
            f = w.b.arm_up(s, grow + 1.0).along(0.78, 1.0)
            up.put(f, material, by=0.06)
            step(up, f.mask & edge(f.mask, "bottom"), -1)
    else:
        w.sleeve(material, to=1.0, grow=grow + (0.9 if full else 0.3), puff=puff + (0.5 if full else 0.0), flare=0.0)
        if full:
            for s in ("far", "near"):
                low = w.p["arm_%s_low" % s]
                cuff = w.b.arm_low(s, grow).along(0.86, 1.5)
                low.put(cuff, material, by=-0.1)


def braces(w, material="leather-dark"):
    """Braces over the shoulders down to the waistband."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    to = int(J["hips"][1] - 1)
    left, right = b.torso_edges(sy + 2.0, 0.6)
    cx = b.chest_line()(sy + 3)
    for x in (int(left + (cx - left) * 0.45), int(cx + (right - cx) * 0.55)):
        w.strap(material, (x, int(sy - 2)), (x, to), layer="torso")


def neckerchief(w, material):
    """A neckerchief knotted at the throat, its point on the chest."""
    b = w.b
    sy = b.shoulder_y
    nk = w.J["neck"]
    cx = b.chest_line()(sy)
    torso = w.p["torso"]
    f = poly([(nk[0] - 3.2, sy - 3.0), (nk[0] + 3.2, sy - 3.0), (cx + 0.5, sy + 2.2)], light=0.66)
    torso.put(f, material)
    step(torso, f.mask & edge(f.mask, "bottom"), -1)


def apron(w, material="white", to=None, bib=False, wide=0.72, top=None, frill=False, layer="skirt", by=0.04):
    """An apron tied at the waist, hanging in front to a height; with `bib`, up over the chest too. `wide` is how much of the hips it covers."""
    b, J = w.b, w.J
    hp = J["hips"]
    to = knee_y(w, 1.0) if to is None else to
    top = below_belt(w) - 2 if top is None else top
    l, r = b.torso_edges(hp[1] + 1.0, 1.2)
    cx = b.chest_line()(hp[1])
    half = (r - l) * wide / 2.0
    mid = cx - half * 0.25
    rows = [(top, mid - half, mid + half), ((top + to) / 2, mid - half - 0.6, mid + half + 0.8), (to, mid - half - 1.0, mid + half + 1.4)]
    f = lathe(rows, front=0.25, roundness=0.55, slope=0.5, smooth=False)
    L = w.p[layer]
    L.put(f, material, by=by)
    step(L, f.mask & edge(f.mask, "bottom left"), -1)
    if frill:
        L.erase(f.mask & edge(f.mask, "bottom") & (IX % 2 == 0))
    if bib:
        sy = b.shoulder_y
        tl, tr = b.torso_edges(sy + 5, 1.2)
        tcx = b.chest_line()(sy + 5)
        th = (tr - tl) * 0.3
        bibf = b.torso(1.2).where((PY > sy + 2.0) & (PY <= top + 1) & (PX > tcx - th * 1.5) & (PX < tcx + th * 0.9))
        torso = w.p["torso"]
        torso.put(bibf, material, by=by)
        step(torso, bibf.mask & edge(bibf.mask, "left"), -1)
        # The neck strap.
        w.strap(material, (int(tcx - th * 1.3), int(sy + 2)), (int(w.J["neck"][0] - 2), int(sy - 3)), layer="torso")
        w.strap(material, (int(tcx + th * 0.8), int(sy + 2)), (int(w.J["neck"][0] + 2), int(sy - 3)), layer="torso")
    return f


def long_skirt(w, material, to=None, flare=3.0, hem=None, folds=True, under=None, top=None):
    """A long skirt from the waist, in soft folds; `under` is an underskirt's material showing below the hem."""
    to = ankle_y(w, 0.9) if to is None else to
    top = below_belt(w) - 2 if top is None else top
    back = hem_back(w, to, flare, 1.1)
    if under:
        u = w.skirt(under, to=to + 2.0, flare=flare + 0.2, top=top, grow=1.0, back=back)
    f = w.skirt(material, to=to, flare=flare, top=top, grow=1.1, back=back, hem=hem)
    if folds:
        w.folds(f, "skirt", every=4, depth=-0.2, start=0.2)
    return f


def waistband(w, material="leather", buckle="brass"):
    w.belt(material, buckle)


def patch(L, x, y, material, wide=3, tall=3, by=-1):
    """A sewn patch: a small square a tone off what it's on (or of another cloth), on what's there."""
    m = box(x, y, x + wide, y + tall).mask & L.mask
    if material:
        L.trim(m, material)
    else:
        step(L, m, by)


def stripes(p, material, other, every=3, thick=1):
    """Hoops round a jersey: every so many rows, a band of another colour, lit as the knit under it."""
    for key, L in list(p.layers.items()):
        m = L.of(material)
        if m.any():
            L.trim(m & (IY % every < thick), other)


def bare_legs(w, material, to=0.8, grow=0.7, roll=True):
    """Trousers rolled up the shin, the foot left bare."""
    w.legs(material, grow=grow, to=to)
    if roll:
        for s in ("far", "near"):
            low = w.p["leg_%s_low" % s]
            t = (to - 0.5) * 2
            f = w.b.shin(s, grow + 0.7).along(t - 0.16, t)
            low.put(f, material, by=0.08)
            step(low, f.mask & edge(f.mask, "bottom"), -1)


def satchel(w, material="leather", strap="leather-dark", size=5, flap=None):
    """A satchel on the far hip, its strap across the body from the near shoulder."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    hp = J["hips"]
    left, right = b.torso_edges(sy + 0.5, 0.8)
    hl, hr = b.torso_edges(hp[1], 1.0)
    w.strap(strap, (int(left) + 2, int(sy - 1)), (int(hr) - 1, int(hp[1])), layer="torso")
    x0, y0 = int(hr) - size + 1, int(hp[1])
    bag = box(x0, y0, x0 + size + 1, y0 + size + 1, light=0.6)
    L = w.p["skirt"]
    L.put(bag, material)
    L.set(bag.mask & edge(bag.mask, "bottom left"), SHADOW)
    L.set(box(x0, y0, x0 + size + 1, y0 + 2).mask, LIGHT if flap is None else BASE)
    if flap:
        L.trim(box(x0, y0, x0 + size + 1, y0 + 2), flap)
    L.dot(x0 + size // 2, y0 + 2, "brass", BASE)
    return x0, y0


def open_coat(w, material, to, shows, grow=1.3, collar=None, buttons=None, tails_flare=1.4):
    """A coat worn open: the body and sleeves, a strip of what's under it down the front, and tails on the skirt's piece split all the way."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    body = w.top(material, neck="v", grow=grow, to=J["hips"][1] + 0.5)
    w.opening(shows, width=1.7, top=sy + 1.5, to=J["hips"][1] + 0.5)
    torso = w.p["torso"]
    w.sleeve(material, to=1.0, grow=grow - 0.2, puff=0.3)
    tails = w.skirt(material, to=to, flare=tails_flare, top=J["hips"][1] - 0.5, grow=grow + 0.1, split=J["hips"][1] - 0.5, back=0.8)
    sk = w.p["skirt"]
    step(sk, tails.mask & edge(tails.mask, "bottom"), -1)
    if collar:
        cx = b.chest_line()(sy)
        lap = body.where((np.abs(PX - cx) * 1.15 + (PY - (sy - 3.0)) < 9.3) & (PY < sy + 4))
        torso.trim(lap, collar)
    if buttons:
        w.buttons(buttons, top=sy + 5.0, to=J["hips"][1] - 1.0, every=3, dx=3.0)
    return body, tails


# --- the townsfolk --------------------------------------------------------------------------------

@part("armor-villager-man", slot="armor", pack="armor-town")
def villager_man(p, fig):
    """A villager: a loose shirt with the sleeves rolled, an unbuttoned waistcoat (Base), a neckerchief (Trim), trousers on braces, muddy boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "cove-blue")
    p.dye("trim", "ember")
    w.legs("brown")
    w.boots("leather-dark", top=0.5, cuff=None)
    shirt(w, "oatmeal", rolled=True, neck="v")
    braces(w)
    f = vest(w, "base", v=9.5, grow=1.1)
    w.opening("oatmeal", width=1.4, top=b.shoulder_y + 3, to=J["hips"][1] - 0.5)
    neckerchief(w, "trim")
    w.belt("leather", None, height=1, y=J["hips"][1] - 0.5)


@part("armor-villager-woman", slot="armor", pack="armor-town")
def villager_woman(p, fig):
    """A village woman: a full-sleeved blouse, a laced bodice (Trim), a long skirt (Base) over an underskirt, a white apron, shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "mustard")
    p.dye("trim", "#2c8a86")
    w.legs("oatmeal", to=0.5, grow=0.3)
    w.shoes("leather")
    shirt(w, "linen", rolled=False, neck="wide", full=True)
    f = vest(w, "trim", v=7.0, grow=1.0, to=J["hips"][1] + 0.5)
    w.front_line(top=b.shoulder_y + 4.0, to=J["hips"][1], tone=DEEP)
    w.buttons("linen", top=b.shoulder_y + 4.5, to=J["hips"][1] - 1.0, every=2, dx=0.0, tone=LIGHT)
    p.colour("underskirt", "#d49a9a")
    long_skirt(w, "base", flare=3.2, under="underskirt")
    apron(w, "white", to=ankle_y(w, 0.45))


@part("armor-sailor", slot="armor", pack="armor-town")
def sailor(p, fig):
    """A sailor: a striped jersey (Base, hooped in cream) with the sleeves pushed up, an oilskin waistcoat (Trim), canvas trousers rolled to the shin, bare feet."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "navy")
    p.dye("trim", "brown")
    bare_legs(w, "parchment", to=0.82)
    w.top("base", neck="round", grow=0.7)
    w.sleeve("base", to=0.62, grow=0.9, puff=0.2)
    stripes(p, "base", "linen", every=3)
    vest(w, "trim", v=9.0, grow=1.2)
    w.opening("base", width=1.6, top=b.shoulder_y + 2, to=J["hips"][1] - 0.5)
    stripes(p, "base", "linen", every=3)
    w.belt("rope", None, height=1, y=J["hips"][1] - 0.5)
    # A rope lanyard looped at the near hip.
    hl, hr = b.torso_edges(J["hips"][1], 1.0)
    sk = p["skirt"]
    x, y = int(hl) + 2, int(J["hips"][1]) + 1
    sk.dots([(x, y), (x, y + 1), (x + 1, y + 2), (x + 2, y + 1), (x + 2, y)], "rope", BASE, keep=False)
    # Tarred soles.
    for s in ("far", "near"):
        foot = p["foot_%s" % s]
        f = b.foot(s)
        x0, y0, x1, y1 = f.box()
        foot.put(f.where(PY > y1 - 1.1), "tar", tone=BASE)
    side = b.foot_side(J["ankle_near"], 1.0)
    x0, y0, x1, y1 = side.box()
    p["foot_near.side"].put(side.where(PY > y1 - 1.1), "tar", tone=BASE)


def _urchin(p, fig):
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "charcoal")
    p.dye("trim", "#5a4030")
    bare_legs(w, "trim", to=0.9)
    shirt(w, "oatmeal", rolled=False, neck="v", grow=0.7)
    # A waistcoat far too big: wide in the shoulder, hanging past the hips.
    f = vest(w, "base", v=9.0, grow=1.6, to=J["hips"][1] + 0.5)
    for s in ("far", "near"):
        cap = b.arm_up(s, 0.9, cap=0.8).along(-1, 0.22)
        p["arm_%s_up" % s].put(cap, "base")
    sk = w.skirt("base", to=knee_y(w, 0.38), flare=1.0, top=J["hips"][1] - 0.5, grow=1.6, split=J["hips"][1] - 0.5)
    ragged(p["skirt"], sk, "base", every=4, depth=1)
    w.opening("oatmeal", width=1.2, top=b.shoulder_y + 3, to=J["hips"][1] - 0.5)
    # A patch on the near knee.
    k = J["knee_near"]
    patch(p["leg_near_up"], int(k[0]) - 1, int(k[1]) - 4, "oatmeal", 3, 3)
    return w


@part("armor-urchin", "armor-urchin-f", slot="armor", pack="armor-town")
def urchin(p, fig):
    """An urchin's hand-me-downs: an oatmeal shirt, a waistcoat far too big (Base), trousers rolled at the ankle (Trim), bare feet."""
    _urchin(p, fig)


@part("armor-elder-coat", slot="armor", pack="armor-town")
def elder_coat(p, fig):
    """An old townsman: a long coat to the shin with darker facings and pewter buttons (Base), a waistcoat (Trim), a white shirt, grey trousers, black shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#9a9aa2")
    p.dye("trim", "#5c6474")
    w.legs("grey")
    w.shoes("leather-black")
    w.top("white", neck="high", grow=0.5)
    vest(w, "trim", v=6.0, grow=0.9)
    w.buttons("silver", top=b.shoulder_y + 4.0, to=J["hips"][1] - 1.5, every=3, dx=0.0)
    w.belt("trim", None, height=1, y=J["hips"][1] - 0.5)
    body, tails = open_coat(w, "base", to=ankle_y(w, 0.42), shows="trim", collar="charcoal", buttons="silver")
    w.folds(tails, "skirt", every=5, depth=-0.18, start=0.3)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        cuff = b.arm_low(s, 1.2).along(0.8, 1.5)
        low.put(cuff, "charcoal")


def shawl(w, material, to=None, fringe=True):
    """A shawl crossed over both shoulders and the chest."""
    b, J = w.b, w.J
    sy = b.shoulder_y
    to = sy + 8.0 if to is None else to
    left, right = b.torso_edges(sy + 1.0, 1.5)
    nk = J["neck"]
    cx = b.chest_line()(sy + 4)
    f = lathe([(sy - 3.4, nk[0] - 3.4, nk[0] + 3.2), (sy - 1.0, left - 1.2, right + 1.2), (sy + 3.0, left - 1.0, right + 1.0), (to, cx - 2.0, cx + 2.0)], front=0.3, roundness=0.9, slope=0.9, smooth=False)
    f = f.without((PY < sy - 0.6) & (np.abs(PX - nk[0] + (PY - sy) * 0.0) < 2.4 - (PY - (sy - 3.4)) * 0.4))
    torso = w.p["torso"]
    torso.put(f, material, by=0.03)
    # Where one side crosses over the other.
    cross = canvas.line([(int(nk[0] - 2), int(sy - 3)), (int(cx + 1), int(to - 1))])
    step(torso, cross.mask & f.mask, -1)
    step(torso, f.mask & edge(f.mask, "bottom"), -1)
    for s in ("far", "near"):
        cap = b.arm_up(s, 1.1, cap=0.6).along(-1, 0.42)
        up = w.p["arm_%s_up" % s]
        up.put(cap, material, by=0.03)
        if fringe:
            up.erase(cap.mask & edge(cap.mask, "bottom") & (IX % 2 == 0))
        step(up, up.of(material) & edge(up.of(material), "bottom"), -1)
    return f


@part("armor-elder-woman", slot="armor", pack="armor-town")
def elder_woman(p, fig):
    """An old townswoman: a plain wool dress to the ankle (Base), a knitted shawl crossed over the shoulders (Trim), a linen apron, soft shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#8c7a6c")
    p.dye("trim", "#9a8498")
    w.legs("base", to=0.5, grow=0.3)
    w.shoes("leather-dark")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=1.0, grow=0.8, puff=0.2)
    w.belt("base", None, height=1, y=J["hips"][1] - 0.5)
    long_skirt(w, "base", flare=2.6)
    apron(w, "linen", to=ankle_y(w, 0.5), wide=0.66)
    shawl(w, "trim")


def _work_apron(p, fig, waistcoat=None, apron_to=None, gloves=False):
    """A tradesman: a cream shirt with rolled sleeves, a long leather apron (Base), dark trousers (Trim), heavy boots; a waistcoat under the apron if one's named."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    w.legs("trim")
    w.boots("leather-dark", top=0.5, cuff=None, cap="leather-black")
    shirt(w, "linen", rolled=True, neck="v")
    if waistcoat:
        vest(w, waistcoat, v=8.0, grow=1.0)
    w.belt("leather-dark", None, height=1, y=J["hips"][1] - 1.5)
    f = apron(w, "base", to=apron_to if apron_to is not None else knee_y(w, 1.0), bib=True, wide=0.9, by=0.0)
    # Scorch and stain: a darker patch low on the apron.
    x0, y0, x1, y1 = f.box()
    step(p["skirt"], f.mask & (IY > y1 - 5) & (IX > x0 + 2) & (IX < x0 + 6), -1)
    if gloves:
        # Thick gloves tucked into the apron string at the near hip.
        hl, hr = b.torso_edges(J["hips"][1], 1.2)
        g = box(int(hl), int(J["hips"][1]) - 1, int(hl) + 3, int(J["hips"][1]) + 4, light=0.6)
        p["skirt"].put(g, "leather-tan")
        p["skirt"].set(g.mask & edge(g.mask, "bottom left"), SHADOW)
    return w


@part("armor-smith", slot="armor", pack="armor-town")
def smith(p, fig):
    """A smith: a cream shirt rolled above the elbow, a heavy scorched leather apron to the knee (Base), dark trousers (Trim), heavy boots, gloves tucked in the apron string."""
    p.dye("base", "#6a4630", "leather")
    p.dye("trim", "charcoal")
    _work_apron(p, fig, gloves=True)


@part("armor-tavern-m", "armor-tavern", slot="armor", pack="armor-town")
def tavern(p, fig):
    """A tavern keeper: a cream shirt with rolled sleeves, a charcoal waistcoat, a long stained leather apron (Base), dark trousers (Trim), heavy boots."""
    p.dye("base", "#7a5236", "leather")
    p.dye("trim", "dark-brown")
    _work_apron(p, fig, waistcoat="charcoal", apron_to=ankle_y(Wear(p, fig), 0.3))


@part("armor-merchant", slot="armor", pack="armor-town")
def merchant(p, fig):
    """A merchant: a white shirt with full sleeves, an embroidered waistcoat (Base), dark trousers (Trim), polished shoes, a tailor's tape round the neck."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7a4a66")
    p.dye("trim", "#5a3030")
    w.legs("trim")
    w.shoes("leather-black")
    shirt(w, "white", rolled=False, neck="high", full=True)
    f = vest(w, "base", v=7.0, grow=1.0)
    torso = p["torso"]
    # Embroidery: a sparse diagonal sprig of gold thread.
    sprig = f.mask & ((IX + IY) % 4 == 0) & ((IX - IY) % 4 == 0)
    ys, xs = np.nonzero(sprig & canvas.shrink(f.mask, 1))
    for y, x in zip(ys, xs):
        torso.dot(int(x) - canvas.OX, int(y) - canvas.OY, "old-gold", BASE)
    w.front_line(top=b.shoulder_y + 4.0, to=J["hips"][1] - 1.0, tone=SHADOW)
    w.buttons("brass", top=b.shoulder_y + 5.0, to=J["hips"][1] - 2.0, every=3, dx=1.0)
    w.belt("leather-dark", "brass", height=1, y=J["hips"][1] - 0.5)
    # The tape: a pale ribbon hanging down each side of the chest.
    sy = b.shoulder_y
    nk = J["neck"]
    w.strap("parchment", (int(nk[0] - 3), int(sy - 2)), (int(nk[0] - 4), int(sy + 7)), layer="torso")
    w.strap("parchment", (int(nk[0] + 3), int(sy - 2)), (int(nk[0] + 4), int(sy + 9)), layer="torso")


@part("armor-trader", slot="armor", pack="armor-town")
def trader(p, fig):
    """A trader: a cream shirt with rolled sleeves, a suede waistcoat with many pockets (Base), trousers (Trim), tall boots, a satchel across the body."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#b08858", "leather")
    p.dye("trim", "brown")
    w.legs("trim")
    w.boots("leather", top=0.25, cuff="leather-dark")
    shirt(w, "linen", rolled=True, neck="v")
    f = vest(w, "base", v=8.0, grow=1.1)
    torso = p["torso"]
    sy = b.shoulder_y
    l, r = b.torso_edges(sy + 6, 1.1)
    for x, y in ((int(l) + 2, int(sy + 5)), (int(l) + 2, int(sy + 11)), (int(r) - 5, int(sy + 11))):
        pocket = box(x, y, x + 3, y + 3).mask & f.mask
        step(torso, pocket & edge(pocket, "top"), -1)
        step(torso, pocket & ~edge(pocket, "top"), +1)
    w.front_line(top=sy + 4.0, to=J["hips"][1] - 1.0, tone=SHADOW)
    w.belt("leather-dark", "brass")
    satchel(w, "leather", "leather-dark")
    # Brass scales at the near hip.
    hl, hr = b.torso_edges(J["hips"][1], 1.0)
    x, y = int(hl) + 2, int(J["hips"][1]) + 1
    p["skirt"].dots([(x, y), (x + 1, y), (x + 2, y), (x, y + 2), (x + 2, y + 2)], "brass", BASE)
    p["skirt"].dots([(x, y + 1), (x + 2, y + 1)], "brass", SHADOW)


@part("armor-refugee-man", "armor-refugee-man-f", slot="armor", pack="armor-town")
def refugee_man(p, fig):
    """A refugee: a faded wool coat with mismatched patches (Base) over a grey shirt, a scarf (Trim), trousers tied at the ankle, cracked boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#44424c")
    p.dye("trim", "charcoal")
    w.legs("grey")
    w.boots("leather-dark", top=0.72, cuff=None)
    for s in ("far", "near"):
        tie = b.shin(s, 0.8).along(0.62, 0.72)
        p["leg_%s_low" % s].put(tie, "rope")
    w.top("grey", neck="round", grow=0.5)
    body, tails = open_coat(w, "base", to=knee_y(w, 0.85), shows="grey")
    ragged(p["skirt"], tails, "base", every=5, depth=1)
    torso = p["torso"]
    sy = b.shoulder_y
    l, r = b.torso_edges(sy + 8, 1.3)
    patch(torso, int(l) + 2, int(sy + 7), "brown", 3, 3)
    patch(p["skirt"], int(r) - 4, int(J["hips"][1] + 5), "olive", 3, 3)
    patch(p["arm_near_up"], int(J["elbow_near"][0]) - 1, int(J["elbow_near"][1]) - 4, "brown", 3, 3)
    # The scarf: wound once round the neck, an end hanging.
    scarf = w.collar("trim", height=2.0, grow=1.2, by=0.04)
    nk = J["neck"]
    end = box(int(nk[0]) - 3, int(sy - 2), int(nk[0]) - 1, int(sy + 5), light=0.6)
    torso.put(end, "trim")
    step(torso, end.mask & edge(end.mask, "bottom left"), -1)


@part("armor-refugee-woman", slot="armor", pack="armor-town")
def refugee_woman(p, fig):
    """A refugee: an oatmeal shirt patched with sacking, a wool waistcoat (Trim), a long mud-hemmed skirt (Base), bound boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#7a4a30")
    p.dye("trim", "charcoal")
    w.legs("oatmeal", to=0.5, grow=0.3)
    w.boots("leather-dark", top=0.75, cuff=None)
    shirt(w, "oatmeal", rolled=False, neck="round")
    patch(p["arm_near_up"], int(J["elbow_near"][0]) - 1, int(J["elbow_near"][1]) - 5, "rope", 3, 3)
    vest(w, "trim", v=8.0, grow=1.0, to=J["hips"][1] + 0.5)
    w.front_line(top=b.shoulder_y + 4.5, to=J["hips"][1], tone=SHADOW)
    f = long_skirt(w, "base", flare=2.8)
    sk = p["skirt"]
    x0, y0, x1, y1 = f.box()
    # The hem heavy with mud: its last rows a tone down, uneven.
    step(sk, f.mask & (IY >= y1 - 2), -1)
    step(sk, f.mask & (IY == y1 - 3) & (IX % 3 != 0), -1)
    patch(sk, x0 + 4, int((y0 + y1) / 2), "rope", 3, 3)


@part("armor-red-gull", slot="armor", pack="armor-town")
def red_gull(p, fig):
    """A Red Gull: a bandana at the throat and a wide sash (Base), a striped jersey (Trim, hooped in cream) rolled over the forearms, a leather shoulder guard strapped across the chest, canvas trousers, tall boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "raspberry")
    p.dye("trim", "navy")
    w.legs("brown")
    w.boots("leather-dark", top=0.3, cuff="leather")
    w.top("trim", neck="round", grow=0.7)
    w.sleeve("trim", to=0.6, grow=0.9, puff=0.2)
    stripes(p, "trim", "linen", every=3)
    # The shoulder guard on the near shoulder and its straps.
    w.pauldron("leather", side="near", size=1.7, drop=0.46)
    sy = b.shoulder_y
    l, r = b.torso_edges(sy + 1, 0.8)
    hl, hr = b.torso_edges(b.waist_y, 0.8)
    w.strap("leather-dark", (int(l) + 1, int(sy)), (int(hr) - 1, int(b.waist_y)), layer="torso")
    cx = int(b.chest_line()(sy + 5))
    p["torso"].dot(cx, int(sy + 5), "brass", LIGHT)
    neckerchief(w, "base")
    # The sash: wide, its ends hanging at the far hip.
    w.belt("base", None, height=3, y=J["hips"][1] - 2.5)
    x, y = int(hr) - 2, int(below_belt(w))
    sk = p["skirt"]
    sk.put(box(x, y, x + 2, y + 7, light=0.6), "base")
    sk.put(box(x - 2, y, x - 1, y + 5, light=0.5), "base")
    step(sk, sk.of("base") & edge(sk.of("base"), "bottom"), -1)


@part("armor-child-cove", "armor-child-cove-f", slot="armor", pack="armor-town")
def child_cove(p, fig):
    """A cove child: a knitted jumper a little too big, darned at the elbows (Base), a shirt collar showing, canvas trousers rolled to the knee and patched (Trim), bare feet."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "cove-blue")
    p.dye("trim", "brown")
    bare_legs(w, "trim", to=0.62)
    w.top("linen", neck="round", grow=0.5)
    w.top("base", neck="round", grow=1.4, to=J["hips"][1] + 2.5)
    w.sleeve("base", to=1.0, grow=1.2, puff=0.3)
    torso = p["torso"]
    # The knit: ribs at the hem and the cuffs, and a collar of shirt at the neck.
    hem = b.torso(1.4).where((PY > J["hips"][1] + 0.5) & (PY <= J["hips"][1] + 2.5))
    step(torso, hem.mask & (IX % 2 == 0), -1)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        cuff = b.arm_low(s, 1.2).along(0.84, 1.5)
        step(low, cuff.mask, -1)
        e = J["elbow_" + s]
        patch(p["arm_%s_up" % s], int(e[0]) - 1, int(e[1]) - 3, None, 2, 2, by=+1)
    col = w.collar("linen", height=0.8, grow=0.9)
    k = J["knee_far"]
    patch(p["leg_far_up"], int(k[0]) - 1, int(k[1]) - 5, "oatmeal", 3, 3)


@part("armor-maid", slot="armor", pack="armor-town")
def maid(p, fig):
    """A maid: a dress with short puffed sleeves (Base), a white apron with a frill and a bib, black shoes; the collar and cuffs are the Trim."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#5a7090")
    p.dye("trim", "white")
    w.legs("white", to=0.5, grow=0.2)
    w.shoes("leather-black")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=0.3, grow=1.0, puff=1.1, cuff="trim")
    w.collar("trim", height=0.8, grow=0.8)
    w.belt("white", None, height=1, y=J["hips"][1] - 1.5)
    long_skirt(w, "base", to=ankle_y(w, 0.55), flare=3.0)
    apron(w, "white", to=ankle_y(w, 0.3), bib=True, frill=True, wide=0.74)


@part("armor-courier", slot="armor", pack="armor-town")
def courier(p, fig):
    """A courier: a cream shirt with rolled sleeves, braces (Trim), trousers tucked into soft boots (Base), a big mail satchel across the body."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "charcoal")
    p.dye("trim", "#585a66")
    w.legs("base")
    w.boots("leather-tan", top=0.5, cuff=None, sole="leather")
    shirt(w, "linen", rolled=True, neck="v")
    braces(w, "trim")
    w.belt("leather-dark", "brass", height=1, y=J["hips"][1] - 0.5)
    x0, y0 = satchel(w, "leather", "leather-dark", size=7)
    # Letters poking out of the satchel.
    p["skirt"].dots([(x0 + 1, y0 - 1), (x0 + 2, y0 - 1), (x0 + 4, y0 - 1), (x0 + 5, y0 - 1), (x0 + 5, y0 - 2)], "white", BASE)


@part("armor-porter", slot="armor", pack="armor-town")
def porter(p, fig):
    """A porter: a sweat-stained shirt with rolled sleeves, braces, a leather pad on the far shoulder, canvas trousers (Base), heavy boots, a crate hook at the belt; the braces are the Trim."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "brown")
    p.dye("trim", "dark-brown")
    w.legs("base")
    w.boots("leather-dark", top=0.55, cuff=None, cap="leather-black")
    shirt(w, "oatmeal", rolled=True, neck="v")
    torso = p["torso"]
    # Sweat: the shirt a tone down under the arms and down the breastbone.
    sy = b.shoulder_y
    l, r = b.torso_edges(sy + 6, 0.6)
    step(torso, torso.of("oatmeal") & (IX <= int(l) + 2) & (IY > sy + 3) & (IY < sy + 10), -1)
    braces(w, "trim")
    w.pauldron("leather", side="far", size=1.3, drop=0.36)
    w.belt("leather-dark", "iron", height=2)
    hl, hr = b.torso_edges(J["hips"][1], 1.0)
    x, y = int(hl) + 2, int(below_belt(w))
    p["skirt"].dots([(x, y), (x, y + 1), (x, y + 2), (x + 1, y + 3), (x + 2, y + 2)], "iron", BASE)


@part("armor-clerk", slot="armor", pack="armor-town")
def clerk(p, fig):
    """A clerk: an oatmeal shirt with black sleeve garters, a waistcoat with a watch chain (Base), trousers (Trim), polished shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "mustard")
    p.dye("trim", "#b8a078")
    w.legs("trim")
    w.shoes("leather")
    shirt(w, "oatmeal", rolled=False, neck="high")
    for s in ("far", "near"):
        g = b.arm_up(s, 1.0).along(0.56, 0.7)
        p["arm_%s_up" % s].put(g, "black")
    f = vest(w, "base", v=6.5, grow=1.0)
    w.front_line(top=b.shoulder_y + 3.5, to=J["hips"][1] - 1.0, tone=SHADOW)
    w.buttons("brass", top=b.shoulder_y + 4.5, to=J["hips"][1] - 2.0, every=3, dx=1.0)
    # The watch chain: a shallow loop of brass from the buttons to the pocket.
    cx = int(b.chest_line()(b.waist_y))
    y = int(b.waist_y) - 1
    p["torso"].dots([(cx - 1, y), (cx - 2, y + 1), (cx - 3, y + 1), (cx - 4, y)], "brass", BASE)
    w.belt("leather-dark", None, height=1, y=J["hips"][1] - 0.5)


@part("armor-baker", slot="armor", pack="armor-town")
def baker(p, fig):
    """A baker: a long-sleeved dress with the sleeves pushed up (Base), a big white apron dusted with flour, sturdy shoes; the kerchief at the neck is the Trim."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "brick")
    p.dye("trim", "linen")
    w.legs("oatmeal", to=0.5, grow=0.3)
    w.shoes("leather")
    w.top("base", neck="round", grow=0.8)
    w.sleeve("base", to=0.56, grow=1.0, puff=0.3)
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 1.6).along(0.8, 1.0)
        up.put(f, "base", by=0.06)
        step(up, f.mask & edge(f.mask, "bottom"), -1)
    w.belt("white", None, height=1, y=J["hips"][1] - 1.5)
    long_skirt(w, "base", to=ankle_y(w, 0.7), flare=2.8)
    f = apron(w, "white", to=ankle_y(w, 0.35), bib=True, wide=0.9)
    neckerchief(w, "trim")
