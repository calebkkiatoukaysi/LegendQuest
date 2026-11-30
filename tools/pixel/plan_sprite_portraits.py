"""Append layered face portrait jobs from the approved sprite face identities."""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    path = DOCS / 'jobs.json'
    jobs = json.loads(path.read_text(encoding='utf-8'))
    expressions = json.loads((DOCS / 'expressions.json').read_text(encoding='utf-8'))
    known = {j['id'] for j in jobs}
    style = ('STYLE. Detailed semi-realistic fantasy pixel-art face for an RPG conversation window. '
             '128 by 128 art pixels, each an 8 by 8 block of ONE flat colour. No antialiasing, blur, '
             'gradient, noise or paint texture. About32 colours, hue-shifted ramps: cooler violet '
             'shadows, warmer golden highlights. Selective deep brown-violet outline, never black. '
             'Expressive real bone structure, honest age, proportionate eyes. FRONT-FACING, both '
             'eyes level, nose centred, lit from above and slightly in front. This is a modular '
             'bald HEAD AND NECK ONLY, not a complete dressed character portrait. No hair, beard, '
             'clothes, shoulders, chest, jewellery, props or scenery. Eyebrows are permitted. '
             'Flat exact #00FF00 everywhere outside the head and neck, no shadows on green.\n\n')
    for sex, template_sex in [('m', 'male'), ('f', 'female')]:
        template = f'tools/source/pixel/templates/front-facing/portrait-template-{template_sex}.png'
        ref = dict(path=template, sha256=hashlib.sha256((ROOT / template).read_bytes()).hexdigest())
        for number in range(1, 11):
            face = f'face-{sex}{number:02}'
            sprite = next(j for j in jobs if j['id'] == face + '.expr-a')
            person = re.search(r'Person: (.*?) Keep the same age', sprite['prompt'], re.S).group(1)
            neutral = f'tools/source/pixel/sprites/faces/pface-{face}.neutral.png'
            for expression, wording in expressions:
                name = f'pface-{face}.{expression}'
                if name in known:
                    continue
                if expression == 'neutral':
                    prompt = (style + 'SIZE. Exactly1024 by1024 pixels. Edit the attached grey mannequin '
                              'in place. Keep its bald skull/ear silhouette and neck width. Eyes on its '
                              'eye guide, chin on its chin guide; crown at the same height. Do not crop, '
                              'zoom, shift, rotate or reframe. Remove all grey shoulders and chest: '
                              'the bare neck ends with a clean horizontal cut at the collar line '
                              '(y686); everything below is green. Remove every dashed guide.\n\n'
                              'Geometry lock on1024-square canvas: crown y168 (female y178), '
                              'eye line y420 (female y425), chin bottom y600, straight neck '
                              'cutoff y686. Keep the template round skull and jaw outline, '
                              'not a longer head. Neck is narrow and rectangular with NO '
                              'flared base or shoulders; male x440..584, female x456..568.\n\n'
                              f'Person: {person}\nWarm mid-tan skin, mid-blue irises, mid-brown brows '
                              '(white-grey brows for an elderly preset if specified). Completely bald '
                              'and smooth scalp. Neutral: ' + wording + '.\n'
                              'The template is the edit target and geometry reference; its smooth '
                              'grey rendering is NOT the desired pixel style. No labels or watermark. '
                              f'Save as {name}.png.')
                    references = [ref]
                else:
                    prompt = (f'Use case: identity-preserve. Edit the attached NEUTRAL layered face '
                              f'portrait. Change ONLY the expression to {expression}: {wording}. '
                              'Keep exactly the same person, age, nose, face proportions, bald skull '
                              'and ear silhouette, skin ramp, blue irises, brows, freckles/scars/lines, '
                              'neck cutoff, lighting, pixel size and position. No hair, beard, clothes, '
                              'shoulders or accessories. Everything else including the exact flat '
                              '#00FF00 background stays as it is. Retain real128x128 pixel art rendered '
                              'with flat8x8 blocks, about32 colours, warm highlights and violet shadows; '
                              'no smooth shading or black. Exactly1024x1024, no crop, shift, zoom or '
                              f'reframe. Only one face in the image, no text. Save as {name}.png.')
                    references = [dict(path=neutral, sha256=None)]
                relative = f'faces/{name}.png'
                jobs.append(dict(id=name, relative=relative,
                                 destination='tools/source/pixel/sprites/' + relative,
                                 size=[1024, 1024], references=references,
                                 prompt=prompt, brief_revision=2))
    path.write_text(json.dumps(jobs, indent=2) + '\n', encoding='utf-8')
    print(f'{len(jobs)} source jobs; layered portrait faces added without replacing sprite jobs')


if __name__ == '__main__':
    main()
