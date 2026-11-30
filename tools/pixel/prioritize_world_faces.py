"""Prioritize cast-style world sprite faces and keep edit inputs within five images."""
import json
from pathlib import Path

DOCS = Path(__file__).resolve().parents[2] / 'docs/pixel-sprites'


def main():
    path = DOCS / 'jobs.json'
    jobs = json.loads(path.read_text())
    saved = {r['id']: r for r in json.loads((DOCS / 'progress.json').read_text())['images']}
    world = [j for j in jobs if j['id'].startswith('face-')]
    for job in world:
        if saved.get(job['id'], {}).get('brief_revision') == job['brief_revision']:
            continue
        refs = job['references']
        if len(refs) > 1 and '/rooms/' in refs[1]['path']:
            del refs[1]
            # The cast portraits already supply the colour/style reference. Remove
            # the redundant room so expr-b can also include its first ten poses.
            job['prompt'] = job['prompt'].replace('Image 3 is the finished neutral preset library',
                'Image 2 is the finished neutral preset library').replace('image3 is features/identity',
                'image2 is features/identity')
            job['prompt'] = job['prompt'].replace('Image 2 is a colour/world reference ONLY. Do not add background scenery from image 2.',
                'The final two supplied images are cast STYLE references only; the template controls geometry.')
        assert len(refs) + int(job['id'].endswith('.expr-b')) <= 5
    first = ['face-sheet-f01', 'face-sheet-m01', 'face-f04.expr-a', 'face-f04.expr-b']
    world.sort(key=lambda j: first.index(j['id']) if j['id'] in first else len(first))
    others = [j for j in jobs if not j['id'].startswith('face-')]
    path.write_text(json.dumps(world + others, indent=2) + '\n')
    print(f'Prioritized {len(world)} world face sheets; pending inputs respect five-image limit.')


if __name__ == '__main__':
    main()
