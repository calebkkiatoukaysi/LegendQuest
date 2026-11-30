"""Measure head/hair seams and render actual atlas parts for review.

Usage: python tools/review_head_fit.py [atlas folder] [output stem]
Written for Legend Quest by Caleb Kiatoukaysi; public domain.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

from pixel_head_fit import seam_pixels

ROOT = Path(__file__).resolve().parents[1]


def main():
    args = [a for a in sys.argv[1:] if a != '--check']
    check = '--check' in sys.argv
    folder = Path(args[0]) if args else ROOT/'Content/Characters/Parts'
    output = Path(args[1]) if len(args) > 1 else ROOT/'docs/art-runtime-review/head-fit-after'
    data = json.loads((folder/'parts.json').read_text())
    pages, report = {}, {}
    names = ['valencia', 'sera', 'mira', 'corra', 'leon', 'kael', 'brannock']
    sheet = Image.new('RGB', (1960, 860), (105, 137, 148))
    draw = ImageDraw.Draw(sheet)
    for i, name in enumerate(names + names):
        recipe = data['recipes'][name]
        alternate = i >= len(names)
        hair_id = recipe['helm']
        if alternate:
            hair_id = hair_id[:-2] if hair_id.endswith('-f') else hair_id+'-f'
        base = data['bases'][data['parts'][hair_id]['base']]
        ids = [base['bald'], recipe['face'], hair_id] if not alternate else [base['bald'], hair_id]
        placed = []
        for ident in ids:
            part = data['parts'][ident]
            page = part['page']
            if page not in pages:
                pages[page] = Image.open(folder/(page+'.png')).convert('RGBA')
            x, y, w, h = part['rect']
            image = pages[page].crop((x, y, x+w, y+h))
            pivot = part['pivot']
            sx, sy = base['sockets']['neck']
            layer = Image.new('RGBA', (512, 768))
            layer.alpha_composite(image, (round(sx-pivot[0]), round(sy-pivot[1])))
            placed.append(layer)
        head = np.array(placed[0])[..., 3]/255.
        if not alternate:
            head = np.maximum(head, np.array(placed[1])[..., 3]/255.)
        hair = np.array(placed[-1])[..., 3]/255.
        gaps = seam_pixels(head, hair, radius=6)
        label = name+(' alternate base' if alternate else '')
        report[label] = {'uncovered_seam_pixels': int(gaps.sum())}
        solid = (head > .5) | (hair > .5)
        labels, count = nd.label(nd.binary_fill_holes(solid) & ~solid)
        areas = np.bincount(labels.ravel(), minlength=count+1)
        small = areas <= 2000
        small[0] = False
        holes = small[labels] & (nd.distance_transform_edt(head <= .5) <= 48)
        report[label]['enclosed_hole_pixels'] = int(holes.sum())
        report[label]['hair_binary_alpha'] = bool(np.isin(np.array(placed[-1])[..., 3], [0, 255]).all())
        if not alternate:
            report[label]['uses_model_head_alpha'] = bool(np.array_equal(
                np.array(placed[0])[..., 3], np.array(placed[1])[..., 3]))
        tile = placed[0]
        for layer in placed[1:]:
            tile = Image.alpha_composite(tile, layer)
        hx, hy, hw, hh = base['head']
        tile = tile.crop((int(hx-30), int(hy-30), int(hx+hw+30), int(hy+hh+24)))
        tile = tile.resize((276, 370), Image.Resampling.NEAREST)
        left, top = (i % 7)*280, (i // 7)*430
        sheet.paste(tile, (left+2, top+35), tile)
        draw.text((left+12, top+10), label+': '+str(int(gaps.sum()))+' seam px', fill='white')
    output.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(str(output)+'.png')
    Path(str(output)+'.json').write_text(json.dumps(report, indent=2)+'\n')
    print(json.dumps(report))
    if check:
        return int(any(v['uncovered_seam_pixels'] or v['enclosed_hole_pixels']
                       or not v['hair_binary_alpha'] or not v.get('uses_model_head_alpha', True)
                       for v in report.values()))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
