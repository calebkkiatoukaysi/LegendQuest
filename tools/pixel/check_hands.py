"""
Checks a cut look's skin marks on the hands: per sheet and frame, the texels round the hands painted in
the face's own skin colours that aren't marked as skin, and the texels marked as skin whose colours aren't
the skin's (a cuff, a glove, a sleeve, a handle).

    python tools/pixel/check_hands.py                        # every look in Content/People/v2/people.json
    python tools/pixel/check_hands.py leather-male --sheet hands.png   # some looks, and a picture of them
    python tools/pixel/check_hands.py --folder <cut folder>  # a dry cut (cut_character.py --out <folder>)

The painting is placed again from the look's pictures (cut_character.paint_look), so its colours are as
painted, before the skin is moved onto the fixed tones. Each picture's skin colours are learned from its
marked faces, as Lab colours by lightness. Round the hands is within HAND_REACH of each frame's grip and
off-hand point (on the talk frame the standing frame's too); a hand away from both, like the bow's drawing
hand, isn't counted.

Exits 1 when a frame has more than WRONG marked texels round its hands that aren't skin. Frames with more
than MISSED unmarked skin texels are listed but don't fail the look: ChatGPT sometimes paints laces, fur
or a cuff in the skin's own colours (look-hide-female), and by colour those can't be told from a bare arm.
The picture shows each frame with the marked skin in pink, the missed skin in green and the wrongly marked
texels in red, to look at.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import argparse
import json
import os
import sys

import numpy as np
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cut_character as cc  # noqa: E402
import gear_table as gt  # noqa: E402

#: How far round a grip or off-hand point (texels) the hand and forearm are looked for.
HAND_REACH = 14 * cc.DENSITY
#: Skin-toned: within this of the face's a and b at the same lightness (Lab), and no more than this much
#: darker than the face's darkest. Not skin: further than this from them, and at most this much darker
#: than the face's middle lightness.
SKIN_NEAR = (2.5, 3.0)
SKIN_DIM = 6.0
NOT_SKIN = (10.0, 12.0)
LIT = 10.0
#: A patch of missed skin smaller than this (texels) is an edge or a speck. Outline is darker than this (luma).
SPECK = 10
OUTLINE = 60
#: Marked at least this much (of 255) counts as marked.
MARKED = 128
#: The most wrongly marked texels a frame may have, and the missed skin texels that get a frame listed.
WRONG = 40
MISSED = 60


def lab(rgb):
    """sRGB (0 to 255) as CIE Lab."""
    c = np.asarray(rgb, np.float64) / 255.0
    c = np.where(c > 0.04045, ((c + 0.055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]]).T
    xyz /= np.array([0.95047, 1.0, 1.08883])
    f = np.where(xyz > 0.008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], axis=-1)


def skin_model(colours):
    """The face's skin as Lab a and b by lightness: (its darkest and middle lightness, then a and b over
    1-unit steps of lightness), from the face's colours (an N x 3 Lab array)."""
    steps = np.arange(101)
    where = np.clip(colours[:, 0].astype(int), 0, 100)
    found = [s for s in steps if (np.abs(where - s) <= 2).sum() >= 8]
    if not found:
        return None
    a = [np.median(colours[np.abs(where - s) <= 2, 1]) for s in found]
    b = [np.median(colours[np.abs(where - s) <= 2, 2]) for s in found]
    return (np.percentile(colours[:, 0], 2), np.median(colours[:, 0]),
            np.interp(steps, found, a), np.interp(steps, found, b))


def frame_checks(painted, marks, info, f, model):
    """One frame's missed skin and wrongly marked texels, as masks over the frame."""
    fw = cc.FRAME[0]
    part = (slice(None), slice(f * fw, (f + 1) * fw))
    rgba = painted[part]
    alpha = rgba[..., 3]
    marked = marks[part][..., 0] >= MARKED
    x, y, w, h = info["heads"][f]
    head = np.zeros(alpha.shape, bool)
    head[max(0, y - 2):y + h + 2, max(0, x - 2):x + w + 2] = True
    if model is None:
        return np.zeros(alpha.shape, bool), np.zeros(alpha.shape, bool)
    low, middle, a_of, b_of = model
    c = lab(rgba[..., :3])
    step = np.clip(c[..., 0].astype(int), 0, 100)
    da, db = np.abs(c[..., 1] - a_of[step]), np.abs(c[..., 2] - b_of[step])
    luma = rgba[..., :3] @ cc.LUMA
    skin = (alpha >= 200) & (da <= SKIN_NEAR[0]) & (db <= SKIN_NEAR[1]) & (c[..., 0] >= low - SKIN_DIM)
    # Only colours about as light as the lit face are judged: shading and the red lines a face and hand are
    # shaded with are skin too (cut_character's with_lines marks them on purpose), and a cuff or sleeve is lit.
    not_skin = (alpha >= 200) & (luma >= OUTLINE) & (c[..., 0] >= middle - LIT) & ((da > NOT_SKIN[0]) | (db > NOT_SKIN[1]))
    near = np.zeros(alpha.shape, bool)
    yy, xx = np.mgrid[0:alpha.shape[0], 0:alpha.shape[1]]
    points = [info["grips"][f], info["offhand"][f]]
    if f == cc.MOVES.index("talk"):
        points += [info["grips"][0], info["offhand"][0]]
    for p in points:
        if p is not None:
            near |= np.hypot(xx - p[0], yy - p[1]) <= HAND_REACH
    missed = skin & ~marked & near & ~head
    labels, n = ndi.label(missed, structure=np.ones((3, 3), bool))
    if n:
        sizes = np.bincount(labels.ravel())
        missed = sizes[labels] >= SPECK
        missed &= labels > 0
    return missed, marked & not_skin & near & ~head


def check(painted, marks, info):
    """Per frame: (missed skin texels, wrongly marked texels, the two masks)."""
    fw = cc.FRAME[0]
    out = []
    for s, name in enumerate(gt.LOOK_SHEETS):
        frames = range(8 * s, 8 * s + 8)
        if name not in info["sheets"]:
            out += [(0, 0, None, None)] * 8
            continue
        # The face's colours on this picture: marked nearly all through, in the middle of the face.
        colours = []
        for f in frames:
            x, y, w, h = info["heads"][f]
            mx = int(w * (1 - cc.LEARN_WIDTH) / 2)
            sl = (slice(y, y + max(1, int(h * cc.LEARN_DEPTH))), slice(f * fw + x + mx, f * fw + x + w - mx))
            keep = (painted[sl][..., 3] == 255) & (marks[sl][..., 0] >= 230)
            colours.append(painted[sl][..., :3][keep])
        colours = np.concatenate(colours)
        model = skin_model(lab(colours)) if len(colours) >= 30 else None
        for f in frames:
            missed, wrong = frame_checks(painted, marks, info, f, model)
            out.append((int(missed.sum()), int(wrong.sum()), missed, wrong))
    return out


def picture(rows, path):
    """Each look's frames: the painting, with the marked skin pink, missed skin green, wrong marks red."""
    fw = cc.FRAME[0]
    strips = []
    for painted, marks, results in rows:
        tiles = []
        for f, (_, _, missed, wrong) in enumerate(results):
            frame = painted[:, f * fw:(f + 1) * fw]
            solid = frame[..., 3] >= cc.SOLID
            out = np.zeros(frame.shape[:2] + (3,), np.uint8)
            out[...] = 40
            out[solid] = (frame[..., :3][solid] * 0.45).astype(np.uint8)
            out[marks[:, f * fw:(f + 1) * fw, 0] >= MARKED] = (255, 60, 200)
            if missed is not None:
                out[missed] = (60, 255, 60)
                out[wrong] = (255, 40, 40)
            tiles.append(out[10 * cc.DENSITY:, 20 * cc.DENSITY:124 * cc.DENSITY])
        strips.append(np.concatenate(tiles, axis=1))
    sheet = np.concatenate(strips, axis=0)
    cc.sk.write_png(path, np.concatenate([sheet, np.full(sheet.shape[:2] + (1,), 255, np.uint8)], axis=-1))


def main(argv=None):
    ap = argparse.ArgumentParser(description="Check a cut look's skin marks on the hands.")
    ap.add_argument("looks", nargs="*", help="looks to check, like leather-male (default: every one cut)")
    ap.add_argument("--folder", default=cc.OUT, help="the folder the looks were cut into")
    ap.add_argument("--sheet", help="write a picture of the looks' hands here")
    args = ap.parse_args(argv)
    with open(os.path.join(args.folder, cc.MANIFEST), encoding="utf-8") as f:
        looks = json.load(f).get("looks", {})
    pictures = cc.found(cc.SOURCES)
    names = args.looks or sorted(looks)
    failed, rows = [], []
    for name in names:
        ident = "look-" + name
        if name not in looks or ("looks", ident) not in pictures:
            print("%-22s not cut, or no pictures" % name)
            failed.append(name)
            continue
        painted = np.rint(np.clip(cc.paint_look(pictures[("looks", ident)])[3], 0, 255)).astype(np.uint8)
        marks = cc.sk.read_png(os.path.join(args.folder, ident + cc.MARKS + ".png"))
        results = check(painted, marks, looks[name])
        wrong = [f for f, r in enumerate(results) if r[1] > WRONG]
        missed = [f for f, r in enumerate(results) if r[0] > MISSED]
        print("%-22s %s  missed %4d, wrong %4d%s%s" % (
            name, "FAIL" if wrong else "ok  ", sum(r[0] for r in results), sum(r[1] for r in results),
            "; gear marked on frames " + ", ".join("%d (%d)" % (f, results[f][1]) for f in wrong) if wrong else "",
            "; look at frames " + ", ".join("%d (%d)" % (f, results[f][0]) for f in missed) if missed else ""))
        if wrong:
            failed.append(name)
        rows.append((painted, marks, results))
    if args.sheet and rows:
        picture(rows, args.sheet)
        print("wrote", args.sheet)
    if failed:
        sys.exit("check_hands: %d of %d failed: %s" % (len(failed), len(names), ", ".join(failed)))
    print("check_hands: all %d passed" % len(names))


if __name__ == "__main__":
    main()
