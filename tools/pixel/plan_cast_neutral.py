"""Named cast neutral faces and modular hair, following the owner's neutral-only direction."""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'


def main():
    jobs_path = DOCS / 'jobs.json'
    jobs = json.loads(jobs_path.read_text())
    for job in jobs:
        if '.expr-' in job['id'] or (job['id'].startswith('pface-') and not job['id'].endswith('.neutral')):
            job['deferred_by_owner'] = True
            job['defer_reason'] = 'Owner requested neutral faces and hair only, 29 November2026.'

    def ref(path):
        return dict(path=path, sha256=hashlib.sha256((ROOT/path).read_bytes()).hexdigest())

    def portrait(name):
        folder = f'tools/source/pixel/portraits/{name}/front-facing/'
        if name == 'valencia':
            folder += 'black-hair-red-eyes/'
        return ref(folder + f'portrait-{name}.neutral.png')

    groups = [(['valencia', 'sera', 'mira', 'corra'], 'female', 'f01'),
              (['leon', 'kael', 'brannock'], 'male', 'm01')]
    faces = {
        'valencia': 'Valencia: youthful heart-shaped face, sharply arched dark plum brows, confident ruby RED eyes, small pointed chin, calm barely parted mouth showing two tiny ivory upper fangs. No hair/circlet.',
        'sera': 'Sera: poised fine oval face, composed GREEN eyes, straight elegant honey-brown brows, delicate nose, calm closed mouth. No hair, elf ears, bow or cape: ears are a separate layer.',
        'mira': 'Mira: warm round youthful face, bright BROWN eyes, copper brows, one simple freckle cluster, friendly relaxed closed mouth, one small blue ink mark on near cheek. No hair or pen.',
        'corra': 'Corra: broad mature kindly face, GREY eyes, strong chestnut brows, one broad age-shadow cluster below eyes, warm composed mouth. Do not turn her into a young maiden. No hair.',
        'leon': 'Leon: elderly regal face, GREY eyes, heavy SILVER brows, long nose, tired dignified gaze, broad simple age shadows, calm mouth. No hair, crown, beard or moustache: those are separate layers.',
        'kael': 'Kael: handsome lean sharp face, AMBER eyes, angled deep plum brows, straight narrow nose, calm confident closed mouth. No hair, hood, horns or pointed ears: those are separate layers.',
        'brannock': 'Brannock: broad rugged mature face, BROWN eyes, heavy COPPER brows, broad crooked nose, one brow nick and calm resolute mouth. No hair, beard, moustache or armor: separate layers.',
    }
    hair = {
        'valencia': 'Valencia: long deep PLUM-BLACK hair with violet highlight band, swept centre part and two bold face-framing sections, flowing down to hips. Match image reference silhouette. No circlet or jewellery.',
        'sera': 'Sera: HONEY-GOLD hair, swept centre part, one thick braid coming over near shoulder toward waist, two simple short face-framing pieces. Braid is three large interlocking blocks, no fine weave. No bow, elf ears or cape.',
        'mira': 'Mira: COPPER hair in an energetic messy high bun, swept fringe and two chunky cheek wisps. One plain dark tie only, no pen, brooch or earrings.',
        'corra': 'Corra: CHESTNUT hair in a practical loose high bun, broad swept fringe, two pale GREY temple streaks and simple cheek wisps. Mature practical silhouette, no scarf or jewellery.',
        'leon': 'Leon: short SILVER swept-back wavy hair, a broad lifted forelock and full sides, three large wave shapes. No crown, beard or moustache.',
        'kael': 'Kael: deep PLUM-BLACK tousled layered hair, bold angular forelock sweeping between the eyes, short pointed side tufts, nape just above shoulders. No hood, horns, pointed ears or beard.',
        'brannock': 'Brannock: short thick COPPER curls, strong swept forelock and three large rounded tufts. No beard, moustache, clasps or armor.',
    }
    shared = ('Original fantasy PIXEL ART matching these finished cast portraits and the existing pixel armors. '
        'Cool, distinctive silhouettes, expressive readable eyes, bold brows, simple nose/mouth, confident character identity. '
        'Hard square clusters and flat cel shading, warm highlights/cool violet shadows; three tones per material. '
        'No smooth illustration, gradients, tiny texture, strands, repeated decoration, extra clothing or weapons. '
        'Keep exact1536x1024 canvas, all original body/head sizes, positions, angles, blank cells and dividers. '
        'Pure black is only background; dark sprite colors are deep plum. No labels, text or scenery. '
        'Image1 is the exact template/edit target. Remaining images are cast identity/style references in listed cell order. '
        'Preserve the bodies from image1; reference portraits supply only the requested face or hairstyle. ')
    planned = []
    for names, sex, suffix in groups:
        for kind in ['faces', 'hair']:
            name = f'cast-{kind}-neutral-{suffix}'
            template = f'tools/source/characters/face-sheet-{sex}.png' if kind == 'faces' else 'tools/source/characters/hair-sheet.png'
            if kind == 'faces':
                instruction = ('Paint ONLY facial features on the first heads of the five-column two-row sheet. '
                    'One NEUTRAL resting face per named character, not an expression set. Warm mid-tan skin remains recolorable. '
                    'Bald heads, no hair, beard, hat or new body. Keep the exact head silhouettes. '
                    'Use coarse28px blocks: eyes one or two blocks each, nose one shadow, mouth two or three blocks. '
                    'The owner-specific red eyes/fangs are unique to Valencia. All unused heads remain BLANK. ')
                cards = [f'Cell{i}: {faces[n]}' for i, n in enumerate(names, 1)]
            else:
                instruction = ('Paint ONLY scalp hair. Eight columns, male above and female below. '
                    'Use ONLY the first columns as listed; each hairstyle appears on BOTH bases in that same column. '
                    'All remaining columns stay blank and untouched. Every head remains faceless. '
                    'No beards, horns, ears, circlets, accessories or facial features. Hair lies naturally on the exact skull. '
                    'Use coarse14px square clusters, a few broad masses and one highlight band. '
                    'Use each character\'s established hair colors listed below. Do not make every hairstyle the same shape. ')
                cards = [f'Column{i} on both rows: {hair[n]}' for i, n in enumerate(names, 1)]
            relative = f'{kind}/{name}.png'
            planned.append(dict(id=name, relative=relative, destination='tools/source/pixel/sprites/'+relative,
                size=[1536, 1024], references=[ref(template), *map(portrait, names)],
                prompt=shared + instruction + '\n' + '\n'.join(cards), brief_revision=3,
                category='cast-neutral', characters=names, kind=kind))
    names = {j['id'] for j in planned}
    current = {j['id']: j for j in jobs}
    saved = {r['id'] for r in json.loads((DOCS/'progress.json').read_text())['images']}
    first = [current[j['id']] if j['id'] in saved else j for j in planned]
    jobs_path.write_text(json.dumps(first + [j for j in jobs if j['id'] not in names], indent=2)+'\n')
    (DOCS/'cast-neutral-queue.json').write_text(json.dumps(planned, indent=2)+'\n')
    print('Four sheets queued: seven named neutral faces and seven hairstyles on both bases. Expressions deferred.')


if __name__ == '__main__':
    main()
