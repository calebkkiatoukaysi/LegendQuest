"""Preserve batch-2 character source edits and their review evidence.

Written by Caleb Kiatoukaysi for Legend Quest; public domain.
"""
import argparse
import hashlib
import json
import shutil
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-art-batch-2-repaints'
ART = ROOT / 'art/pixel-batch-2-repaints'


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def state():
    path = DOCS / 'progress.json'
    return read(path) if path.exists() else {'images': [], 'runtime_imported': False}


def jobs():
    return read(DOCS / 'jobs.json')


def order():
    # Available party recipes in Content/Characters/Parts/parts.json, then opening sailors.
    priority = ['sheets/body-man.png', 'sheets/body-woman.png'] + [
        f'whole/armor-{name}.png' for name in
        ['sb-traveller', 'sera', 'kael', 'brannock', 'elara', 'corra', 'sailor']]
    lookup = {j['source'].split('tools/source/characters/', 1)[1]: j['inventory_number'] for j in jobs()}
    first = [lookup[p] for p in priority]
    return first + [j['inventory_number'] for j in jobs() if j['inventory_number'] not in first]


def ready():
    saved = {r['number'] for r in state()['images']}
    number = next((n for n in order() if n not in saved), None)
    if number is None:
        return None
    job = dict(next(j for j in jobs() if j['inventory_number'] == number))
    assert digest(ROOT / job['source']) == job['source_sha256'], 'Input changed; audit first'
    job['number'] = number
    job['prompt'] += ('\n\nImage 1 is the edit target. Preserve every existing silhouette, component count, '
                      'bounding box and angle. Change only the rendering inside existing shapes. '
                      'Draw heavier outlines INWARD within the original silhouette, never expand its outer edge. '
                      f'This file is {job["source"].split("/")[-1]}; save the same complete sheet layout. '
                      'Keep the entire background pure black #000000, no grey backdrop or contact shadow.')
    additions = DOCS / 'prompt-additions.json'
    if additions.exists():
        job['prompt'] += '\n\n' + read(additions).get(job['source'].split('tools/source/characters/', 1)[1], '')
    return job


def save(number, source, prompt_file=None):
    st = state()
    if prompt_file:
        entry = next(r for r in st['images'] if r['number'] == number)
        job = next(j for j in jobs() if j['inventory_number'] == number)
        previous = dict(entry)
        revision = len(entry.get('earlier_attempts', [])) + 1
        original = ART / 'revisions' / f'{number:03}-revision-{revision}.png'
        prompt = DOCS / 'revisions' / f'{number:03}-revision-{revision}.txt'
    else:
        job = ready()
        assert job and job['number'] == number
        entry = None
        relative = job['source'].split('tools/source/characters/', 1)[1]
        original = ART / 'originals' / relative
        prompt = DOCS / 'prompts' / (relative + '.txt')
    assert not original.exists()
    expected = tuple(job['requested_size'])
    with Image.open(source) as im:
        assert im.format == 'PNG'
        native = list(im.size)
        assert im.width * expected[1] == im.height * expected[0], f'Wrong aspect {im.size}'
    dest = ROOT / job['destination']
    if not prompt_file:
        assert not dest.exists(), 'Do not overwrite existing art'
    original.parent.mkdir(parents=True, exist_ok=True)
    dest.parent.mkdir(parents=True, exist_ok=True)
    prompt.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, original)
    with Image.open(source) as im:
        if im.size == expected:
            shutil.copyfile(source, dest)
        else:
            # Owner approved size-only normalization; retain the untouched original.
            im.resize(expected, Image.Resampling.NEAREST).save(dest)
    if prompt_file:
        shutil.copyfile(prompt_file, prompt)
    else:
        prompt.write_text(job['prompt'] + '\n', encoding='utf-8')
    record = dict(number=number, path=job['destination'], original=original.relative_to(ROOT).as_posix(),
                  source=job['source'], source_sha256=job['source_sha256'],
                  original_sha256=digest(original), export_sha256=digest(dest), native_size=native,
                  export_size=list(expected), prompt=prompt.relative_to(ROOT).as_posix(),
                  status='source draft; geometry, key colour, pixel conversion and runtime acceptance pending')
    if entry is None:
        st['images'].append(record)
        with (ROOT / 'ASSETS.md').open('a', encoding='utf-8') as credits:
            credits.write(f'\n{job["destination"]} - batch 2 character repaint source, supplied by Caleb Kiatoukaysi, made in ChatGPT with built-in image generation. Original references, prompts and fingerprints retained in docs/pixel-art-batch-2-repaints and art/pixel-batch-2-repaints. Source draft awaiting geometry review and pixel conversion; released for Legend Quest by its owner.\n')
    else:
        record['earlier_attempts'] = entry.get('earlier_attempts', []) + [previous]
        entry.clear()
        entry.update(record)
    write(DOCS / 'progress.json', st)
    print(f'Saved repaint {number}: {dest.relative_to(ROOT).as_posix()}; {len(st["images"])}/204')


def check():
    st, problems = state(), []
    lookup = {j['inventory_number']: j for j in jobs()}
    for entry in st['images']:
        for field, sha in [('path', 'export_sha256'), ('original', 'original_sha256'), ('source', 'source_sha256')]:
            path = ROOT / entry[field]
            if not path.is_file() or digest(path) != entry[sha]:
                problems.append(entry[field])
        with Image.open(ROOT / entry['path']) as im:
            if list(im.size) != lookup[entry['number']]['requested_size']:
                problems.append(entry['path'] + ' dimensions')
    result = dict(saved=len(st['images']), total=204, problems=problems,
                  geometry_accepted=False, key_colour_accepted=False,
                  pixel_conversion_accepted=False, runtime_imported=False)
    write(DOCS / 'source-check.json', result)
    print(json.dumps(result))
    assert not problems


def review(number):
    entry = next(r for r in state()['images'] if r['number'] == number)
    target = ART / 'review' / f'{number:03}'
    target.mkdir(parents=True, exist_ok=True)
    sheet = Image.new('RGB', (640, 510), '#202026')
    draw = ImageDraw.Draw(sheet)
    stats = {}
    for i, field in enumerate(['source', 'path']):
        with Image.open(ROOT / entry[field]) as im:
            rgb = im.convert('RGB')
            preview = rgb.copy()
            preview.thumbnail((320, 480))
            sheet.paste(preview, (i*320+(320-preview.width)//2, 30))
            draw.text((i*320+8, 8), 'Original' if i == 0 else 'Repaint source draft', fill='white')
            colors = rgb.getcolors(rgb.width * rgb.height)
            count, colour = max(colors)
            stats[field] = dict(dominant_colour=list(colour), dominant_count=count,
                                exact_black_pixels=sum(n for n,c in colors if c == (0,0,0)),
                                total_pixels=rgb.width*rgb.height,
                                nonblack_bbox=rgb.getbbox())
            silhouette = ImageChops.lighter(ImageChops.lighter(rgb.getchannel('R'), rgb.getchannel('G')),
                                            rgb.getchannel('B')).point(lambda n: 255 if n > 30 else 0)
            stats[field]['silhouette_bbox_above_30'] = silhouette.getbbox()
            sex = {'body-man.png': 'man', 'body-woman.png': 'woman'}.get(Path(entry['source']).name)
            if sex:
                metadata = read(ROOT / f'tools/source/characters/body-parts-{sex}.json')
                mask = ImageChops.lighter(ImageChops.lighter(rgb.getchannel('R'), rgb.getchannel('G')),
                                         rgb.getchannel('B')).point(lambda n: 255 if n > 30 else 0)
                bounds = {}
                for name, piece in metadata['pieces'].items():
                    seed = tuple(round(n) for n in piece['centre'])
                    before = mask.copy()
                    if mask.getpixel(seed):
                        ImageDraw.floodfill(mask, seed, 0)
                        bounds[name] = ImageChops.difference(before, mask).getbbox()
                    else:
                        bounds[name] = None
                stats[field]['component_bounds_above_30'] = bounds
    original_box = stats['source']['silhouette_bbox_above_30']
    repaint_box = stats['path']['silhouette_bbox_above_30']
    stats['silhouette_bbox_edge_deltas'] = [b-a for a,b in zip(original_box, repaint_box)] if original_box and repaint_box else None
    if 'component_bounds_above_30' in stats['source']:
        original = stats['source']['component_bounds_above_30']
        repaint = stats['path']['component_bounds_above_30']
        stats['component_edge_deltas'] = {
            name: [b-a for a,b in zip(box, repaint[name])] if box and repaint[name] else None
            for name,box in original.items()}
    stats['geometry_accepted'] = False
    stats['note'] = 'Diagnostic only. Bounds and black counts do not prove per-piece alignment or solid background.'
    sheet.save(target / 'comparison.jpg', quality=95)
    write(target / 'diagnostics.json', stats)
    print(json.dumps(stats))
    print(target / 'comparison.jpg')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('command', choices=['ready', 'save', 'revise', 'check', 'review'])
    parser.add_argument('args', nargs='*')
    args = parser.parse_args()
    if args.command == 'ready':
        print(json.dumps(ready()))
    elif args.command in ('save', 'revise'):
        save(int(args.args[0]), args.args[1], args.args[2] if args.command == 'revise' else None)
    elif args.command == 'review':
        review(int(args.args[0]))
    else:
        check()
