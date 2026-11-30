# World art status (29 November 2026)

What the game draws for every room and creature, and whether it is ChatGPT's newest source. Checked against
`docs/latest-backgrounds-armors/manifest.json` (196 background pictures: 195 room layers and the deck's `life-1.png`)
and the files in `tools/source/pixel/`.

## Rooms

All 195 room pictures in `tools/source/pixel/rooms/` have the SHA-256 the manifest gives. Every outdoor room that has a
pixel-ready source is cut from it by `tools/rooms/cut_pixel_room.py` (layered, sliding with the camera, 800 x 450 art
pixels a screen). Re-cutting the fourteen rooms that were already in the game writes the same bytes (67 pictures compared), so their runtime
art is the current source. The twenty indoor and underground rooms have no newer source: ChatGPT's batch stopped
before the 70 interior pictures, so they stay on the older paintings in `art/rooms/generated/`, cut flat by
`tools/rooms/cut_room.py`.

| Zone | Room | Panels | Newest source | In the game | Up to date |
| --- | --- | --- | --- | --- | --- |
| docks | pier | 1 | pixel layers | layered: sky, far, mid, fore | yes |
| docks | harbourside | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| docks | fish-market | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| gulls-wager | deck | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| questeria | gate-plaza | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| questeria | festival-square | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| questeria | sunspire-steps | 1 | pixel layers | layered: sky, far, mid, fore | yes |
| questeria | lantern-market | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| questeria | thornbridge-gate | 1 | pixel layers | layered: sky, far, mid, fore | yes |
| road | farmland | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| road | fork | 3 | pixel layers | layered: sky, far, mid (foreground left out) | yes |
| mirewood | edge | 3 | pixel layers | layered: sky, far, mid, fore | yes |
| mirewood | deep | 3 | pixel layers | layered: sky, far, mid (foreground left out) | yes |
| mirewood | camp | 1 | pixel layers | layered: sky, far, mid (foreground left out) | yes |
| thornbridge | camp-gate | 1 | pixel layers (far repainted, mid and fg new) | layered: sky, far, mid (foreground left out) | yes, cut today (was flat, from the whole redraw) |
| thornbridge | tents | 3 | pixel layers (new) | layered: sky, far, mid (foreground left out) | yes, cut today (was the older painting) |
| thornbridge | river-edge | 1 | pixel layers (new) | layered: sky, far, mid (foreground left out) | yes, cut today (was the older painting) |
| bakery | inside | 1 | older painting only | flat | nothing newer |
| chapel | inside | 1 | older painting only | flat | nothing newer |
| cottage-a | inside | 1 | older painting only | flat | nothing newer |
| cottage-b | inside | 1 | older painting only | flat | nothing newer |
| forge | inside | 1 | older painting only | flat | nothing newer |
| gilded-flagon | taproom | 2 | older painting only | flat | nothing newer |
| rusty-anvil | bar | 1 | older painting only | flat | nothing newer |
| shop | inside | 1 | older painting only | flat | nothing newer |
| sunspire-keep | great-hall | 3 | older painting only | flat | nothing newer |
| warehouse | inside | 1 | older painting only | flat | nothing newer |
| barrow | steps | 1 | older painting only | flat | nothing newer |
| barrow | hall | 3 | older painting only | flat | nothing newer |
| barrow | side-room | 1 | older painting only | flat | nothing newer |
| mirewood-quarry | lip | 3 | older painting only | flat | nothing newer |
| mirewood-quarry | cut | 1 | older painting only | flat | nothing newer |
| mirewood-quarry | floor | 3 | older painting only | flat | nothing newer |
| old-crown-vault | entrance | 3 | older painting only | flat | nothing newer |
| old-crown-vault | halls | 3 | older painting only | flat | nothing newer |
| old-crown-vault | strongroom | 3 | older painting only | flat | nothing newer |
| old-crown-vault | treasury | 1 | older painting only | flat | nothing newer |

Notes:

- **Geometry.** Nothing in a zone file changed. The Thornbridge rooms were fitted with the same floor lines as their
  original paintings (`art/rooms/runtime-fit.json`); the cutter checks each redraw sits on its original (edge match,
  no shift) before it cuts. Those three rooms have no doorways, only ways out at their ends.
- **Foregrounds left out** (`NO_FOREGROUND` in the cutter): the six rooms above whose painted foreground is bare
  poles or ropes the height of the screen with the crowns cropped away. They want repainting (crowns inside the
  16:9 band) before they go in. A painted room without a foreground no longer gets the old procedural foreground
  trees drawn in its place (`RoomScene`).
- **Still to paint:** the twenty indoor and underground rooms in the pixel-ready style, and the foregrounds above.

## Creatures

| Creature | Source | In the game |
| --- | --- | --- |
| sea-wraith | `creature-sea-wraith.frames.png` (ten frames) | cut by `tools/pixel/cut_creature.py` |
| gloomfang (and the whelp) | `creature-gloomfang.frames.png` | cut by `tools/pixel/cut_creature.py` |
| thornmother | `creature-thornmother.frames.png` | cut by `tools/pixel/cut_creature.py` |
| vault-construct | `creature-vault-construct.frames.png` | cut by `tools/pixel/cut_creature.py` |
| hollowed-footman, -hexer, -sapper | none: they are people, and ChatGPT painted them as kit gear and heads (`foes/enemy-head-sheet-0*.png`, the enemy armours), which is the character kit's work | still `tools/generate_creatures.py`'s sheets |

The painted frames are the game's own ten (standing, four steps, wind-up, strike, cast, hurt, downed), so the columns,
their timings and the hit and release events are untouched. The sheets are cut at two texels to an art pixel (the
kit's and the rooms' pixel); `WalkerSprite` reads that off the sheet. Frames in `Characters/Creatures.cs` grew where a
pose needed the room (the wraith's lunge, the construct's open arms, the Thornmother's swipe); the boxes the game
plays by (figure, shadow, footprint) are as they were.

Not used yet: the `.look.png` pictures (reference only), `creature-thornmother.fx.png` (spine, Thorn Burst, debris and
a rearing pose: the fight's effects are still drawn by code) and the two enemy head sheets.
