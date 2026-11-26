"""
What the player starts in and can buy: the traveller's clothes (which also stand in for anyone
whose own clothes aren't drawn yet) and the shop's armours, each for the man's base and the woman's
(-f). Base and Trim are the two colours the player dyes.
"""

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, limb, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear

np = canvas.np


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
