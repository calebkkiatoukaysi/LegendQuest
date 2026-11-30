"""
Cuts the character parts made in ChatGPT into the game's sockets and atlases: the two bases and every
face, hair, helm, armor, cape, weapon and off-hand item there is.

    python tools/import_parts.py           # import everything in tools/source/characters
    python tools/import_parts.py --check   # say what's out of date and change nothing (exit 1 if anything is)

Every part is an edit of a base (Story/13-art-prompts.md §2.3), so it lines up with the base pixel
for pixel, on the base's 1024 x 1536 canvas on solid black. This:

  - measures each base's sockets, the points parts hang from: root (the ground between the feet),
    neck (the middle of the jaw seam, where the head sits), crown, chest, back (where a cape hangs),
    and the near and far hands (the near one holds the weapon); and the box round the head that
    the portraits crop;
  - keys each base off its black and splits it at the jaw seam into its body, which goes a little
    way up under the jaw so a smaller head never leaves a gap, and its bald head, the face of
    anyone without one; the body's skin mask goes with it, so the game can tint it to a face's skin,
    and the base's skin tone (its cheeks), which a skin picked on the creation screen is against;
  - draws everyone's head as the mannequin's own: the blank-faced base (base-male-blank.png and
    base-female-blank.png, edits of the bases with the features taken off) once there is one, the
    base's own head till then. Nobody's head changes shape, so a hair or a helm fits every head;
  - cuts each face (tools/source/characters/faces/<id>.png, an edit of the blank base, from
    tools/part_sheet.py or one edit at a time) into its layer: everything above the seam, and below
    it whatever ChatGPT painted that isn't the base's body, a beard falling past the jaw. A face
    painted the old way, head and hair together (faces/head-and-hair/<id>.png, an edit of the base
    with its features), is split: its hair on the scalp becomes the part hair-<x>, and the rest,
    eyebrows and a man's beard with it, stays the face;
  - cuts each hair and helm (hairs/hair-<x>.png, helms/helm-<x>.png, edits of the blank base) into
    what it painted on and round the head. Hair and helm are one slot, what's on the head: a helm
    with hair showing has it painted in; It measures the face's
    skin against the base's on the lower face and the top of the neck, and fades the hair out where
    a sheet's cell cut it off. Its mask has its skin, its hair (what isn't the bald head: hair,
    eyebrows, a beard) and its eyes (the coloured part of where the base's eyes are), with the tone
    the hair and the eyes were painted, so the game can dye them;
  - cuts each armor (tools/source/characters/armors/<id>.png) into its layer: the whole figure from
    the jaw down, like the base's body. Its mask has its skin, where the outfit leaves the base's
    skin showing, so the game tints it to the face's; and its Base and Trim, the two biggest
    materials it's made of by colour (materials), with the tone each was painted, so the game can
    dye them to the colours the player picks. An armor painted in pieces (armors/<id>/<bone>.png,
    cut by tools/body_parts.py, each already on its bone at rest) is taken as it is, a piece a bone,
    its skin and its Base and Trim found the same way over all its pieces at once (pieced_armor);
  - cuts each cape (capes/cape-<x>.png) into what it painted in the black behind and round the
    figure, grown a few pixels in under the body's edge, with its Base and Trim to dye; and each
    weapon and off-hand item (weapons/weapon-<x>.png, weapons/offhand-<x>.png) into the changed
    pieces that reach a hand, leaving out the base's fingers where ChatGPT redrew them;
  - cuts each base's body and every armor into the skeleton's pieces (tools/rig/skeleton.py), one
    per bone, each with what the pieces in front of it hide filled in, so the game can turn them
    about their joints and play the clips (tools/rig/clips.py, written to clips.json beside the
    parts); an armor is cut where its base is, so it moves with the body under it;
  - shrinks every layer to PART_SCALE on the canvas's own grid, so a part drawn at its socket lands
    on the pixel it was painted on, records each one's pivot (its socket in its own pixels), and
    packs them into atlas pages, one set per slot;
  - with VECTOR on (or --vector for one run), redraws every layer as vector art first
    (tools/vectorize.py): flat cel colours and smooth lines, drawn back at full size before it's
    shrunk. The masks, skins and sockets are still measured off the painted pictures. Each part's
    shapes are kept in VECTOR_CACHE, by what they were made from, so only a part that's changed is
    traced again;
  - reads the recipes (§7) and writes Content/Characters/Parts/parts.json: the scale, the sockets,
    every part's page, rectangle, socket and pivot, and every recipe;
  - rewrites its own sections of Content/Content.mgcb and ASSETS.md, and takes out what it no
    longer makes;
  - saves previews in shots/art/parts/: the sockets on each base, every face on its base the way
    the portraits crop it, every face's layer alone, and every recipe with a face put together at
    its sockets and morph, the way Characters/Parts/RigComposer.cs does it.

The game puts the characters together from these (Characters/Parts). Only needs CPython and numpy,
and nothing in it is random, so the same sources always give the same bytes.
"""

import argparse
import copy
import glob
import hashlib
import json
import os
import pickle
import re
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import import_character as ic  # noqa: E402  (its PNG reader and writer, masks, resampling, game data and section writer)
sys.path.insert(0, os.path.join(HERE, "rig"))
import skeleton as K  # noqa: E402  (the joints, and the cut into the bones' pieces)
import clips as CL  # noqa: E402  (the clip library the game plays)

ROOT = os.path.dirname(HERE)
SOURCE = os.path.join(ROOT, "tools", "source", "characters")
PARTS = os.path.join(ROOT, "Content", "Characters", "Parts")
MANIFEST = os.path.join(PARTS, "parts.json")
CLIPS = os.path.join(PARTS, "clips.json")
STORY = os.path.join(ROOT, "Story", "13-art-prompts.md")
PREVIEWS = os.path.join(ROOT, "shots", "art", "parts")

#: The bases' canvas, and how tall the standard adult on it stands from the crown (y 115) to the soles (y 1466).
CANVAS = (1024, 1536)
STANDARD = 1351
#: The scale the parts are kept at: half the canvas, so a standard adult is 675.5 pixels tall,
#: enough for a portrait's well to shrink the face rather than blow it up.
PART_SCALE = 0.5

BASES = ("base-male", "base-female")
#: The jaw seam (§2.3): from under the ear to the chin. Above it is the face's (or the helm's), below it the body's.
SEAM = {"base-male": ((490, 262), (566, 304)), "base-female": ((482, 292), (553, 330))}
#: Where to look for each hand (the near one is the lit one on the left), and the shoulder line.
NEAR_HAND = {"base-male": (256, 765, 373, 869), "base-female": (270, 768, 368, 872)}
FAR_HAND = {"base-male": (676, 760, 769, 863), "base-female": (669, 772, 753, 869)}
SHOULDERS = {"base-male": 335, "base-female": 370}
#: How far above the seam the body goes, under the jaw, in the canvas's pixels.
SKIRT = 10

#: Every socket a base has, and the slot each part hangs from which socket.
SOCKETS = ("root", "neck", "crown", "chest", "back", "hand.near", "hand.far")
SLOT_SOCKET = {"body": "root", "head": "neck", "face": "neck", "facial": "neck", "armor": "root", "cape": "back", "helm": "neck",
               "marks": "neck", "weapon": "hand.near", "offhand": "hand.far"}
#: The folders under tools/source/characters a slot's parts are in.
FOLDERS = {"face": "faces", "armor": "armors", "hair": "hairs", "helm": "helms", "cape": "capes", "weapon": "weapons",
           "offhand": "weapons", "beard": "extras", "jewel": "extras", "skin": "extras", "ears": "extras", "horns": "extras"}
#: The extras (§4.10), by the first word of their ids: what slot each is in, and what of it the game
#: dyes: a beard and furred ears the hair's colour, a scar, freckles or a Sylvan's ears the skin's,
#: jewellery and horns as painted. The library's hairs and extras are painted on both bases: the
#: woman's copy is the man's id and -f (pair_basis).
EXTRAS = {"beard": ("facial", "hair"), "jewel": ("facial", None), "skin": ("facial", "skin"),
          "ears": ("marks", "ears"), "horns": ("marks", None)}

# The faces painted before the head was fixed, head and hair together on the bases with their
# features: each is split into its face and its hair (split_face).
OLD_FACES = os.path.join(SOURCE, "faces", "head-and-hair")
# The blank-faced bases the new faces, hairs and helms are painted on, beside the bases.
BLANK = "%s-blank.png"
# Splitting an old face: on the front of the head (from FRONT of the way across the head box), the
# eyebrows (from BROWS of the head's height above the eyes down to them) and, on a man, a beard
# (from NOSE of the head's height below the eyes down) stay with the face; the rest of the hair goes.
FRONT = 0.42
BROWS = 0.10
NOSE = 0.06
# An old face's hair is made a part when it's at least this many pixels; a hair or helm is the
# changed pieces within HEAD_REACH of the head.
HAIR_LEAST = 400
HEAD_REACH = 6

# Whether the parts are redrawn as vector art (tools/vectorize.py) before they're shrunk, and where
# each one's shapes are kept between runs (out of git: they're made from the pictures here).
VECTOR = False
VECTOR_CACHE = os.path.join(ROOT, "tools", ".cache", "vector")

# §7.1's slots, as the game's EquipmentSlot names them in parts.json, and the part slot each fills.
GEAR_SLOTS = {"body": ("body", "armor"), "cloak": ("cloak", "cape"), "head": ("head", "helm"),
              "main hand": ("mainhand", "weapon"), "off hand": ("offhand", "offhand")}
#: The largest an atlas page is.
PAGE = 2048
PAD = 2

#: Keying: the brightest a pixel can be and still be background, the smallest closed-in black that's
#: a gap in the figure, how far round a pixel to look for the figure's colour at its edge, and the
#: least that colour is taken to be.
BLACK = 10
HOLE = 50
EDGE_REACH = 2
EDGE_FLOOR = 24
#: Below the seam: how different from the (tinted) base a pixel has to be to be the face's, the
#: opening that keeps out the base's outlines ChatGPT moved a pixel or two, how far a kept piece
#: grows back along its thin ends, and the biggest gap between strands that's filled.
CHANGED = 48
THIN = 2
#: A hair's, a helm's or an extra's opening (head_piece): lighter, as tools/part_sheet.py cuts them
#: clean already, so a wisp of hair a few pixels wide stays.
PIECE_THIN = 1
#: The width of a shade of skin, in green and blue against red, when looking for a face's commonest.
CHROMA = 0.03
REGROW = 8
GAP = 400
#: A hair painted over the bald head's outline leaves a thin gap along it (the hair's dark there is
#: the outline's, so it looks unchanged), and the sheet's cut takes a hair's pale highlights beside
#: the head for ChatGPT's head drawn bigger, leaving a hole. A hair's gaps up to HAIR_CLOSE pixels
#: wide are closed, and its holes up to HAIR_HOLE pixels within HAIR_NEAR of the head's outline,
#: with HAIR_RING of their edge on the hair, are filled, both in the hair's own colour round them.
HAIR_CLOSE, HAIR_HOLE, HAIR_NEAR, HAIR_RING = 3, 3000, 30, 0.85
#: A gap between a hair and who it's on (hair_slivers): HAIR_SLIVER pixels or fewer enclosed by the
#: two, or HAIR_CRACKED or fewer in a pocket between hair and head with a mouth narrower than twice HAIR_CRACK.
HAIR_SLIVER, HAIR_CRACK, HAIR_CRACKED = 2500, 12, 2500
#: A fleck of the head left in a hair (hair_flecks): this many pixels or fewer, this deep inside the
#: hair, and within this of the blank head's own colour there in every channel.
HAIR_FLECK, HAIR_FLECK_IN, HAIR_FLECK_SAME = 260, 3, 18
#: How dark what fills such a gap is, against the hair's edge beside it.
HAIR_UNDER = 0.88
#: Specks of near black (brightest channel HAIR_SPECK_DARK or less, HAIR_SPECK pixels or fewer)
#: with the hair all round them are ChatGPT's bigger head showing through, never the hair (its
#: lines are a deep brown): they take the hair's colour round them too.
HAIR_SPECK_DARK, HAIR_SPECK = 24, 40
#: How far up from the bottom of a sheet's cell hair fades out, where the cell cut it off, and how
#: much of its top and sides is left out, where its grey lines can be.
FADE = 28
EDGE = 6
#: How near the head a separate piece (a loose strand, an earring) has to be to stay.
NEAR = 12
#: A held piece (a weapon, an off-hand item) is the changed pieces that come within HAND_REACH of
#: either hand's middle (a fist is about 120 by 100, so this reaches a little past its edges, where a
#: blade or a pommel starts); a cape is grown UNDER pixels in under the body's edge, in its own
#: colours, so the body's soft edge never shows the background through it.
HAND_REACH = 90
UNDER = 4
#: An armor's skin: how far from the base's own pixel it can be and still be all skin, and how much
#: further it fades to none.
SKIN_SAME = 20
SKIN_FADE = 40

# Telling an outfit's materials apart, for its Base and Trim (materials). The outlines split it
# into regions, garment pieces, of at least REGION pixels (gaps in them up to GAP_SEAL * 2 wide
# closed); regions whose colours (L*a*b*, lightness
# counting MATERIAL_LIGHTNESS as much as hue and chroma) are within MATERIAL_SAME are one material,
# and a smaller region within MATERIAL_NEAR of a material's colour goes with it.
REGION = 60
GAP_SEAL = 2
MATERIAL_LIGHTNESS = 0.5
MATERIAL_SAME = 15.0
MATERIAL_NEAR = 22.0
# Lines: darker than LINE_L, or darker than DIM_L and greyer than DIM_C (L* and chroma).
LINE_L = 12.0
DIM_L, DIM_C = 24.0, 7.0
# A dye channel is a material with at least this share of what can be dyed, no darker than this luma.
LEAST_MATERIAL = 0.04
TONE_FLOOR = 0.1
# A face: its skin and hair told apart by which they're nearer (a colour distance like
# MATERIAL_SAME's), the hair no further than HAIR_FAR from its own colours, and in pieces of
# HAIR_SPECK or more. Its eyes: within EYE_REACH of the base's irises (bluer than they're red by
# EYE_BLUE), the whites (lighter than WHITE_L, greyer than WHITE_C) and what's coloured within
# IRIS_REACH of them that's no nearer the skin than IRIS_SKIN.
HAIR_FAR = 30.0
FACE_EDGE, FACE_EDGE_REACH = 10.0, 3
THICK_HAIR = 2
HAIR_SPECK = 40
EYE_BLUE = 25
EYE_REACH = 14
WHITE_L, WHITE_C = 72.0, 18.0
IRIS_REACH = 9
IRIS_SKIN = 18.0
# A face painted on a blank base, which has no eyes of its own to say where a face's go
# (brows_and_irises): its brows and eyes are in these rows and columns of the head box (fractions
# of it), above the mouth. Its whites are lighter than CREAM_L and greyer than CREAM_C (ChatGPT
# often paints them cream, but the skin is twice as coloured); an iris is a solid shape within
# IRIS_REACH of them, between IRIS_L in lightness, coloured past IRIS_C, of IRIS_LEAST pixels or
# more with IRIS_INSIDE of them that near; a brow is a solid shape darker than BROW_L and greyer
# than BROW_C (a scar is redder), of BROW_LEAST pixels or more, over the lids.
FEATURE_ROWS, FEATURE_COLUMNS = (0.28, 0.76), (0.28, 1.02)
CREAM_L, CREAM_C = 76.0, 32.0
IRIS_L, IRIS_C, IRIS_LEAST, IRIS_INSIDE = (9.0, 56.0), 12.0, 15, 0.85
BROW_L, BROW_C, BROW_LEAST = 40.0, 32.0, 40
# The upper lid, its lashes and a liner are within LID pixels over the top of an eye, and reach
# EYE_SPREAD past its corners; a brow is above that.
LID, EYE_SPREAD = 7, 14
# A brow painted darker than this (its tone's brightness, 0 to 1) has its specks pulled in to its
# tone before it's dyed (face_layer).
BROW_TEXTURE = 0.12
# How far a brow is grown back down under the lid line, and how close to an eye it can come.
BROW_REGROW, BROW_GAP, BROW_TINT = 12, 4, 8.0
# A head and a face fade out over SEAM_FEATHER pixels down to the jaw seam (less than SKIRT, so
# the body's under all of it). A face on the blank keeps the blank's outline: what's darker than
# OUTLINE_DARK (0 to 1) within OUTLINE_BAND of the head's edge.
SEAM_FEATHER = 8
OUTLINE_BAND, OUTLINE_DARK = 5, 0.3

A_BEGIN = "<!-- character parts: written by tools/import_parts.py; don't edit between these two lines -->"
A_END = "<!-- end character parts -->"
A_ANCHOR = "## Tiles and props"
M_BEGIN = "#------------ Characters/Parts: written by tools/import_parts.py ------------#"
M_END = "#---------------------------- end Characters/Parts ----------------------------#"
CREDIT = "supplied by Caleb Kiatoukaysi, made in ChatGPT; cut by tools/import_parts.py"
#: The parts that weren't made in ChatGPT: tools/source/characters/generated.json lists the ids
#: (armors, weapons) made with another image model at the owner's request, and says so here.
CREDIT_GENERATED = ("made with Google's Gemini image model by Claude, at Caleb Kiatoukaysi's request (2026-11-19), "
                    "from the art brief's prompt; cut by tools/import_parts.py")
CREDIT_MIXED = ("supplied by Caleb Kiatoukaysi, made in ChatGPT, but for the parts tools/source/characters/generated.json "
                "lists, made with Google's Gemini image model at his request; cut by tools/import_parts.py")


def generated():
    """The ids of the parts made with another image model than ChatGPT (generated.json), or none."""
    path = os.path.join(ROOT, "tools", "source", "characters", "generated.json")
    return set(json.load(open(path, encoding="utf-8"))["ids"]) if os.path.exists(path) else set()


def credit(part):
    return CREDIT_GENERATED if part in generated() else CREDIT


def fail(message):
    print("import_parts: " + message, file=sys.stderr)
    sys.exit(1)


def rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


# --------------------------------------------------------------------------- #
# The prompt book: what each part edits, and the recipes
# --------------------------------------------------------------------------- #

def story():
    with open(STORY, encoding="utf-8") as f:
        return f.read().replace("\r\n", "\n")


def basis(text):
    """{part id: the id it edits}, from each entry's **Basis:** line; and for each of the library's
    hairs and extras painted on the man, its pair on the woman (<id>-f), on her blank base."""
    out = {}
    for m in re.finditer(r"^#### `([a-z0-9.-]+)` ·[^\n]*\n+\*\*Basis:\*\* Edits `([a-z0-9.-]+)`", text, re.M):
        out[m.group(1)] = m.group(2)
    # The cut-out rig's templates (tools/body_parts.py) are each one base's: a body or an armor
    # painted in pieces is that base's.
    for who, name in (("man", "base-male"), ("woman", "base-female")):
        out.setdefault("body-parts-" + who, name)
        out.setdefault("armor-parts-" + who, name)
    for pid, edited in list(out.items()):
        if edited == "base-male-blank" and re.match(r"(hair-\d\d|(?:jewel|skin|ears|horns)-[a-z0-9-]+)$", pid) and not pid.endswith("-f"):
            out.setdefault(pid + "-f", "base-female-blank")
    out.update(pixel_runtime().get("basis", {}))
    return out


def pixel_runtime():
    """Reviewed pixel-source additions kept separate from the original prompt book."""
    path = os.path.join(SOURCE, "pixel-runtime.json")
    if not os.path.exists(path):
        return {}
    with open(path, encoding="utf-8") as stream:
        return json.load(stream)


def base_of(part, edits):
    """Which base a part is on: the one it edits, or the one the part it edits is on."""
    seen = set()
    while part not in BASES:
        if part in seen or part not in edits:
            return None
        seen.add(part)
        part = edits[part]
    return part


def table(text, start, end):
    """The rows of the markdown table between two headings, as lists of cells, `—` as None and
    the backticks off."""
    a, b = text.index(start), text.index(end)
    out = []
    for line in text[a:b].split("\n"):
        if line.startswith("| `"):
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            out.append([None if c in ("—", "-", "") else c.strip("`") for c in cells])
    return out


def gear(text, edits):
    """§7.1: what each item draws on each base, as [{"item", "slot", "parts": {base: part or
    None}}]. A part has to be in the book, in the slot the item's slot fills, and an armor on the
    base it's listed under."""
    out, seen = [], set()
    for cells in table(text, "\n### 7.1 ", "\n### 7.2 "):
        if len(cells) != 4:
            fail("§7.1's row for %s should have 4 cells: item, slot, man, woman" % cells[0])
        item, slot, man, woman = cells
        if slot not in GEAR_SLOTS:
            fail("§7.1 puts %s in the slot %r; it's one of %s" % (item, slot, ", ".join(GEAR_SLOTS)))
        name, part_slot = GEAR_SLOTS[slot]
        if (item, name) in seen:
            fail("§7.1 has %s in the %s twice" % (item, slot))
        seen.add((item, name))
        parts = {}
        for base, part in (("base-male", man), ("base-female", woman)):
            check_gear_part(part, part_slot, base if part_slot == "armor" else None, edits, "§7.1's %s (%s)" % (item, slot))
            parts[base] = part
        out.append({"item": item, "slot": name, "parts": parts})
    return out


def own_gear(text, edits, book):
    """§7.2: the party's own pieces for their starting kit, as {recipe: [{"slot", "item", "part"
    or None}]}."""
    out = {}
    for cells in table(text, "\n### 7.2 ", "\n## 8."):
        if len(cells) != 4:
            fail("§7.2's row for %s should have 4 cells: who, slot, item, part" % cells[0])
        who, slot, item, part = cells
        if who not in book:
            fail("§7.2 gives %s their own gear, but there's no recipe %s in §7" % (who, who))
        if slot not in GEAR_SLOTS:
            fail("§7.2 puts %s's %s in the slot %r; it's one of %s" % (who, item, slot, ", ".join(GEAR_SLOTS)))
        name, part_slot = GEAR_SLOTS[slot]
        rows = out.setdefault(who, [])
        if any(r["slot"] == name and r["item"] == item for r in rows):
            fail("§7.2 has %s's %s in the %s twice" % (who, item, slot))
        face = book[who]["face"]
        check_gear_part(part, part_slot, base_of(face, edits) if part_slot == "armor" and face else None, edits,
                        "§7.2's %s (%s, %s)" % (who, item, slot))
        rows.append({"slot": name, "item": item, "part": part})
    return out


def check_gear_part(part, slot, base, edits, what):
    if part is None:
        return
    if not part.startswith(slot + "-"):
        fail("%s draws %s, which isn't a %s part" % (what, part, slot))
    if part not in edits:
        fail("%s draws %s, which isn't a part in Story/13-art-prompts.md" % (what, part))
    if base and base_of(part, edits) != base:
        fail("%s draws %s, painted on %s, where it has to be on %s" % (what, part, base_of(part, edits), base))


RECIPE_SLOTS = ("face", "armor", "cape", "helm", "weapon", "offhand")


def swatch_names():
    """{"skin" | "hair" | "eyes": [names]}: the game's swatches (Characters/Parts/Swatches.cs), which
    a recipe's colours are named from."""
    text = open(os.path.join(ROOT, "Characters", "Parts", "Swatches.cs"), encoding="utf-8").read()
    out = {}
    for channel, prop in (("skin", "Skin"), ("hair", "Hair"), ("eyes", "Eyes")):
        block = re.search(r"Swatch> %s \{ get; \} = new Swatch\[\]\s*\{(.*?)\};" % prop, text, re.S)
        if not block:
            fail("Characters/Parts/Swatches.cs has no %s swatches" % prop)
        out[channel] = re.findall(r'new\("([A-Z ]+)"', block.group(1))
    return out


def colours(cell, rid, names):
    """A recipe's Colours cell ("skin TAN, hair CHESTNUT, eyes GREEN", any of the three, or "—") as
    {"skin": name, ...}, each a swatch the game has."""
    out = {}
    if cell.strip() in ("", "—", "-"):
        return out
    for part in cell.split(","):
        m = re.match(r"\s*(skin|hair|eyes)\s+([A-Z][A-Z ]*?)\s*$", part)
        if not m:
            fail("§7's row for %s has colours I can't read: %r (skin NAME, hair NAME, eyes NAME)" % (rid, cell))
        channel, name = m.groups()
        if name not in names[channel]:
            fail("§7's row for %s colours its %s %s, which isn't one of the game's swatches: %s"
                 % (rid, channel, name, ", ".join(names[channel])))
        out[channel] = name
    return out


def recipes(text):
    """{id: recipe} from §7's table, its columns found by their headings: the part in each slot
    (None for an empty one; the Helm column is what's on the head, a hair or a helm), the morph and
    the colours (the skin, hair and eyes it's recoloured to, by swatch name; {} for as painted)."""
    start, end = text.index("\n## 7."), text.index("\n### 7.1 ")
    out = {}
    columns = None
    names = swatch_names()
    for line in text[start:end].split("\n"):
        cells = [c.strip() for c in line.strip().strip("|").split("|")]
        if line.startswith("| Id |"):
            columns = [c.lower().split(" ")[0] for c in cells]
            continue
        if not line.startswith("| `") or columns is None or len(cells) != len(columns):
            continue
        row = dict(zip(columns, cells))
        morph = re.match(r"([\d.]+)\s*×\s*([\d.]+)", row.get("morph", ""))
        if not morph:
            fail("§7's row for %s has no morph (h × w): %s" % (cells[0], row.get("morph")))
        recipe = {slot: (None if row.get(slot, "—") in ("—", "-", "") else row[slot].strip("`")) for slot in RECIPE_SLOTS}
        recipe["morph"] = [float(morph.group(1)), float(morph.group(2))]
        recipe["tints"] = colours(row.get("colours", ""), cells[0].strip("`"), names)
        recipe["extras"] = re.findall(r"`([a-z0-9.-]+)`", row.get("extras", ""))
        out[cells[0].strip("`")] = recipe
    if not out:
        fail("no recipes in Story/13-art-prompts.md §7")
    for name, changes in pixel_runtime().get("recipes", {}).items():
        if name not in out:
            fail("pixel-runtime.json names an unknown recipe: " + name)
        out[name].update(changes)
    return out


# --------------------------------------------------------------------------- #
# Pictures
# --------------------------------------------------------------------------- #

def load(path):
    """A source picture as H x W x 3 0-255 ints, flattened onto black if it carries alpha."""
    rgba, own_alpha = ic.read_png(path)
    rgb = rgba[:, :, :3].astype(np.int32)
    if own_alpha:
        rgb = (rgb * rgba[:, :, 3:4].astype(np.int32) + 127) // 255
    if rgb.shape[:2] != (CANVAS[1], CANVAS[0]):
        fail("%s is %dx%d, not the bases' %dx%d" % (rel(path), rgb.shape[1], rgb.shape[0], CANVAS[0], CANVAS[1]))
    return rgb


def seam_line(base):
    """The seam's height in every column: the line between its ends, running on level past them."""
    (x0, y0), (x1, y1) = SEAM[base]
    return np.interp(np.arange(CANVAS[0]), [x0, x1], [y0, y1])


def rows():
    return np.arange(CANVAS[1])[:, None]


def erode(mask, steps):
    return ~ic.grow(~mask, steps)


def bbox(mask):
    ys, xs = np.nonzero(mask)
    if len(ys) == 0:
        return None
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def key_black(rgb):
    """A picture on solid black as straight colour (0-255) and alpha (0 to 1). Whatever the edge
    reaches through near-black pixels is background, so the figure's own darks (black hair, its
    outline) stay solid. A background pixel beside the figure is the figure's colour there blended
    with black, so its alpha is how much of that colour it holds, and its colour is that colour: the
    black comes back out, and a pale edge with no outline (white hair) keeps no grey fringe."""
    bright = rgb.max(axis=2)
    dark = bright <= BLACK
    labels, _ = ic.components(dark)
    border = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
    # Background is what the edge reaches, and any closed-in black big enough and thick enough to be
    # a gap in the figure (between an arm and the body) rather than a dark in it: a pupil, a fold of
    # hair, or an outline drawn nearly black, which is long but thin.
    sizes = np.bincount(labels.ravel())
    thick = np.unique(labels[erode(dark, 2)])
    holes = np.intersect1d(np.nonzero(sizes >= HOLE)[0], thick)
    background = np.isin(labels, np.union1d(border[border > 0], holes[holes > 0]))
    figure = ~background
    edge = ic.grow(figure, EDGE_REACH) & background
    colour = rgb.astype(np.float64)
    alpha = figure.astype(np.float64)
    if edge.any():
        beside = ic.local_mean(colour, figure.astype(np.float64), (EDGE_REACH, EDGE_REACH + 2))
        near = beside[edge]
        strength = np.maximum(near.max(axis=1), EDGE_FLOOR)
        a = np.clip(bright[edge] / strength, 0.0, 1.0)
        alpha[edge] = a
        colour[edge] = np.where(a[:, None] > 0, np.clip(rgb[edge] / np.maximum(a, 1e-6)[:, None], 0, 255), 0)
    colour[alpha == 0] = 0
    return colour, alpha


def skin_weight(rgb):
    """How much each pixel is the base's skin (0 to 1): warm, well saturated and not dark. The
    underwear is greyer, the outlines darker and the eyes blue, so none of them are."""
    c = rgb.astype(np.float64)
    hi, lo = c.max(axis=2), c.min(axis=2)
    sat = (hi - lo) / np.maximum(hi, 1.0)
    warm = (c[:, :, 0] >= c[:, :, 1]) & (c[:, :, 1] >= c[:, :, 2])
    return warm * ic.smoothstep(0.33, 0.42, sat) * ic.smoothstep(60.0, 100.0, hi)


class Layer:
    """A part at PART_SCALE, trimmed to what's there: straight RGBA, its top left on the scaled
    canvas, and its mask (the same size) if it has one: red its skin; green and blue its two dye
    channels, an armor's Base and Trim or a face's hair and eyes."""

    def __init__(self, rgba, at, mask=None):
        self.rgba, self.at, self.mask = rgba, at, mask

    @property
    def size(self):
        return self.rgba.shape[1], self.rgba.shape[0]


def shrink(colour, alpha, mask=None):
    """A full-size layer at PART_SCALE. The box it's cut from is whole pixels of the scaled canvas,
    so a layer put back at its `at` is exactly where it was painted; the filter is Mitchell's, on
    premultiplied colour, so the edges neither darken nor fringe."""
    box = bbox(alpha > 0)
    if box is None:
        fail("a layer has nothing in it")
    x0, y0, x1, y1 = box
    w, h = int(round(CANVAS[0] * PART_SCALE)), int(round(CANVAS[1] * PART_SCALE))
    ox0, oy0 = max(0, int(np.floor(x0 * PART_SCALE)) - 2), max(0, int(np.floor(y0 * PART_SCALE)) - 2)
    ox1, oy1 = min(w, int(np.ceil(x1 * PART_SCALE)) + 2), min(h, int(np.ceil(y1 * PART_SCALE)) + 2)
    source = (ox0 / PART_SCALE, oy0 / PART_SCALE, (ox1 - ox0) / PART_SCALE, (oy1 - oy0) / PART_SCALE)
    size = (ox1 - ox0, oy1 - oy0)
    premultiplied = np.concatenate([colour / 255.0 * alpha[:, :, None], alpha[:, :, None]], axis=2)
    small = ic.straight(ic.resample(premultiplied, source, size))
    sx0, sy0, sx1, sy1 = bbox(small[:, :, 3] > 0)
    rgba = small[sy0:sy1, sx0:sx1]
    channels = None
    if mask is not None:
        mask = mask if mask.ndim == 3 else np.stack([mask, np.zeros(mask.shape), np.zeros(mask.shape)], axis=2)
        channels = np.full(rgba.shape, 255, np.uint8)
        for k in range(3):
            if mask[:, :, k].any():
                small_k = ic.resample(np.repeat(mask[:, :, k:k + 1], 4, axis=2), source, size)[sy0:sy1, sx0:sx1, 0]
                channels[:, :, k] = np.rint(np.clip(small_k, 0.0, 1.0) * 255.0)
            else:
                channels[:, :, k] = 0
    return Layer(rgba, (ox0 + sx0, oy0 + sy0), channels)


#: Where a body painted in pieces is (tools/body_parts.py), under SOURCE: <BODIES>/<base>/<bone>.png.
BODIES = "bodies"


def piece_picture(path):
    """A piece cut by tools/body_parts.py, at rest on its base's canvas: (straight colour 0 to 255,
    alpha 0 to 1). It carries its own alpha; one on black (cut before it did) is keyed off it."""
    rgba, own = ic.read_png(path)
    if own:
        alpha = rgba[:, :, 3].astype(np.float64) / 255.0
        colour = rgba[:, :, :3].astype(np.float64)
        colour[alpha == 0] = 0
        return colour, alpha
    return key_black(rgba[:, :, :3].astype(np.int32))


def painted_pieces(base):
    """A body painted in pieces (tools/body_parts.py), each on the base's canvas at rest: (the body
    without its head as one Layer, for the previews; the head's Layer; {bone: Layer} at PART_SCALE,
    as cut_pieces gives; and each bone's labels at PART_SCALE, as cut_pieces gives an armor's cut)."""
    import body_parts
    folder = os.path.join(SOURCE, BODIES, base)
    w, h = int(round(CANVAS[0] * PART_SCALE)), int(round(CANVAS[1] * PART_SCALE))
    pieces, labels = {}, {b: np.zeros((h, w), bool) for b, _, _ in K.BONES}
    colour_all, alpha_all, skin_all = np.zeros(CANVAS[::-1] + (3,)), np.zeros(CANVAS[::-1]), np.zeros(CANVAS[::-1])
    head = None
    for bone in body_parts.DRAW:
        colour, alpha = piece_picture(os.path.join(folder, bone + ".png"))
        skin = skin_weight(colour) * (alpha > 0.99)
        if bone == "head":
            head = shrink(colour, alpha, skin)
            continue
        pieces[bone] = shrink(colour, alpha, skin)
        a = ic.resample(np.repeat(alpha[:, :, None], 4, axis=2), (0, 0, CANVAS[0], CANVAS[1]), (w, h))[:, :, 0]
        labels[bone] = a > 0.5
        colour_all = colour * alpha[:, :, None] + colour_all * (1.0 - alpha[:, :, None])
        skin_all = skin * alpha + skin_all * (1.0 - alpha)
        alpha_all = alpha + alpha_all * (1.0 - alpha)
    straight = colour_all / np.maximum(alpha_all, 1e-6)[:, :, None]
    return shrink(straight, alpha_all, skin_all), head, pieces, labels


def cut_pieces(base, colour, alpha, mask=None, prior=None):
    """A figure on its base's canvas (colour 0 to 255, alpha 0 to 1, and its mask, 0 to 1, if it has
    one) shrunk to PART_SCALE as shrink does and cut into the skeleton's pieces there:
    ({bone: Layer}, its labels). `prior` is its base body's labels: an armor is cut where its base is,
    so it moves with the body under it."""
    w, h = int(round(CANVAS[0] * PART_SCALE)), int(round(CANVAS[1] * PART_SCALE))
    whole, size = (0, 0, CANVAS[0], CANVAS[1]), (w, h)
    premultiplied = np.concatenate([colour / 255.0 * alpha[:, :, None], alpha[:, :, None]], axis=2)
    small = ic.straight(ic.resample(premultiplied, whole, size)).astype(np.float64)
    channels = [small[:, :, :3]]
    if mask is not None:
        mask = mask if mask.ndim == 3 else np.stack([mask, np.zeros(mask.shape), np.zeros(mask.shape)], axis=2)
        for k in range(3):
            shrunk = ic.resample(np.repeat(mask[:, :, k:k + 1], 4, axis=2), whole, size)[:, :, :1] if mask[:, :, k].any() else np.zeros((h, w, 1))
            channels.append(np.clip(shrunk, 0.0, 1.0) * 255.0)
    out, own = K.pieces(base, np.concatenate(channels, axis=2), small[:, :, 3] / 255.0, scale=PART_SCALE, prior=prior, with_labels=True)
    layers = {}
    for bone, (c, a) in K.clean_pieces(out, base, PART_SCALE).items():
        box = bbox(a > 0)
        if box is None:
            continue
        x0, y0, x1, y1 = box
        rgba = np.dstack([c[y0:y1, x0:x1, :3], a[y0:y1, x0:x1] * 255.0])
        rgba = np.rint(np.clip(rgba, 0, 255)).astype(np.uint8)
        piece_mask = None
        if mask is not None:
            piece_mask = np.full(rgba.shape, 255, np.uint8)
            piece_mask[:, :, :3] = np.rint(np.clip(c[y0:y1, x0:x1, 3:6], 0, 255))
        layers[bone] = Layer(rgba, (x0, y0), piece_mask)
    return layers, own


# --------------------------------------------------------------------------- #
# Bases: sockets, body and bald head
# --------------------------------------------------------------------------- #

class Base:
    """A base keyed off its black: its colour, alpha and skin, its seam, sockets and head box."""

    def __init__(self, name):
        self.name = name
        path = os.path.join(SOURCE, name + ".png")
        if os.path.exists(path):
            self.rgb = load(path)
        else:
            # Till the body's painted: its template's own pieces stood up (tools/body_parts.py), for
            # the part sheets' templates and fits; build() never gets here without the bases.
            import body_parts
            self.rgb = body_parts.standing(name).astype(np.int32)
        self.colour, self.alpha = key_black(self.rgb)
        self.skin = skin_weight(self.rgb) * (self.alpha > 0.99)
        self.seam = seam_line(name)
        self.above = rows() < self.seam[None, :]
        self.sockets, self.head = self.measure()
        c = self.rgb.astype(np.int64)
        self.eyes = ic.grow(self.above & (self.alpha > 0.99) & (c[:, :, 2] > c[:, :, 0] + EYE_BLUE) & (c[:, :, 2] > c[:, :, 1]), EYE_REACH)
        l, t, w, h = self.head
        cheeks = (self.skin > 0.9) & (rows() > t + 0.3 * h) & (rows() < SEAM[name][1][1] + 25)
        self.skin_tone = [round(float(v), 1) for v in np.median(self.rgb[cheeks], axis=0)]

    def measure(self):
        """The sockets and the head box, in the canvas's pixels, measured off the figure."""
        solid = self.alpha > 0.5
        sole = int(np.nonzero(solid.any(axis=1))[0].max())

        def middle(x0, y0, x1, y1):
            ys, xs = np.nonzero(solid[y0:y1, x0:x1])
            return float(xs.mean() + x0), float(ys.mean() + y0)

        def low_point(x0, x1):
            """The middle of a foot's sole: the lowest rows of it in those columns."""
            part = solid[:, x0:x1]
            bottom = int(np.nonzero(part.any(axis=1))[0].max())
            xs = np.nonzero(part[bottom - 6:bottom + 1].any(axis=0))[0]
            return (xs.min() + xs.max() + 1) / 2.0 + x0, bottom + 1.0

        span = np.nonzero(solid[sole - 120:sole + 1].any(axis=0))[0]
        split = span[np.argmax(np.diff(span))] + 1 if len(span) > 1 and np.diff(span).max() > 3 else (span.min() + span.max()) // 2
        near_foot, far_foot = low_point(int(span.min()), int(split)), low_point(int(split), int(span.max()) + 1)
        root = ((near_foot[0] + far_foot[0]) / 2.0, sole + 1.0)

        head = solid & self.above
        hx0, hy0, hx1, _ = bbox(head)
        top = np.nonzero(solid[hy0:hy0 + 6])
        crown = (float(top[1].mean()), float(hy0))
        (sx0, sy0), (sx1, sy1) = SEAM[self.name]
        neck = ((sx0 + sx1) / 2.0, (sy0 + sy1) / 2.0)

        shoulder = SHOULDERS[self.name]
        line = np.nonzero(solid[shoulder])[0]
        back = (float(line.min()), float(shoulder))
        chest_y = shoulder + 80
        runs = np.split(np.nonzero(solid[chest_y])[0], np.nonzero(np.diff(np.nonzero(solid[chest_y])[0]) > 1)[0] + 1)
        torso = max(runs, key=len)
        chest = ((torso.min() + torso.max() + 1) / 2.0, float(chest_y))

        sockets = {"root": root, "neck": neck, "crown": crown, "chest": chest, "back": back,
                   "hand.near": middle(*NEAR_HAND[self.name]), "hand.far": middle(*FAR_HAND[self.name])}
        return sockets, (float(hx0), float(hy0), float(hx1 - hx0), float(sy1 - hy0))

    def body(self):
        """Everything below the seam, and SKIRT pixels up under the jaw."""
        under = rows() >= (self.seam - SKIRT)[None, :]
        return shrink(self.colour, self.alpha * under, self.skin * under)

    def bald(self):
        """The bald head: everything above the seam."""
        return shrink(self.colour, self.alpha * self.above)

    def tinted(self, ratio):
        """The base's colour with its skin multiplied towards a face's."""
        scale = 1.0 + self.skin[:, :, None] * (np.asarray(ratio)[None, None, :] - 1.0)
        return np.clip(self.colour * scale, 0, 255)


# --------------------------------------------------------------------------- #
# Faces
# --------------------------------------------------------------------------- #

def seam_fade(base):
    """How much of a head layer shows down to the jaw seam: all of it SEAM_FEATHER over the seam,
    fading out to nothing on it, so a head or a face goes smoothly into the neck of the body under
    it (which reaches SKIRT up under the jaw) instead of stopping in a stepped line."""
    return np.clip((base.seam[None, :] - rows()) / SEAM_FEATHER, 0.0, 1.0)


def on_head(base, rgb, colour, reference=None):
    """A face painted on the blank base, given the head's own edge: (colour, alpha). Nobody's head
    changes shape, so its alpha is the blank's own smooth outline down to the seam (seam_fade),
    whatever ChatGPT drew a pixel in or out of it, with nothing keyed out inside; and its colour is
    as painted, but the blank's own where it's anti-aliased, and no lighter than the blank's outline
    within OUTLINE_BAND of the edge, so every face has the mannequin's clean outline round it."""
    edge_colour, edge_alpha = reference if reference is not None else (base.colour, base.alpha)
    alpha = edge_alpha.copy() if reference is not None else base.alpha * seam_fade(base)
    there = alpha > 0
    colour = colour.copy()
    colour[there] = rgb[there]
    solid = edge_alpha > 0.5
    dark = (edge_colour @ np.array([0.299, 0.587, 0.114])) < OUTLINE_DARK * 255.0
    lines = solid & ~erode(solid, OUTLINE_BAND) & dark & there
    colour[lines] = np.minimum(colour[lines], edge_colour[lines])
    rim = there & (edge_alpha < 0.99)
    colour[rim] = edge_colour[rim]
    return colour, alpha


def face_layer(base, rgb, on_blank=False, reference=None):
    """A face's layer on its base: (colour, alpha, its skin against the base's, notes). One
    `on_blank` (painted on the blank base) is the head, edged as the blank is (on_head)."""
    notes = []
    changed = (rgb != base.rgb).any(axis=2)
    if not changed.any():
        fail("a face is the base itself, unchanged")
    # Work in the box ChatGPT painted: a sheet's cell, or the whole picture for a single edit.
    x0, y0, x1, y1 = bbox(changed)
    x0, y0, x1, y1 = max(0, x0 - 4), max(0, y0 - 4), min(CANVAS[0], x1 + 4), min(CANVAS[1], y1 + 4)
    win = (slice(y0, y1), slice(x0, x1))
    colour, alpha = base.colour.copy(), base.alpha.copy()
    colour[win], alpha[win] = key_black(rgb[win])
    # Nothing inside the head is background: a black brow or a pupil big and thick enough to pass
    # for a gap in the figure (key_black) is the face's.
    inside = erode(base.above & (base.alpha > 0.99), 2)
    colour[inside], alpha[inside] = rgb[inside], 1.0
    figure = alpha > 0.5
    above = base.above

    # The skin, from the lower face and the top of the neck: ChatGPT paints the face's own skin there,
    # but often leaves the shoulders the base's. Only pixels that are skin in both count, which keeps
    # out the eyes, the mouth, red and dark hair and grey beards.
    l, t, w, h = base.head
    c = rgb.astype(np.float64)
    red = np.maximum(c[:, :, 0], 1.0)
    green, blue = c[:, :, 1] / red, c[:, :, 2] / red
    skin_like = (green > 0.52) & (green < 0.86) & (blue > 0.3) & (blue < 0.8) & (c.max(axis=2) > 0.5 * base.rgb.max(axis=2))
    probe = (rows() > t + 0.3 * h) & (rows() < SEAM[base.name][1][1] + 25) & (base.skin > 0.9) & skin_like & figure
    if probe.sum() >= 300:
        # A beard or a fringe can pass for skin by colour, but there's less of it than of the
        # cheeks: take the commonest shade of skin (by its green and blue against its red) and only
        # the pixels close to it.
        chroma = np.stack([green[probe], blue[probe]], axis=1)
        bins = np.floor(chroma / CHROMA).astype(np.int64)
        keys, counts = np.unique(bins[:, 0] * 1000 + bins[:, 1], return_counts=True)
        mode = np.array([keys[np.argmax(counts)] // 1000, keys[np.argmax(counts)] % 1000]) * CHROMA + CHROMA / 2
        close = np.abs(chroma - mode).max(axis=1) <= CHROMA * 1.5
        picked = rgb[probe][close] / np.maximum(base.rgb[probe][close], 1)
        ratio = np.clip(np.median(picked, axis=0), 0.35, 1.35)
    else:
        ratio = np.ones(3)
        notes.append("too little bare skin to measure it by; left as the base's")

    if on_blank:
        colour, alpha = on_head(base, rgb, colour, reference)
    else:
        alpha = old_face_alpha(base, rgb, alpha, ratio, changed, figure, (x0, y0, x1, y1), notes)
    skin, hair, eyes, hair_tone, eye_tone = face_dyes(base, rgb, alpha > 0.5, ratio)
    if hair_tone is not None and not base.eyes.any():
        # The dye shades a pixel by how much brighter or darker it is than its channel's tone, so
        # the specks in a brow painted near black would come out stripes: they're pulled in to its
        # tone by as much as it's darker than BROW_TEXTURE, which leaves it as it was undyed.
        luma = float(np.asarray(hair_tone) @ np.array([0.299, 0.587, 0.114])) / 255.0
        squeeze = float(np.clip(luma / BROW_TEXTURE, 0.25, 1.0))
        if squeeze < 1.0:
            core = hair >= 1.0
            colour[core] = np.asarray(hair_tone) + (colour[core] - np.asarray(hair_tone)) * squeeze
    if hair_tone is None:
        notes.append("no hair to dye")
    if eye_tone is None:
        notes.append("no eyes found to dye")
    return colour, alpha, ratio, notes, np.stack([skin, hair, eyes], axis=2), [hair_tone, eye_tone]


def old_face_alpha(base, rgb, alpha, ratio, changed, figure, box, notes):
    """A face painted the old way, head and hair together on the base: its alpha, everything above
    the seam and what hangs from it below."""
    x0, y0, x1, y1 = box
    above = base.above
    # Below the seam: what isn't the tinted base (or is where the base has nothing), without the
    # outlines ChatGPT moved, grown back along its thin ends and with the gaps between strands
    # filled, so long as it hangs from the head.
    distance = np.abs(rgb - base.tinted(ratio)).max(axis=2)
    raw = ((distance > CHANGED) | (base.alpha < 0.5)) & ~above & figure & changed
    opened = ic.grow(erode(raw, THIN), THIN) & raw
    labels, _ = ic.components(opened)
    touching = np.unique(labels[ic.grow(above, 3) & opened])
    below = np.isin(labels, touching[touching > 0])
    for _ in range(REGROW):
        below = ic.grow(below, 1) & raw
    holes, count = ic.components(~below & ~above)
    if count:
        sizes = np.bincount(holes.ravel())
        edge = np.unique(np.concatenate([holes[y0], holes[y1 - 1], holes[:, x0], holes[:, x1 - 1]]))
        small = np.nonzero(sizes <= GAP)[0]
        small = small[(small > 0) & ~np.isin(small, edge)]
        below |= np.isin(holes, small)

    keep = above.astype(np.float64)
    keep[below] = 1.0
    # Nothing along the top and sides of what was painted: a sheet's grey lines can be left there.
    margin = np.zeros(keep.shape, bool)
    margin[y0:y0 + EDGE, x0:x1] = margin[y0:y1, x0:x0 + EDGE] = margin[y0:y1, x1 - EDGE:x1] = True
    keep[margin & changed] = 0.0
    # A sheet's cell cut the hair off along its bottom: fade it out up to there.
    bottom = y1 - 4
    if bottom < CANVAS[1] - 8 and below[bottom - 6:bottom].any():
        fade = np.clip((bottom - rows()) / FADE, 0.0, 1.0)
        keep = np.where(below, keep * fade, keep)
        notes.append("hair reaches the bottom of its cell; faded out there")
    # Only the head and what's near it: specks and leftovers elsewhere in the cell go.
    return keep_near_main(alpha * keep)


def blank_of(base):
    """The blank-faced base the new faces, hairs and helms are painted on: base-<x>-blank.png, an edit
    of the base with only its features taken off, keyed off its black, with the base's own sockets,
    head box and eyes (where the faces' eyes go). The base itself till there's one."""
    path = os.path.join(SOURCE, BLANK % base.name)
    if not os.path.exists(path):
        return base
    blank = copy.copy(base)
    blank.rgb = load(path)
    blank.colour, blank.alpha = key_black(blank.rgb)
    blank.skin = skin_weight(blank.rgb) * (blank.alpha > 0.99)
    return blank


def split_face(base, rgb, alpha, hair, ratio):
    """An old head-and-hair face's alpha split into (face, hair on the scalp): the hair (its mask)
    on the front of the head round the eyebrows, and on a man below the eyes (a beard), stays with
    the face, and the rest is the hair; and so is what the hair's mask missed: everything off the
    bald head's outline (a pointed ear goes with the hair till the face is painted again), and
    whatever above the eyebrows isn't the colour of the face's skin, lit or in shadow."""
    hx, hy, hw, hh = base.head
    across = np.arange(CANVAS[0])[None, :]
    eyes = np.nonzero(base.eyes.any(axis=1))[0]
    top, bottom = (eyes.min(), eyes.max()) if len(eyes) else (hy + 0.45 * hh, hy + 0.6 * hh)
    front = across >= hx + FRONT * hw
    facial = front & (rows() >= top - BROWS * hh) & (rows() <= bottom)
    if base.name == "base-male":
        facial = facial | (front & (rows() >= bottom + NOSE * hh))
    head = ic.grow(base.above & (base.alpha > 0.5), 2)
    skin_rgb = np.clip(np.asarray(base.skin_tone) * ratio, 0, 255)
    L = lab(rgb)
    skin = np.min(np.stack([distance(L, lab(np.clip(skin_rgb * k, 0, 255))) for k in (1.08, 1.0, 0.85, 0.72)]), axis=0) < MATERIAL_SAME
    stray = (alpha > 0) & ~facial & (~head | ((rows() < top - BROWS * hh) & ~skin))
    scalp = (hair | stray) & ~facial
    return alpha * ~scalp, alpha * scalp


def head_piece(base, rgb, hair):
    """A hair's, a helm's or an extra's layer on its blank base: what it changed, in pieces that
    reach the head, grown back along their thin ends and with the gaps between strands filled:
    (colour, alpha, mask, tones). `hair` says what's dyed: True (a hair, all of it hair), "skin" (the
    skin, by ratio: a scar, freckles, a Sylvan's ears), "ears" (skin and fur: beast ears are the
    hair's colour, pointed ones the skin's), None (as painted: jewellery, horns) or False (a helm,
    its Base and Trim the two biggest materials)."""
    colour, alpha = key_black(rgb)
    figure = alpha > 0.5
    distance = np.abs(rgb.astype(np.float64) - base.rgb).max(axis=2)
    raw = figure & ((distance > CHANGED) | (base.alpha < 0.5))
    opened = ic.grow(erode(raw, PIECE_THIN), PIECE_THIN) & raw
    labels, _ = ic.components(opened)
    touching = np.unique(labels[ic.grow(base.above & (base.alpha > 0.5), HEAD_REACH) & opened])
    kept = np.isin(labels, touching[touching > 0])
    for _ in range(REGROW):
        kept = ic.grow(kept, 1) & raw
    holes, count = ic.components(~kept)
    if count:
        sizes = np.bincount(holes.ravel())
        edge = np.unique(np.concatenate([holes[0], holes[-1], holes[:, 0], holes[:, -1]]))
        small = np.nonzero(sizes <= GAP)[0]
        kept |= np.isin(holes, small[(small > 0) & ~np.isin(small, edge)])
    if hair is True:
        colour, alpha, kept = hair_mend(base, rgb, colour, alpha, kept)
        colour, alpha, kept = hair_flecks(base, rgb, colour, alpha, kept)
        colour, alpha, kept = hair_slivers(base, colour, alpha, kept)
    alpha = keep_near_main(alpha * kept)
    return piece_masks(rgb, colour, alpha, hair)


def cut_piece(rgba, hair):
    """An extra that comes cut out already, clear everywhere but itself (tools/part_sheet.py's
    extra_part): its colour and alpha as they are, and its masks as head_piece's."""
    rgb = rgba[:, :, :3].astype(np.int32)
    if rgb.shape[:2] != (CANVAS[1], CANVAS[0]):
        fail("an extra is %dx%d, not the bases' %dx%d" % (rgb.shape[1], rgb.shape[0], CANVAS[0], CANVAS[1]))
    return piece_masks(rgb, rgb.astype(np.float64), rgba[:, :, 3].astype(np.float64) / 255.0, hair, least=0.02 if hair == "skin" else 0.5)


def piece_masks(rgb, colour, alpha, hair, least=0.5):
    """A head piece's layer and what of it is dyed (head_piece's `hair`): (colour, alpha, mask, tones).
    `least` is how solid a pixel must be to be dyed: a skin mark cut out soft is skin all through."""
    there = alpha > least
    nothing = np.zeros(alpha.shape)
    if hair is None:
        return colour, alpha, np.stack([nothing, nothing, nothing], axis=2), None
    if hair in ("skin", "ears"):
        skin = skin_weight(rgb) * there
        if hair == "skin":
            return colour, alpha, np.stack([skin, nothing, nothing], axis=2), None
        fur = there & (skin < 0.5) & ~outline(lab(rgb))
        fur_tone = tone(rgb, fur) if fur.sum() >= 60 else None
        return colour, alpha, np.stack([skin, fur.astype(np.float64) if fur_tone else nothing, nothing], axis=2), [fur_tone, None] if fur_tone else None
    if hair:
        lit = there & ~outline(lab(rgb))
        hair_tone = tone(rgb, lit) if lit.sum() >= 100 else None
        return colour, alpha, np.stack([nothing, there.astype(np.float64) if hair_tone else nothing, nothing], axis=2), [hair_tone, None]
    (base_mask, trim_mask), tones = armor_dyes(rgb, alpha, nothing)
    return colour, alpha, np.stack([nothing, base_mask, trim_mask], axis=2), tones


def hair_mend(base, rgb, colour, alpha, kept):
    """A hair's gaps and holes filled (HAIR_CLOSE, HAIR_HOLE): the gap along the bald head's outline
    where the hair is painted over it, and a hole beside the head where the sheet's cut took a
    highlight away. Each pixel filled takes the mean of the hair's own colours round it (not its
    lines), solid. Returns (colour, alpha, kept)."""
    closed = erode(ic.grow(kept, HAIR_CLOSE), HAIR_CLOSE)
    holes, count = ic.components(~closed)
    if count:
        h, w = holes.shape
        sizes = np.bincount(holes.ravel(), minlength=count + 1)
        edge = np.unique(np.concatenate([holes[0], holes[-1], holes[:, 0], holes[:, -1]]))
        head = base.above & (base.alpha > 0.5)
        rim = ic.grow(head, HAIR_NEAR) & ic.grow(~head, HAIR_NEAR)
        for lab_ in np.nonzero((sizes > 0) & (sizes <= HAIR_HOLE))[0]:
            if lab_ == 0 or lab_ in edge:
                continue
            ys, xs = np.nonzero(holes == lab_)
            y0, y1, x0, x1 = max(0, ys.min() - 2), min(h, ys.max() + 3), max(0, xs.min() - 2), min(w, xs.max() + 3)
            hole = holes[y0:y1, x0:x1] == lab_
            ring = ic.grow(hole, 1) & ~hole
            if not rim[y0:y1, x0:x1][hole].any() or closed[y0:y1, x0:x1][ring].mean() < HAIR_RING:
                continue
            closed[y0:y1, x0:x1] |= hole
    filled = closed & ~kept
    lines = outline(lab(rgb))
    body_px = kept & (alpha > 0.99) & ~lines
    # Specks of near black inside the hair.
    dark = kept & (rgb.max(axis=2) <= HAIR_SPECK_DARK)
    specks, n = ic.components(dark)
    if n:
        sizes = np.bincount(specks.ravel(), minlength=n + 1)
        small = specks * (sizes[specks] <= HAIR_SPECK)
        ring = ic.grow(small > 0, 1) & ~(small > 0)
        # Each speck's edge, as a share that's the hair's body (not a line, not the black).
        share = np.zeros(n + 1)
        near_lab = np.zeros(small.shape, np.int64)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            near_lab = np.maximum(near_lab, np.roll(np.roll(small, dy, 0), dx, 1))
        edge_ids = near_lab[ring]
        if edge_ids.size:
            total = np.bincount(edge_ids, minlength=n + 1).astype(np.float64)
            on_body = np.bincount(edge_ids, weights=body_px[ring].astype(np.float64), minlength=n + 1)
            share = on_body / np.maximum(total, 1)
        speck = (small > 0) & (share[small] >= HAIR_RING)
        filled |= speck
    if not filled.any():
        return colour, alpha, kept
    body = body_px.astype(np.float64)
    near = ic.local_mean(colour, body, (2, 4, 8, 16))
    fill = filled & ~np.isnan(near[:, :, 0])
    colour = colour.copy()
    colour[fill] = near[fill]
    alpha = alpha.copy()
    alpha[fill] = 1.0
    return colour, alpha, kept | fill


def hair_flecks(base, rgb, colour, alpha, kept):
    """A hair's flecks of the head painted out: where the hair covers the head, a scrap of the head's
    own skin or outline can come through the cut with it (it's inside the hair, so nothing takes it
    away), and a black speck where the sheet's cut keyed a bit of that outline. Deep inside the hair
    (HAIR_FLECK_IN pixels from its edge), a piece of HAIR_FLECK pixels or fewer that's the blank
    head's own colour there (within HAIR_FLECK_SAME), or near black, takes the mean of the hair's
    colours round it. Returns (colour, alpha, kept)."""
    there = kept & (alpha > 0.5)
    inside = erode(there, HAIR_FLECK_IN)
    head = base.above & (base.alpha > 0.5)
    same = (np.abs(rgb.astype(np.float64) - base.rgb).max(axis=2) <= HAIR_FLECK_SAME) & head
    black = rgb.max(axis=2) <= HAIR_SPECK_DARK
    suspect = there & (same | black)
    labels, count = ic.components(suspect)
    if not count:
        return colour, alpha, kept
    sizes = np.bincount(labels.ravel(), minlength=count + 1)
    deep = np.bincount(labels.ravel(), weights=inside.ravel().astype(np.float64), minlength=count + 1)
    fleck = (sizes <= HAIR_FLECK) & (deep == sizes)
    fleck[0] = False
    fill = fleck[labels]
    if not fill.any():
        return colour, alpha, kept
    near = ic.local_mean(colour, (there & ~ic.grow(suspect, 1)).astype(np.float64), (2, 4, 8, 16))
    fill &= ~np.isnan(near[:, :, 0])
    colour = colour.copy()
    colour[fill] = near[fill]
    return colour, alpha, kept


def hair_slivers(base, colour, alpha, kept):
    """A hair's slivers of nothing against the head closed: where the hair was painted over the
    head's own outline it's the base's colour there and was cut away with it, which leaves a crack
    between the two that the sky shows through. A gap that the hair and the figure enclose between
    them (HAIR_SLIVER pixels or fewer), or a pocket the hair and the head both touch whose mouth is
    narrower than twice HAIR_CRACK (HAIR_CRACKED or fewer), is the hair's, in the colour of the
    hair's own edge beside it. Returns (colour, alpha, kept)."""
    head = base.above & (base.alpha > 0.5)
    # What's really there of the hair: a pixel kept but keyed out with the black is a gap too.
    mine_, kept = kept, kept & (alpha > 0.5)
    # Enclosed by the hair and the figure: under the ear, behind the neck, a parting above the brow.
    figure = kept | (base.alpha > 0.5)
    gaps, count = ic.components(~figure)
    sliver = np.zeros(kept.shape, bool)
    if count:
        sizes = np.bincount(gaps.ravel(), minlength=count + 1)
        outside = np.unique(np.concatenate([gaps[0], gaps[-1], gaps[:, 0], gaps[:, -1]]))
        inside = sizes <= HAIR_SLIVER
        inside[0] = False
        inside[outside] = False
        sliver |= inside[gaps]
    # And a pocket between the hair and the head whose mouth is narrower than twice HAIR_CRACK: what
    # the open air can't reach through a gap that wide.
    solid = kept | head
    wide, count = ic.components(erode(~solid, HAIR_CRACK))
    open_air = np.zeros(kept.shape, bool)
    if count:
        rim = np.unique(np.concatenate([wide[0], wide[-1], wide[:, 0], wide[:, -1]]))
        open_air = ic.grow(np.isin(wide, rim[rim > 0]), HAIR_CRACK + 1)
    cracks = ~solid & ~open_air & ~sliver & ~(base.alpha > 0.5)
    labels, count = ic.components(cracks)
    if count:
        sizes = np.bincount(labels.ravel(), minlength=count + 1)
        by_hair = np.zeros(count + 1, bool)
        by_head = np.zeros(count + 1, bool)
        by_hair[np.unique(labels[ic.grow(kept, 1) & cracks])] = True
        by_head[np.unique(labels[ic.grow(head, 1) & cracks])] = True
        mine = by_hair & by_head & (sizes <= HAIR_CRACKED)
        mine[0] = False
        sliver |= mine[labels]
    # Only beside the hair, and never over the head.
    hairs, count = ic.components(sliver)
    if count:
        touching = np.zeros(count + 1, bool)
        touching[np.unique(hairs[ic.grow(kept, 1) & sliver])] = True
        touching[0] = False
        sliver &= touching[hairs]
    if not sliver.any():
        return colour, alpha, mine_
    near = ic.local_mean(colour, (kept & ic.grow(sliver, 2)).astype(np.float64), (2, 4, 8, 16, 32))
    fill = sliver & ~np.isnan(near[:, :, 0])
    colour, alpha = colour.copy(), alpha.copy()
    # A little darker than the edge it's taken from: it's the hair's underside, in its own shade.
    colour[fill] = near[fill] * HAIR_UNDER
    alpha[fill] = 1.0
    return colour, alpha, mine_ | fill


def card_names(text):
    """Each card's name in Story/13 by its id, as the creation screen shows it: "Hair 1, the buzz"
    is "THE BUZZ", "The spectacles" is "SPECTACLES", "Wolf's ears" is "WOLF'S EARS"."""
    names = {}
    for m in re.finditer(r"^#### `([a-z0-9.-]+)` · ([^·\n]+?)(?: · P\d)?\s*$", text, re.M):
        title = m.group(2).strip()
        title = re.sub(r"^Hair \d+, ", "", title)
        title = re.sub(r"^(the|a|an) ", "", title, flags=re.I)
        names[m.group(1)] = title.upper()
    return names


#: Where each part's import is kept (remembered), by what it was made from and the code that made
#: it, so an import that's cut short (a machine short of memory) loses nothing, and one run again
#: redoes only what changed. Not in git.
PART_CACHE = os.path.join(HERE, ".cache", "parts")
_CODE_KEY = []


def remembered(what, sources, make):
    """make()'s result for a part: from PART_CACHE if it was made from these same files (`sources`,
    and `what` saying how) by this same code (this script, import_character.py and the skeleton), else
    made and kept there."""
    if not _CODE_KEY:
        code = hashlib.sha1()
        for path in (os.path.abspath(__file__), os.path.join(HERE, "import_character.py"), os.path.join(HERE, "rig", "skeleton.py")):
            with open(path, "rb") as f:
                code.update(f.read())
        _CODE_KEY.append(code.hexdigest())
    key = hashlib.sha1((_CODE_KEY[0] + "|" + what).encode("utf-8"))
    for path in sources:
        with open(path, "rb") as f:
            key.update(f.read())
    path = os.path.join(PART_CACHE, key.hexdigest() + ".pkl")
    if os.path.exists(path):
        try:
            with open(path, "rb") as f:
                return pickle.load(f)
        except (OSError, pickle.UnpicklingError, EOFError):
            pass
    result = make()
    os.makedirs(PART_CACHE, exist_ok=True)
    with open(path + ".tmp", "wb") as f:
        pickle.dump(result, f, protocol=pickle.HIGHEST_PROTOCOL)
    os.replace(path + ".tmp", path)
    return result


def base_files(name):
    """The pictures a base is made from: itself and its blank, if there is one."""
    files = [os.path.join(SOURCE, name + ".png")]
    if os.path.exists(os.path.join(SOURCE, BLANK % name)):
        files.append(os.path.join(SOURCE, BLANK % name))
    return files


def part_ids(slot):
    """The ids of a slot's pictures; an armor's is a picture of the whole figure, or a folder of its
    pieces cut by tools/body_parts.py (pieced_armor)."""
    folder = os.path.join(SOURCE, FOLDERS[slot])
    ids = {os.path.basename(p)[:-4] for p in glob.glob(os.path.join(folder, slot + "-*.png"))}
    if slot == "armor":
        ids |= {os.path.basename(p) for p in glob.glob(os.path.join(folder, slot + "-*")) if os.path.isdir(p)}
    return sorted(ids)


def extra_layers(blanks, edits, layers, report, drawn, vectored):
    """The extras (§4.10) painted on the blank bases: each beard, piece of jewellery, scar, pair of
    ears or horns, in its slot (EXTRAS); `drawn` is build's, which redraws a part as vector art when
    that's on (`vectored` says which way), and each is remembered (remembered)."""
    for kind, (slot, dyes) in EXTRAS.items():
        for pid in part_ids(kind):
            base = base_of(pid, edits)
            if base is None:
                fail("tools/source/characters/extras/%s.png isn't an extra in Story/13-art-prompts.md §4.10, or what it edits isn't" % pid)
            source = os.path.join(SOURCE, FOLDERS[kind], pid + ".png")

            def make(source=source, base=base, pid=pid, dyes=dyes):
                rgba, own_alpha = ic.read_png(source)
                if own_alpha and (rgba[:, :, 3] == 0).mean() > 0.5:
                    colour, alpha, mask, tones = cut_piece(rgba, True if dyes == "hair" else dyes)
                else:
                    colour, alpha, mask, tones = head_piece(blanks[base], load(source), True if dyes == "hair" else dyes)
                colour, alpha = drawn(pid, colour, alpha)
                return shrink(colour, alpha, mask), tones

            layer, tones = remembered("%s|%s|%s|%s|%s" % (slot, pid, base, dyes, vectored(pid)), [source] + base_files(base), make)
            layers[pid] = (slot, base, layer, {"tones": tones} if tones else {})
            report.append("  %-24s %s, %s" % (pid, base, slot))


def armor_layer(base, rgb):
    """An armor's layer on its base: the figure from the jaw down (and SKIRT up under it), keyed off
    the black, and its skin: where it's still the base's skin, as warm as skin and close to the base's
    own pixel there, which keeps a tan coat or leather from being tinted along with the arms."""
    colour, alpha = key_black(rgb)
    under = rows() >= (base.seam - SKIRT)[None, :]
    distance = np.abs(rgb - base.rgb).max(axis=2)
    close = np.clip(1.0 - (distance - SKIN_SAME) / SKIN_FADE, 0.0, 1.0)
    skin = skin_weight(rgb) * close * (base.skin > 0.5) * under
    alpha = keep_near_main(alpha * under)
    (base_mask, trim_mask), tones = armor_dyes(rgb, alpha, skin)
    return colour, alpha, np.stack([skin, base_mask, trim_mask], axis=2), tones


def pieced_armor(base, folder):
    """An armor painted in pieces (tools/body_parts.py: folder/<bone>.png, each at rest on the base's
    canvas): ({bone: Layer} at PART_SCALE, the whole outfit at rest as one Layer for the previews,
    its tones). Its skin is where a piece is still the body's own skin, as warm as skin and close
    to the body's piece there (armor_layer's rule, piece by piece). Its Base and Trim are found over
    all its pieces at once, laid side by side so none hides another, so both sleeves are one
    material."""
    import body_parts
    own = os.path.join(SOURCE, BODIES, base.name)
    bones = [b for b in K.DRAW if b != "head" and os.path.exists(os.path.join(folder, b + ".png"))]
    if not bones:
        fail("%s has none of the pieces tools/body_parts.py cuts" % rel(folder))
    pictures, skins = {}, {}
    for bone in bones:
        colour, alpha = piece_picture(os.path.join(folder, bone + ".png"))
        body = os.path.join(own, bone + ".png")
        if os.path.exists(body):
            body_colour, body_alpha = piece_picture(body)
            body_skin = skin_weight(body_colour) * (body_alpha > 0.99)
        else:
            body_colour, body_skin = base.colour, base.skin
        distance = np.abs(colour - body_colour).max(axis=2)
        close = np.clip(1.0 - (distance - SKIN_SAME) / SKIN_FADE, 0.0, 1.0)
        skins[bone] = skin_weight(colour) * close * (body_skin > 0.5) * (alpha > 0.99)
        pictures[bone] = (colour, alpha)
    pictures = K.clean_pieces(pictures, base.name)
    for bone in bones:
        skins[bone] *= pictures[bone][1] > 0
    # The far arm and leg are painted in shadow, so for finding the materials each far piece is lit
    # as its near twin is (far_light, from the two as this outfit paints them): a sleeve in the
    # shadow is then the same material as the sleeve in the light, and dyes with it.
    lit = {bone: pictures[bone][0] for bone in bones}
    for bone in bones:
        near = bone.replace("_far", "_near")
        if near == bone or near not in pictures:
            continue
        light = far_light(pictures[near], pictures[bone])
        if light is not None:
            lit[bone] = np.clip(pictures[bone][0] * light[None, None, :], 0, 255)
    # Every piece's box side by side, a gap between, for the materials.
    boxes = {b: bbox(pictures[b][1] > 0) for b in bones}
    gap = 8
    width = sum(x1 - x0 + gap for x0, _, x1, _ in boxes.values())
    height = max(y1 - y0 for _, y0, _, y1 in boxes.values())
    strip_rgb, strip_alpha, strip_skin = np.zeros((height, width, 3)), np.zeros((height, width)), np.zeros((height, width))
    at, x = {}, 0
    for bone in bones:
        x0, y0, x1, y1 = boxes[bone]
        alpha = pictures[bone][1]
        strip_rgb[:y1 - y0, x:x + x1 - x0] = lit[bone][y0:y1, x0:x1]
        strip_alpha[:y1 - y0, x:x + x1 - x0] = alpha[y0:y1, x0:x1]
        strip_skin[:y1 - y0, x:x + x1 - x0] = skins[bone][y0:y1, x0:x1]
        at[bone] = x
        x += x1 - x0 + gap
    (base_mask, trim_mask), tones = armor_dyes(strip_rgb, strip_alpha, strip_skin)
    layers = {}
    colour_all, alpha_all = np.zeros(CANVAS[::-1] + (3,)), np.zeros(CANVAS[::-1])
    mask_all = np.zeros(CANVAS[::-1] + (3,))
    for bone in bones:
        x0, y0, x1, y1 = boxes[bone]
        colour, alpha = pictures[bone]
        mask = np.zeros(CANVAS[::-1] + (3,))
        mask[:, :, 0] = skins[bone]
        mask[y0:y1, x0:x1, 1] = base_mask[:y1 - y0, at[bone]:at[bone] + x1 - x0]
        mask[y0:y1, x0:x1, 2] = trim_mask[:y1 - y0, at[bone]:at[bone] + x1 - x0]
        layers[bone] = shrink(colour, alpha, mask)
        colour_all = colour * alpha[:, :, None] + colour_all * (1.0 - alpha[:, :, None])
        mask_all = mask * alpha[:, :, None] + mask_all * (1.0 - alpha[:, :, None])
        alpha_all = alpha + alpha_all * (1.0 - alpha)
    held = np.maximum(alpha_all, 1e-6)[:, :, None]
    return layers, shrink(colour_all / held, alpha_all, mask_all / held), tones


#: How much brighter a far piece may be lit than painted, at most, channel by channel.
FAR_LIGHT = 3.0


def far_light(near, far):
    """How much brighter a near piece is painted than its far twin (each a (colour, alpha)), channel
    by channel, each from 1 to FAR_LIGHT: the median of what's solid and isn't outline on each, or
    None if either has too little. Twins are dressed alike (both sleeves, both boots), so the
    difference is the shadow."""
    medians = []
    for colour, alpha in (near, far):
        solid = (alpha > 0.99) & ~outline(lab(colour))
        if solid.sum() < 50:
            return None
        medians.append(np.median(colour[solid], axis=0))
    return np.clip(medians[0] / np.maximum(medians[1], 1.0), 1.0, FAR_LIGHT)


def piece_files(folder):
    return sorted(glob.glob(os.path.join(folder, "*.png")))


def changed_pieces(base, rgb, where):
    """What a part painted, within `where`: the pixels on the figure that differ from the base,
    opened so the base's outlines ChatGPT moved a pixel or two stay out, then grown back along
    their thin ends. Returns (colour, alpha, the pieces)."""
    colour, alpha = key_black(rgb)
    distance = np.abs(rgb.astype(np.float64) - base.rgb).max(axis=2)
    raw = (alpha > 0.5) & (distance > CHANGED) & where
    kept = ic.grow(erode(raw, THIN), THIN) & raw
    for _ in range(REGROW):
        kept = ic.grow(kept, 1) & raw
    return colour, alpha, kept


def cape_layer(base, rgb):
    """A cape's layer on its base: what it painted in the black behind and round the figure (a cape
    is never over the body), grown UNDER pixels in under the body's edge in its own colours, with
    its Base and Trim to dye: (colour, alpha, mask, tones)."""
    behind = base.alpha < 0.5
    colour, alpha, kept = changed_pieces(base, rgb, behind)
    alpha = keep_near_main(alpha * kept)
    there = alpha > 0.5
    under = ic.grow(there, UNDER) & ~behind & ~there
    if under.any():
        beside = ic.local_mean(colour, there.astype(np.float64), (UNDER + 1, UNDER * 3))
        fill = under & ~np.isnan(beside[:, :, 0])
        colour[fill] = beside[fill]
        alpha[fill] = 1.0
    nothing = np.zeros(alpha.shape)
    (base_mask, trim_mask), tones = armor_dyes(rgb, alpha, nothing)
    return colour, alpha, np.stack([nothing, base_mask, trim_mask], axis=2), tones


def hand_layer(base, rgb, shield=False, slot="weapon"):
    """A weapon's or an off-hand item's layer on its base: the changed pieces that reach a hand,
    without the base's own fingers where ChatGPT redrew them (skin painted where the base had skin),
    so a gloved hand never gets a bare fist drawn over it. A `shield` is over its fist
    (tools/weapon_alone.py), and wood there is as warm as skin: all of it is kept. Nothing on it is
    dyed: (colour, alpha, None, None)."""
    fingers = (skin_weight(rgb) > 0.5) & (base.skin > 0.5) & (not shield)
    colour, alpha, kept = changed_pieces(base, rgb, ~fingers)
    hands = np.zeros(alpha.shape, bool)
    for socket in (SLOT_SOCKET[slot],):
        x, y = base.sockets[socket]
        hands[max(0, int(y) - HAND_REACH):int(y) + HAND_REACH, max(0, int(x) - HAND_REACH):int(x) + HAND_REACH] = True
    labels, count = ic.components(kept)
    reach = np.unique(labels[hands & kept])
    kept &= np.isin(labels, reach[reach > 0])
    alpha = alpha * kept
    if not (alpha > 0.5).any():
        fail("a held item has nothing near its own %s socket" % SLOT_SOCKET[slot])
    return colour, alpha, None, None


# --------------------------------------------------------------------------- #
# Dye masks: where a part can be recoloured, and the colour it was painted there
# --------------------------------------------------------------------------- #

def lab(rgb):
    """sRGB (0 to 255) to CIE L*a*b* under D65."""
    c = np.asarray(rgb, np.float64) / 255.0
    linear = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    xyz = linear @ np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]]).T
    xyz /= np.array([0.95047, 1.0, 1.08883])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16.0 / 116.0)
    return np.stack([116.0 * f[..., 1] - 16.0, 500.0 * (f[..., 0] - f[..., 1]), 200.0 * (f[..., 1] - f[..., 2])], axis=-1)


def luma(rgb):
    """Brightness as the game's dye shades by it (Characters/Parts/RigComposer.cs's Luma), 0 to 1."""
    return (np.asarray(rgb, np.float64) / 255.0) @ np.array([0.299, 0.587, 0.114])


def distance(lab_px, colour):
    """How far pixels (L*a*b*) are from a colour, lightness counting MATERIAL_LIGHTNESS as much."""
    d = lab_px - np.asarray(colour)
    return np.sqrt((d[..., 0] * MATERIAL_LIGHTNESS) ** 2 + d[..., 1] ** 2 + d[..., 2] ** 2)


def outline(lab_px):
    """The drawn lines and the near-black: never dyed, so a recoloured part keeps its linework."""
    chroma = np.hypot(lab_px[..., 1], lab_px[..., 2])
    return (lab_px[..., 0] < LINE_L) | ((lab_px[..., 0] < DIM_L) & (chroma < DIM_C))


def regions(open_):
    """The pieces a picture's outlines split it into: labels (0 off them) and how many. A gap in an
    outline would join a shirt to the trousers it's drawn over, so they're found with the lines
    grown by GAP_SEAL, which closes the gap, and then grown back out to them."""
    labels, count = ic.components(erode(open_, GAP_SEAL))
    for _ in range(GAP_SEAL * 2 + 1):
        near = np.zeros_like(labels)
        near[1:] = np.maximum(near[1:], labels[:-1])
        near[:-1] = np.maximum(near[:-1], labels[1:])
        near[:, 1:] = np.maximum(near[:, 1:], labels[:, :-1])
        near[:, :-1] = np.maximum(near[:, :-1], labels[:, 1:])
        fill = open_ & (labels == 0) & (near > 0)
        if not fill.any():
            break
        labels[fill] = near[fill]
    return labels, count


def materials(rgb, where):
    """What an outfit's made of, biggest first: a mask for each. The outlines split it into regions,
    the pieces of each garment, whose shading has no lines in it; regions of one colour are one
    material (both sleeves, both legs), and the specks a texture leaves go with the material they're
    nearest, if they're near one."""
    L = lab(rgb)
    labels, count = regions(where & ~outline(L))
    if count == 0:
        return []
    sizes = np.bincount(labels.ravel(), minlength=count + 1)
    sums = np.stack([np.bincount(labels.ravel(), weights=L[..., k].ravel(), minlength=count + 1) for k in range(3)], axis=1)
    colours = sums / np.maximum(sizes, 1)[:, None]
    big = [r for r in range(1, count + 1) if sizes[r] >= REGION]
    if not big:
        return []
    # Centroid linkage: the two nearest materials join, their colour the mean of both by area, till
    # the nearest are MATERIAL_SAME apart. Joining only the nearest keeps a run of in-between colours
    # from chaining a coat to its trousers.
    centres = colours[big].copy()
    area = sizes[big].astype(np.float64)
    members = [[r] for r in big]
    gaps = distance(centres[:, None, :], centres[None, :, :])
    np.fill_diagonal(gaps, np.inf)
    while len(big) > 1:
        i, j = np.unravel_index(np.argmin(gaps), gaps.shape)
        if gaps[i, j] >= MATERIAL_SAME:
            break
        i, j = min(i, j), max(i, j)
        centres[i] = (centres[i] * area[i] + centres[j] * area[j]) / (area[i] + area[j])
        area[i] += area[j]
        members[i] += members[j]
        members[j] = []
        area[j] = 0.0
        gaps[j, :] = gaps[:, j] = np.inf
        row = distance(centres[i][None, :], centres)
        row[[k for k in range(len(members)) if not members[k]] + [i]] = np.inf
        gaps[i, :] = gaps[:, i] = row
    owner = np.zeros(count + 1, np.int64)
    roots = []
    for k, rs in enumerate(members):
        if rs:
            roots.append(rs[0])
            owner[rs] = rs[0]
    area = {g: int(sizes[owner == g].sum()) for g in roots}
    centre = {g: centres[[k for k, rs in enumerate(members) if rs and rs[0] == g][0]] for g in roots}
    small = [r for r in range(1, count + 1) if 0 < sizes[r] < REGION]
    if small:
        cs = np.array([centre[g] for g in roots])
        d = distance(colours[small][:, None, :], cs[None, :, :])
        nearest = np.argmin(d, axis=1)
        for k, r in enumerate(small):
            if d[k, nearest[k]] < MATERIAL_NEAR:
                owner[r] = roots[nearest[k]]
    return [owner[labels] == g for g in sorted(roots, key=lambda g: -area[g])]


def tone(rgb, mask):
    """The colour a dye channel was painted: the mean of its pixels, which the game maps onto the
    swatch, shading the rest by how much brighter or darker they are (RigComposer's Dye)."""
    return [round(float(v), 1) for v in rgb[mask].mean(axis=0)]


def armor_dyes(rgb, alpha, skin):
    """An outfit's Base and Trim: its biggest material and its next, each a mask and the tone it
    was painted. A material too small or too dark to shade by isn't one; (None, None) for none."""
    where = (alpha > 0.9) & (skin < 0.3)
    found = materials(rgb, where)
    total = sum(int(m.sum()) for m in found) or 1
    dyes = [m for m in found if m.sum() >= LEAST_MATERIAL * total and luma(rgb[m].mean(axis=0)) >= TONE_FLOOR][:2]
    masks = [d.astype(np.float64) for d in dyes] + [np.zeros(alpha.shape)] * (2 - len(dyes))
    tones = [tone(rgb, d) for d in dyes] + [None] * (2 - len(dyes))
    return masks, tones


def brows_and_irises(base, rgb, L, figure):
    """A face painted on a blank base, which has no eyes of its own to go by: its brows (dyed the
    hair's colour) and its irises (the eyes'), as masks. The eyes are found by their whites, cream
    or white, in the head box's FEATURE_ROWS and FEATURE_COLUMNS, and an iris is what's coloured in
    them, lighter than the lines and the pupil (which keep their own dark). The brows are the solid
    dark shapes over the upper lids, their lashes and a liner; the thin lines of a frown or a
    wrinkle are too thin to count. Nothing's found on a face with no whites showing (eyes shut)."""
    chroma = np.hypot(L[..., 1], L[..., 2])
    hx, hy, hw, hh = base.head
    across = np.arange(CANVAS[0])[None, :]
    band = (figure & base.above & (rows() >= hy + FEATURE_ROWS[0] * hh) & (rows() <= hy + FEATURE_ROWS[1] * hh)
            & (across >= hx + FEATURE_COLUMNS[0] * hw) & (across <= hx + FEATURE_COLUMNS[1] * hw))
    changed = np.abs(rgb.astype(np.float64) - base.rgb).max(axis=2) > CHANGED
    whites = band & changed & (L[..., 0] > CREAM_L) & (chroma < CREAM_C)
    iris = np.zeros(figure.shape, bool)
    brows = np.zeros(figure.shape, bool)
    if not whites.any():
        return brows.astype(np.float64), iris
    # A line LID above the top of the eyes in each column (spread EYE_SPREAD each way, past the
    # corners): the lids, lashes and liner are under it, the brows over it.
    top = np.where(whites.any(axis=0), np.argmax(whites, axis=0), CANVAS[1]).astype(np.float64)
    spread = np.min(np.stack([np.roll(top, d) for d in range(-EYE_SPREAD, EYE_SPREAD + 1)]), axis=0)
    over = rows() < (spread - LID)[None, :]
    # An iris is the colour of the base's deepest shadow and as dark as a brow, so it's told by
    # where it is: a solid shape (an outline's soft edge is too thin) under the line and in the eye,
    # all of it near the whites (a scar's stroke that crosses an eye runs on past it).
    reach = ic.grow(whites, IRIS_REACH)
    coloured = (band & changed & ~whites & ~over & (L[..., 0] > IRIS_L[0]) & (L[..., 0] < IRIS_L[1]) & (chroma > IRIS_C))
    solid = ic.grow(erode(coloured, 1), 1) & coloured
    labels, count = ic.components(solid)
    if count:
        sizes = np.bincount(labels.ravel(), minlength=count + 1)
        inside = np.bincount(labels.ravel(), weights=reach.ravel().astype(np.float64), minlength=count + 1)
        kept = (sizes >= IRIS_LEAST) & (inside >= IRIS_INSIDE * sizes)
        kept[0] = False
        iris = ic.grow(kept[labels], 1) & coloured & reach
    # The brows: what's solid and dark over the line (by its lightness alone: a brow is the skin's
    # hue, far darker than any of its shading, and to_skin counts lightness for less).
    core = band & changed & over & (L[..., 0] < BROW_L) & (chroma < BROW_C)
    solid = ic.grow(erode(core, 1), 1) & core
    labels, count = ic.components(solid)
    if count:
        sizes = np.bincount(labels.ravel(), minlength=count + 1)
        kept = sizes >= BROW_LEAST
        kept[0] = False
        brows = kept[labels]
        # A brow's inner end can dip under the line towards the nose: it's grown back down what's
        # as dark and brown (the lids, lashes and liner are drawn near black, greyer than
        # BROW_TINT), so long as it keeps BROW_GAP from the eye. A brow painted black isn't.
        under = (band & changed & (L[..., 0] < BROW_L) & (chroma > BROW_TINT) & (chroma < BROW_C)
                 & ~ic.grow(whites | iris, BROW_GAP))
        for _ in range(BROW_REGROW):
            brows = brows | (ic.grow(brows, 1) & under)
    # Their soft edges, where they shade into the skin, count for as much as they're brow: a pixel
    # half brow and half skin, dyed all the way against a near-black brow's tone, would go pale.
    edge = ic.grow(brows, 1) & ~brows & changed & over & (chroma < BROW_C)
    weight = brows.astype(np.float64)
    weight[edge] = np.clip((IRIS_L[1] - L[..., 0][edge]) / (IRIS_L[1] - BROW_L), 0.0, 1.0)
    return weight, iris


def face_dyes(base, rgb, figure, ratio):
    """A face's skin, hair and eyes: (skin mask, hair mask, eye mask, hair tone, eye tone).
    The skin and the hair are told apart by colour: the skin's is the base's cheeks times the face's
    (lit, in shadow and in deep shadow), the hair's what's painted beyond the bald head that isn't
    skin (lit and in shadow); each pixel that isn't the bald head as it was is whichever it's nearer.
    The eyes are the coloured part beside the whites, near where the base's are."""
    L = lab(rgb)
    lines = outline(L)
    skin_rgb = np.clip(np.asarray(base.skin_tone) * ratio, 0, 255)
    # Skin lit, shaded and under a highlight; "strict" leaves out the deepest shadow, which dark hair
    # can pass for.
    shades = (1.08, 1.0, 0.85, 0.72, 0.6)
    near_skin = np.stack([distance(L, lab(np.clip(skin_rgb * k, 0, 255))) for k in shades])
    to_skin, strict = near_skin.min(axis=0), near_skin[:4].min(axis=0)

    # The outlines split the head into pieces; each is skin or hair by its colour as a whole, which
    # a single pixel of blonde hair or of shadowed cheek can't be told by. A piece the bald head
    # already had, unchanged, is skin; the hair's colour is that of the pieces painted beyond the
    # bald head, by area, which an ear or two hardly moves; and every changed piece is whichever of
    # the skin and the hair it's nearer.
    # A face's lines are lighter than an outfit's (blonde hair is drawn in brown), so here they're
    # what's FACE_EDGE darker than round it as well as what's dark outright.
    local = ic.box_sum(L[..., 0], FACE_EDGE_REACH) / float((2 * FACE_EDGE_REACH + 1) ** 2)
    labels, count = regions(figure & ~lines & ~(L[..., 0] < local - FACE_EDGE))
    hair = np.zeros(figure.shape, bool)
    hair_tone, hair_weight = None, None
    if count:
        changed = np.abs(rgb - base.tinted(ratio)).max(axis=2) > CHANGED
        flat_labels = labels.ravel()
        sizes = np.bincount(flat_labels, minlength=count + 1).astype(np.float64)

        def mean(values):
            return np.bincount(flat_labels, weights=values.ravel(), minlength=count + 1) / np.maximum(sizes, 1)

        out = mean((base.alpha < 0.5).astype(np.float64))
        moved = mean(changed.astype(np.float64))
        colours = np.stack([mean(L[..., k]) for k in range(3)], axis=1)
        piece_skin = np.min(np.stack([distance(colours, lab(np.clip(skin_rgb * k, 0, 255))) for k in shades]), axis=0)
        seeds = (sizes >= HAIR_SPECK) & (out > 0.6)
        seeds[0] = False
        if sizes[seeds].sum() >= 100:
            lit = (colours[seeds] * sizes[seeds][:, None]).sum(axis=0) / sizes[seeds].sum()
            piece_hair = np.min(np.stack([distance(colours, lit + np.array([dl, 0.0, 0.0])) for dl in (-18.0, 0.0, 12.0)]), axis=0)
            kept = (sizes >= HAIR_SPECK) & ((moved > 0.35) | (out > 0.3)) & (piece_hair < piece_skin) & (piece_hair < HAIR_FAR)
            kept[0] = False
            hair = kept[labels] & ~ic.grow(base.eyes, 2)
            # Black hair is mostly darker than a line: the thick dark that touches the hair or is
            # beyond the bald head goes with it (an outline is too thin to be thick).
            dark = figure & lines & (changed | (base.alpha < 0.5)) & ~ic.grow(base.eyes, 2)
            thick = ic.grow(erode(dark, THICK_HAIR), THICK_HAIR) & dark
            pieces, n = ic.components(thick)
            if n:
                reach = np.zeros(n + 1, bool)
                reach[np.unique(pieces[ic.grow(hair, 1) | (base.alpha < 0.3)])] = True
                reach[0] = False
                hair |= reach[pieces]
            hair = ic.grow(hair, 1) & figure & (hair | lines)
            if (hair & ~lines).sum() >= 100:
                hair_tone = tone(rgb, hair)
            else:
                hair[:] = False

    if base.eyes.any():
        zone = base.eyes & figure
        whites = zone & (L[..., 0] > WHITE_L) & (np.hypot(L[..., 1], L[..., 2]) < WHITE_C)
        iris = zone & ic.grow(whites, IRIS_REACH) & ~whites & ~lines & ~hair & (to_skin > IRIS_SKIN)
        if iris.sum() < 20 or whites.sum() < 6:
            # Eyes narrowed to slits show no whites: what's plainly coloured and not skin, where they are.
            iris = zone & ~lines & ~hair & (to_skin > IRIS_SKIN * 1.5) & (np.hypot(L[..., 1], L[..., 2]) > 10.0) & (L[..., 0] > 20.0)
    else:
        brows, iris = brows_and_irises(base, rgb, L, figure)
        if not hair.any() and (brows >= 1.0).sum() >= BROW_LEAST:
            hair, hair_tone, hair_weight = brows > 0, tone(rgb, brows >= 1.0), brows
    eye_tone = tone(rgb, iris) if iris.sum() >= 20 else None
    if eye_tone is None:
        iris[:] = False

    if hair_weight is None:
        hair_weight = hair.astype(np.float64)
    skin = ic.smoothstep(MATERIAL_SAME * 2.0, MATERIAL_SAME, to_skin) * figure * (1.0 - hair_weight) * ~iris
    return skin, hair_weight, iris.astype(np.float64), hair_tone, eye_tone


def keep_near_main(alpha):
    """Alpha with only the biggest piece and what's near it or big itself: specks and leftovers (a
    stray line from a sheet) go."""
    alpha = alpha.copy()
    there = alpha > 0.02
    labels, count = ic.components(there)
    if count > 1:
        sizes = np.bincount(labels.ravel())
        sizes[0] = 0
        main = int(np.argmax(sizes))
        near = np.unique(labels[ic.grow(labels == main, NEAR)])
        kept = np.union1d(near[near > 0], np.nonzero(sizes >= sizes[main] * 0.02)[0])
        alpha[there & ~np.isin(labels, kept)] = 0.0
    return alpha


# --------------------------------------------------------------------------- #
# Atlases
# --------------------------------------------------------------------------- #

def pack(images):
    """Shelf-packs {name: RGBA} into pages no bigger than PAGE: tallest first, then by name, so the
    same images always land in the same places. Returns the pages and {name: (page, x, y, w, h)}."""
    order = sorted(images, key=lambda k: (-images[k].shape[0], -images[k].shape[1], k))
    pages, places = [], {}
    x = y = shelf = 0
    used = []
    for name in order:
        h, w = images[name].shape[:2]
        if w + PAD * 2 > PAGE or h + PAD * 2 > PAGE:
            fail("%s is %dx%d, bigger than an atlas page" % (name, w, h))
        if not used or x + w + PAD * 2 > PAGE:
            x, y, shelf = 0, y + shelf, 0
        if not used or y + h + PAD * 2 > PAGE:
            used.append([])
            x = y = shelf = 0
        used[-1].append((name, x + PAD, y + PAD))
        places[name] = (len(used) - 1, x + PAD, y + PAD, w, h)
        x += w + PAD * 2
        shelf = max(shelf, h + PAD * 2)
    for content in used:
        width = max(px + images[n].shape[1] for n, px, _ in content) + PAD
        height = max(py + images[n].shape[0] for n, _, py in content) + PAD
        page = np.zeros((height, width, 4), np.uint8)
        for n, px, py in content:
            img = images[n]
            page[py:py + img.shape[0], px:px + img.shape[1]] = img
        pages.append(page)
    return pages, places


# --------------------------------------------------------------------------- #
# Putting a character together (the reference for Characters/Parts/RigComposer.cs)
# --------------------------------------------------------------------------- #

#: Back to front. "head" is the base's bald head, drawn only when there's no face.
ORDER = ("cape", "body", "armor", "head", "face", "facial", "helm", "marks", "weapon", "offhand")


def head_scale(morph):
    """How big the head is drawn on a morphed body: a short body keeps more of its head (a child's
    head is big for them), a tall or broad one keeps it as it is."""
    return min(1.0, morph[0]) ** 0.5


def fit(slot, source, target):
    """How much to scale a part painted on one base's sockets and head box (source) to fit another's
    (target): Characters/Parts/PartCatalog.cs's Fit. Each is {"sockets": {...}, "head": [l, t, w, h]}."""
    if source is target:
        return 1.0, 1.0
    s, t = source["sockets"], target["sockets"]
    if slot in ("head", "face", "facial", "helm", "marks"):
        k = target["head"][3] / source["head"][3]
        return k, k
    if slot == "cape":
        return ((t["chest"][0] - t["back"][0]) / (s["chest"][0] - s["back"][0]),
                (t["root"][1] - t["back"][1]) / (s["root"][1] - s["back"][1]))
    k = (t["root"][1] - t["crown"][1]) / (s["root"][1] - s["crown"][1])
    return k, k


def transform(slot, morph, sockets):
    """Where a slot's socket goes on the morphed body and how its layer scales: (socket, (sx, sy))."""
    mh, mw = morph
    rx, ry = sockets["root"]
    sx, sy = sockets[SLOT_SOCKET[slot]]
    at = (rx + (sx - rx) * mw, ry + (sy - ry) * mh)
    if slot in ("head", "face", "facial", "helm", "marks"):
        s = head_scale(morph)
        return at, (s, s)
    if slot in ("weapon", "offhand"):
        return at, (mh, mh)
    return at, (mw, mh)


def dye(rgb, painted, colour):
    """Pixels (0 to 1) recoloured to a swatch, shaded as they were against the tone their channel
    was painted: Characters/Parts/RigComposer.cs's Dye."""
    y = rgb @ np.array([0.299, 0.587, 0.114])
    ref = max(float(np.asarray(painted) @ np.array([0.299, 0.587, 0.114])), 0.02)
    colour = np.asarray(colour, np.float64)
    dark = colour[None, None, :] * (y / ref)[..., None]
    light = colour[None, None, :] + (1.0 - colour[None, None, :]) * ((y - ref) / max(1e-3, 1.0 - ref))[..., None]
    return np.clip(np.where((y <= ref)[..., None], dark, light), 0.0, 1.0)


#: The piece each slot moves with, back to front: Characters/Parts/Sockets.cs's BoneOf.
BONES = ("back", "body", "head", "near", "far")
BONE_OF = {"cape": "back", "body": "body", "armor": "body", "head": "head", "face": "head", "facial": "head",
           "helm": "head", "marks": "head", "weapon": "near", "offhand": "far"}


def compose(layers, morph, sockets, skin, fits=None, dyes=None):
    """A recipe's layers ({slot: (Layer, pivot)}) put together at their sockets: (premultiplied
    float RGBA, where the root is on it). `fits` scales a slot's part further ({slot: (fx, fy)}): one
    painted on the other base, fitted to this one (fit). `dyes` recolours a slot's two dye channels
    ({slot: [(swatch, painted tone) or None, ...]}, both 0 to 255)."""
    placed = []
    for slot in ORDER:
        if slot not in layers:
            continue
        layer, pivot = layers[slot]
        at, (sx, sy) = transform(slot, morph, sockets)
        fx, fy = (fits or {}).get(slot, (1.0, 1.0))
        sx, sy = sx * fx, sy * fy
        w, h = layer.size
        nw, nh = max(1, int(round(w * sx))), max(1, int(round(h * sy)))
        left, top = int(round(at[0] - pivot[0] * nw / w)), int(round(at[1] - pivot[1] * nh / h))
        rgba = layer.rgba.astype(np.float64) / 255.0
        premultiplied = np.concatenate([rgba[:, :, :3] * rgba[:, :, 3:], rgba[:, :, 3:]], axis=2)
        if layer.mask is not None and skin is not None and slot != "face":
            m = layer.mask[:, :, :1].astype(np.float64) / 255.0
            premultiplied[:, :, :3] *= 1.0 + m * (np.asarray(skin)[None, None, :] - 1.0)
            premultiplied[:, :, :3] = np.minimum(premultiplied[:, :, :3], premultiplied[:, :, 3:])
        for k, pair in enumerate((dyes or {}).get(slot, [])):
            if pair is None or layer.mask is None:
                continue
            swatch, painted = pair
            m = layer.mask[:, :, 1 + k:2 + k].astype(np.float64) / 255.0
            straight = premultiplied[:, :, :3] / np.maximum(premultiplied[:, :, 3:], 1e-6)
            dyed = dye(straight, np.asarray(painted) / 255.0, np.asarray(swatch) / 255.0)
            premultiplied[:, :, :3] = (straight + m * (dyed - straight)) * premultiplied[:, :, 3:]
        if (nw, nh) != (w, h):
            premultiplied = ic.resample(premultiplied, (0, 0, w, h), (nw, nh))
        placed.append((premultiplied, left, top, BONE_OF[slot]))
    x0 = min(l for _, l, _, _ in placed)
    y0 = min(t for _, _, t, _ in placed)
    x1 = max(l + p.shape[1] for p, l, _, _ in placed)
    y1 = max(t + p.shape[0] for p, _, t, _ in placed)
    pieces = {}
    for p, l, t, bone in placed:
        piece = pieces.setdefault(bone, np.zeros((y1 - y0, x1 - x0, 4)))
        region = piece[t - y0:t - y0 + p.shape[0], l - x0:l - x0 + p.shape[1]]
        region[:] = p + region * (1.0 - p[:, :, 3:])
    canvas = np.zeros((y1 - y0, x1 - x0, 4))
    for bone in BONES:
        if bone in pieces:
            canvas = pieces[bone] + canvas * (1.0 - pieces[bone][:, :, 3:])
    root = sockets["root"]
    return canvas, (root[0] - x0, root[1] - y0)


def flat(premultiplied, back):
    """A premultiplied picture over a flat colour, as 8-bit RGB."""
    return np.rint(premultiplied[:, :, :3] * 255.0 + np.asarray(back)[None, None, :] * (1.0 - premultiplied[:, :, 3:])).astype(np.uint8)


# --------------------------------------------------------------------------- #
# Previews
# --------------------------------------------------------------------------- #

def grid(tiles, columns, back):
    th = max(t.shape[0] for t in tiles)
    tw = max(t.shape[1] for t in tiles)
    count = (len(tiles) + columns - 1) // columns
    out = np.full((count * (th + 4) + 4, columns * (tw + 4) + 4, 3), back, np.uint8)
    for k, t in enumerate(tiles):
        r, c = divmod(k, columns)
        y, x = 4 + r * (th + 4) + (th - t.shape[0]), 4 + c * (tw + 4) + (tw - t.shape[1]) // 2
        out[y:y + t.shape[0], x:x + t.shape[1]] = t
    return out


def save_rgb(path, rgb):
    ic.write_png(path, np.dstack([rgb, np.full(rgb.shape[:2], 255, np.uint8)]))


def mark(img, x, y, colour, r=3):
    x, y = int(round(x)), int(round(y))
    img[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1] = colour


def socket_preview(base, body, bald):
    """The base at PART_SCALE with its seam, sockets and head box drawn on it."""
    s = PART_SCALE
    layers = {"body": (body, None), "head": (bald, None)}
    w, h = int(round(CANVAS[0] * s)), int(round(CANVAS[1] * s))
    canvas = np.zeros((h, w, 4))
    for layer, _ in layers.values():
        rgba = layer.rgba.astype(np.float64) / 255.0
        p = np.concatenate([rgba[:, :, :3] * rgba[:, :, 3:], rgba[:, :, 3:]], axis=2)
        x, y = layer.at
        region = canvas[y:y + p.shape[0], x:x + p.shape[1]]
        region[:] = p + region * (1.0 - p[:, :, 3:])
    img = flat(canvas, (40, 44, 56))
    for x in range(w):
        y = int(round(base.seam[min(CANVAS[0] - 1, int(x / s))] * s))
        img[y, x] = (255, 80, 80)
    hx, hy, hw, hh = (v * s for v in base.head)
    img[int(hy), int(hx):int(hx + hw)] = img[int(hy + hh), int(hx):int(hx + hw)] = (90, 200, 255)
    img[int(hy):int(hy + hh), int(hx)] = img[int(hy):int(hy + hh), int(hx + hw)] = (90, 200, 255)
    colours = {"root": (255, 230, 60), "neck": (255, 80, 80), "crown": (90, 200, 255), "chest": (120, 255, 120),
               "back": (255, 140, 255), "hand.near": (255, 160, 40), "hand.far": (200, 120, 40)}
    for name, (x, y) in base.sockets.items():
        mark(img, x * s, y * s, colours[name])
    return img


# --------------------------------------------------------------------------- #
# Writing it all
# --------------------------------------------------------------------------- #

def scaled(point):
    return [round(point[0] * PART_SCALE, 2), round(point[1] * PART_SCALE, 2)]


def as_vector(pid, colour, alpha):
    """A layer's colour and alpha redrawn as vector art at the same size: tools/vectorize.py's shapes
    for it, from VECTOR_CACHE if they're there for this same picture."""
    import vectorize
    drawn = vectorize.render(vectorize.cached(colour, alpha, os.path.join(VECTOR_CACHE, pid + ".svg")))
    return vectorize.straight(drawn)


def no_bases(check):
    """With no mannequin in tools/source/characters (it's being redrawn) there's nothing to cut: the
    game's parts go, and its sections say so, so the game draws everyone as the paperdoll. With
    `check`, says whether that's done."""
    there = sorted(glob.glob(os.path.join(PARTS, "*")))
    if check:
        if there:
            print("import_parts: out of date; run python tools/import_parts.py (no bases, so these go):\n  "
                  + "\n  ".join(rel(p) for p in there))
            return 1
        print("import_parts: up to date (no bases in tools/source/characters yet, so no parts)")
        return 0
    for path in there:
        os.remove(path)
    ic.rewrite(ic.MGCB, M_BEGIN, M_END, mgcb_section([], empty=True), None)
    ic.rewrite(ic.ASSETS, A_BEGIN, A_END, assets_section([], {}, {}, empty=True), A_ANCHOR)
    print("import_parts: no bases in tools/source/characters yet, so no parts; took out %d files" % len(there))
    return 0


def build(check, vector=VECTOR):
    """Imports every part, or says what's out of date with `check`. `vector` redraws them as vector
    art: True for all of them, or a set of part ids (a base's id for its body and bald head) for just
    those, to see how they'd look. With no bases yet, clears them (no_bases)."""
    if not all(os.path.exists(os.path.join(SOURCE, name + ".png")) for name in BASES):
        return no_bases(check)
    text = story()
    edits = basis(text)
    book = recipes(text)
    items, own = gear(text, edits), own_gear(text, edits, book)
    known = ic.game_data()

    bases = {name: Base(name) for name in BASES}
    blanks = {name: blank_of(b) for name, b in bases.items()}
    layers = {}         # part id -> (slot, base, Layer, extra fields)
    pieced = {}         # part id -> {bone: Layer}, a body's or an armor's pieces
    prior = {}          # base -> its body's labels, which its armors are cut by
    def vectored(pid):
        return "vector" if vector is True or (vector and pid in vector) else "painted"

    def drawn(pid, colour, alpha):
        return as_vector(pid, colour, alpha) if vectored(pid) == "vector" else (colour, alpha)

    for name, b in bases.items():
        if os.path.isdir(os.path.join(SOURCE, BODIES, name)):
            # Painted in pieces (tools/body_parts.py): each piece is a bone's, as it was painted.
            body, head, pieces, labels = painted_pieces(name)
            layers[name + ".body"] = ("body", name, body, {})
            layers[name + ".head"] = ("head", name, head, {})
            pieced[name + ".body"], prior[name] = pieces, labels
            continue
        under = rows() >= (b.seam - SKIRT)[None, :]
        colour, alpha = drawn(name, b.colour, b.alpha)
        layers[name + ".body"] = ("body", name, shrink(colour, alpha * under, b.skin * under), {})
        # Everyone's head is the mannequin's: the blank base's once there is one, tinted to their skin.
        k = blanks[name]
        if k is not b:
            colour, alpha = drawn(name + "-blank", k.colour, k.alpha)
        layers[name + ".head"] = ("head", name, shrink(colour, alpha * seam_fade(k), k.skin * k.above), {})
        pieced[name + ".body"], prior[name] = cut_pieces(name, b.colour, b.alpha * under, b.skin * under)

    report, previews = [], {name: ([], []) for name in BASES}
    head_fit = pixel_runtime().get("head_fit", {})
    model_heads = {name: piece_picture(os.path.join(SOURCE, BODIES, name, "head.png"))
                   for name in BASES} if head_fit else {}
    fitted_heads = {}
    # The faces: the new ones, features on the blank base, and the old head-and-hair ones (split)
    # where there's no new one yet.
    faces = {os.path.basename(p)[:-4]: (p, True) for p in glob.glob(os.path.join(OLD_FACES, "face-*.png"))}
    faces.update({fid: (os.path.join(SOURCE, FOLDERS["face"], fid + ".png"), False) for fid in part_ids("face")})
    for fid, (path, old) in sorted(faces.items()):
        base = base_of(fid, edits)
        if base is None:
            fail("%s isn't a face in Story/13-art-prompts.md §4, or what it edits isn't" % rel(path))
        b = bases[base] if old else blanks[base]
        reference = model_heads.get(base) if fid in head_fit.get("faces", []) else None
        colour, alpha, ratio, notes, mask, tones = face_layer(b, load(path), on_blank=not old, reference=reference)
        if reference is not None:
            fitted_heads[fid] = alpha
        hair = mask[:, :, 1] > 0.5
        if old:
            face_alpha, hair_alpha = split_face(b, load(path), alpha, hair, ratio)
        else:
            # Painted on the blank base: the whole head is the face's, its brows and wrinkles and
            # scars, and nothing under the seam (a sheet's cell has ChatGPT's redrawn shoulders there;
            # a beard is an extra).
            face_alpha, hair_alpha = alpha, np.zeros(alpha.shape)
        hid = "hair-" + fid[len("face-"):]
        nothing = np.zeros(alpha.shape)
        if hair_alpha.sum() >= HAIR_LEAST and not os.path.exists(os.path.join(SOURCE, FOLDERS["hair"], hid + ".png")):
            hair_colour, hair_alpha = drawn(hid, colour, hair_alpha)
            hair_mask = np.stack([nothing, mask[:, :, 1] * (hair_alpha > 0), nothing], axis=2)
            layers[hid] = ("helm", base, shrink(hair_colour, hair_alpha, hair_mask), {"tones": [tones[0], None]})
            report.append("  %-24s %s, split from %s's head" % (hid, base, fid))
        facial = (mask[:, :, 1] > 0) & (face_alpha > 0)
        face_mask = np.stack([mask[:, :, 0], mask[:, :, 1] * facial, mask[:, :, 2]], axis=2)
        face_tones = [tones[0] if facial.sum() >= 50 else None, tones[1]]
        colour, face_alpha = drawn(fid, colour, face_alpha)
        layers[fid] = ("face", base, shrink(colour, face_alpha, face_mask), {"skin": [round(float(v), 3) for v in ratio], "tones": face_tones})
        report.append("  %-24s %s, skin %s%s%s" % (fid, base, " ".join("%.2f" % v for v in ratio),
                                                    ", head and hair, split" if old else "",
                                                    ("; " + "; ".join(notes)) if notes else ""))
    # The hairs and helms painted on the blank base: one slot, what's on the head.
    for slot in ("hair", "helm"):
        for pid in part_ids(slot):
            base = base_of(pid, edits)
            if base is None:
                fail("tools/source/characters/%s/%s.png isn't a %s in Story/13-art-prompts.md, or what it edits isn't" % (FOLDERS[slot], pid, slot))
            source = os.path.join(SOURCE, FOLDERS[slot], pid + ".png")

            def make(source=source, base=base, pid=pid, slot=slot):
                if pid in pixel_runtime().get("alpha_hair", []):
                    colour, alpha, mask, tones = cut_piece(ic.read_png(source)[0], True)
                else:
                    colour, alpha, mask, tones = head_piece(blanks[base], load(source), slot == "hair")
                if pid in head_fit.get("hair", {}):
                    from pixel_head_fit import stitch
                    face_id = head_fit["hair"][pid]
                    head_alpha = fitted_heads[face_id] if face_id else model_heads[base][1]
                    colour, alpha, mask = stitch(colour, alpha, mask, head_alpha)
                colour, alpha = drawn(pid, colour, alpha)
                return shrink(colour, alpha, mask), tones

            fit_sources = []
            if pid in head_fit.get("hair", {}):
                fit_sources = [os.path.join(HERE, "pixel_head_fit.py"), os.path.join(SOURCE, "pixel-runtime.json"),
                               os.path.join(SOURCE, BODIES, base, "head.png")]
                face_id = head_fit["hair"][pid]
                if face_id:
                    fit_sources.append(os.path.join(SOURCE, FOLDERS["face"], face_id + ".png"))
            layer, tones = remembered("helm|%s|%s|%s|%s" % (pid, base, vectored(pid),
                                      pid in pixel_runtime().get("alpha_hair", [])), [source] + base_files(base) + fit_sources, make)
            if pid in head_fit.get("hair", {}):
                from pixel_head_fit import finish
                face_id = head_fit["hair"][pid]
                head_layer = layers[face_id if face_id else base + ".head"][2]
                layer = finish(layer, head_layer, (int(CANVAS[0]*PART_SCALE), int(CANVAS[1]*PART_SCALE)))
            layers[pid] = ("helm", base, layer, {"tones": tones})
            report.append("  %-24s %s" % (pid, base))
    extra_layers(blanks, edits, layers, report, drawn, vectored)
    for aid in part_ids("armor"):
        base = base_of(aid, edits)
        if base is None:
            fail("tools/source/characters/armors/%s isn't an armor in Story/13-art-prompts.md §5, or what it edits isn't" % aid)
        folder = os.path.join(SOURCE, FOLDERS["armor"], aid)
        if os.path.isdir(folder):
            # Painted in pieces (tools/body_parts.py): each piece is a bone's, as it was cut.
            def make(folder=folder, base=base):
                return pieced_armor(bases[base], folder)

            sources = piece_files(folder) + piece_files(os.path.join(SOURCE, BODIES, base)) + base_files(base)
            pieces, layer, tones = remembered("armor-pieces|%s|%s" % (aid, base), sources, make)
            layers[aid] = ("armor", base, layer, {"tones": tones})
            pieced[aid] = pieces
            report.append("  %-24s %s, in pieces, dyes %s" % (aid, base, ", ".join("none" if t is None else "#%02x%02x%02x" % tuple(int(round(v)) for v in t) for t in tones)))
            continue
        source = os.path.join(SOURCE, FOLDERS["armor"], aid + ".png")

        def make(source=source, base=base, aid=aid):
            colour, alpha, mask, tones = armor_layer(bases[base], load(source))
            colour, alpha = drawn(aid, colour, alpha)
            return shrink(colour, alpha, mask), cut_pieces(base, colour, alpha, mask, prior[base])[0], tones

        layer, pieces, tones = remembered("armor|%s|%s|%s" % (aid, base, vectored(aid)), [source] + base_files(base), make)
        layers[aid] = ("armor", base, layer, {"tones": tones})
        pieced[aid] = pieces
        report.append("  %-24s %s, dyes %s" % (aid, base, ", ".join("none" if t is None else "#%02x%02x%02x" % tuple(int(round(v)) for v in t) for t in tones)))
    # The capes, painted in the black behind the figure, and what the hands hold.
    for slot in ("cape", "weapon", "offhand"):
        for pid in part_ids(slot):
            base = base_of(pid, edits)
            if base is None:
                fail("tools/source/characters/%s/%s.png isn't a %s in Story/13-art-prompts.md §6, or what it edits isn't" % (FOLDERS[slot], pid, slot))
            source = load(os.path.join(SOURCE, FOLDERS[slot], pid + ".png"))
            if slot == "cape":
                rgba, own_alpha = ic.read_png(os.path.join(SOURCE, FOLDERS[slot], pid + ".png"))
                if own_alpha and (rgba[:, :, 3] == 0).any():
                    # A complete standalone cloak can sweep in front of the body;
                    # subtracting the mannequin would leave body-shaped holes.
                    colour, alpha = rgba[:, :, :3].astype(np.float64), rgba[:, :, 3] / 255.0
                    nothing = np.zeros(alpha.shape)
                    (base_mask, trim_mask), tones = armor_dyes(colour, alpha, nothing)
                    mask = np.stack([nothing, base_mask, trim_mask], axis=2)
                else:
                    colour, alpha, mask, tones = cape_layer(bases[base], source)
            else:
                import weapon_alone as W
                parts = W.alone(base, pid)
                side = "far" if slot == "offhand" else "near"
                if side in parts:
                    pm = parts[side]
                    alpha = pm[:, :, 3]
                    colour = pm[:, :, :3] / np.maximum(alpha[:, :, None], 1e-6) * 255.0
                    mask, tones = None, None
                else:
                    colour, alpha, mask, tones = hand_layer(bases[base], source, "shield" in pid or "buckler" in pid, slot)
            colour, alpha = drawn(pid, colour, alpha)
            layers[pid] = (slot, base, shrink(colour, alpha, mask), {"tones": tones} if tones else {})
            report.append("  %-24s %s" % (pid, base))

    # A second item is an independent far-hand layer, never part of the near weapon.
    import weapon_alone as W
    for path in sorted(glob.glob(os.path.join(W.ALONE, "*.far.json"))):
        note = json.load(open(path, encoding="utf-8"))
        weapon = os.path.basename(path)[:-9]
        if weapon.startswith("offhand-") or weapon not in layers or not os.path.exists(os.path.join(W.ALONE, weapon + ".png")):
            continue
        pid = W.offhand_id(weapon)
        base = note.get("base", layers[weapon][1])
        pm = W.alone(base, pid)["far"]
        alpha = pm[:, :, 3]
        colour = pm[:, :, :3] / np.maximum(alpha[:, :, None], 1e-6) * 255.0
        layers[pid] = ("offhand", base, shrink(colour, alpha), {"kind": note["kind"]})
        report.append("  %-24s %s, split from %s" % (pid, base, weapon))

    # The atlases, a set of pages per slot; a part's mask goes beside it on its page.
    by_slot = {}
    for pid, (slot, base, layer, _) in layers.items():
        group = "base" if slot in ("body", "head") else slot
        for key, piece in ({pid + "@" + bone: p for bone, p in pieced[pid].items()} if pid in pieced else {pid: layer}).items():
            by_slot.setdefault(group, {})[key] = piece.rgba
            if piece.mask is not None:
                by_slot[group][key + "#mask"] = piece.mask
    files, page_sizes, where = {}, {}, {}
    for group in sorted(by_slot):
        pages, places = pack(by_slot[group])
        for k, page in enumerate(pages):
            name = "%s-%d" % (group, k)
            files[name + ".png"] = page
            page_sizes[name] = [page.shape[1], page.shape[0]]
        for pid, (k, x, y, w, h) in places.items():
            where[pid] = ("%s-%d" % (group, k), [x, y, w, h])

    # Each recipe's base, from what its face or armor is painted on, made or not: until its face is
    # painted, someone is the bare mannequin of their base.
    for r in book.values():
        r["base"] = next((base_of(r[k], edits) for k in ("face", "armor") if r.get(k) and base_of(r[k], edits)), None)
    manifest = {"version": 6, "scale": PART_SCALE, "standardHeight": STANDARD * PART_SCALE,
                "canvas": [int(round(CANVAS[0] * PART_SCALE)), int(round(CANVAS[1] * PART_SCALE))],
                "sockets": list(SOCKETS), "slotSockets": SLOT_SOCKET, "order": list(ORDER),
                "bones": [list(b) for b in K.BONES], "draw": list(K.DRAW),
                "pages": page_sizes, "bases": {}, "parts": {}, "recipes": book, "gear": items, "own": own}
    for name, b in bases.items():
        manifest["bases"][name] = {"sockets": {k: scaled(v) for k, v in b.sockets.items()},
                                   "head": [round(v * PART_SCALE, 2) for v in b.head],
                                   "body": name + ".body", "bald": name + ".head", "skin": b.skin_tone,
                                   "joints": {j: scaled(v) for j, v in K.JOINTS[name].items()},
                                   "rigPx": round(K.RIG_PX[name] * PART_SCALE, 4)}

    def placed(key, layer, socket, base):
        """Where a layer is on its page, and its socket in its own pixels."""
        sx, sy = bases[base].sockets[socket]
        page, rect = where[key]
        entry = {"page": page, "rect": rect, "pivot": [round(sx * PART_SCALE - layer.at[0], 2), round(sy * PART_SCALE - layer.at[1], 2)]}
        if key + "#mask" in where:
            entry["maskRect"] = where[key + "#mask"][1]
        return entry

    titles = card_names(text)
    for pid in sorted(layers):
        slot, base, layer, extra = layers[pid]
        socket = SLOT_SOCKET[slot]
        entry = {"slot": slot, "base": base, "socket": socket}
        # A library hair's and an extra's name, from its card, for the creation screen to show.
        name = titles.get(pid[:-2] if pid.endswith("-f") else pid)
        if name and re.match(r"(hair|beard|jewel|skin|ears|horns)-\d\d", pid):
            entry["name"] = name
        if pid in pieced:
            entry["pieces"] = {bone: placed(pid + "@" + bone, p, socket, base) for bone, p in pieced[pid].items()}
        else:
            entry.update(placed(pid, layer, socket, base))
        entry.update(extra)
        manifest["parts"][pid] = entry
    data = json.dumps(manifest, indent=1) + "\n"
    clip_data = CL.dumps(CL.build())

    # A face and its armor are the body, so they have to be on one base; the game won't start with
    # a recipe that puts them on two. Checked here against what every part edits, made or not, so it's
    # caught before anything's painted for it.
    mixed = []
    for rid, r in sorted(book.items()):
        if r["face"] and r["armor"]:
            fb, ab = base_of(r["face"], edits), base_of(r["armor"], edits)
            if fb and ab and fb != ab:
                mixed.append("%s (%s on %s, %s on %s)" % (rid, r["face"], fb, r["armor"], ab))
    if mixed:
        fail("these recipes in Story/13-art-prompts.md §7 put a face and an armor painted on different bases together; give "
             "each an armor made on its face's base:\n  " + "\n  ".join(mixed))

    stale = [p for p in glob.glob(os.path.join(PARTS, "*.png")) if os.path.basename(p) not in files]
    if check:
        late = [rel(os.path.join(PARTS, n)) for n, img in files.items()
                if not os.path.exists(os.path.join(PARTS, n)) or not np.array_equal(ic.read_png(os.path.join(PARTS, n))[0], img)]
        if not os.path.exists(MANIFEST) or open(MANIFEST, encoding="utf-8").read() != data:
            late.append(rel(MANIFEST))
        if not os.path.exists(CLIPS) or open(CLIPS, encoding="utf-8").read() != clip_data:
            late.append(rel(CLIPS))
        late += [rel(p) for p in stale]
        if late:
            print("import_parts: out of date; run python tools/import_parts.py:\n  " + "\n  ".join(late))
            return 1
        print("import_parts: up to date (%d parts on %d pages, %d recipes)" % (len(layers), len(files), len(book)))
        return 0

    os.makedirs(PARTS, exist_ok=True)
    for p in stale:
        os.remove(p)
    for name, img in files.items():
        ic.write_png(os.path.join(PARTS, name), img)
    with open(MANIFEST, "w", encoding="utf-8", newline="\n") as f:
        f.write(data)
    with open(CLIPS, "w", encoding="utf-8", newline="\n") as f:
        f.write(clip_data)
    ic.rewrite(ic.MGCB, M_BEGIN, M_END, mgcb_section(sorted(files)), None)
    ic.rewrite(ic.ASSETS, A_BEGIN, A_END, assets_section(sorted(files), layers, where), A_ANCHOR)

    write_previews(bases, layers, manifest, book)
    unknown = sorted({rid.split(".")[0] for rid in book} - set(known) - {"you-male", "you-female"})
    print("import_parts: %d parts (%d faces) on %d pages, %d recipes, into %s"
          % (len(layers), sum(1 for v in layers.values() if v[0] == "face"), len(files), len(book), rel(PARTS)))
    for name, b in bases.items():
        print("  %s sockets: %s" % (name, ", ".join("%s (%.1f, %.1f)" % (k, v[0] * PART_SCALE, v[1] * PART_SCALE) for k, v in b.sockets.items())))
    print("\n".join(report))
    if stale:
        print("  took out " + ", ".join(os.path.basename(p) for p in stale))
    if unknown:
        print("  recipes for ids the game doesn't have yet (they wait till it does): " + ", ".join(unknown))
    print("  previews in " + rel(PREVIEWS))
    return 0


def write_previews(bases, layers, manifest, book):
    os.makedirs(PREVIEWS, exist_ok=True)
    back = (24, 26, 34)
    sheet = [socket_preview(b, layers[n + ".body"][2], layers[n + ".head"][2]) for n, b in bases.items()]
    save_rgb(os.path.join(PREVIEWS, "sockets.png"), grid(sheet, 2, back))

    def parts_of(pid):
        """A part's whole layer and its socket in its pixels (a body's too, cut into pieces for the game)."""
        slot, base, layer, _ = layers[pid]
        sx, sy = bases[base].sockets[SLOT_SOCKET[slot]]
        return layer, (sx * PART_SCALE - layer.at[0], sy * PART_SCALE - layer.at[1])

    def geometry(name):
        """A base's sockets and head box at PART_SCALE, as fit takes them."""
        return {"sockets": {k: scaled(v) for k, v in bases[name].sockets.items()}, "head": [v * PART_SCALE for v in bases[name].head]}

    faces = {name: ([], []) for name in bases}
    for pid in sorted(p for p in layers if layers[p][0] == "face"):
        slot, base, layer, extra = layers[pid]
        shown = {"body": parts_of(base + ".body"), "head": parts_of(base + ".head"), "face": parts_of(pid)}
        if "hair-" + pid[len("face-"):] in layers:
            shown["helm"] = parts_of("hair-" + pid[len("face-"):])
        canvas, root = compose(shown, (1.0, 1.0), {k: scaled(v) for k, v in bases[base].sockets.items()}, extra["skin"])
        # The portrait's box, as Characters/ImportedFigure.cs takes it, at the canvas's offset.
        hx, hy, hw, hh = (v * PART_SCALE for v in bases[base].head)
        ox, oy = root[0] - bases[base].sockets["root"][0] * PART_SCALE, root[1] - bases[base].sockets["root"][1] * PART_SCALE
        side = max(hw, hh)
        top, mid = hy - side * 0.1 + oy, hx + hw / 2 + ox
        tall = side * 1.4
        crop = canvas[max(0, int(top)):int(top + tall), max(0, int(mid - tall / 2)):int(mid + tall / 2)]
        faces[base][0].append(flat(crop, (70, 76, 92)))
        alone = layer.rgba.astype(np.float64) / 255.0
        faces[base][1].append(flat(np.concatenate([alone[:, :, :3] * alone[:, :, 3:], alone[:, :, 3:]], axis=2), (70, 76, 92)))
    for name, (shown, alone) in faces.items():
        if shown:
            save_rgb(os.path.join(PREVIEWS, "faces-%s.png" % name), grid(shown, 10, back))
            save_rgb(os.path.join(PREVIEWS, "faces-%s-layers.png" % name), grid(alone, 10, back))

    # Every armor on its base, bald, as it comes: what each outfit looks like before anyone wears it.
    for name in bases:
        worn = []
        for pid in sorted(p for p in layers if layers[p][0] == "armor" and layers[p][1] == name):
            canvas, _ = compose({"body": parts_of(name + ".body"), "armor": parts_of(pid), "head": parts_of(name + ".head")},
                                (1.0, 1.0), {k: scaled(v) for k, v in bases[name].sockets.items()}, None)
            worn.append(flat(canvas, (70, 76, 92))[::2, ::2])
        if worn:
            save_rgb(os.path.join(PREVIEWS, "armors-%s.png" % name), grid(worn, 12, back))

    figures = []
    for rid in sorted(book):
        r = book[rid]
        face, armor = r["face"] if r["face"] in layers else None, r["armor"] if r["armor"] in layers else None
        if face is None and armor is None:
            continue
        base = layers[face or armor][1]
        parts = {"body": parts_of(base + ".body"), "head": parts_of(base + ".head")}
        if face:
            parts["face"] = parts_of(face)
        if armor and layers[armor][1] == base:
            parts["armor"] = parts_of(armor)
        head = r.get("helm") if r.get("helm") in layers else ("hair-" + face[len("face-"):]) if face else None
        if head in layers:
            parts["helm"] = parts_of(head)
        # The cape and the weapon, if they're painted, fitted when they're on the other base; and
        # what's held, under the fist.
        fits = {}
        for slot in ("cape", "weapon"):
            if r.get(slot) in layers:
                parts[slot] = parts_of(r[slot])
                if layers[r[slot]][1] != base:
                    fits[slot] = fit(slot, geometry(layers[r[slot]][1]), geometry(base))
        skin = layers[face][3]["skin"] if face else None
        canvas, root = compose(parts, r["morph"], {k: scaled(v) for k, v in bases[base].sockets.items()}, skin, fits=fits)
        img = flat(canvas, (70, 76, 92))
        figures.append(img[::2, ::2])
    if figures:
        save_rgb(os.path.join(PREVIEWS, "recipes.png"), grid(figures, 12, back))
    write_dye_previews(bases, layers, parts_of, back)


# Swatches the dye previews try: an armor's Base and Trim twice over, and a face's hair and eyes.
PREVIEW_DYES = (((150, 28, 40), (222, 176, 70)), ((36, 52, 104), (200, 204, 214)))
PREVIEW_FACE = ((214, 214, 226), (150, 90, 210))


def mask_picture(layer, back):
    """A part's mask over it, greyed: skin orange, the first dye channel magenta, the second cyan."""
    rgba = layer.rgba.astype(np.float64) / 255.0
    grey = (rgba[:, :, :3] @ np.array([0.299, 0.587, 0.114]))[..., None] * np.ones(3) * 0.6
    m = layer.mask.astype(np.float64)[:, :, :3] / 255.0
    paint = grey + m[:, :, :1] * np.array([0.9, 0.5, 0.1]) + m[:, :, 1:2] * np.array([0.95, 0.2, 0.85]) + m[:, :, 2:3] * np.array([0.1, 0.85, 0.95])
    paint = np.clip(paint, 0.0, 1.0)
    return flat(np.concatenate([paint * rgba[:, :, 3:], rgba[:, :, 3:]], axis=2), back)


def write_dye_previews(bases, layers, parts_of, back):
    """dyes-armors-<base>.png: each armor as painted, its mask, and dyed twice; dyes-faces-<base>.png:
    each face as painted, its mask, and its hair and eyes dyed."""
    tile_back = (70, 76, 92)
    for name in bases:
        sockets = {k: scaled(v) for k, v in bases[name].sockets.items()}
        rows_out = []
        for pid in sorted(p for p in layers if layers[p][0] == "armor" and layers[p][1] == name):
            layer, tones = layers[pid][2], layers[pid][3]["tones"]
            parts = {"body": parts_of(name + ".body"), "armor": parts_of(pid), "head": parts_of(name + ".head")}
            shots = [flat(compose(parts, (1.0, 1.0), sockets, None)[0], tile_back)]
            for swatches in PREVIEW_DYES:
                pairs = [(s, t) if t else None for s, t in zip(swatches, tones)]
                shots.append(flat(compose(parts, (1.0, 1.0), sockets, None, dyes={"armor": pairs})[0], tile_back))
            h = max(s.shape[0] for s in shots)
            masked = mask_picture(layer, tile_back)
            shots.insert(1, masked)
            rows_out.append(grid([pad_to(s, h, tile_back)[::2, ::2] for s in shots], 4, tile_back))
        if rows_out:
            save_rgb(os.path.join(PREVIEWS, "dyes-armors-%s.png" % name), grid(rows_out, 3, back))
        faces = []
        for pid in sorted(p for p in layers if layers[p][0] == "face" and layers[p][1] == name):
            layer, extra = layers[pid][2], layers[pid][3]
            pairs = [(s, t) if t else None for s, t in zip(PREVIEW_FACE, extra["tones"])]
            parts = {"face": parts_of(pid)}
            shots = [flat(compose(parts, (1.0, 1.0), sockets, None)[0], tile_back), mask_picture(layer, tile_back),
                     flat(compose(parts, (1.0, 1.0), sockets, None, dyes={"face": pairs})[0], tile_back)]
            h = max(s.shape[0] for s in shots)
            faces.append(grid([pad_to(s, h, tile_back) for s in shots], 3, tile_back))
        if faces:
            save_rgb(os.path.join(PREVIEWS, "dyes-faces-%s.png" % name), grid(faces, 4, back))


def pad_to(img, height, back):
    """A picture made `height` tall by filling under it."""
    if img.shape[0] >= height:
        return img
    out = np.empty((height, img.shape[1], 3), np.uint8)
    out[:] = back
    out[:img.shape[0]] = img
    return out


def body_credits():
    """ASSETS.md's lines for the bodies painted in pieces: tools/body_parts.py, each template it made
    and its layout, and each body's pieces and the base stood up from them, as many as are there."""
    lines = ["tools/body_parts.py - written by Caleb Kiatoukaysi for Legend Quest, pulls a mannequin apart into its "
             "fourteen pieces (the torso one piece, from the neck to the shorts) as a template to paint them on, and puts "
             "a painted template's pieces back on the skeleton at rest, each found where it was painted and fitted to its "
             "own bone (its size, turn and place), one picture per piece, standing the figure up from them as its base", "",
             "tools/rig/scissors.py - written by Caleb Kiatoukaysi for Legend Quest, cuts a whole mannequin into its "
             "fourteen pieces exactly along its drawn lines (the jawline, each joint's seam), each line going with the "
             "piece in front and each piece carried on, in its own colours, under the ones that hide it; put back "
             "together the pieces are the picture again, pixel for pixel", ""]
    for base, who in (("base-male", "man"), ("base-female", "woman")):
        png = os.path.join(SOURCE, "body-parts-%s.png" % who)
        if os.path.exists(png):
            lines += ["tools/source/characters/body-parts-%s.png - the %s's mannequin pulled apart into its fourteen pieces "
                      "on black, the template ChatGPT paints the %s's body on (Story/13 §3.0); made by tools/body_parts.py "
                      "from the jointed mannequin of 2026-11-09, cut by tools/rig/scissors.py" % (who, who, who), "",
                      "tools/source/characters/body-parts-%s.json - where each piece is on body-parts-%s.png and how far "
                      "it's pulled from its place at rest; written by tools/body_parts.py" % (who, who), ""]
        armor = os.path.join(SOURCE, "armor-parts-%s.png" % who)
        folder = os.path.join(SOURCE, BODIES, base)
        if os.path.exists(armor):
            made = ("the painted %s's own pieces, less the head, pulled apart again in body-parts-%s.png's places" % (who, who)
                    if os.path.isdir(folder) else "body-parts-%s.png less the head" % who)
            lines += ["tools/source/characters/armor-parts-%s.png - %s: the %s's thirteen pieces an outfit dresses, the "
                      "template ChatGPT paints each armor on in pieces (Story/13 §5.0); written by tools/body_parts.py"
                      % (who, made, who), ""]
        painted = os.path.join(SOURCE, "sheets", "body-%s.png" % who)
        if os.path.exists(painted):
            lines += ["tools/source/characters/sheets/body-%s.png - the %s's body as ChatGPT painted it on body-parts-%s.png "
                      "(Story/13 §3.0), kept as it came; tools/body_parts.py cuts it into the pieces in %s/%s; %s"
                      % (who, who, who, BODIES, base, CREDIT), ""]
        for path in sorted(glob.glob(os.path.join(folder, "*.png"))):
            bone = os.path.basename(path)[:-4]
            lines += ["tools/source/characters/%s/%s/%s.png - the %s's %s piece at rest on the canvas, cut by "
                      "tools/body_parts.py from the body ChatGPT painted on body-parts-%s.png; %s"
                      % (BODIES, base, bone, who, bone.replace("_", " "), who, CREDIT), ""]
        if os.path.isdir(folder) and os.path.exists(os.path.join(SOURCE, base + ".png")):
            lines += ["tools/source/characters/%s.png - the %s stood up from his or her painted pieces, drawn together "
                      "in their order by tools/body_parts.py: the base every other part is painted on; %s"
                      % (base, who, CREDIT), ""]
    for folder in sorted(p for p in glob.glob(os.path.join(SOURCE, FOLDERS["armor"], "armor-*")) if os.path.isdir(p)):
        aid = os.path.basename(folder)
        # An armor painted whole on its dressing-pose template (tools/dress_pose.py) since 2026-11-18;
        # one painted in pieces on the armor template before that (tools/body_parts.py), whose sheet
        # is kept for the record when the armor's been painted again whole.
        whole = os.path.exists(os.path.join(SOURCE, "whole", aid + ".png"))
        if whole:
            lines += ["tools/source/characters/whole/%s.png - %s as the painter painted it whole on its dressing-pose template "
                      "(the armor brief of 2026-11-18), kept as it came; tools/dress_pose.py cuts it into the pieces in %s/%s; %s"
                      % (aid, aid, FOLDERS["armor"], aid, credit(aid)), ""]
        if os.path.exists(os.path.join(SOURCE, "sheets", aid + ".png")):
            lines += ["tools/source/characters/sheets/%s.png - %s as ChatGPT painted it on its armor template (Story/13 §5), "
                      "kept as it came; %s; %s"
                      % (aid, aid, "painted again whole since, and kept for the record" if whole
                         else "tools/body_parts.py cuts it into the pieces in %s/%s" % (FOLDERS["armor"], aid), credit(aid)), ""]
        for path in piece_files(folder):
            bone = os.path.basename(path)[:-4]
            lines += ["tools/source/characters/%s/%s/%s.png - %s's %s piece at rest on the canvas, cut by %s; %s"
                      % (FOLDERS["armor"], aid, bone, aid, bone.replace("_", " "),
                         "tools/dress_pose.py from the outfit painted whole on its dressing-pose template" if whole
                         else "tools/body_parts.py from the outfit ChatGPT painted on its armor template", credit(aid)), ""]
    return lines


def mgcb_section(names, empty=False):
    """Content.mgcb's section: each page, parts.json and clips.json; nothing at all with no parts (`empty`)."""
    if empty:
        return [M_BEGIN, "", M_END]
    lines = [M_BEGIN, ""]
    for name in names:
        png = "Characters/Parts/" + name
        lines += ["#begin " + png] + list(ic.TEXTURE) + ["/build:" + png, ""]
    lines += ["#begin Characters/Parts/parts.json", "/copy:Characters/Parts/parts.json", ""]
    lines += ["#begin Characters/Parts/clips.json", "/copy:Characters/Parts/clips.json", ""]
    return lines + [M_END]


def assets_section(names, layers, where, empty=False):
    """ASSETS.md's section: the tools, and each file the game has (none with no parts, `empty`)."""
    lines = [A_BEGIN, "## Characters (parts)", "",
             "The characters' parts made in ChatGPT from Story/13-art-prompts.md, each an edit of one of the two bases "
             "(base-male.png and base-female.png in tools/source/characters), cut by `tools/import_parts.py` from the pictures "
             "it keeps in tools/source/characters: keyed off the black, a base split at the jaw seam into its body and its "
             "bald head, a face cut to its head and the hair below its jaw, a body and every armor cut into the skeleton's "
             "pieces, one per bone, shrunk to half size and packed into atlas pages. The game puts each character together "
             "from their recipe at the base's sockets and plays the clips on its skeleton (Characters/Parts).", "",
             "tools/import_parts.py - written by Caleb Kiatoukaysi for Legend Quest, cuts the parts into layers at the bases' "
             "sockets and the bodies and armors into the skeleton's pieces, packs them into atlas pages and writes parts.json "
             "and clips.json", "",
             "tools/split_bases.py - written by Caleb Kiatoukaysi for Legend Quest, stands the two jointed mannequins from one "
             "picture of them side by side each on its own 1024 by 1536 canvas, as base-male.png and base-female.png and "
             "their blank versions", "",
             ] + body_credits() + [
             "tools/rig/skeleton.py - written by Caleb Kiatoukaysi for Legend Quest, the mannequins' skeleton (each joint at "
             "the middle of its painted ball) and the cut of a figure into its bones' pieces along the painted seams, with "
             "what each piece hides filled in; and the forward kinematics the game's own follow", "",
             "tools/rig/clips.py - written by Caleb Kiatoukaysi for Legend Quest, the clips the figures play (standing, "
             "the fighting moves for each kind of weapon, casting, kneeling, sitting, dancing, clapping, jumping, "
             "waving and the cutscenes' gestures) as keys on the skeleton's bones, the feet kept on the ground by IK and "
             "each forearm, hand and the head following a beat behind", "",
             "tools/rig/gait.py - written by Caleb Kiatoukaysi for Legend Quest, the jog, the walk and the run worked out "
             "on the skeleton: planted feet rolling heel to toe at the pace the figure moves, the legs reaching them by "
             "IK, the hips riding on the planted knee, the arms swinging against the legs", "",
             ] + ([] if empty else [
             "Content/Characters/Parts/clips.json - every clip from tools/rig/clips.py, its other names and which clip each "
             "fighting move plays for each kind of weapon; written by tools/import_parts.py", ""]) + [
             "tools/vectorize.py - written by Caleb Kiatoukaysi for Legend Quest, redraws a picture as vector art (flat cel "
             "colours, smooth lines, Bezier outlines) and draws it back at any size; the importer runs the parts through it "
             "when VECTOR is on", "",
             ] + (["No parts yet: the mannequins are being redrawn, and the game draws everyone as the paperdoll till "
                   "they're back in tools/source/characters.", ""] if empty else [
             "Content/Characters/Parts/parts.json - the sockets and joints of each base, the skeleton, where every part "
             "(or each of its pieces) is on its page and which socket it hangs from, and every recipe from "
             "Story/13-art-prompts.md §7; written by tools/import_parts.py", ""])
    for name in names:
        page = name[:-4]
        held = sorted(pid for pid, (p, _) in where.items() if p == page and not pid.endswith("#mask"))
        masks = sum(1 for pid, (p, _) in where.items() if p == page and pid.endswith("#mask"))
        what = ", ".join(held)
        lines += ["Content/Characters/Parts/%s - an atlas page of %d part%s (%s)%s, cut from tools/source/characters; %s"
                  % (name, len(held), "" if len(held) == 1 else "s", what,
                     " and %d mask%s" % (masks, "" if masks == 1 else "s") if masks else "",
                     CREDIT_MIXED if generated() & set(held) else CREDIT), ""]
    return lines + [A_END]


def main(argv):
    parser = argparse.ArgumentParser(description="Cuts the character parts from ChatGPT into the game's sockets and atlases.")
    parser.add_argument("--check", action="store_true", help="say what's out of date and change nothing")
    parser.add_argument("--vector", nargs="*", metavar="ID", default=None,
                        help="redraw the parts as vector art this run, as VECTOR does; with ids, just those parts")
    args = parser.parse_args(argv)
    sys.exit(build(args.check, True if VECTOR or args.vector == [] else set(args.vector) if args.vector else False))


if __name__ == "__main__":
    main(sys.argv[1:])
