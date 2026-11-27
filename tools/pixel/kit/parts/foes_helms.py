"""
The enemies' helms and hoods (batch F): drawn once on the grown head like any helm, in the hair's
slot. A closed helm covers the whole head and whatever beard is under it (shell()), so only the
helm's own eyes show: an ember through a crack, red glass, two red points in a wolf's mask.
"""

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, grow, lathe, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .armor_player import IX, IY, step
from .foes import HOLLOW, crack
from .hair import cap, mass
from .helms import OPEN, brim, dome, rim, under_hair

np = canvas.np

#: The thralls' steel (what the cards call black: a deep bruise-plum) and its wine-red trim.
THRALL = "#40355c"
WINE = "#b02644"
#: Old iron, the Hollowed's and Varkhul's.
HUSK_IRON = "#726a78"
RUST = "#b05a2c"


def shell(head, by=1):
    """A closed helm's mask: the whole head and a pixel more all round, down past the chin."""
    m = grow(head.mask(), by)
    # Square the jaw off: a helm doesn't taper to a chin.
    for y in range(-4, 2):
        m[canvas.OY + y, canvas.OX - 6:canvas.OX + 6] = True
    return m


def closed(L, head, material, by=0.0):
    m = shell(head)
    L.put(mass(m, centre=(-1.5, -8.0), rx=10.0, ry=10.5), material, by=by)
    L.set(m & edge(m, "bottom"), SHADOW)
    return m


# --- the Hollowed's ---------------------------------------------------------------------------------

@part("helm-hollowed-kettle", slot="helm", pack="helm-foe")
def hollowed_kettle(p, head):
    """A rusted, dented iron kettle helm (Base), its wide brim sitting low over the sockets."""
    L = p["head"]
    p.dye("base", HUSK_IRON, "metal")
    p.colour("rust", RUST, "metal")
    bowl = lathe([(-17, -4, 2), (-16, -7, 4.5), (-13, -8.5, 6), (-10.9, -8.5, 6)], front=0.3, roundness=0.95, slope=0.9)
    L.put(bowl, "base")
    # The dent in the crown, and rust running down from it and along the brim.
    L.erase(box(0, -17, 2, -16).mask)
    L.shade(ball((-0.5, -15.0), 2.2).mask & bowl.mask, -0.26)
    L.trim(box(-6, -15, -4, -12).mask & bowl.mask, "rust")
    L.trim(box(3, -14, 5, -12).mask & bowl.mask, "rust")
    L.stroke([(-3, -16), (-2, -16)], "base", SHINE, over=True)
    b = brim(L, -11, -11, 9, "base", thick=2, droop=1, by=-0.06)
    L.trim(b & (IX >= -9) & (IX < -6), "rust")
    L.trim(b & (IX >= 1) & (IX < 3), "rust")
    # A bite out of the brim at the front.
    L.erase(box(6, -10, 8, -9).mask)


@part("helm-hollowed-hood", slot="helm", pack="helm-foe")
def hollowed_hood(p, head):
    """A hexer's deep ragged hood (Base), pulled so far forward the face is a dark hollow with two ember points, only the jaw showing."""
    L = p["head"]
    p.dye("base", "#5c4a5a")
    p.colour("hollow", HOLLOW)
    # The hood's fall onto the shoulders, ragged, and its point trailing back.
    fall = lathe([(-6, -9.5, -2), (-2, -10, -2), (1, -9.5, -1), (4, -8.5, 0)], front=0.2, roundness=0.8)
    L.put(fall, "base", by=-0.1)
    L.erase(fall.mask & edge(fall.mask, "bottom") & (IX % 2 == 0))
    L.put(poly([(-7, -15), (-13, -11), (-8, -6)], light=0.5), "base")
    front = {-15: 3, -14: 6, -13: 8, -12: 8, -11: 8, -10: 8, -9: 8, -8: 8, -7: 7, -6: 7, -5: 6, -4: -2, -3: -3}
    m = cap(head, front, nape=-3, puff=2, top=2, ear=False)
    L.put(mass(m, centre=(-2.0, -9.5), rx=11.0, ry=9.5), "base")
    # The opening: dark inside, the hood's edge lit over it and coming down the far side of the face.
    inside = m & (PY > -11) & (PY < -4) & (PX > -1) & shift(m, -1, 0) & shift(m, 0, 1)
    inside &= ~((IY == -5) & (IX > 4))
    L.put(inside, "hollow", tone=DEEP)
    L.put(inside & (IY >= -6), "hollow", tone=SHADOW)
    over = m & shift(inside, 0, -1) & ~inside
    L.set(over, LIGHT)
    L.set(m & edge(m, "bottom") & ~inside, SHADOW)
    L.stroke([(-4, -15), (-8, -11), (-9, -6)], "base", SHADOW, over=True)
    L.stroke([(-2, -16), (2, -15)], "base", LIGHT, over=True)
    # The two points of light.
    L.dot(1, -7, "ember-glow", LIGHT)
    L.dot(2, -7, "ember-glow", SHINE)
    L.dot(5, -7, "ember-glow", SHINE)
    # The hem of the opening hangs in a couple of threads over the jaw.
    L.dot(0, -4, "base", SHADOW, keep=False)
    L.dot(3, -4, "base", SHADOW, keep=False)


@part("helm-sapper-goggles", slot="helm", pack="helm-foe")
def sapper_goggles(p, head):
    """A battered leather cap with ear flaps (Base), cracked brass goggles (Trim) pushed up on the brow."""
    L = p["head"]
    p.dye("base", "#6a4a34", "leather")
    p.dye("trim", "brass")
    m = dome(L, head, "base", front={-11: 6, -10: 5, -9: -2, -8: -2, -7: -2, -6: -2, -5: -3, -4: -3, -3: -3}, nape=-3, top=1)
    L.set(edge(m, "bottom right") & m, SHADOW)
    L.stroke([(-1, -15), (-3, -11), (-4, -4)], "base", SHADOW, over=True)
    L.stroke([(-6, -13), (-7, -10)], "base", LIGHT, over=True)
    # The goggles' strap round the cap, then the two lenses on the brow, one cracked.
    for x in range(-8, 6):
        L.dot(x, -11, "leather-dark", SHADOW, keep=False)
    for x0 in (-1, 3):
        g = box(x0, -13, x0 + 3, -10, light=0.7)
        L.put(g, "trim")
        L.set(g.mask & edge(g.mask, "bottom"), SHADOW)
        L.dot(x0 + 1, -12, "cove-blue", SHINE)
        L.dot(x0 + 1, -11, "cove-blue", LIGHT if x0 < 0 else DEEP)
    L.dot(2, -12, "trim", SHADOW, keep=False)


@part("helm-sapper-faceplate", slot="helm", pack="helm-foe")
def sapper_faceplate(p, head):
    """The sapper chief's mask: a cracked iron faceplate (Trim) riveted to a leather hood (Base), ember light in its eye slits and its cracks."""
    L = p["head"]
    p.dye("base", "#5e3f30", "leather")
    p.dye("trim", HUSK_IRON, "metal")
    m = shell(head)
    L.put(mass(m, centre=(-1.5, -8.0), rx=10.0, ry=10.5), "base")
    L.set(m & edge(m, "bottom"), SHADOW)
    L.stroke([(-3, -15), (-5, -10), (-5, -2)], "base", SHADOW, over=True)
    # The plate: the whole face, brow to chin, standing a pixel proud.
    plate = (m & (PX > -2) & (PY > -12)) | (grow(head.mask(), 1) & (PX > 4) & (PY > -11) & (PY < -1))
    f = mass(plate, centre=(1.5, -6.0), rx=8.0, ry=9.0)
    L.put(f, "trim", by=0.04)
    L.set(plate & edge(plate, "left"), DEEP)
    L.set(plate & edge(plate, "top"), LIGHT)
    L.set(plate & edge(plate, "bottom"), SHADOW)
    # The slits and the crack, lit from inside; a rivet at each corner.
    for x in (0, 1, 2):
        L.dot(x, -7, "ember-glow", LIGHT if x != 1 else SHINE)
    for x in (4, 5):
        L.dot(x, -7, "ember-glow", LIGHT if x != 4 else SHINE)
    crack(L, [(3, -11), (2, -9), (3, -8)], "ember-glow", "trim", hot=False)
    crack(L, [(2, -4), (3, -2), (2, 0)], "ember-glow", "trim", hot=False)
    for x, y in ((-1, -11), (-1, 0), (5, -10)):
        L.dot(x, y, "trim", SHINE)
    # Breathing holes.
    L.dot(4, -4, "trim", DEEP, keep=False)
    L.dot(4, -2, "trim", DEEP, keep=False)


# --- the living's -----------------------------------------------------------------------------------

@part("helm-bandit-hood", slot="helm", pack="helm-foe")
def bandit_hood(p, head):
    """A bandit's ragged brown hood worn up (Base) and a dirty scarf (Trim) pulled over the nose: only the eyes show."""
    L = p["head"]
    p.dye("base", "#74512f")
    p.dye("trim", "#a8804e")
    # The scarf first: over the nose and mouth, round the jaw and down the neck.
    scarf = (grow(head.mask(), 1) & (PY > -5) & (PX > -5)) | box(-4, 0, 5, 3).mask
    L.put(mass(scarf, centre=(1.0, -2.0), rx=7.5, ry=6.0), "trim")
    L.set(scarf & edge(scarf, "top") & (PX > -2), LIGHT)
    L.stroke([(0, -3), (3, -2), (5, -3)], "trim", SHADOW, over=True)
    L.stroke([(-1, 0), (2, 1)], "trim", SHADOW, over=True)
    L.set(scarf & edge(scarf, "bottom"), SHADOW)
    # The hood: its point trailing back, its fall on the shoulders, its edge ragged over the brow.
    L.put(poly([(-7, -14), (-12.5, -11.5), (-8, -7)], light=0.5), "base")
    fall = lathe([(-6, -9, -2), (-2, -9.5, -3), (1, -9, -3), (3, -8, -2)], front=0.2, roundness=0.8)
    L.put(fall, "base", by=-0.08)
    L.erase(fall.mask & edge(fall.mask, "bottom") & (IX % 2 == 0))
    m = cap(head, {-12: 6, -11: 6, -10: 6, -9: -1, -8: -2, -7: -2, -6: -2, -5: -3, -4: -4}, nape=-4, puff=2, top=2, ear=False)
    L.put(mass(m, centre=(-2.0, -9.5), rx=10.0, ry=9.5), "base")
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m & (PX > -1), SHADOW)
    L.erase(box(2, -10, 3, -9).mask)
    L.erase(box(5, -10, 7, -9).mask)
    L.stroke([(-5, -15), (-8, -11), (-9, -6)], "base", SHADOW, over=True)
    L.stroke([(-2, -15), (2, -14)], "base", LIGHT, over=True)
    # A patch sewn on the hood.
    patch = box(-6, -12, -3, -9).mask & m
    L.trim(patch, "trim", by=-0.1)


@part("helm-gilded", slot="helm", pack="helm-foe")
def gilded(p, head):
    """A Gilded knight's helm: an open-faced steel bowl (Base) with a cheek plate and a flared neck guard, a narrow gold band (Trim) round the brow, no plume."""
    L = p["head"]
    p.dye("base", "steel")
    p.dye("trim", "gold")
    under_hair(L, head)
    # The neck guard, flaring out behind.
    L.put(poly([(-9, -6), (-3, -6), (-4, -2), (-11, -3)], light=0.5), "base")
    m = dome(L, head, "base", front={-11: 6, -10: 6, -9: -1, -8: -1, -7: -2, -6: -2, -5: -2, -4: -3}, nape=-4, top=2)
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m, SHADOW)
    band = m & ((IY == -11) | (IY == -10))
    L.put(band, "trim", light=0.66)
    L.set(band & (IY == -10), SHADOW)
    L.dot(2, -11, "trim", SHINE)
    # A low comb along the crown and the glint beside it.
    L.stroke([(3, -15), (-3, -16), (-8, -13)], "base", LIGHT, over=True)
    L.stroke([(-5, -14), (-5, -13)], "base", SHINE, over=True)
    L.dot(-3, -6, "trim", LIGHT)


@part("helm-bronze-crest", slot="helm", pack="helm-foe")
def bronze_crest(p, head):
    """An ancient bronze helm (Base) with cheek guards and a tall horsehair crest (Trim), all faded and greyed as if not quite here."""
    L = p["head"]
    p.dye("base", "#a48d6c", "metal")
    p.dye("trim", "#a8706c", "hair")
    # The crest: a tall comb from the brow over the crown and down the back.
    comb = poly([(5.5, -14.5), (4, -20.5), (-4, -22), (-10.5, -18), (-12.5, -9), (-11, -4), (-8.5, -5), (-8, -13), (-3, -16), (2, -15.5)], light=0.6)
    L.put(comb, "trim")
    for x in range(-10, 5, 3):
        L.set(comb.mask & (IX == x) & ~edge(comb.mask, "top"), SHADOW)
    L.set(comb.mask & edge(comb.mask, "top"), LIGHT)
    m = dome(L, head, "base", front={-11: 6, -10: 6, -9: 0, -8: -1, -7: -1, -6: -1, -5: -1, -4: -1, -3: -1, -2: -2}, nape=-2, top=1)
    L.set(edge(m, "right") & m & (PY > -10), DEEP)
    L.set(edge(m, "bottom") & m, SHADOW)
    # The crest's holder along the crown, the brow's raised edge, and the cheek guard's rim.
    L.stroke([(4, -14), (-2, -15), (-7, -13)], "base", SHADOW, over=True)
    for x in range(-2, 7):
        L.dot(x, -10, "base", LIGHT, keep=False)
    L.stroke([(-5, -13), (-5, -11)], "base", SHINE, over=True)
    L.stroke([(-3, -8), (-3, -3)], "base", SHADOW, over=True)


# --- the thrall-knights' and Varkhul's ------------------------------------------------------------

def _thrall(p):
    p.dye("base", THRALL, "metal")
    p.dye("trim", WINE, "metal")


@part("helm-mordain-beak", slot="helm", pack="helm-foe")
def mordain_beak(p, head):
    """Mordain's closed helm (Base) drawn out into a long curved carrion-bird's beak, edged in wine red (Trim), with round red-glass eyepieces."""
    L = p["head"]
    _thrall(p)
    m = closed(L, head, "base")
    # The beak: long, hooked down at the tip.
    beak = poly([(3, -9.5), (9, -7.5), (14, -3.5), (14.5, 0.5), (12.5, -1.5), (8, -2.5), (4, -1.5)], light=0.62)
    L.put(beak, "base")
    L.set(beak.mask & edge(beak.mask, "top"), LIGHT)
    L.set(beak.mask & edge(beak.mask, "bottom"), DEEP)
    L.stroke([(5, -5), (12, -3)], "trim", BASE, over=True)
    # The trim: a ridge over the crown and the edge at the neck.
    L.stroke([(4, -14), (-2, -16), (-8, -12), (-9, -5)], "trim", BASE, over=True)
    L.put(m & edge(m, "bottom"), "trim", tone=SHADOW)
    # The eyepiece: a round of red glass in a wine rim, a glint on it.
    eye = ball((1.5, -6.5), 2.3)
    L.put(eye, "trim", light=0.5)
    L.put(ball((1.5, -6.5), 1.3), "gem-red", tone=BASE)
    L.dot(1, -7, "gem-red", SHINE)
    L.dot(5, -7, "gem-red", LIGHT)
    L.stroke([(-5, -13), (-6, -10)], "base", SHINE, over=True)


@part("helm-vesk-wolf", slot="helm", pack="helm-foe")
def vesk_wolf(p, head):
    """Vesk's closed helm (Base) shaped as a snarling wolf's head: pricked ears, the snout its visor, bared steel teeth, two red points in the eye slits, wine-red trim (Trim)."""
    L = p["head"]
    _thrall(p)
    # The ears, pricked and swept back.
    for x0 in (-7.0, -1.5):
        ear = poly([(x0, -13.5), (x0 - 1.5, -20.5), (x0 + 4.0, -14.5)], light=0.62)
        L.put(ear, "base")
        L.set(ear.mask & edge(ear.mask, "right"), SHADOW)
    m = closed(L, head, "base")
    # The snout: a blunt wedge, its upper jaw over a row of teeth, the lower jaw dropped under it.
    snout = poly([(3, -8.5), (10.5, -6.5), (11.5, -3.5), (4, -3.0)], light=0.66)
    L.put(snout, "base")
    L.set(snout.mask & edge(snout.mask, "top"), LIGHT)
    jaw = poly([(3, -1.5), (9.5, -1.5), (8.5, 1.0), (3, 1.0)], light=0.45)
    L.put(jaw, "base")
    for x in range(5, 11):
        L.dot(x, -3, "silver", SHINE if x % 2 else SHADOW, keep=False)
    for x in range(4, 10):
        L.dot(x, -2, "base", LINE, keep=False)
    L.dot(11, -6, "base", DEEP, keep=False)
    # The brow, drawn down in a scowl, and the red points under it.
    L.stroke([(-2, -10), (2, -9), (5, -8)], "trim", BASE, over=True)
    L.dot(0, -8, "base", DEEP, keep=False)
    L.dot(1, -8, "gem-red", SHINE)
    L.dot(2, -8, "gem-red", LIGHT)
    L.dot(5, -7, "gem-red", SHINE)
    L.stroke([(-4, -13), (-8, -9), (-8, -3)], "trim", BASE, over=True)
    L.put(m & edge(m, "bottom") & (PX < 3), "trim", tone=SHADOW)
    L.stroke([(-4, -11), (-4, -9)], "base", SHINE, over=True)


@part("helm-vreya-crown", slot="helm", pack="helm-foe")
def vreya_crown(p, head):
    """Vreya's open-faced helm (Base) edged in wine red (Trim) and crowned with a ring of tall sharp points; her hair falls behind it."""
    L = p["head"]
    _thrall(p)
    L.put(limb((-7, -5), (-10.5, 4), [(0, 2.2), (1, 1.0)]), "hair", by=-0.06)
    # The points: tallest over the brow, shorter round the back.
    for x0, tall in ((-9.0, 5.0), (-5.0, 7.0), (-1.0, 8.5), (3.0, 7.0)):
        spike = poly([(x0, -13.0), (x0 + 1.5, -13.0 - tall), (x0 + 3.0, -13.0)], light=0.74)
        L.put(spike, "base")
        L.set(spike.mask & edge(spike.mask, "right"), SHADOW)
        L.dot(int(x0 + 1), int(-13.0 - tall), "base", SHINE)
    m = dome(L, head, "base", front={-11: 6, -10: 6, -9: 0, -8: -1, -7: -1, -6: -1, -5: -1, -4: -2, -3: -2, -2: -3}, nape=-2, top=1)
    L.set(edge(m, "bottom") & m, SHADOW)
    # Wine red along the face's edge and in a band under the points.
    L.put(edge(m, "right") & m & (PY > -10), "trim", tone=BASE)
    band = m & (IY == -12)
    L.put(band, "trim", tone=BASE)
    L.put(m & (IY == -10) & (PX > -1), "trim", tone=SHADOW)
    L.stroke([(-5, -11), (-5, -8)], "base", SHINE, over=True)


@part("helm-varkhul", slot="helm", pack="helm-foe")
def varkhul(p, head):
    """Varkhul's closed great helm of old slate iron (Base), ash-grey at its edges (Trim), the visor cracked down the middle and a single ember eye burning through the crack."""
    L = p["head"]
    p.dye("base", "#5a5468", "metal")
    p.dye("trim", "#a39ca4", "metal")
    m = shell(head)
    # A great helm: flat-topped, straight-sided.
    for y in range(-16, -11):
        m[canvas.OY + y, canvas.OX - 7:canvas.OX + 6] = True
    m[canvas.OY - 16, canvas.OX - 7] = False
    m[canvas.OY - 16, canvas.OX + 5] = False
    L.put(mass(m, centre=(-1.5, -8.0), rx=10.5, ry=11.5), "base")
    L.put(m & edge(m, "top"), "trim", tone=LIGHT)
    L.put(m & edge(m, "bottom"), "trim", tone=SHADOW)
    # The brow band and the bar down the face make the visor's cross; the sights are dark slits.
    L.put(m & (IY == -9) & (PX > -3), "trim", tone=BASE)
    for x in (-1, 0, 1, 5):
        L.dot(x, -7, "base", LINE, keep=False)
    # The crack down the middle and the eye in it.
    crack(L, [(3, -15), (2, -11), (3, -9)], "ember-glow", None, hot=False)
    crack(L, [(3, -5), (4, -2), (3, 1)], "ember-glow", None, hot=False)
    for x, y, tone in ((2, -8, BASE), (4, -8, BASE), (2, -6, BASE), (4, -6, BASE), (2, -7, LIGHT), (4, -7, LIGHT), (3, -8, LIGHT), (3, -6, LIGHT)):
        L.dot(x, y, "ember-glow", tone, keep=False)
    L.dot(3, -7, "ember-glow", SHINE)
    # Rivets down the back seam, and a row of breaths.
    L.stroke([(-5, -15), (-5, -1)], "base", SHADOW, over=True)
    for y in (-13, -9, -5):
        L.dot(-6, y, "trim", LIGHT, keep=False)
    for y in (-4, -2):
        L.dot(0, y, "base", LINE, keep=False)


@part("helm-vorlaith", slot="helm", pack="helm-foe")
def vorlaith(p, head):
    """Vorlaith's crown: broken clock-hands of old iron (Base) and brass (Trim), of every size, pointing every way."""
    L = p["head"]
    p.dye("base", "#6a6478", "metal")
    p.dye("trim", "brass")
    # The hands behind the band first: the long ones, each with its arrowhead.
    hands = (
        ((-6, -12), (-11, -19), "base", 2), ((-3, -13), (-4, -23), "trim", 2), ((1, -13), (4, -20), "base", 2),
        ((4, -12), (9, -16), "trim", 1), ((-7, -11), (-13, -13), "trim", 1), ((-1, -13), (-1, -18), "base", 1), ((-5, -13), (-7, -17), "trim", 1),
    )
    for a, b, material, wide in hands:
        L.put(canvas.line([a, b], wide), material, light=0.62)
        if wide > 1:
            head_at = ball((b[0] + 0.5, b[1] + 0.5), 1.8)
            L.put(head_at, material, by=0.1)
    L.dot(-4, -23, "trim", SHINE)
    L.dot(9, -16, "trim", SHINE)
    # The band they're set in, round the skull above the brow.
    for x in range(-8, 6):
        y = -12 if x > -6 else -11
        L.dot(x, y, "trim", LIGHT if x in (-3, 1) else BASE, keep=False)
        L.dot(x, y + 1, "base", SHADOW, keep=False)
