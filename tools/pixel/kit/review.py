"""
Looking at the kit without starting the game: puts a figure together at rest from its parts the
way the game does (PixelKit.cs and PixelPoser.cs: the pieces back to front, each part in slot order
within its piece, ramps swapped for the colours picked, a lighter line where one limb crosses
another and one outline round the whole figure) and lays figures out on contact sheets.

    python -m tools.pixel.kit.review                 # the opening cast, to ../kit-shots/review
    python -m tools.pixel.kit.review brannock sera   # only these recipes
    python -m tools.pixel.kit.review --name=mail you-male:armor=armor-chain-mail,helm=helm-iron-helm
                                                     # a recipe with parts swapped, saved as mail.png

The sheets are for the artist's eye while drawing; the game's own proof (--proof dir Sprites) is
the last word, since it shows every pose.
"""

import os
import sys

import numpy as np
from PIL import Image, ImageDraw

from . import palette, rig
from .palette import LIGHT, LINE, OUTLINE, RIM

PAPER, PAPER_DARK = (132, 150, 128), (84, 96, 104)


def limb_of(key):
    if key.startswith("arm_near") or key == "hand_near":
        return 1
    if key.startswith("arm_far") or key == "hand_far":
        return 2
    if key.startswith("leg_near") or key.startswith("foot_near"):
        return 3
    if key.startswith("leg_far") or key == "foot_far":
        return 4
    if key in ("torso", "skirt"):
        return 5
    return {"head": 6, "cape": 7, "weapon": 8, "offhand": 9}.get(key, 10)


def draw_order(fig_draw, shield=False):
    order = [rig.CAPE]
    for bone in fig_draw:
        if bone == "hand_near":
            order.append(rig.WEAPON)
        if bone == "hand_far" and not shield:
            order.append(rig.OFFHAND)
        order.append(bone)
        if bone == "hand_far" and shield:
            order.append(rig.OFFHAND)
    return order


def ramps_for(definition, tints):
    """A part's ramps as RGB, the ones with a role swapped for the colours picked (tints: role -> '#rrggbb')."""
    pal = palette.palette_file()
    out = []
    for m in definition.materials:
        ramp = m["ramp"]
        role = m.get("role")
        key = (tints or {}).get(role) if role else None
        if key:
            key = key.lstrip("#")
            if role in ("skin", "hair", "eyes"):
                ramp = pal[role].get(key) or (palette.skin_ramp("#" + key) if role == "skin" else palette.eye_ramp("#" + key) if role == "eyes" else palette.ramp("#" + key, "hair"))
            else:
                style = m["style"] if m["style"] in pal["dye"] else "cloth"
                ramp = pal["dye"][style].get(key) or palette.ramp("#" + key, style)
        out.append([palette.hex_rgb(c) for c in ramp])
    return out


def assemble(fig, worn, tints=None, side_foot=False, shield=False, only=None):
    """
    A figure at rest as an RGBA picture and where its feet are on it. `worn` is a list of
    (definition, pieces, origin) in any order: the definition says the slot, the pieces are
    Part.finish()'s, and the origin is where they're placed from (the feet, or an anchor).
    """
    pad = 4
    boxes = []
    for definition, pieces, origin in worn:
        for key, (left, top, w, h, data) in pieces.items():
            boxes.append((left + origin[0], top + origin[1], left + origin[0] + w, top + origin[1] + h))
    if not boxes:
        return Image.new("RGBA", (8, 8)), (4, 4)
    x0, y0 = min(b[0] for b in boxes) - pad, min(b[1] for b in boxes) - pad
    x1, y1 = max(b[2] for b in boxes) + pad, max(max(b[3] for b in boxes), 0) + pad
    W, H = x1 - x0, y1 - y0
    rgb = np.zeros((H, W, 3), np.uint8)
    solid = np.zeros((H, W), bool)
    owner = np.zeros((H, W), np.int16)
    limb = np.zeros((H, W), np.int8)
    line = np.zeros((H, W, 3), np.uint8)
    out_dark = np.zeros((H, W, 3), np.uint8)
    out_rim = np.zeros((H, W, 3), np.uint8)
    lit = np.zeros((H, W), bool)

    worn = sorted(worn, key=lambda w: rig.SLOTS.index(w[0].slot))
    order = draw_order(fig.draw, shield)
    n = 0
    for key in order:
        if key == "foot_near" and side_foot:
            key = rig.SIDE_FOOT
        if only and key not in only:
            continue
        n += 1
        for definition, pieces, origin in worn:
            if key not in pieces:
                continue
            ramps = np.array(ramps_for(definition, tints), np.uint8)  # (materials, 8, 3)
            left, top, w, h, data = pieces[key]
            mat, tone, keep = rig.decode(data)
            ys, xs = np.nonzero(mat)
            ty, tx = ys + top + origin[1] - y0, xs + left + origin[0] - x0
            mi, ti = mat[ys, xs] - 1, tone[ys, xs]
            rgb[ty, tx] = ramps[mi, ti]
            line[ty, tx] = ramps[mi, LINE]
            out_dark[ty, tx] = ramps[mi, OUTLINE]
            out_rim[ty, tx] = ramps[mi, RIM]
            lit[ty, tx] = ti >= LIGHT
            solid[ty, tx] = True
            owner[ty, tx] = n
            limb[ty, tx] = limb_of(key)

    def moved(a, dx, dy):
        out = np.zeros_like(a)
        h, w = a.shape[:2]
        out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
        return out

    # The line where one limb crosses another, on the one behind.
    crossed = np.zeros((H, W), bool)
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        crossed |= solid & moved(solid, dx, dy) & (moved(owner, dx, dy) > owner) & (moved(limb, dx, dy) != limb)
    rgb[crossed] = line[crossed]

    # The outline, in the clear pixels beside the figure: the colour of the pixel under it first.
    alpha = np.where(solid, 255, 0).astype(np.uint8)
    done = solid.copy()
    for dx, dy in ((0, -1), (0, 1), (1, 0), (-1, 0)):
        beside = ~done & moved(solid, dx, dy)
        rim = moved(lit, dx, dy)
        colour = np.where(rim[..., None], moved(out_rim, dx, dy), moved(out_dark, dx, dy))
        rgb[beside] = colour[beside]
        alpha[beside] = 255
        done |= beside
    return Image.fromarray(np.dstack([rgb, alpha]), "RGBA"), (-x0, -y0)


def sheet(cells, zoom=6, columns=None, cell=(64, 124), path=None, title=None):
    """A contact sheet: `cells` is a list of (picture, feet, label). The last column is on a darker paper."""
    columns = columns or min(len(cells), 8)
    rows = (len(cells) + columns - 1) // columns
    cw, ch = cell
    label = 12
    out = Image.new("RGB", (columns * cw * zoom, rows * (ch * zoom + label) + (16 if title else 0)), PAPER)
    draw = ImageDraw.Draw(out)
    top = 16 if title else 0
    if title:
        draw.text((6, 2), title, fill=(240, 240, 230))
    for i, (picture, feet, text) in enumerate(cells):
        cx, cy = i % columns, i // columns
        if cx == columns - 1 and columns > 2:
            draw.rectangle([cx * cw * zoom, top + cy * (ch * zoom + label), (cx + 1) * cw * zoom, top + (cy + 1) * (ch * zoom + label)], fill=PAPER_DARK)
        big = picture.resize((picture.width * zoom, picture.height * zoom), Image.NEAREST)
        x = cx * cw * zoom + (cw // 2 - feet[0]) * zoom
        y = top + cy * (ch * zoom + label) + (ch - 4 - feet[1]) * zoom
        out.paste(big, (x, y), big)
        if text:
            draw.text((cx * cw * zoom + 4, top + (cy + 1) * (ch * zoom + label) - label), text, fill=(250, 250, 240))
    if path:
        os.makedirs(os.path.dirname(path), exist_ok=True)
        out.save(path)
    return out


SHOTS = os.path.normpath(os.path.join(palette.ROOT, "..", "kit-shots", "review"))


def main(argv):
    from . import build
    build.review(argv, SHOTS)


if __name__ == "__main__":
    main(sys.argv[1:])
