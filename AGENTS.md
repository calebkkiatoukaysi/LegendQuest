# Working on Legend Quest side by side

Legend Quest is my CIS 580 game (MonoGame, C#). Two AI helpers work on it at the same time:

- **ChatGPT / Codex** does the pictures and how they move: character and creature art, animations,
  portraits, room paintings and their scale, props, item icons, paintings and cutscenes.
- **Claude** does the game code: UI, combat and balance, story writing, the cutters' code, and
  merging everything into the shared branch.

This file is the deal between them. Read it before every job.

## Ground rules

- **Commit as me.** Use the same name and email as the repo's other commits:
  `git log -1 --format="%an <%ae>"`, then `git config user.name "..."` and `git config user.email "..."`
  in your clone. Never write my email into a file.
- **No attribution lines.** No "Co-authored-by", no "Generated with", no tool names in commits.
- **Commit messages are short and plain**, like I'd write them: `Paint the vault levers`,
  `Cut the hide armour again with the fur off the skin tones`. One change per commit.
- **Never push to `master`. Never force-push. Never rewrite or delete someone else's branch.**
- **Only ChatGPT's art goes in the game.** Never draw art in code. Never run the old generators:
  `tools/generate_*.py` (`generate_paintings.py` too), `tools/rooms/paint_*.py`, `tools/placeholders.py`,
  `tools/import_parts.py`. They bring back old art I threw out.
- **Don't change how dialogue portraits look** unless I ask. They're finished.
- **UI look:** bright storybook fantasy that matches the art (cream marble, gold, sky blue,
  periwinkle, pink blossom). No black, dark iron or navy panels. Plum where something dark is needed.
- Don't bring back a ship sailing into port. I took it out on purpose.

## Branches

```
origin/feature/workshop        the shared game. Both sides start from it and merge back into it.
codex/<topic>                  ChatGPT's work, one branch per job
claude/<topic>, feature/<...>  Claude's work
```

For every job:

1. `git fetch origin`, then `git switch -c codex/<topic> origin/feature/workshop`.
2. Do the job in small commits.
3. Before pushing: `git fetch origin` and `git rebase origin/feature/workshop`. Fix any conflict
   (see "Shared files" below), then run the checks.
4. `git push -u origin codex/<topic>`.
5. Open a pull request into `feature/workshop`. Say what changed, which checks you ran, and where the
   screenshots are. Claude reviews it, runs the checks again and merges it. Don't merge it yourself.

`codex/game-art-integration-dec09` is merged (PR #1). Start every new job from `origin/feature/workshop`.
Don't reuse a merged branch for a new job.

## Who owns what

| Area | Owner | Notes |
| --- | --- | --- |
| Source paintings in `tools/source/**` | ChatGPT | Every picture starts here. |
| Cut art in `Content/People`, `Content/Rooms`, `Content/Props`, `Content/Portraits`, `Content/Paintings`, `Content/Items` | ChatGPT | Made by the cutters below, never by hand. |
| Cutscene staging (cues in `Story/04-script-prologue-act1.md`, `Dialogue/Scripts/*.cs`), paintings (`Story/Painting.cs`, `Story/Paintings.cs`, `Components/PaintingSprite.cs`, `tools/pixel/cut_story_paintings.py`), `Content/Characters/Parts/clips.json` | ChatGPT | Keep story lines as they are. Ask before you change what someone says. |
| Room scale, floors, doors and `block` lines in `Content/Zones/*.txt` and `art/rooms/runtime-fit.json` | ChatGPT | Claude also edits zone files. Keep your edits to the lines you need. |
| Cutters' code in `tools/pixel/`, `tools/rooms/`, `tools/cut_supplied.py` | Claude | If a cutter gets your art wrong, say so in the pull request. Don't rewrite the cutter. |
| Game code (`*.cs` outside the cutscene files above) | Claude | If art needs a code change, keep it small and list it in the pull request. |
| Story, combat, UI, balance | Claude | |

Interiors have `people = 1.5` in their zone files: the paintings stay as painted and the game draws people 1.5 times bigger. Don't change it, or resize an interior painting to make up for it, without asking me.

### Shared files

These change on both sides. Never merge them by hand. After a rebase, run the tool that writes them,
then commit the result:

- `ASSETS.md`, `Content/Content.mgcb`: written by the cutters. Check with `python tools/check_assets.py`.
- `Content/People/v2/people.json`: written by `cut_character.py`. It writes the file only at the very
  end, so a run that is killed loses its entries.
- `Content/Portraits/portraits.json`: written by `portrait_kit.py build`.
- `Dialogue/Scripts/Generated/*.g.cs`: written by `python tools/story/compile_scripts.py`. Never edit them.
- `docs/art-provenance.csv`: add one row per new picture, with `chatgpt` as maker and `no` in the
  placeholder column.

## How a picture gets into the game

Paint on a flat key colour, save under `tools/source/`, run the cutter, look at the result in game.

| What | Source | Cutter | Spec |
| --- | --- | --- | --- |
| People (cast, townsfolk, heroes, hair, armour looks, helmets, weapons) | `tools/source/pixel/sprites-v2/<kind>/` | `python tools/pixel/cut_character.py [ids]` | `docs/characters-for-ChatGPT.md`, `docs/plans/gear-contract.md` |
| Creatures | `tools/source/pixel/sprites/creatures/creature-<id>.frames.png` | `python tools/pixel/cut_creature.py [ids]` | `docs/sprites-for-ChatGPT.md` §11.2 |
| Dialogue portraits | `tools/source/pixel/portraits/<character>/front-facing/` | `python tools/pixel/portrait_kit.py build [ids]` | `docs/pixel-art-brief.md` §4 |
| Rooms (sky, far, mid, fore) | `tools/source/pixel/rooms/<zone>/<room>/bg-<i>.png` + `.sky/.far/.mid/.fg.png` | `python tools/rooms/cut_pixel_room.py <zone>/<room>` | `docs/pixel-art-brief.md` §7, `Story/14-background-prompts.md` |
| Props, title, Questeria buildings | `tools/source/questeria-props-*.png` and friends | `python tools/cut_supplied.py <name>` | `Story/15-asset-prompts.md` §3 |
| Paintings (cutscene pictures) | `tools/source/pixel/paintings/` | `python tools/pixel/cut_story_paintings.py` | `Story/13-art-prompts.md`, `Story/Paintings.cs` |

Notes:

- **People sheets:** 1536 x 1024 on flat magenta (#FF00FF), 4 x 2 cells of 384 x 512, one figure per
  cell facing right, feet 40 px above the cell's bottom, about 400 px tall. Moves: stand, breathe,
  walk A-D, run, talk. Fight: ready, wind-up, strike, special, block, hurt, down, victory. A
  townsperson who stands still has a 4 x 1 `stand` sheet: stand, breathe, talk, step.
- **Heroes and armour looks are recoloured by the game.** Paint their skin in the four fixed tones
  (#F2C29B, #D99A6C, #B06E4B, #7A4535) and their eyes blue. Don't paint gear in those tones (fur,
  laces, fringe, leather): the game would turn it skin coloured too. Hair is a grey layer on its own.
- **Dry-cut first** with `--out <folder>`. That writes nothing into the game, so you can look first.
- After cutting people, run `python tools/pixel/check_looks.py`, `python tools/pixel/check_hands.py`
  and `python tools/pixel/check_gear_cut.py`. All must pass.
- **Re-cutting `hero-netcaster-female` keeps her hand-set head boxes now.** People.json shouldn't
  change for her. If it does, stop and say so.
- A grey picture in `Content/` is a placeholder made by `tools/placeholders.py`. Replace it by painting
  the real thing and cutting it. A prop with real art in `Content/Props/<id>.png` wins over its grey
  stand-in in `Content/Props/Painted/`.

## Animations and cutscenes

- A person's frames come from their sheet. `Characters/WalkerSprite.People.cs` (`ClipFrame`) picks a
  frame for each clip name. A 16-frame sheet has stand, walk A-D, run, talk, ready, wind-up, strike,
  special, block, hurt, down, victory. An 8-frame sheet has only the moves. A 4-frame townsperson has
  stand, talk and step. Creatures have stand, four steps, wind-up, strike, cast, hurt, downed.
- Cutscenes are cues on dialogue lines. In `Story/04-script-prologue-act1.md`, a `! verb ...` line is a
  cue for the next line. `compile_scripts.py` turns it into C#. Hand-written scenes set `Cues` in
  `Dialogue/Scripts/*.cs`. Cue verbs are in `Dialogue/StageCue.cs` and `Dialogue/StageDirection.cs`:
  `place`, `walk`, `face`, `anim`, `camera`, `fade`, `tint`, `backdrop`, `show`, `hide`, `sfx`, `music`,
  `wait` and more. `Screens/CutsceneDirector.cs` plays them.
- `--validate` checks cue verbs, actors, spawns and props, but not `backdrop` ids or `anim` clip
  names. Check those by eye in a proof run.
- Known gaps, as of 2026-12-15 (after the Dec 9 cutscenes and the workshop art were merged):
  - These clips have no frame and fall back to standing: `kneel`, `sit`, `lean-rail`, `hold-out`,
    `blade-at-throat`, `bow-lowered`, `flip-coin`, `hand-on-shoulder`. `sigh` and `talk-open` show
    the talk frame.
  - `slump` shows the lying-down frame. `victory` isn't a clip.
  - On 4-frame sheets, poses do nothing.
  - The per-class `ready-<class>-<weapon>` clips are in, but on painted sheets they look the same as
    the plain ready pose. The Dec 9 branch made them breathe; that stretch was left out because I
    asked for no sprite breathing.
  - Scenes still missing:
    - an opening after character creation,
    - the landing in Questeria,
    - a real End of Act screen.

## Checks before every push

Build and checks (the .NET 9 SDK and Python 3.12 with numpy, scipy and Pillow):

```
dotnet build                                   0 errors, 0 warnings
dotnet run --no-build -- --validate            every zone, script, picture checks out
dotnet run --no-build -- --simulate selftest   SELFTEST PASS
python tools/check_assets.py
python tools/story/compile_scripts.py --check
python tools/pixel/check_looks.py / check_hands.py / check_gear_cut.py   (if you cut people)
```

Then **look at it in the game**. `dotnet run --no-build -- --proof <folder> <Stage>` plays the game by
itself and saves screenshots. The stage names are in `Enums/ProofStage.cs`. Short ones: `Menus`,
`Creation`, `People`, `Sprites`, `Rooms`, `Arena`. `Barrow` plays everything (slow). Put screenshot
folders outside the repo and say where they are in the pull request. The proof run uses a fixed
seed, so the same build plays out the same way every time. If fights suddenly run longer or shorter
after an art change, say so.

## Art still to do

Lines in the zone files that wait for art are commented out with a note. Put them back when the
picture is cut.

Done on 2026-12-15 (PRs #1-#12): the grey props and the story props, the vault constructs, the item
icons, the red moon, the pier storm, the dawn gulls, the shields, the hide trim, the chain, robe and
padded hands, and the Dec 9 paintings and class animations.

- **Rooms:**
  - scale the backgrounds to the people. Outdoor painted doors are about 142-176 px tall against
    196 px people; interiors are about right. Claude has a parked start on per-room scale code on its
    branch `wt/polish-rooms`, not on GitHub; ask me if you want it.
  - `sunspire-keep/great-hall/mid.png` has a 4 px see-through seam at x 1600, rows 623-872.
  - The festival square has no fountain, but the story mentions one. Ask me before you add one.
- **People:**
  - The 37 hero hairstyle portraits (`hero-<sex>-<tone>-<hair>`) came in with the Dec 9 branch but
    are held back again: grey strands at the temples, skin patches where the old hair was, blotchy
    clothes, and the old braid showing on some. Their sources stay in `tools/source/`. They and the
    hero face layer are waiting on me.
- **Cutscenes:** see the known gaps above.
