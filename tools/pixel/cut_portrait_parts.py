"""
Converts the player's and the Soul-Bound's portrait parts (docs/characters-for-ChatGPT.md section 7)
into layer sheets the game puts together into their conversation portraits. Run by
tools/pixel/cut_character.py; on its own:

    python tools/pixel/cut_portrait_parts.py          # writes into Content/People/v2 (people.json too)

The pictures are in tools/source/pixel/sprites-v2/portrait-parts/, 1024 x 1024 on flat #00FF00 green,
painted on the front-facing templates in tools/source/pixel/templates/front-facing/ (made by
sprites_v2_templates.py):

- face-<face>-<base>.png: thirteen bald faces on the 4 x 4 grid, in the brief's order;
- hair-<style>-<base>.png: one hairstyle in greys on the peach layer template;
- beards-male.png, hats-<base>-<n>.png, people-<base>-<n>.png: four small layers on the 2 x 2 peach
  template, in the brief's order (sprites_v2_prompts.py's BEARDS, HATS, PEOPLE);
- outfits-<base>-<n>.png: four classes' collars and shoulders on the 2 x 2 grey template.

Each picture (or each cell, blown back up to the template's size) is converted the way
tools/pixel/portrait_kit.py converts the cast's portraits, so they match: keyed off the green,
one palette, majority colour per cell of a 96 x 96 grid. The skin is snapped to the four fixed tones
and the irises to one blue, exactly, so the game can recolour them; hair and beards are kept as five
greys the game tints. A layer keeps only what differs from its template, so the peach head or grey
bust it was painted on goes. Writes Content/People/v2/portrait-*.png: a face is 96 x (96 x 13), one
expression to a row in Dialogue/Expressions.cs's order (portrait_kit.EXPRESSIONS); a layer 96 x 96.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import glob
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.cluster.vq import kmeans2

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import portrait_kit as pk  # noqa: E402
import sprites_v2_prompts as brief  # noqa: E402

ROOT = pk.ROOT
TEMPLATES = os.path.join(ROOT, "tools", "source", "pixel", "templates", "front-facing")
SOURCES = os.path.join(ROOT, "tools", "source", "pixel", "sprites-v2", "portrait-parts")
OUT = os.path.join(ROOT, "Content", "People", "v2")

SKIN = [(0xF2, 0xC2, 0x9B), (0xD9, 0x9A, 0x6C), (0xB0, 0x6E, 0x4B), (0x7A, 0x45, 0x35)]
IRIS = (0x3C, 0x78, 0xD2)
GREYS = [(230, 230, 230), (190, 190, 194), (150, 150, 158), (110, 110, 120), (60, 60, 70)]
GREEN = (0, 255, 0)
#: How far from a fixed skin tone a painted pixel still is that tone; and how different from the
#: template a pixel has to be to be part of a layer.
NEAR_SKIN = 46.0
DIFFERS = 60

#: The order of the faces on the brief's grid, and of the game's rows.
GRID_ORDER = brief.EXPRESSIONS
GAME_ORDER = pk.EXPRESSIONS


def load(path):
    picture = Image.open(path).convert("RGB")
    if picture.width == picture.height and picture.width != 1024:
        # ChatGPT sometimes exports the square bigger (1254): the same grid, so it's scaled back.
        picture = picture.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(picture)
    if a.shape[:2] != (1024, 1024):
        raise ValueError("%s is %dx%d, not 1024x1024" % (os.path.relpath(path, ROOT), a.shape[1], a.shape[0]))
    return a


def cells(a, n):
    """The n x n cells of a picture, each blown back up to 1024 (nearest), reading order."""
    size = 1024 // n
    return [np.repeat(np.repeat(a[(k // n) * size:(k // n + 1) * size, (k % n) * size:(k % n + 1) * size], n, 0), n, 1)
            for k in range(n * n)]


def snap_skin(a, iris=True):
    """The picture with its skin snapped exactly to the four fixed tones and the irises (blue inside
    the face) to the one blue; and which pixels were snapped."""
    a = a.copy()
    rgb = a.astype(np.float64)
    figure = ~pk.green(a)
    d = np.stack([np.sqrt(((rgb - np.array(s)) ** 2).sum(axis=2)) for s in SKIN], axis=-1)
    skin = figure & (d.min(axis=-1) < NEAR_SKIN)
    a[skin] = np.array(SKIN, np.uint8)[d.argmin(axis=-1)[skin]]
    fixed = skin.copy()
    if iris and skin.any():
        face = ndi.binary_fill_holes(ndi.binary_closing(skin, iterations=4))
        r, g, b = (a[..., i].astype(int) for i in range(3))
        blue = face & ~skin & (b > r + 40) & (b > g + 12)
        a[blue] = IRIS
        fixed |= blue
    return a, fixed


def palette(pictures, fixed_masks, fixed, colours, seed=7):
    """k-means over the pictures' unfixed figure pixels, then the fixed colours after."""
    rng = np.random.default_rng(seed)
    samples = []
    for a, m in zip(pictures, fixed_masks):
        near = ndi.binary_dilation(pk.green(a), iterations=3)
        px = a[~near & ~m].reshape(-1, 3)
        if len(px):
            samples.append(px[rng.choice(len(px), min(len(px), 40000), replace=False)])
    count = colours - len(fixed)
    if samples:
        data = np.concatenate(samples).astype(np.float64)
        k = min(count, max(1, len(np.unique(data, axis=0))))
        centres, _ = kmeans2(data, k, minit="++", seed=seed, iter=30)
        centres = np.clip(np.round(centres), 0, 255)
    else:
        centres = np.zeros((0, 3))
    return np.concatenate([centres, np.array(fixed, np.float64).reshape(-1, 3)]) if len(fixed) else centres


def layer_only(a, template):
    """What was painted on the template: the picture with everything that's still the template (or the
    green) made green."""
    differs = np.abs(a.astype(int) - template.astype(int)).sum(axis=2) > DIFFERS
    keep = differs & ~pk.green(a)
    keep = ndi.binary_opening(keep, structure=np.ones((3, 3), bool))
    out = a.copy()
    out[~keep] = GREEN
    return out


def greys(a):
    """A layer's figure snapped to the five greys by lightness."""
    out = a.copy()
    figure = ~pk.green(a)
    light = a.astype(np.float64).mean(axis=2)
    levels = np.array([np.mean(g) for g in GREYS])
    out[figure] = np.array(GREYS, np.uint8)[np.abs(light[figure][:, None] - levels[None, :]).argmin(axis=1)]
    return out


def save(out, name, sheet):
    Image.fromarray(sheet, "RGBA").save(os.path.join(out, name), optimize=True)


def run(sources=SOURCES, out=OUT, manifest=None):
    """Converts every part there's a picture of into `out`, and records them in manifest["portraits"].
    Returns the pictures that failed."""
    failed = []
    portraits = {"grid": pk.GRID, "skin": ["%02x%02x%02x" % s for s in SKIN], "eyes": ["%02x%02x%02x" % IRIS],
                 "faces": {}, "layers": []}
    for stale in glob.glob(os.path.join(out, "portrait-*.png")):
        os.remove(stale)
    if not os.path.isdir(sources):
        if manifest is not None:
            manifest.pop("portraits", None)
        return failed
    templates = {}

    def template(name, n=1):
        key = (name, n)
        if key not in templates:
            t = load(os.path.join(TEMPLATES, name))
            templates[key] = cells(t, n) if n > 1 else [t]
        return templates[key]

    for path in sorted(glob.glob(os.path.join(sources, "*.png"))):
        stem = os.path.basename(path)[:-4]
        try:
            a = load(path)
            if stem.startswith("face-"):
                _, face, base = stem.split("-", 2)
                faces = cells(a, 4)[:len(GRID_ORDER)]
                snapped = [snap_skin(f) for f in faces]
                colours = palette([s[0] for s in snapped], [s[1] for s in snapped], SKIN + [IRIS], pk.COLOURS)
                by_name = dict(zip(GRID_ORDER, (s[0] for s in snapped)))
                rows = [e for e in GAME_ORDER if e in by_name]
                sheet = np.zeros((pk.GRID * len(rows), pk.GRID, 4), np.uint8)
                for r, e in enumerate(rows):
                    sheet[r * pk.GRID:(r + 1) * pk.GRID] = pk.shrink(by_name[e], colours)
                save(out, "portrait-face-%s-%s.png" % (face, base), sheet)
                portraits["faces"]["%s-%s" % (face, base)] = rows
                continue
            if stem.startswith("hair-"):
                _, style, base = stem.split("-", 2)
                layer = greys(layer_only(a, template("portrait-layer-%s.png" % base)[0]))
                save(out, "portrait-hair-%s-%s.png" % (style, base), pk.shrink(layer, np.array(GREYS, np.float64)))
                portraits["layers"].append("hair-%s-%s" % (style, base))
                continue
            kind, base, *_ = stem.split("-") + [""]
            if kind == "beards":
                names, tname, grey = [("beard-" + b) for b, _ in brief.BEARDS], "portrait-quad-layer-%s.png" % base, True
            elif kind == "hats":
                k = int(stem.split("-")[-1]) - 1
                names = [("hat-%s-%s" % (h, base)) for h, _ in brief.HATS[k * 4:k * 4 + 4]]
                tname, grey = "portrait-quad-layer-%s.png" % base, False
            elif kind == "people":
                k = int(stem.split("-")[-1]) - 1
                names = [("people-%s-%s" % (p, base)) for p, _ in brief.PEOPLE[k * 4:k * 4 + 4]]
                tname, grey = "portrait-quad-layer-%s.png" % base, False
            elif kind == "outfits":
                k = int(stem.split("-")[-1]) - 1
                names = [("outfit-%s-%s" % (c[0], base)) for c in brief.CLASSES[k * 4:k * 4 + 4]]
                tname, grey = "portrait-quad-%s.png" % base, False
            else:
                print("  %s isn't a portrait part the brief names; left out" % os.path.relpath(path, ROOT))
                continue
            for name, cell, under in zip(names, cells(a, 2), template(tname, 2)):
                layer = layer_only(cell, under)
                if not (~pk.green(layer)).any():
                    continue
                if grey:
                    layer, colours = greys(layer), np.array(GREYS, np.float64)
                else:
                    layer, fixed = snap_skin(layer, iris=False)
                    colours = palette([layer], [fixed], SKIN, 24)
                save(out, "portrait-%s.png" % name, pk.shrink(layer, colours))
                portraits["layers"].append(name)
        except (ValueError, OSError) as e:
            print("  " + str(e))
            failed.append(stem)
    portraits["layers"].sort()
    print("portrait parts: %d faces, %d layers" % (len(portraits["faces"]), len(portraits["layers"])))
    if manifest is not None:
        if portraits["faces"] or portraits["layers"]:
            manifest["portraits"] = portraits
        else:
            manifest.pop("portraits", None)
    return failed


if __name__ == "__main__":
    import cut_character
    cut_character.main(sys.argv[1:])
