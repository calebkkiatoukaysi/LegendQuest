# Gear and leather hero source-art checkpoint

Seven new source sheets were attempted on 2026-12-01 using the built-in image generator, referencing the existing Kael portrait and, for hero sheets, the male head template and leather armour art. Combat sheets also reference the selected movement sheet. These are review drafts, not accepted production sprites.

The input is `C:/Users/Owner/Downloads/LegendQuest-character-art/`. Its refreshed manifest contains 414 jobs: 206 prior needs-review sheets and 208 unattempted jobs at the start of this work. This batch attempted the first seven new priority-1 jobs. There are now 213 needs-review jobs and 201 unattempted jobs against that manifest. No sheet passes every production check.

## Saved sheets

All paths below are relative to the repository root.

| Source | Contents | Result |
| --- | --- | --- |
| `tools/source/pixel/sprites-v2/weapons/weapons-1.png` | Dagger, short sword, longsword, rapier | Review: wrong canvas and piece scale, impure colours |
| `tools/source/pixel/sprites-v2/weapons/weapons-2.png` | Scimitar, axe, greatsword, warhammer | Review: wrong canvas and piece scale, impure colours, cell boundary |
| `tools/source/pixel/sprites-v2/weapons/weapons-3.png` | Mace, staff, spear, bow | Review: wrong canvas and piece scale, off-centre staff marker, impure colours |
| `tools/source/pixel/sprites-v2/weapons/weapons-4.png` | Crossbow, round shield, heater shield | Review: wrong canvas and piece scale, marker outline and impure colours |
| `tools/source/pixel/sprites-v2/looks/look-leather-male.moves.png` | Eight movement/idle/talk poses | Correct canvas; review colours, marker dimensions, talk arm and repeated walk poses |
| `tools/source/pixel/sprites-v2/looks/look-leather-male.fight.png` | Eight melee poses | Correct canvas; improved support-hand placement; review colours, rods and floor alignment |
| `tools/source/pixel/sprites-v2/looks/look-leather-male.fight-bow.png` | Eight bow poses | Correct canvas; corrected drawing-arm markers; review down-cell boundary, badge, bow mechanics and colours |

Every selected image was copied without cropping, resizing or retouching. SHA-256 values, generated attempt filenames, selected attempts, measured dimensions, exact-colour counts and review notes are in `progress.json` in this folder. The same seven records were added to the repository's existing `docs/character-art-v2/progress.json`. The Downloads bundle was only read, so its progress file has not changed; consult this checkpoint before resuming to avoid duplicating these seven jobs.

## Prompts and corrections

The seven `*.prompt.txt` files preserve the original job prompts verbatim. `corrections.json` records the follow-up requests. Each job received three requests in total; weapons-1 had two images returned and one size-correction request rejected by the image service with a violence classification. Other jobs returned all three images.

Repeated size/background corrections did not deliver exact production colours. All weapon sheets returned 1254 x 1254 instead of 1024 x 1024. The hero sheets returned the required 1536 x 1024, but exact cyan, green, skin and background colours still failed. Mechanical acceptance remains unresolved; the remainder of the queue is not complete. Next unattempted manifest job: `helmets--helm-cap-male.moves`.

The first leather look has been attempted and saved, but is not logged as "first look done" because its three sheets have unresolved defects. No runtime import or publication was performed. Existing portraits and unrelated gameplay edits were preserved.
