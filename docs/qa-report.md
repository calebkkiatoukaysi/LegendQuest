# QA report: the demo build

The checklist for the final pass after the six branches are merged. Each line says what was checked,
how, and what came of it. Branch `feature/play-qa`, from `feature/playable` (`ad8bff2c`).

## Checks to run after the merge

```
dotnet build                                   # 0 warnings
dotnet run --no-build -- --validate
dotnet run --no-build -- --simulate selftest   # SELFTEST PASS, no stalls on any difficulty
python tools/story/compile_scripts.py --check
python story/tools/lint_dialogue.py            # 0 errors
python tools/check_assets.py
dotnet run --no-build -- --proof shots/full    # the whole story; frame-times.txt and audio.log beside the shots
```

And the class spread on the early fights, since that's what a demo meets first (each about 2 min):

```
for c in fighter rogue cleric wizard paladin druid warlock bard rogue+druid; do
  dotnet run --no-build -- --simulate p-05-wraiths@$c 200; dotnet run --no-build -- --simulate a1-c1-01-gulls@$c 200; done
```

## Found and fixed

| # | What | Where | Commit |
| --- | --- | --- | --- |
| 1 | The tutorial at sea lost by light pairs: a Shadowstep with a Wildcaller (the proof run's pair) won 63%, the Shadowstep down in 98%; a Skald 70%; a Skald with a Wildcaller 24%. Three wraiths swinging every 2 s at +10 put a 12 hp character down every few seconds | `EnemyCatalog` sea-wraith, `EncounterCatalog` p-05 | `d26b691c` |
| 2 | Every potion gone before the docks: the tutorial teaches the potion and the AI (or a player) drinks both, nothing restocks before the Red Gulls, and the simulator tunes every fight with two. With none, the Swordhand wins the docks 54%, the Shadowstep 11%, the Arcanist 2%. Odelle now gives two as Questeria comes in sight, and `give` in a script puts a bag item in the bag | Story 04 P-05 after, `DialogueRunner`, `DialogueEffect`, `DialogueScreen`, `compile_scripts.py` | `43e33e67` |
| 3 | The Red Gulls a wall for every class but the Swordhand (two against four): Hexblade 54%, Arcanist 60%, Warden 74%, Shadowstep 84%. Tomas's net now from 4 s, every 5 s, for 4 s (supports first, §9.2's order) | `EncounterCatalog` a1-c1-01 | `c1edf5a4` |
| 4 | A fight that never ends: a foe walking home to reset that can't reach its home (someone standing on it) walks on the spot for ever, and the party AI ignores resetting foes. Seen as 2 of 200 Hexblade Thornmother runs still going at 600 s (a whelp whose home was behind the back line); the proof's autoplay would wait for ever. Resets now give up after 10 s | `Battle.Brains` ThinkFoe | `e119e356` |
| 5 | End-of-fight panel: "LINNET: WILDCALLER RANK 2" ran past both edges (a longer class, Ironvein Bulwark, would be worse). Lines now shrink to fit | `CombatResult` | `dd4914c3` |
| 6 | Wrong portraits down the inventory's side: the rail drew the old paperdoll's bust (Caleb, brown-haired and bearded, had a red-haired woman's face) while the HUD and the party strip draw the figure's own portrait. It draws that now (checked: `--proof shots/voy Voyage`, `voyage-inventory.png`) | `PortraitRail`, `InventoryScreen` | `e08e9461` |
| 7 | The top-left zone and room ran into the key hints: "THE OLD CROWN VAULT  ·  THE RELIC GALLERY" over "TAB  ·  SWITCH" (and the antechamber, the long hall). Drawn smaller to fit the room left of the hints | `ExploreScreen.DrawHeading` | `9aeff4c8` |

The registry (`Story/09-registry.md`) picked up the new `give healing-potion` (`4ebad4aa`).

Tools added on the way: `LQ_SIM_POTIONS=0` fights the simulator with no potions (`4e519d85`), and the
simulator names each run still going at its cap with the `trace:` that replays it (`93a8f805`).

## The ChatGPT handoff's "six lost Red Gull fights"

Not a regression from the merge: `d8cec111`'s code changes are cosmetic (the class ready stances in
`WalkerSprite`/`ExploreScreen.Combat`, the cast hair names in `PartCatalog`), and `clips.json` only
gained `ready-<class>-<weapon>` clips; no combat clip or event moved. The proof run plays you as a
Shadowstep and the Soul-Bound as a Wildcaller (`LegendQuestGame.Proof.cs`), not the simulator's
Swordhand and Shadowstep, so it was fighting the light-class pair the README already calls out, after a
tutorial that cost it both potions (shot `fight-a1-c1-01-gulls.png`: slot 6 reads 0) and on a tutorial
that pair won 63% of the time. Fixes 1 to 3 are the cause, not the proof. After them the proof run's
pair wins the tutorial 100% and the gulls 96% in the simulator.

## Balance, Act 1 (simulator, 200 runs, Balanced, after the fixes)

You in each base class, the Soul-Bound a Shadowstep (the default), and the proof run's pair:

| You as | Tutorial | Red Gulls | Gloomfangs | Guard wave | Thornmother |
| --- | --- | --- | --- | --- | --- |
| Swordhand | 100% | 99% | 97% | 97% | 87% |
| Shadowstep | 100% | 88% | 90% | 72% | 28% |
| Lightbearer | 100% | 98% | 93% | 93% | 80% |
| Arcanist | 100% | 72% | 70% | 62% | 82% |
| Warden | 100% | 84% | 70% | 76% | 83% |
| Wildcaller | 100% | 94% | 92% | 86% | 96% |
| Hexblade | 100% | 70% | 66% | 88% | 88% (was 86% with 2 stalls) |
| Skald | 100% | 96% | 86% | 80% | 96% |
| Shadowstep + Wildcaller | 100% | 96% | 90% | 69% | 98% |

Still open (not fixed: it's the README's known "light classes' rank 1 and 2 kits" item, a design call):
the Arcanist, the Warden and the Hexblade are 15 to 30 points under the Swordhand in the duo fights
(the gloomfangs and the guard wave), and two Shadowsteps win the Thornmother 28%. On Balanced a lost
fight offers RETRY and RETRY ON STORY, and on Story these all win 98 to 100%, so nothing dead-ends,
but a demo on Balanced as an Arcanist or a Hexblade will likely lose a fight or two. The Warden goes
down in 52 to 91% of duo fights: it holds threat (82%) with a 3 hp Lay on Hands and no Second Wind.

## The proof run

`dotnet run --no-build -- --proof shots/full` after the fixes: the whole story from the title to
TITLE AGAIN, exit 0, no `proof:` notes on stderr (no fight lost, no shot taken late, no screen waited
for). Every story fight won on its first go on Balanced with the Shadowstep and the Wildcaller: the
wraiths, the gulls (4 potions in the bag at the start, Odelle's two), the gloomfangs, the Thornmother,
the raid, Kael, the sappers. Before the fixes the Docks stage alone (`shots/docks`) won the gulls only
narrowly with no potions (Linnet on 2/12).

Looked at, shot by shot (contact sheets of the creation, the voyage, the docks, Questeria, the Flagon,
the road, the Mirewood, the quarry, Thornbridge, the vault, the keep, the Anvil and the inventory):

- Fixed above: the result panel's long lines, the inventory's portraits, the heading over the hints.
- Not fixed, cosmetic, others' areas or low risk:
  - The quarry's rooms are so dark the party is a silhouette in `quarry-roots-parted.png` and
    `quarry-den.png` (rooms/lighting).
  - The creation screen's big preview figure reaches under the right-hand panel when it holds a
    sword out (`create-dress.png`).
  - A trigger's line (the vault's plates) is a toast that outlives the room: walking on into the
    relic gallery it's still up over Kael's first line (`vault-kael.png`). Harmless, it times out.
  - The HUD frame after the tutorial still says RANK 1 under the panel that says RANK 2 (it catches up
    after the panel).
  - Potions run out again by the raid (the bag's at 0 in `fight-a1-c3-02-raid.png`): the loot tables
    give few and nothing makes you buy them. The four-member fights don't need them, but the simulator
    still assumes two in every fight.
  - Hair in the pixel look is the kit agent's (known).

## Performance

`frame-times.txt` from the full run (the proof runs as fast as it can, so these are work per frame):
every part's median is 0.3 to 4 ms; fights (the Docks, the Mirewood, the quarry, Thornbridge, the
vault) have a p95 of 6 to 9 ms. The slow frames are all room entries, 100 to 370 ms, split between
the room's pictures (16 to 74 ms) and dressing its people (18 to 61 ms; 17 on the harbourside), under
the fade; the proof composes figures synchronously, a player's game off the main thread
(`LegendQuestGame.FrameTimes.cs`). The busy town rooms (Questeria with 10 to 14 people) run a p95 of
15 to 20 ms. Nothing to fix for the demo; if a hitch shows on the demo machine it'll be a room entry.

## Not checked (no time, or needs hands on the keyboard)

- The manual path end to end by hand: new game in each class and base, saving and loading in several
  places, the options, resizing the window, a pad. The proof run covers the screens' code paths
  (creation with every class and people under `--tour`, LOAD and ERASE on the slots, loading the
  autosave after a loss, QUIT TO TITLE and the autosave slot), and the window code guards a
  minimised window (`ScreenCanvas.Resized`), but none of it was driven by a person here.
- The Boss, Classes, Rooms, Hud, Cast, Sprites and Moves proof stages. Arena was run after the fixes
  (`--proof shots/arena Arena`, the simulator's Swordhand and Shadowstep in each story fight's own
  room): exit 0, the gulls, the gloomfangs, the raid, Kael and the sappers all won, and the wolves'
  field filled again after a rest.
- Act 1 chapters 5 to 8 don't exist yet (README §Still to come): after Brannock the story stops at
  the caravan objective, which is the end of the demo.
