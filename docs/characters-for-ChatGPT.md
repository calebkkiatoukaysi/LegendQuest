# Characters for ChatGPT: the new art direction for the people in the game

Written by `tools/pixel/sprites_v2_prompts.py`; run it again after changing it, don't edit this file by hand.

This brief replaces how the game draws its people. **The dialogue portraits stay exactly as they are**:
they're the look everything else now follows.

- **Every character gets a sprite of their own**, painted whole by ChatGPT in the style of their dialogue
  portrait: same face, hair, colours and clothes, as a full figure. No more bodies cut into pieces and
  dressed in swappable parts.
- **Main characters are fully animated**: two pictures of eight poses each (moves and fight), which the
  game plays for walking, running, talking, fighting, being hurt, going down and winning. That covers your
  companions, the fighting cast and every humanoid foe.
- **Townsfolk stand still, the way a fantasy MMO town's NPCs do** (AdventureQuest Worlds style): one
  picture of four poses (stand, breathe, talk, a step) that the game idles, talks and nudges along with.
- **The player and the Soul-Bound** are made on the creation screen, so they're built from parts:
  - **in the world**, a sprite for each class (its outfit and weapon), painted with a bald head and
    fixed skin tones, then recoloured to the skin and eye colour the player chose with their hairstyle
    on top (§6);
  - **in conversation**, a front-facing dialogue portrait in the same style as everyone else's, put
    together from the face, hair, beard, hat, ears or horns and colours the player picked, with all
    thirteen expressions (§7).

Creatures already have their own painted sheets (`docs/sprites-for-ChatGPT.md` §11; the sea-wraith,
gloomfang, Thornmother and vault construct are in the game). Rooms are unchanged.

## 1. Rules

1. **Original content only.** No prompt names another game, studio, artist or brand; never attach another
   game's pictures. "Fantasy MMO town" describes how NPCs stand, nothing more.
2. **One picture per message**, at exactly the size its block says (1536 x 1024, or 1024 x 1024 for
   portrait parts). If it comes back another size, cropped or with a figure cut off, use the fix-up
   prompts in §9.
3. **Always attach what the card says**: the character's own dialogue portrait for a sprite (it's what
   keeps the face the same), or the template for a portrait part.
4. **Name each file exactly as the card says** and save it where the card says. Claude's tools find
   pictures by name.
5. **No black anywhere.** Outlines are deep brown-plum; shadows are plum, violet or brown.
6. **How it looks never changes how it fights.** Balance stays where it is.
7. Every picture is credited in `ASSETS.md` as supplied by the owner and made in ChatGPT; Claude adds the
   lines when converting.

## 2. Sizes (why these numbers)

The game draws its world at 800 x 450 art pixels, blown up twice to the 1600 x 900 screen, and the rooms
are pixel art at that size. A grown-up character stands about **100 art pixels** tall (a Stoneborn about
80, a Hearthling about 65), with the head about a fifth of that, so a face is around 20 pixels high:
enough for clear eyes.

On a sprite sheet a figure is painted about **400 image pixels** tall, so **one art pixel is a block of
about 4 x 4 image pixels**. ChatGPT doesn't have to hit that grid exactly: Claude snaps every picture to
the true grid, limits its colours, cleans the outline and takes off the magenta. What can't be fixed
afterwards is soft paint, tiny detail, a figure that changes size between cells, or a face that changes
between poses; those are what the blocks guard against.

Portrait parts are painted at 1024 x 1024 on the same front-facing template every dialogue portrait was
painted on; the game shows a portrait at 96 x 96.

## 3. How to work

- **One chat per character** (its moves and fight pictures together), or per group of up to six NPCs or
  portrait parts. Start a new chat when one drifts; after about eight pictures every chat drifts.
- **For each picture**, attach what the card says and paste the card's whole prompt. The prompts already
  contain the style, the avoid list and the sheet layout.
- **For the fight picture, attach the moves picture too** (once you have it), so both match.
- **Save what comes back** under the card's name. Send Claude a character at a time; Claude converts it,
  checks it in the game and says if a pose needs painting again.
- **If a pose is wrong** (facing left, a missing weapon, a figure cut off), ask for that picture again
  with the fix-up prompt; don't edit by hand.

## 4. What Claude does with them

| You save | Claude's tool | In the game |
| --- | --- | --- |
| `sprites-v2/characters/<id>.moves.png`, `.fight.png` | `tools/pixel/cut_character.py` (from `cut_creature.py`): keys off the magenta, finds the eight figures, scales them by the standing one to the character's height, stands them on the feet line, snaps to the art-pixel grid and palette | `Content/People/v2/<id>.png`: sixteen frames; the walker plays them from the skeleton's clips (walk cycle, run, talk, ready, wind-up, strike, special, block, hurt, down, victory) with the fight's timing unchanged |
| `sprites-v2/npcs/<id>.stand.png` | the same, four frames | standing townsfolk: idle with a breath and a blink, the talk pose while they speak, the step when a scene moves them |
| `sprites-v2/heroes/hero-<class>-<base>.moves.png`, `.fight.png` | the same, plus the skin tones and blue irises mapped to the player's choice | the player's and Soul-Bound's sprite for that class |
| `sprites-v2/hero-hair/<style>-<base>.moves.png`, `.fight.png` | hair keyed off the template and fitted to each frame's head; recoloured to the chosen hair colour | the hairstyle on the hero sprite |
| `sprites-v2/portrait-parts/*.png` | `tools/pixel/portrait_kit.py`'s conversion, then layered | the player's and Soul-Bound's portraits, all 13 expressions |

Until a character's pictures arrive, the game keeps drawing them the way it does now, so nothing breaks
half-way and they can arrive in any order. Claude brings a batch in with one command,
`python tools/pixel/cut_character.py --from <the bundle's folder>`, which copies the saved pictures into
`tools/source/pixel/sprites-v2/` and converts everything there; `--proof <dir> People` then shows the
frames the game picks for each clip.

## 5. Main characters: fully animated (two pictures each)

Priority 0 is what a demo shows first: the four companions who join in Act 1, and the first fight.

### 5.1 Priority 0: the companions

#### Sera Vantis: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/sera.moves.png`

```text
CHARACTER: Sera Vantis. Sylvan (a long-lived fantasy people with long, pointed ears), about 140; looks late twenties. Porcelain skin; fine oval face, high cheekbones, narrow nose, composed unsmiling mouth; clear green eyes under straight, elegant honey brows. Long pointed Sylvan ears. Honey-blonde hair in one long braid brought over the left shoulder to the waist. Faint squint-lines from weather. Collar: moss-green ranger's coat with a stand collar and thin cream piping over an oatmeal shirt; short dark-moss-green wool shoulder cape, hood down, fastened with a wooden toggle; undyed-leather quiver strap across the chest; the longbow's tip rising past the right shoulder. Keep their signature colours clear: moss green, undyed leather.
Build: tall and slender. The whole figure: the green hooded mantle from the portrait over a fitted green tunic, a brown leather belt and a quiver strap across the chest, fitted brown leggings, tall laced brown boots; her long honey braid over the left shoulder. Holds: a recurve longbow in the left hand, a quiver of arrows on her back.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Sera Vantis: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/sera.fight.png`

```text
CHARACTER: Sera Vantis. Sylvan (a long-lived fantasy people with long, pointed ears), about 140; looks late twenties. Porcelain skin; fine oval face, high cheekbones, narrow nose, composed unsmiling mouth; clear green eyes under straight, elegant honey brows. Long pointed Sylvan ears. Honey-blonde hair in one long braid brought over the left shoulder to the waist. Faint squint-lines from weather. Collar: moss-green ranger's coat with a stand collar and thin cream piping over an oatmeal shirt; short dark-moss-green wool shoulder cape, hood down, fastened with a wooden toggle; undyed-leather quiver strap across the chest; the longbow's tip rising past the right shoulder. Keep their signature colours clear: moss green, undyed leather.
Build: tall and slender. The whole figure: the green hooded mantle from the portrait over a fitted green tunic, a brown leather belt and a quiver strap across the chest, fitted brown leggings, tall laced brown boots; her long honey braid over the left shoulder. Holds: a recurve longbow in the left hand, a quiver of arrows on her back.
SPECIAL (cell 4): kneeling on one knee, the bow drawn to full with the arrow pointed up at a steep angle.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Mira Ashgrove: moves

- **Attach:** `tools/source/pixel/portraits/mira/front-facing/portrait-mira.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/mira.moves.png`

```text
CHARACTER: Mira Ashgrove. human, 26. Fair skin, a dusting of freckles; soft rounded face, rounded cheeks, small kind mouth; gentle brown eyes under softly worried copper brows. Copper hair twisted into a messy bun with a pen pushed through it, loose strands at the temples; an ink smudge on one cheekbone. Collar: cream blouse with full sleeves under a fitted ink-blue laced waistcoat-bodice with dark-blue piping; the broad brown strap of a battered satchel across the chest, capped scroll tubes showing at one shoulder. Keep their signature colours clear: ink blue, parchment.
Build: average height, soft. The whole figure: the outfit from the portrait continued: a cream blouse, a blue laced bodice, a long cream skirt to the ankles, a satchel of books and bottles on a strap, sturdy brown boots; copper bun with a pen through it. Holds: a wooden staff topped with a green crystal in the right hand.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Mira Ashgrove: fight

- **Attach:** `tools/source/pixel/portraits/mira/front-facing/portrait-mira.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/mira.fight.png`

```text
CHARACTER: Mira Ashgrove. human, 26. Fair skin, a dusting of freckles; soft rounded face, rounded cheeks, small kind mouth; gentle brown eyes under softly worried copper brows. Copper hair twisted into a messy bun with a pen pushed through it, loose strands at the temples; an ink smudge on one cheekbone. Collar: cream blouse with full sleeves under a fitted ink-blue laced waistcoat-bodice with dark-blue piping; the broad brown strap of a battered satchel across the chest, capped scroll tubes showing at one shoulder. Keep their signature colours clear: ink blue, parchment.
Build: average height, soft. The whole figure: the outfit from the portrait continued: a cream blouse, a blue laced bodice, a long cream skirt to the ankles, a satchel of books and bottles on a strap, sturdy brown boots; copper bun with a pen through it. Holds: a wooden staff topped with a green crystal in the right hand.
SPECIAL (cell 4): the staff raised high in both hands, the crystal shining, healing light around her feet.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Kael Duskmantle: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/kael.moves.png`

```text
CHARACTER: Kael Duskmantle. Emberkin (a fantasy people with horns that sweep back from the temples), 23. Warm tan skin; narrow, sharp-featured face, high cheekbones, thin nose; keen, narrowed amber eyes under angled black brows; one corner of the mouth lifted in a knowing half-smile; clean-shaven. A charcoal hood worn up, ending in a soft point, shading the edge of his face; two dark, ridged horns sweep back from the temples through the hood, pale like old ivory at the tips; black locks escape at the brow. Collar: close-fitting dark leather coat in layered panels, straps and buckles across the chest; charcoal half-cloak; a thin ember-red cord at the throat echoing his sash. Keep their signature colours clear: charcoal, ember red.
Build: lean and agile. The whole figure: Emberkin horns swept back from the temples, black hair; a fitted brown leather jacket with buckled straps, a red sash at the waist, dark trousers, wrapped shins, soft boots. Holds: a slim rapier in the right hand and a parrying dagger in the left.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Kael Duskmantle: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/kael.fight.png`

```text
CHARACTER: Kael Duskmantle. Emberkin (a fantasy people with horns that sweep back from the temples), 23. Warm tan skin; narrow, sharp-featured face, high cheekbones, thin nose; keen, narrowed amber eyes under angled black brows; one corner of the mouth lifted in a knowing half-smile; clean-shaven. A charcoal hood worn up, ending in a soft point, shading the edge of his face; two dark, ridged horns sweep back from the temples through the hood, pale like old ivory at the tips; black locks escape at the brow. Collar: close-fitting dark leather coat in layered panels, straps and buckles across the chest; charcoal half-cloak; a thin ember-red cord at the throat echoing his sash. Keep their signature colours clear: charcoal, ember red.
Build: lean and agile. The whole figure: Emberkin horns swept back from the temples, black hair; a fitted brown leather jacket with buckled straps, a red sash at the waist, dark trousers, wrapped shins, soft boots. Holds: a slim rapier in the right hand and a parrying dagger in the left.
SPECIAL (cell 4): a low lunge, the rapier thrust straight out at full stretch, the dagger held back.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Brannock Ironvein: moves

- **Attach:** `tools/source/pixel/portraits/brannock/front-facing/portrait-brannock.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/brannock.moves.png`

```text
CHARACTER: Brannock Ironvein. Stoneborn (a short, very broad, sturdy mountain people), nearly 200; looks about 55, build stout. Golden-tan weathered skin; craggy lined face, deep-set brown eyes with crow's feet under thick, fierce copper brows; crooked, once-broken nose with an old pale scar across the bridge; a nick through one brow; firm weathered mouth. Short tight copper curls. Full copper beard and moustache in one thick braid down the chest, bound with two tarnished-gold clasps. Thick neck, heavy shoulders. Collar: charcoal padded work shirt, chain-mail shirt, battered iron breastplate edged in tarnished gold, one heavy iron pauldron on the left shoulder. Keep their signature colours clear: iron grey, tarnished gold.
Build: Stoneborn: short and very broad, about four fifths of a person's height and a third wider. The whole figure: steel pauldrons and a steel breastplate over brown leather, a wide belt with a big buckle, leather tassets, heavy boots; his copper beard in braids. Holds: a heavy one-handed sword in the right hand and a round wooden shield with a steel boss on the left arm.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Brannock Ironvein: fight

- **Attach:** `tools/source/pixel/portraits/brannock/front-facing/portrait-brannock.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/brannock.fight.png`

```text
CHARACTER: Brannock Ironvein. Stoneborn (a short, very broad, sturdy mountain people), nearly 200; looks about 55, build stout. Golden-tan weathered skin; craggy lined face, deep-set brown eyes with crow's feet under thick, fierce copper brows; crooked, once-broken nose with an old pale scar across the bridge; a nick through one brow; firm weathered mouth. Short tight copper curls. Full copper beard and moustache in one thick braid down the chest, bound with two tarnished-gold clasps. Thick neck, heavy shoulders. Collar: charcoal padded work shirt, chain-mail shirt, battered iron breastplate edged in tarnished gold, one heavy iron pauldron on the left shoulder. Keep their signature colours clear: iron grey, tarnished gold.
Build: Stoneborn: short and very broad, about four fifths of a person's height and a third wider. The whole figure: steel pauldrons and a steel breastplate over brown leather, a wide belt with a big buckle, leather tassets, heavy boots; his copper beard in braids. Holds: a heavy one-handed sword in the right hand and a round wooden shield with a steel boss on the left arm.
SPECIAL (cell 4): the shield thrust forward and planted, the sword raised behind it, a bellowing shout.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 5.2 Priority 1: the first fights and the Watch

#### Red Gull Thug: moves

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/red-gull.moves.png`

```text
CHARACTER: Red Gull Thug. A Red Gull thug: human, about 30, heavy-set. Tan skin; blunt face, a crooked broken nose, three days' stubble, a small scar on the lip; hard, narrow dark eyes. Greasy dark hair under a knotted blood-red bandana with a grey gull feather stuck in it. Collar: a sleeveless red-dyed leather jerkin over a dirty undyed shirt, a brass knuckle-duster hung on a cord at the neck.
Build: heavy-set. The whole figure: a sleeveless blood-red leather jerkin over a dirty shirt, patched brown trousers, boots, the red bandana with a gull feather from the portrait. Holds: a stout wooden cudgel.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Red Gull Thug: fight

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/red-gull.fight.png`

```text
CHARACTER: Red Gull Thug. A Red Gull thug: human, about 30, heavy-set. Tan skin; blunt face, a crooked broken nose, three days' stubble, a small scar on the lip; hard, narrow dark eyes. Greasy dark hair under a knotted blood-red bandana with a grey gull feather stuck in it. Collar: a sleeveless red-dyed leather jerkin over a dirty undyed shirt, a brass knuckle-duster hung on a cord at the neck.
Build: heavy-set. The whole figure: a sleeveless blood-red leather jerkin over a dirty shirt, patched brown trousers, boots, the red bandana with a gull feather from the portrait. Holds: a stout wooden cudgel.
SPECIAL (cell 4): a two-handed overhead smash with the cudgel.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Bosun Grell: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/grell.moves.png`

```text
CHARACTER: Bosun Grell. Stoneborn (a short, very broad, sturdy mountain people), about 45, build stout, very wide. Tan, tar-stained skin; broad, blunt face, a thick brow ridge over small, hard brown eyes, a flattened nose broken more than once, a heavy square jaw; a thin pale scar through one brow and down the cheek; bald as an egg; a full, bushy copper beard. Almost no neck. Collar: an open raspberry-red bosun's coat with frayed cuffs, tar stains and tarnished brass buttons over an oatmeal shirt half unlaced; a steel hook strapped to the right wrist raised into frame. Keep their signature colours clear: Red Gull red.
Build: Stoneborn: short, very broad and very wide. The whole figure: bald, a full bushy copper beard, tar-stained skin; a sleeveless leather vest open over his chest, a wide belt, sailor's trousers, heavy boots. Holds: a heavy iron belaying pin as a club.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Bosun Grell: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/grell.fight.png`

```text
CHARACTER: Bosun Grell. Stoneborn (a short, very broad, sturdy mountain people), about 45, build stout, very wide. Tan, tar-stained skin; broad, blunt face, a thick brow ridge over small, hard brown eyes, a flattened nose broken more than once, a heavy square jaw; a thin pale scar through one brow and down the cheek; bald as an egg; a full, bushy copper beard. Almost no neck. Collar: an open raspberry-red bosun's coat with frayed cuffs, tar stains and tarnished brass buttons over an oatmeal shirt half unlaced; a steel hook strapped to the right wrist raised into frame. Keep their signature colours clear: Red Gull red.
Build: Stoneborn: short, very broad and very wide. The whole figure: bald, a full bushy copper beard, tar-stained skin; a sleeveless leather vest open over his chest, a wide belt, sailor's trousers, heavy boots. Holds: a heavy iron belaying pin as a club.
SPECIAL (cell 4): a roaring shoulder charge, the club held back.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### A Charcoal-burner: moves

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (for the style only: this is a different person)
- **Save as:** `tools/source/pixel/sprites-v2/characters/bandit.moves.png`

```text
CHARACTER: A Charcoal-burner. Build: wiry. The whole figure: a charcoal-burner turned highwayman: a soot-smudged hooded smock, a rope belt, patched trousers, rag-wrapped boots, a cloth over the lower face. Holds: a woodcutter's hatchet.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### A Charcoal-burner: fight

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (for the style only: this is a different person)
- **Save as:** `tools/source/pixel/sprites-v2/characters/bandit.fight.png`

```text
CHARACTER: A Charcoal-burner. Build: wiry. The whole figure: a charcoal-burner turned highwayman: a soot-smudged hooded smock, a rope belt, patched trousers, rag-wrapped boots, a cloth over the lower face. Holds: a woodcutter's hatchet.
SPECIAL (cell 4): a desperate wild two-handed chop.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### A Charcoal-burner: moves

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (for the style only: this is a different person)
- **Save as:** `tools/source/pixel/sprites-v2/characters/watch.moves.png`

```text
CHARACTER: A Charcoal-burner. Build: solid. The whole figure: a City Watch guard: an open-faced steel helm with a brass rim, a navy Watch coat with brass buttons and a small brass lantern badge, a leather belt, grey trousers, boots. Holds: a short sword in the right hand and a round navy-and-brass shield on the left arm.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### A Charcoal-burner: fight

- **Attach:** `tools/source/pixel/portraits/red-gull/front-facing/portrait-red-gull.neutral.png` (for the style only: this is a different person)
- **Save as:** `tools/source/pixel/sprites-v2/characters/watch.fight.png`

```text
CHARACTER: A Charcoal-burner. Build: solid. The whole figure: a City Watch guard: an open-faced steel helm with a brass rim, a navy Watch coat with brass buttons and a small brass lantern badge, a leather belt, grey trousers, boots. Holds: a short sword in the right hand and a round navy-and-brass shield on the left arm.
SPECIAL (cell 4): a shield bash, stepping in hard.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Sergeant Brisk: moves

- **Attach:** `tools/source/pixel/portraits/brisk/front-facing/portrait-brisk.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/brisk.moves.png`

```text
CHARACTER: Sergeant Brisk. human, about 45. Brown skin; round, pleasant face gone tired, soft cheeks, short nose; brown eyes; a drooping black moustache. Black hair under an open-faced steel Watch helm with a brass rim and no crest. Collar: a navy Watch coat with brass buttons and a small brass lantern badge, a short navy cape with a brass clasp. Keep their signature colours clear: Watch navy and brass.
Build: solid, a little round. The whole figure: the Watch helm and navy coat from the portrait, a short navy cape with a brass clasp, grey trousers, boots. Holds: a longsword.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Sergeant Brisk: fight

- **Attach:** `tools/source/pixel/portraits/brisk/front-facing/portrait-brisk.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/brisk.fight.png`

```text
CHARACTER: Sergeant Brisk. human, about 45. Brown skin; round, pleasant face gone tired, soft cheeks, short nose; brown eyes; a drooping black moustache. Black hair under an open-faced steel Watch helm with a brass rim and no crest. Collar: a navy Watch coat with brass buttons and a small brass lantern badge, a short navy cape with a brass clasp. Keep their signature colours clear: Watch navy and brass.
Build: solid, a little round. The whole figure: the Watch helm and navy coat from the portrait, a short navy cape with a brass clasp, grey trousers, boots. Holds: a longsword.
SPECIAL (cell 4): a sergeant's sweeping cut, shouting an order.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Captain Roderic Hale: moves

- **Attach:** `tools/source/pixel/portraits/hale/front-facing/portrait-hale.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/hale.moves.png`

```text
CHARACTER: Captain Roderic Hale. human, mid-fifties, build broad. Fair skin; craggy, lined, tired face, deep-set grey eyes with crow's feet under thick, fierce silver brows; crooked nose; an old nick through one brow; firm weathered mouth; silver stubble. An open-faced steel helm with a brass rim and a short, stiff crest of navy horsehair running front to back; silver hair at the temples. Collar: navy Watch coat with brass buttons and a large brass lantern badge over chain mail; a navy cloak fastened at one shoulder with a brass clasp; broad, heavy shoulders. Keep their signature colours clear: Watch navy and brass.
Build: broad. The whole figure: the crested Watch helm from the portrait, a navy coat over a steel half-plate, a brass-buckled belt, armoured boots. Holds: a longsword and a navy kite shield with a brass lantern on it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Captain Roderic Hale: fight

- **Attach:** `tools/source/pixel/portraits/hale/front-facing/portrait-hale.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/hale.fight.png`

```text
CHARACTER: Captain Roderic Hale. human, mid-fifties, build broad. Fair skin; craggy, lined, tired face, deep-set grey eyes with crow's feet under thick, fierce silver brows; crooked nose; an old nick through one brow; firm weathered mouth; silver stubble. An open-faced steel helm with a brass rim and a short, stiff crest of navy horsehair running front to back; silver hair at the temples. Collar: navy Watch coat with brass buttons and a large brass lantern badge over chain mail; a navy cloak fastened at one shoulder with a brass clasp; broad, heavy shoulders. Keep their signature colours clear: Watch navy and brass.
Build: broad. The whole figure: the crested Watch helm from the portrait, a navy coat over a steel half-plate, a brass-buckled belt, armoured boots. Holds: a longsword and a navy kite shield with a brass lantern on it.
SPECIAL (cell 4): the shield raised high as a rallying signal, the sword pointed forward.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 5.3 Priority 1: the Hollowed and the knights

These have no portrait of their own; attach Grell's portrait for the style only.

#### hollowed-footman: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-footman.moves.png`

```text
CHARACTER: a Hollowed footman: an undead soldier of Doomward, ash-grey skin, empty eyes with a faint violet glow, rusted dusk plum-grey armour plates over rotten grey cloth, a notched sword and a cracked round shield.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hollowed-footman: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-footman.fight.png`

```text
CHARACTER: a Hollowed footman: an undead soldier of Doomward, ash-grey skin, empty eyes with a faint violet glow, rusted dusk plum-grey armour plates over rotten grey cloth, a notched sword and a cracked round shield.
SPECIAL (cell 4): a heavy overhead blow.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hollowed-hexer: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-hexer.moves.png`

```text
CHARACTER: a Hollowed hexer: an undead caster of Doomward, ash-grey skin, glowing violet eyes, tattered hooded plum robes with bone charms, a crooked staff topped with a violet flame.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hollowed-hexer: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-hexer.fight.png`

```text
CHARACTER: a Hollowed hexer: an undead caster of Doomward, ash-grey skin, glowing violet eyes, tattered hooded plum robes with bone charms, a crooked staff topped with a violet flame.
SPECIAL (cell 4): the staff raised, violet fire swirling.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hollowed-sapper: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-sapper.moves.png`

```text
CHARACTER: a Hollowed sapper: an undead digger, ash-grey skin, violet eye-glow, a leather apron over rags, a miner's pick, a satchel of black powder.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hollowed-sapper: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/hollowed-sapper.fight.png`

```text
CHARACTER: a Hollowed sapper: an undead digger, ash-grey skin, violet eye-glow, a leather apron over rags, a miner's pick, a satchel of black powder.
SPECIAL (cell 4): hurling a fizzing powder bomb.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### sapper-chief: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/characters/sapper-chief.moves.png`

```text
CHARACTER: the Hollowed sapper chief: bigger and broader, a battered iron helm, a heavy leather coat with iron plates, a great pick in one hand and a lantern in the other.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### sapper-chief: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/sapper-chief.fight.png`

```text
CHARACTER: the Hollowed sapper chief: bigger and broader, a battered iron helm, a heavy leather coat with iron plates, a great pick in one hand and a lantern in the other.
SPECIAL (cell 4): the pick slammed into the ground, sparks flying.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### gilded-order-knight: moves

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/characters/gilded-order-knight.moves.png`

```text
CHARACTER: a knight of the Gilded Order: polished steel plate trimmed in gold, a white tabard with a golden sun, a closed helm with a white plume, a longsword and a gold-edged kite shield.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### gilded-order-knight: fight

- **Attach:** `tools/source/pixel/portraits/grell/front-facing/portrait-grell.neutral.png` (style only), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/gilded-order-knight.fight.png`

```text
CHARACTER: a knight of the Gilded Order: polished steel plate trimmed in gold, a white tabard with a golden sun, a closed helm with a white plume, a longsword and a gold-edged kite shield.
SPECIAL (cell 4): a radiant overhead cut, the blade shining.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only: a different person): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as described, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 5.4 Priority 3: later companions

#### Valencia Morvaine: moves

- **Attach:** `tools/source/pixel/portraits/valencia/front-facing/portrait-valencia.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/valencia.moves.png`

```text
CHARACTER: Valencia Morvaine. Dawnborn vampire (born, not turned), of Morvaine, 68; looks 25. Porcelain skin, cool and bloodless; heart-shaped face, small pointed chin; sharp, bright grey eyes under arched silver brows; one corner of the mouth lifted as if about to tease. Long, straight silver hair under a slender silver circlet with a tiny dark-red stone. Fangs hidden at rest. Collar: bone-white gown with a very high, stiff standing collar that frames the jaw, thin wine-red trim on the seams; a long charcoal-black cape lined in wine red over both shoulders. Keep their signature colours clear: bone white, wine red.
Build: slender. The whole figure: the outfit from the portrait continued to a long gown to the ankles, with long sleeves and soft shoes. Holds: a slim silver dagger in the right hand.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Valencia Morvaine: fight

- **Attach:** `tools/source/pixel/portraits/valencia/front-facing/portrait-valencia.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/valencia.fight.png`

```text
CHARACTER: Valencia Morvaine. Dawnborn vampire (born, not turned), of Morvaine, 68; looks 25. Porcelain skin, cool and bloodless; heart-shaped face, small pointed chin; sharp, bright grey eyes under arched silver brows; one corner of the mouth lifted as if about to tease. Long, straight silver hair under a slender silver circlet with a tiny dark-red stone. Fangs hidden at rest. Collar: bone-white gown with a very high, stiff standing collar that frames the jaw, thin wine-red trim on the seams; a long charcoal-black cape lined in wine red over both shoulders. Keep their signature colours clear: bone white, wine red.
Build: slender. The whole figure: the outfit from the portrait continued to a long gown to the ankles, with long sleeves and soft shoes. Holds: a slim silver dagger in the right hand.
SPECIAL (cell 4): one hand raised, a ribbon of red light curling from the palm.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Corra: moves

- **Attach:** `tools/source/pixel/portraits/corra/front-facing/portrait-corra.neutral.png` (their dialogue portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/corra.moves.png`

```text
CHARACTER: Corra. human (southern isles), early fifties now; about 36 in the flashback. Tan, salt-weathered skin; broad, weathered face, apple cheeks, broad nose, wide mouth; crinkled grey eyes with deep laugh lines. Chestnut hair, grey at the temples, in a messy bun. Collar: a thick, cove-blue (soft sea-grey blue) knitted shawl round the shoulders, knotted at the front; an oatmeal blouse; a faded blue kerchief at the throat. No ring: she paid it as {sb}'s fine. Keep their signature colours clear: cove blue, oiled brown.
Build: average, sturdy. The whole figure: her knitted shawl from the portrait over a work dress and apron, sleeves rolled, boots. Holds: a coil of fishing net over one arm.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Corra: fight

- **Attach:** `tools/source/pixel/portraits/corra/front-facing/portrait-corra.neutral.png` (their dialogue portrait: the face, hair and colours to match), and the moves picture once you have it
- **Save as:** `tools/source/pixel/sprites-v2/characters/corra.fight.png`

```text
CHARACTER: Corra. human (southern isles), early fifties now; about 36 in the flashback. Tan, salt-weathered skin; broad, weathered face, apple cheeks, broad nose, wide mouth; crinkled grey eyes with deep laugh lines. Chestnut hair, grey at the temples, in a messy bun. Collar: a thick, cove-blue (soft sea-grey blue) knitted shawl round the shoulders, knotted at the front; an oatmeal blouse; a faded blue kerchief at the throat. No ring: she paid it as {sb}'s fine. Keep their signature colours clear: cove blue, oiled brown.
Build: average, sturdy. The whole figure: her knitted shawl from the portrait over a work dress and apron, sleeves rolled, boots. Holds: a coil of fishing net over one arm.
SPECIAL (cell 4): casting the net out wide in front of her.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


## 6. The player and the Soul-Bound in the world

The player and the Soul-Bound wear their class: one sprite per class and base, painted with a bald head
and fixed skin tones. The game recolours skin and eyes to the player's choice and puts their hairstyle on
top. A Stoneborn or Hearthling hero is the same sprite made shorter by the game (rows taken out, the way
a pixel artist shrinks a sprite), so there's nothing extra to paint for them.

Attach the base's front-facing portrait template for the body type (it's the same person as the creation
screen makes), and **Sera's or Kael's portrait for the style only**.

### 6.1 Priority 0: the eight base classes, man and woman (32 pictures)

#### Swordhand, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-fighter-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Swordhand (the class): a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots. Holds: a longsword and a round wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Swordhand, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-fighter-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Swordhand (the class): a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots. Holds: a longsword and a round wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a spinning two-handed sweep of the sword.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Swordhand, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-fighter-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Swordhand (the class): a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots. Holds: a longsword and a round wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Swordhand, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-fighter-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Swordhand (the class): a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots. Holds: a longsword and a round wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a spinning two-handed sweep of the sword.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Shadowstep, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-rogue-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Shadowstep (the class): a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots. Holds: a short sword in the right hand and a dagger in the left.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Shadowstep, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-rogue-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Shadowstep (the class): a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots. Holds: a short sword in the right hand and a dagger in the left.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a low crouching dash, both blades crossed.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Shadowstep, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-rogue-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Shadowstep (the class): a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots. Holds: a short sword in the right hand and a dagger in the left.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Shadowstep, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-rogue-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Shadowstep (the class): a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots. Holds: a short sword in the right hand and a dagger in the left.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a low crouching dash, both blades crossed.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lightbearer, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-cleric-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lightbearer (the class): scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots. Holds: a flanged mace and a round wooden shield with a sun painted on it.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lightbearer, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-cleric-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lightbearer (the class): scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots. Holds: a flanged mace and a round wooden shield with a sun painted on it.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the mace raised high, warm golden light pouring down.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lightbearer, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-cleric-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lightbearer (the class): scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots. Holds: a flanged mace and a round wooden shield with a sun painted on it.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lightbearer, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-cleric-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lightbearer (the class): scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots. Holds: a flanged mace and a round wooden shield with a sun painted on it.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the mace raised high, warm golden light pouring down.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Arcanist, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-wizard-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Arcanist (the class): long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots. Holds: a tall quarterstaff topped with a sky-blue crystal.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Arcanist, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-wizard-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Arcanist (the class): long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots. Holds: a tall quarterstaff topped with a sky-blue crystal.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the staff thrust forward, a burst of arcane light at its tip.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Arcanist, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-wizard-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Arcanist (the class): long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots. Holds: a tall quarterstaff topped with a sky-blue crystal.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Arcanist, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-wizard-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Arcanist (the class): long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots. Holds: a tall quarterstaff topped with a sky-blue crystal.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the staff thrust forward, a burst of arcane light at its tip.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Warden, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-paladin-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Warden (the class): chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape. Holds: a longsword and a steel kite shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Warden, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-paladin-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Warden (the class): chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape. Holds: a longsword and a steel kite shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the shield planted, the sword raised in an oath, a halo of light.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Warden, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-paladin-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Warden (the class): chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape. Holds: a longsword and a steel kite shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Warden, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-paladin-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Warden (the class): chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape. Holds: a longsword and a steel kite shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the shield planted, the sword raised in an oath, a halo of light.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Wildcaller, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-druid-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Wildcaller (the class): hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots. Holds: a gnarled quarterstaff with leaves growing from it, a small wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Wildcaller, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-druid-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Wildcaller (the class): hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots. Holds: a gnarled quarterstaff with leaves growing from it, a small wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the staff swept low, roots and leaves spiralling up.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Wildcaller, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-druid-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Wildcaller (the class): hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots. Holds: a gnarled quarterstaff with leaves growing from it, a small wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Wildcaller, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-druid-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Wildcaller (the class): hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots. Holds: a gnarled quarterstaff with leaves growing from it, a small wooden shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the staff swept low, roots and leaves spiralling up.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hexblade, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-warlock-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Hexblade (the class): dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak. Holds: a short sword etched with faint violet runes.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hexblade, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-warlock-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Hexblade (the class): dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak. Holds: a short sword etched with faint violet runes.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the blade held up, violet fire running along it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hexblade, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-warlock-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Hexblade (the class): dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak. Holds: a short sword etched with faint violet runes.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hexblade, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-warlock-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Hexblade (the class): dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak. Holds: a short sword etched with faint violet runes.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the blade held up, violet fire running along it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Skald, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bard-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Skald (the class): a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back. Holds: a rapier.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Skald, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bard-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Skald (the class): a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back. Holds: a rapier.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the rapier flourished overhead mid-song, music notes in the air.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Skald, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bard-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Skald (the class): a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back. Holds: a rapier.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Skald, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bard-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Skald (the class): a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back. Holds: a rapier.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the rapier flourished overhead mid-song, music notes in the air.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 6.2 Priority 2: the advanced classes the trainers teach (32 pictures)

#### Watchblade, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-watchblade-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Watchblade (the class): the City Watch's navy coat over scale mail, a brass lantern badge, an open-faced steel helm hung at the belt. Holds: a longsword and a round navy-and-brass shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Watchblade, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-watchblade-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Watchblade (the class): the City Watch's navy coat over scale mail, a brass lantern badge, an open-faced steel helm hung at the belt. Holds: a longsword and a round navy-and-brass shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a shield bash, a whistle in the teeth.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Watchblade, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-watchblade-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Watchblade (the class): the City Watch's navy coat over scale mail, a brass lantern badge, an open-faced steel helm hung at the belt. Holds: a longsword and a round navy-and-brass shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Watchblade, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-watchblade-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Watchblade (the class): the City Watch's navy coat over scale mail, a brass lantern badge, an open-faced steel helm hung at the belt. Holds: a longsword and a round navy-and-brass shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a shield bash, a whistle in the teeth.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Netcaster, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-netcaster-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Netcaster (the class): a fisher's oilskin coat over leather, a knitted cap tucked in the belt, rope coiled over the shoulder. Holds: a fishing spear and a weighted net.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Netcaster, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-netcaster-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Netcaster (the class): a fisher's oilskin coat over leather, a knitted cap tucked in the belt, rope coiled over the shoulder. Holds: a fishing spear and a weighted net.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the net flung wide.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Netcaster, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-netcaster-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Netcaster (the class): a fisher's oilskin coat over leather, a knitted cap tucked in the belt, rope coiled over the shoulder. Holds: a fishing spear and a weighted net.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Netcaster, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-netcaster-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Netcaster (the class): a fisher's oilskin coat over leather, a knitted cap tucked in the belt, rope coiled over the shoulder. Holds: a fishing spear and a weighted net.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the net flung wide.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Deckhand, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-deckhand-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Deckhand (the class): a striped sailor's shirt, a leather vest, a red sash, rolled trousers, boots. Holds: a cutlass.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Deckhand, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-deckhand-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Deckhand (the class): a striped sailor's shirt, a leather vest, a red sash, rolled trousers, boots. Holds: a cutlass.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a running slash off a swinging rope.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Deckhand, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-deckhand-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Deckhand (the class): a striped sailor's shirt, a leather vest, a red sash, rolled trousers, boots. Holds: a cutlass.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Deckhand, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-deckhand-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Deckhand (the class): a striped sailor's shirt, a leather vest, a red sash, rolled trousers, boots. Holds: a cutlass.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a running slash off a swinging rope.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lodge Ranger, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lodge-ranger-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lodge Ranger (the class): an olive ranger's coat over leather, a hawk-feather badge, a hood down, tall boots. Holds: a longbow, a quiver on the back.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lodge Ranger, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lodge-ranger-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lodge Ranger (the class): an olive ranger's coat over leather, a hawk-feather badge, a hood down, tall boots. Holds: a longbow, a quiver on the back.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the bow drawn, a hawk swooping past.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lodge Ranger, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lodge-ranger-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lodge Ranger (the class): an olive ranger's coat over leather, a hawk-feather badge, a hood down, tall boots. Holds: a longbow, a quiver on the back.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lodge Ranger, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lodge-ranger-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lodge Ranger (the class): an olive ranger's coat over leather, a hawk-feather badge, a hood down, tall boots. Holds: a longbow, a quiver on the back.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the bow drawn, a hawk swooping past.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Guild Battlemage, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-battlemage-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Guild Battlemage (the class): a short guild battle-coat in deep blue with silver trim over leather, bracers with runes. Holds: a quarterstaff shod in steel.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Guild Battlemage, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-battlemage-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Guild Battlemage (the class): a short guild battle-coat in deep blue with silver trim over leather, bracers with runes. Holds: a quarterstaff shod in steel.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): both hands thrust out, a lance of white light.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Guild Battlemage, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-battlemage-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Guild Battlemage (the class): a short guild battle-coat in deep blue with silver trim over leather, bracers with runes. Holds: a quarterstaff shod in steel.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Guild Battlemage, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-battlemage-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Guild Battlemage (the class): a short guild battle-coat in deep blue with silver trim over leather, bracers with runes. Holds: a quarterstaff shod in steel.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): both hands thrust out, a lance of white light.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ironvein Bulwark, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bulwark-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Ironvein Bulwark (the class): heavy chain mail with broad steel pauldrons, an iron-grey tabard with a copper anvil. Holds: a warhammer and a big steel shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ironvein Bulwark, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bulwark-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Ironvein Bulwark (the class): heavy chain mail with broad steel pauldrons, an iron-grey tabard with a copper anvil. Holds: a warhammer and a big steel shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the shield slammed down, a shockwave.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ironvein Bulwark, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bulwark-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Ironvein Bulwark (the class): heavy chain mail with broad steel pauldrons, an iron-grey tabard with a copper anvil. Holds: a warhammer and a big steel shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ironvein Bulwark, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-bulwark-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Ironvein Bulwark (the class): heavy chain mail with broad steel pauldrons, an iron-grey tabard with a copper anvil. Holds: a warhammer and a big steel shield.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): the shield slammed down, a shockwave.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ember Mender, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-ember-mender-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Ember Mender (the class): a healer's ember-orange robe over leather, a satchel of bandages, rolled sleeves. Holds: a quarterstaff wrapped in a glowing ember-bright cord.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ember Mender, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-ember-mender-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Ember Mender (the class): a healer's ember-orange robe over leather, a satchel of bandages, rolled sleeves. Holds: a quarterstaff wrapped in a glowing ember-bright cord.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): warm embers rising around the open hands.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ember Mender, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-ember-mender-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Ember Mender (the class): a healer's ember-orange robe over leather, a satchel of bandages, rolled sleeves. Holds: a quarterstaff wrapped in a glowing ember-bright cord.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ember Mender, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-ember-mender-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Ember Mender (the class): a healer's ember-orange robe over leather, a satchel of bandages, rolled sleeves. Holds: a quarterstaff wrapped in a glowing ember-bright cord.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): warm embers rising around the open hands.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lanerunner, male: moves

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lanerunner-male.moves.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lanerunner (the class): a dark leather jacket with many pockets, a scarf over the lower face, soft boots. Holds: a dagger in each hand.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lanerunner, male: fight

- **Attach:** `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-male.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lanerunner-male.fight.png`

```text
CHARACTER: the hero, a man of average build in their twenties, dressed as a Lanerunner (the class): a dark leather jacket with many pockets, a scarf over the lower face, soft boots. Holds: a dagger in each hand.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a flipping spin, both daggers out.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lanerunner, female: moves

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type)
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lanerunner-female.moves.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lanerunner (the class): a dark leather jacket with many pockets, a scarf over the lower face, soft boots. Holds: a dagger in each hand.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lanerunner, female: fight

- **Attach:** `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only) and `tools/source/pixel/templates/front-facing/portrait-template-female.png` (the body type), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/heroes/hero-lanerunner-female.fight.png`

```text
CHARACTER: the hero, a woman of average build in their twenties, dressed as a Lanerunner (the class): a dark leather jacket with many pockets, a scarf over the lower face, soft boots. Holds: a dagger in each hand.
THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the skin and eyes and adds the hairstyle the player chose on top.)
SPECIAL (cell 4): a flipping spin, both daggers out.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face and clothes in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 6.3 Priority 1: hairstyles on the hero (20 pictures)

**Wait for Claude before painting these.** Once the first hero sprites are converted, Claude makes a hair
template for each base and sheet: `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-<base>.moves.png` and
`.fight.png`, the hero's sixteen poses as flat grey silhouettes with the bald heads flat peach, on magenta,
exactly where the sprites' heads are.

For each hairstyle and base, attach the template and paste:

#### TOUSLED hair, male, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tousled-male.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: short-to-medium tousled hair, a soft messy fringe swept to one side. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TOUSLED hair, male, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tousled-male.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: short-to-medium tousled hair, a soft messy fringe swept to one side. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TOUSLED hair, female, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tousled-female.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: short-to-medium tousled hair, a soft messy fringe swept to one side. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TOUSLED hair, female, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tousled-female.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: short-to-medium tousled hair, a soft messy fringe swept to one side. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### CROPPED hair, male, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/cropped-male.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: short neat cropped hair, close at the sides. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### CROPPED hair, male, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/cropped-male.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: short neat cropped hair, close at the sides. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### CROPPED hair, female, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/cropped-female.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: short neat cropped hair, close at the sides. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### CROPPED hair, female, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/cropped-female.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: short neat cropped hair, close at the sides. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### LONG hair, male, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/long-male.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: long straight hair falling past the shoulders, parted in the middle. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### LONG hair, male, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/long-male.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: long straight hair falling past the shoulders, parted in the middle. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### LONG hair, female, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/long-female.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: long straight hair falling past the shoulders, parted in the middle. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### LONG hair, female, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/long-female.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: long straight hair falling past the shoulders, parted in the middle. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TIED BACK hair, male, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tail-male.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair tied back in a ponytail, a few loose strands framing the face. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TIED BACK hair, male, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tail-male.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair tied back in a ponytail, a few loose strands framing the face. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TIED BACK hair, female, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tail-female.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair tied back in a ponytail, a few loose strands framing the face. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### TIED BACK hair, female, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/tail-female.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair tied back in a ponytail, a few loose strands framing the face. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### BRAIDED hair, male, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/braid-male.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair in one long braid over the shoulder, a neat fringe. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### BRAIDED hair, male, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-male.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/braid-male.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair in one long braid over the shoulder, a neat fringe. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### BRAIDED hair, female, moves

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.moves.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/braid-female.moves.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair in one long braid over the shoulder, a neat fringe. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### BRAIDED hair, female, fight

- **Attach:** `tools/source/pixel/sprites-v2/hero-hair/templates/hero-head-female.fight.png`
- **Save as:** `tools/source/pixel/sprites-v2/hero-hair/braid-female.fight.png`

```text
HAIR LAYER: paint ONLY hair on this template: hair in one long braid over the shoulder, a neat fringe. Paint it on each of the eight peach heads, in the same pose as that head (falling with gravity, swinging a little in the walk and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game can colour it; outline it in the deepest grey.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. Don't move, resize or redraw them. 1536 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


Beards, hats, ears and horns on the hero sprite are drawn by Claude from the portrait parts below (they're a few pixels at sprite size).

## 7. The player's and the Soul-Bound's dialogue portraits

These are built from layers, all painted on the same front-facing template every dialogue portrait was
painted on, so they line up exactly. The templates are in `tools/source/pixel/templates/front-facing/` (made by
`tools/pixel/sprites_v2_templates.py`):

- `portrait-grid-<base>.png`: thirteen bald heads in a 4 x 4 grid, for a face's thirteen expressions;
- `portrait-layer-<base>.png`: the head and shoulders flat peach, for one hairstyle;
- `portrait-quad-layer-<base>.png`: four peach busts, for four small layers (beards, hats, ears, horns);
- `portrait-quad-<base>.png`: four grey busts, for four classes' shoulders.

Skin is painted in the four fixed skin tones and hair in neutral greys, so the game can colour them to the
player's choice; eyes have clear blue irises, which it recolours.

### 7.1 Priority 0: faces (12 pictures, thirteen expressions each)

#### Face BRIGHT, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-bright-male.png`

```text
PORTRAIT FACE, BRIGHT: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: an open, friendly face with bright wide eyes and a ready smile. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face BRIGHT, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-bright-female.png`

```text
PORTRAIT FACE, BRIGHT: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: an open, friendly face with bright wide eyes and a ready smile. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face GENTLE, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-gentle-male.png`

```text
PORTRAIT FACE, GENTLE: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: soft rounded eyes, soft brows, a kind face. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face GENTLE, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-gentle-female.png`

```text
PORTRAIT FACE, GENTLE: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: soft rounded eyes, soft brows, a kind face. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face LASHED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-lashed-male.png`

```text
PORTRAIT FACE, LASHED: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: long dark lashes and defined eyeliner, elegant arched brows. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face LASHED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-lashed-female.png`

```text
PORTRAIT FACE, LASHED: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: long dark lashes and defined eyeliner, elegant arched brows. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face STERN, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-stern-male.png`

```text
PORTRAIT FACE, STERN: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: heavy straight brows, a firm mouth, a stronger jaw. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face STERN, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-stern-female.png`

```text
PORTRAIT FACE, STERN: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: heavy straight brows, a firm mouth, a stronger jaw. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face FRECKLED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-freckled-male.png`

```text
PORTRAIT FACE, FRECKLED: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a dusting of freckles over the nose and cheeks, a lively look. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face FRECKLED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-freckled-female.png`

```text
PORTRAIT FACE, FRECKLED: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a dusting of freckles over the nose and cheeks, a lively look. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face SCARRED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-scarred-male.png`

```text
PORTRAIT FACE, SCARRED: paint a young man's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a pale old scar through one brow and down the cheek, a steady look. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Face SCARRED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/face-scarred-female.png`

```text
PORTRAIT FACE, SCARRED: paint a young woman's face on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a pale old scar through one brow and down the cheek, a steady look. BALD: no hair, no hat, no beard; plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 7.2 Priority 0: hairstyles (10 pictures)

#### Hair TOUSLED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-tousled-male.png`

```text
PORTRAIT HAIR, TOUSLED: paint ONLY hair on this front-facing template: short-to-medium tousled hair, a soft messy fringe swept to one side. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair TOUSLED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-tousled-female.png`

```text
PORTRAIT HAIR, TOUSLED: paint ONLY hair on this front-facing template: short-to-medium tousled hair, a soft messy fringe swept to one side. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair CROPPED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-cropped-male.png`

```text
PORTRAIT HAIR, CROPPED: paint ONLY hair on this front-facing template: short neat cropped hair, close at the sides. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair CROPPED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-cropped-female.png`

```text
PORTRAIT HAIR, CROPPED: paint ONLY hair on this front-facing template: short neat cropped hair, close at the sides. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair LONG, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-long-male.png`

```text
PORTRAIT HAIR, LONG: paint ONLY hair on this front-facing template: long straight hair falling past the shoulders, parted in the middle. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair LONG, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-long-female.png`

```text
PORTRAIT HAIR, LONG: paint ONLY hair on this front-facing template: long straight hair falling past the shoulders, parted in the middle. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair TIED BACK, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-tail-male.png`

```text
PORTRAIT HAIR, TIED BACK: paint ONLY hair on this front-facing template: hair tied back in a ponytail, a few loose strands framing the face. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair TIED BACK, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-tail-female.png`

```text
PORTRAIT HAIR, TIED BACK: paint ONLY hair on this front-facing template: hair tied back in a ponytail, a few loose strands framing the face. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair BRAIDED, male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-braid-male.png`

```text
PORTRAIT HAIR, BRAIDED: paint ONLY hair on this front-facing template: hair in one long braid over the shoulder, a neat fringe. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hair BRAIDED, female

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-layer-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hair-braid-female.png`

```text
PORTRAIT HAIR, BRAIDED: paint ONLY hair on this front-facing template: hair in one long braid over the shoulder, a neat fringe. Hair that falls behind the head is painted behind the shoulders; a fringe may cross the forehead but never the eyes (the eyes sit on the template's middle guide line).

Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

Leave the peach head and shoulders and the green exactly as they are: don't paint a face, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 7.3 Priority 1: beards, hats, ears and horns (four to a picture)

#### beards-male

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/beards-male.png`

```text
PORTRAIT LAYERS: BEARDS, one per bust in reading order: 1. stubble, 2. moustache, 3. beard, 4. full beard. Paint ONLY the facial hair, in neutral greys (near-white #E6E6E6 to deep #3C3C46), on the lower face where it grows; nothing else.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hats-male-1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hats-male-1.png`

```text
PORTRAIT LAYERS: HATS, one per bust in reading order: 1. a knotted bandana; 2. a weathered tricorn hat; 3. an open-faced steel helm with a brass rim; 4. a small gold crown. Paint ONLY the hat, sitting on the head as worn over short hair, in its own colours.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hats-male-2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hats-male-2.png`

```text
PORTRAIT LAYERS: HATS, one per bust in reading order: 1. a deep travelling hood that covers all the hair; 2. a slim silver circlet; 3-4. leave empty. Paint ONLY the hat, sitting on the head as worn over short hair, in its own colours.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### people-male-1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/people-male-1.png`

```text
PORTRAIT LAYERS: PEOPLES' EARS AND HORNS, one per bust in reading order: 1. long pointed Sylvan ears, replacing the human ears; 2. Emberkin curled horns, curling back and down from the temples like a ram's; 3. Emberkin swept horns, sweeping straight back from the temples; 4. Wildkin wolf ears on top of the head, furry, the human ears gone. Paint ONLY these; ears and horns in their own colours, any skin on them in the skin tones light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### people-male-2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/people-male-2.png`

```text
PORTRAIT LAYERS: PEOPLES' EARS AND HORNS, one per bust in reading order: 1. Wildkin hawk feather tufts rising from the top of the head, barred brown and cream, the human ears gone; 2. Wildkin round bear ears on top of the head, the human ears gone; 3-4. leave empty. Paint ONLY these; ears and horns in their own colours, any skin on them in the skin tones light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hats-female-1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-female.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hats-female-1.png`

```text
PORTRAIT LAYERS: HATS, one per bust in reading order: 1. a knotted bandana; 2. a weathered tricorn hat; 3. an open-faced steel helm with a brass rim; 4. a small gold crown. Paint ONLY the hat, sitting on the head as worn over short hair, in its own colours.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### hats-female-2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-female.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/hats-female-2.png`

```text
PORTRAIT LAYERS: HATS, one per bust in reading order: 1. a deep travelling hood that covers all the hair; 2. a slim silver circlet; 3-4. leave empty. Paint ONLY the hat, sitting on the head as worn over short hair, in its own colours.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### people-female-1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-female.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/people-female-1.png`

```text
PORTRAIT LAYERS: PEOPLES' EARS AND HORNS, one per bust in reading order: 1. long pointed Sylvan ears, replacing the human ears; 2. Emberkin curled horns, curling back and down from the temples like a ram's; 3. Emberkin swept horns, sweeping straight back from the temples; 4. Wildkin wolf ears on top of the head, furry, the human ears gone. Paint ONLY these; ears and horns in their own colours, any skin on them in the skin tones light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### people-female-2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-layer-female.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/people-female-2.png`

```text
PORTRAIT LAYERS: PEOPLES' EARS AND HORNS, one per bust in reading order: 1. Wildkin hawk feather tufts rising from the top of the head, barred brown and cream, the human ears gone; 2. Wildkin round bear ears on top of the head, the human ears gone; 3-4. leave empty. Paint ONLY these; ears and horns in their own colours, any skin on them in the skin tones light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535.

Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 7.4 Priority 1: the class outfits at the shoulders (4 pictures)

#### Outfits male 1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/outfits-male-1.png`

```text
PORTRAIT OUTFITS, one per bust in reading order, painted over the grey neck and shoulders as the collar and shoulders of the outfit, as a dialogue portrait shows them: 1. Swordhand: a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots; 2. Shadowstep: a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots; 3. Lightbearer: scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots; 4. Arcanist: long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots.

Leave the grey heads exactly as they are (no face, no hair) and the green as it is. Don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Outfits male 2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/outfits-male-2.png`

```text
PORTRAIT OUTFITS, one per bust in reading order, painted over the grey neck and shoulders as the collar and shoulders of the outfit, as a dialogue portrait shows them: 1. Warden: chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape; 2. Wildcaller: hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots; 3. Hexblade: dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak; 4. Skald: a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back.

Leave the grey heads exactly as they are (no face, no hair) and the green as it is. Don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Outfits female 1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/outfits-female-1.png`

```text
PORTRAIT OUTFITS, one per bust in reading order, painted over the grey neck and shoulders as the collar and shoulders of the outfit, as a dialogue portrait shows them: 1. Swordhand: a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, leather gloves, sturdy boots; 2. Shadowstep: a fitted dark-teal leather jerkin, a hood down around the shoulders, belts with pouches, dark trousers, soft boots; 3. Lightbearer: scale mail under a white-and-gold surcoat with a golden sun, a white half-cape, armoured boots; 4. Arcanist: long periwinkle mage robes with gold trim and wide sleeves, a sash with scroll-cases, soft boots.

Leave the grey heads exactly as they are (no face, no hair) and the green as it is. Don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Outfits female 2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-quad-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portrait-parts/outfits-female-2.png`

```text
PORTRAIT OUTFITS, one per bust in reading order, painted over the grey neck and shoulders as the collar and shoulders of the outfit, as a dialogue portrait shows them: 1. Warden: chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver tower, a short blue cape; 2. Wildcaller: hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, wrapped boots; 3. Hexblade: dark plum leather armour with crimson accents and silver buckles, a tattered plum half-cloak; 4. Skald: a bright crimson doublet over leather armour, a feathered cap tucked in the belt, high boots, a lute on the back.

Leave the grey heads exactly as they are (no face, no hair) and the green as it is. Don't move or resize anything. 1024 x 1024.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 7.5 Priority 0: finished hero portraits (12 pictures, thirteen expressions each)

The player and the Soul-Bound pick one of these instead of a portrait stacked from layers. Each is one
whole person: face, hair and plain clothes painted together, so nothing lines up wrong. Skin is in the
four fixed tones, hair in greys and irises blue, so the game can still recolour them.

#### Hero portrait, male 1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-1.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: an open, friendly face with bright wide eyes and a ready smile; short-to-medium tousled hair, a soft messy fringe swept to one side. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, male 2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-2.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: heavy straight brows, a firm mouth, a stronger jaw; short neat cropped hair, close at the sides. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, male 3

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-3.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: soft rounded eyes, soft brows, a kind face; long straight hair falling past the shoulders, parted in the middle. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, male 4

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-4.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a dusting of freckles over the nose and cheeks, a lively look; hair tied back in a ponytail, a few loose strands framing the face. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, male 5

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-5.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a pale old scar through one brow and down the cheek, a steady look; hair in one long braid over the shoulder, a neat fringe. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, male 6

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/kael/front-facing/portrait-kael.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-male-6.png`

```text
HERO PORTRAIT: paint a young man on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: long dark lashes and defined eyeliner, elegant arched brows; short-to-medium tousled hair, a soft messy fringe swept to one side. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 1

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-1.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: an open, friendly face with bright wide eyes and a ready smile; long straight hair falling past the shoulders, parted in the middle. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 2

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-2.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: soft rounded eyes, soft brows, a kind face; hair in one long braid over the shoulder, a neat fringe. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 3

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-3.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: long dark lashes and defined eyeliner, elegant arched brows; hair tied back in a ponytail, a few loose strands framing the face. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 4

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-4.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a dusting of freckles over the nose and cheeks, a lively look; short-to-medium tousled hair, a soft messy fringe swept to one side. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 5

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-5.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: heavy straight brows, a firm mouth, a stronger jaw; short neat cropped hair, close at the sides. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hero portrait, female 6

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/sera/front-facing/portrait-sera.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hero-female-6.png`

```text
HERO PORTRAIT: paint a young woman on each of the thirteen bald heads, front-facing as the template is, the same person in every cell: a pale old scar through one brow and down the cheek, a steady look; long straight hair falling past the shoulders, parted in the middle. Plain human ears. Clothes: a simple cream linen shirt with an open collar under a brown leather travelling jerkin, the same in every cell. The thirteen expressions in reading order, one per head: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. Keep each head exactly where and as big as the template's; the last three cells stay empty green.

Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the game can colour it.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


## 8. Townsfolk: standing NPCs (one picture each)

Everyone here mostly stands where they are, the way NPCs stand in a fantasy MMO town; the game idles
them with a breath and a blink, shows the talk pose while they speak, and uses the step when a scene
walks them somewhere. Priority 2, in the order a player meets them.

#### Captain Odelle Marsh

- **Attach:** `tools/source/pixel/portraits/odelle/front-facing/portrait-odelle.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/odelle.stand.png`

```text
CHARACTER: Captain Odelle Marsh. human, about 40. Deep umber skin; lean, strong face, firm jaw, straight nose, set mouth with a cheeky twist, small old scar on the chin; level brown eyes under straight brows; a small gold hoop in one ear. Black hair tied back in a tail under a weathered black tricorn with thin gold trim. Collar: a white linen shirt open at the neck, a fitted crimson waistcoat with brass buttons, a long charcoal sea-coat with the cuffs turned back.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Old Tomas

- **Attach:** `tools/source/pixel/portraits/tomas/front-facing/portrait-tomas.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/tomas.stand.png`

```text
CHARACTER: Old Tomas. human, about 70 (fifty years a fisherman). Tan, wind-burned skin; deeply lined, gentle face, drooping lids over kind sky-blue eyes, bushy white brows, big nose, hollowed cheeks, thin gentle mouth; white stubble. White hair under a snug, dark-blue knitted fisherman's cap rolled at the brim. Collar: a thick grey knitted jumper, darned, under a sleeveless mustard oilskin smock, cracked and patched.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Questmaster Fennick

- **Attach:** `tools/source/pixel/portraits/fennick/front-facing/portrait-fennick.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/fennick.stand.png`

```text
CHARACTER: Questmaster Fennick. human, about 45. Fair skin; round, pleasant face, soft cheeks, short nose, small contented smile; kind grey eyes with laugh lines behind small round spectacles; a neat silver moustache. Silver hair with a tidy side parting, a quill tucked behind one ear. Collar: an oatmeal shirt with black sleeve garters, a mustard-ochre waistcoat with a watch chain; ink-stained fingers.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Netty the Net-Mender

- **Attach:** `tools/source/pixel/portraits/netty/front-facing/portrait-netty.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/netty.stand.png`

```text
CHARACTER: Netty the Net-Mender. human, about 55. Tan, freckled skin; broad, weathered face, apple cheeks, wide good-humoured mouth; crinkled green eyes. Silver hair in a braided crown. Collar: a cream blouse, a teal laced bodice-waistcoat.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Maud Tolley

- **Attach:** `tools/source/pixel/portraits/maud/front-facing/portrait-maud.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/maud.stand.png`

```text
CHARACTER: Maud Tolley. human, about 75. Fair skin; soft, round, kindly face with many fine wrinkles, small nose, sweet tired smile; gentle grey eyes in deep creases. Silver hair in a low bun. Collar: a plain grey-brown wool dress with a muted mauve-grey knitted shawl crossed over both shoulders; her late husband Edric's flat cap held to her chest.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Pip the Potboy

- **Attach:** `tools/source/pixel/portraits/pip/front-facing/portrait-pip.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/pip.stand.png`

```text
CHARACTER: Pip the Potboy. Hearthling (a small, round-faced, child-sized folk), about 17, build small. Fair, freckled skin; smooth, eager face, soft jaw, straight nose a little big for it; wide-open brown eyes darting sideways. Short, messy copper hair. Small build. Collar: a cream shirt with rolled sleeves under a charcoal waistcoat; the bib of a long, stained leather apron.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Osric Penhallow

- **Attach:** `tools/source/pixel/portraits/osric/front-facing/portrait-osric.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/osric.stand.png`

```text
CHARACTER: Osric Penhallow. human, about 45. Porcelain skin; round, pleasant face, soft cheeks, short nose; anxious brown eyes; a neat black moustache. Black hair with a careful side parting. Collar: a white shirt with full sleeves, an embroidered dusty-plum waistcoat (keep it dusty, away from Crane's plum), a tailor's tape round his neck, a short lavender cape with a small silver clasp.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Wren

- **Attach:** `tools/source/pixel/portraits/wren/front-facing/portrait-wren.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/wren.stand.png`

```text
CHARACTER: Wren. Hearthling (a small, round-faced, child-sized folk), drawn child-sized, about 11, build small. Brown skin with freckles; round child's face, small snub nose, full cheeks, a quick, cheeky look; big bright amber eyes. Black hair scraped back into a scruffy short tail. Collar: an oatmeal shirt under a charcoal waistcoat far too big for her; a scrap of grey cloak round the shoulders; a coin walking across her knuckles.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lark the Busker

- **Attach:** `tools/source/pixel/portraits/lark/front-facing/portrait-lark.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/lark.stand.png`

```text
CHARACTER: Lark the Busker. Sylvan (a long-lived fantasy people with long, pointed ears), looks mid-twenties. Porcelain skin; narrow, sharp-featured face, high cheekbones, a knowing half-smile; keen hazel eyes. Pointed Sylvan ears; straight copper hair to the shoulders. Collar: a blush-pink shirt with billowing sleeves, a rose waistcoat, a short lavender cape with a silver clasp; a lute's neck over one shoulder.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ilsa Fenwright

- **Attach:** `tools/source/pixel/portraits/ilsa/front-facing/portrait-ilsa.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/ilsa.stand.png`

```text
CHARACTER: Ilsa Fenwright. human, about 24. Golden skin; open, likeable oval face, straight nose, friendly mouth; warm green eyes. Copper hair in a braid down the back. Collar: a cream blouse, a teal laced bodice-waistcoat; an armful of scrolls up to her chin.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Ranger Tamsin

- **Attach:** `tools/source/pixel/portraits/tamsin/front-facing/portrait-tamsin.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/tamsin.stand.png`

```text
CHARACTER: Ranger Tamsin. Wildkin (hawk), about 40. Tan skin; lean, strong face, firm jaw, straight nose, set mouth, small chin scar, a thin pale scar through one brow and down the cheek; level amber eyes. Two swept-back tufts of barred brown-and-cream feathers rise from the top of her head in place of ears. Chestnut hair pulled back tight. Collar: an olive ranger's coat with a moss-green collar over a forest-green leather jerkin and an oatmeal shirt; a short teal ranger's cloak; the Lodge's hawk on her shoulder (optional). Keep their signature colours clear: the Lodge's moss green.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Guardsman Oswin

- **Attach:** `tools/source/pixel/portraits/oswin/front-facing/portrait-oswin.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/oswin.stand.png`

```text
CHARACTER: Guardsman Oswin. human, about 24. Fair skin; open, likeable oval face, straight nose, steady blue eyes; copper hair under a polished steel helm with a gold-trimmed brim and a short navy plume. Collar: a navy tabard with a large gold sun over polished mail, steel pauldrons edged in gold, a white sash, an ochre-gold cloak.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Sister Hesper

- **Attach:** `tools/source/pixel/portraits/hesper/front-facing/portrait-hesper.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/hesper.stand.png`

```text
CHARACTER: Sister Hesper. human, about 75. Deep umber skin; soft, round, kindly face with fine wrinkles, small nose, sweet tired smile; gentle brown eyes. Long, straight silver hair. Collar: a white blouse, an ochre tabard-tunic with a small gold sun embroidered on the chest, an ochre shawl.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Pedlar Mags

- **Attach:** `tools/source/pixel/portraits/mags/front-facing/portrait-mags.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/mags.stand.png`

```text
CHARACTER: Pedlar Mags. unstated; Stoneborn, about 55. Tan, sun-browned skin; broad, weathered face, apple cheeks, broad nose, wide good-humoured mouth; crinkled brown eyes with deep laugh lines. Silver hair under a battered wide straw hat. Collar: a man's old green coat with deep pockets, a striped scarf, a smooth grey stone with a hole in it on a cord at the neck, pack-frame straps over the shoulders.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hedda

- **Attach:** `tools/source/pixel/portraits/hedda/front-facing/portrait-hedda.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/hedda.stand.png`

```text
CHARACTER: Hedda. human (Doomward), about 40. Tan skin, gaunt with hunger; lean, strong face, firm jaw, straight nose, set mouth, small old chin scar; level brown eyes. Chestnut hair pulled back tight. Collar: an oatmeal shirt patched with sacking, a charcoal wool waistcoat, a coarse blanket worn round the shoulders as a cloak. "Sacking, charcoal and oat."
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lise

- **Attach:** `tools/source/pixel/portraits/refugee-child/front-facing/portrait-refugee-child.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/refugee-child.stand.png`

```text
CHARACTER: Lise. human (Doomward), 12 (the aged variant is 46), build child. Tan skin with freckles; round child's face, small snub nose, full cheeks, a shy, wary look; big bright brown eyes. Chestnut hair in two plaits. Collar: an oversized oatmeal smock belted with rope, a small charcoal shawl round the shoulders; a rag doll held under her chin.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Old Aurek

- **Attach:** `tools/source/pixel/portraits/refugee-1/front-facing/portrait-refugee-1.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/refugee-1.stand.png`

```text
CHARACTER: Old Aurek. human (Doomward), about 70. Tan skin; deeply lined, gentle face, hollowed cheeks, big nose; kind grey eyes under bushy white brows. Bald, with wisps of white; a long white beard. Collar: a faded black wool coat with mismatched patches, a charcoal scarf, a blanket round the shoulders.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Teodor

- **Attach:** `tools/source/pixel/portraits/refugee-2/front-facing/portrait-refugee-2.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/refugee-2.stand.png`

```text
CHARACTER: Teodor. human (Doomward), about 17. Brown skin, fever-flushed and sweaty; smooth young face, soft jaw; brown eyes; short, messy black hair; patchy stubble. Collar: a faded black patched wool coat, a charcoal scarf, a blanket round the shoulders; a tin cup.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Yselle the Glassblower

- **Attach:** `tools/source/pixel/portraits/refugee-3/front-facing/portrait-refugee-3.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/refugee-3.stand.png`

```text
CHARACTER: Yselle the Glassblower. Stoneborn (a short, very broad, sturdy mountain people), about 35, build stout. Golden, freckled skin with a smudge of ash across the cheek and brow; soft, round face, small kind mouth; amber eyes. Copper hair in a braid down the back. Collar: a blush-pink linen shirt with rolled sleeves, a teal waistcoat, a scorched leather apron bib; hands bandaged to the wrist in clean linen.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Princess Elara Aurelian

- **Attach:** `tools/source/pixel/portraits/elara/front-facing/portrait-elara.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/elara.stand.png`

```text
CHARACTER: Princess Elara Aurelian. human (the Aurelian royal line), 24. Fair skin; fine oval face, high cheekbones, narrow nose, composed unsmiling mouth; clear, cool grey eyes under straight, elegant black brows. Black hair, long and pinned back at the nape for riding with a few strands loose, under a slim gold circlet with a small sapphire at the brow. Collar: a fitted deep royal-blue riding coat with a high collar trimmed in sun gold and a double row of small gold buttons; a white shirt at the throat; a short royal-blue cape over the left shoulder only, fastened with a gold sun-shaped clasp. Keep their signature colours clear: royal blue, sun gold.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### King Leon

- **Attach:** `tools/source/pixel/portraits/leon/front-facing/portrait-leon.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/leon.stand.png`

```text
CHARACTER: King Leon. human (Aurelian), early sixties. Fair skin; deeply lined, gentle face, drooping lids over kind grey eyes, bushy silver brows, big nose, hollowed cheeks, thin gentle mouth. Silver hair swept back to the collar and a short, neat silver beard. A small, plain gold crown, a simple band with low points and one ruby at the front. Collar: a broad ermine collar (white fur with small black tips) over a white robe-coat trimmed in sun gold, a gold sash across it; a heavy navy cloak falling behind. Keep their signature colours clear: white, sun gold.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Lord Chancellor Vesper Crane

- **Attach:** `tools/source/pixel/portraits/crane/front-facing/portrait-crane.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/crane.stand.png`

```text
CHARACTER: Lord Chancellor Vesper Crane. human, about 50, build tall, very thin. Porcelain skin; long, narrow, refined face, high cheekbones, long straight nose, thin lips held in a polite, guarded line; cool, heavy-lidded grey eyes under finely arched black brows; a thin, precise black moustache. Glossy black hair slicked straight back. Collar: a floor-length plum coat, close at the chest, with a high standing collar, silver trim and a column of small silver buttons; a dark-grey waistcoat; a white stock at the throat. silver rings, one a signet set with a small black cube. Keep their signature colours clear: plum, silver.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Royal Messenger

- **Attach:** `tools/source/pixel/portraits/royal-messenger/front-facing/portrait-royal-messenger.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/royal-messenger.stand.png`

```text
CHARACTER: Royal Messenger. The royal messenger: human, about 22, slight. Fair skin; boyish face, a pointed chin, freckles; anxious light-brown eyes. Neat brown hair in a short bob under a navy cap with a gold sun badge. Collar: a navy-and-gold royal livery tabard with a gold sun on the chest, a short navy shoulder cape, the strap of a leather dispatch satchel across the chest.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Royal Guard

- **Attach:** `tools/source/pixel/portraits/royal-guard/front-facing/portrait-royal-guard.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/royal-guard.stand.png`

```text
CHARACTER: Royal Guard. A royal guard: human, about 45, solid. Tan skin; square, weathered face, a short greying beard; patient grey eyes. A polished steel helm with cheek guards and a navy plume, a little hair showing at the temples. Collar: a steel gorget and the top of a breastplate edged in gold, a navy cloak fastened with a gold sun clasp.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hessa the Barkeep

- **Attach:** `tools/source/pixel/portraits/anvil-barkeep/front-facing/portrait-anvil-barkeep.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/anvil-barkeep.stand.png`

```text
CHARACTER: Hessa the Barkeep. Wildkin (bear), about 55, build big. Golden skin; broad, weathered face, apple cheeks, wide mouth; crinkled brown eyes; a thin pale scar through one brow and down the cheek. Two small, round, furry bear's ears on top of the head; black hair pulled back tight. Collar: a cream shirt with rolled sleeves, a charcoal waistcoat, the bib of a long, stained leather apron.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Lookout

- **Attach:** `tools/source/pixel/portraits/lookout/front-facing/portrait-lookout.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/lookout.stand.png`

```text
CHARACTER: The Lookout. The lookout: human, about 19, wiry. Sun-browned skin; long face, a sunburnt nose, a gap in his front teeth; wide blue eyes. Wind-tangled sandy hair under a knitted navy watch cap. Collar: a cream-and-navy striped sailor's shirt, a salt-stained short canvas jacket, a brass spyglass on a strap across the chest.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Smith of Halden's Forge

- **Attach:** `tools/source/pixel/portraits/smith/front-facing/portrait-smith.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/smith.stand.png`

```text
CHARACTER: The Smith of Halden's Forge. The smith: human, about 40, broad and heavy-shouldered. Ruddy skin with smudges of soot on one cheek; square face, a broken nose, a short dark beard; steady grey eyes under heavy brows. Close-cropped dark hair. Collar: a sleeveless charcoal work shirt, the bib and straps of a scorched brown leather apron, a red neckerchief knotted at the throat.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Chandler

- **Attach:** `tools/source/pixel/portraits/shopkeeper/front-facing/portrait-shopkeeper.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/shopkeeper.stand.png`

```text
CHARACTER: The Chandler. human, about 60, thin and upright. Pale, fine-lined skin; narrow face, a sharp nose with round wire spectacles on it, thin lips; pale blue eyes. Grey hair in a neat bun stuck through with a pencil. Collar: a high-necked cream blouse with a cameo brooch, a dark green knitted shawl, a ring of iron keys on a cord round the neck.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Innkeeper

- **Attach:** `tools/source/pixel/portraits/innkeeper/front-facing/portrait-innkeeper.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/innkeeper.stand.png`

```text
CHARACTER: The Innkeeper. The innkeeper: human, about 55, stout. Rosy, weathered skin; round face, ruddy cheeks, a bushy grey moustache; twinkling hazel eyes. Bald on top with grey hair round the sides. Collar: a cream shirt with the collar open and sleeves rolled, a wine-red waistcoat, a checked linen towel thrown over one shoulder.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Flower Seller

- **Attach:** `tools/source/pixel/portraits/flower-seller/front-facing/portrait-flower-seller.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/flower-seller.stand.png`

```text
CHARACTER: The Flower Seller. The flower seller: human, about 20. Fair, freckled skin; heart-shaped face, a small nose, pink cheeks; soft green eyes. Strawberry-blonde hair in a loose side braid with a white daisy tucked in, a straw sun hat pushed back on the head. Collar: a pink cotton dress with a square neck, the bib of a cream apron, a sprig of lavender pinned at the chest.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Spice Seller

- **Attach:** `tools/source/pixel/portraits/spice-seller/front-facing/portrait-spice-seller.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/spice-seller.stand.png`

```text
CHARACTER: The Spice Seller. The spice seller: human, about 30. Warm brown skin; oval face, high cheekbones, a small gold nose stud, a wide smile; dark, lively eyes lined with kohl. Black hair wrapped in a teal headscarf hung with small gold coins along its edge; gold hoop earrings. Collar: a saffron-yellow blouse, a teal shawl embroidered with gold leaves.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Trader

- **Attach:** `tools/source/pixel/portraits/trader/front-facing/portrait-trader.neutral.png` (their dialogue portrait)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/trader.stand.png`

```text
CHARACTER: The Trader. human, about 45, plump. Olive skin; round, cheerful face, full cheeks, a waxed black moustache curled at the ends; bright, quick brown eyes. Dark curly hair under a soft sky-blue velvet cap with a short pheasant feather. Collar: a mustard silk shirt, a sky-blue brocade waistcoat with brass buttons, a cloth measuring tape hung round the neck.
The whole figure: continue the outfit in the portrait down to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes that suit them), holding whatever their work suggests.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


### 8.1 Priority 1: the side quests' new people (portrait first, then the sprite)

These four speak in the side quests and have no dialogue portrait yet. Paint the portrait first (all
thirteen expressions on the grid template, in the style of the cast's portraits), then the sprite, attaching
the new portrait the way every other card attaches theirs.

#### Hob of Fernhollow: portrait

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/tomas/front-facing/portrait-tomas.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/hob.png`

```text
DIALOGUE PORTRAIT: Hob of Fernhollow, a charcoal-burner turned highwayman, human, about 40, wiry and worn out; soot-smudged tan skin, a patchy short black beard, tired dark eyes, black hair under a soot-stained hood pushed back; a patched charcoal-grey smock with a rope belt. Paint this person's front-facing dialogue portrait on each of the thirteen busts, head and shoulders, exactly where and as big as the template's busts, the same person in every cell, with hair, clothes and colours as described. The thirteen expressions in reading order: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. The last three cells stay empty green.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hob of Fernhollow: moves

- **Attach:** `tools/source/pixel/sprites-v2/portraits/hob.png` (their new portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/characters/hob.moves.png`

```text
CHARACTER: Hob of Fernhollow, a charcoal-burner turned highwayman, human, about 40, wiry and worn out; soot-smudged tan skin, a patchy short black beard, tired dark eyes, black hair under a soot-stained hood pushed back; a patched charcoal-grey smock with a rope belt.
Build: wiry. The whole figure: the soot-stained hood and patched charcoal-grey smock, a rope belt, patched trousers, rag-wrapped boots. Holds: a felling axe in both hands.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):
1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.
2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle breath; tiny difference).
3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.
4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.
5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.
6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.
7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.
8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### Hob of Fernhollow: fight

- **Attach:** `tools/source/pixel/sprites-v2/portraits/hob.png` (their new portrait: the face, hair and colours to match), and the moves picture
- **Save as:** `tools/source/pixel/sprites-v2/characters/hob.fight.png`

```text
CHARACTER: Hob of Fernhollow, a charcoal-burner turned highwayman, human, about 40, wiry and worn out; soot-smudged tan skin, a patchy short black beard, tired dark eyes, black hair under a soot-stained hood pushed back; a patched charcoal-grey smock with a rope belt.
Build: wiry. The whole figure: the soot-stained hood and patched charcoal-grey smock, a rope belt, patched trousers, rag-wrapped boots. Holds: a felling axe in both hands.
SPECIAL (cell 4): a heavy two-handed overhead chop with the axe.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the bottom of the cell. FACING RIGHT in every cell. In reading order:
1. READY: combat stance, knees bent, weight forward, weapon up in guard.
2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the quiver; a caster gathers both hands at the hip).
3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body (an archer looses, the bow arm straight; a caster thrusts both palms forward).
4. SPECIAL: the character's big move, described on the card.
5. BLOCK: braced, the shield or weapon held across the body, leaning into it.
6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.
7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them (this figure is long and low; keep it inside its cell).
8. VICTORY: standing tall, the weapon or a fist raised high, smiling.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Carter: portrait

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/tomas/front-facing/portrait-tomas.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/carter.png`

```text
DIALOGUE PORTRAIT: The Carter, a carter from the festival square, human, about 50, round and cheerful; ruddy fair skin, a grey walrus moustache, a flat cap, a mustard waistcoat over a shirt with rolled sleeves, a coiled whip at the belt. Paint this person's front-facing dialogue portrait on each of the thirteen busts, head and shoulders, exactly where and as big as the template's busts, the same person in every cell, with hair, clothes and colours as described. The thirteen expressions in reading order: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. The last three cells stay empty green.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Carter: standing

- **Attach:** `tools/source/pixel/sprites-v2/portraits/carter.png` (their new portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/carter.stand.png`

```text
CHARACTER: The Carter, a carter from the festival square, human, about 50, round and cheerful; ruddy fair skin, a grey walrus moustache, a flat cap, a mustard waistcoat over a shirt with rolled sleeves, a coiled whip at the belt.
The whole figure, head to feet, as described.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Harbour Girl: portrait

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-female.png` and `tools/source/pixel/portraits/odelle/front-facing/portrait-odelle.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/harbour-brat.png`

```text
DIALOGUE PORTRAIT: The Harbour Girl, a harbour girl of about ten, quick and barefoot; tan freckled skin, a mess of sun-bleached brown hair tied with string, a patched oversized sailor's shirt and rolled trousers, a grey gull feather behind one ear; she's a child, small and slight. Paint this person's front-facing dialogue portrait on each of the thirteen busts, head and shoulders, exactly where and as big as the template's busts, the same person in every cell, with hair, clothes and colours as described. The thirteen expressions in reading order: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. The last three cells stay empty green.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Harbour Girl: standing

- **Attach:** `tools/source/pixel/sprites-v2/portraits/harbour-brat.png` (their new portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/harbour-brat.stand.png`

```text
CHARACTER: The Harbour Girl, a harbour girl of about ten, quick and barefoot; tan freckled skin, a mess of sun-bleached brown hair tied with string, a patched oversized sailor's shirt and rolled trousers, a grey gull feather behind one ear; she's a child, small and slight.
The whole figure, head to feet, as described.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Tally Clerk: portrait

- **Attach:** `tools/source/pixel/templates/front-facing/portrait-grid-male.png` and `tools/source/pixel/portraits/tomas/front-facing/portrait-tomas.neutral.png` (style only)
- **Save as:** `tools/source/pixel/sprites-v2/portraits/tally-clerk.png`

```text
DIALOGUE PORTRAIT: The Tally Clerk, a warehouse tally-clerk, human, about 35, thin and fussy; pale skin, small spectacles, slicked dark hair, a pencil behind the ear, sleeve garters, a brown waistcoat, ink-stained fingers, a ledger board under one arm. Paint this person's front-facing dialogue portrait on each of the thirteen busts, head and shoulders, exactly where and as big as the template's busts, the same person in every cell, with hair, clothes and colours as described. The thirteen expressions in reading order: 1. neutral, 2. smile, 3. grin, 4. laugh, 5. smirk, 6. sad, 7. worried, 8. afraid, 9. shock, 10. angry, 11. disgust, 12. cold, 13. tired. The last three cells stay empty green.

STYLE: Pixel art in exactly the style of the attached dialogue portrait (style only): crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Match the attached portrait's style, not its person.

The background is flat pure green #00FF00, like the template's. 1024 x 1024.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


#### The Tally Clerk: standing

- **Attach:** `tools/source/pixel/sprites-v2/portraits/tally-clerk.png` (their new portrait: the face, hair and colours to match)
- **Save as:** `tools/source/pixel/sprites-v2/npcs/tally-clerk.stand.png`

```text
CHARACTER: The Tally Clerk, a warehouse tally-clerk, human, about 35, thin and fussy; pale skin, small spectacles, slicked dark hair, a pencil behind the ear, sleeve garters, a brown waistcoat, ink-stained fingers, a ledger board under one arm.
The whole figure, head to feet, as described.

STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the portrait, in every pose.

SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, 384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size (about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy MMO town. In order:
1. STAND: relaxed and natural, in character, holding what they hold.
2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.
3. TALK: the same stance, one hand gesturing, mouth open as if speaking.
4. STEP: one walking step, the near foot forward, for when a scene moves them.

The background is flat pure magenta #FF00FF everywhere, with nothing else on it.

AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; anything cropped by a cell's edge; a second character; changing the design, colours or size between poses; any other game's characters, names or logos.
```


## 9. Fix-up prompts

Paste one of these in the same chat, with the picture that came back attached.

```text
FIX THE SIZE: this must be exactly 1536 x 1024 (or 1024 x 1024 for a portrait part), with every figure
whole inside its cell and all of them the same size. Redraw it at that size; change nothing else.
```

```text
FIX THE FACING: every figure must face RIGHT. Redraw the ones facing left, changing nothing else.
```

```text
FIX THE BACKGROUND: the background must be flat pure magenta #FF00FF (green #00FF00 for portrait parts),
one flat colour, no texture, no shadow, no gradient. Change nothing else.
```

```text
FIX THE FACE: the face must be the same person as the attached portrait in every pose: same eyes, brows,
nose, mouth and hair. Redraw the faces that drifted, changing nothing else.
```

```text
FIX THE PIXELS: crisper pixel art: bigger, cleaner square pixels, flat colours, a clean one-pixel outline,
no soft painting, no tiny noisy detail. Same poses, same design.
```

## 10. Checklist

Tick a file when it's saved. Claude converts in this order too.

| Priority | Pictures | What |
| --- | --- | --- |
| 0 | 8 | Sera, Mira, Kael, Brannock (moves + fight) |
| 0 | 32 | the eight base classes' heroes, man and woman (moves + fight) |
| 0 | 22 | portrait faces (12) and hairstyles (10) |
| 1 | 12 | Red Gull thug, Grell, the charcoal-burners, the Watch, Brisk, Hale |
| 1 | 10 | the Hollowed (footman, hexer, sapper, chief) and the Gilded knight |
| 1 | 20 | hairstyles on the hero (after Claude's templates) |
| 1 | 9 | beards, hats, ears and horns; the class outfits at the shoulders (4) |
| 2 | 32 | the advanced classes' heroes |
| 1 | 9 | the side quests' new people: four portraits, Hob's two sprite pictures, three standing |
| 2 | 33 | standing townsfolk |
| 3 | 4 | Valencia and Corra |
