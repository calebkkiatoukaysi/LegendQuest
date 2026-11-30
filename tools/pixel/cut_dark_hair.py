"""Keep the dark cast hair's solid plum clusters, which generic skin/line sorting loses."""
import json
import sys
from pathlib import Path

import numpy as np
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT/'tools'))
import part_sheet as ps
import import_character as ic


def main():
    fits = json.loads((ROOT/'docs/art-runtime-review/fitting.json').read_text())
    manifest_path = ROOT/'tools/source/characters/pixel-runtime.json'
    manifest = json.loads(manifest_path.read_text())
    alpha_hair = set(manifest.get('alpha_hair', []))
    for suffix, column, name in [('f01', 0, 'valencia'), ('m01', 1, 'kael')]:
        image = ps.load(str(ROOT/f'tools/source/pixel/sprites/hair/cast-hair-neutral-{suffix}.png'))
        boxes = ps.sheet_fit.cell_boxes(image, 8, 2)
        for row, base in enumerate(['base-male', 'base-female']):
            k = row*8+column
            ident = 'hair-cast-'+name+('-f' if row else '')
            _, scale, tx, ty = fits['hair-sheet-cast-'+suffix]['cells'][str(k)]
            x0, y0, x1, y1 = boxes[k]
            h, w = ps.base(base, 'hair').shape[:2]
            valid = np.zeros(image.shape[:2]);valid[y0:y1, x0:x1] = 1
            rgb = ps.resample_rgb(image, (x0+tx, y0+ty, w*scale, h*scale), (w,h), weight=valid)
            c = rgb.astype(float)
            kept = (c[...,2] > c[...,1]*1.05) & (c[...,0] < 165) & (c[...,1] < 125) & (c.max(axis=2) > 12)
            yy,xx = np.indices(kept.shape)
            domain = (yy < 350) & (xx > 300) & (xx < 760)
            if name == 'valencia':
                domain |= (yy < 850) & (yy > 250) & (((xx > 260) & (xx < 470)) | ((xx > 570) & (xx < 780)))
            kept &= domain
            holes,n = nd.label(~kept);areas = np.bincount(holes.ravel(),minlength=n+1)
            kept |= (areas[holes] < 1000) & (holes > 0)
            labels,n = nd.label(kept);areas = np.bincount(labels.ravel(),minlength=n+1)
            kept &= areas[labels] > 200
            ic.write_png(str(ROOT/'tools/source/characters/hairs'/(ident+'.png')),
                         np.dstack([np.where(kept[...,None],rgb,0),kept.astype(np.uint8)*255]).astype(np.uint8))
            alpha_hair.add(ident)
            print(ident,int(kept.sum()),'hair pixels')
    manifest['alpha_hair'] = sorted(alpha_hair)
    manifest_path.write_text(json.dumps(manifest,indent=2)+'\n')


if __name__ == '__main__':
    main()
