# Game art and class animation handoff

Updated 29 November 2026. Owner: Caleb Kiatoukaysi. Commit identity: calebkkiatoukaysi-ksu <calebkkiatoukaysi@ksu.edu>.

## Current result

Seven named characters (Valencia, Sera, Mira, Corra, Leon, Kael and Brannock) use the new neutral pixel faces, seven hair designs and twenty pixel outfits. Hair has fourteen base variants and is also available in character creation. Valencia has plum-black hair, ruby eyes and two small fangs. Expressions remain deferred at the owner's request.

The twenty outfits are traveller male/female, Soul-Bound traveller, the seven named cast outfits, and male/female chain mail, leather, scale, mage robes and hide. The canonical editable pieces are under tools/source/characters. tools/source/characters/pixel-runtime.json connects the named parts, recipes, source sheets and accepted alpha hair layers.

Docks/pier and Gulls-Wager/deck use the latest pixel background exports. Their import fits preserve floor and doorway coordinates, recorded with source hashes in docs/art-runtime-review/pixel-room-fit.json. The room cutter supports --pixel-scale 4 for consistent screen pixel blocks. Other rooms retain the previously integrated detailed backgrounds.

Combat now selects a ready stance for the actual class and weapon grip. Eight base class profiles across nine weapon grips add seventy-two looping stances, with distinct lean, arm placement and breathing. Promoted classes use their base kit. Existing strike, hit and release timings are retained.

The resulting atlas contains 429 parts on 20 pages, with 156 recipes. Original generations, unused exports and unrelated ZIP archives are retained locally. docs/runtime-art-sources.json records the twenty-four selected source exports, hashes and generation prompts.

## Verification

- Full Debug build passed before the final gallery/UI-only additions. Final Release C# build with EnableMGCBItems=false passed with zero warnings/errors. A full Release content copy stalled on OneDrive hydration; a local output junction reused the successful Debug built content for the final game runs. This junction is build output, not committed.
- Final game --validate passed; all zones, conversations, shops, loot tables, pictures and parts agree.
- Runtime importer --check passed: 429 parts, 20 pages, 156 recipes.
- tools/check_assets.py passed in the development checkout.
- tools/rig/clips.py --check passed: 392 clips; no invalid feet/joints, missing combat moves, missing hit/release events or duplicate skills.
- Combat simulator selftest passed deterministic fights, class skills and the difficulty runs.
- Classes proof completed successfully and captured all seven scenes: Fighter, Wizard, Cleric, Paladin, Hemomancer, Lodge Ranger and Warlock. This tests rendering and playback; it does not establish game balance.
- Cast proof completed; neutral, walk-contact and walk-passing frames were visually reviewed. These render actual runtime parts and portraits.
- Atlas audit passed after reviewing the 195 newly flagged rectangles on four checkerboard sheets. Exact RGBA fingerprints and written reasons are in tools/rig/parts-allow-list.json. Findings were dark outlines/overlap fills, hair openings/locks and the skirt waist seam, not backing rectangles. No rig pieces have detached islands; no fragmented held items.
- The longer Docks story proof failed after six lost Red Gull fights. Do not report that walkthrough as passing. Selected earlier room captures were still produced; no combat balance changes were made to force a pass.

## Reproduction

Use Python with Pillow, NumPy and SciPy installed. On this machine Python is C:/Users/Owner/AppData/Local/Programs/Python/Python312/python.exe. Set OPENBLAS_NUM_THREADS=1 and OMP_NUM_THREADS=1 for the art tools.

    python tools/pixel/rebuild_game_art.py --check
    python tools/check_assets.py
    python tools/rig/check_parts.py --json docs/art-runtime-review/parts-audit.json
    python tools/rig/clips.py --check
    dotnet build
    dotnet run --no-build -- --validate
    dotnet run --no-build -- --simulate selftest
    dotnet run --no-build -- --proof shots/cast-review Cast
    dotnet run --no-build -- --proof shots/classes-review Classes

To rebuild sources: cut_gold_braid.py and cut_dark_hair.py (both preserve the other accepted alpha hair entries), cut_starter_armors.py as needed, then rebuild_game_art.py. Do not regenerate sources concurrently with the atlas importer. The rejected automatic Sera fit is retained as diagnostic evidence; the manual alpha export is authoritative.

## Publication

The development branch codex/pixel-portraits contains older generation history and must not be pushed wholesale. The clean publication branch codex/game-art-animation starts at origin/master (2a6f3d07). Its worktree is tmp/game-art-publication. tools/pixel/prepare_game_publication.py copies the current playable snapshot, required pipeline/source files and selected current art while excluding generation archives and ZIPs. The pre-existing unpublished code is included because the integrated renderer relies on it.

Remote fetch on this pass confirmed origin/master had no incoming changes. Final publication C# build passed with zero warnings/errors, publication --validate and --simulate selftest passed, and publication asset checks passed. All 1,164 Content files and 403 C# files match the reviewed development checkout. Use git log on codex/game-art-animation for the publication commit; verify origin/codex/game-art-animation before resuming. The development checkout retains its local working changes and original archives.

## Remaining work for a later session

1. Fit and import the remaining armor exports (121 of the 141 available armor drafts), checking each against the skeleton rather than treating the source sheets as ready atlases.
2. Fit the enemy gear sheets and creature frames to their runtime animation contracts; preserve separate equipment slots and event timings.
3. Fit additional pixel room exports with measured doorway and floor anchors. Avoid overwriting collisions with guessed geometry.
4. Replace the flat arrival ship and older procedural decorative props, which still clash with the detailed backgrounds. Review occlusion and floor silhouettes before changing prop collision footprints.
5. Investigate the Docks Red Gull story-proof failure separately from rendering.
6. Continue neutral faces/hair only unless the owner requests expressions again.

This document is the continuation checkpoint if usage or a later session interrupts work. Check the current branch, remote and actual files before resuming; do not repeat completed generation or publish the retained draft archives.

## Head and hair follow-up

Named faces now use the actual painted model head silhouette. All fourteen hair variants are fitted on the final atlas pixel grid: zero detected seams or enclosed head/hair holes, with hard pixel alpha. Sera’s residual template jaw trace is removed and the braid fastening connects to the braid. Standing and walking in both directions were reviewed in the actual game. See docs/head-hair-fit.md and docs/art-runtime-review/head-fit-status.json for reproduction and current checks. Continue future art from this fitted head pipeline; keep the original neutral source sheets.
