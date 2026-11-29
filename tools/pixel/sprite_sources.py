"""Preserve template-based pixel sprite sources without importing runtime art.

Written for Legend Quest; public domain.
"""
import argparse
import hashlib
import json
import shutil
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/pixel-sprites'
ART = ROOT / 'art/pixel-sprites'


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2) + '\n', encoding='utf-8')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def state():
    p = DOCS / 'progress.json'
    return read(p) if p.exists() else {'images': [], 'runtime_imported': False}


def ready():
    saved = {r['id']: r for r in state()['images']}
    job = next((j for j in read(DOCS / 'jobs.json')
                if not j.get('deferred_by_owner') and
                (j['id'] not in saved or saved[j['id']].get('brief_revision', 1)
                 != j.get('brief_revision', 1))), None)
    if job:
        job = dict(job, references=list(job['references']))
        # Generated references point at immutable generations, not mutable exports.
        for index, ref in enumerate(job['references']):
            entry = next((r for r in saved.values() if r['path'] == ref['path']), None)
            if entry:
                assert entry.get('brief_revision', 1) == job.get('brief_revision', 1)
                job['references'][index] = dict(path=entry['original'], sha256=entry['original_sha256'])
        if job['id'].endswith('.expr-b'):
            first = next((r for r in state()['images']
                          if r['id'] == job['id'][:-1] + 'a'), None)
            if first:
                job['references'].append(dict(path=first['original'], sha256=first['original_sha256']))
                job['prompt'] += (f'\nImage {len(job["references"])} is this SAME preset in the first ten expressions. '
                                  'Keep that exact age, face identity and feature proportions for cells1-3; '
                                  'only change the expression as listed. Do not add age lines or scars '
                                  'that this preset does not have. Cells4-10 must remain blank.')
        for ref in job['references']:
            assert sha(ROOT / ref['path']) == ref['sha256'], 'Reference changed: ' + ref['path']
    return job


def save(source, revision_id=None, revision_prompt=None):
    st = state()
    previous = next((r for r in st['images'] if r['id'] == revision_id), None)
    job = (next(j for j in read(DOCS / 'jobs.json') if j['id'] == revision_id)
           if revision_id else ready())
    assert job
    if not revision_id:
        previous = next((r for r in st['images'] if r['id'] == job['id']), None)
    is_revision = previous is not None
    dest = ROOT / job['destination']
    revision = len(previous.get('earlier_attempts', [])) + 1 if previous else 0
    original = (ART / 'revisions' / f'{job["id"]}-r{revision}.png'
                if is_revision else ART / 'originals' / job['relative'])
    assert not original.exists() and (previous or not dest.exists()), 'Preserve existing art'
    expected = tuple(job['size'])
    with Image.open(source) as im:
        assert im.format == 'PNG'
        native = list(im.size)
        assert im.width * expected[1] == im.height * expected[0], 'Wrong aspect ratio'
    for p in [dest, original]:
        p.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, original)
    with Image.open(source) as im:
        if im.size == expected:
            shutil.copyfile(source, dest)
        else:
            # Owner-approved size-only normalization, untouched original retained.
            im.resize(expected, Image.Resampling.NEAREST).save(dest)
    prompt = (DOCS / 'revisions' / f'{job["id"]}-r{revision}.txt'
              if is_revision else DOCS / 'prompts' / (job['relative'] + '.txt'))
    prompt.parent.mkdir(parents=True, exist_ok=True)
    prompt.write_text(Path(revision_prompt).read_text(encoding='utf-8') if revision_id
                      else job['prompt'] + '\n', encoding='utf-8')
    record = dict(id=job['id'], brief_revision=job.get('brief_revision', 1), path=job['destination'],
                            original=original.relative_to(ROOT).as_posix(),
                            prompt=prompt.relative_to(ROOT).as_posix(),
                            references=job['references'], native_size=native,
                            export_size=list(expected), original_sha256=sha(original),
                            export_sha256=sha(dest),
                            status='source draft; template/grid/palette/key review and conversion pending')
    reference_file = Path(revision_prompt).with_suffix('.references.json') if revision_prompt else None
    if reference_file and reference_file.is_file():
        record['references'] = read(reference_file)
        for ref in record['references']:
            assert sha(ROOT / ref['path']) == ref['sha256']
    if previous:
        record['earlier_attempts'] = previous.get('earlier_attempts', []) + [dict(previous)]
        previous.clear()
        previous.update(record)
    else:
        st['images'].append(record)
    write(DOCS / 'progress.json', st)
    if not previous:
        with (ROOT / 'ASSETS.md').open('a', encoding='utf-8') as f:
            f.write('\n' + job['destination'] + ' - pixel sprite source supplied by Caleb Kiatoukaysi, made in ChatGPT with built-in image generation. Untouched generations, prompts and reference fingerprints retained in art/pixel-sprites and docs/pixel-sprites. Conversion tool: pending; no runtime import. Released for Legend Quest by its owner.\n')
    active = sum(r.get('brief_revision', 1) == job.get('brief_revision', 1) for r in st['images'])
    print(f'Saved {job["id"]}; revision{job.get("brief_revision", 1)}: {active} sprite sources')


def check():
    problems = []
    def history(record):
        original = ROOT / record['original']
        if not original.is_file() or sha(original) != record['original_sha256']:
            problems.append(record['original'])
        if not (ROOT / record['prompt']).is_file():
            problems.append(record['prompt'])
        for ref in record['references']:
            if not (ROOT / ref['path']).is_file() or sha(ROOT / ref['path']) != ref['sha256']:
                problems.append(ref['path'])
        for earlier in record.get('earlier_attempts', []):
            history(earlier)
    for r in state()['images']:
        history(r)
        for field, key in [('path', 'export_sha256'), ('original', 'original_sha256')]:
            if not (ROOT / r[field]).is_file() or sha(ROOT / r[field]) != r[key]:
                problems.append(r[field])
        for ref in r['references']:
            if sha(ROOT / ref['path']) != ref['sha256']:
                problems.append(ref['path'])
        with Image.open(ROOT / r['path']) as im:
            if list(im.size) != r['export_size']:
                problems.append(r['path'] + ' dimensions')
    queue = read(DOCS / 'jobs.json')
    latest = max(j.get('brief_revision', 1) for j in queue)
    expected = {j['id']: j.get('brief_revision', 1) for j in queue}
    result = dict(saved=sum(r.get('brief_revision', 1) == expected.get(r['id']) for r in state()['images']),
                  brief_revision=latest, retained_records=len(state()['images']), queued=len(queue),
                  problems=problems, template_accepted=False, grid_accepted=False,
                  palette_key_accepted=False, runtime_imported=False)
    write(DOCS / 'source-check.json', result)
    print(json.dumps(result))
    assert not problems


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('command', choices=['ready', 'save', 'revise', 'check'])
    p.add_argument('source', nargs='?')
    p.add_argument('revision_id', nargs='?')
    p.add_argument('revision_prompt', nargs='?')
    args = p.parse_args()
    if args.command == 'ready':
        print(json.dumps(ready()))
    elif args.command == 'save':
        save(args.source)
    elif args.command == 'revise':
        save(args.source, args.revision_id, args.revision_prompt)
    else:
        check()
