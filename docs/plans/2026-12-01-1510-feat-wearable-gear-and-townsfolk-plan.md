---
title: Wearable Gear and Townsfolk Sprites - Plan
type: feat
date: 2026-12-01
artifact_contract: ce-unified-plan/v1
product_contract_source: ce-plan-bootstrap
execution: code
---

# Wearable Gear and Townsfolk Sprites - Plan

## Goal Capsule

- **Objective:** When the player or the Soul-Bound equips armour, a weapon, a shield or a helmet, they visibly wear and hold it everywhere their sprite appears (rooms, fights, inventory, creation) and their dialogue portrait matches. The towns are full of people again, each with their own ChatGPT sprite.
- **Means:** ChatGPT paints armour looks as whole posed hero sheets with a marker rod in the hand. Weapons, shields and helmets are separate pictures that the game lays on at the marked grip, the same way hair is laid on the head today (KTD1, KTD3).
- **Authority:** Requirements (R-IDs) win on what the player sees. KTDs win on how it's built. Units never override either. The owner's art rules hold throughout: only ChatGPT art ships, anything else stays a grey placeholder, and Claude/Gemini art is never restored.
- **Execution profile:** One feature branch off `feature/workshop`, worked in a worktree under `C:/lq/` (the main OneDrive folder has untracked leftovers that make `tools/check_assets.py` fail). Commits use the owner's identity with short plain messages and no co-author lines. No push or PR unless the owner asks.
- **Who finishes:** Claude builds the jobs, cutters and runtime (U1–U12). ChatGPT paints from the Downloads bundle on its own schedule. Each art delivery is cut with `tools/pixel/cut_character.py` and checked with the proof run before it's committed.
- **Stop conditions:**
  - Stop and ask if a ChatGPT delivery shows the marker approach can't work: no rod in most fight frames, or rods that can't be told apart from the art.
  - Stop and ask if per-frame weapon angles look wrong in the proof for most looks.
  - Don't widen scope to companions, foes, gloves, boots or cloaks.

---

## Product Contract

### Summary

ChatGPT paints 10 armour looks per sex. Each look gets a walking sheet, a fight sheet and a bow sheet. Every weapon but the bow is painted in one hand. ChatGPT also paints 13 weapon shapes, 2 shields, 3 helmets, armour shoulders for the 12 hero portraits, and one unique sprite for every hidden townsperson plus a few new strollers. The game builds the hero's sheet from what they wear. Until the art arrives, everyone keeps their current sprite.

### Problem Frame

Gear changes the numbers but not the picture. The hero is drawn from one ChatGPT sheet per class and sex (`hero-<class>-<base>`) with the class outfit, weapon and effects painted in, so equipping chain mail or a greatsword changes nothing you see. Helmets aren't drawn on the sprite at all, and 9 of the 25 classes have no hero sheet. Loot doesn't feel like loot.

The towns feel empty for a separate reason. Under the placeholder rule, extras with no ChatGPT sprite are hidden (`ExploreScreen.Extra`). Of the 179 people in the room files, 90 rows are hidden (86 distinct NPCs), and 3 more show as grey. Questeria hides 29 people and the docks hide 18.

### Key Decisions

- **Armour looks carry the poses, with no separate bare-body sheet.** (session-settled: user-directed — chosen over a bare body sheet with armour laid on top: the owner wants the armour sheets themselves to do the poses.) Governs R1, R2.
- **Each townsperson gets their own unique sprite.** (session-settled: user-directed — chosen over mixing random clothes, hair and dyes on a shared body: the owner wants NPCs to have their own sprites.) Governs R13, R14.
- **Two painted fight sets per armour look: fight and bow. Every other weapon is painted in one hand; the weapon is a bone pinned to the painted hand, and two-handers get their two-handed grip and swing from it.** (session-settled: user-directed 2026-12-01 — replaces three grip sets (one-hand, two-hand, bow): "all weapons can be held by one hand then the combat animations would support the two grip". Chosen over always one hand and over painting the off hand onto the grip. The bow keeps its own sheet because drawing a bow needs a different arm pose. The body stays one painted figure: the old cut-out skeleton is not brought back.) Governs R2, R3, R5.
- **Portrait armour is painted per hero portrait.** (session-settled: user-directed — chosen over fitting one shoulder layer in code and over leaving portraits alone.) Governs R10.
- **Only the player and the Soul-Bound change looks.** (session-settled: user-approved — chosen over gear on companions too: they keep their dedicated sprites.) Governs R7.
- **Gloves, boots and cloaks aren't drawn; a helm replaces the hair.** (session-settled: user-approved — chosen over drawing every slot: at 98 art pixels they'd be a few pixels.) Governs R4, R9.

### Requirements

**Armour and grips**

- R1. Each Body item shows as its armour look: padded, leather, studded, hide, chain shirt, scale, chain, plate, robes, plus travelling clothes for no armour or `travelling-clothes`.
- R2. Each look has its own walking poses plus two fight pose sets: fight (every weapon but the bow, in one hand, with a shield or off-hand arm) and bow.
- R3. Bows use the bow set; everything else, and an empty hand, uses the fight set. A greatsword, staff, spear or crossbow with nothing in the off hand is held in both hands where the painted off hand comes close (wind-up, strike, special), and swings two-handed in fights (KTD14).

**Weapons, shields, helmets**

- R4. The main-hand weapon shows in the hand on every frame where the hero holds it, pointing the way the pose holds it. It's hidden on the down frame.
- R5. Bows have their own animation: ready, draw, full draw (aim), loose and volley. The loose frame lines up with the moment the arrow leaves.
- R6. A shield or a light off-hand weapon shows on the off arm, behind the body when the pose turns that arm away.
- R7. Only the player and the Soul-Bound are built from gear. Companions, cast and foes keep their own sheets.
- R8. Magic items reuse their shape's picture (Sunsteel Blade uses the longsword, Thornwood Bow the bow, Ember Dagger the dagger).
- R9. A leather cap or iron helm replaces the hair on the sprite. A circlet sits on the hair. "Hide helm" in creation still hides it.

**Portraits**

- R10. The dialogue portrait's shoulders show the worn armour look, on all 12 hero portraits and every expression.
- R11. A worn helmet shows on the portrait, including the leather cap.

**Fallback and safety**

- R12. While a look or grip isn't painted yet, the hero falls back without ever showing two weapons. Fallback order: the nearest painted look for that sex, then the class sheet with no gear laid on, then today's figure.

**Townsfolk**

- R13. Every hidden NPC id in the room files gets its own ChatGPT sprite. People who wander or patrol get the 8-frame walking sheet, and people who stand get the 4-frame standing sheet.
- R14. An NPC with its own sheet uses it even when its map line names an older shared townsfolk sheet, so the innkeeper and the chandler show their own painted sprites.
- R15. Questeria, the docks and Thornbridge each get a few new strolling townsfolk, with their own sprites and a line or two of chatter.

### Acceptance Examples

- AE1. Covers R1, R3, R4. **Given** a Stoneborn Swordhand in leather with a longsword and a wooden shield, **when** they swap to chain mail and a greatsword in the inventory, **then** the inventory figure and the room sprite show chain mail with the greatsword, held in both hands on the wind-up and strike, the shield goes back in the bag, and the sprite stays Stoneborn height.
- AE2. Covers R5. **Given** a Lodge Ranger with a longbow, **when** they fire `auto-bow-1` (release at 0.35 s), **then** the sprite shows draw, then full draw, then loose from 0.35 s on, and the arrow starts at the painted bow hand.
- AE3. Covers R12. **Given** a Druid in scale mail where only the leather look is painted, **then** the hero shows the leather look with their staff and shield, not the druid class sheet with an extra staff on top.
- AE4. Covers R9, R11. **Given** a hero with tail hair and an iron helm, **when** "hide helm" is off, **then** the sprite shows the helm instead of the hair, and the portrait shows the helm. **When** it's on, both show the hair.
- AE5. Covers R14. **Given** the Gilded Flagon innkeeper (`sheet baker`), **then** she shows `innkeeper.png`, not the baker.

### Success Criteria

- With all art in, every armour × weapon × shield × helmet combination the proof gear grid shows reads cleanly at game zoom: the weapon is in the fist and the shield is on the arm, with no floating or doubled weapons.
- With the NPC art in, no NPC line in the room files is hidden by `Extra()` and none shows grey.

### Scope Boundaries

- Gear looks on companions (Kael, Corra and the rest), cast or foes.
- Gloves, boots and cloaks on the sprite. `HideCape` has no effect on hero sheets.
- Class effects that today's class sheets paint in (the ranger's hawk, the bard's notes, the fighter's swoosh). Classes in the same armour differ only by weapon.
- Dyes or tints for armour and weapons, and new items or balance changes.
- Mix-and-match crowd figures (`PartCatalog.Crowds`). That path stays as it is.
- Considered and not built: rotating weapons on the fly at runtime. Pre-cut rotations look better in pixel art and cost nothing per frame. That changes only if 16 angles prove too coarse in the proof.
- Considered and not built: freeing up the `Made` texture cache with an LRU policy. A cap that drops one member's old sheets is enough (KTD9).

#### Deferred to Follow-Up Work

- Bring the 9 class effects back as particle effects, if the owner misses them.
- The cape slot drawn behind the body, which is already in the pixel-kit polish list.

### Open Questions

- Deferred: the owner's message "plan a way for Claude to effectively…" was cut off. Once its intent is known, it may add a unit, for example Claude reviewing ChatGPT's sheets before cutting. Nothing here depends on it.
- Settled 2026-12-01: every weapon is painted in one hand; two-handers use both hands through the weapon bone (KTD5, KTD14). A versatile weapon follows its kind: a quarterstaff or spear with a free off hand goes through both hands, a longsword stays one-handed.

---

## Planning Contract

### Key Technical Decisions

- KTD1. **A cyan marker rod gives the grip point and angle.** Each armour figure grips a plain rod painted pure cyan `#00FFFF`, held in one hand, and wears a small pure green `#00FF00` badge on the off forearm. The cutter finds them by colour tolerance at source resolution, takes the grip point and angle from the rod's main axis, records the badge centre, then paints both out from the neighbouring colours before pixelating. Skin can't be used to find hands because gloves and gauntlets cover them, and the head finder already misfires. Pink and purple are out because the magenta keyer removes them. A frame with no rod means "nothing in hand". Governs R2, R4, R6. (session-settled: user-directed — the whole-posed look sheets this serves.)
- KTD2. **Each look is one cut strip of 24 frames.** The strip holds 8 walking frames, then the 8-frame fight and bow sets in that order. At runtime the game builds today's 16-frame hero strip from the walking frames plus the fight set for the current grip. `PeopleSheet`, frame indexes and `WalkerSprite.People` stay the same shape. A separate 4-frame bow strip would be read as a townsperson's standing sheet.
- KTD3. **Weapons are pre-rotated at cut time.** ChatGPT paints each weapon once, flat and pointing right, with a cyan dot where the hand grips, several to a picture on magenta. The cutter pixelates each one to its length at hero scale and writes 16 rotations (22.5° steps) using RotSprite-style rotation (upscale, rotate by nearest neighbour, then a majority downsample). It records the grip point for each angle. At runtime the game picks the angle nearest each frame's grip angle. Shields are one picture placed at the badge, with no rotation. This is derived from ChatGPT art, like the existing recolours.
- KTD4. **The bow is painted into the bow fight set.** All three bows share the `weapon-bow` layer, and bow poses only work with the bow in them. The bow fight set's 8 cells are ready, draw, loose, volley, full draw, hurt, down and victory. Full draw takes the block slot (12), since archers never block, so the frame indexes keep their meaning. On walking frames a bow user carries the bow as a weapon layer at the rod.
- KTD5. **The set comes from `WeaponKinds.Of` on the main hand.** Bow uses the bow set; everything else uses the fight set. TwoHand, Polearm, Staff and Crossbow with an empty off-hand slot are flagged `TwoHands`: on any frame where the badge is within 14 texels of the grip, the weapon's angle becomes the line from the badge through the grip, so the handle runs through both fists (`HeroGear.BothHands`). The fight prompt asks ChatGPT to bring the badge hand close below the rod hand on wind-up, strike and special. Crossbows use the fight set with the bow's release timing (wind-up until release, strike after). Governs R3.
- KTD6. **Art is keyed by the existing Layer names.** Looks are `look-<armour>-<base>`, where `<armour>` is the Layer without `armour-` (`leather`, `chain-shirt`, ...). `travelling-clothes` and an empty Body map to `clothes`. Weapons are `weapon-<shape>`, shields `shield-<shape>` and helmets `helm-<kind>-<base>`. New Layer names would break the Paperdoll's startup check, and `WeaponKinds.Of` reads Layer, so Layer strings don't change. Governs R1, R8.
- KTD7. **Gear is baked into the hero texture inside `PeopleArt.Hero()`.** This is the only place the hero sheet is built today. Rooms, fights, the inventory (which draws frames itself) and creation all pick it up with no code in each screen.
  - **Layer order per frame:** off-hand item (when the frame marks it behind, written only where the body is empty), then the body, then hair or helmet, then the main weapon, then the off-hand item (when the frame marks it in front).
  - **Front or behind** is fixed per frame index for each grip set by a table in the cutter, not detected. ChatGPT's poses keep the off arm on the far side.
  - **Stoneborn and Hearthling heroes** are shortened first. Gear goes on after, with grip and badge points moved by the same dropped rows, so weapons never lose rows.
- KTD8. **Helmets get their own cutter.** They're painted on the existing hero-head templates (`hero-hair/templates/hero-head-<base>`) and cut in full colour, not snapped to hair greys. The mask must keep metal greys that `hair_mask` would remove as body grey. They're placed per frame by the head box (top centre), like hair. The two-hand and bow fight frames reuse the helmet's and the hair's fight frames by the same position, so no new hair jobs are needed.
- KTD9. **The cache follows gear.** `PeopleArt.Signature` gains the Body, MainHand and OffHand Layers, and the Head Layer replaces the Head item id. The `Made` key in `Hero()` gains look, grip, weapon, off-hand and helmet. When a member's sheet is rebuilt, their previous texture is disposed unless another key still uses it. The disposal waits until the next frame, because a deferred SpriteBatch may still hold the old texture from earlier in the same frame. Without that, swapping gear in the inventory piles up about 1.3 MB per combination.
- KTD10. **Projectiles and trails read the sheet's anchors.** `WalkerSprite` exposes the current frame's grip point in world space (scaled, mirrored when facing left). `ExploreScreen.CombatCues.CueProjectile` uses it instead of the skeleton's `hand_near` when the walker is drawn from a people sheet. The weapon trail samples the weapon tip (grip plus the shape's length along the grip angle).
- KTD11. **Portrait armour is cut as a below-the-chin layer per hero portrait.** ChatGPT paints one hero portrait four times in a 2×2 picture, each in a different look. The cutter rescales each cell to the 96 grid and lines it up with that portrait's neutral face by matching the head area. It keeps everything below a chin row measured once per portrait, and writes `portrait-armour-<look>-<portrait>`. At runtime it's laid over every expression of that portrait. Re-cutting the whole portrait would bring ChatGPT's repainted faces in. Governs R10.
- KTD12. **NPCs look up their own id first.** `ExploreScreen.ArtFor` tries the NPC's own id when PeopleArt has a sheet for it, before the `sheet X` townsfolk name. `PeopleArt.Aliases` gains `refugee-mother → hedda` and `elara-hooded → elara`. This shows the three painted sheets that never appear today and keeps unique sheets unique. Ids shared across rooms on purpose (`sailor-a` on the docks and the Gull's Wager) stay one person. Governs R13, R14.
- KTD14. **The weapon is a bone on the painted hand.** Its pivot is the frame's grip point and its angle is the frame's grip angle (after KTD5). Today each frame bakes it in at one angle, so a swing jumps from wind-up to strike. U12 draws the main weapon at run time instead, picking among the 16 pre-cut rotations: between two painted frames of a move it turns from the old angle to the new one on the clip's own timing, forward (clockwise when facing right) from wind-up to strike, the short way otherwise. Two-hand clips (`windup-two-hand`, `auto-two-hand-*`) are already slower and wider, so a two-hander swings like one without a painted two-hand sheet. Only the weapon moves this way; the body stays one painted figure. Governs R3, R4.
- KTD13. **The bundle keeps the owner's instructions.** `write_bundle` keeps everything in `START-HERE.md` above a fixed marker line and writes the generated text below it. Re-running `--bundle` today wipes the hand-written "Newest owner instruction" sections, and nobody would notice until ChatGPT ignored them.

### High-Level Technical Design

Art flows from ChatGPT through the cutter into `people.json`, and the game builds the hero from it:

```mermaid
flowchart TB
  B[sprites_v2_prompts.py --bundle<br/>jobs.json + START-HERE.md] --> G[ChatGPT paints in Downloads bundle]
  G --> C[cut_character.py --from bundle]
  C --> L[looks: 24-frame strip + grips, badges, heads]
  C --> W[weapons: 16 rotations + grip per angle]
  C --> H[helmets: per-frame layer + heads]
  C --> P[portrait armour: below-chin layer per hero portrait]
  C --> N[npcs: stand 4 or moves 8]
  L & W & H & N --> J[Content/People/v2 + people.json]
  P --> J
  J --> R[PeopleArt.Hero builds the 16-frame hero strip]
  J --> Q[PlayerPortraits.Compose]
  R --> S[Rooms, fights, inventory, creation]
  Q --> D[Dialogue, HUD, party strip]
```

How `PeopleArt` picks the hero's sheet (R12):

```mermaid
flowchart TB
  A[Hero member] --> B{look painted for Body look + base?}
  B -- yes --> C{bow set painted for a bow?}
  C -- yes --> E[look strip: moves + its set, lay gear]
  C -- no --> F[look strip: moves + fight set, lay gear]
  B -- no --> G{any look painted for base?}
  G -- yes --> H[nearest look, priority order, lay gear]
  G -- no --> I{class sheet hero-class-base?}
  I -- yes --> K[class sheet, helmet only, no weapon or shield layers]
  I -- no --> M[today's parts figure]
```

Fight frame meanings on the composed strip (indexes 8–15). Only the bow set changes what a slot holds:

| Slot | Fight | Bow |
|---|---|---|
| 8 | ready, shield up | ready, arrow nocked |
| 9 | wind-up, off hand close | draw |
| 10 | strike, off hand close | loose |
| 11 | special, off hand close | volley (aimed high) |
| 12 | block | full draw (aim) |
| 13–15 | hurt, down, victory | hurt, down, victory |

Bow timing: before 60% of the release event it shows draw, then full draw until release, then loose. `ready-bow` shows ready. With no release event it falls back to today's mapping.

### Assumptions

- ChatGPT keeps a single cyan rod readable in most frames, as it already keeps the magenta background. The first delivery of one look proves this before the rest are queued (see the U4 execution note).
- 16 weapon angles read well at 98 art pixels.

### Risks & Dependencies

| Risk | Mitigation |
|---|---|
| ChatGPT drifts the rod colour or drops it | Detect by tolerance. Frames with no rod are reported per sheet by the cutter. Queue one look first and review before the rest. |
| Grip angle from a short rod is noisy | Ask for a long rod (about weapon length) in the prompt. Smooth nothing, but report frames whose rod is shorter than a set length. |
| ChatGPT paints the off hand far from the rod on a wind-up or strike, so a two-hander shows in one hand there | The rod's own angle is kept, so it still reads as held. The proof grid shows each frame; re-ask for that sheet if it matters. |
| The off arm is in front on some frames | Front or behind comes from a per-index table that can be changed in one place. The proof grid shows it. |
| Hair and helmets reused from the bard's fight frames don't sit right on bow poses | They're aligned by the head box per frame. If the proof shows bad fits, add hair jobs for those sets (deferred). |
| About 200 new ChatGPT jobs, all needing review (all 206 earlier jobs came back as needs-review) | Order by priority: the looks the most classes start in, then NPCs in the busiest rooms. Everything falls back cleanly until it arrives. |
| Hero portraits painted per look come back with faces changed | Only the area below the chin is kept (KTD11). |

**Dependency:** ChatGPT's art in `C:/Users/Owner/Downloads/LegendQuest-character-art`, published to the `chatgpt` remote's `codex/character-art-v2` branch, then copied by path as before (see `docs/characters-for-ChatGPT.md`).

### Sources

- `Characters/People/PeopleArt.cs` (`Hero`, `Lay`, `Shorten`, `Signature`, `Resolve`)
- `Characters/WalkerSprite.People.cs` (`FightOrMoveFrame`)
- `Characters/People/PlayerPortraits.cs` (`Compose`, `HatOf`)
- `tools/pixel/cut_character.py` (`found`, `place`, `cut_hair`, `frame_heads`, `clean_iris`, `register`)
- `tools/pixel/sprites_v2_prompts.py` (`card`, `write_bundle`)
- `Items/ItemCatalog.cs` (Layer names)
- `Combat/Realtime/WeaponKind.cs`
- `Screens/ExploreScreen.cs` (`Extra`, `ArtFor`)
- `World/Zones/ZoneLoader.cs` (`ReadNpc`)
- Design references for ChatGPT only (front-facing, on black, not usable as sprites): `tools/source/pixel/sprites/armors/*.png`, credited to ChatGPT in `ASSETS.md`. The rig pieces in `tools/source/characters/armors/` were made with Gemini and must not be attached.

---

## Implementation Units

| U-ID | Title | Main files | Depends on |
|---|---|---|---|
| U1 | NPCs use their own sheet first | `Screens/ExploreScreen.cs`, `LegendQuestGame.cs`, `Characters/People/PeopleArt.cs` | none |
| U2 | NPC census and townsfolk jobs | `tools/pixel/npc_census.py`, `tools/pixel/sprites_v2_prompts.py`, `Content/Zones/*.txt` | U1 |
| U3 | Gear jobs in the ChatGPT bundle | `tools/pixel/sprites_v2_prompts.py`, `docs/characters-for-ChatGPT.md` | none |
| U4 | Cut armour looks with grips | `tools/pixel/cut_character.py`, `tools/pixel/check_gear_cut.py` | U3 |
| U5 | Cut weapons and shields | `tools/pixel/cut_weapon.py`, `tools/pixel/cut_character.py` | U3 |
| U6 | Cut helmets | `tools/pixel/cut_character.py` | U3 |
| U7 | Cut portrait armour | `tools/pixel/cut_portrait_parts.py` | U3 |
| U8 | Build the hero from gear | `Characters/People/PeopleArt.cs`, `Characters/People/HeroGear.cs` | U4, U5, U6 |
| U9 | Bow animation, arrow origin, trail | `Characters/WalkerSprite.People.cs`, `Screens/ExploreScreen.CombatCues.cs` | U8 |
| U10 | Portraits follow armour and helmets | `Characters/People/PlayerPortraits.cs` | U7, U8 |
| U11 | Validation and proof gear grid | `Program.cs`, `LegendQuestGame.ProofPeople.cs`, `Characters/People/PeopleSelfTests.cs` | U8, U9, U10 |
| U12 | Weapon swing between frames | `Characters/WalkerSprite.People.cs`, `Characters/People/PeopleArt.cs`, `Characters/People/HeroGear.cs` | U8, U9 |

### U1. NPCs use their own sheet first

- **Goal:** Painted sheets that never show today (innkeeper, chandler, Hedda) appear, and each NPC with its own sheet uses it.
- **Requirements:** R13, R14. KTD12.
- **Dependencies:** none.
- **Files:**
  - `Screens/ExploreScreen.cs` (`ArtFor`)
  - `LegendQuestGame.cs` (`RegisterCrowds`)
  - `Characters/People/PeopleArt.cs` (`Aliases`, a public "has sheet" check)
  - `Characters/People/PeopleSelfTests.cs` (new)
- **Approach:**
  1. In `RegisterCrowds`, also register a crowd figure under the NPC's own id for `sheet X` NPCs, as well as under X. `ImportedArt.Get` only returns a figure for an id that has one, and today these NPCs are registered under X only. Registering both avoids depending on whether PeopleArt has loaded yet.
  2. In `ArtFor`, for a `sheet X` NPC, use the NPC's id when `PeopleArt.Resolve(id)` finds a sheet, otherwise X as now.
  3. Add the two aliases.
  4. `Extra()` needs no change: once the NPC's figure is tagged with a sheet, `Walker.People` is set and it stops hiding them.
- **Patterns to follow:** the existing `Aliases` table and `Resolve` order.
- **Test scenarios** (`PeopleSelfTests`, run by `--simulate selftest`; it catches lookup order, not drawing):
  - An NPC `innkeeper` with `sheet baker` resolves to `innkeeper` when that sheet exists, and `ImportedArt.Get("innkeeper")` returns a figure tagged with it, not null.
  - An NPC `customer` with `sheet trader` and no `customer` sheet resolves to `trader`.
  - `refugee-mother` resolves to `hedda`, and `elara-hooded` to `elara`.
  - `sailor-a` resolves to the same sheet in two rooms.
- **Verification:** in a proof or playthrough of the Gilded Flagon, the innkeeper shows `innkeeper.png`. Elara shows her sprite in the tavern, not a grey one.

### U2. NPC census and townsfolk jobs

- **Goal:** Every hidden NPC id, plus a few new strollers, becomes a ChatGPT job, generated from the room files so the list can't drift.
- **Requirements:** R13, R15.
- **Dependencies:** U1, so ids are counted as they'll resolve.
- **Files:**
  - `tools/pixel/npc_census.py` (new: parses `Content/Zones/*.txt` `npc` lines with the `Extra()` rules)
  - `tools/pixel/sprites_v2_prompts.py` (NPC cards from the census)
  - `tools/pixel/cut_character.py` (`found()` accepts `npcs/<id>.moves.png`)
  - `Content/Zones/questeria.txt`, `Content/Zones/docks.txt`, `Content/Zones/thornbridge.txt` (new strollers)
  - `docs/characters-for-ChatGPT.md` (regenerated)
- **Approach:**
  1. The census lists each hidden id once with its display name, room, `say` lines, and whether it moves (`wander` or patrol in any room).
  2. It skips ids that already have a sheet, `cast` NPCs and creatures.
  3. Movers get a moves card (the 8 walking frames, the same `MOVES` block as characters). Standers get the standing card (`STAND`).
  4. The card describes the person from the name, room and lines, in harbour-town style. It attaches a painted standing NPC (for example `npcs/tomas.stand.png`) as the style reference.
  5. Add about 4 new strolling NPCs to Questeria, 2 to the docks and 2 to Thornbridge, each with its own id, a `look N` line (so it's registered for art under its own id), `wander`, a name and two or three `say` lines in the existing tone. They get jobs like the rest. Until their sprites arrive, `Extra()` hides them.
- **Patterns to follow:** the existing `npcs--<id>.stand` cards and their `card()`/`JOBS` plumbing. The zone line format in `docs` and in existing `npc` lines.
- **Test scenarios** (`npc_census.py --check` prints and asserts against the zone files):
  - The census finds 86 hidden ids before the new strollers. The number moves only when zone files change.
  - `porter` is listed once as a mover, since it walks in one room and stands in another.
  - `sailor-a` is listed once even though it's in two rooms.
  - An id with an existing sheet (`tomas`) is not listed.
- **Verification:** `sprites_v2_prompts.py --check` passes, and the bundle has one NPC job per census id. After a dry cut of one delivered moves sheet into a scratch folder, `people.json` shows 8 frames and the NPC walks in the proof.

### U3. Gear jobs in the ChatGPT bundle

- **Goal:** ChatGPT can paint every gear picture from the bundle on its own, in priority order, without losing the owner's instructions.
- **Requirements:** R1, R2, R4, R5, R6, R9, R10, R11. KTD1, KTD3, KTD4, KTD11, KTD13.
- **Dependencies:** none.
- **Files:**
  - `tools/pixel/sprites_v2_prompts.py`
  - `docs/characters-for-ChatGPT.md` (regenerated)
- **Approach:**
  1. **Look cards:** 10 looks × 2 bases × 3 sheets, each on the usual 4×2 grid and size.
     - Moves, fight and bow.
     - Bald with the four fixed skin tones and blue eyes, as for heroes.
     - No class effects and a generic special pose.
     - The cyan rod and green badge per KTD1.
     - The bow set holds the bow per KTD4.
     - Each card attaches the matching ChatGPT armour reference from `tools/source/pixel/sprites/armors/`, labelled as a design reference only, where one exists.
  2. **Weapon cards:** the 13 shapes and 2 shields, 4 per picture in 2×2 cells on magenta. Each weapon is flat, pointing right, with a cyan grip dot.
  3. **Helmet cards:** the cap, full helm and circlet, painted on `hero-head-<base>` moves and fight templates. They aren't blocked, because the templates exist.
  4. **Portrait armour cards:** each of the 12 hero portraits gets 3 pictures (4 looks each, 2×2, the portrait repeated), 36 pictures in all. One more hats picture adds a `hat-cap` per base for the leather cap.
  5. **Priority:** looks the most classes start in first (leather 12 classes, then chain 4, scale 4, robes 3, hide 2), then clothes, padded, studded, chain shirt and plate. Weapons first, so the first looks can be checked.
  6. **`write_bundle`** keeps `START-HERE.md` above a `<!-- generated below -->` marker (KTD13), and keeps `progress.json` as it does now.
- **Patterns to follow:** existing `card()`, `STYLE`/`AVOID`/`MAGENTA`/`MOVES`/`FIGHT` blocks, the hero card's bald-head paragraph, the hero-hair card's template paragraph, the `outfits-<base>-<n>` quad cards.
- **Test scenarios:**
  - `--check` fails until the doc is regenerated, then passes.
  - A bundle rebuild over a `START-HERE.md` with text above the marker keeps that text unchanged.
  - Look and NPC job ids are unique and follow `<kind>--<id>.<sheet>`.
- **Verification:** the bundle's `jobs.json` lists the new families in priority order. A fresh `--bundle` run into a scratch folder copies every attachment with none missing.

### U4. Cut armour looks with grips

- **Goal:** A delivered look becomes one 24-frame strip with heads, skin, eyes, grips and badges in `people.json`.
- **Requirements:** R1, R2, R4, R6. KTD1, KTD2.
- **Dependencies:** U3 (card names).
- **Files:**
  - `tools/pixel/cut_character.py`
  - `tools/pixel/check_gear_cut.py` (new: synthetic sheets with known rods and badges)
- **Approach:**
  1. Add a `looks` kind with sheets `moves`, `fight` and `fight-bow` to `found()`.
  2. Reuse `read_sheet`, `place` and the hero extras (`skin_marks`, iris, `frame_heads`).
  3. Before `place()`, for each figure find the cyan pixels and the green pixels by tolerance inside its mask.
     - The grip is the rod end nearest the figure's centre.
     - The angle comes from the rod's main axis.
     - The badge is the centre of the green pixels.
  4. Inpaint both, `clean_iris`-style, and map the points to frame texels with the same formula as `cut_hair`.
  5. Write `looks/<id>`: frames 24, sheets present, heads, skin, eyes, `grips` (`[x, y, deg]` or null) and `offhand` (`[x, y, front]` or null). Front comes from a per-index table per set.
  6. A missing fight set leaves its 8 frames empty and its sheet name absent.
  7. Raise a `Problem` when more than 2 holding frames of a sheet have no rod. Down frames and walking talk frames may have none.
- **Execution note:** cut the first delivered look (leather, male) on its own and check it in the proof before the remaining looks are queued. That proves KTD1 on real ChatGPT output.
- **Patterns to follow:** `cut_hair`'s point mapping, `clean_iris`, the missing-cell `Problem`.
- **Test scenarios** (`check_gear_cut.py` builds 1536×1024 sheets with drawn rods at known angles and runs the cut into a scratch folder):
  - A rod at 30° in cell 3 gives a grip within 1 texel of the expected point and an angle within 5°.
  - A cell with no rod gives null.
  - A rod 4 RGB units off pure cyan, as ChatGPT returns colours, is still found.
  - No cyan or green pixels remain in the cut strip.
  - Missing rods in 3 strike-type frames raise a `Problem` naming the sheet.
- **Verification:** `cut_character.py --out <scratch>` on a delivered look prints 24 frames and grip coverage. The strip shows no marker colour.

### U5. Cut weapons and shields

- **Goal:** Each weapon shape becomes a 16-angle strip with a grip point per angle. Each shield becomes one picture with its arm point.
- **Requirements:** R4, R6, R8. KTD3.
- **Dependencies:** U3.
- **Files:**
  - `tools/pixel/cut_weapon.py` (new)
  - `tools/pixel/cut_character.py` (`found()` kind `weapons`, `people.json` `weapons` section)
  - `tools/pixel/check_gear_cut.py`
- **Approach:**
  1. Split each 2×2 picture into cells and key out the magenta.
  2. Find the cyan grip dot and paint it out.
  3. Scale to the shape's length in art pixels from a table in the tool (dagger shortest, spear and staff longest, relative to the 98-pixel hero), then pixelate with the shared palette pass.
  4. Rotate 16 times by the RotSprite-style method, writing `weapon-<shape>.png` (16 cells) and `weapons/<shape>`: cell size, angles, and the grip per angle.
  5. A shield is cut once, centred on its strap.
- **Test scenarios:**
  - A synthetic horizontal bar with its dot at the left gives angle 0 with the grip at the left end. At 90° the grip is at the matching rotated point within 1 texel.
  - Each rotation keeps its pixel count within 15% of the unrotated one, so pieces don't vanish.
  - The longsword comes out within 1 texel of its table length.
- **Verification:** the proof gear grid shows the longsword at all 16 angles beside the hero with no holes or smears.

### U6. Cut helmets

- **Goal:** The cap, full helm and circlet become per-frame layers placed like hair, in full colour.
- **Requirements:** R9. KTD8.
- **Dependencies:** U3.
- **Files:** `tools/pixel/cut_character.py`, `tools/pixel/check_gear_cut.py`
- **Approach:**
  1. Add a `helmets` kind cut after the figures.
  2. Copy `cut_hair`'s per-cell face finding and placement, but keep pixels that differ from the template, including greys near `T_BODY`.
  3. Pixelate with free colours, not `HAIR_GREYS`.
  4. Write `helm-<kind>-<base>.png` and `helms/<id>` with the template's heads, the way hair records them.
  5. Record whether the helmet covers the hair: yes for the cap and the full helm, no for the circlet.
- **Test scenarios:**
  - A synthetic steel-grey helmet on the template comes out with its grey pixels kept. Today's hair mask would drop them.
  - Untouched template pixels around the head are not kept.
- **Verification:** the proof shows the iron helm sitting on the head in all 16 frames of one look.

### U7. Cut portrait armour

- **Goal:** Each hero portrait gets a below-the-chin armour layer for each look.
- **Requirements:** R10. KTD11.
- **Dependencies:** U3.
- **Files:**
  - `tools/pixel/cut_portrait_parts.py`
  - `Content/People/v2/people.json` (`portraits.armour`)
- **Approach:**
  1. Load the picture, accepting a 1254 square or a 1536×1024 return by rescaling or centre-cropping to the 2×2 layout.
  2. Split it into cells and scale each to the 96 grid.
  3. Line each cell up with the portrait's neutral face by the best offset over a small search window.
  4. Keep the rows below the portrait's chin row, measured once from its neutral face and stored in the tool.
  5. Write `portrait-armour-<look>-hero-<base>-<n>.png` and list them in `people.json`.
- **Test scenarios:**
  - A cell shifted by 5 pixels is lined up back to within 1 pixel.
  - A 1536×1024 picture is accepted, not rejected the way the braid job was.
  - No pixels above the chin row end up in the layer.
- **Verification:** the proof shows hero-male-1 in all 13 expressions with the chain look's shoulders and no seam at the chin.

### U8. Build the hero from gear

- **Goal:** `PeopleArt` builds the player's and the Soul-Bound's 16-frame strip from their armour look, grip and gear, with the fallback from R12.
- **Requirements:** R1–R4, R6–R9, R12. KTD2, KTD5, KTD6, KTD7, KTD9.
- **Dependencies:** U4, U5, U6. It works with whatever art is present, including none.
- **Files:**
  - `Characters/People/PeopleArt.cs` (`LoadContent` reads `looks`, `weapons`, `helms`, and `HeroId`, `Hero`, `Signature`, `Shorten`)
  - `Characters/People/HeroGear.cs` (new: the hero's look, grip and layer ids from Equipment, plus fallback choice and layer order)
  - `Characters/People/PeopleSelfTests.cs`
- **Approach:**
  1. `HeroGear` works out the look, grip, weapon, off-hand and helmet from `member.Equipment` and the item Layers (KTD5, KTD6), and applies the fallback chart in the High-Level Technical Design.
  2. `Hero()` slices the walking frames and the grip's fight set into a 16-frame strip, recolours it, and shortens it.
  3. It then lays gear in the KTD7 order using the shortened anchors. Weapons use the nearest angle and their grip offset.
  4. On the class-sheet fallback only the helmet is laid.
  5. `Shorten` returns its dropped rows so anchors and heads can move with them.
  6. Extend `Signature` and the `Made` key, and dispose the texture a member replaces (KTD9).
- **Patterns to follow:** `Hero()`'s existing hair loop (`Lay` with a per-frame offset), `Recolour`, the `Made`/`LastHero` caching.
- **Test scenarios** (`PeopleSelfTests` with small in-memory sheets; it checks the choices and pixel placement, not how it looks):
  - Covers AE1. Leather with a longsword and a shield picks the leather look and the fight set, and lays the longsword at frame 10's grip angle.
  - Swapping to a greatsword keeps the fight set, flags `TwoHands`, and the shield is no longer laid. Where the off hand is within reach the greatsword runs through it; where it's far, the rod's angle stays.
  - Covers AE3. Scale mail with only the leather look painted falls back to leather with gear. It never picks the druid class sheet with a staff layer.
  - A class with no look and no class sheet returns null, so today's figure is drawn.
  - Covers AE4. Iron helm with "hide helm" off lays the helm and skips the hair. With "hide helm" on, it lays the hair.
  - A circlet lays both the hair and the circlet.
  - A Stoneborn hero's grip point moves down by the rows dropped above it, and the weapon's own pixel rows are all present.
  - An off-hand item flagged behind on a frame writes no pixel where the body is opaque.
  - Changing only MainHand changes the `Signature`, and the old texture is disposed.
  - With no `looks` in `people.json`, the result is the same as today's `Hero()`.
- **Verification:** the player's sprite changes in the room, the inventory and creation when gear changes, with no per-screen code.

### U9. Bow animation, arrow origin, trail

- **Goal:** Bow and crossbow users play the bow frames on the release timing. Arrows leave from the painted hand, and the trail follows the painted weapon.
- **Requirements:** R5. KTD4, KTD5, KTD10.
- **Dependencies:** U8.
- **Files:**
  - `Characters/WalkerSprite.People.cs` (`FightOrMoveFrame`, a grip-in-world accessor)
  - `Characters/WalkerSprite.cs` (weapon trail sampling)
  - `Screens/ExploreScreen.CombatCues.cs` (`CueProjectile`)
  - `Characters/People/PeopleSelfTests.cs`
- **Approach:**
  1. When `WeaponKind` is bow and the sheet uses the bow set, map `auto-bow-*`, `draw-bow`, `loose-bow`, `telegraph-bow` and `skill-lodge-ranger-*` on the Release event as in the High-Level Technical Design table.
  2. Crossbows use wind-up until release, then strike.
  3. The sheet tells `WalkerSprite` which set it was built with, so the class-sheet fallback keeps today's mapping.
  4. Add the grip-in-world accessor (KTD10) and use it in `CueProjectile` and in the trail when `People` is set.
- **Test scenarios:**
  - Covers AE2. `auto-bow-1` at 0.10 s shows draw (9), at 0.30 s full draw (12), and at 0.36 s loose (10).
  - `auto-bow-2` (release 0.2) at 0.15 s shows full draw.
  - A crossbow `auto-crossbow-1` shows wind-up before release and strike after.
  - A ranger on the class-sheet fallback keeps today's frames.
  - Facing left mirrors the grip-in-world X about the feet.
- **Verification:** in a proof fight, a ranger's arrow starts at the bow hand on both facings, and the frame shown at release is loose.

### U10. Portraits follow armour and helmets

- **Goal:** The player's portrait shows the worn look's shoulders and the worn helmet.
- **Requirements:** R10, R11. KTD6, KTD11.
- **Dependencies:** U7, U8 (the `Signature`).
- **Files:**
  - `Characters/People/PlayerPortraits.cs` (`Compose`, `HatOf`)
  - `Characters/People/PeopleSelfTests.cs`
- **Approach:**
  1. With a finished hero portrait, lay `portrait-armour-<look>-<portrait>` over every expression when it exists, using the same look fallback as U8.
  2. `HatOf` maps by Layer: `helm-full` to `hat-helm`, `helm-circlet` to `hat-circlet`, `helm-cap` to `hat-cap`. "Hide helm" is still honoured.
  3. The portrait cache already keys on `Signature`, so armour changes redraw it.
- **Test scenarios:**
  - Chain mail on hero-female-3 lays `portrait-armour-chain-hero-female-3`.
  - With no armour layer for that portrait, the portrait looks as it does today.
  - The leather cap picks `hat-cap`, and the iron helm picks `hat-helm`.
  - "Hide helm" on picks no hat.
- **Verification:** in dialogue and on the party strip, the portrait shoulders change with armour in the inventory.

### U11. Validation and proof gear grid

- **Goal:** Missing art and bad anchors are visible before anyone plays, and the owner can judge the gear at game zoom.
- **Requirements:** the Success Criteria, R12.
- **Dependencies:** U8, U9, U10.
- **Files:**
  - `Program.cs` or the existing `LoadAndCheckData` path (a gear coverage report under `--validate`)
  - `LegendQuestGame.ProofPeople.cs` (gear grid)
  - `Characters/People/PeopleSelfTests.cs` (wired into `--simulate selftest`)
- **Approach:**
  1. `--validate` lists which looks, grip sets, weapons, helmets and portrait armour are missing per base, as notes, not failures, since art arrives over time.
  2. It fails only on broken data: a look whose present sets have no grips, or a weapon whose angle count isn't 16.
  3. The proof People stage adds a grid of every painted look, each with a sword and shield, a two-hander, and a bow, then a helmet, then a Stoneborn and a Hearthling. Each is stepped through its fight frames.
- **Test scenarios:**
  - `--validate` with no gear art passes and lists everything as missing.
  - A look entry with a `fight` sheet and all-null grips fails validation, naming the look.
- **Verification:** `--proof <dir> People` writes the grid images. The owner reviews them before each batch of art is committed.

### U12. Weapon swing between frames

- **Goal:** The weapon swings through its arc between painted frames instead of jumping, and two-handers swing two-handed with no two-hand sheet.
- **Requirements:** R3, R4. KTD14.
- **Dependencies:** U8, U9 (the grip-in-world accessor).
- **Files:**
  - `Characters/People/PeopleArt.cs` (a look-built hero sheet leaves the main weapon off the baked texture and keeps its picture and per-frame grips)
  - `Characters/People/HeroGear.cs` (the turn between two angles)
  - `Characters/WalkerSprite.People.cs` (draws the weapon cell after the body, mirrored when facing left)
  - `Characters/People/PeopleSelfTests.cs`
- **Approach:**
  1. Bake the body, hair, helmet and off-hand item as now, but not the main weapon. Keep the weapon's `Picture` on the `PeopleSheet`.
  2. Each draw, find the current painted frame and the clip time since it started. If the previous frame of the same clip held the weapon, turn from its angle to this frame's over the first part of the frame (about a third of the time to the next event, at most 0.1 s). Otherwise snap.
  3. Turn forward (clockwise facing right) from wind-up to strike and special, the short way otherwise. Pick the nearest of the 16 cells each draw, pinned at this frame's grip.
  4. The inventory and creation figures, which draw single frames, use the frame's own angle.
- **Test scenarios:**
  - Wind-up at 225 degrees to strike at 30 degrees passes through 270 and 0 (forward), not 135.
  - Halfway through the turn the cell is the one nearest halfway along that forward path.
  - A frame with no grip draws no weapon, and the next frame snaps.
  - The baked sheet has no main-weapon pixels; the drawn frame has them at the grip.
- **Verification:** in a proof fight, a greatsword wind-up and strike sweep over the head at game zoom, with the handle through both fists on those frames.

---

## Verification Contract

Set PATH and DOTNET_ROOT to `C:/Users/Owner/AppData/Local/Microsoft/dotnet`, and use Python at `C:/Users/Owner/AppData/Local/Programs/Python/Python312/python.exe`, not the Store stub. Run everything in the `C:/lq/` worktree.

| Gate | Command | When |
|---|---|---|
| Build | `dotnet build` | every unit |
| Engine and people self-tests | `LegendQuest --simulate selftest` | U1, U8, U9, U10, U11 |
| Data check | `LegendQuest --validate` | U8, U11, after every art cut |
| Asset registry | `python tools/check_assets.py` | before every commit |
| Brief up to date | `python tools/pixel/sprites_v2_prompts.py --check` | U2, U3 |
| Census | `python tools/pixel/npc_census.py --check` | U2 |
| Cutter self-check | `python tools/pixel/check_gear_cut.py` | U4, U5, U6 |
| Dry cut | `python tools/pixel/cut_character.py --from <bundle> --out <scratch>` | each ChatGPT delivery |
| Visual | `LegendQuest --proof <dir> People` (opens a window) | U8–U11, each delivery |

---

## Definition of Done

- All units' verification passes, and every gate above is green in the worktree.
- With no new art, the game looks and plays exactly as it does on `feature/workshop`, apart from the three NPC fixes in U1.
- With one look, the weapons and one helmet delivered and cut, the proof gear grid shows AE1–AE4 working.
- The bundle is rebuilt with every new job family, and the owner's `START-HERE.md` instructions are still in place.
- Comments and commit messages follow the owner's plain, short voice.
- No dead code from tried and dropped approaches is left in the diff, and nothing restores Claude or Gemini art.
