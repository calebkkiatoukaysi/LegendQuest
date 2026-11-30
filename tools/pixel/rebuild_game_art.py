"""Rebuild runtime character art with focused game captures instead of bulky reference sheets.

python tools/pixel/rebuild_game_art.py [--check]
Uses Pillow's lossless RGB/RGBA PNG decoding when available, otherwise the original
decoder. The returned RGBA/alpha contract is identical; palette/other modes use the
original decoder. No source images are modified by this build.
"""
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT/'tools'))
import import_character as ic
import import_parts as ip
# Caches written by the original CLI name this type __main__.Layer.
Layer = ip.Layer


def main():
    original = ic.read_png
    try:
        from PIL import Image
    except ImportError:
        pass
    else:
        def read_png(path):
            with Image.open(path) as image:
                if image.format == 'PNG' and image.mode in ('RGB', 'RGBA'):
                    own_alpha = 'A' in image.getbands() or 'transparency' in image.info
                    return np.array(image.convert('RGBA'), dtype=np.uint8), own_alpha
            return original(path)
        ic.read_png = read_png
    # This affects only optional contact sheets, never atlas pixels or metadata.
    ip.write_previews = lambda *args: None
    remembered = ip.remembered
    count = 0
    def progress(what, sources, make):
        nonlocal count
        value = remembered(what, sources, make)
        count += 1
        if count % 10 == 0:
            print('Processed', count, what, flush=True)
        return value
    ip.remembered = progress
    return ip.build('--check' in sys.argv)


if __name__ == '__main__':
    raise SystemExit(main())
