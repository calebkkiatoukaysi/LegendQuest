"""
The clothes of the trades and the travellers: people with a calling of their own who aren't the
townsfolk in the street (a ship's captain, a busker) and those passing through (the refugees'
children). Base and Trim are each outfit's two biggest colours.
"""

from .. import canvas
from ..canvas import PX, PY, box, edge, limb
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import Wear
from .armor_cast import cuffs, hip_x, mantle
from .armor_player import knee_y, step, vest
from .armor_town import open_coat, shirt

np = canvas.np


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
