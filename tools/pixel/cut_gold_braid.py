"""Preserve Sera's gold braid as an alpha hair layer, without classifying gold as skin.

The braid covers the fitter's chest window. Its skull/neck alignment uses the
neighboring template cells (scale .49, offset -163,+6); the original is retained.
"""
import json
import sys
from pathlib import Path

import numpy as np
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
import part_sheet as ps
import import_character as ic


def main():
    source = ROOT / 'tools/source/pixel/sprites/hair/cast-hair-neutral-f01.png'
    image = ps.load(str(source))
    boxes = ps.sheet_fit.cell_boxes(image, 8, 2)
    for cell, base, ident in [(1, 'base-male', 'hair-cast-sera'),
                              (9, 'base-female', 'hair-cast-sera-f')]:
        x0, y0, x1, y1 = boxes[cell]
        b = ps.base(base, 'hair')
        h, w = b.shape[:2]
        valid = np.zeros(image.shape[:2])
        valid[y0:y1, x0:x1] = 1
        rgb = ps.resample_rgb(image, (x0 - 163, y0 + 6, w * .49, h * .49), (w, h), weight=valid)
        c = rgb.astype(float)
        red, green, blue = c[..., 0], c[..., 1], c[..., 2]
        # Gold has substantially more yellow than the template's peach skin.
        seed = (red > 90) & (green > .50 * red) & (blue < .52 * green)
        distance = nd.distance_transform_edt(~seed)
        outline = (c.max(axis=2) > 16) & (c.max(axis=2) < 110)
        shine = (red > 190) & (green > .70 * red) & (blue < .67 * green)
        kept = seed | ((distance < 18) & (outline | shine))
        yy, xx = np.indices(kept.shape)
        # Reviewed scalp and braid bounds exclude the template's orange edge
        # pixels on the torso/legs, which can also pass the gold-colour test.
        kept &= ((yy < 335) & (xx > 330) & (xx < 700)) | ((yy >= 300) & (yy < 700) & (xx > 570) & (xx < 740))
        holes, number = nd.label(~kept)
        areas = np.bincount(holes.ravel(), minlength=number + 1)
        kept |= (areas[holes] < 2000) & (holes > 0)
        labels, count = nd.label(kept)
        sizes = np.bincount(labels.ravel(), minlength=count + 1)
        kept &= sizes[labels] > 300
        rgba = np.dstack([np.where(kept[..., None], rgb, 0), kept.astype(np.uint8) * 255]).astype(np.uint8)
        dest = ROOT / 'tools/source/characters/hairs' / (ident + '.png')
        ic.write_png(str(dest), rgba)
        print(ident, int(kept.sum()), 'hair pixels')
    path = ROOT / 'tools/source/characters/pixel-runtime.json'
    manifest = json.loads(path.read_text())
    manifest['alpha_hair'] = sorted(set(manifest.get('alpha_hair', [])) | {'hair-cast-sera', 'hair-cast-sera-f'})
    path.write_text(json.dumps(manifest, indent=2) + '\n')


if __name__ == '__main__':
    main()
