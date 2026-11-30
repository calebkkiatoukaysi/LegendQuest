# Batch 2 room source paintings

The 265 prompts are parsed from the supplied batch document. Generation follows the 195 outdoor pictures in story order; characters follow those, then the remaining 70 interior pictures. The helper records dependencies, original exports, prompt text and SHA-256 fingerprints. Every picture uses a separate built-in image-generation call, grouped into uninterrupted working batches where possible.

The deck's 15 source pictures are saved at 1536 × 1024. Its batch-1 pilot exports (`art/pixel-batch-2-rooms/preserved-batch-1/`) and the batch-1 generation files were removed in the 2026-11-30 clean-up; their fingerprints remain in docs/pixel-art-batch-1/generation.json. New room sources replace only the requested source paths, not runtime content.

These are source drafts. The key-colour report found near-magenta rather than exact #FF00FF in generated cutouts. Exact keying, flat palette/grid conversion, pixel registration, panel overlap and composite reconstruction require review before import. The sky bands also retain tonal variation. No acceptance or runtime integration is implied by the file/fingerprint check. Foreground dimensions and door clearance need the final registration pass.

Use `tools/pixel/room_sources.py plan`, `ready`, `save`, `review <zone/room>` and `check`. `progress.json` records the next picture. Original game panels remain untouched in `art/rooms/generated/`.

Checkpoint: 30/265 room source pictures saved and reviewed through Saltwind Harbourside. Its distance layers were corrected to restore missing ships and harbour structures and retain panel-specific positions. The third sky's added sun was removed, and the fishing boat appears only in its distance layer. Earlier attempts remain archived. Next: Fish Market panel 1.

Checkpoint: 45/265 saved and reviewed through Fish Market. Corrected panel 1 water depth to fill extraction gaps; retained the panel-specific Sunspire positions in panels 2 and 3; moved panel 3 foreground lamp to the left to clear the staircase. File, dimension and fingerprint checks passed. Next: Saltwind Pier.

Checkpoint: 50/265 saved and reviewed through Saltwind Pier. Its foreground bollard was shifted to the central berth to clear the warehouse doors. Next: Questeria Gate Plaza.

Checkpoint: 65/265 saved and reviewed through Gate Plaza. Removed spire ornament from first sky, extended distance water behind the gate, and narrowed foreground planters to clear doors and the festival arch. The third distance layer retains an arch-shaped patch of the festival view: its edges and fill behind the arch still need registration/parallax review. Exact key colour and palette remain pending as above. Next: Festival Square.

Checkpoint: 80/265 saved and reviewed through Festival Square. Extended city/terrain behind removed near objects; connected castle bases, corrected panel 3 castle positions, and moved foreground topiaries to clear stairs and gates. All 80 current exports passed file/dimension/fingerprint checks. Pixel registration, exact keying and composite acceptance remain pending. Next: Lantern Market.

Checkpoint: 95/265 saved and reviewed through Lantern Market. Removed spire ornament from first sky; continued distant city below the skyline; restored forge smoke to panel 2 middle ground; moved/shrank planter and moved final lamp to clear doors. All 95 exports passed file/dimension/fingerprint checks. Exact magenta, palette, registration and runtime import remain pending. Next: Sunspire Steps.

Checkpoint: 100/265 saved and reviewed through Sunspire Steps. Extended far fill; restored near green foliage in middle ground; narrowed foreground pillar to clear chapel stairs, removed its added banner, and reduced the plain topiary below the quarter-height limit. File/dimension/fingerprint and asset-credit checks passed. Next: Questeria Thornbridge Gate.

Checkpoint: 105/265 saved and reviewed through Questeria Thornbridge Gate. Kept the camp/bridge/river through the arch in the far layer, restored continuous far fill to the street line, and kept foreground lamp clear of entrances. Next: Old Road Farmland.

Checkpoint: 120/265 saved and reviewed through Old Road Farmland. Kept sun only in panel 1 sky; separated windmill sails/vane, distant village/castle/aqueduct/waterfall and near bridge/stream into their intended layers. Extended distant fields behind removed near scenery in panels 1 and 2. File/dimension/fingerprint and asset-credit checks passed. Exact keying, grid/palette, registration and runtime import remain pending. Next: Old Road Fork.

Checkpoint: 135/265 saved and reviewed through Old Road Fork. Narrowed all foreground trunks/rocks and corrected panel 1 bases to the bottom edge; extended panel 2 far coverage and retained panel 3 watchtower, bridge and second village. Panel 1 far hill skyline still sits lower than the full redraw despite a targeted generator correction; resolve during registration/composite review. All file/dimension/fingerprint and asset-credit checks passed; exact keying, palette/grid and runtime integration remain pending. Next: Mirewood Edge.

Checkpoint: 150/265 saved and reviewed through Mirewood Edge. Retained panel-specific distant settlements, bridges and waterfalls; near pale trees, fungi and violet ground mist stay in the middle layers. Reduced oversized foreground reeds and boulder. Distance landmarks drift vertically in the extracted layers, and final boulder has a small bottom margin: fix these during registration/composite review before import. Generated skies also retain gradients despite the flat-band request. All file/dimension/fingerprint and asset-credit checks passed; exact keying, grid/palette and runtime import remain pending. Next: Deep Mirewood.

Checkpoint: 165/265 saved and reviewed through Deep Mirewood. Kept the bridge/near stream in the first middle layer and the complete mine compounds in the next two; distance layers retain panel-specific spires, aqueducts, waterfall and far houses. Narrowed foreground trunks and moved mine-overlapping trunks beside the entrances. Panel 2 foreground trunks have small top margins; local near-root mist was reduced by extraction, so restore/check these in final registration/composite review. All file/dimension/fingerprint and asset-credit checks passed. Exact keying, grid/palette, registration and runtime import remain pending. Next: Mirewood Camp.

Checkpoint: 170/265 saved and reviewed through Mirewood Camp. Kept moon/stars in sky, ruins/hills in distance, and complete campsite/fire/lanterns/weapon rack in middle ground. Extended far woods behind tents and narrowed foreground trunks, shifting the middle one clear of the fire and tent entrance. File/dimension/fingerprint and asset-credit checks passed. Exact keying, grid/palette, registration and runtime import remain pending. Next: Thornbridge Camp Gate.

Checkpoint: 173/265 saved. Camp Gate full redraw, sky and far layer are saved; built-in image generation returned HTTP429 at image174 (middle ground), reporting58730seconds to reset, roughly11:10a.m. Central on26November2026. Next: first extend image173 lower far fill using camp-gate-far-fill-pending.txt, then continue174. No174 output exists. File/dimension/fingerprint and asset-credit checks passed; runtime import remains false.

26 November checkpoint: generation resumed; Camp Gate distant fill extended and its middle/foreground saved, 175/265 images. Narrowed the foreground stake and log pile. File/dimension/fingerprint and asset-credit checks passed; exact keying, palette/grid, registration and runtime import remain pending. Next: Thornbridge Tents.

26 November checkpoint: 190/265 saved through Thornbridge Tents. Kept camp smoke in near layers, actual sun only in first sky, and panel-specific cities in far layers. Extended first distance layer below its initially floating city strip; reduced oversized foreground spear rack and cooking pot. File/dimension/fingerprint and asset-credit checks passed. Exact key colours, grid/palette, registration/panel joins and runtime import remain pending. Next: Thornbridge River Edge.

26 November checkpoint: ALL195 outdoor room source pictures saved; 195/265 rooms total. River Edge keeps castle/far bank/river in far layer and bridge/near trees/bank/path in middle ground. Narrowed its foreground trunks. File/dimension/fingerprint and asset-credit checks passed. Exact key colours, palette/grid, registration/compositing/panel joins remain pending; no runtime import. Next per brief: 204 character repaints, then70 interior room pictures.
