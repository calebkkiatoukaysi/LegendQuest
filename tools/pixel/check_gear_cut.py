"""
Checks the gear cutters (cut_character.py's looks and helmets, cut_weapon.py) on made-up pictures with
rods, badges, grip dots and helmets at known places, cut into a scratch folder. Nothing in the repo is
written.

    python tools/pixel/check_gear_cut.py            # cuts into <temp>/gear-cut-test
    python tools/pixel/check_gear_cut.py --out <folder>

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import argparse
import json
import math
import os
import shutil
import sys
import tempfile

import numpy as np
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import check_looks  # noqa: E402
import cut_character as cc  # noqa: E402
import gear_table as gt  # noqa: E402

KEY = (255, 0, 255)
CELL_W, CELL_H = 384, 512
#: The made-up figure: feet 40 px above the cell's bottom, 400 px tall, its middle at the cell's.
FEET_SRC = CELL_H - 40
TALL_SRC = 400
ROD_LONG, ROD_HALF = 130, 5
LEATHER = (120, 80, 50)
#: The warmer peach ChatGPT paints the male looks' skin in, light to shade: 35 to 40 off the fixed tones.
WARM = [(248, 160, 104), (228, 130, 90), (205, 112, 82)]
#: Tan fur and a tan leather bracer near the skin's lightness, and the outline round them.
FUR, BRACER, OUTLINE = (214, 168, 118), (196, 138, 92), (70, 40, 46)
CLOTH = (70, 90, 130)

failures = []


def check(ok, what):
    print(("  ok    " if ok else "  FAIL  ") + what)
    if not ok:
        failures.append(what)


# --------------------------------------------------------------------------- #
# Drawing
# --------------------------------------------------------------------------- #

def blank(w=1536, h=1024):
    img = np.zeros((h, w, 4), np.float64)
    img[..., :3] = KEY
    img[..., 3] = 255
    return img


def paint(img, cover, rgb):
    """Lays a colour over the picture by coverage (0 to 1), so edges blend like a painted picture's."""
    c = np.clip(cover, 0, 1)[..., None]
    img[..., :3] = img[..., :3] * (1 - c) + np.array(rgb, np.float64) * c


def grid(img):
    h, w = img.shape[:2]
    ys, xs = np.mgrid[0:h, 0:w]
    return xs + 0.5, ys + 0.5


def rect(img, x0, y0, x1, y1, rgb):
    xs, ys = grid(img)
    cover = np.clip(np.minimum(xs - x0 + 0.5, x1 - xs + 0.5), 0, 1) * np.clip(np.minimum(ys - y0 + 0.5, y1 - ys + 0.5), 0, 1)
    paint(img, cover, rgb)


def disk(img, cx, cy, r, rgb):
    xs, ys = grid(img)
    paint(img, r + 0.5 - np.hypot(xs - cx, ys - cy), rgb)


def rod(img, ax, ay, deg, rgb, long=ROD_LONG, half=ROD_HALF):
    """A straight rod from (ax, ay) pointing deg (0 right, clockwise on screen), square ends."""
    xs, ys = grid(img)
    ux, uy = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    t = (xs - ax) * ux + (ys - ay) * uy
    s = -(xs - ax) * uy + (ys - ay) * ux
    cover = np.clip(half + 0.5 - np.abs(s), 0, 1) * np.clip(t + 0.5, 0, 1) * np.clip(long - t + 0.5, 0, 1)
    paint(img, cover, rgb)


def hand_of(f, cols=4):
    """Where the rod starts in cell f: the right edge of the chest."""
    cx = (f % cols + 0.5) * CELL_W
    top = (f // cols) * CELL_H + FEET_SRC - TALL_SRC
    return cx + 60, top + 180


def person(img, f, cols=4, clothes=LEATHER):
    """A bald figure in cell f: skin head with blue eyes, a body, two legs."""
    cx = (f % cols + 0.5) * CELL_W
    feet = (f // cols) * CELL_H + FEET_SRC
    top = feet - TALL_SRC
    disk(img, cx, top + 40, 40, cc.SKIN[0])
    rect(img, cx - 40, top + 45, cx + 40, top + 80, cc.SKIN[1])
    rect(img, cx + 12, top + 30, cx + 20, top + 38, cc.IRIS)
    rect(img, cx - 60, top + 80, cx + 60, feet - 150, clothes)
    rect(img, cx - 50, feet - 150, cx - 10, feet, CLOTH)
    rect(img, cx + 10, feet - 150, cx + 50, feet, CLOTH)


def look_sheet(angles, rod_rgb=gt.ROD, badges=False, short=False):
    """A 4 x 2 look sheet; angles[f] is cell f's rod angle, or None for no rod. Short: a bow's grip
    stretch instead of a long rod."""
    img = blank()
    for f, deg in enumerate(angles):
        person(img, f)
        if badges:
            cx = (f % 4 + 0.5) * CELL_W
            top = (f // 4) * CELL_H + FEET_SRC - TALL_SRC
            disk(img, cx - 25, top + 200, 9, gt.BADGE)
        if deg is not None:
            ax, ay = hand_of(f)
            if short:
                rod(img, ax, ay, deg, rod_rgb, long=26, half=3)
            else:
                rod(img, ax, ay, deg, rod_rgb)
    return img


def save(img, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    cc.sk.write_png(path, np.rint(np.clip(img, 0, 255)).astype(np.uint8))


def weapon_picture(cells):
    """1024 x 1024, 2 x 2 cells of 512; each a list of (kind, args) shapes, the grip dot last."""
    img = blank(1024, 1024)
    for i, shapes in enumerate(cells):
        ox, oy = (i % 2) * 512, (i // 2) * 512
        for kind, a in shapes or ():
            if kind == "rect":
                rect(img, ox + a[0], oy + a[1], ox + a[2], oy + a[3], a[4])
            else:
                disk(img, ox + a[0], oy + a[1], a[2], a[3])
    return img


STEEL, DARK = (185, 190, 200), (60, 62, 70)


def bar(x0, x1, half, dot_x):
    """A bar across the cell's middle with a dark edge, and its cyan grip dot."""
    return [("rect", (x0, 256 - half, x1, 256 + half, DARK)), ("rect", (x0 + 3, 256 - half + 3, x1 - 3, 256 + half - 3, STEEL)),
            ("disk", (dot_x, 256, 10, gt.ROD))]


# --------------------------------------------------------------------------- #
# Reading back
# --------------------------------------------------------------------------- #

def near(rgb, colour, within):
    return np.sqrt(((rgb.astype(np.float64) - np.array(colour, np.float64)) ** 2).sum(axis=-1)) < within


def opaque_box(cell):
    """The box of the texels at least half covered."""
    ys, xs = np.nonzero(cell[..., 3] >= cc.SOLID)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def marked(marks, channel=0):
    """Where a marks picture says skin (channel 0) or iris (2), at least half."""
    return marks[..., channel] >= check_looks.MARKED


def main():
    ap = argparse.ArgumentParser(description="Check the gear cutters on made-up pictures.")
    ap.add_argument("--out", default=os.path.join(tempfile.gettempdir(), "gear-cut-test"))
    args = ap.parse_args()
    scratch = os.path.abspath(args.out)
    if os.path.isdir(scratch):
        shutil.rmtree(scratch)
    src = os.path.join(scratch, "sprites-v2")
    out = os.path.join(scratch, "people")

    # A look: moves with a 30 degree rod in cell 3 and none on talk; the fight set with rods a little
    # off pure cyan and badges; the bow set.
    moves_angles = [0, 15, 30, 45, 60, 20, 10, None]
    save(look_sheet(moves_angles), os.path.join(src, "looks", "look-leather-male.moves.png"))
    save(look_sheet([330, 300, 20, 345, 270, 10, None, 290], rod_rgb=(4, 251, 251), badges=True),
         os.path.join(src, "looks", "look-leather-male.fight.png"))
    # The bow set: the bow's painted in, and only its grip is a short cyan stretch.
    save(look_sheet([270, 280, 265, 300, 270, 260, None, 250], short=True), os.path.join(src, "looks", "look-leather-male.fight-bow.png"))

    # An NPC's walking sheet.
    save(look_sheet([None] * 8), os.path.join(src, "npcs", "walker.moves.png"))

    # Weapons: picture 1 (dagger, shortsword, longsword, rapier) and 4 (crossbow, two shields).
    longsword = [("rect", (60, 196, 110, 316, DARK))] + bar(40, 480, 14, 0)[:2] + [("disk", (75, 256, 10, gt.ROD))]
    save(weapon_picture([bar(60, 450, 22, 82), bar(50, 460, 18, 70), longsword, bar(30, 480, 8, 45)]),
         os.path.join(src, "weapons", "weapons-1.png"))
    # Picture 3 (mace, staff, spear, bow), the bow painted standing up as ChatGPT does: a tall bar, the
    # dot in its middle.
    save(weapon_picture([bar(60, 450, 20, 90), bar(30, 480, 10, 255), bar(30, 480, 10, 200), [("rect", (236, 40, 276, 470, DARK)), ("rect", (240, 44, 272, 466, (150, 100, 60))),
                                            ("disk", (256, 255, 10, gt.ROD))]]),
         os.path.join(src, "weapons", "weapons-3.png"))
    save(weapon_picture([bar(40, 470, 20, 140),
                         [("disk", (256, 256, 200, DARK)), ("disk", (256, 256, 192, (150, 100, 60))), ("disk", (290, 250, 10, gt.ROD))],
                         [("rect", (120, 60, 390, 460, DARK)), ("rect", (126, 66, 384, 454, (160, 40, 40))), ("disk", (255, 230, 10, gt.ROD))],
                         None]),
         os.path.join(src, "weapons", "weapons-4.png"))

    # A grey steel helmet on the female head template: the top of each head box and a rim round it, in
    # greys as close to the template's body grey as the hair mask counts as body.
    templates = os.path.join(cc.SOURCES, "hero-hair", "templates")
    meta = json.load(open(os.path.join(templates, "hero-head-female.json"), encoding="utf-8"))
    helm_greys = (cc.T_BODY, (120, 124, 142))
    helm_pictures = {}
    first = 0
    for sheet in ("moves", "fight"):
        tpl = cc.sk.read_png(os.path.join(templates, "hero-head-female.%s.png" % sheet)).astype(np.float64)
        figure = ~near(tpl[..., :3], KEY, 4)
        helm = np.zeros(figure.shape, bool)
        for f, (bx0, by0, per, left, top) in enumerate(meta["placements"][sheet]):
            x, y, w, h = meta["heads"][first + f]
            sx, sy = bx0 + (x * cc.WORK - left) * per, by0 + (y * cc.WORK - top) * per
            sw, sh = w * cc.WORK * per, h * cc.WORK * per
            # The head's top 45% where the figure is, and 6 px proud of it.
            cap = np.zeros(figure.shape, bool)
            cap[int(sy):int(sy + sh * 0.45), int(sx):int(sx + sw)] = True
            cap &= figure
            helm |= ndi.binary_dilation(cap, iterations=6) & (np.arange(figure.shape[0])[:, None] < sy + sh * 0.45)
        first += len(meta["placements"][sheet])
        tpl[helm, :3] = helm_greys[0]
        tpl[helm & (np.arange(tpl.shape[0])[:, None] % 6 < 2), :3] = helm_greys[1]
        save(tpl, os.path.join(src, "helmets", "helm-full-female.%s.png" % sheet))
        helm_pictures[sheet] = (tpl, helm)

    # Cut it all.
    print("cutting into " + scratch)
    try:
        cc.main(["--sources", src, "--out", out, "--no-portraits"])
    except SystemExit as e:
        check(False, "the cut finished without a failure (%s)" % e)
    manifest_path = os.path.join(out, cc.MANIFEST)
    manifest = json.load(open(manifest_path, encoding="utf-8")) if os.path.isfile(manifest_path) else {}

    print("looks")
    look = manifest.get("looks", {}).get("leather-male")
    check(look is not None, "people.json has looks/leather-male")
    if look:
        check(look["frames"] == 24 and len(look["heads"]) == 24 and len(look["grips"]) == 24 and len(look["offhand"]) == 24,
              "the look has 24 frames, heads, grips and off-hand points")
        check(look["sheets"] == ["moves", "fight", "fight-bow"], "sheets lists only the cut sets: %s" % look["sheets"])
        # The rod at 30 degrees in cell 3, against where the figure was painted.
        per = TALL_SRC / (cc.STANDARD * cc.WORK)
        ax, ay = hand_of(2)
        ex = cc.FEET[0] + (ax - 2.5 * CELL_W) / per / cc.WORK
        ey = cc.FEET[1] - (FEET_SRC - ay) / per / cc.WORK
        g = look["grips"][2]
        check(g is not None and abs(g[0] + 0.5 - ex) <= 1 and abs(g[1] + 0.5 - ey) <= 1,
              "rod at 30 degrees in cell 3: grip %s, expected about (%.1f, %.1f)" % (g, ex, ey))
        check(g is not None and abs((g[2] - 30 + 180) % 360 - 180) <= 5, "its angle is within 5 degrees of 30: %s" % (g and g[2]))
        check(look["grips"][7] is None, "the talk cell with no rod is null")
        check(all(look["grips"][8 + i] is not None for i in range(8) if i != 6),
              "rods 4 RGB units off pure cyan are found in every holding frame")
        check(all(look["grips"][16 + i] is not None for i in range(8) if i != 6),
              "the bow's short grip stretch is found in every holding frame of the bow set")
        bow = [look["grips"][16 + i][2] for i in (0, 1, 2, 4)]
        check(all(abs((d - 270 + 180) % 360 - 180) <= 20 for d in bow), "the bow grips point up the bow: %s" % bow)
        front = [look["offhand"][8 + i][2] if look["offhand"][8 + i] else None for i in range(8)]
        check(front == [1 if i in gt.OFFHAND_FRONT["fight"] else 0 for i in range(8)],
              "badges found on the fight set, in front on its front frames: %s" % front)
        strip = cc.sk.read_png(os.path.join(out, "look-leather-male.png"))
        check(strip.shape[:2] == (cc.FRAME[1], cc.FRAME[0] * 24), "the strip is 24 frames")
        solid = strip[..., 3] > 0
        left = (near(strip[..., :3], gt.ROD, gt.MARKER_TOLERANCE) | near(strip[..., :3], gt.BADGE, gt.MARKER_TOLERANCE)) & solid
        check(not left.any(), "no cyan or green left in the strip (%d pixels)" % left.sum())

    # Three strike-type frames with no rod.
    bad = os.path.join(scratch, "bad")
    save(look_sheet(moves_angles), os.path.join(bad, "look-chain-male.moves.png"))
    save(look_sheet([0, None, None, None, 0, 10, None, 300]), os.path.join(bad, "look-chain-male.fight.png"))
    try:
        cc.cut_look("look-chain-male", {"moves": os.path.join(bad, "look-chain-male.moves.png"),
                                        "fight": os.path.join(bad, "look-chain-male.fight.png")})
        check(False, "three strike frames with no rod stop the cut")
    except cc.Problem as e:
        check("fight" in str(e), "three strike frames with no rod stop the cut, naming the sheet: %s" % e)

    # A look with only its walking sheet: the fight and bow frames are left empty.
    strip, _, info = cc.cut_look("look-chain-male", {"moves": os.path.join(bad, "look-chain-male.moves.png")})
    check(info["sheets"] == ["moves"] and info["frames"] == 24, "a walking-only look is 24 frames: %s" % info["sheets"])
    check(not strip[:, 8 * cc.FRAME[0]:, 3].any() and all(g is None for g in info["grips"][8:]),
          "its missing fight and bow sets are empty with no grips")

    # The rod through the fist, as ChatGPT paints it: a stub out the back, the blade out the front, the
    # fist hiding the middle. A badge painted all yellow-green.
    angles = [30, 60, 300, 0, 45, 20, 10, 330]
    img = blank()
    for f, deg in enumerate(angles):
        person(img, f)
        hx, hy = hand_of(f)
        ux, uy = math.cos(math.radians(deg)), math.sin(math.radians(deg))
        rod(img, hx - 35 * ux, hy - 35 * uy, deg, gt.ROD, long=170)
        disk(img, hx, hy, 17, cc.SKIN[1])
        cx, top = (f % 4 + 0.5) * CELL_W, (f // 4) * CELL_H + FEET_SRC - TALL_SRC
        # On the talk frame the badge is on the gesturing arm, as ChatGPT sometimes paints it.
        disk(img, cx - 25 if f != 7 else cx + 70, top + 200, 10, (96, 240, 0))
    save(img, os.path.join(bad, "look-plate-male.moves.png"))
    # Its fight sheet: a fist raised against the head in every frame, as on a wind-up or a block.
    fight = look_sheet([330, 300, 20, 345, 270, 10, None, 290])
    for f in range(8):
        cx, top = (f % 4 + 0.5) * CELL_W, (f // 4) * CELL_H + FEET_SRC - TALL_SRC
        disk(fight, cx + 40, top + 10, 20, cc.SKIN[0])
        rect(fight, cx + 30, top + 10, cx + 50, top + 140, cc.SKIN[1])
    save(fight, os.path.join(bad, "look-plate-male.fight.png"))
    strip, _, info = cc.cut_look("look-plate-male", {"moves": os.path.join(bad, "look-plate-male.moves.png"),
                                                     "fight": os.path.join(bad, "look-plate-male.fight.png")})
    per = TALL_SRC / (cc.STANDARD * cc.WORK)
    off = []
    for f, deg in enumerate(angles):
        hx, hy = hand_of(f)
        ex = cc.FEET[0] + (hx - (f % 4 + 0.5) * CELL_W) / per / cc.WORK
        ey = cc.FEET[1] - ((f // 4) * CELL_H + FEET_SRC - hy) / per / cc.WORK
        g = info["grips"][f]
        if g is None or abs(g[0] + 0.5 - ex) > 1.5 or abs(g[1] + 0.5 - ey) > 1.5 or abs((g[2] - deg + 180) % 360 - 180) > 6:
            off.append((f, g, (round(ex, 1), round(ey, 1), deg)))
    check(not off, "a rod through the fist grips at the fist, pointing out the long side: %s" % off)
    check(all(o is not None for o in info["offhand"][:7]), "a yellow-green badge is found: %s" % info["offhand"][:7])
    check(info["offhand"][7] == info["offhand"][0], "a talk-frame badge on the other arm stays where it is standing: %s"
          % info["offhand"][7])
    solid = strip[..., 3] > 0
    r, g, b = (strip[..., i].astype(int) for i in range(3))
    check(not ((g > 150) & (g > r + 70) & (g > b + 80) & solid).any(), "no yellow-green left of the badge")
    head_x = cc.FEET[0]
    head_y = cc.FEET[1] - (FEET_SRC - (FEET_SRC - TALL_SRC + 40)) / per / cc.WORK
    # The fight sheet's drawn at the walking sheet's size, so its heads are where the walking ones are.
    wrong = [(f, h) for f, h in enumerate(info["heads"][:16])
             if f != 14 and abs(h[0] + h[2] / 2 - head_x) > 3 * cc.DENSITY or abs(h[1] + h[3] / 2 - head_y) > 4 * cc.DENSITY]
    check(not wrong, "a fist raised against the head doesn't move the head box (head about %d, %.0f): %s"
          % (head_x, head_y, wrong))

    # A hero as ChatGPT paints the male looks: the face in a warmer peach than the fixed tones, small blue
    # eyes, hands in the exact tones lower down, and a blue gem on the leather chest.
    img = blank()
    for f in range(8):
        cx, top = (f % 4 + 0.5) * CELL_W, (f // 4) * CELL_H + FEET_SRC - TALL_SRC
        feet = (f // 4) * CELL_H + FEET_SRC
        disk(img, cx, top + 40, 40, WARM[0])
        # The jaw in shadow, as ChatGPT shades its faces.
        rect(img, cx - 20, top + 36, cx + 30, top + 45, WARM[1])
        rect(img, cx - 40, top + 45, cx + 40, top + 80, WARM[1])
        rect(img, cx - 40, top + 62, cx + 40, top + 80, WARM[2])
        rect(img, cx + 14, top + 32, cx + 19, top + 37, (60, 110, 205))
        rect(img, cx - 60, top + 80, cx + 60, feet - 150, LEATHER)
        rect(img, cx - 6, top + 115, cx + 6, top + 127, (40, 90, 220))
        rect(img, cx - 50, feet - 150, cx - 10, feet, CLOTH)
        rect(img, cx + 10, feet - 150, cx + 50, feet, CLOTH)
        # A tan fur collar under the chin, outlined about an art pixel thick, as ChatGPT draws them.
        rect(img, cx - 48, top + 76, cx + 48, top + 100, OUTLINE)
        rect(img, cx - 43, top + 81, cx + 43, top + 95, FUR)
        # The off arm bare from elbow to hand, thin and long as ChatGPT paints it (too long to pass for a hand
        # on its own shape); the weapon arm in a tan bracer, outlined.
        rect(img, cx - 74, top + 110, cx - 66, top + 170, WARM[1])
        rect(img, cx + 55, top + 115, cx + 85, top + 165, OUTLINE)
        rect(img, cx + 60, top + 120, cx + 80, top + 160, BRACER)
        disk(img, cx - 70, top + 175, 9, WARM[1])
        disk(img, cx + 70, top + 175, 15, WARM[1])
        if f != 7:
            rod(img, cx + 70, top + 175, 60, gt.ROD)
        disk(img, cx - 70, top + 135, 6, gt.BADGE)
    save(img, os.path.join(bad, "look-robe-male.moves.png"))
    strip, marks, info = cc.cut_look("look-robe-male", {"moves": os.path.join(bad, "look-robe-male.moves.png")})
    iris = marked(marks, 2)
    fw = cc.FRAME[0]
    eyes = [int(iris[:, f * fw:(f + 1) * fw].sum()) for f in range(8)]
    check(all(eyes), "small blue eyes in an off-tone face come through on every walking frame: %s" % eyes)
    picture, keyed, masks = cc.read_sheet(os.path.join(bad, "look-robe-male.moves.png"), 4, 2)
    painted = cc.hero_marks(picture, keyed, masks)
    gem = [int(painted[int(top) + 121, int(cx)]) for cx, top in
           (((f % 4 + 0.5) * CELL_W, (f // 4) * CELL_H + FEET_SRC - TALL_SRC) for f in range(8))]
    check(all(m != len(cc.SKIN) for m in gem), "a blue gem on the leather chest isn't marked as an eye: %s" % gem)

    # The same hero's off-tone skin is marked as skin where it joins the head or hands, and nothing else is.
    exact = marked(marks)

    def texel(f, px, py):
        """A picture point of walking cell f in strip texels."""
        cx_, feet_ = (f % 4 + 0.5) * CELL_W, (f // 4) * CELL_H + FEET_SRC
        return (int(round(f * fw + cc.FEET[0] + (px - cx_) / per / cc.WORK)),
                int(round(cc.FEET[1] - (feet_ - py) / per / cc.WORK)))

    def share(f, px, py, r=2):
        """How much of the texels round a picture point are marked as skin."""
        x, y = texel(f, px, py)
        return float(exact[y - r:y + r + 1, x - r:x + r + 1].mean())

    spots = {"face": (0, 40), "weapon hand": (70, 175), "off hand": (-70, 175), "bare forearm": (-70, 155)}
    missed = [(f, name) for f in range(8) for name, (dx, dy) in spots.items()
              if share(f, (f % 4 + 0.5) * CELL_W + dx, (f // 4) * CELL_H + FEET_SRC - TALL_SRC + dy,
                       1 if name == "bare forearm" else 2) < 0.5]
    check(not missed, "off-tone face, hands and a bare forearm are marked as skin, the talk frame's "
          "empty hand too: missed %s" % missed)
    leaked = [(f, name) for f in range(8) for name, (dx, dy) in
              {"bracer": (70, 140), "fur collar": (0, 88), "leather": (-30, 150)}.items()
              if share(f, (f % 4 + 0.5) * CELL_W + dx, (f // 4) * CELL_H + FEET_SRC - TALL_SRC + dy, 1) > 0]
    check(not leaked, "the tan bracer, fur collar and leather aren't marked as skin: %s" % leaked)
    # Its skin ends up on the fixed tones: the flat lit side of the face is one of them, not the painted peach.
    face = [strip[texel(f, (f % 4 + 0.5) * CELL_W + 10, (f // 4) * CELL_H + FEET_SRC - TALL_SRC + 20)[::-1]][:3] for f in range(8)]
    off = [(f, tuple(int(v) for v in c)) for f, c in enumerate(face)
           if min(np.abs(c.astype(int) - np.array(tone)).max() for tone in cc.SKIN) > 6]
    check(not off, "the warm peach face is moved onto a fixed tone: %s" % off)
    wide = [(f, h[2]) for f, h in enumerate(info["heads"][:8]) if h[2] > 80 / per / cc.WORK + 2]
    check(not wide, "the fur collar doesn't widen the head box: %s" % wide)

    # The look check passes that look, and fails it with its hands put back in the painted peach, or with
    # the talk frame's off hand on the other arm.
    reasons, _ = check_looks.check(strip, marks, info)
    check(not reasons, "the look check passes the marked look: %s" % reasons)
    peach, unmarked = strip.copy(), marks.copy()
    reach = check_looks.HAND_REACH
    for f in range(4):
        for point in (info["grips"][f], info["offhand"][f]):
            if point is not None:
                x, y = f * fw + point[0], point[1]
                hand = (slice(y - reach, y + reach + 1), slice(x - reach, x + reach + 1))
                peach[hand][marked(marks[hand])] = WARM[1] + (255,)
                unmarked[hand] = 0
    reasons, n = check_looks.check(peach, unmarked, info)
    check(any("hand" in r for r in reasons), "the look check fails hands left out of the skin marks: %s" % n["hands"])
    jumped = dict(info, offhand=[list(o) if o else o for o in info["offhand"]])
    talk = cc.MOVES.index("talk")
    jumped["offhand"][talk][0] += 2 * cc.TALK_JUMP
    reasons, _ = check_looks.check(strip, marks, jumped)
    check(any("talk" in r for r in reasons), "the look check fails a talk-frame off hand on the other arm: %s" % reasons)

    # A look already in the exact tones keeps its skin as it is, but its dark leather, which the skin
    # marking takes for the deepest tone, joined to the neck, isn't skin.
    snapped, marks, _ = cc.cut_look("look-chain-male", {"moves": os.path.join(bad, "look-chain-male.moves.png")})
    # The middle of the head, which is the lightest tone, and the neck under it, the next one.
    head = snapped[int(round(cc.FEET[1] - 385 / per / cc.WORK)), cc.FEET[0] - 8:cc.FEET[0] + 8, :3].astype(int)
    neck = snapped[int(round(cc.FEET[1] - 338 / per / cc.WORK)), cc.FEET[0] - 8:cc.FEET[0] + 8, :3].astype(int)
    check(np.abs(head - np.array(cc.SKIN[0])).max() <= 3 and np.abs(neck - np.array(cc.SKIN[1])).max() <= 3,
          "a look already in the exact tones keeps its skin colours as they are")
    x0 = int(round(cc.FEET[0] - 50 / per / cc.WORK))
    body = marks[int(round(cc.FEET[1] - 250 / per / cc.WORK)):int(round(cc.FEET[1] - 170 / per / cc.WORK)), x0:x0 + 10, 0] > 0
    check(not body.any(), "dark leather the skin marking took for the deepest tone isn't marked as skin (%d texels)" % body.sum())

    print("townsfolk")
    walker = manifest.get("sheets", {}).get("walker")
    check(walker is not None and walker["frames"] == 8 and walker["kind"] == "npc",
          "an NPC's moves sheet cuts to 8 frames: %s" % (walker and walker["frames"]))

    print("weapons")
    weapons = manifest.get("weapons", {})
    for shape in ("dagger", "shortsword", "longsword", "rapier", "crossbow"):
        info = weapons.get(shape)
        if not info:
            check(False, "people.json has weapons/" + shape)
            continue
        pic = cc.sk.read_png(os.path.join(out, "weapon-%s.png" % shape))
        cw, ch = info["cell"]
        cells = [pic[:, i * cw:(i + 1) * cw] for i in range(gt.ANGLES)]
        # How much is painted, soft edges counted by how solid they are: a thin blade covers a different
        # number of texels at each angle, but the same area.
        counts = [int(round(c[..., 3].sum() / 255.0)) for c in cells]
        check(info["angles"] == gt.ANGLES and pic.shape[1] == cw * gt.ANGLES and len(info["grips"]) == gt.ANGLES,
              "%s: 16 cells of %dx%d with a grip each" % (shape, cw, ch))
        check(all(abs(n - counts[0]) <= 0.15 * counts[0] for n in counts),
              "%s: every rotation keeps its painted area within 15%% (%d to %d)" % (shape, min(counts), max(counts)))
        if shape == "longsword":
            x0, y0, x1, y1 = opaque_box(cells[0])
            check(abs((x1 - x0) - gt.WEAPONS["longsword"] * cc.DENSITY) <= 1,
                  "longsword is %d texels long, the table says %d art pixels" % (x1 - x0, gt.WEAPONS["longsword"]))
        if shape == "dagger":
            x0, y0, x1, y1 = opaque_box(cells[0])
            g = info["grips"][0]
            check(abs(g[0] + 0.5 - x0) <= cc.DENSITY and abs(g[1] + 0.5 - (y0 + y1) / 2) <= cc.DENSITY,
                  "a bar with its dot at the left: grip at angle 0 is its left end (%s, box %s)" % (g, (x0, y0, x1, y1)))
            x0, y0, x1, y1 = opaque_box(cells[4])
            g = info["grips"][4]
            check(abs(g[0] + 0.5 - (x0 + x1) / 2) <= cc.DENSITY and abs(g[1] + 0.5 - y0) <= cc.DENSITY,
                  "at 90 degrees the grip is the top end (%s, box %s)" % (g, (x0, y0, x1, y1)))
        left = near(pic[..., :3], gt.ROD, gt.MARKER_TOLERANCE) & (pic[..., 3] > 0)
        check(not left.any(), "%s: no cyan left" % shape)
    bow = weapons.get("bow")
    if bow:
        pic = cc.sk.read_png(os.path.join(out, "weapon-bow.png"))
        x0, y0, x1, y1 = opaque_box(pic[:, :bow["cell"][0]])
        check(x1 - x0 > y1 - y0, "a bow painted standing up is laid down to point right (%dx%d at angle 0)" % (x1 - x0, y1 - y0))
    else:
        check(False, "people.json has weapons/bow")
    for shape in ("round", "heater"):
        info = manifest.get("shields", {}).get(shape)
        if not info:
            check(False, "people.json has shields/" + shape)
            continue
        pic = cc.sk.read_png(os.path.join(out, "shield-%s.png" % shape))
        x0, y0, x1, y1 = opaque_box(pic)
        check(list(pic.shape[1::-1]) == info["cell"] and info["grip"] == [info["cell"][0] // 2, info["cell"][1] // 2],
              "%s shield: centred on its strap, grip %s in %s" % (shape, info["grip"], info["cell"]))
        check(abs((y1 - y0) - gt.SHIELDS[shape] * cc.DENSITY) <= 1,
              "%s shield is %d texels tall, the table says %d art pixels" % (shape, y1 - y0, gt.SHIELDS[shape]))

    print("helmets")
    helm = manifest.get("helms", {}).get("full-female")
    check(helm is not None, "people.json has helms/full-female")
    if helm:
        check(helm["frames"] == 16 and helm["heads"] == meta["heads"] and helm["hero"] == meta["hero"] and helm["covers_hair"] is True,
              "16 frames, the template's heads and hero, covers the hair")
        pic = cc.sk.read_png(os.path.join(out, "helm-full-female.png"))
        kept, stray, peach = [], 0, 0
        for f in range(16):
            frame = pic[:, f * cc.FRAME[0]:(f + 1) * cc.FRAME[0]]
            solid = frame[..., 3] >= cc.SOLID
            kept.append(int((solid & (near(frame[..., :3], helm_greys[0], 20) | near(frame[..., :3], helm_greys[1], 20))).sum()))
            x, y, w, h = meta["heads"][f]
            inside = np.zeros(solid.shape, bool)
            inside[max(0, y - 4):y + h + 4, max(0, x - 4):x + w + 4] = True
            stray += int((solid & ~inside).sum())
            peach += int((solid & near(frame[..., :3], cc.T_HEAD, 30)).sum())
        # Lying down (the fight set's down frame) the head lies across a box shaped for a standing head, so
        # the made-up helmet painted on the box's top part is only a sliver of it.
        down = len(meta["placements"]["moves"]) + cc.FIGHT.index("down")
        upright = [k for f, k in enumerate(kept) if f != down]
        check(min(upright) >= 40 and kept[down] >= 20,
              "the steel greys are kept in every frame (fewest %d pixels standing, %d lying down)" % (min(upright), kept[down]))
        check(stray == 0 and peach == 0, "untouched template pixels aren't kept (%d off the head, %d peach)" % (stray, peach))
        tpl, painted = helm_pictures["moves"]
        hair = cc.hair_mask(tpl[..., :3].astype(int), cc.sk.read_png(os.path.join(templates, "hero-head-female.moves.png"))[..., :3].astype(int))
        check((hair & painted).sum() < painted.sum() / 2, "(the hair mask would drop most of them: keeps %d of %d)"
              % ((hair & painted).sum(), painted.sum()))

    print()
    if failures:
        sys.exit("check_gear_cut: %d failed" % len(failures))
    print("check_gear_cut: all passed")


if __name__ == "__main__":
    main()
