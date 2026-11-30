# The pixel kit: characters as native pixel art

The owner's direction (2026-11-26): the characters go back to pixel sprites, drawn as pixel art rather than
converted from the painted (vector) parts, and armour, helms, weapons and capes still swap freely.

This file is how that's built, how to add to it, and what is left to draw (§8, the phase-two batches).

- The kit's tools: `tools/pixel/kit/` (Python: numpy and pillow).
- What it writes: `Content/Characters/Kit/*.kit` and `palette.json`.
- What reads it: `Characters/Pixel/PixelKit.cs`, `Characters/Parts/PartCatalog.Kit.cs`.

---

## 1. What stays, what changes

**Stays.** The 17-bone skeleton and its 320 clips (`Content/Characters/Parts/clips.json`), so every walk, skill and
strike, and every hit and release time, is untouched. The catalogue: the same slots, part ids, recipes, gear table and
dyes (`parts.json`, `Outfit`, `PartCatalog`, `Swatches`). The painted look (`ArtLook.Painted`), which draws exactly
what it drew. `PixelPoser`, which poses pieces on the art-pixel grid twelve times a second and draws one outline round
the posed figure.

**Changes.** In the pixel look a figure's pieces come from the kit: small pixel-art pieces, one a bone, drawn on the
art-pixel grid by code (a standard adult is 98 art pixels tall; `docs/pixel-art-brief.md` §1). Whatever the kit hasn't
drawn yet is the converted painting (`PixelArt.Convert`), slot by slot, so the game is always whole while the catalogue
fills in.

Why code draws it: 156 recipes, ~400 parts, two bases and a build for every body shape is far more than can be drawn
by hand and kept consistent; a generator draws every part the same way on every build, any change to the body or the
palette re-draws everything, and the result is the same bytes every time.

---

## 2. Builds: body shapes without stretching

Pixel art can't be stretched: Brannock is 36% wider than the base and Grell 55%, and a stretched pixel isn't square any
more. So nothing is ever scaled. Instead every body, and everything worn on it, is **drawn again for each build**:

- A **build** is a base (`m`, `f`) and the game's `Morph` rounded to the steps the creation screen moves in: 2 in a
  hundred of height (two art pixels on a standard adult) and 4 in a hundred of width (about one). Its key is
  `m/100x100`, `m/086x136` (Brannock), `f/104x092` (Sera). `rig.snap` and `PixelKit.Steps` do the same sum.
- A build's skeleton is the base's joints moved by the morph exactly as the painted look moves them, laid on the
  art-pixel grid (`rig.Figure`). The body's forms (`body.Body`) are drawn from those joints: limbs lengthen with
  height and thicken with width. Clothes are drawn by growing the body's own forms (`wear.Wear`), so a sleeve is a
  sleeve on every build with no drawing per build.
- **Heads** come in four sizes (`a` grown, then `b`, `c`, `d` for the short and the young: the game's
  `Morph.HeadScale` in steps). Everything on the head is drawn once, on the grown head, and the smaller sizes are made
  by taking out whole rows and columns (`head.SEAMS`), the way a pixel artist shrinks a sprite by hand. Their key is
  the base and the size: `m/a`, `f/c`.
- **Held things** come in the same four sizes by key `a`..`d` (`rig.HELD_SCALE`), drawn again at each length.

In the pixel look a kit figure is posed on its build's own joints (`PixelRig.Joints`), not the painting's exact morph:
at rest every piece lands on exactly the pixels it was drawn on. The difference from the painted figure is under a
hundredth of its height.

Which builds are drawn (`build.needs`): for every recipe, what it wears on its own build; for the player and the
Soul-Bound, everything they can wear (the shop's gear, the stand-in clothes, every face, hairstyle and extra) on every
build the creation screen reaches (heights 92 to 110, widths 88 to 124); for the companions, the shop's gear on their
builds; for the crowds, the townsfolk's clothes and every head on the builds a passer-by can be. A part is only
drawn where it can be worn, so the packs stay small.

---

## 3. The format

### 3.1 A pixel

One byte. `0` is clear. Otherwise: the low three bits are the **tone** plus one, the next four the **material**
(its place in the part's own list, up to 16), and the top bit says **keep**: an eye, a rivet, a drawn glint that the
poser's tidying must not smooth away and that counts double when a turned piece picks its colours (`PixelRig.Feature`).

### 3.2 A material and its ramp

A material is a ramp of eight colours made from one key colour (`palette.ramp`):

| | Tone | Used for |
| --- | --- | --- |
| 0 | line | A dark line inside the figure: a seam, the edge under a belt; also the line drawn where one limb crosses another |
| 1 | deep | The deepest shadow |
| 2 | shadow | Shadow |
| 3 | base | The key colour |
| 4 | light | The lit tone |
| 5 | shine | The highlight: a glint on metal, the band on hair |
| 6 | outline | The outline outside a pixel of this material: `#2a1f3d` with some of the material in it |
| 7 | rim | The outline beside the ramp's lit tones: lighter, so a lit top edge isn't boxed in (selective outlining) |

Shadows lean toward violet-blue and lights toward warm yellow by fixed amounts for each *style* of material
(`palette.STYLES`: cloth, leather, metal, skin, hair, wood, glow), which also sets how hard its contrast is and at
what light level each tone gives way to the next. Nothing is pure black. `palette.MATERIALS` is the shared library
(steel, iron, gold, brass, leathers, woods, linens and the dyed cloths); a part can also name a colour of its own.

A material may have a **role**: `skin`, `hair`, `eyes`, or a dye channel `base` or `trim`. Colouring a figure swaps
the whole ramp for the swatch picked: `palette.json` holds a ramp for every swatch in `Swatches.cs`, in each style a
dye can be (the swatches are read out of `Swatches.cs` by `palette.swatches`, so the two can't drift). No masks, no
recolouring maths at run time: a dye is exact. A colour that isn't a swatch takes the nearest swatch's ramp.

### 3.3 A piece, a part, a pack

A part is drawn as **pieces**, keyed like the game's own (`RigComposer`): a bone's name (`torso`, `arm_near_up`,
`leg_far_low`, `head` ...), or `skirt`, `cape`, `weapon`, `offhand`, or `foot_near.side` (the near foot side on, which
the runs swap in). A piece is a box of pixels and where its top left goes, in art pixels from its part's **anchor**:
the feet for a body, an armour and a cape; the build's neck for what's on the head; the near or far hand for what's
held.

A **pack** (`Content/Characters/Kit/<name>.kit`) is the six bytes `LQKIT1`, a four-byte length and that much JSON,
then a four-byte length and the pieces' pixels, zlib-deflated. The JSON:

```
{ "pack": "armor-cast",
  "figures": { "m/100x100": { "joints": {bone: [x, y]}, "anchors": {"neck": [x, y], "hand.near": ..., "hand.far": ..., "back": ...} } },   (body pack only)
  "parts": { "armor-brannock": {
      "slot": "armor", "anchor": "feet", "shield": false,
      "materials": [ { "ramp": ["2e2233", ... eight], "role": "base" | "trim" | "skin" | "hair" | "eyes" | null, "style": "cloth" } ],
      "variants": { "m/086x136": { "torso": [offset, width, height, left, top], ... } } } } }
```

The packs are fixed (`registry.PACKS`) and each is registered once in `Content.mgcb` and `ASSETS.md`, so drawing more
parts never touches those two files: `body`, `face`, `hair`, `extra`, `helm`, `armor-player`, `armor-cast`,
`armor-town`, `armor-realm`, `armor-foe`, `cape`, `weapon`, `weapon-prop`, `offhand`, and the phase-two batches' own (§8). They're checked in; the same
input writes the same bytes.

---

## 4. At run time

`PixelKit.LoadAll` reads the packs and the palette as the game starts (and for `--validate`), and stops the game with
the fault if a pack is broken.

`PartCatalog.KitRig` puts a figure together for the pixel look, falling back slot by slot:

| Slot | From the kit when | Otherwise |
| --- | --- | --- |
| Body and armor | The kit has the armor for the build: its body under it. (With no body drawn for a build at all, the whole figure is the converted painting, as before the kit) | Their own painted armor on the painted body, converted together: painted clothes are cut to the painted body. With no armor of their own either, the stand-in (`armor-traveller`), the kit's first |
| Head (bald head, face, hair or helm, beard, ears, horns) | The kit has the face, the hair or helm and every beard, ears and horns worn. An earring or a mark it hasn't is left off | The whole painted head, converted: a painted hairstyle doesn't sit on a pixel-art skull |
| Cape, weapon, off-hand | The kit has it | The painted one, converted |

The painted parts that are left are put together again at the build's own morph and converted on their own, then laid
over the kit's pieces key by key (`PixelKit.Assemble`), so the kit's colours stay exact.

**Parts that were never painted.** The kit can have a part the painted catalogue never got (a helm, a cloak, Mira's
or Grell's own clothes). A recipe's armor, cape and held things already name them. For the head, and for what a party
member has equipped, the painted look falls back on something else (their hair, nothing), so the outfit carries what
the kit should draw beside it: `Outfit.KitHelm`, `KitArmor`, `KitCape`, `KitWeapon`, `KitOffhand`. The painted look
never reads them. A piece only the kit has gets a stand-in `ImportedFigure.Piece` (`PixelOnly`) so the poser, the
weapon's trail and the cape's swing all know about it; the painted look skips it.

**Menus.** In the pixel look the creation screen shows the room's own figure three times as big, hard-edged, and the
inventory a still of it (`PartCatalog.PixelPicture`), so what the player dresses is what walks the rooms.

Nothing the fight's engine reads changes: clips, their events and `--simulate` are the same in both looks.

---

## 5. Drawing: the craft, in code

The generator never picks a colour pixel by pixel. `canvas.py`:

- A **form** (`limb`, `ball`, `lathe`, `slab`, `poly`, `box`, `line`) says which pixels it covers and how lit each is,
  from its own shape and one light (above and a little in front, so a figure mirrors). A limb is a tapering tube, a
  torso or a skirt a turned shape (`lathe`) with its front ridge off-centre for the three-quarter view.
- A **layer** (one piece) takes forms in materials (`put`). A detail laid over a surface (`trim`: a belt, a band, a
  strap) keeps the light that's already there, so it's shaded like what it lies on. `shade` casts a shadow; `set` and
  `dot` and `stroke` give pixels a tone outright (a hem's dark edge, an eye, a pixel-perfect line).
- Only when a piece is finished is each pixel's light cut into its material's few tones. Then it's tidied: stray single
  pixels of a tone join their neighbours, spurs come off the silhouette, pinholes fill. That is where clean clusters
  come from: no pillow shading (the light has a direction), no banding (tones follow the form), no noise.
- The dark outline is never drawn into a piece: the poser draws it round the posed figure, in each material's own
  outline colour, lighter beside lit tones. Lines inside the figure (a hem, the under edge of a strap) are the
  drawing's own, in `SHADOW`, `DEEP` or `LINE`.

The rules a drawing follows (the review sheets are judged against them):

1. **Read at true size.** Judge the `-x2.png` sheet, not the zoomed one. A detail that doesn't read there is noise.
2. **Bold shapes, few details.** A buckle is two pixels, a button one. Suggest mail or scale with a sparse regular
   pattern in a second tone, never a speckle.
3. **Everything from the joints.** No position may assume a build: use `fig.J`, `Body`'s forms and `Wear`.
4. **Base and Trim.** An armour, a cape or a helm declares its two biggest materials with `p.dye("base", ...)` and
   `p.dye("trim", ...)`; their defaults are the part's own colours.
5. **Keep sparingly.** `keep=True` only on a pixel that must survive alone (an eye, a gem). A short line survives on
   its own, and kept it thickens when the piece turns.
6. **Held things lie as the painted ones do** (`held.spec`), or every clip would swing them wrong.
7. **Original designs only**, from the cards in `Story/13-art-prompts.md`. No other game is named or imitated.

---

## 6. Adding a part

1. Find its card: `grep -A4 '^#### \`<id>\`' Story/13-art-prompts.md`.
2. In the module for its batch (`tools/pixel/kit/parts/`), register a function under the id the game already uses:

   ```python
   from ..registry import part
   from ..wear import Wear

   @part("armor-baker", slot="armor", pack="armor-town")
   def baker(p, fig):
       """A baker's whites: a floury apron over a rolled-sleeve shirt."""
       w = Wear(p, fig)
       p.dye("base", "white")
       p.dye("trim", "brown")
       w.legs("trim")
       w.shoes("leather")
       w.top("linen", neck="round")
       w.sleeve("linen", to=0.5)
       w.skirt("base", to=fig.J["knee_near"][1] + 2, flare=1.0)
       w.belt("leather")
   ```

   A man's and a woman's copy of an armour (`armor-x`, `armor-x-f`) are one function registered for both ids; library
   head parts (`hair-NN`, `beard-NN`, `jewel-NN`, `skin-NN`, `ears-NN`, `horns-NN`) register `id` and `id-f` together.
3. Look at it: `python -m tools.pixel.kit.review --name=mine baker "you-female:armor=armor-baker"` writes
   `../kit-shots/review/mine.png` and `mine-x2.png`. Iterate.
4. `python -m tools.pixel.kit.build <its pack>` writes the pack. `--list` shows what the recipes still lack.
5. Build the game, `--validate`, and film it posed: `LQ_SPRITES_ONLY=<recipe> LegendQuest --proof <dir> Sprites`.

What a drawing function is given, by slot:

| Slot | `on` is | Draws about | Key |
| --- | --- | --- | --- |
| body, armor, cape | `rig.Figure` (use `Wear(p, fig)` / `body.Body`) | the feet | the build |
| head, face, facial, helm, marks | `head.Head` (landmarks in `head.MARKS`) | the neck | base and head size |
| weapon, offhand | `rig.Anchor` (`on.held` is the length scale) | the grip | hand size |

---

## 7. The generator's API, briefly

| Module | What's in it |
| --- | --- |
| `palette.py` | `MATERIALS`, `STYLES`, `ramp`, `skin_ramp`, `eye_ramp`, `swatches`, the tone names `LINE DEEP SHADOW BASE LIGHT SHINE` |
| `canvas.py` | Forms: `limb(a, b, radii)`, `ball`, `lathe(rows, front)`, `slab`, `poly`, `box`, `line`; masks: `edge`, `grow`, `shrink`, `shift`; `Layer`: `put`, `trim`, `shade`, `set`, `dot`, `dots`, `stroke`, `erase`, `of` |
| `rig.py` | `Build`, `Figure` (`J` joints, `S` sockets, `neck`, `hand_near`, `hand_far`, `back`), `Part` (`p["torso"]`, `p.dye`, `p.colour`, `p.material`) |
| `body.py` | `Body`: `arm_up`, `arm_low`, `fist`, `thigh`, `shin`, `foot`, `foot_side`, `torso(grow)`, `neck`, `chest_line`, `torso_edges` |
| `wear.py` | `Wear`: `sleeve`, `bracer`, `glove`, `pauldron`, `legs`, `boots`, `shoes`, `greave`, `cuisse`, `top`, `opening`, `front_line`, `buttons`, `belt`, `skirt`, `folds`, `collar`, `strap`, `chest` |
| `head.py` | `Head` (`row`, `mask`, `form`, `m` landmarks), `SEAMS`, `shrink` |
| `held.py` | `spec(id, on)` (how a held thing lies), `blade`, `hilt`, `shaft`, `bow`, `round_shield`, `kite_shield` |
| `registry.py` | `@part(*ids, slot=, pack=, shield=)`, `PACKS` |
| `build.py` | `needs`, `draw`, `outfit`, `figure_picture`, the packs' writer |
| `review.py` | `assemble` (a figure at rest as the game draws it), `sheet` |
| `measure_held.py` | Measures the painted weapons into `held.json` |

---

## 8. Phase two: the rest of the catalogue

Phase one drew: both bodies on every build; all 20 shared faces; all 48 hairstyles; the 12 beards, 6 ears, 6 horns,
6 skin marks and 24 pieces of jewellery; the traveller's clothes and the shop's nine armours (each for both bases);
the opening cast's own clothes (the Soul-Bound, Brannock, Sera, Mira, Kael, Corra, Old Tomas, Grell, the Watch and
its captain); 26 townsfolk's clothes; 16 helms and hats; 9 capes; the shop's weapons and shields and the cast's own;
and the 48 things townsfolk carry (`parts/props.py`).
`python -m tools.pixel.kit.build --list` prints exactly what the recipes still name that the kit hasn't; this is
that list on the day phase one ended, cut into batches.

### 8.1 The rules that keep batches apart

- **A batch owns whole packs and whole modules.** It writes only its own files under `tools/pixel/kit/parts/` and
  regenerates only its own packs (`python -m tools.pixel.kit.build <pack> <pack>`). Two batches never write one file,
  so their branches merge without conflicts. The packs are already registered in `Content.mgcb` and `ASSETS.md`
  (empty until drawn); a batch touches neither, except to add one `ASSETS.md` line for each new module.
- **Nobody edits the core** (`canvas.py`, `rig.py`, `body.py`, `head.py`, `wear.py`, `held.py`, `palette.py`,
  `registry.py`, `build.py`, `review.py`) in a batch. A helper a batch needs goes in its own module; a colour it needs
  is `p.colour(name, "#hex", style)` (a material name is a library name or one declared that way, never a raw hex).
  If the core is wrong or lacking, say so in the batch's report; one person changes the core between batches, then
  regenerates every pack (a core change re-draws everything).
- **Reuse before drawing.** `parts/armor_cast.py` (mantle, mail, cuffs, laces, wraps, pouch), `parts/armor_player.py`
  (mail, scales, quilt, studs, rim, tassets, hem_back, below_belt), `parts/armor_town.py` (shirt, braces, apron,
  long_skirt, shawl, open_coat, satchel), `parts/hair.py` (cap, mass, fall, lock, braid), `parts/helms.py`
  (under_hair, dome, rim, brim), `parts/capes.py` (drape, hood_down, clasp), `parts/weapons.py` (_sword, _pole, _axe)
  and `parts/props.py` may be imported by any batch. They are not to be changed by another batch.
- **§5's rules for a drawing**, and each id's card in `Story/13-art-prompts.md`.
- **Checks before a batch's commit**: its review sheets looked at at true size; `python -m tools.pixel.kit.build
  <its packs>` run twice gives the same bytes; the game builds with no warnings; `--validate`; `--simulate selftest`;
  `--simulate all` unchanged; `python tools/check_assets.py`; its recipes filmed posed
  (`LQ_SPRITES_ONLY=<recipe> --proof <dir> Sprites`). One game at a time on this machine, never beside a build.
- A batch's commits are small, on its own branch off `feature/pixel-kit`, under the owner's identity, one plain line
  each, no trailers.

### 8.2 The batches

| Batch | Module(s) to create | Pack(s) it owns | Parts |
| --- | --- | --- | --- |
| **T. Trades and travellers** | `parts/armor_trades.py` (begun in phase one: Odelle, the refugee child, the busker) | `armor-trades` | `armor-anselle` `armor-beekeeper` `armor-caravan` `armor-child-dress` `armor-cider-presser` `armor-fencer` `armor-gannet` `armor-glassblower` `armor-guild-apprentice` `armor-harrow` `armor-levy` `armor-lodge-ranger` `armor-mira-apprentice` `armor-pedlar` `armor-pilgrim` `armor-road` `armor-scholar` `armor-shift` `armor-smuggler` `armor-temple` `armor-woodcutter` |
| **C. The court and the great houses** | `parts/armor_court.py` | `armor-court` | `armor-champion` `armor-champion-f` `armor-crane` `armor-elara` `armor-elara-disguise` `armor-elara-field` `armor-elara-queen` `armor-isadora` `armor-leon` `armor-leon-furs` `armor-lord-protector` `armor-morvaine-livery` `armor-morvaine-man` `armor-morvaine-woman` `armor-noble` `armor-noble-gown` `armor-royal-guard` `armor-royal-livery` `armor-severin` `armor-sovereign` `armor-thessaly` `armor-valencia` |
| **R. The realm's soldiers and the later acts** | `parts/armor_realm.py` | `armor-realm` | `armor-abbey-habit` `armor-abbey-lay` `armor-aldric` `armor-brenna` `armor-brenna-protectorate` `armor-corwin` `armor-davin` `armor-kael-shadow` `armor-maleficio` `armor-maleficio-ascendant` `armor-old-pattern` `armor-pikeman` `armor-prisoner` `armor-protectorate` `armor-protectorate-warden` `armor-recruit` |
| **F. The enemies** | `parts/foes.py` (armour, faces and helms together: a Hollowed is all three) | `armor-foe` `face-foe` `helm-foe` | `armor-ashfall-raider` `armor-bandit` `armor-blood-wight` `armor-construct-crown` `armor-construct-priest` `armor-construct-stone` `armor-crown-hollowed` `armor-cultist` `armor-drowned` `armor-gilded-knight` `armor-hollowed-chief` `armor-hollowed-climber` `armor-hollowed-footman` `armor-hollowed-hexer` `armor-hollowed-sapper` `armor-sun-scorched` `armor-thornling` `armor-thrall` `armor-thrall-knight` `armor-thrall-knight-f` `armor-unmade-bronze` `armor-varkhul` `armor-varkhul-split` `armor-vorlaith`; `face-blood-wight` `face-construct-crown` `face-construct-priest` `face-construct-vault` `face-crown-hollowed` `face-drowned` `face-hollowed` `face-sun-scorched` `face-thornling` `face-unmade` `face-vorlaith`; `helm-bandit-hood` `helm-bronze-crest` `helm-gilded` `helm-hollowed-hood` `helm-hollowed-kettle` `helm-mordain-beak` `helm-sapper-faceplate` `helm-sapper-goggles` `helm-varkhul` `helm-vesk-wolf` `helm-vorlaith` `helm-vreya-crown` |
| **H. Crowns, hoods and capes of the realm** | `parts/helms_realm.py`, `parts/capes_realm.py` (begun in phase one: the short lavender cape) | `helm-realm` `cape-realm` | `helm-abbey-hood` `helm-bee-veil` `helm-beret` `helm-circlet` `helm-circlet-silver` `helm-corwin` `helm-crown` `helm-crown-dusk-dawn` `helm-crown-thorns` `helm-hood-charcoal` `helm-lace-cap` `helm-morion` `helm-royal-guard` `helm-warden`; `cape-ash` `cape-campaign` `cape-corwin` `cape-elara-hooded` `cape-gilded` `cape-leon` `cape-old-woman` `cape-pedlar-pack` `cape-royal` `cape-severin` `cape-severin-wings` `cape-tail-bear` `cape-tamsin` `cape-thrall-knight` `cape-valencia` `cape-varkhul` |
| **W. Weapons of the realm and the enemies** | `parts/weapons_realm.py` | `weapon-realm` `offhand-realm` | `weapon-black-box` `weapon-chief-pick-lantern` `weapon-climber-hook` `weapon-corwin-kit` `weapon-corwin-sword` `weapon-cultist-dagger` `weapon-felling-axe` `weapon-gilded-kit` `weapon-halberd` `weapon-hexer-staff` `weapon-hollowed-sword` `weapon-kael-rapier` `weapon-mace-shield` `weapon-mordain-glaive` `weapon-pike` `weapon-practice-sword` `weapon-protectorate-kit` `weapon-raider-kit` `weapon-relief-kit` `weapon-sapper-pick` `weapon-spear-lantern` `weapon-staff-ring` `weapon-unmade-spear-shield` `weapon-varkhul-greatsword` `weapon-vesk-sword` `weapon-vreya-blade` `weapon-warden-kit`; `offhand-brannock-42` `offhand-chief-pick-lantern` `offhand-corwin-kit` `offhand-gilded-kit` `offhand-kael-rapier` `offhand-mace-shield` `offhand-protectorate-kit` `offhand-raider-kit` `offhand-relief-kit` `offhand-sapper-pick` `offhand-spear-lantern` `offhand-unmade-spear-shield` `offhand-warden-kit` |

Every batch can start at once, in parallel. A recipe is whole in the pixel look when its armor, its
head and what it holds are all drawn, which for the later acts takes its rows in C, R or F together with H and W;
until then each slot falls back on its own, so the batches can land in any order.

### 8.3 After the catalogue

- **Seeing the phase-one art in motion**, piece by piece: the patterns (mail, scale, quilting) on turning limbs, long
  skirts in a run, capes in a swing, each weapon through its own clips. Anything that shimmers gets a quieter pattern.
- **Crowds.** `PartCatalog.Crowds` gives passers-by a random morph in a range, or a child's, a small one's or a stout
  one's. `build.needs` draws the `armor-town` pack's clothes and every head on those builds; clothes a crowd can wear
  from another pack (batch T's trades) need adding to that rule (`needs`' `town` list) when they're drawn.
- **The menus' thumbnails** (the creation screen's grids of faces and hairstyles) and the portrait wells still show
  the painting; the figure beside them is the kit's. Thumbnails cut from the kit's head would match it.
- **Faces that speak.** A kit face is a few choices (`parts/faces.py`), so an expression (the brief's §3.3: the
  world figure shows the line's mood) is a second table of mouths and brows, swapped by the line being spoken.
- **Creatures** are not part of the kit; they keep their own pipeline (`docs/pixel-art-brief.md` §6).
- **The painted parts** stay for the painted look. If the owner retires that look, the painted atlases (43 MB) and
  the converter (`PixelArt.Convert`) can go once `--list` is empty.

### 8.4 Parts after ChatGPT's painted sprites

`convert.py` brings a painted part from the atlas down to the kit's grid (a head part by the painted head's box onto
the kit skull; an outfit piece by piece through the build's own scaling) and cuts its colours into kit ramps.

- **The named cast's faces and hair** (`parts/cast_heads.py`, in the `face` and `hair` packs): the faces are rows of
  the kit's own face choices picked to match, with each character's marks; the hair takes its outline and its lights
  from the conversion (`cast_grids.py`, written by `python -m tools.pixel.kit.convert cast`) and is then fitted to the
  kit skull by `fit`: cut back to a hairline, the scalp behind it covered whole, nothing over the eyes or in front of
  the face. What hangs (Sera's braid, Valencia's fall) is drawn the kit's way, down the back.
- **Outfits** (`parts/painted.py`): the converter works, but the sprites are painted at about twice the kit's
  resolution and a two-to-one reduction blurs their laces, straps and trims, so wherever the kit already draws the
  same design its own drawing is kept (`KEPT` says which were tried). `LQ_KIT_PAINTED=armor-x python -m
  tools.pixel.kit.review <recipe>` shows a conversion without keeping it; adding an id to `OUTFITS` keeps it
  (`@part(..., replace=True)` lets it stand in for the kit's drawing). Kael's outfit, whose design had changed, was
  redrawn by hand in `parts/armor_cast.py`.
