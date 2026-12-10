"""
Cuts ChatGPT's weapon and shield pictures for the hero's gear. Run from cut_character.py, which finds
the pictures (tools/source/pixel/sprites-v2/weapons/weapons-<n>.png) and writes people.json.

Each picture is 2 x 2 cells on magenta, in gear_table.WEAPON_PICTURES order. Each weapon is painted
flat, pointing right, with a cyan dot where the hand holds it. For each one this:

1. keys out the magenta, finds the cyan dot and paints it out;
2. scales it to its length in gear_table.WEAPONS (art pixels next to a 98-art-pixel hero);
3. turns it 16 times (22.5 degree steps, clockwise on screen). Each turn is read straight from the
   painting, finer than a texel, and then shrunk, so it keeps every colour and a soft edge. The grip
   point is turned with it.

A shield is cut once, scaled to its height in gear_table.SHIELDS and centred on its strap (the dot).

The size of a weapon's cells and its grip points come from a hard-edged shrink (a texel counts when
it's half covered), so they're where they were before the pictures went full colour.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import math

import numpy as np
from scipy import ndimage as ndi

import cut_character as cc
import gear_table as gt
from cut_creature import key_out

sk = cc.sk

#: The most samples across a texel a turn reads the painting at.
FINEST = 6


class Cut:
    """A weapon or shield off its cell: the painting (premultiplied, the backdrop's pink off its rim),
    its box in it, its size in texels, where the hand holds it, and where its texels are in the painting."""

    def __init__(self, paint, source, small, pad, trim, grip):
        self.paint, self.source, self.small, self.pad, self.trim, self.grip = paint, source, small, pad, trim, grip
        self.size = (trim[2] - trim[0], trim[3] - trim[1])

    def in_painting(self, x, y):
        """Where a point of the trimmed weapon (texels) is in the painting (pixels)."""
        x0, y0, x1, y1 = self.source
        return (x0 + (x + self.trim[0] - self.pad) * (x1 - x0) / self.small[0],
                y0 + (y + self.trim[1] - self.pad) * (y1 - y0) / self.small[1])

    def shrunk(self):
        """The whole weapon shrunk on its padded canvas, premultiplied."""
        x0, y0, x1, y1 = self.source
        sw, sh = self.small
        canvas = np.zeros((sh + 2 * self.pad + sh % 2, sw + 2 * self.pad + sw % 2, 4))
        sk.over(canvas, sk.resize(self.paint[y0:y1, x0:x1], sw, sh), self.pad, self.pad)
        return canvas


def cut_one(name, cell, where):
    """One weapon or shield from its cell, as a Cut."""
    solid = cell[..., 3] > 0
    if name == "bow" and solid.any():
        # ChatGPT paints the bow standing up. Laid down a quarter turn the other way to the clock, it points
        # right like the rest, and held hanging down its string is toward the body, as on the bow sheet.
        x0, y0, x1, y1 = cc.box(solid)
        if y1 - y0 > x1 - x0:
            cell = np.ascontiguousarray(np.rot90(cell))
            solid = cell[..., 3] > 0
    labels, n = ndi.label(solid, structure=np.ones((3, 3), bool))
    if n:
        sizes = ndi.sum(np.ones(solid.shape), labels, np.arange(1, n + 1))
        solid = np.isin(labels, np.nonzero(sizes >= 40)[0] + 1)
    if not solid.any():
        raise cc.Problem("%s: nothing's painted in the %s cell." % (where, name))
    # Find the cyan grip dot, then paint it out from the weapon round it.
    dot = cc.marker(cell[..., :3], gt.ROD) & solid
    if dot.sum() < cc.MARKER_SPECK:
        raise cc.Problem("%s: the %s has no cyan grip dot." % (where, name))
    dys, dxs = np.nonzero(dot)
    gx, gy = dxs.mean() + 0.5, dys.mean() + 0.5
    cell = cell.copy()
    cell[~solid] = 0
    out = ndi.binary_dilation(dot, iterations=cc.MARKER_EDGE) & solid
    cc.paint_out([cell], out, solid & ~out)
    x0, y0, x1, y1 = cc.box(solid)
    if name.startswith("shield-"):
        scale = gt.SHIELDS[name[len("shield-"):]] * cc.WORK * cc.DENSITY / (y1 - y0)
    else:
        scale = gt.WEAPONS[name] * cc.WORK * cc.DENSITY / max(x1 - x0, y1 - y0)
    sw, sh = max(2, int(round((x1 - x0) * scale))), max(2, int(round((y1 - y0) * scale)))
    # Its size and grip are measured on a hard-edged shrink: a texel counts when it's half covered.
    small = sk.resize(sk.premultiply(cell[y0:y1, x0:x1]), sw, sh)
    pad = cc.WORK
    canvas = np.zeros((sh + 2 * pad + sh % 2, sw + 2 * pad + sw % 2, 4))
    sk.over(canvas, small, pad, pad)
    hard = sk.unpremultiply(canvas)[..., 3] >= cc.SOLID
    grip = ((gx - x0) * scale + pad) / cc.WORK, ((gy - y0) * scale + pad) / cc.WORK
    # Trim to what's painted.
    if not hard.any():
        raise cc.Problem("%s: the %s came out empty." % (where, name))
    trim = cc.box(hard)
    return Cut(cc.off_backdrop(cell), (x0, y0, x1, y1), (sw, sh), pad, trim, (grip[0] - trim[0], grip[1] - trim[1]))


def turned(cut, size, pivot, deg):
    """The weapon turned deg (clockwise on screen) about pivot (a texel corner of it), with pivot in the
    middle of a size x size cell: premultiplied. Each point of the cell is turned back and found in the
    painting, which is read there a few times finer than a texel and then shrunk."""
    x0, y0, x1, y1 = cut.source
    fine = int(min(FINEST, max(2, math.ceil(max((x1 - x0) / cut.small[0], (y1 - y0) / cut.small[1])))))
    a = math.radians(deg)
    v, u = np.mgrid[0:size * fine, 0:size * fine]
    dx = (u + 0.5) / fine - size / 2
    dy = (v + 0.5) / fine - size / 2
    px, py = cut.in_painting(dx * math.cos(a) + dy * math.sin(a) + pivot[0], -dx * math.sin(a) + dy * math.cos(a) + pivot[1])
    read = np.stack([ndi.map_coordinates(cut.paint[..., c], [py - 0.5, px - 0.5], order=1, mode="constant", cval=0.0)
                     for c in range(4)], axis=-1)
    return sk.resize(read, size, size)


def rotations(cut):
    """The 16 turns in one row of square cells, and the grip point in each."""
    w, h = cut.size
    pivot = (w // 2, h // 2)
    reach = math.hypot(max(pivot[0], w - pivot[0]), max(pivot[1], h - pivot[1]))
    size = 2 * int(math.ceil(reach)) + 2
    strip = np.zeros((size, size * gt.ANGLES, 4), np.uint8)
    grips = []
    for i in range(gt.ANGLES):
        deg = i * 360.0 / gt.ANGLES
        strip[:, i * size:(i + 1) * size] = sk.unpremultiply(turned(cut, size, pivot, deg))
        a = math.radians(deg)
        dx, dy = cut.grip[0] - pivot[0], cut.grip[1] - pivot[1]
        grips.append([int(math.floor(size / 2 + dx * math.cos(a) - dy * math.sin(a))),
                      int(math.floor(size / 2 + dx * math.sin(a) + dy * math.cos(a)))])
    return strip, {"cell": [size, size], "angles": gt.ANGLES, "grips": grips}


def centred(cut):
    """A shield on a canvas with its strap point in the middle."""
    w, h = cut.size
    gx, gy = int(math.floor(cut.grip[0])), int(math.floor(cut.grip[1]))
    half_w = max(gx, w - 1 - gx) + 1
    half_h = max(gy, h - 1 - gy) + 1
    out = np.zeros((2 * half_h, 2 * half_w, 4), np.float64)
    # The whole shrunk shield goes on, so its soft edge stays wherever the canvas has room for it.
    sk.over(out, cut.shrunk(), half_w - gx - cut.trim[0], half_h - gy - cut.trim[1])
    return sk.unpremultiply(out), {"cell": [2 * half_w, 2 * half_h], "grip": [half_w, half_h]}


def cut_picture(path, number):
    """Every weapon and shield in weapons-<number>.png: ([(kind, shape, rgba, info)], [problems])."""
    picture = sk.read_png(path)
    keyed = key_out(picture, True)
    h, w = keyed.shape[:2]
    results, problems = [], []
    for i, name in enumerate(gt.WEAPON_PICTURES[number - 1]):
        if name is None:
            continue
        x0, y0 = (i % 2) * w // 2, (i // 2) * h // 2
        try:
            cut = cut_one(name, keyed[y0:y0 + h // 2, x0:x0 + w // 2], sk.shown(path))
        except cc.Problem as e:
            problems.append(str(e))
            continue
        if name.startswith("shield-"):
            rgba, info = centred(cut)
            results.append(("shield", name[len("shield-"):], rgba, info))
        else:
            rgba, info = rotations(cut)
            results.append(("weapon", name, rgba, info))
    return results, problems
