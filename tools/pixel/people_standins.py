"""
Stand-in pictures in the exact formats of docs/characters-for-ChatGPT.md, for proving the new
character pipeline end to end before ChatGPT's real pictures arrive. TEST ONLY: what it writes is
never committed (people_standins.py --clean takes it all away again, and the Content it was cut into).

    python tools/pixel/people_standins.py            # writes the stand-ins
    python tools/pixel/cut_character.py              # cuts them (and writes the heroes' hair templates)
    python tools/pixel/people_standins.py --hair     # paints stand-in hair on those templates
    python tools/pixel/cut_character.py              # cuts the hair too
    ...build and look (dotnet run -- --proof shots/people People)...
    python tools/pixel/people_standins.py --clean    # the stand-ins, templates and their cut sheets gone

The figures are simple coloured mannequins (a head a fifth of their height, limbs, a sword), posed as
each cell of the brief asks (stand, breathe, the four walk frames, run, talk; ready, wind-up, strike,
special, block, hurt, down, victory; or a townsperson's stand, blink, talk, step), each with a badge
on the chest in its own colour so a capture shows which frame the game picked. A hero is bald, in the
four fixed skin tones with blue eyes. The portrait parts are the front-facing templates painted over:
a face (the template's grey turned to the skin tones, eyes, brows and a mouth for each expression),
a hairstyle in greys, beards, Sylvan ears and four class outfits at the shoulders.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import argparse
import glob
import math
import os
import shutil
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SOURCES = os.path.join(ROOT, "tools", "source", "pixel", "sprites-v2")
TEMPLATES = os.path.join(ROOT, "tools", "source", "pixel", "templates", "front-facing")
OUT = os.path.join(ROOT, "Content", "People", "v2")

MAGENTA = (255, 0, 255)
GREEN = (0, 255, 0)
LINE = (70, 36, 60)
SKIN = [(0xF2, 0xC2, 0x9B), (0xD9, 0x9A, 0x6C), (0xB0, 0x6E, 0x4B), (0x7A, 0x45, 0x35)]
IRIS = (0x3C, 0x78, 0xD2)
#: A badge colour for each of the sixteen frames (and the four standing ones).
BADGES = [(255, 255, 255), (200, 200, 200), (255, 220, 0), (255, 150, 0), (255, 80, 0), (200, 40, 0), (0, 200, 255),
          (0, 255, 120), (40, 90, 255), (150, 60, 255), (255, 0, 160), (255, 255, 120), (0, 120, 60), (230, 20, 20),
          (90, 50, 20), (255, 215, 90)]

# A pose: lean, bob, (near thigh, near shin, far thigh, far shin), (near upper arm, near forearm, far
# upper, far fore), the sword's angle; angles in degrees, 0 straight down, 90 forward (right), 180 up.
P = dict
MOVES = [
    P(legs=(4, 0, -4, 0), arms=(8, 14, -8, -4), sword=150),                       # stand
    P(bob=-2, legs=(4, 0, -4, 0), arms=(12, 20, -12, -8), sword=152),             # breathe
    P(legs=(32, 12, -26, -40), arms=(-25, -10, 25, 40), sword=120),               # walk a
    P(bob=-3, legs=(2, -30, 8, 0), arms=(0, 10, 0, 10), sword=140),               # walk b
    P(legs=(-26, -40, 32, 12), arms=(25, 40, -25, -10), sword=160),               # walk c
    P(bob=-3, legs=(8, 0, 2, -30), arms=(0, 10, 0, 10), sword=140),               # walk d
    P(lean=14, bob=-4, legs=(55, 10, -45, -95), arms=(-50, 30, 60, 110), sword=100),  # run
    P(legs=(6, 0, -4, 0), arms=(50, 130, -8, -4), sword=150, head=-8),            # talk
]
FIGHT = [
    P(bob=4, legs=(30, 0, -30, -8), arms=(60, 120, 40, 90), sword=150),          # ready
    P(lean=-12, bob=4, legs=(25, 0, -30, -8), arms=(-120, -170, 30, 80), sword=230),  # wind-up
    P(lean=16, bob=6, legs=(55, 5, -40, -30), arms=(95, 95, -30, -10), sword=92),  # strike
    P(bob=10, legs=(80, -5, -70, -20), arms=(170, 178, 150, 170), sword=180),     # special
    P(lean=-6, bob=4, legs=(28, 0, -28, -6), arms=(80, 10, 70, 30), sword=175),   # block
    P(lean=-24, legs=(20, 30, -15, -5), arms=(-60, -90, -40, -80), sword=200, head=14),  # hurt
    None,                                                                         # down
    P(legs=(10, 0, -10, 0), arms=(178, 180, -20, -10), sword=180, head=-10),      # victory
]
STAND = [
    P(legs=(4, 0, -4, 0), arms=(8, 14, -8, -4), sword=None),
    P(bob=-2, legs=(4, 0, -4, 0), arms=(12, 20, -12, -8), sword=None, blink=True),
    P(legs=(4, 0, -4, 0), arms=(60, 130, -8, -4), sword=None, head=-6),
    P(legs=(30, 10, -22, -30), arms=(-20, -10, 20, 30), sword=None),
]


def ang(d):
    r = math.radians(d)
    return math.sin(r), math.cos(r)


def mannequin(draw, feet, scale, pose, look, badge, down=False):
    """One figure, its feet at `feet` (picture pixels), `scale` picture pixels to a unit (100 units tall)."""
    lean, bob = pose.get("lean", 0), pose.get("bob", 0)
    tn, sn, tf, sf = pose["legs"]
    an, fn, af, ff = pose["arms"]

    def to_px(p):
        x, y = p
        if down:
            x, y = -y - 50, -x * 0.3 - 9
        return feet[0] + x * scale, feet[1] + y * scale

    hip = (0.0, -50.0 + bob)
    lx, ly = ang(lean)
    shoulder = (hip[0] + 28 * lx, hip[1] - 28 * ly)
    neck = (hip[0] + 31 * lx, hip[1] - 31 * ly)
    hd = pose.get("head", 0)
    hx, hy = ang(lean + hd)
    head = (neck[0] + 10 * hx, neck[1] - 10 * hy)

    def limb(start, a, b, la, lb):
        s1, c1 = ang(a)
        mid = (start[0] + la * s1, start[1] + la * c1)
        s2, c2 = ang(b)
        end = (mid[0] + lb * s2, mid[1] + lb * c2)
        return start, mid, end

    def seg(points, width, colour):
        pts = [to_px(p) for p in points]
        w = int(width * scale)
        draw.line(pts, fill=LINE, width=w + int(2 * scale), joint="curve")
        for p in pts:
            r = (w + 2 * scale) / 2
            draw.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=LINE)
        draw.line(pts, fill=colour, width=w, joint="curve")
        for p in pts:
            r = w / 2
            draw.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=colour)

    far_leg = limb(hip, tf, sf, 25, 24)
    near_leg = limb(hip, tn, sn, 25, 24)
    far_arm = limb(shoulder, af, ff, 17, 16)
    near_arm = limb(shoulder, an, fn, 17, 16)
    seg(far_arm, 6, look["dark"])
    seg(far_leg, 8, look["legs_dark"])
    seg([hip, shoulder], 16, look["body"])
    seg(near_leg, 8, look["legs"])
    # The badge on the chest.
    c = to_px(((hip[0] + shoulder[0]) / 2 + 2, (hip[1] + shoulder[1]) / 2 - 2))
    r = 3.2 * scale
    draw.rectangle([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=badge, outline=LINE, width=int(scale))
    # The head.
    hc = to_px(head)
    r = 10 * scale
    draw.ellipse([hc[0] - r - scale, hc[1] - r - scale, hc[0] + r + scale, hc[1] + r + scale], fill=LINE)
    draw.ellipse([hc[0] - r, hc[1] - r, hc[0] + r, hc[1] + r], fill=look["skin"][0])
    draw.chord([hc[0] - r, hc[1] - r, hc[0] + r, hc[1] + r], 20, 160, fill=look["skin"][1])
    if look.get("hair"):
        draw.chord([hc[0] - r - scale, hc[1] - r - scale, hc[0] + r + scale, hc[1] + r + scale], 180, 360, fill=look["hair"])
    ex, ey = (hc[0] + 5 * scale, hc[1] - 1 * scale) if not down else (hc[0] - 1 * scale, hc[1] - 5 * scale)
    if pose.get("blink") or down:
        draw.rectangle([ex - 1.5 * scale, ey, ex + 1.5 * scale, ey + scale], fill=LINE)
    else:
        draw.rectangle([ex - 1.5 * scale, ey - 2 * scale, ex + 1.5 * scale, ey + 2 * scale], fill=(250, 250, 250))
        draw.rectangle([ex - 0.5 * scale, ey - 1.5 * scale, ex + 1.5 * scale, ey + 1.5 * scale], fill=look["eyes"])
    seg(near_arm, 6, look["arm"])
    hand = to_px(near_arm[2])
    draw.ellipse([hand[0] - 3.5 * scale, hand[1] - 3.5 * scale, hand[0] + 3.5 * scale, hand[1] + 3.5 * scale], fill=look["skin"][1],
                 outline=LINE, width=int(scale))
    if pose.get("sword") is not None:
        s, c = ang(pose["sword"])
        tip = (near_arm[2][0] + 30 * s, near_arm[2][1] + 30 * c)
        seg([near_arm[2], tip], 2.5, (200, 205, 220))


def sheet(cols, rows, poses, look, cell_h, floor, scale, down_cell=None):
    img = Image.new("RGB", (1536, 1024), MAGENTA)
    draw = ImageDraw.Draw(img)
    cw = 1536 // cols
    for k, pose in enumerate(poses):
        cx, cy = (k % cols) * cw + cw // 2, (k // cols) * cell_h + cell_h - floor
        badge = BADGES[k + (8 if poses is FIGHT else 0)] if len(poses) == 8 else BADGES[k * 2]
        if pose is None:
            mannequin(draw, (cx + 10, cy), scale * 0.92, MOVES[0], look, badge, down=True)
        else:
            mannequin(draw, (cx - 6, cy), scale, pose, look, badge)
    return img


LOOKS = {
    "sera": dict(skin=[(250, 222, 206), (226, 190, 172)], hair=(196, 142, 72), eyes=(66, 150, 84), body=(70, 120, 60),
                 dark=(50, 90, 45), arm=(80, 135, 70), legs=(110, 72, 44), legs_dark=(84, 52, 32)),
    "hero-fighter": dict(skin=SKIN, eyes=IRIS, body=(52, 86, 164), dark=(120, 120, 130), arm=(170, 170, 180),
                         legs=(110, 72, 44), legs_dark=(84, 52, 32)),
    "tomas": dict(skin=[(236, 188, 152), (210, 152, 104)], hair=(196, 200, 210), eyes=(110, 66, 36), body=(150, 110, 60),
                  dark=(120, 85, 45), arm=(165, 125, 75), legs=(70, 80, 100), legs_dark=(50, 58, 76)),
}


def write(img, *parts):
    path = os.path.join(SOURCES, *parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", os.path.relpath(path, ROOT))


def figures():
    write(sheet(4, 2, MOVES, LOOKS["sera"], 512, 40, 4.0), "characters", "sera.moves.png")
    write(sheet(4, 2, FIGHT, LOOKS["sera"], 512, 40, 4.0), "characters", "sera.fight.png")
    for base in ("male", "female"):
        look = dict(LOOKS["hero-fighter"])
        if base == "female":
            look.update(body=(150, 40, 70), arm=(190, 180, 170))
        write(sheet(4, 2, MOVES, look, 512, 40, 4.0), "heroes", "hero-fighter-%s.moves.png" % base)
        write(sheet(4, 2, FIGHT, look, 512, 40, 4.0), "heroes", "hero-fighter-%s.fight.png" % base)
    write(sheet(4, 1, STAND, LOOKS["tomas"], 1024, 60, 4.3), "npcs", "tomas.stand.png")


def hair():
    """Grey hair painted on each hair template's peach heads: a cap (and for the woman a tail behind)."""
    for base in ("male", "female"):
        for sheet_name in ("moves", "fight"):
            path = os.path.join(SOURCES, "hero-hair", "templates", "hero-head-%s.%s.png" % (base, sheet_name))
            if not os.path.isfile(path):
                print("no template", os.path.relpath(path, ROOT))
                continue
            a = np.asarray(Image.open(path).convert("RGB")).copy()
            peach = (np.abs(a.astype(int) - np.array([240, 200, 168])).sum(axis=2) < 30)
            labels, n = ndi.label(peach)
            for i in range(1, n + 1):
                m = labels == i
                if m.sum() < 400:
                    continue
                ys, xs = np.nonzero(m)
                y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
                h, w = y1 - y0, x1 - x0
                grown = ndi.binary_dilation(m, iterations=10)
                yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
                lying = w > h * 1.3
                if lying:
                    cap = grown & (xx < x0 + 0.45 * w)
                else:
                    cap = grown & (yy < y0 + 0.42 * h) | grown & (xx < x0 + 0.3 * w) & (yy < y0 + 0.8 * h)
                if base == "female" and not lying:
                    tail = (xx > x0 - 0.35 * w) & (xx < x0 + 0.15 * w) & (yy > y0 + 0.3 * h) & (yy < y0 + 1.6 * h)
                    cap |= tail
                edge = cap & ~ndi.binary_erosion(cap, iterations=4)
                a[cap] = (150, 150, 158)
                a[cap & (yy < y0 + 0.15 * h)] = (210, 210, 214)
                a[edge] = (60, 60, 70)
            write(Image.fromarray(a), "hero-hair", "tousled-%s.%s.png" % (base, sheet_name))


def head_of(mask):
    """The head of a front-facing template's bust: the rows above the neck, the bust's narrowest row
    between a third and two thirds of the way down."""
    ys = np.nonzero(mask.any(axis=1))[0]
    top, bottom = ys.min(), ys.max()
    widths = mask.sum(axis=1)
    lo, hi = top + (bottom - top) // 3, top + 2 * (bottom - top) // 3
    neck = lo + int(np.argmin(widths[lo:hi]))
    xs = np.nonzero(mask[top:neck].any(axis=0))[0]
    return top, neck, xs.min(), xs.max()


MOUTHS = {"neutral": 0, "smile": 1, "grin": 2, "laugh": 3, "smirk": 1, "sad": -1, "worried": -1, "afraid": -2,
          "shock": 3, "angry": -2, "disgust": -1, "cold": 0, "tired": 0}
GRID_ORDER = ["neutral", "smile", "grin", "laugh", "smirk", "sad", "worried", "afraid", "shock", "angry", "disgust",
              "cold", "tired"]


def face_on(a, mask, expression):
    """A bald face painted on a front-facing bust (in place): skin tones, eyes, brows, a mouth."""
    top, neck, x0, x1 = head_of(mask)
    size = a.shape[0]
    g = a.astype(int)
    fig = mask
    a[fig] = SKIN[0]
    a[fig & (g[..., 0] < 160)] = SKIN[1]
    a[fig & (g[..., 0] < 130)] = SKIN[3]
    yy, xx = np.mgrid[0:size, 0:size]
    cx = (x0 + x1) / 2
    h = neck - top
    shade = fig & (yy < neck) & (xx > cx + 0.25 * (x1 - x0))
    a[shade] = SKIN[1]
    img = Image.fromarray(a)
    d = ImageDraw.Draw(img)
    u = h / 40.0
    ey = top + 0.58 * h
    for side in (-1, 1):
        ex = cx + side * 7 * u
        d.ellipse([ex - 3.5 * u, ey - 2.2 * u, ex + 3.5 * u, ey + 2.2 * u], fill=(250, 250, 250), outline=LINE, width=max(1, int(u)))
        d.ellipse([ex - 1.6 * u, ey - 1.8 * u, ex + 1.6 * u, ey + 1.8 * u], fill=IRIS)
        tilt = {"angry": 2, "worried": -2, "sad": -2, "afraid": -2}.get(expression, 0) * side
        d.line([ex - 4 * u, ey - 5 * u + tilt * u, ex + 4 * u, ey - 5 * u - tilt * u], fill=(80, 50, 40), width=max(1, int(1.3 * u)))
    my = top + 0.82 * h
    k = MOUTHS[expression]
    if k >= 2:
        d.ellipse([cx - 4 * u, my - 2 * u, cx + 4 * u, my + (k - 1) * 1.5 * u], fill=(120, 40, 50), outline=LINE)
    else:
        d.arc([cx - 4 * u, my - 3 * u, cx + 4 * u, my + 3 * u], 20 if k >= 0 else 200, 160 if k >= 0 else 340, fill=LINE,
              width=max(1, int(1.3 * u)))
    return np.array(img)


def portrait_parts():
    folder = os.path.join(SOURCES, "portrait-parts")
    for base in ("male", "female"):
        grid = np.asarray(Image.open(os.path.join(TEMPLATES, "portrait-grid-%s.png" % base)).convert("RGB")).copy()
        out = grid.copy()
        out[...] = GREEN
        for k, expression in enumerate(GRID_ORDER):
            cell = grid[(k // 4) * 256:(k // 4 + 1) * 256, (k % 4) * 256:(k % 4 + 1) * 256]
            big = np.repeat(np.repeat(cell, 4, 0), 4, 1)
            mask = ~((big[..., 1] > 120) & (big[..., 1] > big[..., 0] + 60))
            mask = ndi.binary_opening(mask, iterations=2)
            painted = face_on(big.copy(), mask, expression)
            painted[~mask] = GREEN
            out[(k // 4) * 256:(k // 4 + 1) * 256, (k % 4) * 256:(k % 4 + 1) * 256] = painted[::4, ::4]
        write(Image.fromarray(out), "portrait-parts", "face-bright-%s.png" % base)

        layer = np.asarray(Image.open(os.path.join(TEMPLATES, "portrait-layer-%s.png" % base)).convert("RGB")).copy()
        peach = (np.abs(layer.astype(int) - np.array([240, 200, 168])).sum(axis=2) < 30)
        top, neck, x0, x1 = head_of(peach)
        yy, xx = np.mgrid[0:1024, 0:1024]
        grown = ndi.binary_dilation(peach, iterations=22)
        cap = grown & (yy < top + 0.38 * (neck - top))
        if base == "female":
            cap |= grown & (yy < neck + 140) & ((xx < x0 + 40) | (xx > x1 - 40)) & (yy > top)
        edge = cap & ~ndi.binary_erosion(cap, iterations=10)
        hair_img = layer.copy()
        hair_img[cap] = (150, 150, 158)
        hair_img[cap & (yy < top + 0.12 * (neck - top))] = (210, 210, 214)
        hair_img[edge] = (60, 60, 70)
        write(Image.fromarray(hair_img), "portrait-parts", "hair-tousled-%s.png" % base)

        quad = np.asarray(Image.open(os.path.join(TEMPLATES, "portrait-quad-%s.png" % base)).convert("RGB")).copy()
        colours = [(52, 86, 164), (30, 110, 110), (240, 236, 220), (150, 160, 230)]
        for k in range(4):
            sl = (slice((k // 2) * 512, (k // 2 + 1) * 512), slice((k % 2) * 512, (k % 2 + 1) * 512))
            cell = quad[sl]
            mask = ~((cell[..., 1] > 120) & (cell[..., 1] > cell[..., 0] + 60))
            top, neck, _, _ = head_of(mask)
            yy, _ = np.mgrid[0:512, 0:512]
            body = mask & (yy > neck + 12)
            edge = body & ~ndi.binary_erosion(body, iterations=4)
            cell[body] = colours[k]
            cell[edge] = LINE
            quad[sl] = cell
        write(Image.fromarray(quad), "portrait-parts", "outfits-%s-1.png" % base)

        ql = np.asarray(Image.open(os.path.join(TEMPLATES, "portrait-quad-layer-%s.png" % base)).convert("RGB")).copy()
        people = ql.copy()
        for k in range(1):
            sl = (slice(0, 512), slice(0, 512))
            cell = people[sl]
            peach = (np.abs(cell.astype(int) - np.array([240, 200, 168])).sum(axis=2) < 30)
            top, neck, x0, x1 = head_of(peach)
            img = Image.fromarray(cell)
            d = ImageDraw.Draw(img)
            ey = top + 0.6 * (neck - top)
            for side, x in ((-1, x0 + 4), (1, x1 - 4)):
                d.polygon([(x, ey - 10), (x + side * 60, ey - 70), (x, ey + 22)], fill=SKIN[1], outline=LINE)
            people[sl] = np.array(img)
        write(Image.fromarray(people), "portrait-parts", "people-%s-1.png" % base)
        if base == "male":
            beards = ql.copy()
            for k in range(4):
                sl = (slice((k // 2) * 512, (k // 2 + 1) * 512), slice((k % 2) * 512, (k % 2 + 1) * 512))
                cell = beards[sl]
                peach = (np.abs(cell.astype(int) - np.array([240, 200, 168])).sum(axis=2) < 30)
                top, neck, x0, x1 = head_of(peach)
                yy, xx = np.mgrid[0:512, 0:512]
                jaw = peach & (yy > top + (0.75 - 0.08 * k) * (neck - top)) & (yy < neck + 6 * k)
                jaw = ndi.binary_dilation(jaw, iterations=2 + 2 * k)
                cell[jaw] = (110, 110, 120)
                cell[jaw & ~ndi.binary_erosion(jaw, iterations=2)] = (60, 60, 70)
                beards[sl] = cell
            write(Image.fromarray(beards), "portrait-parts", "beards-male.png")


def clean():
    grids = [os.path.basename(p)[:-4] for p in glob.glob(os.path.join(SOURCES, "portraits", "*.png"))]
    if os.path.isdir(SOURCES):
        shutil.rmtree(SOURCES)
        print("removed", os.path.relpath(SOURCES, ROOT))
    if os.path.isdir(OUT):
        shutil.rmtree(OUT)
        print("removed", os.path.relpath(OUT, ROOT))
    # The build's copies too: the content pipeline never deletes what it built for an entry that's gone, and
    # the game reads people.json from beside the executable.
    for built in glob.glob(os.path.join(ROOT, "bin", "*", "*", "Content", "People", "v2")) + \
            glob.glob(os.path.join(ROOT, "Content", "bin", "*", "Content", "People", "v2")) + \
            glob.glob(os.path.join(ROOT, "Content", "obj", "*", "*", "Content", "People", "v2")):
        shutil.rmtree(built)
        print("removed", os.path.relpath(built, ROOT))
    for pid in grids:
        for built in glob.glob(os.path.join(ROOT, "bin", "*", "*", "Content", "Portraits", pid + ".xnb")) + \
                glob.glob(os.path.join(ROOT, "Content", "bin", "*", "Content", "Portraits", pid + ".xnb")):
            os.remove(built)
    # Registering nothing takes the sections out of Content.mgcb and ASSETS.md.
    sys.path.insert(0, HERE)
    import cut_character
    cut_character.register(OUT)
    if grids:
        # The new people's dialogue portraits portrait_kit converted go again, and its sections are rewritten without them.
        import json
        import portrait_kit as pk
        for pid in grids:
            path = os.path.join(pk.OUT, pid + ".png")
            if os.path.isfile(path):
                os.remove(path)
        with open(pk.MANIFEST, encoding="utf-8") as f:
            manifest = json.load(f)
        for pid in grids:
            manifest["portraits"].pop(pid, None)
        with open(pk.MANIFEST, "w", encoding="utf-8", newline="\n") as f:
            json.dump(manifest, f, indent=1)
            f.write("\n")
        pk.register(sorted(manifest["portraits"]), pk.sources())
        print("removed the portraits of", ", ".join(grids))


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--hair", action="store_true", help="paint stand-in hair on the hair templates")
    ap.add_argument("--clean", action="store_true", help="remove every stand-in and what was cut from them")
    args = ap.parse_args()
    if args.clean:
        clean()
    elif args.hair:
        hair()
    else:
        figures()
        portrait_parts()
        # A new person's dialogue portrait on the grid (the player's bright face stands in for Hob's).
        os.makedirs(os.path.join(SOURCES, "portraits"), exist_ok=True)
        shutil.copy(os.path.join(SOURCES, "portrait-parts", "face-bright-male.png"), os.path.join(SOURCES, "portraits", "hob.png"))


if __name__ == "__main__":
    main()
