"""Plan modular equipment sheets used by the enemy recipe rows."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    story = (ROOT / 'Story/13-art-prompts.md').read_text(encoding='utf-8')
    brief = (ROOT / 'docs/sprites-for-ChatGPT.md').read_text(encoding='utf-8')
    blocks = re.findall(r'```text\n(.*?)\n```', brief, re.S)
    recipes = story.split('| `red-gull-thug`')[1].split('### 7.1 Gear')[0]
    recipes = '| `red-gull-thug`' + recipes
    cards = dict(re.findall(r'#### `([^`]+)`[^\n]*\n(.*?)(?=\n#### |\n### |\Z)', story, re.S))
    requested = list(dict.fromkeys(re.findall(r'`((?:helm|cape|weapon|offhand)-[^`]+)`', recipes)))
    jobs_path = DOCS / 'jobs.json'
    jobs = json.loads(jobs_path.read_text())
    known = {j['id'] for j in jobs}
    plan = []
    type_map = [('helm', 'helms', 'helm', 28), ('cape', 'capes', 'cape', 16),
                ('weapon', 'weapons', 'weapon', 16), ('offhand', 'weapons', 'weapon', 16)]
    for prefix, folder, template_kind, n in type_map:
        items = [x for x in requested if x.startswith(prefix + '-')]
        for batch in range((len(items) + 3) // 4):
            selected = items[batch * 4:(batch + 1) * 4]
            descriptions = []
            for cell, ident in enumerate(selected, 1):
                assert ident in cards, ident
                section = cards[ident].strip()
                if prefix == 'offhand':
                    parent = re.search(r'Edits `([^`]+)`', section).group(1)
                    section = cards[parent].strip()
                paragraphs = section.split('\n\n')
                body = '\n\n'.join(paragraphs[1:]).split("I'll save it as")[0].strip()
                body = body.split('Change nothing else:')[0].split('Output:')[0]
                body = body.split('Return it as a PNG')[0]
                near_only = {
                    'weapon-sapper-pick': 'A heavy iron mining pick with a simple brown wooden haft, held in the near fist. No other equipment.',
                    'weapon-chief-pick-lantern': 'A large iron mining pick with a brown wooden haft, held in the near fist. No other equipment.',
                    'weapon-kael-rapier': 'A slim rapier with a swept hilt in the near fist, held low, point forward. No second item.',
                    'weapon-spear-lantern': 'A plain spear held upright in the near fist. No second item.',
                    'weapon-vesk-sword': 'A long black iron sword in the near fist, point down. Deep plum shadows. No second item.',
                    'weapon-gilded-kit': 'A plain longsword in the near fist. No second item.',
                    'weapon-mace-shield': 'A flanged mace in the near fist. No second item.',
                    'weapon-protectorate-kit': 'A wooden cudgel in the near fist. No second item.',
                    'weapon-warden-kit': 'A heavy halberd in the near fist. No second item.',
                    'weapon-kael-knives': 'One long knife with red cord around its grip, held reversed in the near fist. No second item.',
                    'weapon-unmade-spear-shield': 'A long bronze-tipped spear held upright in the near fist, faded and slightly greyed. No second item.',
                    'weapon-raider-kit': 'A bearded axe in the near fist. No second item.',
                }
                if prefix == 'weapon' and ident in near_only:
                    body = near_only[ident]
                far_only = {
                    'offhand-sapper-pick': 'A round clay fantasy alchemy charge with a tiny orange spark on its short fuse, in the far fist. A fictional inventory sprite, no technical detail. No other item.',
                    'offhand-chief-pick-lantern': 'A large iron lantern with its door open and orange fire inside, hanging from the far fist. No other item.',
                    'offhand-kael-rapier': 'A parrying dagger held reversed in the far fist. No other item.',
                    'offhand-spear-lantern': 'A lit iron lantern hanging from the far fist. No other item.',
                    'offhand-gilded-kit': 'A white kite shield with one gold sun emblem, on the far fist/forearm anchor. No other item.',
                    'offhand-mace-shield': 'A small round steel shield on the far fist/forearm anchor. No other item.',
                    'offhand-protectorate-kit': 'A round wooden shield with a brass boss, painted violet, on the far fist/forearm anchor. No other item.',
                    'offhand-warden-kit': 'A tall rectangular violet tower shield with one gold crown emblem, on the far fist/forearm anchor. No other item.',
                    'offhand-kael-knives': 'One long knife with red cord around its grip, in the far fist. No other item.',
                    'offhand-unmade-spear-shield': 'A round bronze shield, faded and slightly greyed, on the far fist/forearm anchor. No other item.',
                    'offhand-raider-kit': 'A round wooden shield painted grey, on the far fist/forearm anchor. No other item.',
                }
                if prefix == 'offhand':
                    body = far_only[ident]
                descriptions.append(f'{cell}. {body}')
            for sex, suffix in [('male', 'm'), ('female', 'f')]:
                ident = f'enemy-{prefix}-sheet-{suffix}{batch+1:02}'
                template = f'tools/source/characters/{template_kind}-sheet-{sex}.png'
                refs = [dict(path=template, sha256=hashlib.sha256((ROOT/template).read_bytes()).hexdigest())]
                instruction = {
                    'helm': 'Paint ONLY one helm on each head, keeping the bald head and whole body at exact template locations and scale. Hair may show only if explicitly part of this helm. No clothing or weapon added.',
                    'cape': 'Paint ONLY one cape BEHIND each whole figure, attached at shoulders, hanging below knees. Never paint over or replace its body. No new armor, headwear or weapons.',
                    'weapon': 'The target contains ONLY fist anchors, no bodies. Paint ONLY the requested MAIN item in each NEAR fist (the LEFT lighter fist in each cell). Anchors do not move. All far/right dark fists stay empty. Add no body, arm, head or full figure. Ignore any old card second far-hand item: it has a separate sheet.',
                    'offhand': 'The target contains ONLY fist anchors, no bodies. Paint ONLY the requested OFFHAND item in each FAR fist (the RIGHT darker fist in each cell). All near/left lighter fists stay empty. Add no body, arm, head or full figure. Do not add the main weapon even when mentioned by the old card. No anchors move.'
                }[prefix]
                prompt = '\n\n'.join([blocks[0], blocks[1], blocks[2].replace('N by N', f'{n} by {n}'), blocks[4],
                    'ENEMY EQUIPMENT SHEET. Image1 is the exact four-figure edit target. ' + instruction,
                    'Four cells ordered left to right. Same1536x1024 landscape canvas. Preserve every body, fist, head, empty region and divider. '
                    'Old cards refer to single figures; apply each description only to its numbered cell on this sheet. '
                    'Revised coarse sprite brief overrides fine-detail requests: three tones per material,16-24 colours, '
                    'large square clusters, no stitching, rivets, repeated engraving, chain-link texture or tiny decoration. '
                    'One simple emblem allowed. Pure black is background only; sprite shadows/black iron use deep plum. '
                    'Keep glow within the item silhouette. No labels, numbers, text, scenery, floor or shadow.',
                    '\n'.join(descriptions),
                    ('All unused cells stay exactly unchanged with no equipment.' if len(selected)<4 else ''),
                    f'Save as {ident}.png.'])
                relative = f'{folder}/{ident}.png'
                job = dict(id=ident, relative=relative, destination='tools/source/pixel/sprites/'+relative,
                           size=[1536,1024], references=refs, prompt=prompt, brief_revision=2,
                           category='enemy-equipment', items=selected, hand=prefix, base=sex)
                plan.append(job)
                if ident not in known:
                    jobs.append(job)
                    known.add(ident)
                else:
                    saved = json.loads((DOCS/'progress.json').read_text())['images']
                    if not any(r['id']==ident for r in saved):
                        jobs[next(i for i,j in enumerate(jobs) if j['id']==ident)] = job
    ids = {j['id'] for j in plan}
    jobs = [j for j in jobs if j['id'] in ids]+[j for j in jobs if j['id'] not in ids]
    jobs_path.write_text(json.dumps(jobs,indent=2)+'\n')
    (DOCS/'enemy-equipment-queue.json').write_text(json.dumps(plan,indent=2)+'\n')
    print(json.dumps(dict(items=len(requested),sheets=len(plan),by_type={p:sum(j['hand']==p for j in plan) for p,*_ in type_map})))


if __name__ == '__main__':
    main()
