"""
The weapons of the realm and of its enemies (phase two, batch W): what the later acts' soldiers,
knights, Hollowed, cultists and bosses hold in the near hand, and the shields, lanterns and other
things in the far one.

Each lies as its painted one does (held.spec), so every clip swings it the same. Two were never
painted and have no measurement in held.json: the Black Box floats over the near hand, placed here;
Brannock's shield of forty-two names lies as his plain one does.

A blade here is given more body than its painted line and a drawn glint, so it still reads when a
swing turns it; dark blades (the cultists', Varkhul's, Vesk's, Vreya's) are a dusk violet-grey,
never black.
"""

import math

from .. import canvas
from ..canvas import PX, PY, Form, ball, box, edge, lathe, limb, poly, slab
from ..held import blade, hilt, kite_shield, round_shield, shaft, spec
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .weapons import _axe, _pole, _sword

np = canvas.np


# ---------------------------------------------------------------------------------------------
# The batch's own helpers.

def _layer(p):
    return p["weapon" if p.definition.slot == "weapon" else "offhand"]


def _px(v):
    return int(math.floor(v[0])), int(math.floor(v[1]))


def _along(s):
    return PX * s.d[0] + PY * s.d[1]


def _across(s):
    return PX * s.n[0] + PY * s.n[1]


def _up(s):
    """Which way across a line looks up the screen: the sign of the lit face."""
    return -1.0 if s.n[1] > 0 else 1.0


def _glint(L, s, material, spans, tone=SHINE, least=0.15):
    """A drawn glint on a blade's lit face, between places along it: what makes a thin blade read in a swing."""
    lit = L.of(material) & (_across(s) * _up(s) > least)
    a = _along(s)
    for a0, a1 in spans:
        L.set(lit & (a >= a0) & (a <= a1), tone)


def _under(L, s, material, tone=SHADOW, from_=0.0):
    """The face of a blade turned from the light, a tone down, so its two faces part clearly."""
    L.set(L.of(material) & (_across(s) * _up(s) < -0.15) & (_along(s) >= from_), tone)


def _colours(p):
    """The batch's own metals: dusk iron for the dark blades, old pitted steel and its rust, faded bronze."""
    p.colour("dusk-iron", "#6a6488", "metal")
    p.colour("old-steel", "#838894", "metal")
    p.colour("rust", "#a4532f", "leather")
    p.colour("old-bronze", "#a08660", "metal")


def _rust(L, s, places, material="rust"):
    """Patches of rust laid on a blade, lit as the steel under them."""
    for a, c, r in places:
        L.trim(ball(s.at(a, c), r), material)


def _leaf(L, s, base, length, half, material="steel", waist=0.42):
    """A spear's head: a leaf from `base` along the line, its widest `waist` of the way up, with a lit ridge."""
    L.put(poly([s.at(base, -half * 0.45), s.at(base + length * waist, -half), s.at(base + length, 0),
                s.at(base + length * waist, half), s.at(base, half * 0.45)], light=0.6), material)
    m = L.of(material) & (_along(s) >= base - 0.5)
    c = _across(s)
    L.set(m & (c * _up(s) > 0), LIGHT)
    L.set(m & (np.abs(c) < 0.55), SHINE)


def _crescent(L, s, at, reach, spread, material="steel", sign=1.0, horn=1.2):
    """A halberd's blade: a crescent on one side of the haft, horned top and bottom, its edge bright."""
    r = reach * sign
    L.put(poly([s.at(at - 1.8, 0.5 * sign), s.at(at - spread / 2, r - horn * sign), s.at(at - spread / 4, r),
                s.at(at + spread / 4, r), s.at(at + spread / 2, r - horn * sign), s.at(at + 1.8, 0.5 * sign)], light=0.6), material)
    _bitten(L, s, material, reach, sign, 1.6)


def _bitten(L, s, material, reach, sign=1.0, edge_width=1.8):
    """An axe's head shaded from its eye to its edge: dark at the haft, brightening out to a bright ground edge."""
    m = L.of(material)
    c = _across(s) * sign
    L.set(m & (c <= reach * 0.3), SHADOW)
    L.set(m & (c > reach * 0.3) & (c <= reach * 0.62), BASE)
    L.set(m & (c > reach * 0.62) & (c <= reach - edge_width), LIGHT)
    L.set(m & (c > reach - edge_width), SHINE)


def _collar(L, s, a0, a1, material="iron", width=1.4):
    L.put(limb(s.at(a0), s.at(a1), width, round_start=False, round_end=False), material)


def _sun(L, c, r, material="gold", rays=8, ray=2.4, tone=None):
    """A sun: a disc and short rays round it, laid on a shield's face."""
    for i in range(rays):
        a = 2 * math.pi * i / rays
        outer = r + (ray if i % 2 == 0 else ray * 0.6)
        wide = 0.5 * r
        tip = (c[0] + math.cos(a) * outer, c[1] + math.sin(a) * outer)
        ray_form = poly([(c[0] - math.sin(a) * wide, c[1] + math.cos(a) * wide), tip, (c[0] + math.sin(a) * wide, c[1] - math.cos(a) * wide)], light=0.55)
        L.put(ray_form, material, tone=BASE if tone is None else tone)
    L.put(ball(c, r), material, tone=LIGHT if tone is None else tone)
    L.put(ball((c[0] - r * 0.3, c[1] - r * 0.3), r * 0.4), material, tone=SHINE if tone is None else tone)


def _centre(pid, on, like=None):
    s = spec(pid, on, like)
    return ((s.tip[0] + s.butt[0]) / 2.0, (s.tip[1] + s.butt[1]) / 2.0), on.held


def _dots(L, s, places, material, tone, keep=False):
    for a, c in places:
        x, y = _px(s.at(a, c))
        L.dot(x, y, material, tone, keep=keep)


# ---------------------------------------------------------------------------------------------
# Swords and daggers.

@part("weapon-hollowed-sword", slot="weapon", pack="weapon-realm")
def hollowed_sword(p, on):
    """A Hollowed footman's longsword: long, pitted, rust-eaten and notched along its edge."""
    _colours(p)
    L, s = _sword(p, on, width=4.0, guard=4.4, grip=6.5, pommel=1.4, steel="old-steel", fittings="iron", point=6.0, guard_thick=1.0)
    n = s.length
    _under(L, s, "old-steel", from_=4.0)
    for a in (n * 0.34, n * 0.62):
        L.erase(ball(s.at(a, -2.0 * _up(s)), 1.05))
    L.erase(ball(s.at(n * 0.8, 2.0 * _up(s)), 0.9))
    _rust(L, s, [(n * 0.18, 1.0, 1.5), (n * 0.47, -1.0, 1.5), (n * 0.6, 1.4, 1.1), (n * 0.76, 0.6, 1.6)])
    _glint(L, s, "old-steel", [(n * 0.27, n * 0.4)], tone=SHINE, least=0.9)


@part("weapon-practice-sword", slot="weapon", pack="weapon-realm")
def practice_sword(p, on):
    """A wooden practice sword: a blunt lath of pale wood, a wooden cross and a cord-bound grip."""
    L, s = _sword(p, on, width=3.6, guard=3.8, grip=6.0, pommel=1.2, steel="wood-pale", fittings="wood", point=3.0, guard_thick=1.0, grip_material="leather")
    _under(L, s, "wood-pale", from_=4.0)
    # The grain: one dark line along the flat, broken, and the dents of a hundred bouts.
    n = s.length
    for a0, a1 in ((8, n * 0.42), (n * 0.5, n * 0.8)):
        L.stroke([_px(s.at(a0, -0.2)), _px(s.at(a1, -0.2))], "wood-pale", BASE, over=True)
    _dots(L, s, [(n * 0.3, 1.2), (n * 0.66, 1.0)], "wood-pale", DEEP)


def _corwin(p, on):
    L, s = _sword(p, on, width=3.4, guard=4.8, grip=6.0, pommel=None, fittings="gold", point=6.0, guard_thick=1.0, grip_material="leather-red", wrap="gold")
    n = s.length
    _under(L, s, "steel", from_=4.5)
    _glint(L, s, "steel", [(n * 0.2, n * 0.42), (n * 0.62, n * 0.72)])
    # The sun on the pommel: a gold disc with rays, and the cross's ends turned toward the blade.
    c = s.at(-8.2)
    L.put(ball(c, 2.3), "gold", by=0.06)
    for i in range(4):
        t = math.radians(45 + 90 * i)
        L.dot(int(math.floor(c[0] + math.cos(t) * 3.0)), int(math.floor(c[1] + math.sin(t) * 3.0)), "gold", BASE, keep=False)
    for side in (-1, 1):
        L.put(limb(s.at(3.0, side * 4.4), s.at(4.8, side * 5.6), 0.8), "gold")
    x, y = _px(s.at(3.0))
    L.dot(x, y, "flame", SHINE)
    return L, s


@part("weapon-corwin-kit", slot="weapon", pack="weapon-realm")
def corwin_sword(p, on):
    """Sir Corwin's longsword: bright steel, a gold cross and a sun for a pommel."""
    _corwin(p, on)


@part("weapon-corwin-sword", slot="weapon", pack="weapon-realm")
def corwin_sword_davin(p, on):
    """Sir Corwin's sword in Davin's hand: the same blade, too long for the boy who carries it."""
    _corwin(p, on)


@part("weapon-gilded-kit", slot="weapon", pack="weapon-realm")
def gilded_sword(p, on):
    """A Gilded knight's longsword: plain, straight and well kept, its cross and pommel gilt."""
    L, s = _sword(p, on, width=3.2, guard=4.2, grip=6.0, pommel=1.4, fittings="gold", point=5.5, guard_thick=1.0, grip_material="leather-dark")
    n = s.length
    _under(L, s, "steel", from_=4.5)
    _glint(L, s, "steel", [(n * 0.24, n * 0.44), (n * 0.66, n * 0.74)])


@part("weapon-kael-rapier", slot="weapon", pack="weapon-realm")
def kael_rapier(p, on):
    """Kael's duelling rapier: a slim blade, a swept steel guard round the knuckles and red cord on the grip."""
    L, s = _sword(p, on, width=2.2, guard=2.6, grip=5.5, pommel=1.2, fittings="steel", point=8.0, wrap="ember")
    n = s.length
    _glint(L, s, "steel", [(n * 0.16, n * 0.4), (n * 0.56, n * 0.7)], least=-0.2)
    # The swept guard: two bars bowing from the cross round to the pommel, and a ring before it.
    sweep = [s.at(3.0, 2.4), s.at(1.5, 4.4), s.at(-1.5, 4.8), s.at(-4.0, 3.4), s.at(-5.4, 1.2)]
    for a, b in zip(sweep[:-1], sweep[1:]):
        L.put(limb(a, b, 0.7), "steel")
    L.put(limb(s.at(3.0, -2.4), s.at(5.4, -3.4), 0.7), "steel")
    _dots(L, s, [(0.0, 4.9), (4.4, -3.0)], "steel", SHINE)


def _dusk_sword(p, on, **how):
    _colours(p)
    L, s = _sword(p, on, steel="dusk-iron", **how)
    _under(L, s, "dusk-iron", from_=4.5)
    # A dark blade's edge is ground bright: that line is what shows against a dark room.
    m = L.of("dusk-iron") & (_along(s) >= 4.5)
    L.set(m & edge(m, "top"), SHINE)
    return L, s


@part("weapon-cultist-dagger", slot="weapon", pack="weapon-realm")
def cultist_dagger(p, on):
    """A cube cultist's dagger: a broad dusk-iron blade, and a small cube for a pommel."""
    L, s = _dusk_sword(p, on, width=3.6, guard=3.0, grip=5.5, pommel=None, fittings="iron", point=9.0, guard_thick=1.0, grip_material="leather-red")
    p.colour("void", "#4a4270", "metal")
    c = s.at(-7.6)
    cube = poly([(c[0] - 2.2, c[1] - 2.2), (c[0] + 2.2, c[1] - 2.2), (c[0] + 2.2, c[1] + 2.2), (c[0] - 2.2, c[1] + 2.2)], light=0.5)
    L.put(cube, "void")
    L.set(cube.mask & edge(cube.mask, "top"), LIGHT)
    L.set(cube.mask & edge(cube.mask, "bottom"), SHADOW)


@part("weapon-vesk-sword", slot="weapon", pack="weapon-realm")
def vesk_sword(p, on):
    """Vesk's long dark sword: a plain, narrow dusk-iron blade, a long straight cross and a wheel pommel."""
    L, s = _dusk_sword(p, on, width=3.4, guard=5.2, grip=6.0, pommel=1.5, fittings="iron", point=7.0, guard_thick=1.0, grip_material="leather-black")
    # A fuller: one dark line down the flat.
    L.stroke([_px(s.at(6.0, 0.1)), _px(s.at(s.length * 0.62, 0.1))], "dusk-iron", DEEP, over=True)


@part("weapon-vreya-blade", slot="weapon", pack="weapon-realm")
def vreya_blade(p, on):
    """Vreya's wavy blade: a long flame-edged sword of dusk iron, its waves bright along their crests."""
    _colours(p)
    L = p["weapon"]
    s = spec(p.id, on)
    n = s.length
    start, period, amp, half = 3.5, 9.0, 1.25, 1.75
    step = 0.75
    a = start
    while a < n:
        b = min(n, a + step)
        fade0, fade1 = min(1.0, (n - a) / 9.0), min(1.0, (n - b) / 9.0)
        o0 = amp * math.sin(2 * math.pi * (a - start) / period) * min(1.0, (a - start) / 4.0)
        o1 = amp * math.sin(2 * math.pi * (b - start) / period) * min(1.0, (b - start) / 4.0)
        L.put(slab(s.at(a, o0), s.at(b + 0.3, o1), max(0.35, half * fade0), max(0.3, half * fade1), light=0.62), "dusk-iron")
        a = b
    m = L.of("dusk-iron")
    L.set(m & edge(m, "bottom"), SHADOW)
    L.set(m & edge(m, "top"), SHINE)
    hilt(L, s, guard=3.8, grip=("leather-black", 6.0), pommel=("iron", 1.3), guard_material="iron", guard_thick=1.0)
    # The guard's ends curl toward the blade.
    for side in (-1, 1):
        L.put(limb(s.at(3.0, side * 3.6), s.at(5.0, side * 4.6), 0.75), "iron")


@part("weapon-varkhul-greatsword", slot="weapon", pack="weapon-realm")
def varkhul_greatsword(p, on):
    """Varkhul's greatsword: a huge jagged blade of dusk iron, a splinter of crystal in its hilt and violet light running up the steel."""
    _colours(p)
    L, s = _sword(p, on, width=5.6, guard=6.2, grip=9.0, pommel=1.7, steel="dusk-iron", fittings="iron", point=8.0, guard_thick=1.3, grip_material="leather-black", wrap="crimson")
    n = s.length
    up = _up(s)
    # Barbs along the edge that faces the ground, raked back toward the hilt.
    for a in (n * 0.3, n * 0.5, n * 0.7):
        L.put(poly([s.at(a - 2.6, -2.6 * up), s.at(a + 0.6, -5.0 * up), s.at(a + 2.6, -2.6 * up)], light=0.5), "dusk-iron")
    _under(L, s, "dusk-iron", from_=4.5)
    m = L.of("dusk-iron") & (_along(s) >= 4.5)
    L.set(m & edge(m, "top"), LIGHT)
    # The violet light: a crack up the flat from the shard, forking.
    crack = [s.at(4.0, 0.0), s.at(n * 0.2, 0.8 * up), s.at(n * 0.36, -0.4 * up), s.at(n * 0.52, 0.9 * up), s.at(n * 0.68, 0.0), s.at(n * 0.8, 0.5 * up)]
    L.stroke([_px(q) for q in crack[:4]], "gem-violet", LIGHT, over=True)
    L.stroke([_px(q) for q in crack[3:]], "gem-violet", SHADOW, over=True)
    L.stroke([_px(s.at(n * 0.36, -0.4 * up)), _px(s.at(n * 0.44, -1.6 * up))], "gem-violet", BASE, over=True)
    # The shard in the hilt: a jagged splinter standing out of the cross both ways.
    p.colour("shard", "#5a3f96", "glow")
    L.put(poly([s.at(1.2, -1.6), s.at(3.2, -3.6), s.at(5.2, -1.0), s.at(6.8, 0.6), s.at(4.4, 2.2), s.at(2.6, 3.4), s.at(1.4, 1.2)], light=0.45), "shard")
    x, y = _px(s.at(3.4, 0.0))
    L.dot(x, y, "gem-violet", SHINE)
    L.dot(*_px(s.at(4.6, 0.6)), "gem-violet", LIGHT, keep=False)


@part("weapon-climber-hook", slot="weapon", pack="weapon-realm")
def climber_hook(p, on):
    """A Hollowed climber's hook: a short rusted blade that curls right round into a claw."""
    _colours(p)
    L = p["weapon"]
    s = spec(p.id, on)
    n = s.length
    back = math.hypot(*s.butt)
    L.put(limb(s.at(-back + 1.2), s.at(4.5), 1.2), "leather-dark")
    L.put(ball(s.at(-back + 1.2), 1.6), "iron")
    L.put(slab(s.at(4.5, -2.6), s.at(4.5, 2.6), 0.9, 0.9, light=0.55), "iron")
    # The blade: a thick stem lifting off the line, then the hook round and back to its point.
    r = min(5.2, n * 0.19)
    cx = n - r - 0.4
    pts = [s.at(5.0, 0.0), s.at(cx * 0.55, -1.2), s.at(cx - r * 0.75, -r * 0.8)]
    for deg in (-90, -45, 0, 45, 90, 135, 165):
        t = math.radians(deg)
        pts.append(s.at(cx + r * math.cos(t), 0.6 + r * math.sin(t)))
    count = len(pts) - 1
    for i, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
        w0 = 1.75 - 1.15 * max(0.0, (i - 3) / (count - 3))
        w1 = 1.75 - 1.15 * max(0.0, (i - 2) / (count - 3))
        L.put(limb(a, b, (w0, w1)), "old-steel")
    m = L.of("old-steel")
    L.set(m & edge(m, "top"), LIGHT)
    _rust(L, s, [(cx * 0.5, -0.6, 1.4), (cx + r * 0.9, 0.6, 1.3), (cx, r + 0.2, 1.1)])


# ---------------------------------------------------------------------------------------------
# Axes, picks, a mace and a cudgel.

@part("weapon-felling-axe", slot="weapon", pack="weapon-realm")
def felling_axe(p, on):
    """Hobb's felling axe: a long curved haft and a deep wedge of a head, its edge kept bright."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    # The haft swells at the knob and dips a little before the head, as an axe handle does.
    haft = [s.at(-back + 1.0, 0.8), s.at(-back * 0.4, -0.4), s.at(n * 0.45, -0.6), s.at(n - 2.0, 0.2)]
    for a, b in zip(haft[:-1], haft[1:]):
        L.put(limb(a, b, 1.2), "wood")
    L.put(ball(s.at(-back + 1.2, 0.8), 1.7), "wood")
    at = n - 6.5
    L.put(slab(s.at(at, -3.2), s.at(at, 1.0), 2.6, 2.6, light=0.5), "iron")
    _axe(L, s, at, 13.5, 12.5, "steel", beard=1.5)
    _bitten(L, s, "steel", 13.5)
    L.put(limb(s.at(-3.5, -0.3), s.at(3.5, -0.5), 1.4), "leather")


@part("weapon-raider-kit", slot="weapon", pack="weapon-realm")
def raider_axe(p, on):
    """An Ashfall raider's bearded axe: a dark iron-banded haft and a long-bearded blade."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    shaft(L, s.at(-back + 1.5), s.at(n - 1.0), "wood-dark", 1.2)
    L.put(ball(s.at(-back + 1.4), 1.7), "iron")
    at = n - 7.0
    _collar(L, s, at - 3.2, at + 3.2, "iron", 1.9)
    # The blade: narrow at the haft, sweeping out and down into a long beard toward the hand.
    reach = 15.5
    L.put(poly([s.at(at + 2.2, 1.0), s.at(at + 5.2, reach - 1.0), s.at(at + 1.0, reach + 0.6), s.at(at - 7.0, reach - 0.6),
                s.at(at - 9.0, reach - 4.0), s.at(at - 4.0, reach * 0.45), s.at(at - 2.2, 1.0)], light=0.6), "steel")
    _bitten(L, s, "steel", reach, 1.0, 2.0)
    for a in (-back * 0.45, n * 0.35):
        _collar(L, s, a - 0.7, a + 0.7, "iron", 1.5)
    L.put(limb(s.at(-3.5), s.at(3.5), 1.45), "leather")


def _pick_head(L, s, at, front, behind, thick=2.3, material="iron", tip="steel"):
    """A pick's head across the haft: a long curved beak one way (`front` across) and `behind` the other, each drawn to a point."""
    def beak(reach, sign):
        if not reach:
            return
        pts = [s.at(at, 0.0), s.at(at + 0.6, sign * reach * 0.4), s.at(at - 0.8, sign * reach * 0.75), s.at(at - 3.4, sign * reach)]
        widths = [thick, thick * 0.85, thick * 0.62, 0.6]
        for i, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
            L.put(limb(a, b, (widths[i], widths[i + 1])), material if i < 2 else tip)
    beak(front, 1.0)
    beak(behind, -1.0)
    L.put(slab(s.at(at - 2.4), s.at(at + 2.4), thick + 0.5, thick + 0.5, light=0.55, bevel=0.12), material)
    m = L.of(tip)
    L.set(m & edge(m, "top"), SHINE)


@part("weapon-sapper-pick", slot="weapon", pack="weapon-realm")
def sapper_pick(p, on):
    """A Hollowed sapper's pick: a heavy two-beaked iron head on a short dark haft."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    shaft(L, s.at(-back + 1.5), s.at(n - 3.0), "wood-dark", 1.2)
    L.put(ball(s.at(-back + 1.4), 1.6), "iron")
    at = n - 6.0
    _pick_head(L, s, at, 12.5, 12.0, thick=2.7)
    L.put(poly([s.at(at + 2.0, -1.3), s.at(n, 0.0), s.at(at + 2.0, 1.3)], light=0.7), "steel")
    L.put(limb(s.at(-3.5), s.at(3.5), 1.45), "leather-dark")
    _collar(L, s, n * 0.42, n * 0.42 + 1.4, "iron", 1.5)


@part("weapon-chief-pick-lantern", slot="weapon", pack="weapon-realm")
def chief_pick(p, on):
    """The sapper chief's great pick: a long haft for two hands, one huge beak and a hammer's face behind it."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    shaft(L, s.at(-back + 1.5), s.at(n - 2.0), "wood-dark", 1.3)
    L.put(ball(s.at(-back + 1.4), 1.8), "iron")
    at = n - 6.5
    _pick_head(L, s, at, 19.0, 0.0, thick=3.3)
    # The hammer face behind, and its bright struck end.
    L.put(slab(s.at(at, -5.6), s.at(at, 0.0), 3.0, 3.0, light=0.55, bevel=0.12), "iron")
    L.put(slab(s.at(at, -6.6), s.at(at, -5.2), 3.5, 3.5, light=0.72), "steel")
    for a in (-back * 0.5, n * 0.3, n * 0.55):
        _collar(L, s, a - 0.7, a + 0.7, "iron", 1.6)
    L.put(limb(s.at(-4.0), s.at(4.0), 1.55), "leather-red")


@part("weapon-mace-shield", slot="weapon", pack="weapon-realm")
def sergeant_mace(p, on):
    """A Gilded sergeant's flanged mace: a steel haft, and a head of bright flanges round a core."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    shaft(L, s.at(-back + 1.5), s.at(n - 6.0), "iron", 1.1)
    L.put(ball(s.at(-back + 1.4), 1.7), "gold")
    L.put(limb(s.at(-3.5), s.at(3.5), 1.4), "leather-dark")
    for a in (5.0, n * 0.48):
        _collar(L, s, a - 0.6, a + 0.6, "gold", 1.6)
    c = n - 5.4
    head = poly([s.at(c - 5.4, 0.0), s.at(c - 3.0, -4.8), s.at(c + 1.8, -4.8), s.at(c + 4.0, -1.6), s.at(c + 5.4, 0.0),
                 s.at(c + 4.0, 1.6), s.at(c + 1.8, 4.8), s.at(c - 3.0, 4.8)], light=0.6)
    lit = ball(s.at(c), 6.2, squash=0.8)
    L.put(Form(head.mask, lit.light), "steel")
    # The flanges: dark lines between them, running the length of the head.
    for off in (-2.4, 2.4):
        L.stroke([_px(s.at(c - 4.0, off * 0.7)), _px(s.at(c + 3.6, off * 0.6))], "steel", DEEP, over=True)
    L.stroke([_px(s.at(c - 3.4, -0.2 * _up(s))), _px(s.at(c + 2.6, -0.2 * _up(s)))], "steel", SHINE, over=True)


@part("weapon-protectorate-kit", slot="weapon", pack="weapon-realm")
def watchman_cudgel(p, on):
    """A Protectorate watchman's cudgel: a turned club, iron-banded, a violet cord at its grip."""
    L = p["weapon"]
    s = spec(p.id, on)
    n, back = s.length, math.hypot(*s.butt)
    L.put(limb(s.at(-back + 1.6), s.at(n - 2.6), [(0, 1.1), (0.4, 1.4), (0.8, 2.6), (1, 2.7)]), "wood")
    L.put(ball(s.at(-back + 1.5), 1.6), "wood")
    for a in (n - 4.5, n - 10.0):
        L.trim(slab(s.at(a, -3.4), s.at(a, 3.4), 0.7, 0.7), "iron")
    L.put(limb(s.at(-3.5), s.at(3.5), 1.4), "leather-dark")
    _collar(L, s, 4.0, 5.6, "violet", 1.6)


# ---------------------------------------------------------------------------------------------
# Spears, pikes, halberds and staves: the head at the upper end.

def _butt_cap(L, s, material="iron", length=3.0):
    down = math.hypot(*s.butt)
    L.put(limb(s.at(-down + length), s.at(-down + 0.6), (1.3, 0.6)), material)


@part("weapon-halberd", slot="weapon", pack="weapon-realm")
def halberd(p, on):
    """A palace guard's halberd: a tall dark shaft, a polished crescent blade, a hook behind and a long spike above."""
    L, s = _pole(p, on)
    n = s.length
    shaft(L, s.butt, s.at(n - 9.0), "wood-dark", 1.1)
    _butt_cap(L, s, "steel")
    at = n - 14.0
    _crescent(L, s, at, 9.6, 13.0, "steel", sign=1.0)
    # The hook behind: a short beak, turned down.
    L.put(poly([s.at(at + 1.6, -0.6), s.at(at + 0.6, -5.6), s.at(at - 3.0, -7.0), s.at(at - 1.2, -4.0), s.at(at - 1.6, -0.6)], light=0.5), "steel")
    _collar(L, s, at - 3.4, at + 3.4, "brass", 1.7)
    _leaf(L, s, n - 10.0, 10.0, 1.9, "steel", waist=0.3)
    for a in (at - 7.0, at - 11.0):
        _dots(L, s, [(a, 0.0)], "brass", LIGHT)
    L.put(limb(s.at(-2.5), s.at(2.5), 1.3), "leather-red")


@part("weapon-warden-kit", slot="weapon", pack="weapon-realm")
def warden_halberd(p, on):
    """A Protectorate warden's heavy halberd: a broad gilt-socketed blade, a spike behind, and a violet tassel under the head."""
    L, s = _pole(p, on)
    n = s.length
    shaft(L, s.butt, s.at(n - 9.0), "wood-dark", 1.25)
    _butt_cap(L, s, "gold")
    at = n - 14.5
    _crescent(L, s, at, 12.0, 16.0, "steel", sign=1.0, horn=1.6)
    L.put(poly([s.at(at + 1.8, -0.6), s.at(at, -8.4), s.at(at - 1.8, -0.6)], light=0.52), "steel")
    _collar(L, s, at - 4.0, at + 4.0, "gold", 1.9)
    _leaf(L, s, n - 10.5, 10.5, 2.3, "steel", waist=0.34)
    x, y = _px(s.at(at, 0.0))
    L.dot(x, y, "gem-violet", SHINE)
    # The tassel: a violet tuft hanging under the socket.
    t = s.at(at - 4.6, -1.2)
    L.put(limb(t, (t[0] - 0.6, t[1] + 4.6), (1.5, 0.8)), "violet")
    L.put(limb(s.at(-2.5), s.at(2.5), 1.45), "leather-dark")
    for a in (n * 0.3, -math.hypot(*s.butt) * 0.5):
        _collar(L, s, a - 0.7, a + 0.7, "gold", 1.6)


@part("weapon-mordain-glaive", slot="weapon", pack="weapon-realm")
def mordain_glaive(p, on):
    """Mordain's glaive: a long dark shaft and a thin single-edged blade that curves back at its point."""
    L, s = _pole(p, on)
    n = s.length
    shaft(L, s.butt, s.at(n - 18.0), "wood-dark", 1.05)
    _butt_cap(L, s, "iron")
    base = n - 19.0
    # The blade: its back straight up the line, its edge bellying forward and sweeping back to the point.
    L.put(poly([s.at(base, -1.0), s.at(base + 12.0, -1.5), s.at(n, -3.0), s.at(n - 3.0, 0.6), s.at(base + 12.0, 3.0),
                s.at(base + 5.0, 3.2), s.at(base, 1.2)], light=0.6), "steel")
    m = L.of("steel")
    c = _across(s)
    L.set(m & (c > 1.4), SHINE)
    L.set(m & (c <= 1.4) & (c > -0.2), LIGHT)
    L.set(m & (c <= -0.9), SHADOW)
    _collar(L, s, base - 2.6, base + 0.6, "brass", 1.6)
    _dots(L, s, [(base + 2.5, -1.9)], "brass", BASE)
    L.put(limb(s.at(-2.5), s.at(2.5), 1.3), "leather-dark")


def _plain_spear(p, on, wood="wood", head="steel", collar="iron", length=10.5, half=2.5, waist=0.42):
    L, s = _pole(p, on)
    n = s.length
    shaft(L, s.butt, s.at(n - length + 1.0), wood, 1.05)
    _leaf(L, s, n - length, length, half, head, waist)
    _collar(L, s, n - length - 2.2, n - length + 0.4, collar, 1.45)
    return L, s


@part("weapon-relief-kit", slot="weapon", pack="weapon-realm")
def relief_spear(p, on):
    """An old-pattern spear of the relief column: an ash shaft, a broad leaf head and a small crossbar under it."""
    L, s = _plain_spear(p, on, wood="wood-ash", length=11.0, half=2.7)
    n = s.length
    L.put(slab(s.at(n - 13.0, -3.0), s.at(n - 13.0, 3.0), 0.75, 0.75, light=0.6), "iron")
    _butt_cap(L, s, "iron")
    L.put(limb(s.at(-2.5), s.at(2.5), 1.3), "leather")


@part("weapon-spear-lantern", slot="weapon", pack="weapon-realm")
def thrall_spear(p, on):
    """A thrall patrol's spear: a dark shaft and a long, narrow iron-socketed head."""
    L, s = _plain_spear(p, on, wood="wood-dark", length=12.0, half=2.2, waist=0.3)
    _butt_cap(L, s, "iron")
    L.put(limb(s.at(-2.5), s.at(2.5), 1.3), "leather-dark")


@part("weapon-unmade-spear-shield", slot="weapon", pack="weapon-realm")
def unmade_spear(p, on):
    """An Unmade soldier's ancient spear: a greyed shaft and a long bronze head, faded as if left in the sun for an age."""
    _colours(p)
    p.colour("wood-faded", "#8c8376", "wood")
    L, s = _plain_spear(p, on, wood="wood-faded", head="old-bronze", collar="old-bronze", length=13.0, half=2.6, waist=0.5)
    n = s.length
    _butt_cap(L, s, "old-bronze", length=4.0)
    for a in (n - 17.0, n - 19.0):
        _collar(L, s, a, a + 0.9, "old-bronze", 1.4)


@part("weapon-pike", slot="weapon", pack="weapon-realm")
def pike(p, on):
    """An Unmade pikeman's pike: a long greyed shaft, iron cheeks down from a small square-shouldered head."""
    _colours(p)
    p.colour("wood-faded", "#8c8376", "wood")
    L, s = _pole(p, on)
    n = s.length
    shaft(L, s.butt, s.at(n - 8.0), "wood-faded", 1.05)
    # The cheeks: straps of iron down the shaft from the head.
    L.put(limb(s.at(n - 20.0), s.at(n - 8.0), 1.25, round_start=False, round_end=False), "old-steel")
    _leaf(L, s, n - 9.0, 9.0, 2.0, "old-steel", waist=0.22)
    # Lugs under the head.
    L.put(poly([s.at(n - 11.5, -3.6), s.at(n - 9.4, -1.0), s.at(n - 9.4, 1.0), s.at(n - 11.5, 3.6), s.at(n - 11.0, 0.0)], light=0.58), "old-steel")
    _butt_cap(L, s, "old-steel", length=4.0)
    _dots(L, s, [(n - 14.0, 0.0), (n - 17.5, 0.0)], "old-steel", DEEP)


@part("weapon-staff-ring", slot="weapon", pack="weapon-realm")
def ring_staff(p, on):
    """Thessaly's staff: tall dark wood, and at its top a plain open ring of silver."""
    L, s = _pole(p, on)
    n = s.length
    r = 5.4
    c = s.at(n - r)
    shaft(L, s.butt, s.at(n - 2 * r + 0.6), "wood-dark", 1.05)
    ring = ball(c, r)
    hole = ball(c, r - 1.9)
    L.put(Form(ring.mask & ~hole.mask, ring.light), "silver", by=0.1)
    m = L.of("silver")
    L.set(m & edge(ring.mask, "top"), SHINE)
    L.set(m & edge(m & ~edge(ring.mask, "bottom"), "bottom") & (PY > c[1]), SHADOW)
    _collar(L, s, n - 2 * r - 2.4, n - 2 * r + 0.4, "silver", 1.6)
    _butt_cap(L, s, "silver")
    L.put(limb(s.at(-2.5), s.at(2.5), 1.3), "plum")


@part("weapon-hexer-staff", slot="weapon", pack="weapon-realm")
def hexer_staff(p, on):
    """A Hollowed hexer's staff: crooked, scorched wood, clutching a jagged cluster of dark crystal in a violet glow."""
    L, s = _pole(p, on)
    n = s.length
    down = math.hypot(*s.butt)
    p.colour("scorched", "#57445a", "wood")
    p.colour("crystal", "#6a52b0", "glow")
    # The crooked stave: kinked either side of the line.
    kinks = [(-down, 0.0), (-down * 0.6, 1.2), (-down * 0.25, -0.6), (0.0, 0.0), (n * 0.3, -1.0), (n * 0.55, 1.4), (n - 14.0, 0.2), (n - 11.0, 0.4)]
    pts = [s.at(a, c) for a, c in kinks]
    for i, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
        L.put(limb(a, b, 1.15 if i else (0.7, 1.15)), "scorched")
    # Two claws of the wood hold the cluster.
    for side in (-1, 1):
        L.put(limb(s.at(n - 13.0, 0.4), s.at(n - 10.0, side * 3.0), (1.1, 0.7)), "scorched")
    # The cluster: two short shards leaning out, and a tall one between them, each cut in two faces.
    def shard(base, tip, half):
        bx, by = base
        tx, ty = tip
        length = math.hypot(tx - bx, ty - by) or 1.0
        nx, ny = -(ty - by) / length, (tx - bx) / length
        sx, sy = bx + (tx - bx) * 0.7, by + (ty - by) * 0.7
        L.put(poly([(bx + nx * half * 0.7, by + ny * half * 0.7), (sx + nx * half, sy + ny * half), tip, (sx, sy), base], light=0.5), "crystal", tone=SHADOW if nx > 0 else LIGHT)
        L.put(poly([(bx - nx * half * 0.7, by - ny * half * 0.7), (sx - nx * half, sy - ny * half), tip, (sx, sy), base], light=0.5), "crystal", tone=LIGHT if nx > 0 else SHADOW)
    shard(s.at(n - 11.0, 1.0), s.at(n - 3.5, 6.0), 1.6)
    shard(s.at(n - 11.0, -1.0), s.at(n - 4.5, -5.6), 1.5)
    shard(s.at(n - 12.0, 0.0), s.at(n, 0.0), 2.4)
    m = L.of("crystal")
    L.set(m & edge(m, "top") & edge(m, "left"), SHINE)
    # The glow: a few sparks of violet light off the points.
    _dots(L, s, [(n + 2.0, 2.6), (n - 1.0, 7.6), (n - 2.0, -7.4)], "gem-violet", LIGHT, keep=True)
    L.put(limb(s.at(-2.5), s.at(2.5), 1.35), "leather-dark")


# ---------------------------------------------------------------------------------------------
# The Black Box.

@part("weapon-black-box", slot="weapon", pack="weapon-realm")
def black_box(p, on):
    """The Black Box: a fist-sized cube of deep, lightless violet, seamed, floating over the hand in a thin turning ring of light."""
    L = p["weapon"]
    k = on.held
    p.colour("void", "#3f3766", "metal")
    half = max(3, int(round(4.4 * k)))
    cx, cy = int(round(9 * k)), -int(round(8 * k))
    x0, y0, x1, y1 = cx - half, cy - half, cx + half + 1, cy + half + 1
    # The ring behind the cube, then the cube, then the ring's near side across its face.
    rx, ry = half + 4.2, 2.4
    ry0 = cy + half - 1.5
    ring = ball((cx + 0.5, ry0), rx, ry)
    inner = ball((cx + 0.5, ry0), rx - 1.05, ry - 1.05)
    band = ring.mask & ~inner.mask
    L.put(band & (PY < ry0), "gem-violet", tone=SHADOW)
    cube = box(x0, y0, x1, y1, light=0.5)
    L.put(cube, "void", tone=BASE)
    # A lit top face and a darker side, so it's a cube and not a square; and the seams.
    L.set(cube.mask & (PY < y0 + 2), LIGHT)
    L.set(cube.mask & (PX > x1 - 2) & (PY >= y0 + 2), SHADOW)
    L.set(cube.mask & (np.floor(PY) == y0 + 2 + (y1 - y0 - 2) // 2) & (PX < x1 - 2), DEEP)
    L.set(cube.mask & (np.floor(PX) == x0 + (x1 - 2 - x0) // 2) & (PY >= y0 + 2), DEEP)
    L.put(band & (PY >= ry0), "gem-violet", tone=LIGHT)
    L.dot(int(cx - rx + 1), int(ry0), "gem-violet", SHINE)
    L.dot(int(cx + rx), int(ry0), "gem-violet", SHINE)


# ---------------------------------------------------------------------------------------------
# The far hand: shields.

@part("offhand-brannock-42", slot="offhand", pack="offhand-realm", shield=True)
def brannock_42(p, on):
    """Brannock's shield with forty-two names cut round its rim: short scratches all the way round, and one freshly bright."""
    c, k = _centre(p.id, on, like="offhand-brannock")
    L = p["offhand"]
    radius = 12.8 * k
    round_shield(L, c, radius, "wood-dark", "iron", "dark-iron", rim_width=2.0)
    L.dots([(int(c[0] - 5 * k), int(c[1] - 4 * k)), (int(c[0] + 4 * k), int(c[1] + 5 * k))], "wood-dark", DEEP, keep=False)
    L.stroke([(int(c[0] + 5 * k), int(c[1] - 7 * k)), (int(c[0] + 6 * k), int(c[1] - 3 * k))], "wood-dark", DEEP, over=True)
    # The names: marks that read as writing from a distance, never letters. Paired scratches round the rim.
    rim = L.of("iron")
    marks = 21
    for i in range(marks):
        a = 2 * math.pi * (i + 0.5) / marks
        x, y = c[0] + math.cos(a) * (radius - 1.0), c[1] + math.sin(a) * (radius - 1.0)
        r, col = canvas.OY + int(math.floor(y)), canvas.OX + int(math.floor(x))
        if rim[r, col]:
            L.tone[r, col] = SHINE if i == 17 else LIGHT if i % 2 == 0 else DEEP
            L.keep[r, col] = i == 17


@part("offhand-corwin-kit", slot="offhand", pack="offhand-realm", shield=True)
def corwin_shield(p, on):
    """Sir Corwin's round shield: bright steel in a gold rim, and a gold sun for a boss."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    inner = round_shield(L, c, 13.3 * k, "steel", "gold", None, planks=False, rim_width=2.0)
    L.shade(inner, -0.14)
    _sun(L, c, 3.4 * k, "gold", rays=8, ray=4.2 * k)


@part("offhand-gilded-kit", slot="offhand", pack="offhand-realm", shield=True)
def gilded_shield(p, on):
    """A Gilded knight's kite shield: white, gold-edged, a gold sun on it."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    s = spec(p.id, on)
    top, bottom = min(s.tip[1], s.butt[1]), max(s.tip[1], s.butt[1])
    height = bottom - top
    cy = top + 0.45 * height
    inner = kite_shield(L, (c[0], cy), 22.5 * k, height, "white", "gold")
    sun = (c[0], top + height * 0.36)
    _sun(L, sun, 2.8 * k, "gold", rays=8, ray=3.8 * k)


@part("offhand-mace-shield", slot="offhand", pack="offhand-realm", shield=True)
def sergeant_buckler(p, on):
    """A Gilded sergeant's small round shield: plain steel, riveted, with a raised boss."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    radius = 11.6 * k
    round_shield(L, c, radius, "steel", "iron", "steel", planks=False, rim_width=1.6)
    ring = ball(c, radius * 0.55, squash=0.5).mask & ~ball(c, radius * 0.55 - 1.0, squash=0.5).mask
    L.set(ring & L.of("steel"), SHADOW)
    for i in range(6):
        a = 2 * math.pi * (i + 0.5) / 6
        L.dot(int(math.floor(c[0] + math.cos(a) * (radius - 3.2))), int(math.floor(c[1] + math.sin(a) * (radius - 3.2))), "steel", SHINE, keep=False)


@part("offhand-protectorate-kit", slot="offhand", pack="offhand-realm", shield=True)
def watchman_shield(p, on):
    """A Protectorate watchman's round shield: boards freshly painted violet, a brass rim and a brass boss."""
    c, k = _centre(p.id, on)
    p.colour("violet-paint", "#7a55b8", "wood")
    round_shield(p["offhand"], c, 12.4 * k, "violet-paint", "brass", "brass", rim_width=1.8)


@part("offhand-raider-kit", slot="offhand", pack="offhand-realm", shield=True)
def raider_shield(p, on):
    """An Ashfall raider's round shield: grey-painted boards, iron-rimmed, iron straps crossing under the boss."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    p.colour("ash-paint", "#9a9aa2", "wood")
    radius = 13.3 * k
    inner = round_shield(L, c, radius, "ash-paint", "iron", None, rim_width=1.8)
    L.trim(inner.mask & (np.abs(PX - c[0]) < 1.0), "iron")
    L.trim(inner.mask & (np.abs(PY - c[1]) < 1.0), "iron")
    L.put(ball(c, max(2.2, radius * 0.27)), "iron", by=0.1)
    L.dot(int(c[0] - 1), int(c[1] - 1), "iron", SHINE, keep=False)


@part("offhand-relief-kit", slot="offhand", pack="offhand-realm", shield=True)
def relief_shield(p, on):
    """The relief column's old kite shield: boards painted blue, and a gold sun worn faint."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    s = spec(p.id, on)
    p.colour("old-blue", "#4d68a6", "wood")
    top, bottom = min(s.tip[1], s.butt[1]), max(s.tip[1], s.butt[1])
    height = bottom - top
    inner = kite_shield(L, (c[0], top + 0.45 * height), 22.4 * k, height, "old-blue", "wood-dark")
    sun = (c[0], top + height * 0.4)
    _sun(L, sun, 2.6 * k, "old-gold", rays=8, ray=3.2 * k, tone=BASE)
    L.put(ball(sun, 1.6 * k), "old-gold", tone=LIGHT)


@part("offhand-unmade-spear-shield", slot="offhand", pack="offhand-realm", shield=True)
def unmade_shield(p, on):
    """An Unmade soldier's round bronze shield, faded and greyed: a raised ring and a boss, nothing else left on it."""
    _colours(p)
    c, k = _centre(p.id, on)
    L = p["offhand"]
    radius = 13.2 * k
    round_shield(L, c, radius, "old-bronze", "old-bronze", "old-bronze", planks=False, rim_width=1.8)
    L.shade(L.mask, -0.12)
    rim = ball(c, radius, squash=0.55).mask & ~ball(c, radius - 1.8, squash=0.5).mask
    L.shade(rim, -0.2)
    ring = ball(c, radius * 0.62).mask & ~ball(c, radius * 0.62 - 1.6).mask
    L.set(ring & L.mask, SHADOW)
    L.set(ring & L.mask & edge(ring, "top"), LIGHT)
    L.put(ball(c, 3.2 * k), "old-bronze", by=0.12)
    L.set(ball((c[0], c[1] + 0.6), 3.9 * k).mask & ~ball(c, 3.2 * k).mask & L.mask & (PY > c[1]), DEEP)


@part("offhand-warden-kit", slot="offhand", pack="offhand-realm", shield=True)
def warden_tower(p, on):
    """A Protectorate warden's tower shield: tall, square-cornered, violet in a gold edge, a gold crown on it."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    p.colour("violet-paint", "#7a55b8", "wood")
    half_w, half_h = 11.5 * k, 20.5 * k
    x0, x1, y0, y1 = c[0] - half_w, c[0] + half_w, c[1] - half_h, c[1] + half_h
    rows = [(y0, x0 + 1.5, x1 - 1.5), (y0 + 1.5, x0, x1), (y1 - 1.5, x0, x1), (y1, x0 + 1.5, x1 - 1.5)]
    f = lathe(rows, front=0.1, roundness=0.6, slope=0.3, smooth=False)
    L.put(f, "gold")
    inner = Form(canvas.shrink(f.mask, 2), f.light)
    L.put(inner, "violet-paint", by=-0.06)
    # The crown: a band and three points, a violet stone in the middle one.
    cy = c[1] - 3.0 * k
    w = 6.5 * k
    L.put(poly([(c[0] - w, cy + 3.5 * k), (c[0] - w - 0.6, cy - 3.5 * k), (c[0] - w * 0.45, cy), (c[0], cy - 5.0 * k),
                (c[0] + w * 0.45, cy), (c[0] + w + 0.6, cy - 3.5 * k), (c[0] + w, cy + 3.5 * k)], light=0.6), "gold", over=None)
    L.set(L.of("gold") & inner.mask & (PY > cy + 1.8 * k), SHADOW)
    L.dot(int(math.floor(c[0])), int(math.floor(cy + 0.5)), "gem-violet", SHINE)
    # Gold studs at the corners.
    for dx in (-1, 1):
        for dy in (-1, 1):
            L.dot(int(math.floor(c[0] + dx * (half_w - 4.0))), int(math.floor(c[1] + dy * (half_h - 4.0))), "gold", LIGHT, keep=False)


# ---------------------------------------------------------------------------------------------
# The far hand: a second blade, lanterns and a blasting charge.

@part("offhand-kael-rapier", slot="offhand", pack="offhand-realm")
def kael_parrying_dagger(p, on):
    """Kael's parrying dagger: a stout short blade and a wide cross turned up at its ends to catch a sword."""
    L, s = _sword(p, on, width=2.8, guard=3.6, grip=4.2, pommel=1.0, point=6.0, wrap="ember", guard_thick=0.9)
    n = s.length
    _glint(L, s, "steel", [(n * 0.3, n * 0.6)])
    for side in (-1, 1):
        L.put(limb(s.at(3.0, side * 3.4), s.at(5.0, side * 4.2), 0.7), "steel")


def _lantern(p, on, wide, tall, drop, door=False, cage="iron", roar=False):
    """A lantern hanging from the far hand by its ring: a cap, a glass of flame between iron bars, a foot."""
    L = p["offhand"]
    k = on.held
    w, tall, drop = max(3, int(round(wide * k / 2))), max(7, int(round(tall * k))), max(3, int(round(drop * k)))
    # The ring in the fingers and the links down to the cap.
    L.put(ball((0.5, 2.0), 2.2), cage)
    L.erase(ball((0.5, 2.0), 0.9))
    L.stroke([(0, 4), (0, drop)], cage, SHADOW)
    top = drop
    L.put(poly([(-w - 1.2, top + 4), (-1.0, top), (2.0, top), (w + 2.2, top + 4)], light=0.62), cage)
    glass = box(-w, top + 4, w + 1, top + 4 + tall, light=0.72)
    L.put(glass, "flame")
    # The flame inside: brightest low in the middle, the glass dimmer toward the bars.
    L.set(glass.mask & (np.abs(PX - 0.5) > w - 1.2), BASE)
    core = ball((0.5, top + 4 + tall * 0.62), max(1.4, w * 0.55), tall * 0.34)
    L.set(glass.mask & core.mask, SHINE)
    if roar:
        L.put(Form(glass.mask & ball((0.5, top + 4 + tall * 0.9), w * 0.9, tall * 0.3).mask, glass.light), "ember-glow", tone=LIGHT)
    for x in (-w - 1, w + 1):
        L.put(box(x, top + 4, x + 1, top + 4 + tall, light=0.5), cage)
    if w >= 4:
        L.put(box(0, top + 4, 1, top + 4 + tall, light=0.5), cage, tone=SHADOW)
        L.set(L.of(cage) & core.mask & (np.floor(PX) == 0), BASE)
    L.put(box(-w - 1, top + 4 + tall, w + 2, top + 6 + tall, light=0.5), cage)
    L.put(box(-w + 1, top + 6 + tall, w, top + 7 + tall, light=0.4), cage)
    L.set(L.of(cage) & (np.floor(PY) == top + 4 + tall), LIGHT)
    if door:
        # The door stands open, back toward the bearer, its inside lit by the fire.
        d = max(3, int(round(4 * k)))
        L.put(box(-w - 1 - d, top + 5, -w - 1, top + 3 + tall, light=0.5), cage)
        L.put(box(-w - d, top + 6, -w - 1, top + 2 + tall, light=0.7), "ember-glow", tone=SHADOW)
    return L, top + 7 + tall


@part("offhand-spear-lantern", slot="offhand", pack="offhand-realm")
def thrall_lantern(p, on):
    """A thrall patrol's lantern: lit, iron-barred, hanging from its ring."""
    _lantern(p, on, wide=8, tall=11, drop=8)


@part("offhand-chief-pick-lantern", slot="offhand", pack="offhand-realm")
def chief_lantern(p, on):
    """The sapper chief's lantern: a great iron one, its door thrown open and the fire roaring in it."""
    _lantern(p, on, wide=11, tall=15, drop=9, door=True, roar=True)


@part("offhand-sapper-pick", slot="offhand", pack="offhand-realm")
def blasting_charge(p, on):
    """A sapper's blasting charge: a round clay pot, stoppered, its fuse alight and spitting."""
    L = p["offhand"]
    s = spec(p.id, on)
    k = on.held
    p.colour("clay", "#b4643e", "wood")
    c = (-0.8 * k, -0.2 * k)
    r = 8.2 * k
    L.put(ball(c, r), "clay")
    # The neck and its stopper, toward the fuse.
    d = (s.tip[0] - c[0], s.tip[1] - c[1])
    length = math.hypot(*d) or 1.0
    d = (d[0] / length, d[1] / length)
    neck = (c[0] + d[0] * (r - 0.6), c[1] + d[1] * (r - 0.6))
    L.put(limb(neck, (neck[0] + d[0] * 2.4, neck[1] + d[1] * 2.4), 2.3, round_start=False, round_end=False), "clay", by=-0.12)
    # A band scored round the pot.
    L.set(L.of("clay") & ball(c, r).mask & (np.abs((PX - c[0]) * d[0] + (PY - c[1]) * d[1] - r * 0.15) < 0.6), SHADOW)
    # The fuse: a cord curling up to the spark.
    top = (neck[0] + d[0] * 2.4, neck[1] + d[1] * 2.4)
    end = (s.tip[0] - d[0] * 3.0, s.tip[1] - d[1] * 3.0)
    mid = ((top[0] + end[0]) / 2 + 2.0, (top[1] + end[1]) / 2 + 0.6)
    L.stroke([_px(top), _px(mid), _px(end)], "rope", BASE)
    x, y = _px(end)
    L.dot(x, y, "flame", SHINE)
    for dx, dy, tone in ((1, -1, LIGHT), (-1, -1, BASE), (2, 0, BASE), (0, -2, LIGHT), (2, -2, BASE)):
        L.dot(x + dx, y + dy, "flame" if tone == LIGHT else "ember-glow", tone)
