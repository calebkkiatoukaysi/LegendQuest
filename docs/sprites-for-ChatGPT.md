# Sprites for ChatGPT: characters, armour, weapons and enemies (ready-to-paste prompts)

This brief is how ChatGPT paints **every sprite in the game** as pixel art that **matches the rooms' backgrounds**:
the two bodies, faces (with the same 13 expressions for every customised face, §7.4), hair, beards and extras, every outfit and armour, helms and hats, capes, weapons and shields,
the humanoid enemies, and the creatures. It replaces the code-drawn pixel kit's pieces one by one as each picture is
painted and Claude converts it. Until then the kit's own drawing stays in the game, so nothing breaks half-way.

**Gear stays swappable, as in any fantasy RPG.** Everyone in the game is one body on one skeleton. An outfit, a helm, a
cape, a weapon and a shield are separate pieces, and any of them goes on anyone. That only works if every piece is
painted **on the game's own template**: the bare body in the game's fixed pose, at the game's fixed size. Claude cuts
each painting into the skeleton's pieces (head, torso, upper and lower arms and legs, hands, feet) by the body under
it, so a breastplate from one picture and a helm from another always line up. **Never paint a sprite on a blank
canvas, never move or resize the template's body, and never paint a whole character with its gear in one picture.**

Read §1 and §2 once. §3 is how to work. §4 has the four blocks pasted into every prompt. §5 to §11 are the cards.

---

## 1. Rules

1. **Original content only.** No prompt names a game, studio, artist, film or brand, and no other game's pictures are
   ever attached or traced. The style is described in words (§4.1).
2. **Always paint on the template the card names** (§2). The templates are in `tools/source/characters/`.
3. **One picture per message**, at exactly the template's size (1024 × 1536 or 1536 × 1024). If it comes back
   cropped, zoomed, shifted or redrawn bigger, use **Fix the size** (§12).
4. **Name each file exactly as the card says** and save it where the card says. Claude's tools find pictures by name.
5. **Every file is credited** in `ASSETS.md` as supplied by the owner and made in ChatGPT, with the tool that
   converted it.
6. **No black anywhere in a sprite.** Shadows are deep violet, plum or brown; "black" cloth or iron is painted as dusk
   plum-grey, and outlines are deep brown-violet. Navy is fine on clothes.
7. **Game balance doesn't change.** How a sprite looks never changes how it fights.

---

## 2. The size and the grid (why these numbers)

The game draws its world at **800 × 450 art pixels**, blown up ×2 with hard edges. A standard adult stands **98 art
pixels** tall from soles to crown.

**The sprites are chunky on purpose.** They're drawn like the game's first sprites (the 32 × 48 townsfolk and
paper-doll sheets): **one sprite pixel is a 2 × 2 block of art pixels**, so a standard adult is about **49 sprite
pixels** tall. That's half the detail of the rooms, so the people read as clear, simple shapes in front of the busy
backgrounds. They're a little more realistic than the first sprites, though: real adult proportions, and a crisp,
well-defined silhouette and outline. They're still real pixel art, **big square pixels, each one a flat colour**, and
they stand on the same screen grid as the rooms.

On the full-size base (1024 × 1536), a standard adult is about 1356 image pixels tall, so **one sprite pixel is a
28 × 28 block of image pixels.** Each template shows the base at its own scale, so its block size differs:

| Template | Size | Base shown at | Big pixel (image px) | Used for |
| --- | --- | --- | --- | --- |
| `body-parts-man.png`, `body-parts-woman.png` | 1024 × 1536 | full size, pulled apart in 14 pieces | 28 | the two bodies (§5) |
| `dress-pose-man.png`, `dress-pose-woman.png` | 1024 × 1536 | full size, headless, arms out, legs apart | 28 | every outfit and armour (§6), humanoid foes (§10) |
| `face-sheet-male.png`, `face-sheet-female.png` | 1536 × 1024 | 10 heads and shoulders, full size | 28 | faces (§7.1) |
| `hair-sheet.png` | 1536 × 1024 | man ×8 above, woman ×8 below, head to hips, half size | 14 | hairstyles (§7.2) |
| `extra-sheet.png`, `extra-sheet-male.png` | 1536 × 1024 | heads and chests, three-quarter size | 20 | beards, jewellery, marks, ears, horns (§7.3) |
| `helm-sheet-male.png`, `helm-sheet-female.png` | 1536 × 1024 | 4 figures, head to hips, full size | 28 | helms and hats (§8.1) |
| `cape-sheet-male.png`, `cape-sheet-female.png` | 1536 × 1024 | 4 whole figures, a little over half size | 16 | capes (§8.2) |
| `weapon-sheet-male.png`, `weapon-sheet-female.png` | 1536 × 1024 | 4 whole figures, a little over half size | 16 | weapons and shields (§9) |
| no template: flat `#FF00FF` | 1536 × 1024 | — | per creature (§11) | creatures (§11) |

ChatGPT won't hit the grid exactly; it only needs to come close. Claude snaps every picture to the true grid,
limits its colours and cleans the outline. What can't be fixed afterwards is soft paint, tiny detail, and a body
that moved, so those are what the blocks guard against.

---

## 3. How to work

- **One chat per group** (a sheet, or up to six single pictures). Start a new chat when one drifts. After about eight
  pictures every chat drifts.
- **Open every chat with the style reference** (§4.5), so ChatGPT sees the rooms it's matching.
- **For each picture**, attach the template and paste, in this order:
  1. the **Style** block (§4.1);
  2. the **Avoid** block (§4.2);
  3. the **Grid** block (§4.3), with the block size from §2 filled in;
  4. the **Size** block (§4.4), tall or wide;
  5. the card.
- **Save what comes back** under the card's file name in `tools/source/pixel/sprites/<kind>/` (kinds: `bodies`,
  `armors`, `faces`, `hair`, `extras`, `helms`, `capes`, `weapons`, `foes`, `creatures`). Send Claude a group at a time.
- **Check each picture** against §12's checklist before you save it.

Claude's side, for each group:
1. check the picture against its template (`tools/part_sheet.py check`, `tools/dress_pose.py` and `body_parts.py`);
2. cut it into the skeleton's pieces with the same tools that cut the painted parts;
3. snap it to the art-pixel grid and turn it into the pixel kit's palette-indexed pieces, so dyes, skin and hair
   colours still swap exactly;
4. film it in-game beside the kit's version (standing, walking, striking, hurt) before anything is replaced.

---

## 4. The shared blocks

### 4.1 Style (paste first, in every prompt)

```text
STYLE. Original high-fantasy pixel art for a bright, storybook 2D side-view role-playing game, made to stand in its painted pixel-art towns: sunny cobbled harbours, half-timbered houses with plum and terracotta tiled roofs, flower boxes, brass lanterns, a clear sky-blue sky with soft lavender-pink clouds, warm honey-coloured stone and lush leafy greens. Match that world's colour and light, but with LESS detail than the background, like a classic hand-placed character sprite: clean, chunky, simple pixel art with rich, saturated, cheerful colour; warm sunlight and cool violet shadows; big, readable shapes and a crisp, well-defined silhouette; charming rather than gritty. Real pixel art on a coarse grid: the picture is made of big square pixels, every one a single flat colour, with no anti-aliasing, blur, gradient, brush texture or noise inside it. A one-pixel outline in deep brown-violet (#2a1f3d, a little lighter where it borders a light colour), never pure black, round the outside of every shape, with lighter coloured lines inside. Keep it simple: each material is just three tones (a base, one shadow shifted toward cool violet-blue, one highlight shifted toward warm gold), and the whole sprite uses about 16 to 24 colours. Show only the big things: the outfit's main shapes and colour blocks, a belt, a trim band, a plate edge as one light line, a single glint on polished metal. Leave out small detail entirely: no rivets, stitching, engraving, patterns, small buckles or tiny jewellery, and no emblem unless it is the outfit's one defining mark, drawn big and simple. A face is a few pixels: the eyes as small dark pixels, a brow, a hint of nose and mouth. Slightly realistic, believable proportions: an adult is about five and a quarter heads tall, with a real neck, shoulders and hands; not chibi and not big-headed. Three-quarter side view facing the right-hand side of the picture. Lit from above and slightly in front, never from the left or right, so the sprite can be mirrored to face left.
```

### 4.2 Avoid (paste second)

```text
AVOID. Too much detail: busy patterns, texture, fine trims, rivets, stitching, engraving, small jewellery, tiny highlights everywhere. Smooth, painterly, vector or high-resolution rendering; small, uneven or blurred pixels; gradients or airbrushing; photographic texture, grain or noise; glossy 3D-render shading; pure-black outlines, pure-black shadows or black cloth; details smaller than one big pixel. Chibi or super-deformed proportions. A front view, a profile or a back view. Scenery, a floor, a ground shadow, a frame or a border. Any text, letters, numbers, signature or watermark. Extra or missing fingers. Anything copied from an existing game, film, comic or brand.
```

### 4.3 Grid (paste third, with N from §2)

```text
GRID. The pixel grid is fixed: every big pixel is a square of N by N image pixels, all one colour, lined up on a grid that starts at the top-left corner of the picture. On the attached figure a whole standard adult is about 49 big pixels tall from soles to crown, so the head is about nine big pixels tall. Keep every edge on that grid.
```

### 4.4 Size (paste fourth)

Tall templates (bodies, outfits):

```text
SIZE. The attached picture is exactly 1024 by 1536 pixels. Give it back at exactly 1024 by 1536, laid out exactly as it is: every piece and figure in exactly the same place, at exactly the same size and the same angle. Don't crop, pad, zoom, stretch, squash, rotate, flip, re-centre or re-frame it; add no border; draw nothing bigger, smaller, longer or shorter than it is; paint over the shapes that are there. The background stays solid black (#000000) everywhere outside the figure.
```

Wide templates (every sheet):

```text
SIZE. The attached picture is exactly 1536 by 1024 pixels. Give it back at exactly 1536 by 1024, laid out exactly as it is: every figure, and every grey line between the cells, in exactly the same place, at exactly the same size and the same angle. Don't crop, pad, zoom, stretch, squash, rotate, flip, re-centre or re-frame it; add no border; paint over the figures that are there, one item to a cell. The background stays solid black (#000000) everywhere outside the figures.
```

### 4.5 The style reference (the first message of every chat)

Attach `tools/source/pixel/rooms/docks/harbourside/bg-1.png` (or the room the sprites will mostly appear in) and paste:

```text
This is a background from my game. Every picture I ask for in this chat is a character sprite or a piece of gear that has to stand in rooms like this one and look like it belongs: the same clean, chunky pixel art, the same saturated storybook colour, the same warm sunlight and violet shadows, the same dark brown-violet outlines. Don't paint anything yet: just reply "Ready" and wait for my first picture.
```

---

## 5. The two bodies (2 pictures)

`body-parts-man.png` → `bodies/body-man.png`; `body-parts-woman.png` → `bodies/body-woman.png`. N = 28.

```text
[Style] [Avoid] [Grid, N = 28] [Size (tall)]

BODY. Paint the attached figure's fourteen separate pieces as a bare [man / woman] in this pixel-art style: the head (bald, with a featureless face: no eyes, brows, nose or mouth), the torso in plain dark-plum underwear, the upper and lower arms, the fists, the upper and lower legs and the bare feet, the far arm and leg a step darker than the near ones. Keep each piece exactly where it is, at exactly its size and angle, painted right to the edge of its shape, including the part that will be hidden in the joint, so nothing gaps when it bends. The skin is one warm, mid-tan ramp (the game recolours it to each wearer's skin). Keep the gaps between the pieces solid black.

I'll save it as [body-man.png / body-woman.png].
```

---

## 6. Outfits and armour (one per picture)

On `dress-pose-man.png` or `dress-pose-woman.png` (the base each outfit's card names). N = 28. Save as
`armors/<armor-id>.png`.

**Which outfits:** every armour in `Story/13-art-prompts.md` §5.1 to §5.7. Each one's card there gives its id, base
and description; copy the description into the card below. Do the P0 ones first. A `-f` id is the same outfit cut for
the woman's base.

```text
[Style] [Avoid] [Grid, N = 28] [Size (tall)]

OUTFIT. Dress the attached headless figure, standing arms out and legs apart, in the outfit below, painted in this pixel-art style. Paint only the clothes and armour, from the neck down to the feet, worn on this exact body: every sleeve, glove, boot, belt, skirt and coat follows the body under it, and nothing is moved, enlarged or re-posed. A long coat, skirt or robe hangs from the waist straight down past the legs. Where skin shows (a bare arm, a bare hand), keep it the warm mid-tan of the figure (the game recolours it). No head, no hair, no helm, no cape and nothing held in the hands: those are separate pieces. Two colours are the wearer's dyes: paint the main cloth in the outfit's main colour and the trim in its trim colour, each as its own clean ramp, so the game can recolour them.

[The outfit's description, from its card in Story/13 §5.]

I'll save it as [armor-id].png.
```

**A set, for the shops and loot.** To make a matching set (armour, helm, cape, weapon and shield of one design, like a
fantasy RPG's gear sets):
1. Paint the armour first with the card above.
2. In the same chat, attach that armour's finished picture next to each later template, and add this line to the
   helm, cape and weapon cards: *"Make it a matching piece of the outfit in the second picture: the same metals,
   colours, trims and emblem."*
3. Give each new piece an id like `armor-<set>`, `helm-<set>`, `cape-<set>`, `weapon-<set>`, `offhand-<set>`, and
   tell Claude the set's name, its slot list and what it should cost or drop from. Claude adds it to the catalogue.

---

## 7. Heads

### 7.1 Faces (10 per picture)

`face-sheet-male.png` → `faces/face-sheet-m01.png`; `face-sheet-female.png` → `faces/face-sheet-f01.png`. N = 28.
The cells and the ten descriptions per sheet are under `face-sheet-m01` and `face-sheet-f01` in `Story/13` §4.0.

```text
[Style] [Avoid] [Grid, N = 28] [Size (wide)]

FACES. On the ten bald heads, five along the top and five along the bottom, numbered left to right, paint ten different faces, one per head: only the features on the head that's there (eyes with a clear coloured iris and a one-pixel highlight, bold brows, a nose shown with a pixel or two of shadow, a mouth, and the face's own lines and age), in this pixel-art style. At this size a face is only about six big pixels across: each eye is one or two dark pixels with a single highlight pixel at most, a brow is one short row, the nose a single shadow pixel, the mouth a short line of two or three. Keep it that simple. No hair, no hats and no beards (those are separate), and don't change the head's shape or size. Keep each face's skin the warm mid-tan of the head.

1. [description]
...
10. [description]

I'll save it as [face-sheet-m01.png / face-sheet-f01.png].
```

**Heads that aren't faces** (the Hollowed, the drowned, the constructs and the other foes' heads, `Story/13` §4.3)
go one to a cell on the same sheet. They can change the head's colour; ask for **"keep the head's shape and size;
paint its whole surface"**.

### 7.2 Hair (8 styles per picture, on both bases)

`hair-sheet.png` → `hair/hair-sheet-01.png` … `hair-sheet-06.png`. N = 14. The cells are under each sheet in `Story/13` §4.9.

```text
[Style] [Avoid] [Grid, N = 14] [Size (wide)]

HAIR. Eight columns, one hairstyle per column: paint the same style on the man in the top row and on the woman below it, in this pixel-art style. Paint only the hair, sitting on the bald head that's there and falling as long as the style is (down the back to the hips if need be); don't change the head, face or body. Hair is a few big, clean shapes in three tones with one highlight band, not strands or locks. Paint every style in one mid-brown ramp (the game recolours it to each wearer's hair colour).

1. [style] ... 8. [style]

I'll save it as [hair-sheet-NN.png].
```

### 7.3 Beards, jewellery, marks, ears and horns

`extra-sheet-male.png` (12 beards on the man) and `extra-sheet.png` (six items a sheet: the man's above, the
woman's below) → `extras/extra-sheet-NN.png`. N = 20. The cells are under each sheet in `Story/13` §4.10.

```text
[Style] [Avoid] [Grid, N = 20] [Size (wide)]

EXTRAS. One item per column, painted on the head that's there, in this pixel-art style: [beards / jewellery / skin marks / ears and horns]. Paint only the item, nothing else on the head. Beards are one mid-brown ramp (the game recolours them to the hair). Keep every item simple and at least one big pixel thick; leave out anything smaller.

1. [item] ...

I'll save it as [extra-sheet-NN.png].
```

### 7.4 Expressions on a customised character (the player and the Soul-Bound)

**The problem.** The player picks their own body, skin, face, eyes, hair, beard, outfit and helm, so their sprite
can't be one painting, yet in every conversation and cutscene their face has to show the line's mood (happy, angry,
shocked, and so on) exactly as a hand-made character's does.

**The answer: a cut-out face.** The head is built in layers, like a paper doll, and **only the features layer changes
with the mood**:

| Layer, back to front | What it is | Changes with |
| --- | --- | --- |
| Hair, back | Hair behind the head | the hairstyle chosen |
| Head | The bald head and neck, one skin ramp | nothing (recoloured to the skin chosen) |
| **Features** | **Eyes, brows, nose, mouth, cheek lines** | **the face chosen and the expression** |
| Extras | Beard, scars, freckles, earrings, ears, horns | the extras chosen |
| Hair, front, or helm | Fringe and side locks, or the helm that hides them | the hairstyle or helm chosen |

Each face preset is painted once per expression, as features only, on the same bald head. The game lays the
expression asked for under whatever hair, beard and helm the player wears and recolours the skin, eyes and hair to
the player's choices. So **every face × every hairstyle × every outfit × every colour gets all 13 expressions**, from
13 pictures per face instead of a painting per combination. The same layers make the **conversation portrait** and the
**cutscene close-ups**, so the player's look carries through everything. A beard sits over the mouth, and Claude cuts
the mouth's opening through it for `laugh` and `shock`.

**The 13 expressions** (the game's own; paste each one's wording into the cards below):

| Id | What the face does |
| --- | --- |
| `neutral` | Calm: eyes open, brows level, mouth closed and relaxed |
| `smile` | Warm: eyes softened, cheeks lifted, a gentle closed-mouth smile |
| `grin` | Delighted: brows raised, eyes bright and a little narrowed, a wide grin showing the upper teeth |
| `laugh` | Laughing: eyes squeezed shut into happy upside-down arcs, brows raised, mouth wide open |
| `smirk` | Knowing: eyes narrowed, one brow raised, one corner of the mouth pulled up |
| `sad` | Sad: eyes lowered with a wet line on the lower lids, inner ends of the brows raised, mouth corners down |
| `worried` | Worried: brows knit and tilted up in the middle, mouth flat and tight |
| `afraid` | Afraid: eyes wide with whites showing, brows tilted up, mouth open |
| `angry` | Angry: brows pulled hard down and together, eyes narrowed and glaring, teeth gritted |
| `cold` | Cold: eyes narrowed and still, brows level, mouth a flat line |
| `tired` | Tired: heavy half-closed lids, brows level, mouth slack |
| `shock` | Shocked: eyes wide, brows raised high, mouth dropped open |
| `disgust` | Disgusted: eyes narrowed, brows lowered and together, nose wrinkled, upper lip raised on one side |

#### The sprite's expressions · `faces/<face-id>.expr-a.png` and `.expr-b.png`

On `face-sheet-male.png` or `face-sheet-female.png`, two pictures per face preset: sheet A holds cells 1 to 10 =
`neutral` to `cold` in the table's order, and sheet B holds cells 1 to 3 = `tired`, `shock`, `disgust`, leaving cells
4 to 10 as they are. N = 28. Do the presets offered on the creation screen first (all 20 faces, `face-m01` to `face-m10`
and `face-f01` to `face-f10`).

```text
[Style] [Avoid] [Grid, N = 28] [Size (wide)]

EXPRESSIONS. On the bald heads, numbered left to right along the top and then the bottom, paint the SAME person's face once per head, each with a different expression, in this pixel-art style. The person is: [the face's description from Story/13 §4.1 or §4.2]. Every head is exactly the same person: the same eye shape and spacing, the same nose, the same face shape, age and lines; only the brows, the eyelids, the eyes' shape, the mouth and the cheeks move. Paint only the features on the head that's there (no hair, no beard, no hat) and don't change the head's shape, size or the warm mid-tan skin (the game recolours it). The eyes are one or two pixels each, with a mid-blue iris pixel where there's room (the game recolours it). At this size a face is only about six big pixels across: each expression is made from a few pixels (the brows' tilt, the eyes open, narrowed or shut, the mouth's shape), so make those few pixels clear and bold.

1. neutral: [wording]
2. smile: [wording]
...
10. cold: [wording]

I'll save it as [face-id].expr-a.png.
```

For sheet B use the same block, list only `tired`, `shock` and `disgust` as 1 to 3, and add *"Leave heads 4 to 10
exactly as they are, bald and blank."*

#### The portrait's expressions (conversations and cutscenes) · `pface-<face-id>.<expression>.png`

The close-up portrait uses the same cut-out. It's painted on `tools/source/pixel/templates/portrait-template-male.png`
or `-female.png`, the front-facing portrait style and size of `docs/pixel-art-brief.md` §4.4 (paste that brief's §2.2
style block here instead of §4.1, and its SIZE paragraph instead of §4.4), on flat `#00FF00` green. Do one face per
chat:
1. Paint the neutral face:

```text
[Portrait style block, docs/pixel-art-brief.md §2.2] [Portrait SIZE paragraph, §4.4]

On the attached template, paint only a head and neck over the grey mannequin, exactly where it is: completely bald and smooth (no hair at all), no clothes (the neck ends at the collar line), warm mid-tan skin, a mid-blue iris. [The face's description.] Neutral expression. The background is flat #00FF00 everywhere else.

I'll save it as pface-[face-id].neutral.png.
```

2. For the other 12 expressions, attach the neutral picture and paste this once per expression:

```text
Edit the attached portrait: keep it exactly the same person, the same size and place, the same bald head, skin, eyes and light; change only the expression to [id]: [wording]. Everything else, including the green background, stays exactly as it is.

I'll save it as pface-[face-id].[id].png.
```

The portrait's hair, collar (one per armour), helm and extras are their own layers too, so changing any of them at
the creation screen or in the inventory changes the portrait. Their cards are in `docs/pixel-art-brief.md` §4.6.

---

## 8. Helms and capes

### 8.1 Helms and hats (4 per picture)

`helm-sheet-male.png` or `helm-sheet-female.png` → `helms/helm-sheet-mNN.png` / `fNN.png`. N = 28. The sheets and their
cells are in `Story/13` §6.0; each helm's description is its card in §6.2.

```text
[Style] [Avoid] [Grid, N = 28] [Size (wide)]

HELMS. Four figures, head to hips; on each head paint one helm or hat, in this pixel-art style, sitting on that bald head at its exact size: a helm hides the hair (leave none showing unless the card says so). A crest, plume or crown can rise above the head into the space there; nothing else changes. Keep each helm a simple, bold shape: metal is three tones with one glint and a light top edge; cloth is three tones with at most one trim band.

1. [helm] 2. [helm] 3. [helm] 4. [helm]

I'll save it as [helm-sheet-xNN.png].
```

### 8.2 Capes (4 per picture)

`cape-sheet-male.png` or `cape-sheet-female.png` → `capes/cape-sheet-mNN.png` / `fNN.png`. N = 16. The sheets and cells
are in `Story/13` §6.0; each cape's description is its card in §6.1.

```text
[Style] [Avoid] [Grid, N = 16] [Size (wide)]

CAPES. Four whole figures; behind each one paint one cape, in this pixel-art style, hanging from the shoulders down its back: wide enough to show beyond the body on both sides, and long enough (to below the knees at least) to read behind the legs. Show the collar or clasp at the shoulders as one simple shape; no embroidery or pattern. The inside lining is the trim colour, the outside the main colour, each its own clean ramp (the game recolours them). Don't paint over the figure; a cape is only behind it.

1. [cape] 2. [cape] 3. [cape] 4. [cape]

I'll save it as [cape-sheet-xNN.png].
```

---

## 9. Weapons, shields and things held (4 per picture)

`weapon-sheet-male.png` or `weapon-sheet-female.png` → `weapons/weapon-sheet-mNN.png` / `fNN.png`. N = 16. The sheets and
cells are in `Story/13` §6.0. Each item's description is its card in §6.3 (main hand) or §6.4 (the far hand: shields,
lanterns, off-hand daggers).

```text
[Style] [Avoid] [Grid, N = 16] [Size (wide)]

WEAPONS. Four whole figures; in each one's [near / far] fist paint one item, in this pixel-art style, gripped firmly where the fist is, at its true size beside a person: [a dagger is the length of a forearm; a longsword from the floor to the hip; a spear or staff taller than its bearer; a round shield the width of the chest]. Draw nothing else, and don't move the figure or its fists. Keep every item a simple, bold shape: a blade is two big pixels wide (a bright edge and a darker flat) with a clear point, a haft or staff one big pixel wide, a guard and pommel one or two pixels; a shield's face is two colours with at most one big, simple emblem. No engraving, wrapping or small fittings. Steel is a cool grey ramp with gold or brass fittings; magic glows in one bright colour.

1. [item] 2. [item] 3. [item] 4. [item]

I'll save it as [weapon-sheet-xNN.png].
```

---

## 10. Enemies that are people (the humanoid foes)

The Hollowed, the drowned, cultists, bandits, raiders, wights, thralls, the Unmade and the constructs, the Protectorate
and the rest are built like everyone else: an outfit (§6), a head (§7.1, heads that aren't faces), a helm (§8.1) and
their weapons (§9). That way they get every animation, and their gear mixes like the party's. Their cards are in
`Story/13` §5.6 (outfits), §4.3 (heads), §6.2 and §6.3. Add this paragraph to the card, after the description:

```text
FOE. This is an enemy and must read as one instantly against bright, sunny rooms: a strong, simple silhouette; one signature colour that belongs to it alone (ember orange for the Hollowed's cracks, sea-green for the drowned, wine and bruise-plum for the thrall-knights, gold for the gilded); menace from shape and glow (jagged edges, spikes, empty or glowing eyes, rags), never from black or murk. Its glow is one bright colour, kept simple and inside the silhouette; its gear stays as plain as everyone else's.
```

---

## 11. Creatures (the beasts, spirits and constructs)

Creatures don't wear gear, so each is painted whole, as **frames**. In every frame it must be the same creature, at
the same size, so do them in two steps in one chat.

| Creature | Id | Frame (art px) | Its body (big pixels, long × tall) | Big pixel (image px) |
| --- | --- | --- | --- | --- |
| Sea-wraith (the Prologue's drowned things, floating up over the ship's rail) | `sea-wraith` | 32 × 48 | 8 × 20 | 16 |
| Gloomfang wolf (a Mirewood wolf, smoke leaking from its eyes; long and low) | `gloomfang` | 48 × 56 | 17 × 13 | 16 |
| Vault construct (stone and gold guardian of the Old Crown Vault) | `vault-construct` | 48 × 64 | 16 × 29 | 14 |
| The Thornmother (boss: a giant she-bear gone wrong, thorns through her fur, crystal growing from her) | `thornmother` | 96 × 88 | 38 × 36 | 8 |

A new creature gets a row here from Claude first (its size beside a person, its frame and its big-pixel size).

### 11.1 The look (one picture) · `creatures/creature-<id>.look.png`

```text
[Style] [Avoid]

On flat #FF00FF magenta, 1536 by 1024, paint this creature whole in a relaxed, ready stance, in a three-quarter side view facing right, as real pixel art where every big pixel is [N] by [N] image pixels, so that its body is [long] big pixels long and [tall] big pixels tall: [the creature's description]. Keep it as simple as the people: three tones per material, no texture or small detail. It's a foe in a bright storybook world: a strong silhouette, one signature colour, glowing eyes or runes in one bright colour, menace from shape, never from black. The magenta is exactly #FF00FF everywhere else, with no shadow, glow or soft edge on it.

I'll save it as creature-<id>.look.png.
```

### 11.2 The frames (one picture) · `creatures/creature-<id>.frames.png`

Attach the look picture. The ten frames are the game's own (stand, four walk steps, wind-up, strike, cast, hurt,
downed), and Claude mirrors them to face left.

```text
[Style] [Avoid]

On flat #FF00FF magenta, 1536 by 1024, in a grid of five columns and two rows, paint the creature in the attached picture ten times, one pose per cell, facing right, exactly the same creature at exactly the same size and pixel size in every cell, its feet on the same line near the bottom of each cell:
1. standing, at rest;
2 to 5. four steps of a walk cycle ([for a four-legged beast: the legs in diagonal pairs]);
6. the wind-up of its attack, drawn back and coiled;
7. the strike, lunging forward at full stretch ([a bite / a claw swipe / a slam]);
8. casting or howling, head up, its glow at its brightest;
9. hurt, flinching back with its head down;
10. downed, collapsed on its side.
Nothing crosses from one cell into another; the magenta is exactly #FF00FF everywhere else.

I'll save it as creature-<id>.frames.png.
```

**Its extras** (a breath, a thrown spine, a summoned glyph, a boss's second look): on flat `#FF00FF`, one item per cell
of a 2 × 2 grid, each alone in its cell → `creatures/creature-<id>.fx.png`.

---

## 12. Checks and fixes

**Check each picture before you save it:**
- **Size:** it's exactly the template's size.
- **Template:** laid over the template, every figure, piece and grey line is exactly where it was, and nothing grew,
  shrank or moved.
- **Pixels:** it reads as chunky pixels (flat squares, hard edges, brown-violet outlines), not smooth paint.
- **No black:** no pure black anywhere, and the background is the one the card names.
- **One thing:** only what the card asked for (an outfit has no head or cape, and a helm sheet has no weapons).

**Fixes** (paste in the same chat):

Fix the size:
```text
That moved or changed size. Do it again at exactly the attached picture's size, with every figure and piece exactly where it is in the attached picture, at the same size and angle. Don't crop, zoom or re-centre. Everything else stays as it was.
```

Fix the look:
```text
That's too smooth and detailed for pixel art. Redo it with much less detail, like a classic character sprite: a coarser grid of big square pixels, each a flat colour, a one-pixel deep brown-violet outline, three tones per material, only the big shapes, no small trims, patterns, rivets or texture. Keep the background's colours and light. Keep every piece exactly where and how big it is.
```

Fix the black:
```text
Replace every black or near-black colour with a deep violet, plum or brown shade of the colour it sits in, and make the outline deep brown-violet instead of black. Change nothing else.
```

Fix a drifting creature:
```text
The creature changed between cells. Redo it so every cell is exactly the creature in the attached look picture: the same size, the same proportions, the same colours and markings, only the pose changing.
```

---

## 13. Order of work

1. **The opening cast** first, so the start of the game is all ChatGPT's painting:
   - the two bodies;
   - the faces, and the expressions of the creation screen's 20 faces (§7.4);
   - hair sheets 1 and 2;
   - the P0 outfits of `Story/13` §5.1 to §5.3;
   - P0 helm, cape and weapon sheets;
   - the Hollowed and the Red Gulls (§10);
   - the sea-wraith and the gloomfang (§11).
2. **Everything else P0**, then P1, then P2, following the sheet tables in `Story/13`.
3. **New sets** (§6) whenever you want new loot.

Send Claude each group as it's done. Claude converts it, shows it in the game next to the kit's version, and swaps it
in when you're happy with it.
