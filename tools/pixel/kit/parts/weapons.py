"""
The weapons the shop sells and the opening's cast carry, in the near hand. Each lies as its painted
one does (held.spec), so every clip swings it the same.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, limb, poly, slab
from ..held import blade, bow, hilt, shaft, spec
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part

np = canvas.np


def _sword(p, on, pid=None, width=2.6, guard=3.6, grip=5.0, pommel=1.2, steel="steel", fittings="steel", wrap=None, curve=0.0, point=5.0, like=None, guard_thick=0.8, grip_material="leather-dark"):
    L = p["weapon" if p.definition.slot == "weapon" else "offhand"]
    s = spec(pid or p.id, on, like)
    blade(L, s, 3.0, s.length - 3.0, width, steel, point=point, curve=curve)
    hilt(L, s, guard=guard, grip=(grip_material, grip), pommel=(fittings, pommel) if pommel else None, guard_material=fittings, wrap=wrap, guard_thick=guard_thick)
    return L, s


@part("weapon-longsword", slot="weapon", pack="weapon")
def longsword(p, on):
    """A plain, well-kept longsword."""
    _sword(p, on, width=2.6, guard=4.2, grip=6.5)


@part("weapon-shortsword", slot="weapon", pack="weapon")
def shortsword(p, on):
    _sword(p, on, width=2.8, guard=3.2, grip=5.5, point=4.0)


@part("weapon-dagger", slot="weapon", pack="weapon")
def dagger(p, on):
    _sword(p, on, width=2.2, guard=2.4, grip=5.5, point=5.0, pommel=1.0)


@part("weapon-rapier", slot="weapon", pack="weapon")
def rapier(p, on):
    """A slim rapier with a swept brass guard."""
    L, s = _sword(p, on, width=1.2, guard=2.2, grip=5.0, fittings="brass", point=6.0)
    # The swept guard: a bow of brass from the cross down round the knuckles.
    for a, c in ((2.5, 2.6), (0.5, 3.4), (-1.5, 3.2), (-3.5, 2.2)):
        x, y = s.at(a, c)
        L.dot(int(math.floor(x)), int(math.floor(y)), "brass", BASE, keep=False)


@part("weapon-scimitar", slot="weapon", pack="weapon")
def scimitar(p, on):
    """A curved, single-edged blade, broadening toward the point."""
    _sword(p, on, width=3.0, guard=2.6, grip=5.5, fittings="brass", curve=-2.4, point=6.0)


@part("weapon-cutlass", slot="weapon", pack="weapon")
def cutlass(p, on):
    """A notched cutlass with a brass basket guard."""
    L, s = _sword(p, on, width=3.2, guard=2.4, grip=4.5, fittings="brass", curve=-1.6, point=5.0)
    for a, c in ((2.5, 2.8), (0.5, 3.6), (-1.5, 3.6), (-3.5, 2.6), (1.5, 3.4), (-0.5, 3.8), (-2.5, 3.2)):
        x, y = s.at(a, c)
        L.dot(int(math.floor(x)), int(math.floor(y)), "brass", BASE if a > -2 else SHADOW, keep=False)


@part("weapon-greatsword", slot="weapon", pack="weapon")
def greatsword(p, on):
    """A two-handed sword, broad, with a long grip and a heavy cross."""
    _sword(p, on, width=3.6, guard=5.4, grip=8.5, pommel=1.5, point=6.0, guard_thick=1.0)


@part("weapon-brannock", slot="weapon", pack="weapon")
def brannock_sword(p, on):
    """Brannock's plain, heavy longsword, iron-hilted."""
    _sword(p, on, width=3.4, guard=4.2, grip=7.0, pommel=1.5, fittings="iron", point=5.0, guard_thick=1.0)


@part("weapon-sb-blades", slot="weapon", pack="weapon")
def sb_sword(p, on):
    """The Soul-Bound's short sword, a red cord on its grip."""
    _sword(p, on, width=2.6, guard=3.0, grip=6.0, wrap="crimson", point=5.0)


@part("weapon-kael-knives", slot="weapon", pack="weapon")
def kael_knife(p, on):
    """Kael's long knife, red cord wound round its grip."""
    _sword(p, on, width=2.0, guard=1.6, grip=7.0, pommel=None, wrap="ember", point=7.0, steel="steel")


def _pole(p, on, like=None):
    """A polearm's layer, its line with the head end up, and where the shaft's two ends are."""
    L = p["weapon"]
    s = spec(p.id, on, like).flipped()
    return L, s


@part("weapon-quarterstaff", slot="weapon", pack="weapon")
def quarterstaff(p, on):
    """A plain ash staff, bound with leather at the grip and shod at both ends."""
    L, s = _pole(p, on)
    shaft(L, s.butt, s.tip, "wood-ash", 1.0)
    L.put(limb(s.at(-3), s.at(3), 1.3), "leather")
    for end in (s.at(s.length - 2.5), s.at(-math.hypot(*s.butt) + 2.5)):
        L.put(limb(end, (end[0] + s.d[0] * 0.1, end[1] + s.d[1] * 0.1), 1.35), "iron")


@part("weapon-spear", "weapon-watch-kit", slot="weapon", pack="weapon")
def spear(p, on):
    """A plain spear: an ash shaft and a leaf-shaped steel head."""
    L, s = _pole(p, on)
    shaft(L, s.butt, s.at(s.length - 8), "wood", 1.0)
    L.put(poly([s.at(s.length - 9, -1.9), s.at(s.length - 5.5, -2.3), s.at(s.length, 0), s.at(s.length - 5.5, 2.3), s.at(s.length - 9, 1.9)], light=0.7), "steel")
    L.set(L.of("steel") & (np.abs((PX * s.n[0] + PY * s.n[1]) - 0.0) < 0.55), LIGHT)
    L.put(limb(s.at(s.length - 10.5), s.at(s.length - 9), 1.35), "iron")


@part("weapon-gaff", slot="weapon", pack="weapon")
def gaff(p, on):
    """A long wooden gaff with an iron hook, held like a staff."""
    L, s = _pole(p, on)
    shaft(L, s.butt, s.at(s.length - 3), "wood-dark", 1.0)
    L.put(limb(s.at(s.length - 6), s.at(s.length - 3), 1.3), "iron")
    hook = [s.at(s.length - 3, 0), s.at(s.length, 1.0), s.at(s.length + 0.5, 3.5), s.at(s.length - 2.5, 5.0), s.at(s.length - 5, 4.2)]
    for a, b in zip(hook[:-1], hook[1:]):
        L.put(limb(a, b, 0.75), "iron")


@part("weapon-mace", slot="weapon", pack="weapon")
def mace(p, on):
    """A flanged mace on an iron-bound haft."""
    L = p["weapon"]
    s = spec(p.id, on)
    shaft(L, s.at(-6), s.at(s.length - 4), "wood-dark", 1.0)
    L.put(ball(s.at(-6.5), 1.4), "iron")
    L.put(limb(s.at(-3.5), s.at(3.5), 1.25), "leather-dark")
    head = s.at(s.length - 3.5)
    L.put(ball(head, 3.6), "iron")
    L.put(ball(head, 2.3), "steel", by=0.06)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        L.dot(int(math.floor(head[0] + math.cos(a) * 3.6)), int(math.floor(head[1] + math.sin(a) * 3.6)), "iron", SHADOW, keep=False)


@part("weapon-warhammer", slot="weapon", pack="weapon")
def warhammer(p, on):
    """A heavy war hammer: a square iron head with a spike behind."""
    L = p["weapon"]
    s = spec(p.id, on)
    shaft(L, s.at(-6), s.at(s.length - 3), "wood-dark", 1.1)
    L.put(limb(s.at(-3.5), s.at(4), 1.3), "leather")
    c = s.length - 5.0
    L.put(slab(s.at(c, -5.5), s.at(c, 4.0), 3.0, 3.0, light=0.6, bevel=0.14), "iron")
    L.put(slab(s.at(c, -6.5), s.at(c, -5.0), 3.6, 3.6, light=0.7), "steel")
    L.put(poly([s.at(c - 1.6, 4.0), s.at(c, 7.5), s.at(c + 1.6, 4.0)], light=0.6), "iron")


@part("weapon-cudgel", slot="weapon", pack="weapon")
def cudgel(p, on):
    """A stout club, iron-banded at the thick end."""
    L = p["weapon"]
    s = spec(p.id, on)
    L.put(limb(s.at(-7), s.at(s.length - 1.5), [(0, 1.0), (0.45, 1.3), (1, 2.5)]), "wood-dark")
    for a in (s.length - 4, s.length - 8):
        L.trim(slab(s.at(a, -3), s.at(a, 3), 0.6, 0.6), "iron")
    L.put(limb(s.at(-3.5), s.at(3.5), 1.25), "leather")


def _axe(L, s, at, reach, spread, material="steel", beard=0.0):
    """An axe's head at a place along the line, its edge `reach` off the haft and `spread` wide."""
    L.put(poly([s.at(at - 1.6, 0.6), s.at(at - spread / 2 - beard, reach), s.at(at + spread / 2, reach), s.at(at + 1.6, 0.6)], light=0.62), material)
    edge_run = canvas.line([tuple(int(round(v)) for v in s.at(at - spread / 2 - beard, reach)), tuple(int(round(v)) for v in s.at(at + spread / 2, reach))])
    L.set(edge_run.mask & L.of(material), SHINE)


@part("weapon-handaxe", slot="weapon", pack="weapon")
def handaxe(p, on):
    L = p["weapon"]
    s = spec(p.id, on)
    shaft(L, s.at(-6), s.at(s.length - 4), "wood", 1.0)
    _axe(L, s, s.length - 7.5, 6.0, 8.0, beard=1.5)
    L.put(limb(s.at(-3.5), s.at(3.5), 1.25), "leather")


@part("weapon-battleaxe", slot="weapon", pack="weapon")
def battleaxe(p, on):
    """A long-hafted axe with a broad bearded blade and a back spike."""
    L = p["weapon"]
    s = spec(p.id, on)
    shaft(L, s.at(-13), s.at(s.length - 6), "wood-dark", 1.1)
    _axe(L, s, s.length - 12, 9.5, 13.0, beard=2.5)
    L.put(poly([s.at(s.length - 13.5, -0.6), s.at(s.length - 12, -4.5), s.at(s.length - 10.5, -0.6)], light=0.55), "iron")
    L.put(limb(s.at(-4), s.at(4), 1.35), "leather")
    L.put(limb(s.at(s.length - 15), s.at(s.length - 9), 1.5), "iron")


@part("weapon-longbow", "weapon-shortbow", "weapon-sera-longbow", slot="weapon", pack="weapon")
def a_bow(p, on):
    """A strung bow, held upright at its grip. Sera's is a plain longbow taller than her head."""
    L = p["weapon"]
    s = spec(p.id, on)
    top, bottom = s.length, -math.hypot(*s.butt)
    belly = {"weapon-shortbow": 8.0, "weapon-longbow": 9.5, "weapon-sera-longbow": 9.0}[p.id]
    # The belly bows away from the archer: toward the way the figure faces.
    sign = 1.0 if s.n[0] > 0 else -1.0
    bow(L, s, top, bottom, belly * sign, "wood" if p.id != "weapon-sera-longbow" else "wood-pale", tips="horn")


@part("weapon-netting-needle", slot="weapon", pack="weapon-prop")
def netting_needle(p, on):
    """Corra's wooden netting needle, threaded with tarred twine."""
    L = p["weapon"]
    L.put(limb((0, 3), (1.5, -8), [(0, 1.0), (0.7, 1.3), (1, 0.5)]), "wood-pale")
    L.stroke([(0, 3), (-1, 7), (1, 10)], "tar", BASE)
    L.dots([(1, -3), (1, -4)], "tar", BASE, keep=False)


@part("weapon-ember-dagger", slot="weapon", pack="weapon")
def ember_dagger(p, on):
    """The Ember Dagger: a dark blade with a glowing edge and an ember set in its guard."""
    L, s = _sword(p, on, width=2.4, guard=2.4, grip=5.5, point=6.0, pommel=1.0, steel="dark-iron", fittings="old-gold")
    L.set(L.of("dark-iron") & (canvas.edge(L.of("dark-iron"), "bottom")), LIGHT)
    L.trim(L.of("dark-iron") & canvas.edge(L.of("dark-iron"), "top"), "ember-glow", tone=BASE)
    x, y = s.at(3.0)
    L.dot(int(math.floor(x)), int(math.floor(y)), "ember-glow", SHINE)


@part("weapon-sunsteel-blade", slot="weapon", pack="weapon")
def sunsteel_blade(p, on):
    """The Sunsteel Blade: a longsword of pale gold steel, a sun in its guard."""
    p.colour("sunsteel", "#e8cf8a", "metal")
    L, s = _sword(p, on, width=3.0, guard=4.6, grip=6.5, point=6.0, pommel=1.4, steel="sunsteel", fittings="gold")
    x, y = s.at(3.0)
    L.dot(int(math.floor(x)), int(math.floor(y)), "flame", SHINE)


@part("weapon-thornwood-bow", slot="weapon", pack="weapon")
def thornwood_bow(p, on):
    """The Thornwood Bow: a dark recurve of living wood, thorned, with a green string-glow at its tips."""
    L = p["weapon"]
    s = spec(p.id, on)
    top, bottom = s.length, -math.hypot(*s.butt)
    sign = 1.0 if s.n[0] > 0 else -1.0
    bow(L, s, top, bottom, 10.0 * sign, "wood-dark", tips="gem-green", thick=1.25)
    for a in (top * 0.55, top * 0.3, bottom * 0.3, bottom * 0.55):
        x, y = s.at(a, sign * (10.0 * (math.sin(math.pi * (a - bottom) / (top - bottom)) - math.sin(math.pi * (0 - bottom) / (top - bottom))) + 1.6))
        L.dot(int(math.floor(x)), int(math.floor(y)), "wood-dark", SHADOW, keep=False)


@part("weapon-light-crossbow", slot="weapon", pack="weapon")
def light_crossbow(p, on):
    """A light crossbow: a wooden tiller, a steel prod across its nose and a bolt laid in the groove."""
    L = p["weapon"]
    s = spec(p.id, on)
    back = math.hypot(*s.butt)
    L.put(slab(s.at(-back), s.at(s.length - 3), 1.6, 1.1, light=0.6, bevel=0.1), "wood")
    nose = s.length - 5.0
    for side in (-1, 1):
        L.put(limb(s.at(nose, 0), s.at(nose - 3.0, side * 9.0), [(0, 1.0), (1, 0.5)]), "steel")
    a, b = s.at(nose - 3.0, -9.0), s.at(nose - 3.0, 9.0)
    L.stroke([(int(math.floor(a[0])), int(math.floor(a[1]))), (int(math.floor(b[0])), int(math.floor(b[1])))], "linen", SHADOW)
    L.put(slab(s.at(nose - 3.0), s.at(s.length), 0.5, 0.5, light=0.7), "steel")
