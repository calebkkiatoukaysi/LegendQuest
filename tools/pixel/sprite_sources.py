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
    saved = {r['id'] for r in state()['images']}
    job = next((j for j in read(DOCS / 'jobs.json') if j['id'] not in saved), None)
    if job:
        for ref in job['references']:
            assert sha(ROOT / ref['path']) == ref['sha256'], 'Reference changed: ' + ref['path']
    return job


def save(source, revision_id=None, revision_prompt=None):
    st = state()
    previous = next((r for r in st['images'] if r['id'] == revision_id), None)
    job = (next(j for j in read(DOCS / 'jobs.json') if j['id'] == revision_id)
           if revision_id else ready())
    assert job
    dest = ROOT / job['destination']
    revision = len(previous.get('earlier_attempts', [])) + 1 if previous else 0
    original = (ART / 'revisions' / f'{revision_id}-r{revision}.png'
                if revision_id else ART / 'originals' / job['relative'])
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
    prompt = (DOCS / 'revisions' / f'{revision_id}-r{revision}.txt'
              if revision_id else DOCS / 'prompts' / (job['relative'] + '.txt'))
    prompt.parent.mkdir(parents=True, exist_ok=True)
    prompt.write_text(Path(revision_prompt).read_text(encoding='utf-8') if revision_id
                      else job['prompt'] + '\n', encoding='utf-8')
    record = dict(id=job['id'], path=job['destination'],
                            original=original.relative_to(ROOT).as_posix(),
                            prompt=prompt.relative_to(ROOT).as_posix(),
                            references=job['references'], native_size=native,
                            export_size=list(expected), original_sha256=sha(original),
                            export_sha256=sha(dest),
                            status='source draft; template/grid/palette/key review and conversion pending')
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
    print('Saved ' + job['id'] + '; ' + str(len(st['images'])) + ' sprite sources')


def check():
    problems = []
    for r in state()['images']:
        for field, key in [('path', 'export_sha256'), ('original', 'original_sha256')]:
            if not (ROOT / r[field]).is_file() or sha(ROOT / r[field]) != r[key]:
                problems.append(r[field])
        for ref in r['references']:
            if sha(ROOT / ref['path']) != ref['sha256']:
                problems.append(ref['path'])
        with Image.open(ROOT / r['path']) as im:
            if list(im.size) != r['export_size']:
                problems.append(r['path'] + ' dimensions')
    result = dict(saved=len(state()['images']), queued=len(read(DOCS / 'jobs.json')),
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
