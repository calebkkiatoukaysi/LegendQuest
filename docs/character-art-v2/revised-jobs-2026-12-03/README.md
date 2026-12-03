# LegendQuest revised art jobs — 2026-12-03

65 revised jobs: two game-resolution face canvases, twelve hair recolour corrections, forty-eight freshly generated hairstyle edits, and three hide-outfit hand repairs.

The revised job prompts are archived verbatim in selected-prompts.json. Built-in image_gen was used for each fresh hairstyle, followed by the exact pixel cleanup the user authorized. The two tiny face canvases and palette-only corrections use deterministic pixel editing. No API/CLI fallback was used.

Fresh hairstyle artwork is made for the actual target person. No hair, head, face, neck, ears, bust or clothes from another portrait are pasted into these final sheets. The generic Kael style reference caused two rejected horn/hood attempts; those jobs were repeated with the actual target and grid references. Only the selected latest design is included here.

Final portrait compositing is limited to the old/new hair regions, hair-edge cleanup and areas newly revealed by removing old hair. Existing near-green background pixels are also normalized to pure #00FF00, including the three blank cells. Visible non-hair pixels outside the recorded edit regions remain exact to the revised 1024-square reference, preserving the actual person's face, clothes, shoulder position and cell layout. Newly revealed skin and clothing use this person's adjacent existing colours. The game-size face canvases use exact aligned 8×8 blocks, with head silhouettes, ears, necks, clothes, weapons and non-face background unchanged. The down pose remains unchanged.

Hide hands use explicitly reviewed hand locations rather than component-size guesses; the named failed fight cells 4/5 and bow cell 3 are included. Identified hand skin is quantized to the four required colours, plum outlines retained, and disconnected green badge fragments removed.

Validation proves exported dimensions, hashes and the recorded pixel invariants. Palette checks cover the recorded masks; they are not independent semantic proof that every hair/skin pixel has been classified perfectly. Per-sheet status and remaining concerns are recorded in selected-progress.json. These exports are not automatically runtime-integrated. Existing accepted source sheets and unrelated gameplay changes are preserved.

The delivery directory and main ZIP retain each original job's tools/source/pixel/sprites-v2/... path for import. Masks, prompts, comparisons and validation are included as separate review material. Rejected design studies are excluded from the delivery ZIP. The attachment documents supplied the artwork specifications; their publication instructions were not treated as a new external action request.
