# Head and hair fitting

The named cast faces now take their silhouette from the actual painted model head (`tools/source/characters/bodies/<base>/head.png`). The old blank head no longer determines the named faces' cut edge. Eye, brow, mouth and fang pixels remain in the original face source; this fix does not generate expressions or replace character designs.

`tools/source/characters/pixel-runtime.json` lists the fitted faces and the hair-to-head pairings. Each hairstyle uses its character's head on that character's base and the actual model head on the alternate base. Face, hair and accessories remain separate parts on the same head bone.

`tools/pixel_head_fit.py` repairs background pockets touching both head and hair. It limits repairs to the scalp neighborhood, preserves face pixels, and copies existing hair colors and dye masks from the nearest hair pixel. It does not blur or invent intermediate shades. A final pass fits the layers on the atlas pixel grid, fills accidental enclosed holes in the hair cap, and gives the hair hard pixel alpha so a half-transparent fringe cannot expose the background. The importer records the module, model head, face source and configuration as hair-cache dependencies.

Run the importer after any source or fit change, then review actual runtime atlas parts:

    python tools/pixel/rebuild_game_art.py
    python tools/review_head_fit.py --check
    python tools/rig/check_parts.py --json docs/art-runtime-review/parts-audit.json
    python tools/check_assets.py
    dotnet build
    dotnet run --no-build -- --validate
    dotnet run --no-build -- --proof shots/head-hair-review Cast

The review command writes a seven-character head sheet and numerical seam measurements. The Cast proof supplies actual standing and walking frames. Atlas measurements are diagnostic; the final visual check must use game captures because morphs and portrait cropping also affect placement.

Before/after reports and final validation results are in `docs/art-runtime-review`. The original head sheets are preserved. If interrupted, finish the importer, inspect the after sheet and Cast proof, refresh only changed exact-pixel audit allowances after visual review, then copy the fix to the clean publication worktree and commit under the owner's identity.

Final review: all seven faces exactly match the actual model head alpha; all fourteen hair variants have zero detected seam or enclosed head/hair-hole pixels and hard pixel alpha. The baseline had 4,853 detected seam pixels. Only the twenty-one named face/hair parts changed. Build, asset checks, --validate and the standing/right/left walking proof passed. The atlas audit passed with reviewed exact-pixel allowances for intentional hair openings, long locks and dark outlines. See head-fit-status.json for the source consistency check status.

Final normal importer --check passed (429 parts, 20 atlas pages, 156 recipes). The clean publication build, --validate and asset manifest checks also passed.
