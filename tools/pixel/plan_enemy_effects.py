"""Queue Thornmother extras specified by the combat brief and original art card."""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    blocks = re.findall(r'```text\n(.*?)\n```', (ROOT / 'docs/sprites-for-ChatGPT.md').read_text(encoding='utf-8'), re.S)
    prompt = '\n\n'.join([*blocks[:2],
        'CREATURE EXTRAS. Image1 is the exact Thornmother design and palette reference ONLY. '
        'Create a new1536x1024 landscape source sheet with exactly TWO equal columns and TWO equal rows. '
        'Flat exact #FF00FF magenta everywhere outside the four isolated sprites; no dividers, labels or text. '
        'One isolated item in each cell, read top-left, top-right, bottom-left, bottom-right. '
        'Leave generous magenta gutters. All clusters use crisp square big pixels approximately8x8 image pixels, '
        'three tones per material, limited16-24-color palette. Deep brown/plum outlines, no black, soft glow, '
        'gradients, texture, fine detail or scenery. These are separate effects, not four animation frames.',
        '1. A single short woody thorn spine, brown and plum with one tan bevel, pointing diagonally right/up. '
        'This is the isolated source element for Thorn Burst. No hand, animal or background.',
        '2. Thorn Burst at full release: one small radial cluster of five thick woody thorns rising outward '
        'from a tiny cracked-earth base, with two violet crystal accents. No animal, target, blood or scenery.',
        '3. Uprooting Charge ground effect: one short horizontal trail of three torn earth clods and two broken '
        'roots, tapering toward the left and moving right. Simple compact brown/plum silhouettes. '
        'No animal, arrow, target, UI marker, smoke cloud or background floor.',
        '4. Thornmother second look: the SAME bear as image1 rearing on hind legs facing right, forepaws raised '
        'and spread, roaring. Same heavy bear anatomy, high hump, plum-brown fur, tan muzzle/claws, woody thorns '
        'and violet shoulder/back crystals. No new horns, wings, clothing or anatomy. Whole bear inside cell4 '
        'with clear space on all sides. This is the phase-change pose from the thornmother.rearing card.',
        'Source basis: Story/11-combat.md section6.1 Thorn Burst and Uprooting Charge; '
        'Story/13-art-prompts.md thornmother.rearing; revised sprite brief section11 extras. '
        'Save as creature-thornmother.fx.png.'])
    job = dict(id='creature-thornmother.fx', relative='creatures/creature-thornmother.fx.png',
               destination='tools/source/pixel/sprites/creatures/creature-thornmother.fx.png',
               size=[1536, 1024], references=[dict(path='tools/source/pixel/sprites/creatures/creature-thornmother.look.png', sha256=None)],
               prompt=prompt, brief_revision=2, category='enemy-effects',
               cells=['thorn-spine', 'thorn-burst', 'uprooting-charge-ground', 'thornmother-rearing'])
    path = DOCS / 'jobs.json'
    jobs = json.loads(path.read_text())
    if not any(j['id'] == job['id'] for j in jobs):
        jobs.insert(0, job)
        path.write_text(json.dumps(jobs, indent=2)+'\n')
    (DOCS / 'enemy-effects-queue.json').write_text(json.dumps([job], indent=2)+'\n')
    print('Queued one Thornmother extras sheet; no additional creature attacks invented.')


if __name__ == '__main__':
    main()
