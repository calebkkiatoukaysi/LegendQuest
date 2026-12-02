# Helmet layer source-art checkpoint

2026-12-01 continuation: twelve new helmet-layer sheets were generated using the built-in image generator. This is the full helmet section of the current brief: leather cap, iron helm and silver circlet, each with male/female movement and fight sheets. Each contains eight placements on the supplied grey-body template. These are source layer drafts, not fully painted character sprites or accepted runtime assets.

All selected images are saved under `tools/source/pixel/sprites-v2/helmets/`, using the manifest filenames. The existing seven gear/leather sheets and their ZIP were preserved.

## Matching the prior art

The previously generated `looks/look-leather-male.moves.png` was attached as the style reference for every sheet. Warm brown leather, brown-plum outlines, restrained cel shading, silver/violet-grey iron and small blue circlet gems follow the established palette. Each new design's first selected sheet was attached to the related sheets to keep its shape, details, outline weight and colours consistent across male/female and movement/fight versions.

The supplied male templates contain peach hand patches while actual heads are grey; the female templates contain irregular peach/grey face masks. Generation prompts explicitly distinguish the actual head silhouettes from misplaced peach hand patches. No supplied templates were edited or replaced.

Targeted corrections rotated the male fight cap with the fallen head, restored female fight cap face masks, and removed invented peach faces from the male movement iron-helm sheet. The final selections and exact requests are recorded in `generation-prompts.json`. Original manifest prompts are separately preserved in the twelve `*.prompt.txt` files.

## Review result

All twelve selected sheets have the required 1536 x 1024 canvas and eight headgear placements. Visual inspection checked design consistency, head placement, fallen-pose rotation and unintended faces/hair. Every sheet remains `needs-review`: the generator repaints/textures some magenta and grey pixels, some edges are soft, and exact template preservation fails. Some female face-mask boundaries are simplified; individual notes are in `progress.json`. Do not interpret a saved sheet as technical acceptance.

Images were saved unchanged, without crop, resize, palette conversion or retouch. `validation.json` records dimensions, exact-colour counts, source/output pixel equality and SHA-256 verification. Per-sheet records are mirrored into the repository's `docs/character-art-v2/progress.json`.

The Downloads bundle was read only and its progress file was not changed. Resume using repository progress plus these checkpoints to avoid repeating saved jobs. Of the refreshed 414 manifest jobs, 225 now have review drafts and 189 remain unattempted. Next unattempted job: `portrait-parts--armour-hero-male-1-1`. The overall queue is incomplete; no runtime import or publication was performed.

Credit: supplied by Caleb Kiatoukaysi, generated in ChatGPT using the built-in image generator.
