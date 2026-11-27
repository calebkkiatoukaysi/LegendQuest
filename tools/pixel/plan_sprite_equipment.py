"""Append sprite hair and opening outfit source jobs from the owner's briefs."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    brief = (ROOT / 'docs/sprites-for-ChatGPT.md').read_text(encoding='utf-8')
    story = (ROOT / 'Story/13-art-prompts.md').read_text(encoding='utf-8')
    jobs_path = DOCS / 'jobs.json'
    jobs = json.loads(jobs_path.read_text(encoding='utf-8'))
    known = {j['id'] for j in jobs}
    blocks = re.findall(r'```text\n(.*?)\n```', brief, re.S)
    style, avoid, grid, tall, wide = blocks[:5]
    room = 'tools/source/pixel/rooms/docks/harbourside/bg-1.png'

    def append(name, kind, template, size, n, card):
        if name in known:
            return
        references = [dict(path=p, sha256=hashlib.sha256((ROOT / p).read_bytes()).hexdigest())
                      for p in [template, room]]
        prompt = '\n\n'.join([style, avoid, grid.replace('N by N', f'{n} by {n}'),
                                tall if size[0] == 1024 else wide, card])
        prompt += ('\n\nInput roles: image1 is the edit target and exact geometry template; image2 '
                   'is only the room colour/light reference, never add its scenery. The revised sprite '
                   'brief takes precedence over older detailed outfit descriptions: simplify to large '
                   'flat clusters, three tones per material,16-24 colours; omit stitching, rivets, '
                   'tiny buckles, engraving and repeated decorative patterns. Black only outside '
                   'figures; inside use deep plum/violet. Keep all body parts at their exact original '
                   'locations, scale and angles. Preserve all empty cells and grey dividers. '
                   f'Only the requested layer changes. Save as {name}.png.')
        relative = f'{kind}/{name}.png'
        jobs.append(dict(id=name, relative=relative, destination='tools/source/pixel/sprites/' + relative,
                         size=size, references=references, prompt=prompt, brief_revision=2))
        known.add(name)

    for number in [1, 2]:
        name = f'hair-sheet-{number:02}'
        section = re.search(r'#### `' + name + r'`.*?\n(.*?)(?=\n#### |\Z)', story, re.S).group(1)
        descriptions = '\n'.join(re.findall(r'^\d+\. .+$', section, re.M))
        assert len(descriptions.splitlines()) == 8
        card = ('HAIR. Eight columns, one hairstyle per column: paint the same style on the man '
                'in the top row and the woman below. Paint ONLY hair on the existing bald head; '
                'keep the smooth template face and body exactly unchanged, no eyes or new clothing. '
                'Hair alone uses chunky14x14 flat square steps, three mid-brown tones and one '
                'highlight band, not strands or fine locks.\n\n' + descriptions)
        append(name, 'hair', 'tools/source/characters/hair-sheet.png', [1536, 1024], 14, card)

    opening = story.split('### 5.1 ')[1].split('### 5.4 ')[0]
    outfits = re.findall(r'#### `(armor-[^`]+)`[^\n]*· (P[012])\n(.*?)(?=\n#### |\n### |\Z)', opening, re.S)
    outfit_block = next(b for b in blocks if b.startswith('[Style]') and '\nOUTFIT.' in b)
    outfit_card = outfit_block[outfit_block.index('OUTFIT.'):].split("\n\n[The outfit's")[0]
    for name, priority, section in outfits:
        if priority != 'P0':
            continue
        sex = 'woman' if 'Edits `armor-parts-woman`' in section else 'man'
        description = re.search(r'(Dress the pieces .*?)\nI.ll save it', section, re.S)
        assert description, name
        text = description.group(1).replace('Dress the pieces', 'Dress this headless figure', 1)
        append(name, 'armors', f'tools/source/characters/dress-pose-{sex}.png', [1024, 1536], 28,
               outfit_card + '\n\n' + text + '\nNo cape or hood layer: any cloak in the old card is separate.')
    saved = {r['id'] for r in json.loads((DOCS / 'progress.json').read_text(encoding='utf-8'))['images']}
    for job in jobs:
        name = job['id']
        if name.startswith('armor-') and name.endswith('-f') and name[:-2] in known and name not in saved:
            matching = 'tools/source/pixel/sprites/armors/' + name[:-2] + '.png'
            if not any(r['path'] == matching for r in job['references']):
                job['references'].append(dict(path=matching, sha256=None))
                job['prompt'] += ('\nImage3 is the completed male cut of this same outfit, a design reference ONLY. '
                                  'Match its colours, materials and major clothing shapes, but fit every sleeve, '
                                  'hand, leg and boot to the FEMALE target in image1, not the male proportions.')
    jobs_path.write_text(json.dumps(jobs, indent=2) + '\n', encoding='utf-8')
    print(f'{len(jobs)} queued source jobs; opening hair and P0 outfits appended')


if __name__ == '__main__':
    main()
