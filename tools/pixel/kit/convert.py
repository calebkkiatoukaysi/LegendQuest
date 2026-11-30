"""
From a painted part to the kit's grid: reads a part out of the game's atlas (parts.json and its
pages, so exactly what the painted look draws), lays it on the kit's art-pixel grid and cuts its
colours into a ramp's tones. What comes out is a small grid of tone numbers, which a drawing
function lays down with `stamp` (and then tidies or redraws by hand: a converted grid is a first
draft, and the kit's rules in docs/pixel-kit.md section 5 still judge it).

    python -m tools.pixel.kit.convert hair hair-cast-kael        # print a head part's grid
    python -m tools.pixel.kit.convert hair hair-cast-kael --png=../kit-shots/review/kael-grid.png
    python -m tools.pixel.kit.convert cast                       # write cast_grids.py (the cast's hair)

How a painted part is brought down:

- **Where.** A head part is placed by the painted head's own box (parts.json `bases.<base>.head`)
  mapped onto the kit skull's box (head.OUTLINE), so the hair sits on the kit skull where it sat
  on the painted one. A body part is placed by the build's joints (see `figure_grid`).
- **The outline goes.** The painted sprites carry their own dark outline; the kit never draws one
  into a piece (the poser draws it round the posed figure). The part's silhouette is taken in by
  the outline's width before it's sampled.
- **Tones, not colours.** Each art pixel takes the mean colour of what it covers, and those are cut
  into the ramp's five drawn tones by where their lightness falls among the part's own (`cut`), so
  the part is in the kit's ramp and a dye is exact.
"""

import json
import os
import sys

import numpy as np
from PIL import Image

from . import head as kit_head
from . import palette

PARTS_DIR = os.path.join(palette.ROOT, "Content", "Characters", "Parts")

_file = None
_pages = {}


def parts_file():
    global _file
    if _file is None:
        with open(os.path.join(PARTS_DIR, "parts.json"), encoding="utf-8") as f:
            _file = json.load(f)
    return _file


def page(name):
    if name not in _pages:
        _pages[name] = np.asarray(Image.open(os.path.join(PARTS_DIR, name + ".png")).convert("RGBA")).astype(np.float32)
    return _pages[name]


def painted(pid, base=None):
    """A painted part on its base's canvas: (rgba float array, left, top) in the atlas's own pixels."""
    f = parts_file()
    p = f["parts"][pid]
    b = f["bases"][base or p["base"]]
    x, y, w, h = p["rect"]
    cut = page(p["page"])[y:y + h, x:x + w]
    s = b["sockets"][p["socket"]]
    return cut, s[0] - p["pivot"][0], s[1] - p["pivot"][1]


def _erode(mask, r):
    """A mask taken in by r pixels (a square brush: the painted outlines are square-cornered)."""
    out = mask.copy()
    for _ in range(int(r)):
        m = out.copy()
        m[1:, :] &= out[:-1, :]
        m[:-1, :] &= out[1:, :]
        m[:, 1:] &= out[:, :-1]
        m[:, :-1] &= out[:, 1:]
        out = m
    return out


def sample(pid, base, src_box, kit_box, erode=3, cover=0.5, scale=1.0):
    """
    A painted part on the kit's grid. `src_box` (x, y, w, h in atlas pixels on the base's canvas)
    is laid on `kit_box` (x, y, w, h in art pixels); `scale` shrinks or grows the part about the
    box's middle. Returns (left, top, covered, rgb): the art pixel of the grid's corner, which
    cells the part covers, and each cell's mean colour.
    """
    cut, left, top = painted(pid, base)
    alpha = cut[..., 3] > 128
    alpha = _erode(alpha, erode)
    sx, sy, sw, sh = src_box
    kx, ky, kw, kh = kit_box
    px, py = sw / kw / scale, sh / kh / scale     # atlas pixels to an art pixel
    mx, my = sx + sw / 2.0, sy + sh / 2.0         # the boxes' middles stay put
    cx, cy = kx + kw / 2.0, ky + kh / 2.0
    h, w = alpha.shape
    # The grid that covers the whole part.
    gx0 = int(np.floor(cx + (left - mx) / px)) - 1
    gy0 = int(np.floor(cy + (top - my) / py)) - 1
    gx1 = int(np.ceil(cx + (left + w - mx) / px)) + 1
    gy1 = int(np.ceil(cy + (top + h - my) / py)) + 1
    covered = np.zeros((gy1 - gy0, gx1 - gx0), bool)
    rgb = np.zeros((gy1 - gy0, gx1 - gx0, 3), np.float32)
    for gy in range(gy0, gy1):
        y0 = int(round(my + (gy - cy) * py - top))
        y1 = int(round(my + (gy + 1 - cy) * py - top))
        if y1 <= 0 or y0 >= h:
            continue
        for gx in range(gx0, gx1):
            x0 = int(round(mx + (gx - cx) * px - left))
            x1 = int(round(mx + (gx + 1 - cx) * px - left))
            if x1 <= 0 or x0 >= w:
                continue
            a = alpha[max(y0, 0):y1, max(x0, 0):x1]
            area = max(1, (y1 - y0) * (x1 - x0))
            if a.sum() / area >= cover:
                covered[gy - gy0, gx - gx0] = True
                rgb[gy - gy0, gx - gx0] = cut[max(y0, 0):y1, max(x0, 0):x1, :3][a].mean(axis=0)
    return gx0, gy0, covered, rgb


def lightness(rgb):
    return rgb[..., 0] * 0.30 + rgb[..., 1] * 0.59 + rgb[..., 2] * 0.11


#: What share of a part goes to each tone, darkest first (deep, shadow, base, light, shine).
SHARES = (0.10, 0.27, 0.40, 0.18, 0.05)


def cut(covered, rgb, shares=SHARES):
    """Each covered cell's tone (1 deep .. 5 shine, 0 clear) by where its lightness falls among the part's own."""
    light = lightness(rgb)
    values = np.sort(light[covered])
    out = np.zeros(covered.shape, np.uint8)
    if values.size == 0:
        return out
    edges, at = [], 0.0
    for share in shares[:-1]:
        at += share
        edges.append(values[min(values.size - 1, int(at * values.size))])
    tone = 1 + sum((light > e).astype(np.uint8) for e in edges)
    out[covered] = tone[covered]
    return out


def skull_box():
    top, rows = kit_head.OUTLINE
    left = min(r[0] for r in rows)
    right = max(r[1] for r in rows)
    return left, top, right - left + 1, len(rows)


def head_grid(pid, base=None, erode=3, scale=1.0, shares=SHARES, grey=None):
    """
    A painted head part (a hairstyle, a helm) on the kit skull: (left, top, rows), the rows strings
    of '.' and '1'..'5'. With `grey` (a letter), cells that are pale and nearly colourless (a band,
    a ribbon: not hair) come out as that letter where lit and its capital where shaded.
    """
    f = parts_file()
    base = base or f["parts"][pid]["base"]
    left, top, covered, rgb = sample(pid, base, f["bases"][base]["head"], skull_box(), erode=erode, scale=scale)
    other = np.zeros(covered.shape, bool)
    if grey:
        spread = rgb.max(axis=2) - rgb.min(axis=2)
        other = covered & (spread < 28) & (lightness(rgb) > 120)
    tones = cut(covered & ~other, rgb, shares)
    rows = []
    for y in range(covered.shape[0]):
        row = ""
        for x in range(covered.shape[1]):
            if other[y, x]:
                row += grey if lightness(rgb[y, x]) > 165 else grey.upper()
            else:
                row += ".12345"[tones[y, x]]
        rows.append(row)
    return trim(left, top, rows)


def trim(left, top, rows):
    """A grid with its empty edges taken off."""
    while rows and not rows[0].strip("."):
        rows, top = rows[1:], top + 1
    while rows and not rows[-1].strip("."):
        rows = rows[:-1]
    if not rows:
        return left, top, rows
    lead = min(len(r) - len(r.lstrip(".")) for r in rows)
    width = max(len(r.rstrip(".")) for r in rows)
    return left + lead, top, [r[lead:width].ljust(width - lead, ".") for r in rows]


def stamp(layer, grid, legend=None, material="hair", dx=0, dy=0, only=None, keep=False):
    """
    Lays a grid down on a layer: `grid` is (left, top, rows); digits are `material`'s tones (1 deep
    .. 5 shine) and letters are looked up in `legend` (letter -> (material, tone)). `only` is a
    function (x, y) -> bool saying which cells may be drawn.
    """
    left, top, rows = grid
    legend = legend or {}
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch in ". ":
                continue
            x, y = left + i + dx, top + j + dy
            if only is not None and not only(x, y):
                continue
            if ch.isdigit():
                layer.dot(x, y, material, int(ch), keep=keep)
            else:
                m, tone = legend[ch]
                layer.dot(x, y, m, tone, keep=keep)


def picture(grid, zoom=8):
    """A grid as a picture, with the kit skull under it, to look a draft over."""
    left, top, rows = grid
    tones = {"1": (40, 26, 44), "2": (86, 52, 46), "3": (150, 92, 60), "4": (212, 150, 84), "5": (250, 214, 140)}
    stop, srows = kit_head.OUTLINE
    x0 = min(left, -9) - 1
    y0 = min(top, stop) - 1
    x1 = max(left + max(len(r) for r in rows), 8) + 1
    y1 = max(top + len(rows), 2) + 1
    im = Image.new("RGB", (x1 - x0, y1 - y0), (132, 150, 128))
    for i, (a, b) in enumerate(srows):
        for x in range(a, b + 1):
            im.putpixel((x - x0, stop + i - y0), (236, 178, 130))
    m = kit_head.MARKS
    for x in (m["near"], m["near"] + 1, m["near"] + 2, m["far"], m["far"] + 1):
        im.putpixel((x - x0, m["eye"] + 1 - y0), (60, 40, 60))
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch == ".":
                continue
            im.putpixel((left + i - x0, top + j - y0), tones.get(ch, (200, 200, 205) if ch.islower() else (140, 140, 150)))
    return im.resize((im.width * zoom, im.height * zoom), Image.NEAREST)


#: The named cast's hairstyles as ChatGPT painted them: which painted part each is read from (the
#: copy fitted to its own character's head), how much of its edge is outline, and how much it's
#: brought in about the head (the women's were painted far bigger against the head than the men's).
CAST_HAIR = {
    "valencia": dict(source="hair-cast-valencia-f", erode=4, scale=0.74),
    "sera": dict(source="hair-cast-sera-f", erode=4, scale=0.74),
    "mira": dict(source="hair-cast-mira-f", erode=4, scale=0.74),
    "corra": dict(source="hair-cast-corra-f", erode=4, scale=0.72, grey="w"),
    "leon": dict(source="hair-cast-leon", erode=3, scale=0.94),
    "kael": dict(source="hair-cast-kael", erode=3, scale=0.94),
    "brannock": dict(source="hair-cast-brannock", erode=3, scale=0.94),
}

GRIDS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cast_grids.py")


def write_cast():
    """Writes cast_grids.py: the cast's hairstyles as first-draft grids, which parts/cast_heads.py fits to the kit head."""
    out = ['"""', "The named cast's hairstyles on the kit's grid, as converted from ChatGPT's painted sprites.", "",
           "Written by `python -m tools.pixel.kit.convert cast`; don't edit by hand (parts/cast_heads.py is where", "a style is fitted to the kit head and finished).", '"""', "", "HAIR = {"]
    for name, spec in CAST_HAIR.items():
        left, top, rows = head_grid(spec["source"], erode=spec["erode"], scale=spec["scale"], grey=spec.get("grey"))
        out.append('    "%s": (%d, %d, [' % (name, left, top))
        out.extend('        "%s",' % row for row in rows)
        out.append("    ]),")
    out.append("}")
    with open(GRIDS, "w", encoding="utf-8", newline=chr(10)) as f:
        f.write(chr(10).join(out) + chr(10))
    print(GRIDS)


def main(argv):
    if argv[:1] == ["cast"]:
        write_cast()
        return
    options = dict(a[2:].split("=", 1) for a in argv if a.startswith("--") and "=" in a)
    names = [a for a in argv if not a.startswith("--")]
    if len(names) < 2 or names[0] != "hair":
        print(__doc__)
        return
    for pid in names[1:]:
        grid = head_grid(pid, erode=int(options.get("erode", 3)), scale=float(options.get("scale", 1.0)), grey=options.get("grey"))
        print("%s  left=%d top=%d" % (pid, grid[0], grid[1]))
        for row in grid[2]:
            print('    "%s",' % row)
        if "png" in options:
            picture(grid).save(options["png"].replace(".png", "-%s.png" % pid))


if __name__ == "__main__":
    main(sys.argv[1:])
