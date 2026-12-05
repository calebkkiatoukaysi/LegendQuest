"""
Cuts ChatGPT's weapon and shield pictures for the hero's gear. Run from cut_character.py, which finds
the pictures (tools/source/pixel/sprites-v2/weapons/weapons-<n>.png) and writes people.json.

Each picture is 2 x 2 cells on magenta, in gear_table.WEAPON_PICTURES order. Each weapon is painted
flat, pointing right, with a cyan dot where the hand holds it. For each one this:

1. keys out the magenta, finds the cyan dot and paints it out;
2. scales it to its length in gear_table.WEAPONS (art pixels next to a 98-art-pixel hero) and makes it
   pixel art with cut_character's palette pass;
3. turns it 16 times (22.5 degree steps, clockwise on screen) the RotSprite way: blow it up with
   Scale2x three times, turn it by nearest neighbour, then shrink it back taking each pixel's
   commonest colour. The grip point is turned with it.

A shield is cut once, scaled to its height in gear_table.SHIELDS and centred on its strap (the dot).

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import math

import numpy as np
from scipy import ndimage as ndi

import cut_character as cc
import gear_table as gt
from cut_creature import key_out

sk = cc.sk

#: Colours per weapon.
WEAPON_COLOURS = 16
#: How far a weapon is blown up before turning it (three Scale2x passes).
UP = 8


def scale2x(idx):
    """Scale2x on a picture of palette indexes (-1 is clear): twice the size, diagonals kept smooth."""
    p = np.pad(idx, 1, constant_values=-1)
    e = p[1:-1, 1:-1]
    b, h = p[:-2, 1:-1], p[2:, 1:-1]
    d, f = p[1:-1, :-2], p[1:-1, 2:]
    out = np.empty((idx.shape[0] * 2, idx.shape[1] * 2), idx.dtype)
    out[0::2, 0::2] = np.where((d == b) & (b != f) & (d != h), d, e)
    out[0::2, 1::2] = np.where((b == f) & (b != d) & (f != h), f, e)
    out[1::2, 0::2] = np.where((d == h) & (d != b) & (h != f), d, e)
    out[1::2, 1::2] = np.where((h == f) & (d != h) & (b != f), f, e)
    return out


def turn(big, size, pivot, deg):
    """The blown-up picture turned deg (clockwise on screen) about pivot (a texel corner, so square
    turns stay exact), with pivot in the middle of a size x size cell, and shrunk back: a texel is
    painted when most of its block is (a tie paints it), in the block's commonest colour."""
    h, w = big.shape[0] // UP, big.shape[1] // UP
    centre = size / 2
    a = math.radians(deg)
    v, u = np.mgrid[0:size * UP, 0:size * UP]
    dx = (u + 0.5) / UP - centre
    dy = (v + 0.5) / UP - centre
    # Turn back to find where each pixel came from.
    qx = dx * math.cos(a) + dy * math.sin(a) + pivot[0]
    qy = -dx * math.sin(a) + dy * math.cos(a) + pivot[1]
    ix, iy = np.floor(qx * UP).astype(int), np.floor(qy * UP).astype(int)
    inside = (ix >= 0) & (iy >= 0) & (ix < w * UP) & (iy < h * UP)
    turned = np.full(ix.shape, -1, np.int32)
    turned[inside] = big[iy[inside], ix[inside]]
    blocks = turned.reshape(size, UP, size, UP).transpose(0, 2, 1, 3).reshape(size, size, UP * UP)
    colours = int(big.max()) + 1
    counts = np.stack([(blocks == k).sum(axis=-1) for k in range(colours)], axis=-1)
    painted = counts.sum(axis=-1) * 2 >= UP * UP
    return np.where(painted, counts.argmax(axis=-1), -1)


def to_indexes(rgba):
    """A pixel-art picture as palette indexes (-1 clear) and its palette."""
    solid = rgba[..., 3] > 0
    pal, inverse = np.unique(rgba[..., :3][solid].reshape(-1, 3), axis=0, return_inverse=True)
    idx = np.full(solid.shape, -1, np.int32)
    idx[solid] = inverse.ravel()
    return idx, pal


def cut_one(name, cell, where):
    """One weapon or shield from its cell: (pixel art, grip x, y in its texels, continuous)."""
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
    small = sk.resize(sk.premultiply(cell[y0:y1, x0:x1]), sw, sh)
    pad = cc.WORK
    canvas = np.zeros((sh + 2 * pad + sh % 2, sw + 2 * pad + sw % 2, 4))
    sk.over(canvas, small, pad, pad)
    art = cc.pixelate(sk.unpremultiply(canvas), WEAPON_COLOURS)
    grip = ((gx - x0) * scale + pad) / cc.WORK, ((gy - y0) * scale + pad) / cc.WORK
    # Trim to what's painted.
    if not (art[..., 3] > 0).any():
        raise cc.Problem("%s: the %s came out empty." % (where, name))
    ax0, ay0, ax1, ay1 = cc.box(art[..., 3] > 0)
    return art[ay0:ay1, ax0:ax1], (grip[0] - ax0, grip[1] - ay0)


def rotations(art, grip):
    """The 16 turns in one row of square cells, and the grip point in each."""
    idx, pal = to_indexes(art)
    big = idx
    for _ in range(3):
        big = scale2x(big)
    h, w = idx.shape
    pivot = (w // 2, h // 2)
    reach = math.hypot(max(pivot[0], w - pivot[0]), max(pivot[1], h - pivot[1]))
    size = 2 * int(math.ceil(reach)) + 2
    strip = np.zeros((size, size * gt.ANGLES, 4), np.uint8)
    grips = []
    for i in range(gt.ANGLES):
        deg = i * 360.0 / gt.ANGLES
        one = turn(big, size, pivot, deg)
        cell = strip[:, i * size:(i + 1) * size]
        cell[one >= 0, :3] = pal[one[one >= 0]]
        cell[one >= 0, 3] = 255
        a = math.radians(deg)
        dx, dy = grip[0] - pivot[0], grip[1] - pivot[1]
        grips.append([int(math.floor(size / 2 + dx * math.cos(a) - dy * math.sin(a))),
                      int(math.floor(size / 2 + dx * math.sin(a) + dy * math.cos(a)))])
    return strip, {"cell": [size, size], "angles": gt.ANGLES, "grips": grips}


def centred(art, grip):
    """A shield on a canvas with its strap point in the middle."""
    h, w = art.shape[:2]
    gx, gy = int(math.floor(grip[0])), int(math.floor(grip[1]))
    half_w = max(gx, w - 1 - gx) + 1
    half_h = max(gy, h - 1 - gy) + 1
    out = np.zeros((2 * half_h, 2 * half_w, 4), np.uint8)
    out[half_h - gy:half_h - gy + h, half_w - gx:half_w - gx + w] = art
    return out, {"cell": [2 * half_w, 2 * half_h], "grip": [half_w, half_h]}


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
            art, grip = cut_one(name, keyed[y0:y0 + h // 2, x0:x0 + w // 2], sk.shown(path))
        except cc.Problem as e:
            problems.append(str(e))
            continue
        if name.startswith("shield-"):
            rgba, info = centred(art, grip)
            results.append(("shield", name[len("shield-"):], rgba, info))
        else:
            rgba, info = rotations(art, grip)
            results.append(("weapon", name, rgba, info))
    return results, problems
