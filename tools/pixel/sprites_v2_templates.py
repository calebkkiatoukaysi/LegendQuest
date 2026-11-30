"""
Templates for the second sprite brief (docs/characters-for-ChatGPT.md): the front-facing pictures ChatGPT
paints the player's and the Soul-Bound's portrait layers on, made from the portrait template every
dialogue portrait was painted on (tools/source/pixel/templates/front-facing/portrait-template-<base>.png).

    python tools/pixel/sprites_v2_templates.py

Writes, for each base (male, female), into tools/source/pixel/templates/front-facing/:

- portrait-layer-<base>.png: the template with its head, ears, neck and shoulders filled flat skin-peach
  (#F0C8A8) and no guides: hair, beards, hats, ears and horns are painted over it in their own colours,
  and the importer keeps what isn't peach or green.
- portrait-grid-<base>.png: thirteen copies of the bald head and shoulders at a quarter size, in a 4 x 4 grid
  (the last three cells empty), for a face's thirteen expressions in the order the brief gives.
- portrait-quad-<base>.png: four copies at half size, 2 x 2, for four class outfits' shoulders in one picture.
- portrait-quad-layer-<base>.png: four copies of the peach layer template at half size, 2 x 2, for four small
  layers in one picture (beards, hats, ears and horns).

Deterministic. Needs Pillow and numpy.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
FOLDER = os.path.join(ROOT, "tools", "source", "pixel", "templates", "front-facing")

GREEN = np.array([0, 255, 0])
PEACH = (240, 200, 168)
SIZE = 1024


def figure_mask(rgb):
    """The template's figure: everything that isn't the green backdrop or a green guide line."""
    r, g, b = rgb[..., 0].astype(int), rgb[..., 1].astype(int), rgb[..., 2].astype(int)
    greenish = (g > 120) & (g > r + 60) & (g > b + 60)
    return ~greenish


def layer_template(rgb):
    """The figure flat peach on clean green, no outline, no guides (the dashed guides across it closed up)."""
    from scipy import ndimage
    mask = ndimage.binary_closing(figure_mask(rgb), structure=np.ones((7, 7)), iterations=1)
    mask = ndimage.binary_fill_holes(mask)
    out = np.zeros_like(rgb)
    out[...] = GREEN
    out[mask] = PEACH
    return out


def tiled(rgb, cols, rows, used):
    """`used` copies of the template (guides kept, they show where the face goes) in a cols x rows grid."""
    cell = SIZE // cols
    small = np.asarray(Image.fromarray(rgb).resize((cell, SIZE // rows), Image.LANCZOS))
    out = np.zeros((SIZE, SIZE, 3), np.uint8)
    out[...] = GREEN
    for k in range(used):
        x, y = (k % cols) * cell, (k // cols) * (SIZE // rows)
        out[y:y + SIZE // rows, x:x + cell] = small
    return out


def main():
    for base in ("male", "female"):
        src = os.path.join(FOLDER, f"portrait-template-{base}.png")
        rgb = np.asarray(Image.open(src).convert("RGB"))
        layer = layer_template(rgb)
        outputs = {
            f"portrait-layer-{base}.png": layer,
            f"portrait-grid-{base}.png": tiled(rgb, 4, 4, 13),
            f"portrait-quad-{base}.png": tiled(rgb, 2, 2, 4),
            f"portrait-quad-layer-{base}.png": tiled(layer, 2, 2, 4),
        }
        for name, picture in outputs.items():
            Image.fromarray(picture).save(os.path.join(FOLDER, name), optimize=True)
            print("wrote", os.path.relpath(os.path.join(FOLDER, name), ROOT))


if __name__ == "__main__":
    main()
