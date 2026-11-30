"""Cut the five class starting armor sets on both bases into the existing rig."""
import hashlib
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT/'tools'))
import dress_pose as dp
import import_parts as ip
import import_character as ic


def main():
    def read_png(path):
        with Image.open(path) as im:
            return np.array(im.convert('RGBA'),dtype=np.uint8), 'A' in im.getbands() or 'transparency' in im.info
    ic.read_png = read_png
    edits = ip.basis(ip.story())
    records = {}
    for stem in ['chain-mail','leather','scale','mage-robes','hide']:
        for suffix in ['', '-f']:
            ident='armor-'+stem+suffix
            source=ROOT/'tools/source/pixel/sprites/armors'/(ident+'.png')
            base=ip.base_of(ident,edits)
            stage=ROOT/'tmp/pixel-runtime-cut'/ident
            print('Cutting',ident,base,flush=True)
            dp.cut(str(source),base,str(stage),quiet=True)
            target=ROOT/'tools/source/characters/armors'/ident
            target.mkdir(exist_ok=True)
            for part in stage.glob('*.png'):
                shutil.copyfile(part,target/part.name)
            for part in target.glob('*.png'):
                if not (stage/part.name).exists():
                    part.unlink()
            shutil.copyfile(source,ROOT/'tools/source/characters/whole'/(ident+'.png'))
            records[ident]={'base':base,'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest()}
            (ROOT/'docs/art-runtime-review/starter-armors.json').write_text(json.dumps(records,indent=2)+'\n')
    print('All ten class starting armor cuts complete.',flush=True)


if __name__ == '__main__':
    main()
