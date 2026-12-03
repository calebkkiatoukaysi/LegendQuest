"""
Checks for the portrait armour cut in cut_portrait_parts.py, on made-up pictures in a scratch folder
(nothing goes into Content). Run:

    python tools/pixel/check_portrait_armour.py [scratch folder]

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import os
import sys
import tempfile

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cut_portrait_parts as cpp  # noqa: E402
import gear_table  # noqa: E402
import portrait_kit as pk  # noqa: E402

CHIN = 60


def fake_neutral():
    """A 96 x 96 head (skin oval with two dark eyes and some hair) and a grey bust under it."""
    a = np.zeros((96, 96, 4), np.uint8)
    yy, xx = np.mgrid[:96, :96]
    a[((yy - 38) / 24.0) ** 2 + ((xx - 48) / 20.0) ** 2 < 1] = (*cpp.SKIN[0], 255)
    a[10:30, 30:66][a[10:30, 30:66, 3] > 0] = (90, 60, 40, 255)
    a[36:40, 38:42] = (20, 20, 20, 255)
    a[36:40, 54:58] = (20, 20, 20, 255)
    a[CHIN:, 20:76] = (*cpp.SKIN[1], 255)
    return a


def paint_cell(neutral, shift, size=512):
    """The neutral head plus a blue breastplate below the chin, moved by `shift` (dy, dx) grid pixels,
    on green, as one cell of the picture."""
    img = neutral.copy()
    img[CHIN:, 14:82] = (40, 60, 200, 255)
    img = np.roll(img, shift, axis=(0, 1))
    rgb = np.where(img[..., 3:] > 0, img[..., :3], np.array(cpp.GREEN, np.uint8))
    return np.asarray(Image.fromarray(rgb.astype(np.uint8)).resize((size, size), Image.NEAREST))


def picture(cells, w, h):
    """The four cells on a 1024 square, then stretched to w x h."""
    sheet = np.zeros((1024, 1024, 3), np.uint8)
    for k, c in enumerate(cells):
        sheet[(k // 2) * 512:(k // 2 + 1) * 512, (k % 2) * 512:(k % 2 + 1) * 512] = c
    return Image.fromarray(sheet).resize((w, h), Image.NEAREST)


def main(scratch):
    os.makedirs(scratch, exist_ok=True)
    neutral = fake_neutral()
    failures = []

    def ok(name, good):
        print("%s %s" % ("ok  " if good else "FAIL", name))
        if not good:
            failures.append(name)

    # a cell shifted by 5 lines back up within 1
    cell = paint_cell(neutral, (5, -5))
    layer = cpp.shrink_cell(cell)
    dy, dx = cpp.best_offset(layer, neutral, CHIN)
    ok("shifted by (5, -5), found (%d, %d)" % (-dy, -dx), abs(dy + 5) <= 1 and abs(dx - 5) <= 1)

    # a 1536 x 1024 picture is accepted, and the cells come out
    wide = os.path.join(scratch, "wide.png")
    picture([paint_cell(neutral, (0, 0))] * 4, 1536, 1024).save(wide)
    try:
        a = cpp.load_armour(wide)
        ok("1536x1024 accepted as %dx%d" % (a.shape[1], a.shape[0]), a.shape[:2] == (1024, 1024))
    except ValueError as e:
        ok("1536x1024 accepted (%s)" % e, False)

    # the whole cut: nothing above the chin row, nothing in its own picture lost below it
    portrait = gear_table.HERO_PORTRAITS[0]
    portraits = os.path.join(scratch, "portraits")
    os.makedirs(portraits, exist_ok=True)
    sheet = np.zeros((96 * 2, 96, 4), np.uint8)
    sheet[:96] = neutral
    Image.fromarray(sheet, "RGBA").save(os.path.join(portraits, portrait + ".png"))
    sources = os.path.join(scratch, "sources")
    out = os.path.join(scratch, "out")
    os.makedirs(sources, exist_ok=True)
    os.makedirs(out, exist_ok=True)
    cells = [paint_cell(neutral, (3, 2)) for _ in range(4)]
    picture(cells, 1536, 1024).save(os.path.join(sources, "armour-%s-1.png" % portrait))
    manifest = {}
    chin = dict(cpp.CHIN_ROW)
    cpp.CHIN_ROW[portrait] = CHIN
    try:
        failed = cpp.run(sources, out, manifest, portraits_dir=portraits)
    finally:
        cpp.CHIN_ROW.clear()
        cpp.CHIN_ROW.update(chin)
    looks = gear_table.portrait_armour_pictures()[0][2]
    ok("cut didn't fail", not failed)
    ok("listed", manifest.get("portraits", {}).get("armour") == sorted("armour-%s-%s" % (l, portrait) for l in looks))
    f = os.path.join(out, "portrait-armour-%s-%s.png" % (looks[0], portrait))
    ok("file written", os.path.exists(f))
    if os.path.exists(f):
        r = np.asarray(Image.open(f))
        ok("96 x 96", r.shape == (96, 96, 4))
        ok("nothing above the chin row", not (r[:CHIN, :, 3] > 0).any())
        ok("armour below the chin row", (r[CHIN + 4:, :, 3] > 0).sum() > 500)
        # the armour was painted 3 down and 2 right of the neutral: it comes back up
        ys = np.nonzero((r[..., 3] > 0).any(axis=1))[0]
        ok("armour starts at the chin row (%d)" % ys.min(), ys.min() == CHIN)

    # the stored chin rows are what the neutral faces measure, when the game's portraits are about. A portrait
    # repainted with grey hair is skipped: its rows were measured before, and the face didn't move (only the
    # palette did, which moves the measure a row or two).
    for p, row in cpp.CHIN_ROW.items():
        path = os.path.join(cpp.PORTRAITS, p + ".png")
        if os.path.exists(path) and not pk.hair_greys(cpp.neutral_face(path)).any():
            ok("chin row of %s is %d" % (p, row), cpp.measure_chin(cpp.neutral_face(path)) == row)

    sys.exit("failed: " + ", ".join(failures) if failures else 0)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(tempfile.gettempdir(), "portrait-armour-test"))
