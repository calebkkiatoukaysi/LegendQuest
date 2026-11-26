"""
The pixel kit's figures: the game's own skeleton (Content/Characters/Parts/parts.json) laid on the
art-pixel grid for each build, and the parts drawn on it.

A *build* is a base (the man's or the woman's) and how much taller and broader than it someone is,
the game's Morph, rounded to the steps the creation screen moves in: two in a hundred of height
(about two art pixels) and four in a hundred of width (about one). Native pixel art can't be
stretched, so every body and everything worn on it is drawn again for each build it's needed in;
the generator is parametric, so that costs nothing but a moment. What's on the head is drawn for a
head size (four of them: a grown head and three smaller for the short and the young), and what's
held for a hand size, the same way.

A *part* is drawn as pieces, one for each bone it covers, keyed like the game's own
(RigComposer): a bone's name, or "cape", "weapon", "offhand", or "foot_near.side". Every piece of
every part on a build is drawn on the same grid about the same joints, so any armour, helm and
weapon line up on anyone in every pose.
"""

import json
import math
import os

from . import canvas, palette
from .canvas import Layer

ROOT = palette.ROOT
PARTS_JSON = os.path.join(ROOT, "Content", "Characters", "Parts", "parts.json")

_file = None


def parts_file():
    global _file
    if _file is None:
        with open(PARTS_JSON, encoding="utf-8") as f:
            _file = json.load(f)
    return _file


#: How many art pixels tall a standard adult stands (docs/pixel-art-brief.md §1).
STANDARD = 98.0

#: The steps a build's height and width are rounded to, in hundredths. PixelKit.BuildKey does the same sum.
HEIGHT_STEP, WIDTH_STEP = 2, 4

BASES = {"m": "base-male", "f": "base-female"}
LETTER = {v: k for k, v in BASES.items()}

#: The pieces' keys that aren't bones.
CAPE, WEAPON, OFFHAND, SIDE_FOOT = "cape", "weapon", "offhand", "foot_near.side"

#: The slots, back to front within a piece, as parts.json orders them.
SLOTS = ("cape", "body", "armor", "head", "face", "facial", "helm", "marks", "weapon", "offhand")


def snap(height, width):
    """A morph rounded to the build steps, as whole hundredths."""
    hp, wp = int(round(height * 100)), int(round(width * 100))
    return (hp + HEIGHT_STEP // 2) // HEIGHT_STEP * HEIGHT_STEP, (wp + WIDTH_STEP // 2) // WIDTH_STEP * WIDTH_STEP


def head_class(hp):
    """The head size a build of a height wears: 'a' a grown head, then 'b', 'c', 'd' smaller. The game's Morph.HeadScale, in four steps."""
    return "a" if hp >= 92 else "b" if hp >= 82 else "c" if hp >= 72 else "d"


#: How big each head size is against a grown one, and each hand size's held things.
HEAD_SCALE = {"a": 1.0, "b": 0.93, "c": 0.86, "d": 0.79}
HELD_SCALE = {"a": 1.0, "b": 0.9, "c": 0.8, "d": 0.68}


class Build:
    """A base and a morph on the build steps."""

    def __init__(self, base, hp=100, wp=100):
        self.base = base if base in BASES else LETTER[base]
        self.hp, self.wp = hp, wp
        self.H, self.W = hp / 100.0, wp / 100.0
        self.cls = head_class(hp)

    @staticmethod
    def of(base, height=1.0, width=1.0):
        hp, wp = snap(height, width)
        return Build(base, hp, wp)

    @property
    def key(self):
        return "%s/%03dx%03d" % (self.base, self.hp, self.wp)

    @property
    def head_key(self):
        return "%s/%s" % (self.base, self.cls)

    @property
    def held_key(self):
        return self.cls

    @property
    def base_id(self):
        return BASES[self.base]

    def __repr__(self):
        return "Build(%s)" % self.key

    def __eq__(self, other):
        return isinstance(other, Build) and self.key == other.key

    def __hash__(self):
        return hash(self.key)


class Figure:
    """A build's skeleton on the art-pixel grid: every joint and socket, in art pixels from the ground between the feet."""

    def __init__(self, build):
        self.build = build
        f = parts_file()
        b = f["bases"][build.base_id]
        scale = STANDARD / f["standardHeight"]
        root = b["sockets"]["root"]

        def at(p):
            return ((p[0] - root[0]) * build.W * scale, (p[1] - root[1]) * build.H * scale)

        #: Each joint by its own name (shoulder_near, knee_far ...).
        self.J = {name: at(p) for name, p in b["joints"].items()}
        #: Each socket (neck, crown, chest, back, hand.near, hand.far).
        self.S = {name: at(p) for name, p in b["sockets"].items()}
        #: Each bone's joint, by the bone's name: what the game turns its piece about.
        self.bone = {name: self.J[joint] for name, _, joint in f["bones"]}
        self.draw = list(f["draw"])
        self.male = build.base == "m"
        self.W, self.H = build.W, build.H
        self.cls = build.cls
        #: Where the head hangs: the neck socket, on a whole pixel. Everything on the head is drawn about it.
        self.neck = (int(round(self.S["neck"][0])), int(round(self.S["neck"][1])))
        self.hand_near = (int(round(self.S["hand.near"][0])), int(round(self.S["hand.near"][1])))
        self.hand_far = (int(round(self.S["hand.far"][0])), int(round(self.S["hand.far"][1])))
        self.back = (int(round(self.S["back"][0])), int(round(self.S["back"][1])))

    def meta(self):
        """What the game needs to pose this build: each bone's joint, and the anchors head and held parts hang from."""
        return {
            "joints": {name: [round(p[0], 3), round(p[1], 3)] for name, p in self.bone.items()},
            "anchors": {"neck": list(self.neck), "hand.near": list(self.hand_near), "hand.far": list(self.hand_far), "back": list(self.back)},
        }


class Anchor:
    """What a head or a held part is drawn about when it isn't on a build's own grid: only a point and a size."""

    def __init__(self, cls, base=None):
        self.cls = cls
        self.base = base
        self.male = base != "f"
        self.scale = HEAD_SCALE[cls]
        self.held = HELD_SCALE[cls]


#: Which anchor a slot's pieces are placed from, when they aren't drawn on a build's own grid.
SLOT_ANCHOR = {"head": "neck", "face": "neck", "facial": "neck", "helm": "neck", "marks": "neck", "weapon": "hand.near", "offhand": "hand.far"}

#: The most materials one part can use (four bits of each pixel).
MOST_MATERIALS = 16

#: The roles a material can have: the game swaps the ramp for the colour picked.
ROLES = ("skin", "hair", "eyes", "base", "trim")


class PartDef:
    """A part's own list of materials, shared by every build it's drawn in so a pixel's number means the same in each."""

    def __init__(self, pid, slot):
        self.id = pid
        self.slot = slot
        self.materials = []  # dicts: name, style, ramp, role, keep
        self._index = {}
        self.builds = {}  # key -> {piece key: (left, top, w, h, cells)}
        self.flags = {}

    def declare(self, name, key=None, style=None, role=None):
        """Names a material of this part's own: a colour not in the library, or one with a role (base, trim) and the colour it's drawn in until it's dyed."""
        if name in self._index:
            return self._index[name]
        if key is None:
            if name == "skin":
                style, ramp, role = "skin", palette.skin_ramp(palette.DEFAULT_SKIN), "skin"
            elif name == "hair":
                style, ramp, role = "hair", palette.ramp(palette.DEFAULT_HAIR, "hair"), "hair"
            elif name == "eyes":
                style, ramp, role = "cloth", palette.eye_ramp(palette.DEFAULT_EYES), "eyes"
            else:
                style, ramp = palette.material(name)
        elif key in palette.MATERIALS:
            lib_style, lib_key = palette.MATERIALS[key]
            style = style or lib_style
            ramp = palette.ramp(lib_key, style)
        else:
            style = style or "cloth"
            ramp = palette.ramp(key, style)
        if len(self.materials) >= MOST_MATERIALS:
            raise ValueError("%s uses more than %d materials" % (self.id, MOST_MATERIALS))
        self.materials.append(dict(name=name, style=style, ramp=ramp, role=role))
        self._index[name] = len(self.materials)
        return self._index[name]


class Part:
    """One part being drawn for one build (or head or hand size): its layers, one a piece."""

    def __init__(self, definition, fig):
        self.definition = definition
        self.fig = fig
        self.layers = {}

    @property
    def id(self):
        return self.definition.id

    def material(self, name):
        return self.definition.declare(name)

    def dye(self, role, key, style=None):
        """Says what this part's Base or Trim is drawn in until the player dyes it: a library material or a hex colour."""
        return self.definition.declare(role, key, style, role)

    def colour(self, name, key, style="cloth"):
        """A colour of this part's own."""
        return self.definition.declare(name, key, style)

    def specs(self):
        return [(i + 1, m) for i, m in enumerate(self.definition.materials)]

    def layer(self, key, bias=None):
        if key not in self.layers:
            far = key.startswith("arm_far") or key.startswith("hand_far") or key.startswith("leg_far") or key.startswith("foot_far")
            self.layers[key] = Layer(self, key, bias=(FAR_BIAS if far else 0.0) if bias is None else bias)
        return self.layers[key]

    def __getitem__(self, key):
        return self.layer(key)

    def finish(self, origin=(0, 0)):
        """Every piece tidied and cut: {key: (left, top, w, h, cells)}, placed from `origin` (an anchor, for a head or a held part)."""
        out = {}
        for key, layer in self.layers.items():
            cut = layer.finish()
            if cut is None:
                continue
            left, top, w, h, cells, keep = cut
            data = canvas.np.where(cells > 0, ((cells - 1) // palette.TONES) << 3 | ((cells - 1) % palette.TONES + 1) | (keep.astype(canvas.np.uint8) << 7), 0).astype(canvas.np.uint8)
            out[key] = (left - origin[0], top - origin[1], w, h, data)
        return out


#: How much darker the far arm and leg are drawn, so they sit back.
FAR_BIAS = -0.17


def decode(data):
    """A piece's bytes as (material index from 1, tone, keep) arrays; material 0 where it's clear."""
    np = canvas.np
    solid = data > 0
    mat = np.where(solid, ((data >> 3) & 15) + 1, 0)
    tone = np.where(solid, (data & 7) - 1, 0)
    return mat, tone, (data & 128) > 0
