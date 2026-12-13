"""
Checks cut armour looks before they ship: whether the face takes the player's skin and eye colours, whether
a hand was left out of the skin marks, and whether the talk frame's off hand jumps arms. A look that
fails stays out of the game until ChatGPT paints it again.

    python tools/pixel/check_looks.py                       # every look in Content/People/v2/people.json
    python tools/pixel/check_looks.py --folder <cut folder>  # a dry cut (cut_character.py --out <folder>)
    python tools/pixel/check_looks.py leather-male --sheet heads.png   # some looks, and a picture of their heads

Exits 1 when a look fails. The picture shows each look's first walking and first fight frame with what's
marked as skin in pink, so leather or fur that took the skin colour stands out.

A look is its sheet and its marks picture (look-<name>-marks.png: red is how much of a pixel is skin,
blue how much is iris). A pixel counts as skin or iris here when it's marked at least half.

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

#: The share of the face marked as skin a look needs, the walking frames that need eyes, and how
#: many frames may show an unmarked hand.
FACE_EXACT = 0.8
EYES = 6
HANDS = 2
#: How far round the grip and the off-hand point (texels) a hand is looked for.
HAND_REACH = 5 * cc.DENSITY
#: How big a joined patch of painted skin colour there has to be to count as a bare hand, and what lit skin
#: is: hue from and to (degrees, red at 0), saturation from and to, and the least value (0 to 255).
HAND_SKIN = 8 * cc.DENSITY ** 2
HAND_TONE = (5.0, 25.0, 0.3, 0.65, 170)
#: The frames lying down, where a hand can be anywhere.
DOWN = tuple(len(cc.MOVES) * s + cc.FIGHT.index("down") for s in (1, 2))


#: A mark this strong (of 255) counts.
MARKED = 128


def masks(strip, marks):
    """A strip's colours, its solid pixels, and the ones marked as skin and as iris."""
    r, g, b = (strip[..., i].astype(int) for i in range(3))
    return r, g, b, strip[..., 3] >= cc.SOLID, marks[..., 0] >= MARKED, marks[..., 2] >= MARKED


def biggest_patch(mask):
    """The size of a mask's biggest joined patch."""
    labels, n = ndi.label(mask)
    return int(np.bincount(labels.ravel())[1:].max()) if n else 0


def check(strip, marks, info):
    """What's wrong with one cut look: a list of reasons, empty when it passes, and the numbers."""
    fw = cc.FRAME[0]
    r, g, b, solid, exact, iris = masks(strip, marks)
    hue = solid & cc.skin_hue(r, g, b) & ~exact
    heads = info["heads"]
    face = skin = 0
    eyes = 0
    either = exact | hue
    for f in range(8):
        x, y, w, h = heads[f]
        mx = int(w * (1 - cc.LEARN_WIDTH) / 2)
        sl = (slice(y, y + max(1, int(h * cc.LEARN_DEPTH))), slice(f * fw + x + mx, f * fw + x + w - mx))
        face += int(exact[sl].sum())
        skin += int(either[sl].sum())
        eyes += bool(iris[:, f * fw:(f + 1) * fw].any())
    share = face / skin if skin else 0.0
    # A hand at the grip or by the off-hand point painted in skin colour with none of it marked as skin
    # was missed: one solid patch of lit skin colour there. Scattered highlights on a gauntlet or fur aren't
    # a hand, and a leather bracer, a steel gauntlet or a tan sleeve under the badge isn't lit skin.
    tone, sat, value = cc.hue_sat_value(np.stack([r, g, b], axis=-1))
    bare = hue & (tone >= HAND_TONE[0]) & (tone <= HAND_TONE[1]) & (sat >= HAND_TONE[2]) & (sat <= HAND_TONE[3]) \
        & (value >= HAND_TONE[4])
    hands = []
    for f in range(min(len(info["grips"]), strip.shape[1] // fw)):
        if f in DOWN:
            continue
        for point in (info["grips"][f], info["offhand"][f]):
            if point is None:
                continue
            x, y = f * fw + point[0], point[1]
            sl = (slice(max(0, y - HAND_REACH), y + HAND_REACH + 1), slice(max(f * fw, x - HAND_REACH), min((f + 1) * fw, x + HAND_REACH + 1)))
            if not exact[sl].any() and biggest_patch(bare[sl]) >= HAND_SKIN:
                hands.append(f)
                break
    offs = info["offhand"][:8]
    walking = [o[0] for o in offs[:6] if o]
    talk = offs[cc.MOVES.index("talk")]
    jump = abs(talk[0] - float(np.median(walking))) if talk and walking else 0.0
    reasons = []
    if share < FACE_EXACT:
        reasons.append("%d%% of the face marked as skin (needs %d%%)" % (100 * share, 100 * FACE_EXACT))
    if eyes < EYES:
        reasons.append("eyes on %d of 8 walking frames (needs %d)" % (eyes, EYES))
    if len(hands) > HANDS:
        reasons.append("a hand not marked as skin on frames %s" % hands)
    if jump > cc.TALK_JUMP:
        reasons.append("the talk frame's off hand is %d texels from the walking frames'" % jump)
    return reasons, {"face": share, "eyes": eyes, "hands": hands, "jump": jump}


def picture(strips, path):
    """Each look's first walking and first fight frame, as painted and with the marked skin in pink."""
    fw = cc.FRAME[0]
    rows = []
    for strip, marks in strips:
        tiles = []
        for f in (0, 8):
            frame = strip[:, f * fw:(f + 1) * fw]
            _, _, _, solid, exact, _ = masks(frame, marks[:, f * fw:(f + 1) * fw])
            plain = np.zeros(frame.shape, np.uint8)
            plain[...] = (60, 60, 60, 255)
            plain[solid] = frame[solid]
            pink = plain.copy()
            pink[solid] = (plain[solid] * 0.35).astype(np.uint8)
            pink[exact] = (255, 60, 200, 255)
            # The figure's part of the frame.
            part = (slice(20 * cc.DENSITY, None), slice(30 * cc.DENSITY, 114 * cc.DENSITY))
            tiles += [plain[part], pink[part]]
        rows.append(np.concatenate(tiles, axis=1))
    per_row = 4
    rows += [np.zeros_like(rows[0])] * (-len(rows) % per_row)
    sheet = np.concatenate([np.concatenate(rows[i:i + per_row], axis=1) for i in range(0, len(rows), per_row)], axis=0)
    cc.sk.write_png(path, sheet)


def main(argv=None):
    ap = argparse.ArgumentParser(description="Check cut armour looks before they ship.")
    ap.add_argument("looks", nargs="*", help="looks to check, like leather-male (default: every one cut)")
    ap.add_argument("--folder", default=cc.OUT, help="the folder the looks were cut into")
    ap.add_argument("--sheet", help="write a picture of the looks' skin here")
    args = ap.parse_args(argv)
    with open(os.path.join(args.folder, cc.MANIFEST), encoding="utf-8") as f:
        looks = json.load(f).get("looks", {})
    names = args.looks or sorted(looks)
    failed, strips = [], []
    for name in names:
        if name not in looks:
            print("%-22s not cut" % name)
            failed.append(name)
            continue
        strip = cc.sk.read_png(os.path.join(args.folder, "look-%s.png" % name))
        marked = os.path.join(args.folder, "look-%s%s.png" % (name, cc.MARKS))
        if not os.path.isfile(marked):
            print("%-22s has no marks picture; cut it again" % name)
            failed.append(name)
            continue
        marks = cc.sk.read_png(marked)
        strips.append((strip, marks))
        reasons, n = check(strip, marks, looks[name])
        print("%-22s %s  (face %d%%, eyes %d/8, hand frames %d)"
              % (name, "FAIL: " + "; ".join(reasons) if reasons else "ok", 100 * n["face"], n["eyes"], len(n["hands"])))
        if reasons:
            failed.append(name)
    if args.sheet and strips:
        picture(strips, args.sheet)
        print("wrote", args.sheet)
    if failed:
        sys.exit("check_looks: %d of %d failed: %s" % (len(failed), len(names), ", ".join(failed)))
    print("check_looks: all %d passed" % len(names))


if __name__ == "__main__":
    main()
