"""Apply the owner's cast-style correction to modular face source jobs."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    path = DOCS / 'jobs.json'
    jobs = json.loads(path.read_text(encoding='utf-8'))
    progress_path = DOCS / 'progress.json'
    progress = json.loads(progress_path.read_text(encoding='utf-8'))
    records = {r['id']: r for r in progress['images']}
    archive = DOCS / 'jobs-before-cast-style.json'
    if not archive.exists():
        archive.write_text(json.dumps(jobs, indent=2) + '\n', encoding='utf-8')
    expressions = dict(json.loads((DOCS / 'expressions.json').read_text(encoding='utf-8')))

    def ref(p):
        return dict(path=p, sha256=hashlib.sha256((ROOT / p).read_bytes()).hexdigest())

    def original(record):
        # Preserve first anatomy-style neutral even if this planner is run again.
        history = record
        while history.get('earlier_attempts'):
            history = history['earlier_attempts'][0]
        return dict(path=history['original'], sha256=history['original_sha256'])

    cast = {
        'female': [ref('tools/source/pixel/portraits/valencia/front-facing/black-hair-red-eyes/portrait-valencia.neutral.png'),
                   ref('tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png')],
        'male': [ref('tools/source/pixel/portraits/leon/front-facing/portrait-leon.neutral.png'),
                 ref('tools/source/pixel/portraits/brannock/front-facing/portrait-brannock.neutral.png')],
    }
    style = ('OWNER STYLE CORRECTION: match the finished Valencia, Sera, Leon and Brannock cast portraits. '
             'Charming anime-flavoured fantasy PIXEL ART with large expressive coloured irises, '
             'clean bold brows, small simple noses and mouths, soft flat colourful CEL SHADING, '
             'readable cheek planes, warm highlights and cool violet shadows. Minimal anatomical '
             'modelling: no heavy realistic eye sockets, detailed nostrils, sculpted cheek grooves, '
             'glossy lips or etched shading. Preserve each preset\'s age and distinctive marks. '
             'Hard square pixel clusters, no blur or texture; deep brown-violet outline, no black. ')
    for job in jobs:
        name = job['id']
        if job.get('brief_revision') == 3:
            continue
        if name.startswith('pface-'):
            sex = 'female' if 'pface-face-f' in name else 'male'
            expression = name.rsplit('.', 1)[1]
            if expression == 'neutral':
                person = re.search(r'Person: (.*?)\nWarm mid-tan', job['prompt'], re.S).group(1)
                template = f'tools/source/pixel/templates/front-facing/portrait-template-{sex}.png'
                job['references'] = [ref(template), original(records[name]), *cast[sex]]
                job['prompt'] = (style + '\nImage1 is the geometry template, image2 the previous neutral '
                    'for preset identity ONLY, images3/4 the finished cast STYLE references. Repaint this '
                    'bald head and neck to belong to that cast.\nPerson: ' + person + '\n'
                    'The old neutral is too anatomical; simplify its facial shading and enlarge the '
                    'expressive irises to match the cast. Keep this person\'s own features, age, scars '
                    'and freckles. Warm mid-tan skin, mid-blue irises, mid-brown recolorable brows. '
                    'No cast-specific hair, eye colours, fangs, pointed ears or beard transferred. '
                    'Completely bald head, human ears and narrow neck ONLY, no shoulders, chest, clothes '
                    'or accessories. Neutral relaxed closed mouth. FRONT facing and level. Geometry '
                    'on1024-square: female crown y178/eyes425, male crown168/eyes420; chin600, neck '
                    'cut horizontally at686, no neck flare. Match image1 skull/ears/neck placement '
                    'and scale. No guides remain. Flat#00FF00 outside head/neck.128x128 art pixels '
                    'in8x8 flat blocks,24-32 colours. No crop, zoom or reframe. Save as ' + name + '.png.')
            else:
                neutral = name.rsplit('.', 1)[0] + '.neutral'
                job['references'] = [dict(path='tools/source/pixel/sprites/faces/' + neutral + '.png', sha256=None)]
                job['prompt'] = ('Use case: identity-preserve. Image1 is the newly corrected cast-style '
                    'NEUTRAL face. Change ONLY the expression to ' + expression + ': ' + expressions[expression] + '. '
                    + style + 'Keep exactly the neutral\'s person, age, skull/ears/neck, face proportions, '
                    'nose, iris colour, skin ramp, scars/freckles/age lines and pixel size. No new lines '
                    'on a young person and no removal of elder lines. Same bald head/neck only, no hair, '
                    'clothing, chest, shoulders, accessories or text. Keep exact#00FF00 background, '
                    '1024x1024 canvas, position and scale. No crop, zoom or reframe. Save as ' + name + '.png.')
            job['brief_revision'] = 3
        elif name.startswith('face-'):
            sex = 'female' if name.startswith(('face-f', 'face-sheet-f')) else 'male'
            job['references'] += cast[sex]
            job['prompt'] += ('\n' + style + 'The final two images are cast STYLE references only. '
                'Adapt that drawing language to the tiny world-sprite heads on the original template; '
                'each head is only about6 big sprite pixels across. Use one or two pixels per eye, '
                'a simple brow and mouth; no detailed facial modelling. Preserve all preset identities '
                'and the sheet layout. Keep unused cells blank. Do not copy cast hairstyles or clothes.')
            job['brief_revision'] = 3
    # Face corrections take priority over the independently queued equipment.
    portraits = [j for j in jobs if j['id'].startswith('pface-')]
    world = [j for j in jobs if j['id'].startswith('face-')]
    other = [j for j in jobs if not j['id'].startswith(('pface-', 'face-'))]
    path.write_text(json.dumps(portraits + world + other, indent=2) + '\n', encoding='utf-8')
    # The reviewed female pilot already uses this user-directed style.
    pilot = records['pface-face-f04.neutral']
    if 'cast-style' in (ROOT / pilot['prompt']).read_text(encoding='utf-8').lower() or pilot.get('earlier_attempts'):
        # Check the actual saved prompt, not just the presence of a prior draft.
        text = (ROOT / pilot['prompt']).read_text(encoding='utf-8')
        if 'Valencia and Sera' in text:
            pilot['brief_revision'] = 3
            progress_path.write_text(json.dumps(progress, indent=2) + '\n', encoding='utf-8')
    print('Cast style3:260 layered portraits and42 world face sources queued; earlier art retained')


if __name__ == '__main__':
    main()
