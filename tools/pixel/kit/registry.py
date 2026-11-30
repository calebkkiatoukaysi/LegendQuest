"""
The kit's catalogue: every part that has native pixel art, by the id the game already knows it by
(parts.json's, or a recipe's or an item's for a part that was never painted), the function that
draws it, and the pack file it's saved in.

A drawing function is registered with @part and takes (part, on):

    @part("armor-traveller", "armor-traveller-f", slot="armor", pack="armor-player")
    def traveller(p, fig): ...

`on` is what it's drawn on, by the slot's scope:

    body, armor, cape              a rig.Figure: one build (use body.Body(fig) for its forms)
    head, face, facial, helm, marks  a head.Head: one head size on one base, the neck at (0, 0)
    weapon, offhand                a rig.Anchor: one hand size, the grip at (0, 0)

One function can draw several ids (a man's and a woman's copy of the same armour); p.id says which.
"""

import importlib
import pkgutil

from . import rig

SCOPE = {"body": "build", "armor": "build", "cape": "build", "head": "head", "face": "head", "facial": "head", "helm": "head", "marks": "head",
         "weapon": "held", "offhand": "held"}

#: Every pack file, in the order they're written. A batch of phase-two work owns whole packs, so two batches never write one file.
PACKS = ("body", "face", "face-foe", "hair", "extra", "helm", "helm-realm", "helm-foe", "armor-player", "armor-cast", "armor-town", "armor-trades", "armor-court", "armor-realm", "armor-foe",
         "cape", "cape-realm", "weapon", "weapon-realm", "weapon-prop", "offhand", "offhand-realm", "offhand-prop")


class Entry:
    def __init__(self, pid, slot, pack, func, bases, shield):
        self.id, self.slot, self.pack, self.func = pid, slot, pack, func
        self.scope = SCOPE[slot]
        #: The bases it can be drawn on ("m", "f"), for a part that isn't on a build's own grid.
        self.bases = bases
        self.shield = shield
        self.definition = rig.PartDef(pid, slot)


PARTS = {}


def part(*ids, slot, pack, bases=None, shield=False, replace=False):
    """
    Registers a drawing function for one or more part ids. With `replace`, it takes the place of
    another module's drawing of the same id whichever is loaded first (a part converted from a
    painted sprite, standing in for the kit's own drawing: parts/painted.py).
    """
    if pack not in PACKS:
        raise ValueError("%s: no pack called %s" % (ids[0], pack))

    def wrap(func):
        for pid in ids:
            if pid in PARTS:
                if PARTS[pid].replaces and not replace:
                    continue
                if PARTS[pid].replaces or not replace:
                    raise ValueError("%s is registered twice" % pid)
            on = bases
            if on is None and SCOPE[slot] == "head":
                # A library part's two copies: the man's id, and the woman's with -f.
                on = "f" if pid.endswith("-f") or pid.startswith("face-f") or pid.startswith("base-female") else "m" if _paired(pid) else "mf"
            PARTS[pid] = Entry(pid, slot, pack, func, on or "mf", shield)
            PARTS[pid].replaces = replace
        return func
    return wrap


def _paired(pid):
    """Whether a head part is one of the library's that comes in a man's copy and a woman's (-f), or is a man's face or head."""
    return pid.startswith(("hair-", "beard-", "jewel-", "skin-", "ears-", "horns-", "face-m", "base-male"))


def load_all():
    """Imports every module of parts, so each registers its own."""
    from . import parts
    for info in pkgutil.walk_packages(parts.__path__, parts.__name__ + "."):
        importlib.import_module(info.name)
    return PARTS
