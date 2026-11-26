"""
What the player starts in and can buy: the traveller's clothes (which also stand in for anyone
whose own clothes aren't drawn yet) and the shop's armours, each for the man's base and the woman's
(-f). Base and Trim are the two colours the player dyes.

The armours are told apart by what a pixel artist would tell them apart by: padded cloth is
quilted in soft diamonds, boiled leather is stiff panels with a lit edge and a stitched seam,
studded leather has rows of brass rivets, hide is ragged and furred, mail is a regular weave of a
second tone (never a speckle), scale is half-offset rows with a shadow under each, plate is big
plain faces with crisp lit rims and one glint, and a robe hangs in folds to the ankle.
"""

from .. import canvas, palette
from ..canvas import PX, PY, ball, box, edge, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear

np = canvas.np

#: Every pixel's column and row on the board, as whole numbers, for patterns.
IX = np.floor(PX).astype(np.int32)
IY = np.floor(PY).astype(np.int32)


# --- the tailor's extras: patterns and edges ------------------------------------------------------

def tone_now(L):
    """Every pixel of a layer's tone as it will be cut: the one set by hand, or its light cut by its material's style."""
    tone = L.tone.astype(np.int16).copy()
    lit = np.clip(L.light + L.bias, 0, 1)
    for index, spec in L.part.specs():
        sel = (L.mat == index) & (tone < 0)
        if sel.any():
            tone[sel] = np.digitize(lit[sel], palette.STYLES[spec["style"]]["cuts"]) + DEEP
    return tone


def step(L, mask, by=-1, floor=DEEP, top=SHINE):
    """Makes part of what's drawn so many tones darker (or lighter) than its light gives it, as tones set by hand, so a pattern survives the tidying."""
    mask = mask & L.mask
    if not mask.any():
        return
    tone = tone_now(L)
    L.tone[mask] = np.clip(tone[mask] + by, floor, top).astype(np.int8)


def layers_of(p, material):
    """Every layer of a part that has some of a material, with where."""
    for key, L in list(p.layers.items()):
        m = L.of(material)
        if m.any():
            yield L, m


def mail(p, material):
    """
    Chain mail: the rings as a regular diagonal weave one tone darker, with a lighter thread between
    on the lit side. Lines of pixels corner to corner, so neither this kit's tidying nor the game's
    takes them for specks.
    """
    for L, m in layers_of(p, material):
        tone = tone_now(L)
        weave = m & ((IX + IY) % 3 == 0)
        L.tone[weave] = np.clip(tone[weave] - 1, DEEP, SHINE).astype(np.int8)
        glint = m & ((IX + IY) % 3 == 1) & ((IX - IY) % 6 == 0) & (tone >= LIGHT)
        L.tone[glint] = np.clip(tone[glint] + 1, DEEP, SHINE).astype(np.int8)


def scales(p, material, rows=3, wide=4):
    """Scale: half-offset rows, each scale a lit top edge with the shadow of the row above under it."""
    for L, m in layers_of(p, material):
        tone = tone_now(L)
        row = IY // rows
        under = m & (IY % rows == rows - 1) & ((IX + (row % 2) * (wide // 2)) % wide != 0)
        L.tone[under] = np.clip(tone[under] - 1, DEEP, SHINE).astype(np.int8)
        gap = m & (IY % rows != 0) & ((IX + (row % 2) * (wide // 2)) % wide == 0)
        L.tone[gap] = np.clip(tone[gap] - 1, DEEP, SHINE).astype(np.int8)
        lit = m & (IY % rows == 0) & ((IX + (row % 2) * (wide // 2)) % wide == 2) & (tone >= BASE)
        L.tone[lit] = np.clip(tone[lit] + 1, DEEP, SHINE).astype(np.int8)


def quilt(p, material, size=6):
    """Quilting: stitched diamonds, the stitch lines a tone darker."""
    for L, m in layers_of(p, material):
        step(L, m & (((IX + IY) % size == 0) | ((IX - IY) % size == 0)), -1)


def studs(p, material, stud="brass", every=4):
    """Rows of rivets across a material, half-offset, each one a lit pixel placed by hand."""
    for L, m in layers_of(p, material):
        inside = canvas.shrink(m, 1)
        at = inside & (IY % every == 1) & ((IX + (IY // every % 2) * (every // 2)) % every == 0)
        ys, xs = np.nonzero(at)
        for y, x in zip(ys, xs):
            L.dot(int(x) - canvas.OX, int(y) - canvas.OY, stud, LIGHT)


def rim(L, form, sides="bottom", by=-1):
    """The edge of something just laid, a tone darker (a seam, a hem) or lighter (a rolled rim catching the light)."""
    mask = form.mask if isinstance(form, canvas.Form) else form
    step(L, mask & edge(mask, sides), by)


def lit_rim(L, form, sides="top"):
    """A rolled rim on plate: its upper edge a tone brighter."""
    rim(L, form, sides, +1)


def ragged(L, form, material, every=3, depth=2):
    """A ragged hem: teeth cut out of the bottom of something on a layer, every so many pixels."""
    found = form.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    cut = form.mask & (IY >= y1 - depth) & ((IX + (IY - y1)) % every == 0)
    L.erase(cut & L.of(material))


def vest(w, material, to=None, grow=1.0, open_to=None, v=7.5, shoulder=True):
    """A sleeveless body over the shirt: closed down the front ridge from where its V ends."""
    b, J = w.b, w.J
    torso = w.p["torso"]
    sy = b.shoulder_y
    to = J["hips"][1] - 0.5 if to is None else to
    f = b.torso(grow).where((PY <= to) & (PY > sy - 2.4))
    cx = b.chest_line()(sy + 2.0)
    f = f.without((np.abs(PX - cx) * 1.15 + (PY - (sy - 3.0)) < v))
    torso.put(f, material)
    torso.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    return f


def below_belt(w):
    """The height just under a belt at the hips: where a skirt that's belted starts."""
    return float(int(round(w.J["hips"][1] - 1.5)) + 2)


def knee_y(w, t=1.0):
    """A height between the hips (0) and the knees (1), or past them."""
    hp = w.J["hips"][1]
    knee = (w.J["knee_near"][1] + w.J["knee_far"][1]) / 2.0
    return hp + (knee - hp) * t


def ankle_y(w, t=1.0):
    """A height between the knees (0) and the ankles (1)."""
    knee = (w.J["knee_near"][1] + w.J["knee_far"][1]) / 2.0
    ankle = (w.J["ankle_near"][1] + w.J["ankle_far"][1]) / 2.0
    return knee + (ankle - knee) * t


def hem_back(w, to, flare, grow=1.1, least=0.6):
    """
    How much further out at the back a long skirt's hem has to reach to cover the near leg, which
    stands out to that side: Wear.skirt's `back` for a hem at a height.
    """
    J, b = w.J, w.b
    knee, ankle = J["knee_near"], J["ankle_near"]
    hip = J["hip_near"]
    if to <= knee[1]:
        a, c = hip, knee
    else:
        a, c = knee, ankle
    t = min(1.0, max(0.0, (to - a[1]) / max(c[1] - a[1], 1e-3)))
    x = a[0] + (c[0] - a[0]) * t
    need = x - b.r["calf"] - 1.6
    left, _ = b.torso_edges(J["hips"][1] + 1.5, grow)
    return max(least, left - flare - need)


def tassets(w, material, to, grow=1.2, flare=1.0, gap=True, layer="skirt", by=0.0):
    """Short flaps hanging from the belt over each thigh, open down the front ridge: a cuirass's tassets, a jerkin's skirt."""
    f = w.skirt(material, to=to, flare=flare, top=below_belt(w), grow=grow, split=below_belt(w) if gap else None, layer=layer)
    if by:
        w.p[layer].shade(f, by)
    return f


def shoulder_cap(w, material, side="both", size=1.1, drop=0.36):
    """A small stiff shoulder guard with a stitched lower edge."""
    w.pauldron(material, side=side, size=size, drop=drop)


# --- the traveller's clothes ----------------------------------------------------------------------

@part("armor-traveller", "armor-traveller-f", slot="armor", pack="armor-player")
def traveller(p, fig):
    """A traveller's clothes: a linen shirt with the sleeves rolled, a fitted waistcoat (Base), wool trousers (Trim), a belt and pouch, boots."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "navy")
    p.dye("trim", "brown")
    w.legs("trim")
    w.boots("leather", top=0.42, cuff="leather-dark")
    w.top("linen", neck="v", grow=0.5)
    w.sleeve("linen", to=0.5, grow=0.9, puff=0.2)
    f = vest(w, "base")
    w.front_line(top=b.shoulder_y + 4.0, to=J["hips"][1] - 1.5, tone=SHADOW)
    w.buttons("brass", top=b.shoulder_y + 5.0, to=J["hips"][1] - 2.5, every=3, dx=1.0)
    w.belt("leather", "brass")
    # A pouch on the near hip, hung from the belt on the skirt's piece so it swings with the hips.
    hp = J["hips"]
    left, right = b.torso_edges(hp[1] + 1.0, 0.9)
    pouch = box(int(left) + 1, int(hp[1]) + 1, int(left) + 5, int(hp[1]) + 5, light=0.55)
    p["skirt"].put(pouch, "leather")
    p["skirt"].set(pouch.mask & edge(pouch.mask, "bottom left"), SHADOW)
    p["skirt"].dot(int(left) + 3, int(hp[1]) + 2, "brass", BASE)
    w.glove("leather-dark", cuff=0.0)


# --- the shop's armours ---------------------------------------------------------------------------

@part("armor-padded", "armor-padded-f", slot="armor", pack="armor-player")
def padded(p, fig):
    """Padded armour: a quilted gambeson to mid-thigh (Base) with a high collar, over trousers (Trim) and quilted leg wraps."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "oatmeal")
    p.dye("trim", "brown")
    w.legs("trim")
    w.boots("leather", top=0.62, cuff=None)
    # Leg wraps, quilted like the coat, from under the knee to the boot.
    for s in ("far", "near"):
        g = b.shin(s, 0.9).along(0.08, 0.62)
        p["leg_%s_low" % s].put(g, "base", by=-0.04)
    w.top("base", neck="high", grow=1.2)
    w.sleeve("base", to=1.0, grow=1.1, puff=0.5)
    w.belt("leather", "brass")
    f = w.skirt("base", to=knee_y(w, 0.55), flare=1.2, top=below_belt(w), grow=1.3)
    quilt(p, "base")
    # The cuffs, the collar's edge and the hem bound in leather, and the lacing down the side.
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        cuff = b.arm_low(s, 1.1).along(0.84, 1.5)
        low.trim(cuff, "leather")
    last = f.mask & edge(f.mask, "bottom")
    p["skirt"].trim(last, "leather")
    w.front_line(top=b.shoulder_y - 1.0, to=J["hips"][1] - 2.0, tone=SHADOW)
    w.buttons("leather-dark", top=b.shoulder_y + 1.0, to=J["hips"][1] - 3.0, every=3, dx=1.0, tone=SHADOW)


def _leather_set(p, fig, body, shirt, studded=False):
    """Boiled-leather armour: a cuirass, shoulder guards, bracers and short tassets in stiff panels, over a shirt and leather leggings."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    w.legs("leather-dark", grow=0.5)
    w.boots("leather", top=0.4, cuff="leather-dark")
    w.top(shirt, neck="round", grow=0.5)
    w.sleeve(shirt, to=1.0, grow=0.6)
    # The cuirass: a stiff body from the collarbone to the waist, a panel line across the chest.
    c = w.chest(body, grow=1.3, top=b.shoulder_y - 1.6, to=J["hips"][1] - 1.5, by=0.04)
    torso = p["torso"]
    line_y = int(round(b.shoulder_y + 6.0))
    step(torso, c.mask & (IY == line_y), -1)
    step(torso, c.mask & (IY == line_y + 1), +1)
    w.belt("leather-dark", "brass")
    t = tassets(w, body, to=knee_y(w, 0.42), grow=1.3, flare=0.8)
    skirt = p["skirt"]
    step(skirt, t.mask & edge(t.mask, "left right"), -1)
    shoulder_cap(w, body, "both", size=1.5, drop=0.42)
    w.bracer(body, grow=1.0)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        lit_rim(low, b.arm_low(s, 1.0).along(0.12, 0.3), "top")
    # Shoulder straps and their buckles.
    sy = b.shoulder_y
    left, right = b.torso_edges(sy + 1.0, 1.3)
    for x in (left + 2.5, right - 2.5):
        w.strap("leather-dark", (int(x), int(sy - 2)), (int(x), int(sy + 3)), layer="torso")
        torso.dot(int(x), int(sy + 2), "brass", LIGHT)
    if studded:
        studs(p, body, "brass", every=4)
    w.glove("leather-dark")
    return w


@part("armor-leather", "armor-leather-f", slot="armor", pack="armor-player")
def leather(p, fig):
    """Leather armour: boiled-leather panels (Base) over a dark shirt (Trim)."""
    p.dye("base", "leather")
    p.dye("trim", "charcoal")
    _leather_set(p, fig, "base", "trim")


@part("armor-studded", "armor-studded-f", slot="armor", pack="armor-player")
def studded(p, fig):
    """Studded leather: darker boiled leather (Base) set all over with rows of brass rivets, over a shirt (Trim)."""
    p.dye("base", "leather-dark")
    p.dye("trim", "crimson")
    _leather_set(p, fig, "base", "trim", studded=True)


@part("armor-hide", "armor-hide-f", slot="armor", pack="armor-player")
def hide(p, fig):
    """Hide armour: bulky layered hides (Base) laced with thongs, a thick fur collar and fur-topped wraps (Trim), one arm bare."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "leather-tan")
    p.dye("trim", "#8c7c6a", "hair")
    w.legs("leather-dark", grow=0.6)
    w.boots("base", top=0.5, grow=1.1, cuff="trim", sole="leather-dark")
    body = w.top("base", neck="wide", grow=1.4, to=J["hips"][1] - 1.0)
    torso = p["torso"]
    # A second hide laid over the far shoulder, darker, its edge ragged; crossed thongs down the front.
    sy = b.shoulder_y
    cx = b.chest_line()(sy + 4)
    over = body.where(PX > cx - 0.5)
    torso.trim(over, "leather")
    step(torso, over.mask & edge(over.mask, "left top"), -1)
    # The thongs: little crosses down the lacing, a pixel each way.
    for y in range(int(sy + 4), int(J["hips"][1] - 3), 3):
        x = int(b.chest_line()(y)) - 2
        torso.dots([(x, y), (x + 1, y + 1), (x + 2, y)], "leather-dark", DEEP, keep=False)
    w.sleeve("base", side="far", to=0.5, grow=1.0)
    w.belt("leather-dark", "bone")
    sk = w.skirt("base", to=knee_y(w, 0.6), flare=1.6, top=below_belt(w), grow=1.5)
    ragged(p["skirt"], sk, "base", every=3, depth=2)
    step(p["skirt"], sk.mask & (np.abs(IX - int(cx)) % 5 == 0) & (sk.t > 0.3), -1)
    # The fur collar: a thick roll over both shoulders, tufted along its lower edge.
    left, right = b.torso_edges(sy + 0.5, 1.4)
    fur = lathe([(sy - 3.6, left + 3.0, right - 3.0), (sy - 1.2, left - 1.6, right + 1.6), (sy + 2.4, left - 1.2, right + 1.2), (sy + 3.6, left + 1.0, right - 1.0)], front=0.3, roundness=0.9, slope=0.9)
    nk = J["neck"]
    fur = fur.without((PY < sy - 1.0) & (np.abs(PX - nk[0]) < 2.6))
    torso.put(fur, "trim", by=0.04)
    tufts = fur.mask & edge(fur.mask, "bottom") & (IX % 2 == 0)
    torso.erase(tufts)
    step(torso, torso.of("trim") & edge(torso.of("trim"), "bottom"), -1)
    for s in ("far", "near"):
        cap = b.arm_up(s, 0.9, cap=1.3).along(-1, 0.3)
        p["arm_%s_up" % s].put(cap, "trim", by=0.04)
        step(p["arm_%s_up" % s], cap.mask & edge(cap.mask, "bottom"), -1)
    w.bracer("leather", side="near", grow=0.9)
    w.bracer("base", side="far", grow=0.9)


@part("armor-chain-shirt", "armor-chain-shirt-f", slot="armor", pack="armor-player")
def chain_shirt(p, fig):
    """A chain shirt: short-sleeved mail to the hips (Base) with a scalloped hem, over a padded jack whose collar, sleeves and skirt show (Trim)."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "iron")
    p.dye("trim", "navy")
    w.legs("charcoal")
    w.boots("leather", top=0.45, cuff="leather-dark")
    w.top("trim", neck="high", grow=0.7)
    w.sleeve("trim", to=1.0, grow=0.8)
    jack = w.skirt("trim", to=knee_y(w, 0.42), flare=0.9, top=below_belt(w) - 2, grow=1.0)
    w.top("base", neck="round", grow=1.3, to=J["hips"][1] + 0.5)
    w.sleeve("base", to=0.36, grow=1.3, puff=0.4)
    hem = w.skirt("base", to=knee_y(w, 0.2), flare=0.6, top=below_belt(w) - 2, grow=1.4, layer="skirt")
    # The scalloped hem: every third pixel of the mail's last row cut away.
    sk = p["skirt"]
    last = hem.mask & edge(hem.mask, "bottom") & (IX % 3 == 0)
    sk.trim(last, "trim")
    mail(p, "base")
    w.belt("leather", "brass")
    w.bracer("leather", grow=0.9, t0=0.45)
    w.glove("leather-dark")


@part("armor-scale", "armor-scale-f", slot="armor", pack="armor-player")
def scale(p, fig):
    """Scale mail: a coat of small steel scales to the knee (Base), edged with leather and belted, over sleeves (Trim) and leather leggings."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "steel")
    p.dye("trim", "crimson")
    w.legs("leather-dark", grow=0.5)
    w.boots("leather", top=0.45, cuff="leather-dark")
    w.top("trim", neck="round", grow=0.5)
    w.sleeve("trim", to=1.0, grow=0.7)
    w.top("base", neck="round", grow=1.3, to=J["hips"][1] + 0.5)
    w.sleeve("base", to=0.3, grow=1.3, puff=0.5)
    coat = w.skirt("base", to=knee_y(w, 0.95), flare=1.3, top=below_belt(w) - 2, grow=1.4, split=knee_y(w, 0.35), hem="leather")
    scales(p, "base")
    # Leather at the armholes and the collar.
    for s in ("far", "near"):
        up = p["arm_%s_up" % s]
        f = b.arm_up(s, 1.3, cap=0.5).along(0.24, 0.37)
        up.trim(f, "leather")
    torso = p["torso"]
    col = w.collar("leather", height=1.0, grow=1.0)
    w.belt("leather", "brass")
    w.bracer("leather", grow=0.9, t0=0.4)
    w.glove("leather-dark")


@part("armor-chain-mail", "armor-chain-mail-f", slot="armor", pack="armor-player")
def chain_mail(p, fig):
    """Chain mail: a long mail coat to the knee with long sleeves and a split skirt (Base), mail chausses, belted, a padded jack showing at the neck and wrists (Trim)."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "iron")
    p.dye("trim", "oatmeal")
    w.legs("base", grow=0.7)
    w.boots("leather", top=0.5, cuff="leather-dark")
    w.top("trim", neck="high", grow=0.6)
    w.top("base", neck="round", grow=1.3, to=J["hips"][1] + 0.5)
    w.sleeve("base", to=0.9, grow=1.2, puff=0.4)
    w.sleeve("trim", to=1.0, grow=0.7, upper=False)
    for s in ("far", "near"):
        low = p["arm_%s_low" % s]
        low.put(b.arm_low(s, 1.2).along(-1, 0.8), "base")
    coat = w.skirt("base", to=knee_y(w, 0.98), flare=1.4, top=below_belt(w) - 2, grow=1.4, split=knee_y(w, 0.3))
    mail(p, "base")
    step(p["skirt"], coat.mask & edge(coat.mask, "bottom"), -1)
    w.belt("leather", "brass")
    # The sword belt's tongue hanging from the buckle.
    cx = int(np.floor(b.chest_line()(J["hips"][1])))
    p["skirt"].stroke([(cx - 1, int(below_belt(w))), (cx - 1, int(below_belt(w)) + 4)], "leather", BASE, over=True)
    w.glove("leather-dark", cuff=0.0)


@part("armor-plate", "armor-plate-f", slot="armor", pack="armor-player")
def plate(p, fig):
    """Plate armour: a full harness of fitted steel (Base) with rolled rims and a glint on each plate, an arming jacket showing at the joints (Trim)."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "steel")
    p.dye("trim", "crimson")
    sy = b.shoulder_y
    # The arming jacket and hose, which show between the plates.
    w.legs("trim", grow=0.5)
    w.top("trim", neck="high", grow=0.6)
    w.sleeve("trim", to=1.0, grow=0.7)
    torso = p["torso"]

    # The legs: cuisses, poleyns, greaves and sabatons.
    w.cuisse("base", t0=0.08, t1=0.9, grow=1.1)
    w.greave("base", t0=0.1, t1=1.3, grow=0.9, knee="base")
    for s in ("far", "near"):
        foot = p["foot_%s" % s]
        f = b.foot(s, 0.5, 0.5)
        foot.put(f, "base")
        x0, y0, x1, y1 = f.box()
        step(foot, f.mask & (IY == y1 - 1), -2)
        step(foot, f.mask & (IY == y0 + (y1 - y0) // 2), -1)
        up = p["leg_%s_up" % s]
        lit_rim(up, b.thigh(s, 1.1).along(0.08, 0.2), "top")
    side = b.foot_side(J["ankle_near"], 1.0, 0.5, 0.5)
    p["foot_near.side"].put(side, "base")
    x0, y0, x1, y1 = side.box()
    step(p["foot_near.side"], side.mask & (IY == y1 - 1), -2)

    # The breastplate, its waist and the fauld of lames below it.
    breast = w.chest("base", grow=1.5, top=sy - 1.4, to=b.waist_y + 1.0, by=0.08)
    waist = b.torso(1.3).where((PY > b.waist_y + 1.0) & (PY <= J["hips"][1] + 0.5))
    torso.put(waist, "base", by=-0.04)
    step(torso, waist.mask & (IY == int(np.floor(b.waist_y + 3.0))), -1)
    cx = b.chest_line()
    # One bright glint high on the breast, a short one under it, and the engraved border along its lower edge.
    gx, gy = int(cx(sy + 2.5)) + 1, int(sy + 2)
    torso.set(breast.mask & (np.abs(IX - gx) + np.abs(IY - gy) * 2 <= 2), SHINE)
    low = breast.mask & edge(breast.mask, "bottom")
    step(torso, shift(low, 0, -1) & breast.mask, +1)
    gorget = w.collar("base", height=1.6, grow=1.0, by=0.06)
    lit_rim(torso, gorget, "top")
    # The arming jacket's skirt shows a band of the Trim under the fauld, and its cuffs at the elbows.
    w.skirt("trim", to=knee_y(w, 0.36) + 2.0, flare=1.0, top=J["hips"][1] - 0.5, grow=1.4)
    fauld = w.skirt("base", to=knee_y(w, 0.36), flare=0.9, top=J["hips"][1] - 0.5, grow=1.5)
    sk = p["skirt"]
    fx0, fy0, fx1, fy1 = fauld.box()
    for y in range(fy0 + 2, fy1 - 1, 3):
        step(sk, fauld.mask & (IY == y), -1)
        step(sk, fauld.mask & (IY == y + 1), +1)
    step(sk, fauld.mask & edge(fauld.mask, "left right"), -1)
    # The fauld parts down the front ridge: a dark line, not a gap.
    fcx = int(np.floor(cx(J["hips"][1] + 2)))
    step(sk, fauld.mask & (IX == fcx) & (IY > fy0 + 1), -2)

    # The arms: wide pauldrons of two lames, rerebraces, couters with their lames, vambraces and gauntlets.
    for s in ("far", "near"):
        up, low, hand = p["arm_%s_up" % s], p["arm_%s_low" % s], p["hand_%s" % s]
        rere = b.arm_up(s, 0.9).along(0.5, 0.86)
        up.put(rere, "base")
        rim(up, rere, "bottom", -1)
        w.pauldron("base", side=s, size=2.2, drop=0.5, layers=2)
        pf = b.arm_up(s, 0.6, cap=2.2).along(-1, 0.5)
        lit_rim(up, pf, "top")
        vam = b.arm_low(s, 1.0).along(0.26, 0.96)
        low.put(vam, "base", by=0.04)
        rim(low, vam, "bottom", -1)
        e = J["elbow_" + s]
        couter = ball((e[0], e[1] + 0.6), b.r["elbow"] * (0.93 if s == "far" else 1.0) + 1.5)
        low.put(couter, "base", by=0.08)
        step(low, couter.mask & edge(couter.mask, "bottom"), -1)
        g = b.fist(s, 0.7)
        hand.put(g, "base")
        cy = b.fist_centre(s)[1]
        step(hand, g.mask & (IY == int(np.floor(cy + 0.8))), -1)
        cuffm = b.arm_low(s, 1.5).along(0.86, 1.5)
        low.put(cuffm, "base", by=0.06)
        lit_rim(low, cuffm, "top")
    # Rivets where the pauldrons hang.
    left, right = b.torso_edges(sy + 1.0, 1.5)
    torso.dot(int(left) + 3, int(sy), "base", SHINE)
    torso.dot(int(right) - 3, int(sy), "base", SHINE)
    w.belt("leather-dark", "brass", y=J["hips"][1] - 0.5, height=1)


@part("armor-mage-robes", "armor-mage-robes-f", slot="armor", pack="armor-player")
def mage_robes(p, fig):
    """A mage's robe to the ankle (Base) with wide bell sleeves, two bands of patterned trim at the hem and cuffs and a knotted sash (Trim), soft shoes."""
    w = Wear(p, fig)
    b, J = w.b, w.J
    p.dye("base", "#1f7f86")
    p.dye("trim", "#c9a544")
    w.legs("base", grow=0.4)
    w.shoes("leather-pale", sole="leather")
    w.top("linen", neck="round", grow=0.4)
    body = w.top("base", neck="v", grow=1.1, to=J["hips"][1] + 0.5)
    torso = p["torso"]
    # The collar's edge: a band of trim down each side of the V.
    step(torso, body.mask & edge(body.mask, "top") & (PY > b.shoulder_y - 1.0), +1)
    w.sleeve("base", to=0.5, grow=1.0, puff=0.4)
    for s in ("far", "near"):
        # A bell sleeve: it widens from the elbow and hangs open past the wrist.
        low = p["arm_%s_low" % s]
        e, wr = J["elbow_" + s], J["wrist_" + s]
        k = 0.93 if s == "far" else 1.0
        end = (wr[0] + (wr[0] - e[0]) * 0.1, wr[1] + (wr[1] - e[1]) * 0.1)
        f = limb(e, end, [(0.0, b.r["elbow"] * k + 1.0), (0.35, b.r["fore"] * k + 1.6), (1.0, b.r["wrist"] * k + 3.6)], round_end=False)
        low.put(f, "base")
        band = f.along(0.7, 0.86)
        low.trim(band, "trim")
        step(low, band.mask & ((IX + IY) % 2 == 0) & edge(band.mask, "top"), +1)
        # The sleeve's mouth: the lining in shade, and the long point of the bell hanging under the wrist.
        step(low, f.along(0.93, 1.5).mask, -2)
        r = b.r["wrist"] * k + 3.4
        drop = poly([(end[0] - r, end[1] - 2.0), (end[0] + r * 0.2, end[1] - 1.0), (end[0] - r * 0.55, end[1] + 5.5)], light=0.5)
        low.put(drop, "base")
        step(low, drop.mask & edge(drop.mask, "bottom right"), -1)
    hem_y = ankle_y(w, 0.93)
    flare = 3.2 if not fig.male else 2.6
    robe = w.skirt("base", to=hem_y, flare=flare, top=below_belt(w) - 2, grow=1.2, back=hem_back(w, hem_y, flare, 1.2))
    sk = p["skirt"]
    w.folds(robe, sk, every=4, depth=-0.2, start=0.22)
    # Two bands at the hem, the upper one carrying a little repeated motif.
    x0, y0, x1, y1 = robe.box()
    sk.trim(robe.mask & (IY >= y1 - 2) & (IY < y1 - 1), "trim")
    band = robe.mask & (IY >= y1 - 6) & (IY < y1 - 4)
    sk.trim(band, "trim")
    step(sk, band & (IY == y1 - 6) & (IX % 3 == 0), +1)
    step(sk, band & (IY == y1 - 5) & (IX % 3 == 1), -1)
    step(sk, robe.mask & (IY == y1 - 1), -1)
    # The sash, knotted at the near hip with its ends hanging.
    w.belt("trim", None, height=2)
    hp = J["hips"]
    left, right = b.torso_edges(hp[1] + 0.5, 1.2)
    kx, ky = int(left) + 3, int(below_belt(w)) - 1
    sk.put(box(kx, ky, kx + 2, ky + 2, light=0.7), "trim")
    sk.put(box(kx - 1, ky + 2, kx, ky + 8, light=0.55), "trim")
    sk.put(box(kx + 1, ky + 2, kx + 2, ky + 6, light=0.62), "trim")
