"""
Builds the pixel kit: draws every registered part for every build, head size and hand size it's
needed in, and writes the packs the game reads (Content/Characters/Kit/*.kit and palette.json).

    python -m tools.pixel.kit.build              # everything
    python -m tools.pixel.kit.build armor-cast   # only these packs (a batch regenerates its own)
    python -m tools.pixel.kit.build --list       # what's registered, and what the recipes still lack
    python -m tools.pixel.kit.build --jobs=1     # one process (three by default)

The same input always writes the same bytes (the packs are checked in), so run it again after
changing a drawing and commit what changed.

A pack is: the six bytes "LQKIT1", a four-byte length and that much JSON (the header), a four-byte
length and the pieces' pixels, zlib-deflated. The header lists each part (its slot, where its
pieces are placed from, its materials' ramps and roles) and, for each variant (a build like
"m/100x100", a head size on a base like "f/a", or a hand size like "a"), each piece's place in the
pixels, its size and where its top left goes. The body pack also holds each build's joints. A
pixel is one byte: 0 clear, else the tone plus one in its low three bits, the material in the next
four, and the top bit set to keep it through the poser's tidying (an eye, a rivet).
"""

import json
import os
import struct
import sys
import time
import zlib

import numpy as np

from . import palette, registry, rig
from .head import Head, shrink
from .rig import Anchor, Build, Figure, Part

KIT = os.path.join(palette.ROOT, "Content", "Characters", "Kit")
MAGIC = b"LQKIT1"

#: The builds the player (and the Soul-Bound) can be: the creation screen's height and build steps round their recipes.
PLAYER_HEIGHTS = range(92, 112, 2)
PLAYER_WIDTHS = range(88, 128, 4)

#: The party, who can be dressed in anything from the shop.
PARTY = ("soulbound", "sera", "mira", "kael", "brannock")

#: The builds a passer-by can be (PartCatalog.Crowds): a morph anywhere from 0.96 to 1.04 tall and 0.94 to 1.06 wide,
#: or a child's, a small one's or a stout one's. They wear the townsfolk's clothes (the armor-town pack).
CROWD_HEIGHTS = range(96, 106, 2)
CROWD_WIDTHS = range(96, 112, 4)
CROWD_OTHERS = ((72, 80), (74, 84), (86, 128))

#: The stand-ins everyone without their own clothes wears, and so needed for every build there is.
STAND_INS = ("armor-traveller", "armor-traveller-f")

_figures = {}
_drawn = {}


def figure(build):
    if build.key not in _figures:
        _figures[build.key] = Figure(build)
    return _figures[build.key]


def variant_key(entry, build):
    return build.key if entry.scope == "build" else build.head_key if entry.scope == "head" else build.held_key


def draw(pid, build):
    """A part drawn for a build (or for the build's head or hand size): {piece key: (left, top, w, h, bytes)}, kept."""
    entry = registry.PARTS[pid]
    key = variant_key(entry, build)
    if (pid, key) in _drawn:
        return _drawn[(pid, key)]
    if entry.scope == "build":
        on = figure(build)
    elif entry.scope == "head":
        on = Head(build.cls, build.base == "m")
    else:
        on = Anchor(build.cls)
    p = Part(entry.definition, on)
    entry.func(p, on)
    pieces = p.finish()
    if entry.scope == "head":
        pieces = shrink(pieces, build.cls)
    _drawn[(pid, key)] = pieces
    return pieces


def has(pid, build=None):
    entry = registry.PARTS.get(pid)
    if entry is None:
        return False
    return build is None or entry.scope != "head" or build.base in entry.bases


def on_base(pid, build):
    """A part's copy for a build's base: the woman's copy of a library part is its id and -f."""
    if pid is None:
        return None
    if build.base == "f" and has(pid + "-f"):
        return pid + "-f"
    if build.base == "m" and pid.endswith("-f") and has(pid[:-2]):
        return pid[:-2]
    return pid


def recipe_build(recipe):
    return Build.of(recipe["base"], recipe["morph"][0], recipe["morph"][1])


def outfit(recipe_id, overrides=None):
    """A recipe as the kit dresses it: its build, the ids of everything it wears that's in the kit, what's missing, and its colours."""
    f = rig.parts_file()
    recipe = dict(f["recipes"][recipe_id])
    recipe.update(overrides or {})
    build = recipe_build(recipe)
    base = build.base_id
    wears, missing = [base + ".body", base + ".head"], []
    armor = recipe.get("armor")
    if not has(armor):
        if armor:
            missing.append(armor)
        armor = "armor-traveller" if build.base == "m" else "armor-traveller-f"
    for pid in [recipe.get("face"), armor, recipe.get("cape"), recipe.get("helm"), recipe.get("weapon"), recipe.get("offhand")] + list(recipe.get("extras") or []):
        if pid is None:
            continue
        pid = on_base(pid, build)
        if has(pid, build):
            wears.append(pid)
        elif pid not in missing:
            missing.append(pid)
    lists = palette.swatches()
    named = recipe.get("tints") or {}
    tints = {}
    for role, which in (("skin", "skin"), ("hair", "hair"), ("eyes", "eyes")):
        for name, key in lists[which]:
            if name == named.get(role):
                tints[role] = key
    for role in ("base", "trim"):
        if named.get(role):
            tints[role] = dict(lists["cloth"]).get(named[role], named[role])
    return build, wears, missing, tints


def needs():
    """Every (part, build) the game can ask for: what each recipe wears on its build, and the wardrobe on every build that can change clothes."""
    f = rig.parts_file()
    need = {}

    def want(pid, build):
        if pid is None:
            return
        pid = on_base(pid, build)
        if has(pid, build):
            need.setdefault(pid, {})[variant_key(registry.PARTS[pid], build)] = build

    def bare(build):
        want(build.base_id + ".body", build)
        want(build.base_id + ".head", build)
        for stand_in in STAND_INS:
            if registry.PARTS.get(stand_in) and (stand_in.endswith("-f")) == (build.base == "f"):
                want(stand_in, build)

    wardrobe = set()
    for recipe_id, recipe in f["recipes"].items():
        build = recipe_build(recipe)
        bare(build)
        for pid in [recipe.get("face"), recipe.get("armor"), recipe.get("cape"), recipe.get("helm"), recipe.get("weapon"), recipe.get("offhand")] + list(recipe.get("extras") or []):
            want(pid, build)
        if recipe_id.split(".")[0] in PARTY:
            wardrobe.add(build)
    for base in "mf":
        for hp in PLAYER_HEIGHTS:
            for wp in PLAYER_WIDTHS:
                wardrobe.add(Build(base, hp, wp))

    gear = set()
    for row in f["gear"]:
        gear.update(p for p in row["parts"].values() if p)
    # A companion's own pieces go only on their own builds; the Soul-Bound's on every build she can be made.
    for who, rows in f["own"].items():
        theirs = {recipe_build(r) for rid, r in f["recipes"].items() if rid.split(".")[0] == who}
        if who == "soulbound":
            theirs |= {Build("f", hp, wp) for hp in PLAYER_HEIGHTS for wp in PLAYER_WIDTHS}
        for build in theirs:
            for row in rows:
                want(row["part"], build)
    for build in sorted(wardrobe, key=lambda b: b.key):
        bare(build)
        for pid in sorted(gear):
            entry = registry.PARTS.get(pid)
            if entry is None:
                continue
            # An armour is drawn for one base; the rest go on either.
            if entry.slot == "armor" and pid.endswith("-f") != (build.base == "f") and (has(pid + "-f") or pid.endswith("-f")):
                continue
            want(pid, build)
        # Everything the creation screen offers for the head, in the wardrobe's head sizes.
        for pid, entry in registry.PARTS.items():
            if entry.scope == "head" and entry.pack in ("face", "hair", "extra") and build.base in entry.bases:
                want(pid, build)
    # The crowds: the townsfolk's clothes and every head, on every build a passer-by can be.
    def base_of(pid):
        painted = f["parts"].get(pid)
        if painted:
            return rig.LETTER[painted["base"]]
        on = {rig.LETTER[r["base"]] for r in f["recipes"].values() if r.get("armor") == pid}
        return on.pop() if len(on) == 1 else None

    town = sorted(pid for pid, entry in registry.PARTS.items() if entry.pack == "armor-town")
    for base in "mf":
        crowd = [Build(base, hp, wp) for hp in CROWD_HEIGHTS for wp in CROWD_WIDTHS] + [Build(base, hp, wp) for hp, wp in CROWD_OTHERS]
        for build in crowd:
            bare(build)
            for pid in town:
                if base_of(pid) in (base, None):
                    want(pid, build)
            for pid, entry in registry.PARTS.items():
                if entry.scope == "head" and entry.pack in ("face", "hair", "extra") and build.base in entry.bases:
                    want(pid, build)
    return need


def _draw_part(job):
    """One part drawn in every variant asked for, in a worker of its own: its materials and its pieces by variant."""
    pid, variants = job
    if not registry.PARTS:
        registry.load_all()
    drawn = {key: draw(pid, Build(*spec)) for key, spec in variants}
    return pid, registry.PARTS[pid].definition.materials, drawn


def draw_all(need, packs, jobs):
    """Draws every part of some packs, several at once. A part's variants are always drawn in the same order by one worker, so its materials come out numbered the same however the work is shared."""
    work = [(pid, [(key, (b.base, b.hp, b.wp)) for key, b in sorted(need[pid].items())]) for pid in sorted(need) if registry.PARTS[pid].pack in packs]
    if jobs <= 1 or len(work) < 4:
        results = map(_draw_part, work)
    else:
        import multiprocessing
        with multiprocessing.Pool(jobs) as pool:
            results = pool.map(_draw_part, work, chunksize=1)
    for pid, materials, drawn in results:
        definition = registry.PARTS[pid].definition
        definition.materials = materials
        definition._index = {m["name"]: i + 1 for i, m in enumerate(materials)}
        for key, pieces in drawn.items():
            _drawn[(pid, key)] = pieces


def write_pack(name, need):
    """Writes a pack from its parts as drawn. Returns how many pieces and bytes."""
    header = {"pack": name, "parts": {}}
    blob = bytearray()
    count = 0
    if name == "body":
        builds = {}
        for pid, variants in need.items():
            if registry.PARTS[pid].slot == "body":
                builds.update(variants)
        header["figures"] = {key: figure(build).meta() for key, build in sorted(builds.items())}
    for pid in sorted(need):
        entry = registry.PARTS[pid]
        if entry.pack != name:
            continue
        variants = {}
        for key in sorted(need[pid]):
            pieces = draw(pid, need[pid][key])
            rows = {}
            for piece in sorted(pieces):
                left, top, w, h, data = pieces[piece]
                rows[piece] = [len(blob), w, h, left, top]
                blob.extend(np.ascontiguousarray(data, np.uint8).tobytes())
                count += 1
            variants[key] = rows
        header["parts"][pid] = {
            "slot": entry.slot,
            "anchor": rig.SLOT_ANCHOR.get(entry.slot, "feet"),
            "shield": entry.shield,
            "materials": [{"ramp": [c.lstrip("#") for c in m["ramp"]], "role": m["role"], "style": m["style"]} for m in entry.definition.materials],
            "variants": variants,
        }
    text = json.dumps(header, sort_keys=True, separators=(",", ":")).encode("utf-8")
    packed = zlib.compress(bytes(blob), 9)
    os.makedirs(KIT, exist_ok=True)
    path = os.path.join(KIT, name + ".kit")
    with open(path, "wb") as out:
        out.write(MAGIC)
        out.write(struct.pack("<I", len(text)))
        out.write(text)
        out.write(struct.pack("<I", len(blob)))
        out.write(packed)
    return count, os.path.getsize(path)


def report():
    """What's registered by slot, and what each recipe still lacks."""
    f = rig.parts_file()
    by_slot = {}
    for pid, entry in sorted(registry.PARTS.items()):
        by_slot.setdefault(entry.slot, []).append(pid)
    for slot in rig.SLOTS:
        print("%-8s %3d  %s" % (slot, len(by_slot.get(slot, [])), " ".join(by_slot.get(slot, []))))
    lacking = {}
    for recipe_id in f["recipes"]:
        _, _, missing, _ = outfit(recipe_id)
        for pid in missing:
            lacking.setdefault(pid, []).append(recipe_id)
    print("\n%d parts the recipes name aren't in the kit yet:" % len(lacking))
    for pid in sorted(lacking):
        print("  %-28s %s" % (pid, ", ".join(lacking[pid][:6]) + (" ..." if len(lacking[pid]) > 6 else "")))


def figure_picture(recipe_id, overrides=None, tints=None, **how):
    """A recipe at rest, as review.assemble draws it."""
    from . import review
    build, wears, missing, own = outfit(recipe_id, overrides)
    own.update(tints or {})
    fig = figure(build)
    worn = []
    shield = False
    for pid in wears:
        entry = registry.PARTS[pid]
        origin = {"build": (0, 0), "head": fig.neck}.get(entry.scope) or (fig.hand_near if entry.slot == "weapon" else fig.hand_far)
        worn.append((entry.definition, draw(pid, build), origin))
        shield |= entry.shield
    picture, feet = review.assemble(fig, worn, own, shield=shield, **how)
    return picture, feet, missing


CAST = ("you-male", "you-female", "soulbound", "brannock", "sera", "mira", "kael", "corra", "tomas", "grell", "watch", "hale")


def review(argv, out):
    from . import review as rv
    registry.load_all()
    zoom = 6
    names = [a for a in argv if not a.startswith("-")] or list(CAST)
    cells = []
    for name in names:
        # name, or name:slot=part,slot=part to try something on (armor, cape, helm, weapon, offhand, face).
        name, _, swaps = name.partition(":")
        overrides = dict(s.split("=", 1) for s in swaps.split(",")) if swaps else None
        picture, feet, missing = figure_picture(name, overrides)
        cells.append((picture, feet, name + ("  -" + str(len(missing)) if missing else "")))
        if missing:
            print(name, "lacks", " ".join(missing))
    name = next((a.split("=", 1)[1] for a in argv if a.startswith("--name=")), "cast" if len(names) > 1 else names[0])
    path = os.path.join(out, name + ".png")
    rv.sheet(cells, zoom=zoom, columns=min(len(cells), 6), cell=(56, 122), path=path)
    # And at the size the game shows it (an art pixel is two screen pixels), which is how it's judged.
    rv.sheet(cells, zoom=2, columns=min(len(cells), 6), cell=(56, 122), path=os.path.join(out, name + "-x2.png"))
    print(path)


def main(argv):
    registry.load_all()
    if "--list" in argv:
        report()
        return
    only = [a for a in argv if not a.startswith("-")]
    jobs = int(next((a.split("=", 1)[1] for a in argv if a.startswith("--jobs=")), 3))
    start = time.time()
    need = needs()
    os.makedirs(KIT, exist_ok=True)
    palette.write_palette(os.path.join(KIT, "palette.json"))
    draw_all(need, only or registry.PACKS, jobs)
    for name in registry.PACKS:
        if only and name not in only:
            continue
        count, size = write_pack(name, need)
        print("%-14s %6d pieces %8d bytes" % (name + ".kit", count, size))
    print("%.1fs" % (time.time() - start))


if __name__ == "__main__":
    main(sys.argv[1:])
