# Template-based pixel sprite sources

Current brief: `docs/sprites-for-ChatGPT.md`, copied unchanged from the owner's Downloads brief on 26 November 2026. This new task supersedes continuation of batch-2 repaint generation; previous paintings remain preserved separately. The previous repaint queue stopped at59 saved sheets; inventory60 is next if resumed.

Start with the opening cast in section13. The first queue tranche is44 source pictures: two bodies, two neutral face sheets and40 expression sheets for the20 creation presets. This is not the complete brief inventory. After this tranche, add the260 layered portrait expressions, hair1/2, P0 outfits and gear sheets, humanoid foes and two opening creatures; then remaining P0/P1/P2. Existing runtime kit stays active until conversion and in-game approval.

Use `python tools/pixel/sprite_sources.py ready`, `save <generated.png>`, and `check`. Inspect the template before generation. One built-in call per picture, full prompt and reference fingerprints retained. No new chats or messages to Claude are authorized merely by the brief's workflow prose.

Pure black is a key background only; no black inside sprites. Bodies/outfits have14-image-pixel blocks; face sheets14, hair7, extras10, capes/weapons8. Source generation approximates the grid; exact grid, palette/key, geometry, cutting and runtime acceptance remain separate pending work. No palette/key cleanup is performed on these source exports; only previously approved size-only normalization is allowed, preserving original generations.

Checkpoint: four sources saved (two bodies, two ten-face libraries). Both body initial attempts failed far-arm shape checks; coordinate-guided revisions now return GOOD from body_parts.py check, with small per-piece corrections still reported. Overlay previews and full check text are retained. This is converter-tolerance compatibility, not exact pixel alignment, palette/grid acceptance or runtime import. Expression jobs reference their specific preset cell in the finished neutral library as identity reference in addition to the original blank template and room colours.

Checkpoint:6 source exports saved. Male preset01 has all13 expressions across sheets A/B; unused seven heads in B remain blank. Body compatibility logs return GOOD after the saved revisions. Full face-sheet check results are retained separately. No source has been imported into the running game.

Checkpoint:8 exports saved; presets face-m01 and face-m02 have all13 expressions. Both neutral face sheets return GOOD from part_sheet.py check. Source dimensions/fingerprints and asset credits pass. All still require palette/grid/key conversion and in-game animation approval. Next: face-m03 expression A.
