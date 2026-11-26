"""What the far hand holds: shields, a second blade, an arrow. A shield is drawn face on, over the fist that holds it."""

import math

from .. import canvas
from ..canvas import PX, PY, ball, limb, poly, slab
from ..held import blade, hilt, kite_shield, round_shield, shaft, spec
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from .weapons import _sword

np = canvas.np


def _centre(pid, on, like=None):
    s = spec(pid, on, like)
    return ((s.tip[0] + s.butt[0]) / 2.0, (s.tip[1] + s.butt[1]) / 2.0), on.held


@part("offhand-wooden-shield", slot="offhand", pack="offhand", shield=True)
def wooden_shield(p, on):
    """A round wooden shield, iron-rimmed, with an iron boss."""
    c, k = _centre(p.id, on)
    round_shield(p["offhand"], c, 12.2 * k, "wood", "iron", "iron")


@part("offhand-brannock", slot="offhand", pack="offhand", shield=True)
def brannock_shield(p, on):
    """Brannock's battered round shield: dark planks, a heavy iron rim, old dents."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    inner = round_shield(L, c, 12.8 * k, "wood-dark", "iron", "dark-iron", rim_width=2.0)
    # Dents and a split plank.
    L.dots([(int(c[0] - 5), int(c[1] - 4)), (int(c[0] + 4), int(c[1] + 5))], "wood-dark", DEEP, keep=False)
    L.stroke([(int(c[0] + 5), int(c[1] - 7)), (int(c[0] + 6), int(c[1] - 3))], "wood-dark", DEEP, over=True)


@part("offhand-watch-kit", slot="offhand", pack="offhand", shield=True)
def watch_shield(p, on):
    """The Watch's round shield: navy-painted boards, a brass rim and boss."""
    c, k = _centre(p.id, on)
    p.colour("watch-blue", "#2e3c6e", "wood")
    round_shield(p["offhand"], c, 12.6 * k, "watch-blue", "brass", "brass")


@part("offhand-steel-shield", slot="offhand", pack="offhand", shield=True)
def steel_shield(p, on):
    """A steel heater shield with a riveted rim."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    inner = kite_shield(L, c, 19 * k, 26 * k, "steel", "iron")
    L.set(inner.mask & (np.abs(PX - c[0]) < 0.6), LIGHT)


@part("offhand-warden-shield", slot="offhand", pack="offhand", shield=True)
def warden_shield(p, on):
    """The Warden's tall shield, steel edged in gold."""
    c, k = _centre(p.id, on)
    L = p["offhand"]
    inner = kite_shield(L, c, 20 * k, 34 * k, "steel", "gold", boss="gold")


@part("offhand-dagger", "offhand-sb-blades", "offhand-kael-knives", "offhand-shortsword", slot="offhand", pack="offhand")
def second_blade(p, on):
    """A second blade in the far hand, held point forward."""
    if p.id == "offhand-shortsword":
        _sword(p, on, width=2.8, guard=3.0, grip=4.0, point=4.0)
    elif p.id == "offhand-kael-knives":
        _sword(p, on, width=2.0, guard=1.6, grip=5.5, pommel=None, wrap="ember", point=6.0)
    else:
        _sword(p, on, width=2.2, guard=2.4, grip=4.5, point=5.0, pommel=1.0, wrap="crimson" if p.id == "offhand-sb-blades" else None)


@part("offhand-sera-longbow", slot="offhand", pack="offhand")
def arrow(p, on):
    """Sera's arrow, grey-fletched, held loosely."""
    L = p["offhand"]
    s = spec(p.id, on)
    shaft(L, s.butt, s.tip, "wood-pale", 0.55)
    L.put(poly([s.at(s.length - 3.5, -1.3), s.at(s.length, 0), s.at(s.length - 3.5, 1.3)], light=0.7), "steel")
    back = -math.hypot(*s.butt)
    L.put(slab(s.at(back + 0.5), s.at(back + 5.5), 1.5, 1.2, light=0.6), "grey")


@part("offhand-scimitar", "offhand-handaxe", "offhand-ember-dagger", slot="offhand", pack="offhand")
def second_weapon(p, on):
    """The shop's other second weapons: a scimitar, a hand axe or the Ember Dagger in the far hand."""
    if p.id == "offhand-scimitar":
        _sword(p, on, width=3.0, guard=2.6, grip=4.0, fittings="brass", curve=-1.6, point=5.0)
    elif p.id == "offhand-ember-dagger":
        L, s = _sword(p, on, width=2.4, guard=2.4, grip=4.5, point=6.0, pommel=1.0, steel="dark-iron", fittings="old-gold")
        L.trim(L.of("dark-iron") & canvas.edge(L.of("dark-iron"), "top"), "ember-glow", tone=BASE)
    else:
        from .weapons import _axe
        L = p["offhand"]
        s = spec(p.id, on)
        shaft(L, s.at(-5), s.at(s.length - 3), "wood", 1.0)
        _axe(L, s, s.length - 6.5, 5.5, 7.5, beard=1.5)
