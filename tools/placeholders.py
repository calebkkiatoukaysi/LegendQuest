"""
Turns the art that wasn't made in ChatGPT into plain grey placeholders, so it's plain to see what
ChatGPT still has to paint. Run it from anywhere:

    python tools/placeholders.py            # writes the placeholders (only the files that change)
    python tools/placeholders.py --list     # what it would change, and why, without writing
    python tools/placeholders.py --check    # exits 1 if any of them isn't a placeholder yet

What it changes comes from docs/art-provenance.csv: every PNG under Content/ whose origin is code
(drawn by one of the Python generators) or gemini (painted with Google's Gemini image model), in the
categories prop, tile, item-icon, painting, creature and character. The interface (ui), the effects
(fx), ChatGPT's own art and the walkers' .kit files are left alone.

A placeholder keeps its picture's exact size and alpha, so footprints, frames and atlases still line
up and nothing in Content.mgcb or the game's data changes:

  - a picture with any transparency: every visible pixel a flat warm light grey, with a 1-pixel
    darker line inside its edge (wherever the alpha falls below half), so each frame of a sheet
    keeps its own outline; a pixel that's mostly transparent takes the line's colour
  - a fully opaque picture: a checker of two greys on its own grid, 16 pixels, with a 1-pixel grid
    line; a tileset is checkered tile by tile on its tile size (World/TilesetCatalog.cs's texels a
    tile), each opaque tile one square, and a tile with transparency drawn like a sprite

The character atlases in Content/Characters/Parts/ hold ChatGPT's parts and Gemini's side by side,
so only the rectangles parts.json gives the Gemini parts are changed: a part is Gemini's if
tools/source/characters/generated.json lists it, or if ASSETS.md credits a picture in
tools/source/characters/ named for it to Gemini (the weapons painted alone). A placeholdered part's
dye mask is cleared too (its colour zeroed, its alpha kept), so the game doesn't tint the grey.

Everything here depends only on each pixel's alpha and place, so a second run writes the same bytes
and changes nothing. To put real art back, cut ChatGPT's picture in through its pipeline, which
overwrites the placeholder; rerunning a file's old generator brings Claude's or Gemini's art back.

Needs CPython with numpy and pillow. Written by Caleb Kiatoukaysi for Legend Quest; public domain.
"""

import argparse
import csv
import json
import os
import re
import sys

import numpy as np
from PIL import Image

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
PROVENANCE = os.path.join(ROOT, "docs", "art-provenance.csv")
ASSETS = os.path.join(ROOT, "ASSETS.md")
PARTS_DIR = "Content/Characters/Parts/"
PARTS_JSON = os.path.join(ROOT, "Content", "Characters", "Parts", "parts.json")
GENERATED = os.path.join(ROOT, "tools", "source", "characters", "generated.json")
TILESETS = os.path.join(ROOT, "World", "TilesetCatalog.cs")

#: The origins that become placeholders, and the categories they do in.
ORIGINS = ("code", "gemini", "mixed")
CATEGORIES = ("prop", "tile", "item-icon", "painting", "creature", "character")

#: Files that match but aren't pictures: data the game reads colours out of.
NOT_PICTURES = {
    "Content/gear-palettes.png": "palette data (gear's key colours and tints), not a picture; Paperdoll.cs reads it",
}

FILL = (200, 196, 190)
LINE = (110, 104, 100)
CHECK_A = (192, 188, 182)
CHECK_B = (172, 168, 162)
GRID = (150, 146, 140)
GRID_STEP = 16
#: Alpha at and above which a pixel counts as inside the shape for its outline.
INSIDE = 128


# -- the pictures --------------------------------------------------------------------------------

def sprite(alpha):
    """RGB for a picture with transparency: flat grey inside, a line along the alpha's edge."""
    h, w = alpha.shape
    inside = alpha >= INSIDE
    padded = np.zeros((h + 2, w + 2), bool)
    padded[1:-1, 1:-1] = inside
    surrounded = padded[:-2, 1:-1] & padded[2:, 1:-1] & padded[1:-1, :-2] & padded[1:-1, 2:]
    edge = (inside & ~surrounded) | ((alpha > 0) & ~inside)
    rgb = np.zeros((h, w, 3), np.uint8)
    rgb[alpha > 0] = FILL
    rgb[edge] = LINE
    return rgb


def checker(h, w, step, ox=0, oy=0, close=True):
    """RGB of a checker of `step`-pixel squares with a grid line on each square's top and left (and,
    if `close`, along the picture's right and bottom too)."""
    yy, xx = np.mgrid[:h, :w]
    gx, gy = (xx + ox) // step, (yy + oy) // step
    rgb = np.where(((gx + gy) % 2 == 0)[:, :, None], np.array(CHECK_A, np.uint8), np.array(CHECK_B, np.uint8))
    line = ((xx + ox) % step == 0) | ((yy + oy) % step == 0)
    if close:
        line |= (xx == w - 1) | (yy == h - 1)
    rgb[line] = GRID
    return rgb.astype(np.uint8)


def placeholder(rgba, tile=None):
    """The placeholder for a whole picture, same size and alpha. `tile`: the tile size of a tileset."""
    alpha = rgba[:, :, 3]
    h, w = alpha.shape
    out = rgba.copy()
    if tile is None:
        out[:, :, :3] = checker(h, w, GRID_STEP) if (alpha == 255).all() else sprite(alpha)
        return out
    out[:, :, :3] = sprite(alpha)
    for ty in range(0, h - tile + 1, tile):
        for tx in range(0, w - tile + 1, tile):
            if (alpha[ty:ty + tile, tx:tx + tile] == 255).all():
                odd = (tx // tile + ty // tile) % 2
                cell = np.full((tile, tile, 3), CHECK_B if odd else CHECK_A, np.uint8)
                cell[0, :] = GRID
                cell[:, 0] = GRID
                out[ty:ty + tile, tx:tx + tile, :3] = cell
    return out


# -- what to change ------------------------------------------------------------------------------

def tile_texels():
    """Texels across a tile on the tilesets, off World/TilesetCatalog.cs (64 if it can't say)."""
    try:
        with open(TILESETS, encoding="utf-8") as f:
            text = f.read()
    except OSError:
        return 64
    m = re.search(r"PaintedTexels\s*=\s*(\d+)", text)
    sizes = {int(m.group(1))} if m else set()
    sizes |= {int(n) for n in re.findall(r"TileTexels\s*=\s*(\d+)", text)}
    return sizes.pop() if len(sizes) == 1 else 64


def gemini_parts():
    """The ids of the character parts painted with Gemini rather than ChatGPT."""
    ids = set()
    if os.path.exists(GENERATED):
        with open(GENERATED, encoding="utf-8") as f:
            ids |= set(json.load(f).get("ids", []))
    with open(ASSETS, encoding="utf-8") as f:
        for line in f:
            m = re.match(r"tools/source/characters/(\S+)\.png - (.*)", line)
            if not m or "Gemini" not in m.group(2):
                continue
            comps = m.group(1).split("/")
            ids.add(comps[-1].split(".")[0])
            ids.update(comps[:-1])
    return ids


def part_rects(page):
    """(colour rects, mask rects, Gemini part count, ChatGPT part count) of a Parts atlas page: the
    rectangles of its Gemini parts."""
    with open(PARTS_JSON, encoding="utf-8") as f:
        parts = json.load(f)["parts"]
    gemini = gemini_parts()
    rects, masks, ours, theirs = [], [], set(), set()
    for pid, p in parts.items():
        pieces = list(p["pieces"].values()) if p.get("pieces") else [p]
        here = [pc for pc in pieces if pc.get("page") == page]
        if not here:
            continue
        if pid not in gemini:
            theirs.add(pid)
            continue
        ours.add(pid)
        for pc in here:
            rects.append(tuple(pc["rect"]))
            if pc.get("maskRect"):
                masks.append(tuple(pc["maskRect"]))
    return sorted(rects), sorted(masks), len(ours), len(theirs)


def targets():
    """Every file to placeholder as (path, row, how), and every row passed over as (path, reason)."""
    with open(PROVENANCE, encoding="utf-8", newline="") as f:
        rows = list(csv.DictReader(f))
    tile = tile_texels()
    found, skipped = [], []
    for row in rows:
        path = row["path"]
        if row["origin"] not in ORIGINS or row["category"] not in CATEGORIES:
            continue
        if not path.startswith("Content/") or not path.endswith(".png"):
            continue
        if path in NOT_PICTURES:
            skipped.append((path, NOT_PICTURES[path]))
            continue
        if not os.path.isfile(os.path.join(ROOT, path)):
            skipped.append((path, "no such file"))
            continue
        if path.startswith(PARTS_DIR):
            page = os.path.splitext(os.path.basename(path))[0]
            rects, masks, ours, theirs = part_rects(page)
            if not rects:
                skipped.append((path, f"{row['origin']}, but no part on it is Gemini's"))
                continue
            how = {"kind": "parts", "rects": rects, "masks": masks,
                   "why": f"{ours} Gemini part(s) of {ours + theirs}; only their rectangles and masks"}
        elif row["origin"] == "mixed":
            skipped.append((path, "mixed, and nothing says which of it is whose"))
            continue
        elif path.startswith("Content/Tiles/"):
            how = {"kind": "tiles", "tile": tile, "why": f"tileset, {tile} texels a tile"}
        else:
            how = {"kind": "whole", "why": "whole picture"}
        found.append((path, row, how))
    return found, skipped


def render(path, how):
    """(current pixels, placeholder pixels) for one file."""
    with Image.open(os.path.join(ROOT, path)) as im:
        rgba = np.array(im.convert("RGBA"))
    if how["kind"] == "whole":
        return rgba, placeholder(rgba)
    if how["kind"] == "tiles":
        return rgba, placeholder(rgba, how["tile"])
    out = rgba.copy()
    for x, y, w, h in how["masks"]:
        out[y:y + h, x:x + w, :3] = 0
    for x, y, w, h in how["rects"]:
        out[y:y + h, x:x + w, :3] = sprite(out[y:y + h, x:x + w, 3])
    return rgba, out


def main():
    ap = argparse.ArgumentParser(description=__doc__.strip().splitlines()[0])
    ap.add_argument("--list", action="store_true", help="print what would change and why, write nothing")
    ap.add_argument("--check", action="store_true", help="exit 1 if any target isn't a placeholder yet")
    args = ap.parse_args()

    found, skipped = targets()
    stale, written = [], 0
    for path, row, how in found:
        before, after = render(path, how)
        done = np.array_equal(before, after)
        if args.list:
            state = "placeholder" if done else "to change"
            print(f"{path}  [{row['category']}, {row['origin']}, {row['made_by']}] {how['why']}: {state}")
        elif args.check:
            if not done:
                stale.append(path)
        elif not done:
            Image.fromarray(after, "RGBA").save(os.path.join(ROOT, path), format="PNG", compress_level=9)
            written += 1

    # The provenance table's placeholder column has to agree with what this changes.
    with open(PROVENANCE, encoding="utf-8", newline="") as f:
        rows = list(csv.DictReader(f))
    marked = {r["path"] for r in rows if r.get("placeholder") == "yes"}
    wanted = {path for path, _, _ in found}
    disagree = sorted(marked ^ wanted) if rows and "placeholder" in rows[0] else ["(no placeholder column)"]

    if args.list:
        for path, reason in skipped:
            print(f"{path}  left alone: {reason}")
        print(f"{len(found)} file(s), {len(skipped)} left alone")
    elif args.check:
        for path in stale:
            print(f"not a placeholder yet: {path}")
        for path in disagree:
            print(f"docs/art-provenance.csv's placeholder column is wrong for {path}")
        if stale or disagree:
            print(f"{len(stale)} of {len(found)} not placeholders yet; run python tools/placeholders.py")
            return 1
        print(f"all {len(found)} placeholders in place")
    else:
        print(f"wrote {written} placeholder(s); {len(found) - written} already were")
        for path in disagree:
            print(f"warning: docs/art-provenance.csv's placeholder column is wrong for {path}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
