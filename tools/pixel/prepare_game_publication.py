"""Copy the playable snapshot to the clean worktree without generation archives.

Run after validation: python tools/pixel/prepare_game_publication.py
This never commits or pushes. Development originals and ZIP archives stay local.
"""
import json
import re
import shutil
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / 'tmp/game-art-publication'


def main():
    top = Path(subprocess.check_output(['git', '-C', str(DEST), 'rev-parse', '--show-toplevel'], text=True).strip())
    assert top.resolve() == DEST.resolve() and DEST.resolve().is_relative_to(ROOT.resolve())
    selected = {r['source'] for r in json.loads((ROOT/'docs/runtime-art-sources.json').read_text())['sources']}
    names = subprocess.check_output(['git', 'ls-files', '--cached', '--others', '--exclude-standard'], cwd=ROOT, text=True).splitlines()
    copied = 0
    for name in set(names):
        if name.startswith(('tmp/', 'art/', 'docs/pixel', 'docs/art-runtime-review/')) or name.endswith('.zip'):
            continue
        if name.startswith('tools/source/pixel/') and name not in selected and not name.startswith('tools/source/pixel/runtime-rooms/'):
            continue
        if name.startswith('tools/pixel/') and name not in ('tools/pixel/cut_gold_braid.py', 'tools/pixel/cut_dark_hair.py', 'tools/pixel/cut_starter_armors.py', 'tools/pixel/rebuild_game_art.py', 'tools/pixel/prepare_game_publication.py'):
            continue
        source = ROOT/name
        if not source.is_file():
            continue
        dest = DEST/name
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, dest)
        copied += 1
    # Synchronize obsolete code and runtime files too: copying alone retains renamed classes.
    prior = subprocess.check_output(['git', '-C', str(DEST), 'ls-files'], text=True).splitlines()
    for name in prior:
        if name.startswith(('art/', 'docs/pixel', 'tools/source/pixel/')):
            continue
        target = (DEST/name).resolve()
        assert target.is_relative_to(DEST.resolve())
        if not (ROOT/name).exists() and target.is_file():
            target.unlink()
    review = DEST/'docs/art-runtime-review'
    review.mkdir(parents=True, exist_ok=True)
    for source in (ROOT/'docs/art-runtime-review').glob('*.json'):
        shutil.copyfile(source, review/source.name)
    for pattern in ('atlas-candidates-*.png', 'cast-*.png', 'class-*.png', 'room-docks.png',
                    'head-fit-before.png', 'head-fit-after.png'):
        for source in (ROOT/'docs/art-runtime-review').glob(pattern):
            shutil.copyfile(source, review/source.name)
    # Keep accurate attribution while dropping references to unpublished local archives.
    pattern = re.compile(r'(?:Content|tools)/[A-Za-z0-9_./-]+\.[A-Za-z0-9]+')
    lines = []
    for line in (ROOT/'ASSETS.md').read_text(encoding='utf-8').splitlines():
        paths = pattern.findall(line)
        if paths and not any((DEST/p).is_file() for p in paths):
            continue
        for path in paths:
            if not (DEST/path).is_file():
                line = line.replace(path, '(generation archive retained locally)')
        lines.append(line)
    lines.extend(['', 'tools/source/characters/pixel-runtime.json - named cast part recipes and source sheet mapping, written for Legend Quest by Caleb Kiatoukaysi.',
                  'tools/pixel/cut_gold_braid.py - deterministic alpha-layer conversion of the owner-supplied Sera hair, written for Legend Quest; public domain.'])
    (DEST/'ASSETS.md').write_text('\n'.join(lines)+'\n', encoding='utf-8')
    print(f'Copied {copied} current files. No commit or push performed.')


if __name__ == '__main__':
    main()
