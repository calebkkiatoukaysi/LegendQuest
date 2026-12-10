# Legend Quest

A MonoGame project for CIS 580 - Foundations of Game Programming, Kansas State University.

Legend Quest is a side-on fantasy RPG. You make a character and your oldest friend, the Soul-Bound,
sail to the city of Questeria, and build a party. You walk rooms in real time, talk to people (risky
options roll a d20 on screen), and fight in real time when talking doesn't work. The rules are based
on 5e (SRD 5.1).

What's in right now: the Prologue, Act 1 chapters 1 to 4, four side quests, 25 classes, and every
fight on the way.

**The goal:** get through the Prologue and the first four chapters of Act 1, then walk to Questeria's
east gate, where the caravan for Greywatch is loading. That's the end of what's built, and it shows a
summary (party, side quests done, time played). The line under the room name always says what to do
next, and **J** opens the journal: the story so far, the quests, and what's next.

## Running it

You need the .NET 9 SDK.

```
dotnet run
```

The game draws on a 1600x900 canvas and scales it to fit the window. **F11** toggles full screen.

## Controls

| Where | Keys |
| --- | --- |
| Menus | **Arrows**/**WASD** to move, **Enter**/**Space** to pick, **Esc** to go back. The mouse works too |
| Walking | **A**/**D** walk left and right, **W**/**S** walk deeper or nearer. **Click** the floor to walk there |
| Using things | **E** (or a click) talks to someone, opens a chest or goes through a door |
| In a room | **Tab** switches who you control, **Alt** shows every name and door, **M** zone map, **J** journal, **I** bag, **C** character sheet, **K** classes, **R** rest, **Esc** pause |
| Conversations | **Enter**/**Space**/**click** to go on, **1**-**4** to pick an answer |
| Fights | **Click** a foe to target it, **1** toggles auto attack, **2**-**5** are your skills, **6** is a potion, **7** is the Soul-Link Strike, **Tab** next foe, **L** combat log |

A gamepad works outside fights.

## For the assignment

- **Tilemap.** Every room's floor is a tilemap. The rows are in the zone files (`Content/Zones/`),
  read by `World/Zones/ZoneLoader.cs` and drawn by `World/Tilemap.cs`.
- **Save files.** `Save/SaveSystem.cs` writes the whole game state (`Save/SaveData.cs`) to JSON and
  loads it back. There are three slots, a quicksave and an autosave.
- **3D object.** The d20 for checks is a real 3D model built in code (`Components/DieModel.cs`) and
  drawn with a `BasicEffect` among the 2D art. `Components/DiceTable.cs` throws it so it lands on
  the number the rules rolled.

## How it's built

- **Screens.** `StateManagement/` is the game state management tutorial (`ScreenManager`,
  `GameScreen`, input). Every screen is in `Screens/`. The main one, `ExploreScreen`, is split into
  partial files by job (walking, party, story, fights, proof run).
- **Game state.** `Save/SaveData.cs` holds everything that changes. Catalogs (classes, items,
  enemies, encounters, dialogue) are read-only and looked up by id.
- **Fights.** `Combat/Realtime/Battle` runs on fixed 20 ms ticks with a seeded random number
  generator. The screen sends commands in and draws the events that come out, so the same fight can
  run with no window (see `--simulate` below).
- **Characters.** One skeleton with animation clips poses everyone. People with a ChatGPT sprite
  sheet are drawn from it (`Characters/People/PeopleArt.cs`); anyone else is a grey placeholder.
- **Story.** The story is written in `Story/`. `tools/story/compile_scripts.py` turns the scripts
  into C# in `Dialogue/Scripts/Generated/`.
- **Rooms.** Each zone is a text file in `Content/Zones/` with its rooms, doors, people, props and
  triggers. The backgrounds are paintings in `Content/Rooms/`.

## Folders

| Folder | What's in it |
| --- | --- |
| `Screens/` | Every screen |
| `Components/` | UI pieces: HUD, panels, tooltips, the d20, the fight HUD |
| `Combat/` | Fight rules, classes and skills, enemies, encounters. `Realtime/` is the fight engine |
| `Characters/` | Party members, NPCs, sprites, the skeleton and animation |
| `World/` | Rooms, zones, props, pathfinding (A*), camera, lighting |
| `Dialogue/` | Conversations and the scripts |
| `Story/` | The written story, plans and specs |
| `Items/` | Items, inventory, shops, loot |
| `Rules/` | 5e pieces: ability scores, dice, checks, armor class |
| `Save/` | Save files and settings |
| `StateManagement/` | Screen manager and input, from the tutorial |
| `Collisions/`, `Particles/`, `Audio/` | From the course tutorials: collision, particles, sound |
| `Content/` | Art, sound, zone files and data |
| `tools/` | Python scripts that build the art, rooms, music and story |

## Art

The art is made with ChatGPT. Anything that isn't ChatGPT art yet is a grey placeholder:

- People without their own sprite sheet are drawn as grey mannequins. Grey props and extra
  townsfolk without a sprite are hidden, since the room paintings already show the scenery.
- `tools/placeholders.py` writes the grey stand-ins, and `docs/art-provenance.csv` lists who made
  each picture.
- `LQ_MANNEQUINS=0` turns the placeholders off to see the old art.

To bring in new character sprites from ChatGPT:

```
python tools/pixel/cut_character.py
dotnet build
```

The sprite sources go in `tools/source/pixel/sprites-v2/`. The instructions for ChatGPT are in
`docs/character-art-v2/` and `docs/characters-for-ChatGPT.md`. The sprites are cut at two texels to
an art pixel and drawn one texel to a screen pixel. The cut only shrinks the painting: it keeps every
colour and a soft edge, so the faces look the way ChatGPT painted them. A hero or an armour look
also gets a `-marks` sheet that says which pixels are skin and iris. The game recolours those to the
player's skin and eye colours and leaves the painted shading alone.

## Balance

- The party has 1.5x the normal hit points and enemies have 0.75x (`PartyHpScale` and `FoeHpScale`
  in `Combat/DifficultyRules.cs`).
- Every class's skills, ultimate and passives are unlocked from rank 1 (`AllAbilitiesOpen` in
  `Combat/ClassRanks.cs`).
- There are three difficulties: Story, Balanced and Tactician.

## Tools for working on it

```
dotnet run -- --validate              # check every zone, conversation, shop and picture, then quit
dotnet run -- --simulate all 20       # fight every encounter 20 times with no window and print the results
dotnet run -- --simulate selftest     # run the combat self-tests
dotnet run -- --proof shots           # play through the game by itself and save screenshots to shots/
dotnet run -- --proof shots Docks     # the same, but stop at a stage (see Enums/ProofStage.cs)
python tools/check_assets.py          # check that ASSETS.md, Content.mgcb and the files agree
python tools/story/compile_scripts.py # rebuild the dialogue from Story/
```

I run `dotnet build`, `tools/check_assets.py` and `compile_scripts.py --check` before every commit.

## Still to come

- Act 1 chapters 5 to 8, then Acts 2 and 3.
- ChatGPT's hair layers for the heroes, and sprites for the last few people.
- Point buy on the creation screen, and the camp screen.

## Assets

Every picture, song and sound was made for this game, by the scripts in `tools/` or from pictures I
made with ChatGPT. The only outside work is the Spectral font, the MonoGame template files, some 5e
rules from the SRD 5.1, and two CC0 instrument sample libraries (VSCO 2 CE and VCSL) that the music
is played on. They're fetched to a cache outside the repo and never committed. See
[ASSETS.md](ASSETS.md) for every file.

## Author's Note
