"""
Measures how every painted weapon and off-hand thing is held, and writes held.json beside this
file: for each, where its far end (the tip) and its near end (the butt) are from the grip, and how
wide it is across, in art pixels at a grown figure's size.

The clips swing a weapon by turning the hand, so a native weapon has to lie in the hand exactly as
the painted one does or every swing would point the wrong way. The kit's weapons are drawn from
these numbers (held.py's spec()). Run it again only when the painted weapons change:

    python -m tools.pixel.kit.measure_held
"""

import json
import math
import os

import numpy as np
from PIL import Image

from . import rig
from .palette import ROOT

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "held.json")


def measure():
    f = rig.parts_file()
    scale = rig.STANDARD / f["standardHeight"]
    pages = {}
    out = {}
    for pid, part in sorted(f["parts"].items()):
        if part["slot"] not in ("weapon", "offhand") or not part.get("rect"):
            continue
        if part["page"] not in pages:
            pages[part["page"]] = np.asarray(Image.open(os.path.join(ROOT, "Content", "Characters", "Parts", part["page"] + ".png")).convert("RGBA"))
        x, y, w, h = part["rect"]
        alpha = pages[part["page"]][y:y + h, x:x + w, 3] > 96
        ys, xs = np.nonzero(alpha)
        if xs.size == 0:
            continue
        px, py = part["pivot"]
        dx, dy = xs + 0.5 - px, ys + 0.5 - py
        far = np.hypot(dx, dy)
        i = int(far.argmax())
        tip = (dx[i], dy[i])
        length = math.hypot(*tip)
        ax, ay = tip[0] / length, tip[1] / length
        along = dx * ax + dy * ay
        across = -dx * ay + dy * ax
        j = int(along.argmin())
        entry = {
            "tip": [round(tip[0] * scale, 2), round(tip[1] * scale, 2)],
            "butt": [round(float(along[j]) * ax * scale, 2), round(float(along[j]) * ay * scale, 2)],
            "width": round(float(across.max() - across.min()) * scale, 2),
            "side": [round(float(across.min()) * scale, 2), round(float(across.max()) * scale, 2)],
            "box": [round(float(dx.min()) * scale, 2), round(float(dy.min()) * scale, 2), round(float(dx.max()) * scale, 2), round(float(dy.max()) * scale, 2)],
            "base": part["base"],
        }
        if part.get("kind"):
            entry["kind"] = part["kind"]
        out[pid] = entry
    return out


if __name__ == "__main__":
    found = measure()
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        json.dump(found, f, indent=1, sort_keys=True)
        f.write("\n")
    for pid, e in found.items():
        print("%-28s tip %-18s butt %-16s width %5.1f" % (pid, e["tip"], e["butt"], e["width"]))
