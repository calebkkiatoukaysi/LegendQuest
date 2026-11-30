"""Plan sprite hair and outfit source jobs from the owner's briefs."""
import argparse
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main(all_armors=False):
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
    armor_section = story.split('## 5. Armors')[1].split('## 6. ')[0] if all_armors else opening
    outfits = re.findall(r'#### `(armor-[^`]+)`[^\n]*· (P[012])\n(.*?)(?=\n#### |\n### |\Z)', armor_section, re.S)
    cards = {name: (priority, section) for name, priority, section in outfits}

    def base_for(name, seen=()):
        assert name not in seen, 'Circular outfit dependency: ' + name
        section = cards[name][1]
        basis = re.search(r'Edits `([^`]+)`', section).group(1)
        if basis in ('armor-parts-man', 'armor-parts-woman'):
            return basis.rsplit('-', 1)[1], None
        assert basis in cards, 'Missing parent outfit: ' + basis
        return base_for(basis, (*seen, name))[0], basis

    def description_for(section):
        body = section.split('\n\n', 2)[-1].split("I'll save it as")[0].strip()
        # Old Story cards describe disassembled pieces; this sprite brief uses the whole dress pose.
        return (body.replace('Dress the pieces', 'Dress this headless figure', 1)
                .replace('Turn the pieces into', 'Paint this headless figure as', 1)
                .replace('that outfit painted in pieces on the armor template', 'the parent outfit design')
                .replace('Keep every piece on its own, exactly where it is, with the black gaps between them, and keep the line style.',
                         'Keep the exact dress-pose body geometry and pixel style.')
                .replace('This is the whole body, skin and all, so paint every piece as it, the neck at the top of the torso too; it may be a little bulkier than the body under it, but keep the black gaps.',
                         'The specified special body material replaces tan skin on this outfit layer, including the neck. Keep the exact pose and scale.'))
    outfit_block = next(b for b in blocks if b.startswith('[Style]') and '\nOUTFIT.' in b)
    outfit_card = outfit_block[outfit_block.index('OUTFIT.'):].split("\n\n[The outfit's")[0]
    for name, priority, section in outfits:
        if not all_armors and priority != 'P0':
            continue
        sex, parent = base_for(name)
        text = description_for(section)
        assert text, name
        if parent:
            text = ('Parent outfit design:\n' + description_for(cards[parent][1]) + '\n\nVariant change:\n' + text)
        append(name, 'armors', f'tools/source/characters/dress-pose-{sex}.png', [1024, 1536], 28,
               outfit_card + '\n\n' + text + '\nNo cape or hood layer: any cloak in the old card is separate.')
        job = next(j for j in jobs if j['id'] == name)
        job['priority'] = priority
        if parent and 'parent_outfit' not in job:
            job['parent_outfit'] = parent
            job['references'].append(dict(path='tools/source/pixel/sprites/armors/' + parent + '.png', sha256=None))
            job['prompt'] += ('\nImage3 is the completed parent outfit, a design/state reference. '
                              'Apply the listed variant change while keeping image1 geometry. '
                              'Any cape, headgear or held weapon remains a separate slot.')
    saved = {r['id'] for r in json.loads((DOCS / 'progress.json').read_text(encoding='utf-8'))['images']}
    for job in jobs:
        name = job['id']
        if job['relative'].startswith('armors/') and name not in saved:
            # Remove obsolete separate-slot instructions instead of leaving conflicting requests.
            job['prompt'] = (job['prompt']
                .replace('; a short royal-blue cape over the near shoulder only, fastened with a gold sun-shaped clasp', '')
                .replace('with its hood down, belted with a rope', 'with an open collar, belted with a rope')
                .replace('change ONLY the cape: replace the short one-shoulder cape with a short white-and-gold mantle over both shoulders, and put',
                         'change ONLY the hip accessory: put'))
        if name.startswith('armor-') and name.endswith('-f') and name[:-2] in known and name not in saved:
            matching = 'tools/source/pixel/sprites/armors/' + name[:-2] + '.png'
            if not any(r['path'] == matching for r in job['references']):
                job['references'].append(dict(path=matching, sha256=None))
                job['prompt'] += ('\nImage3 is the completed male cut of this same outfit, a design reference ONLY. '
                                  'Match its colours, materials and major clothing shapes, but fit every sleeve, '
                                  'hand, leg and boot to the FEMALE target in image1, not the male proportions.')
    if all_armors:
        armor_jobs = {j['id']: j for j in jobs if j['relative'].startswith('armors/')}
        ordered, included = [], set()

        def include(name):
            if name in included:
                return
            job = armor_jobs[name]
            parent = job.get('parent_outfit')
            if parent:
                include(parent)
            if name.endswith('-f') and name[:-2] in armor_jobs:
                include(name[:-2])
            ordered.append(job)
            included.add(name)

        for job in sorted(armor_jobs.values(), key=lambda j: j['priority']):
            include(job['id'])
        jobs = ordered + [j for j in jobs if not j['relative'].startswith('armors/')]
        prompt_dir = DOCS / 'planned-prompts/armors'
        prompt_dir.mkdir(parents=True, exist_ok=True)
        for job in ordered:
            (prompt_dir / (job['id'] + '.txt')).write_text(job['prompt'] + '\n', encoding='utf-8')
        manifest = [dict(id=j['id'], priority=j['priority'],
                         template=j['references'][0]['path'],
                         parent_outfit=j.get('parent_outfit'),
                         prompt='docs/pixel-sprites/planned-prompts/armors/' + j['id'] + '.txt',
                         destination=j['destination'],
                         status='source saved; conversion pending' if j['id'] in saved else 'generation pending')
                    for j in ordered]
        (DOCS / 'armor-queue.json').write_text(json.dumps(manifest, indent=2) + '\n', encoding='utf-8')
    jobs_path.write_text(json.dumps(jobs, indent=2) + '\n', encoding='utf-8')
    print(f'{len(jobs)} queued source jobs; {len(cards)} armor cards covered')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--all-armors', action='store_true', help='Queue every armor card, priority/dependency order')
    main(parser.parse_args().all_armors)
