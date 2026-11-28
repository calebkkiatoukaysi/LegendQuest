"""Queue the four sized creature sets and modular enemy head sheets from the sprite brief."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    brief = (ROOT / 'docs/sprites-for-ChatGPT.md').read_text(encoding='utf-8')
    story = (ROOT / 'Story/13-art-prompts.md').read_text(encoding='utf-8')
    blocks = re.findall(r'```text\n(.*?)\n```', brief, re.S)
    style, avoid = blocks[:2]
    jobs = json.loads((DOCS / 'jobs.json').read_text())
    names = {j['id'] for j in jobs}
    enemy_jobs = []
    armor = 'tools/source/pixel/sprites/armors/armor-hollowed-footman.png'

    def ref(path):
        return dict(path=path, sha256=hashlib.sha256((ROOT / path).read_bytes()).hexdigest())

    def add(name, kind, prompt, references):
        relative = f'{kind}/{name}.png'
        job = dict(id=name, relative=relative, destination='tools/source/pixel/sprites/' + relative,
                   size=[1536, 1024], references=references, prompt=prompt, brief_revision=2,
                   category='enemy-source')
        enemy_jobs.append(job)
        if name not in names:
            names.add(name)
            jobs.append(job)

    dimensions = [('sea-wraith', 16, 8, 20, 'claw swipe'),
                  ('gloomfang', 16, 17, 13, 'bite'),
                  ('vault-construct', 14, 16, 29, 'heavy fist slam'),
                  ('thornmother', 8, 38, 36, 'claw swipe')]
    for ident, n, length, height, attack in dimensions:
        if ident == 'vault-construct':
            description = ('Ancient guardian built from pale sandstone blocks with thin gold inlay, broad blocky '
                           'shoulders, narrow waist, heavy legs, three-fingered stone fists, warm gold light in '
                           'joint gaps, one mossy crack. Its head is a round sun-gold disc with a simple sunburst '
                           'and no human features. Whole head and body together.')
        else:
            section = re.search(r'#### `' + ident + r'`[^\n]*\n(.*?)(?=\n#### |\Z)', story, re.S).group(1)
            description = section.strip().split('\n\n', 1)[1].split('Output:')[0]
        name = f'creature-{ident}.look'
        look = '\n\n'.join([style, avoid,
            f'CREATURE LOOK. Flat exact #FF00FF background, 1536x1024 landscape. One whole creature, relaxed '
            f'ready stance, three-quarter side view facing right. {description}',
            f'Coarse sprite grid: each big pixel {n}x{n} image pixels. Body approximately {length} big pixels '
            f'long and {height} tall. Do NOT enlarge to fill the canvas: keep generous magenta space around '
            'the small centered sprite. Three tones per material, 16-24 colors, chunky flat clusters. '
            'Translate any older card black into deep plum or navy; no soft glow, realistic transparency, '
            'texture, little fur strands or fine cracks. Glow uses solid bright pixels inside silhouette. '
            'Image1 is the existing game sprite STYLE reference only, never its humanoid subject. '
            f'No labels, scenery, floor or ground shadow. Save as {name}.png.'])
        add(name, 'creatures', look, [ref(armor)])
        destination = 'tools/source/pixel/sprites/creatures/' + name + '.png'
        frames = '\n\n'.join([style, avoid,
            'ANIMATION SOURCE SHEET. Image1 is the exact creature identity and palette reference. '
            '1536x1024 landscape, solid exact #FF00FF. Exactly FIVE equal columns and TWO equal rows, '
            'ten isolated cells, no drawn grid lines, no labels. Read left to right, top then bottom. '
            'Same creature, same proportions, same palette in every cell; pose alone changes. '
            f'Coarse pixels {n}x{n}; nominal body {length}x{height} big pixels, held constant across cells. '
            'Keep every limb/tail/effect inside its own cell. Common feet/tail-tip baseline near each cell bottom. '
            'Do not fill cells by independently resizing the animal.',
            f'1 stand at rest; 2 walk contact A; 3 walk passing A; 4 walk contact B; 5 walk passing B; '
            f'6 coiled attack wind-up; 7 full {attack} strike facing right; 8 cast or howl with head up '
            'and signature light brighter; 9 hurt recoil with head lowered; 10 collapsed on side. '
            'Quadrupeds walk with diagonal leg pairs; sea-wraith undulates and reaches instead of walking. '
            'No motion blur, ghost duplicates, cross-cell effects, scenery or shadow on magenta. '
            f'Save as creature-{ident}.frames.png. '
            'CANVAS LOCK: exactly1536 pixels wide by1024 high, aspect3:2, never a5:2 strip. '
            'Each cell is approximately307 wide by512 high. Leave substantial magenta above and below '
            'each creature so each row stays512 high. Do not tightly crop around the drawings.'])
        add(f'creature-{ident}.frames', 'creatures', frames, [dict(path=destination, sha256=None)])

    head_section = story.split('### 4.3 Heads that')[1].split('### 4.')[0]
    heads = re.findall(r'#### `(face-[^`]+)`[^\n]*\n(.*?)(?=\n#### |\Z)', head_section, re.S)
    assert len(heads) == 11, len(heads)
    for batch in range(2):
        selected = heads[batch * 10:(batch + 1) * 10]
        cards = []
        for index, (ident, section) in enumerate(selected, 1):
            if ident == 'face-crown-hollowed':
                desc = 'Same ash-grey gaunt Hollowed head and empty sockets, with violet cracks and eye points instead of orange.'
            else:
                match = re.search(r'Paint the face of (.*?) The expression', section, re.S)
                assert match, ident
                desc = match.group(1)
            cards.append(f'{index}. {ident}: {desc}')
        cards.append(f'Cells {len(selected)+1}-10 stay untouched blank template heads.' if len(selected) < 10 else '')
        prompt = '\n\n'.join([style, avoid, blocks[2].replace('N by N', '28 by 28'), blocks[4],
            'ENEMY HEADS. Image1 is the exact head-sheet edit target; image2 is the existing enemy palette/style '
            'reference only. Paint only each specified head surface. Keep every head at exact template '
            'position, shape, size and angle, retain all dividers and empty space. No body, outfit, neck, '
            'helmet or hair added. Whole head surface may change material/color. Faces have only about six '
            'big pixels across: simplified features, one-pixel light points, no realistic anatomy detail. '
            'Older card fine cracks become one or two large clusters. Black background stays unchanged; '
            'all sprite darks use deep plum. Glow stays inside silhouette.', '\n'.join(cards)])
        add(f'enemy-head-sheet-{batch+1:02}', 'foes', prompt,
            [ref('tools/source/characters/face-sheet-male.png'), ref(armor)])

    enemy_ids = {j['id'] for j in enemy_jobs}
    jobs = [j for j in jobs if j['id'] in enemy_ids] + [j for j in jobs if j['id'] not in enemy_ids]
    (DOCS / 'jobs.json').write_text(json.dumps(jobs, indent=2) + '\n')
    (DOCS / 'enemy-queue.json').write_text(json.dumps(enemy_jobs, indent=2) + '\n')
    print(f'{len(enemy_jobs)} enemy source jobs prioritized: four looks, four frame sheets, two modular head sheets')


if __name__ == '__main__':
    main()
