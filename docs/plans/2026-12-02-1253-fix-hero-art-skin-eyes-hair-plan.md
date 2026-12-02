---
title: Hero Art Skin, Eyes and Hair Fixes - Plan
type: fix
date: 2026-12-02
artifact_contract: ce-unified-plan/v1
product_contract_source: ce-plan-bootstrap
execution: code
---

# Hero Art Skin, Eyes and Hair Fixes - Plan

## Goal Capsule

- **Objective:** A player who picks any skin colour, eye colour and hairstyle sees them on their hero in every armour look and class sprite, with the face showing, using the ChatGPT art already delivered.
- **Means:** Fix the cutter so eyes survive and each look's own skin is snapped to the fixed tones (KTD1, KTD2, KTD3), and have the game keep hair off the face (KTD5).
- **Authority:** This plan's Requirements win on behaviour. The gear contract (`docs/plans/gear-contract.md`) and the gear plan (`docs/plans/2026-12-01-1510-feat-wearable-gear-and-townsfolk-plan.md`) still hold for everything this plan doesn't change.
- **Execution profile:** Commits on `feature/gear` in the worktree `C:/lq/gear`, as the repo owner with no co-author lines. No push or pull request unless the owner asks.
- **Stop conditions:** Stop and report if a fix would need new pixels painted rather than ChatGPT's moved, recoloured or dropped (R6). Also stop if re-cutting the class heroes changes how they look beyond the eyes and the slight head-box shift.
- **Who finishes:** The implementing agent lands U1 to U6. The owner checks the proof pages before the looks count as accepted.

---

## Product Contract

### Summary

Fix three faults on our side so the 14 held-back armour looks can ship from ChatGPT's current art:
- The cutter keeps the eye pixels.
- The cutter snaps each look's slightly-off skin to the four fixed tones, but only on skin joined to the head or hands.
- The game never draws hair over the face.

Then re-cut the class heroes, hair and looks, and ship each look that passes a committed audit. ChatGPT's queued redo shrinks to whatever still fails.

### Problem Frame

The game recolours a hero's skin and eyes by swapping exact colours: the four fixed skin tones and the iris blue `#3C78D2`. It then lays the player's hairstyle on the head, lined up by the head box's top middle. On 2026-12-02 three faults turned up when ChatGPT's gear art was cut:

- **Eyes.** The cutter marks eye pixels inside a picture-scale head box. On male sheets that box lands on the chest or hands, so it marks nothing. When it does mark them, shrinking to texels drops most of them, because the iris blue isn't dark and loses the 2x2 majority vote. The hero fighter already in the game has eyes on 2 of 16 frames, and the male looks on 0 to 4 of 8.
- **Skin.** The 10 male looks are a warmer peach, about 35 to 40 colour steps off the fixed tones, just past the cutter's limit of 30. The leather, robe, hide and clothes female looks are only about half exact. Their heroes don't take the player's skin colour.
- **Hair.** The male look heads are smaller and face the viewer more than the bard hero the hairstyles were cut on. Long hair falls across their faces.

The six female looks that pass shipped in `523b4962`. The other 14 are held back, and a ChatGPT redo of 51 jobs is queued in the Downloads bundle.

### Requirements

**Eyes**
- R1. A hero's eyes take the player's eye colour on every frame where the eyes are visible, on class sprites and armour looks.

**Skin**
- R2. A hero in any armour look takes the player's skin colour on the face, ears, neck and hands.
- R3. Leather, fur, trim, boots and everything else that isn't skin never take the skin colour.

**Hair**
- R4. The player's hairstyle never covers the face below the brow on any look or class sprite. The fringe and the hair round the back and sides stay.

**Shipping**
- R5. A look ships only when it passes the committed audit (KTD7). Failing looks stay held back for ChatGPT's redo, and the audit isn't loosened to let them through.
- R6. Only ChatGPT's pixels ship. A fix may move, recolour or drop them, but never paint new ones.
- R7. ChatGPT's queued redo shrinks to the looks that still fail after these fixes, plus the jobs these fixes don't touch (helmet colours, the braid portrait part).

### Key Decisions

- **Only ChatGPT's art ships.** (session-settled: user-directed — chosen over keeping Claude- or Gemini-made art: the owner set the placeholder rule on 2026-11-30.) Governs R6.
- **A look that still fails stays held back.** The audit isn't relaxed to ship it. (session-settled: user-approved — chosen over loosening the thresholds: proposed in the scoping summary and confirmed.) Governs R5.

### Success Criteria

- Most of the 14 held-back looks pass the audit and ship. The People proof pages show their faces, eyes in the chosen colour and skin in the chosen colour under long and short hair.
- The class heroes on the proof's heroes page look as before, except that their eyes now take the chosen colour.

### Scope Boundaries

- No resizing the hairstyles to each head. A probe showed long hair still covers front-facing faces after resizing.
- No per-look hair cuts. ChatGPT painted hair only on the one template head.
- No change to the townsfolk or cast sheets, which aren't recoloured.
- The iron helm's pink tint, the leather cap reading as hair and the 1536 x 1024 braid portrait part stay with ChatGPT's redo.
- No guard against hair covering the face on helmets. Helmets are painted with the face clear, and the proof showed none covering it.

---

## Planning Contract

### Key Technical Decisions

- KTD1. **Find eyes by what they look like, not inside a head box.** At picture scale, an iris is a small blue patch: blue well above red and green, a few to a few hundred pixels, mostly ringed by skin-coloured or dark pixels. That ring is what tells eyes from blue gems on armour and from blue robes. This replaces the head-box limit in `hero_marks`, because the picture-scale head box is the part that misfires.
- KTD2. **Eye pixels win the shrink.** In `pixelate`, a 2x2 cell holding a marked eye pixel keeps the eye colour, as fixed skin marks already do. `clean_iris` still removes eye colour outside the head boxes afterwards.
- KTD3. **Snap each look's own skin, only where it joins the head or hands.** This runs after shrinking, in texel space, where head boxes, grips and off-hand points are already known:
  1. Learn the look's skin colours from palette colours inside the head boxes that have skin hue, and group them into four by lightness.
  2. Swap them for the four fixed tones by rank, only inside skin regions. A region grows from seeds through connected pixels in the learned colours, and stops at the one-pixel outline and at any other colour. So it takes in the neck, ears and any bare arm joined to a seed, but not leather the outline separates.
  3. The seeds are the head box, the grip point, and the off-hand point, which sits on the forearm. Learned-colour patches joined to no seed stay as they are.

  A wider global tolerance was rejected because tan leather becomes skin. A whole-figure colour match was rejected because the probe showed leather highlights, fur, trim and boots caught. Sheets already in the exact tones (class heroes, the six shipped looks) pass through unchanged.
- KTD4. **Head boxes prefer exact skin once it exists.** After snapping, find the head boxes again from exact-tone pixels where a frame has enough. This keeps tan fur collars (hide looks) from widening the box and sliding the hair off the head.
- KTD5. **The game keeps hair off the face.** When building a hero sheet, `PeopleArt` notes which pixels are fixed skin tones or the fixed eye colour before recolouring. `LayHead` then skips hair pixels that land on those pixels inside the face zone, so the eyes stay visible too. The face zone is the front part of the head box (the right side, since sheets face right), from the brow down to the bottom of the head box. The brow is just above the eye row when the frame has eyes, otherwise a set fraction of the head box height. This applies to hair only, on every hero sheet. Resizing hair was rejected, as Scope Boundaries says.
- KTD6. **Re-cut in dependency order.**
  1. The 32 hero class sheets, for the eyes and the new head finder.
  2. The hair template's head boxes in `hero-head-<base>.json`, refreshed from the template hero's new cut so hair and heroes line up again. The template pictures ChatGPT painted on stay untouched.
  3. The hair layers.
  4. All 20 looks.
- KTD7. **The audit is a committed tool.** `tools/pixel/check_looks.py` reports each cut look and fails it on any of these:
  - exact skin under 80% of the head's skin pixels,
  - eyes on fewer than 6 of the 8 walking frames,
  - learned-skin patches of more than a few texels left unsnapped, such as a missed hand or arm,
  - a talk-frame badge jump.

  It also writes a contact sheet of heads for the owner to eyeball. The 80% bar sits just under the six shipped looks (82 to 95%).

### High-Level Technical Design

Where each fix sits in the cut and in the game:

```mermaid
flowchart TB
  A[ChatGPT sheet] --> B[hero_marks: skin marks + eyes by shape KTD1]
  B --> C[place + pixelate: eye pixels win the shrink KTD2]
  C --> D[frame_heads: shape-matched head boxes]
  D --> E[snap learned skin in head + hand regions KTD3]
  E --> F[frame_heads again, exact skin preferred KTD4]
  F --> G[clean_iris + people.json]
  G --> H[game Compose: note skin pixels]
  H --> I[Recolour skin + eyes]
  I --> J[LayHead: hair skips face zone over skin KTD5]
```

### Sequencing

U1 and U2 change the cutter. U3 changes the game and is independent of them. U4 needs U1 and U2 to report meaningfully. U5 needs U1 to U4. U6 needs U5.

---

## Implementation Units

### U1. Keep the eyes through the cut

- **Goal:** Eye pixels found and kept on every frame where the eyes show.
- **Requirements:** R1, R6
- **Dependencies:** none
- **Files:** `tools/pixel/cut_character.py` (`hero_marks`, `pixelate`), `tools/pixel/check_gear_cut.py`
- **Approach:**
  1. Replace the head-box region in `hero_marks` with the KTD1 shape test.
  2. Give marked eye pixels priority in the `pixelate` majority, per KTD2.
  3. Keep `clean_iris` as the last guard.
- **Patterns to follow:** fixed skin marks already override the majority in `pixelate`. The ring test can reuse `ndi.binary_dilation`, as `find_markers` does.
- **Test scenarios:**
  - A made-up hero with 8 x 8 pixel blue irises in a skin face keeps eye-colour texels in every frame.
  - A blue gem on the chest, ringed by leather, is not marked.
  - A blue robe is not marked.
  - A hero whose picture-scale head box would land on a raised fist still keeps its eyes.
- **Verification:** `check_gear_cut.py` passes. A dry cut of `hero-fighter-male` and `look-chain-male` has eye texels on at least 6 of 8 walking frames.

### U2. Snap each look's skin to the fixed tones

- **Goal:** Male and off-tone female looks recolour on all their skin, and nothing else does.
- **Requirements:** R2, R3, R6
- **Dependencies:** U1, which shares `pixelate` and the head boxes.
- **Files:** `tools/pixel/cut_character.py` (`cut_look`, `frame_heads`), `tools/pixel/check_gear_cut.py`
- **Approach:**
  1. After `frame_heads` in `cut_look`, learn the skin colours and snap them inside the skin regions, per KTD3.
  2. Find the head boxes again, preferring exact skin (KTD4).
  3. Then run `clean_iris`.
- **Patterns to follow:** `frame_heads` and the template matcher for regions. `without_specks` and `biggest` for patch handling.
- **Test scenarios:**
  - A made-up look with skin painted in a warmer peach (four shades) and tan leather of similar lightness on the body. Its head and hands come out in the exact fixed tones, and no leather pixel does.
  - A look already in the exact tones comes out pixel-identical to the cut before this change.
  - On a talk frame with no rod, the off hand is still snapped through its badge seed.
  - A bare forearm joined to a snapped hand is snapped too, while a tan bracer next to it, separated by the outline, is not.
  - A hide look's tan fur collar is not snapped, and its head box keeps the head's width.
- **Verification:** `check_gear_cut.py` passes. A dry cut of all 20 looks gives 80% or more exact skin on the head for the male looks, and shows no skin tone on armour in the contact sheet.

### U3. Keep hair off the face in the game

- **Goal:** Long and short hairstyles never hide the face.
- **Requirements:** R4
- **Dependencies:** none. It reads eye rows when they exist, so it gets better after U1.
- **Files:** `Characters/People/PeopleArt.cs` (`Compose`, `LayHead`), `Characters/People/PeopleSelfTests.cs`, and a new `Characters/People/PeopleSelfTests.Hair.cs` partial if it keeps the main file readable.
- **Approach:**
  1. In `Compose`, record a face mask from the fixed skin tones and the fixed eye colour before `Recolour` runs.
  2. Pass the mask and the frame's head box to `LayHead` for hair layers only.
  3. Skip hair pixels in the face zone over masked pixels (KTD5).
- **Patterns to follow:** the existing `LayHead` top-middle alignment. The selftest fixtures `Hero(...)`, `Build(...)` and `circlet-on-hair`.
- **Test scenarios:**
  - A fixture frame whose hair layer covers the lower front of the head over skin: those pixels are not drawn, and the skin shows in the recoloured colour.
  - A hair pixel over an eye pixel in the face zone is not drawn, and the eye shows in the player's eye colour.
  - Hair over the brow (the fringe) is drawn.
  - Hair over the back of the head and over non-skin pixels below the head (collar, shoulder) is drawn.
  - A helmet layer over the same pixels is drawn unchanged.
  - A sheet with no fixed skin tones (a townsperson) is unchanged.
- **Verification:** the selftest passes. On the proof's heroes and gear pages the faces show under long hair.

### U4. Commit the look audit

- **Goal:** A repeatable pass or fail for every cut look, so shipping isn't by eye alone.
- **Requirements:** R5
- **Dependencies:** U1, U2
- **Files:** `tools/pixel/check_looks.py` (new). It's registered wherever `tools/check_assets.py` lists scripts, if it needs that.
- **Approach:** Read `Content/People/v2/people.json` and each look strip (or a dry-cut folder). Measure the KTD7 checks per look. Print one line per look and exit non-zero when any listed look fails. Write the head contact sheet to a path given on the command line.
- **Patterns to follow:** the session's audit script, which is the starting point. The output style of `check_gear_cut.py`.
- **Test scenarios:**
  - The six shipped female looks pass.
  - A held-back male look cut before U2 fails on exact skin and names it.
  - A look with a talk-frame badge 30 texels from its walking frames fails on that check.
  - A look whose hand stayed in its learned colour, unsnapped, fails on the unsnapped-skin check.
- **Verification:** run against the current content: six pass, nothing else listed.

### U5. Re-cut the heroes, hair and looks, and ship what passes

- **Goal:** The fixes reach the game, and every look that passes the audit ships.
- **Requirements:** R1, R2, R4, R5
- **Dependencies:** U1, U2, U3, U4
- **Files:**
  - `Content/People/v2/` (hero, hair and look strips, `people.json`)
  - `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.json`
  - `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.json`
  - `Content/Content.mgcb`
  - `ASSETS.md`
- **Approach:**
  1. Re-cut in KTD6 order.
  2. Run the audit on all 20 looks.
  3. Keep the strips and entries of the looks that pass. Remove the rest from the game, as `523b4962` did.
- **Execution note:** Compare the proof's heroes page before and after the class re-cut. The only differences should be eyes and at most a one-pixel hair shift.
- **Test expectation:** none beyond U1 to U4. This unit is content regeneration, proved by their checks plus the gates in the Verification Contract.
- **Verification:**
  - The audit passes for every look in `people.json`.
  - `--validate` lists only the looks still held back.
  - The selftest and the asset check pass.
  - The People proof pages show faces, eyes and skin recolouring on the newly shipped looks.

### U6. Shrink ChatGPT's redo to what still fails

- **Goal:** ChatGPT only repaints what our fixes couldn't save.
- **Requirements:** R7
- **Dependencies:** U5
- **Files:** the Downloads bundle `LegendQuest-character-art/progress.json` and `START-HERE.md`, which are outside the repo.
- **Approach:** Mark the redo jobs of every look that shipped in U5 as `done`, and keep the rest `todo` with their notes. Rewrite the fix-up instruction's counts and list to match. Keep the helmet and braid jobs.
- **Test expectation:** none, since it's bundle bookkeeping. Check it by counting `todo` jobs against the looks still held back.
- **Verification:** every `todo` job in the bundle maps to a look still out of the game, or to a helmet or the braid part.

---

## Verification Contract

| Gate | Command or check | Proves |
|---|---|---|
| Cutter tests | `python tools/pixel/check_gear_cut.py` | U1, U2 scenarios on made-up pictures |
| Look audit | `python tools/pixel/check_looks.py` | R5 for every shipped look (U4, U5) |
| Asset bookkeeping | `python tools/check_assets.py` | `ASSETS.md`, `Content.mgcb` and files agree after the re-cut |
| Brief up to date | `python tools/pixel/sprites_v2_prompts.py --check` | the ChatGPT brief still matches its generator |
| Build | `dotnet build` with the toolchain in `C:/Users/Owner/AppData/Local/Microsoft/dotnet` | U3 compiles |
| Selftest | `bin/Debug/net9.0/LegendQuest.exe --simulate selftest` | U3 scenarios and the existing hero-gear checks |
| Validate | `bin/Debug/net9.0/LegendQuest.exe --validate` | content loads; only held-back looks listed |
| Proof (visual) | `bin/Debug/net9.0/LegendQuest.exe --proof <dir> People` | faces, eyes and skin on the heroes and gear pages |

Python runs with `C:/Users/Owner/AppData/Local/Programs/Python/Python312/python.exe`.

---

## Definition of Done

- U1 to U6 meet their Verification lines, and every gate in the Verification Contract passes.
- Every look in `people.json` passes the audit. The looks that don't pass are out of the game and still queued for ChatGPT.
- The owner has seen the People proof pages.
- No leftover experiment code, such as abandoned skin-matching attempts or debug dumps, remains in the diff. Scratch probes stay in the session scratchpad.

---

## Appendix

### Risks

| Risk | Mitigation |
|---|---|
| Hand seeds miss a hand on a frame with no rod and no visible badge, so one hand stays light-skinned | The audit's unsnapped-skin check catches it, and the look stays held. |
| Region growth leaks into leather drawn in a learned skin colour with no outline between them | The head contact sheet and the proof pages show it. The owner rejects a look that leaks, and it stays held. |
| Learned skin colours include lips or brow shades | Group only skin-hued palette colours by lightness, and drop the darkest outliers before ranking. |
| Re-cutting the class heroes shifts their hair | Refresh the template head boxes from the same cut (KTD6), and compare the heroes proof page before and after. |
| The face zone hides hair strands meant to fall over a cheek on class sprites | Accepted: the owner flagged faces hidden by hair as the bigger fault. The heroes proof page shows the result. |

### Sources

- Probe results on 2026-12-02, in the session scratchpad (machine-local, best effort; a missing file is no blocker):
  - Picture-scale head boxes land on hands for `look-chain-male`, and the hero fighter loses 335 of 337 marked eye pixels on one frame.
  - Learned head colours also catch leather, trim and fur when matched over the whole figure (`fix/learned.png`).
  - Resized hair still covers front-facing faces (`fix/hairfit.png`).
  - Skipping hair over face skin shows every male look's face (`fix/faceclear.png`).
- The session audit of all 20 looks gives head size, exact-skin share, eyes and talk-badge numbers per look (`fix/audit.py`).
- Code: `tools/pixel/cut_character.py` (`hero_marks`, `skin_marks`, `pixelate`, `frame_heads`, `clean_iris`, `cut_look`, `cut_hair`), `Characters/People/PeopleArt.cs` (`Compose`, `Recolour`, `LayHead`).
