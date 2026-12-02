"""
Writes docs/characters-for-ChatGPT.md: the second sprite brief, the new art direction for the people in
the game. Every character gets a sprite of their own, painted whole by ChatGPT in the style of their
dialogue portrait (the portraits stay exactly as they are); the player and the Soul-Bound get a
front-facing dialogue portrait put together from the face, hair and the rest the player picks.

    python tools/pixel/sprites_v2_prompts.py          # writes the brief
    python tools/pixel/sprites_v2_prompts.py --check  # fails if the brief is out of date

Each card in the brief is one whole prompt, ready to paste, with the picture to attach and the name to
save what comes back as. The characters' looks come from tools/pixel/portrait_cast.json (the same words
their portraits were painted from); what the portrait doesn't show (legs, boots, what they hold) is in
the tables here.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

import json
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import gear_table  # noqa: E402
import npc_census  # noqa: E402
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "docs", "characters-for-ChatGPT.md")
CAST = os.path.join(HERE, "portrait_cast.json")
SOURCES = "tools/source/pixel/sprites-v2"
PORTRAITS = "tools/source/pixel/portraits"
TEMPLATES = "tools/source/pixel/templates/front-facing"
ARMOURS = "tools/source/pixel/sprites/armors"

# --------------------------------------------------------------------------------------------- blocks

STYLE = (
    "STYLE: Pixel art in exactly the style of the attached dialogue portrait: crisp, hand-placed square "
    "pixels, each pixel one flat colour, 3 to 4 tone cel shading, soft light from the upper left, a clean "
    "one-pixel outline in deep brown-plum (never black), bright storybook-fantasy colours, warm and friendly. "
    "Appealing faces: large clear eyes with a white highlight, a small simple nose, a small mouth, smooth "
    "skin shading with no speckles. Slightly stylised proportions: the head is about one fifth of the "
    "figure's whole height, so the face reads when small. The same face, hair, colours and clothes as the "
    "portrait, in every pose."
)

AVOID = (
    "AVOID: black anywhere (shadows are deep plum, violet or brown; black cloth is painted dusk plum-grey); "
    "text, numbers, labels, borders, frames or grid lines; a ground shadow; scenery; gradients or texture in "
    "the background; blur, soft brushwork, anti-aliasing into the background; a 3D or photographic look; "
    "anything cropped by a cell's edge; a second character; changing the design, colours or size between "
    "poses; any other game's characters, names or logos."
)

MAGENTA = "The background is flat pure magenta #FF00FF everywhere, with nothing else on it."

MOVES = (
    "SHEET (moves): one picture, 1536 x 1024 pixels, landscape. Think of it as 4 columns by 2 rows of equal "
    "cells, 384 x 512 each, but do not draw the cells. One whole figure in each cell, centred in it, all "
    "eight exactly the same size (about 400 pixels from the soles to the top of the head) with their feet on "
    "the same invisible floor line 40 pixels above the bottom of the cell. Side-on three-quarter view, "
    "FACING RIGHT, in every cell. In reading order (top row left to right, then the bottom row):\n"
    "1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.\n"
    "2. BREATHE: the same as 1 with the chest a little raised and the shoulders up a touch (an idle "
    "breath; tiny difference).\n"
    "3. WALK A: near (right) foot forward, heel down, far foot behind on its toes; arms swinging opposite.\n"
    "4. WALK B: passing: legs together under the body, the far knee lifted; the body a little higher.\n"
    "5. WALK C: far (left) foot forward, heel down, near foot behind on its toes; arms swinging opposite.\n"
    "6. WALK D: passing again: legs together, the near knee lifted; the body a little higher.\n"
    "7. RUN: a long running stride, leaning forward, one foot off the ground, arms pumping.\n"
    "8. TALK: standing, one hand raised and open as if explaining, head tilted a little up."
)

FIGHT = (
    "SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal cells, "
    "384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on the moves "
    "sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels above the "
    "bottom of the cell. FACING RIGHT in every cell. In reading order:\n"
    "1. READY: combat stance, knees bent, weight forward, weapon up in guard.\n"
    "2. WIND-UP: coiled back, the weapon drawn back over the shoulder (an archer draws an arrow from the "
    "quiver; a caster gathers both hands at the hip).\n"
    "3. STRIKE: lunging forward, front foot planted, the weapon swung right through in front of the body "
    "(an archer looses, the bow arm straight; a caster thrusts both palms forward).\n"
    "4. SPECIAL: the character's big move, described on the card.\n"
    "5. BLOCK: braced, the shield or weapon held across the body, leaning into it.\n"
    "6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted.\n"
    "7. DOWN: lying flat on the back on the floor line, eyes closed, weapon on the ground beside them "
    "(this figure is long and low; keep it inside its cell).\n"
    "8. VICTORY: standing tall, the weapon or a fist raised high, smiling."
)

STAND = (
    "SHEET (standing NPC): one picture, 1536 x 1024 pixels, landscape. 4 columns by 1 row of equal cells, "
    "384 x 1024 each, not drawn. One whole figure in each cell, centred, all four exactly the same size "
    "(about 430 pixels tall) with their feet on the same invisible floor line 60 pixels above the bottom. "
    "Three-quarter view turned towards the viewer and FACING RIGHT, the way townsfolk stand in a fantasy "
    "MMO town. In order:\n"
    "1. STAND: relaxed and natural, in character, holding what they hold.\n"
    "2. BREATHE: the same as 1, eyes half-closed in a blink, shoulders a touch raised.\n"
    "3. TALK: the same stance, one hand gesturing, mouth open as if speaking.\n"
    "4. STEP: one walking step, the near foot forward, for when a scene moves them."
)

HERO_HEAD = (
    "THE HEAD IS A PLACEHOLDER: paint the head BALD, a smooth bald head with no hair, no hat, no beard and "
    "no ears beyond plain human ears, the same size and shape in every pose; a pleasant, friendly neutral "
    "face with clear blue irises. Skin in exactly these four tones and no others, and use these tones for "
    "nothing but skin: light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535. (The game recolours the "
    "skin and eyes and adds the hairstyle the player chose on top.)"
)

GREEN = "The background is flat pure green #00FF00, like the template's."

# ------------------------------------------------------------------------------------------- the cast

# What the portrait doesn't show: the rest of the figure, what they hold, the build, and the special.
MAIN = {
    "sera": dict(
        build="tall and slender",
        body="the green hooded mantle from the portrait over a fitted green tunic, a brown leather belt and "
             "a quiver strap across the chest, fitted brown leggings, tall laced brown boots; her long honey "
             "braid over the left shoulder",
        held="a recurve longbow in the left hand, a quiver of arrows on her back",
        special="kneeling on one knee, the bow drawn to full with the arrow pointed up at a steep angle"),
    "mira": dict(
        build="average height, soft",
        body="the outfit from the portrait continued: a cream blouse, a blue laced bodice, a long cream skirt "
             "to the ankles, a satchel of books and bottles on a strap, sturdy brown boots; copper bun with a "
             "pen through it",
        held="a wooden staff topped with a green crystal in the right hand",
        special="the staff raised high in both hands, the crystal shining, healing light around her feet"),
    "kael": dict(
        build="lean and agile",
        body="Emberkin horns swept back from the temples, black hair; a fitted brown leather jacket with "
             "buckled straps, a red sash at the waist, dark trousers, wrapped shins, soft boots",
        held="a slim rapier in the right hand and a parrying dagger in the left",
        special="a low lunge, the rapier thrust straight out at full stretch, the dagger held back"),
    "brannock": dict(
        build="Stoneborn: short and very broad, about four fifths of a person's height and a third wider",
        body="steel pauldrons and a steel breastplate over brown leather, a wide belt with a big buckle, "
             "leather tassets, heavy boots; his copper beard in braids",
        held="a heavy one-handed sword in the right hand and a round wooden shield with a steel boss on "
             "the left arm",
        special="the shield thrust forward and planted, the sword raised behind it, a bellowing shout"),
    "valencia": dict(
        build="slender",
        body="the outfit from the portrait continued to a long gown to the ankles, with long sleeves and "
             "soft shoes",
        held="a slim silver dagger in the right hand",
        special="one hand raised, a ribbon of red light curling from the palm"),
    "corra": dict(
        build="average, sturdy",
        body="her knitted shawl from the portrait over a work dress and apron, sleeves rolled, boots",
        held="a coil of fishing net over one arm",
        special="casting the net out wide in front of her"),
}

FOES = {
    "red-gull": dict(
        build="heavy-set",
        body="a sleeveless blood-red leather jerkin over a dirty shirt, patched brown trousers, boots, the "
             "red bandana with a gull feather from the portrait",
        held="a stout wooden cudgel",
        special="a two-handed overhead smash with the cudgel"),
    "grell": dict(
        build="Stoneborn: short, very broad and very wide",
        body="bald, a full bushy copper beard, tar-stained skin; a sleeveless leather vest open over his "
             "chest, a wide belt, sailor's trousers, heavy boots",
        held="a heavy iron belaying pin as a club",
        special="a roaring shoulder charge, the club held back"),
    "bandit": dict(
        build="wiry",
        body="a charcoal-burner turned highwayman: a soot-smudged hooded smock, a rope belt, patched "
             "trousers, rag-wrapped boots, a cloth over the lower face",
        held="a woodcutter's hatchet",
        special="a desperate wild two-handed chop"),
    "watch": dict(
        build="solid",
        body="a City Watch guard: an open-faced steel helm with a brass rim, a navy Watch coat with brass "
             "buttons and a small brass lantern badge, a leather belt, grey trousers, boots",
        held="a short sword in the right hand and a round navy-and-brass shield on the left arm",
        special="a shield bash, stepping in hard"),
    "brisk": dict(
        build="solid, a little round",
        body="the Watch helm and navy coat from the portrait, a short navy cape with a brass clasp, grey "
             "trousers, boots",
        held="a longsword",
        special="a sergeant's sweeping cut, shouting an order"),
    "hale": dict(
        build="broad",
        body="the crested Watch helm from the portrait, a navy coat over a steel half-plate, a brass-buckled "
             "belt, armoured boots",
        held="a longsword and a navy kite shield with a brass lantern on it",
        special="the shield raised high as a rallying signal, the sword pointed forward"),
}

#: Foes with no portrait: the whole look is here.
FOES_NO_PORTRAIT = {
    "hollowed-footman": "a Hollowed footman: an undead soldier of Doomward, ash-grey skin, empty eyes with a "
                        "faint violet glow, rusted dusk plum-grey armour plates over rotten grey cloth, a "
                        "notched sword and a cracked round shield",
    "hollowed-hexer": "a Hollowed hexer: an undead caster of Doomward, ash-grey skin, glowing violet eyes, "
                      "tattered hooded plum robes with bone charms, a crooked staff topped with a violet "
                      "flame; SPECIAL: the staff raised, violet fire swirling",
    "hollowed-sapper": "a Hollowed sapper: an undead digger, ash-grey skin, violet eye-glow, a leather apron "
                       "over rags, a miner's pick, a satchel of black powder; SPECIAL: hurling a fizzing "
                       "powder bomb",
    "sapper-chief": "the Hollowed sapper chief: bigger and broader, a battered iron helm, a heavy leather "
                    "coat with iron plates, a great pick in one hand and a lantern in the other; SPECIAL: "
                    "the pick slammed into the ground, sparks flying",
    "gilded-order-knight": "a knight of the Gilded Order: polished steel plate trimmed in gold, a white "
                           "tabard with a golden sun, a closed helm with a white plume, a longsword and a "
                           "gold-edged kite shield; SPECIAL: a radiant overhead cut, the blade shining",
}

#: Everyone who only stands about (and is moved now and then by a scene): AdventureQuest-style NPCs.
#: People the side quests brought in who have no dialogue portrait yet: a portrait (13 expressions on the
#: grid template) and a sprite each. (id, name, base, look, kind, extra for a fighter)
NEW_PEOPLE = [
    ("hob", "Hob of Fernhollow", "male",
     "a charcoal-burner turned highwayman, human, about 40, wiry and worn out; soot-smudged tan skin, a patchy "
     "short black beard, tired dark eyes, black hair under a soot-stained hood pushed back; a patched "
     "charcoal-grey smock with a rope belt", "characters",
     dict(build="wiry", body="the soot-stained hood and patched charcoal-grey smock, a rope belt, patched "
          "trousers, rag-wrapped boots", held="a felling axe in both hands",
          special="a heavy two-handed overhead chop with the axe")),
    ("carter", "The Carter", "male",
     "a carter from the festival square, human, about 50, round and cheerful; ruddy fair skin, a grey walrus "
     "moustache, a flat cap, a mustard waistcoat over a shirt with rolled sleeves, a coiled whip at the belt",
     "npcs", None),
    ("harbour-brat", "The Harbour Girl", "female",
     "a harbour girl of about ten, quick and barefoot; tan freckled skin, a mess of sun-bleached brown hair "
     "tied with string, a patched oversized sailor's shirt and rolled trousers, a grey gull feather behind "
     "one ear; she's a child, small and slight", "npcs", None),
    ("tally-clerk", "The Tally Clerk", "male",
     "a warehouse tally-clerk, human, about 35, thin and fussy; pale skin, small spectacles, slicked dark "
     "hair, a pencil behind the ear, sleeve garters, a brown waistcoat, ink-stained fingers, a ledger board "
     "under one arm", "npcs", None),
]

NPCS = [
    "odelle", "tomas", "fennick", "netty", "maud", "pip", "osric", "wren", "lark", "ilsa", "tamsin",
    "oswin", "hesper", "mags", "hedda", "refugee-child", "refugee-1", "refugee-2", "refugee-3",
    "elara-hooded", "elara", "leon", "crane", "royal-messenger", "royal-guard", "anvil-barkeep",
    "lookout", "smith", "shopkeeper", "innkeeper", "flower-seller", "spice-seller", "trader",
]

#: The player's and the Soul-Bound's class looks: (code, shown name, outfit, held, special).
CLASSES = [
    ("fighter", "Swordhand", "a chain-mail hauberk over a padded gambeson, a blue tabard, a leather belt, "
     "leather gloves, sturdy boots", "a longsword and a round wooden shield",
     "a spinning two-handed sweep of the sword"),
    ("rogue", "Shadowstep", "a fitted dark-teal leather jerkin, a hood down around the shoulders, belts "
     "with pouches, dark trousers, soft boots", "a short sword in the right hand and a dagger in the left",
     "a low crouching dash, both blades crossed"),
    ("cleric", "Lightbearer", "scale mail under a white-and-gold surcoat with a golden sun, a white "
     "half-cape, armoured boots", "a flanged mace and a round wooden shield with a sun painted on it",
     "the mace raised high, warm golden light pouring down"),
    ("wizard", "Arcanist", "long periwinkle mage robes with gold trim and wide sleeves, a sash with "
     "scroll-cases, soft boots", "a tall quarterstaff topped with a sky-blue crystal",
     "the staff thrust forward, a burst of arcane light at its tip"),
    ("paladin", "Warden", "chain mail with steel pauldrons and greaves, a royal-blue tabard with a silver "
     "tower, a short blue cape", "a longsword and a steel kite shield", "the shield planted, the sword "
     "raised in an oath, a halo of light"),
    ("druid", "Wildcaller", "hide armour trimmed with fur, leaf-and-vine motifs, a mossy green cloak, "
     "wrapped boots", "a gnarled quarterstaff with leaves growing from it, a small wooden shield",
     "the staff swept low, roots and leaves spiralling up"),
    ("warlock", "Hexblade", "dark plum leather armour with crimson accents and silver buckles, a tattered "
     "plum half-cloak", "a short sword etched with faint violet runes", "the blade held up, violet fire "
     "running along it"),
    ("bard", "Skald", "a bright crimson doublet over leather armour, a feathered cap tucked in the belt, "
     "high boots, a lute on the back", "a rapier", "the rapier flourished overhead mid-song, music notes "
     "in the air"),
]

#: The advanced classes the player can learn in Act 1 (Rules/ClassCatalog.cs, TrainerCatalog).
ADVANCED = [
    ("watchblade", "Watchblade", "the City Watch's navy coat over scale mail, a brass lantern badge, an "
     "open-faced steel helm hung at the belt", "a longsword and a round navy-and-brass shield",
     "a shield bash, a whistle in the teeth"),
    ("netcaster", "Netcaster", "a fisher's oilskin coat over leather, a knitted cap tucked in the belt, "
     "rope coiled over the shoulder", "a fishing spear and a weighted net", "the net flung wide"),
    ("deckhand", "Deckhand", "a striped sailor's shirt, a leather vest, a red sash, rolled trousers, "
     "boots", "a cutlass", "a running slash off a swinging rope"),
    ("lodge-ranger", "Lodge Ranger", "an olive ranger's coat over leather, a hawk-feather badge, a hood "
     "down, tall boots", "a longbow, a quiver on the back", "the bow drawn, a hawk swooping past"),
    ("battlemage", "Guild Battlemage", "a short guild battle-coat in deep blue with silver trim over "
     "leather, bracers with runes", "a quarterstaff shod in steel", "both hands thrust out, a lance of "
     "white light"),
    ("bulwark", "Ironvein Bulwark", "heavy chain mail with broad steel pauldrons, an iron-grey tabard with "
     "a copper anvil", "a warhammer and a big steel shield", "the shield slammed down, a shockwave"),
    ("ember-mender", "Ember Mender", "a healer's ember-orange robe over leather, a satchel of bandages, "
     "rolled sleeves", "a quarterstaff wrapped in a glowing ember-bright cord", "warm embers rising around "
     "the open hands"),
    ("lanerunner", "Lanerunner", "a dark leather jacket with many pockets, a scarf over the lower face, "
     "soft boots", "a dagger in each hand", "a flipping spin, both daggers out"),
]

FACES = [
    ("bright", "BRIGHT", "an open, friendly face with bright wide eyes and a ready smile"),
    ("gentle", "GENTLE", "soft rounded eyes, soft brows, a kind face"),
    ("lashed", "LASHED", "long dark lashes and defined eyeliner, elegant arched brows"),
    ("stern", "STERN", "heavy straight brows, a firm mouth, a stronger jaw"),
    ("freckled", "FRECKLED", "a dusting of freckles over the nose and cheeks, a lively look"),
    ("scarred", "SCARRED", "a pale old scar through one brow and down the cheek, a steady look"),
]

#: The order of a portrait's thirteen expressions (Dialogue/Expressions, the portraits' sheets).
EXPRESSIONS = ["neutral", "smile", "grin", "laugh", "smirk", "sad", "worried", "afraid", "shock",
               "angry", "disgust", "cold", "tired"]

HAIRS = [
    ("tousled", "TOUSLED", "short-to-medium tousled hair, a soft messy fringe swept to one side"),
    ("cropped", "CROPPED", "short neat cropped hair, close at the sides"),
    ("long", "LONG", "long straight hair falling past the shoulders, parted in the middle"),
    ("tail", "TIED BACK", "hair tied back in a ponytail, a few loose strands framing the face"),
    ("braid", "BRAIDED", "hair in one long braid over the shoulder, a neat fringe"),
]

#: The finished hero portraits (section 7.5): a face and a hairstyle each, six per base.
HERO_PORTRAITS_MALE = [("bright", "tousled"), ("stern", "cropped"), ("gentle", "long"),
                       ("freckled", "tail"), ("scarred", "braid"), ("lashed", "tousled")]
HERO_PORTRAITS_FEMALE = [("bright", "long"), ("gentle", "braid"), ("lashed", "tail"),
                         ("freckled", "tousled"), ("stern", "cropped"), ("scarred", "long")]
#: Plain clothes for the hero portraits, so they fit any class.
HERO_CLOTHES = ("a simple cream linen shirt with an open collar under a brown leather travelling jerkin, "
                "the same in every cell")

BEARDS = [("stubble", "STUBBLE"), ("moustache", "MOUSTACHE"), ("beard", "BEARD"), ("full", "FULL BEARD")]
HATS = [("bandana", "a knotted bandana"), ("tricorn", "a weathered tricorn hat"),
        ("helm", "an open-faced steel helm with a brass rim"), ("crown", "a small gold crown"),
        ("hood", "a deep travelling hood that covers all the hair"), ("circlet", "a slim silver circlet")]
PEOPLE = [("sylvan-ears", "long pointed Sylvan ears, replacing the human ears"),
          ("horns-curled", "Emberkin curled horns, curling back and down from the temples like a ram's"),
          ("horns-swept", "Emberkin swept horns, sweeping straight back from the temples"),
          ("wolf-ears", "Wildkin wolf ears on top of the head, furry, the human ears gone"),
          ("hawk-tufts", "Wildkin hawk feather tufts rising from the top of the head, barred brown and cream, "
                         "the human ears gone"),
          ("bear-ears", "Wildkin round bear ears on top of the head, the human ears gone")]


# ------------------------------------------------------------------------------------------- the gear

#: What each armour look wears, from the neck to the boots. No class, no weapon, no cloak.
LOOK_TEXT = {
    "leather": "a tanned brown leather jerkin with stitched seams and shoulder guards over a cream shirt, "
               "leather bracers, a wide belt, brown leather trousers, tall laced boots",
    "chain": "a long chain-mail hauberk with sleeves to the elbow, ringed texture in light steel, a mail collar "
             "lying flat on the shoulders, a leather belt, a cloth tunic skirt over chain leggings, iron-capped boots",
    "scale": "overlapping steel scales on the chest, shoulders and upper arms in a fish-scale pattern, a belt, "
             "leather forearm guards, scale-trimmed thighs, plain boots",
    "robe": "layered mage robes: a long deep-blue robe to the ankles, a wide sash, wide sleeves with gold "
            "cuffs, a high collar worn open, soft slippers",
    "hide": "rough dark-brown hide and grey-brown fur: a fur-trimmed hide vest with bone toggles, a fur wrap "
            "over the shoulders, hide wrist wraps, hide trousers, fur-topped boots (no tan, cream or peach fur, "
            "above all next to the neck and face)",
    "clothes": "plain travelling clothes with no armour: a cream linen shirt with an open collar under a "
               "brown leather travelling jerkin, a belt, sturdy trousers, boots",
    "padded": "a quilted padded gambeson in faded red-brown with rows of stitching, rolled sleeves, cloth "
              "trousers, plain boots",
    "studded": "dark brown leather with rows of round steel studs across the chest and shoulders, studded "
               "bracers, leather trousers, boots",
    "chain-shirt": "a short chain shirt to the hips over a plain tunic with cloth sleeves, bare cloth "
                   "forearms, a belt, trousers, boots",
    "plate": "a full harness of polished steel plate with brass trim: breastplate, shoulder plates, arm "
             "guards, hip plates, leg guards and gauntlets (the head stays bare)",
}

#: ChatGPT's earlier armour pictures that match a look (front-facing, on black).
LOOK_REFERENCE = {"leather": "leather", "chain": "chain-mail", "scale": "scale", "robe": "mage-robes",
                  "hide": "hide", "clothes": "traveller"}

ROD_TEXT = (
    "THE MARKER ROD: the hand that holds the weapon grips a plain straight rod, pure cyan #00FFFF, one flat "
    "colour with no outline and no shading, about 140 pixels long and 10 pixels thick. It sits in the fist "
    "the way that pose would hold a weapon, pointing along the line of the forearm. It is not a weapon: "
    "don't give it a blade, a guard or a handle. Paint no other weapon, no shield and no effects anywhere."
)

BOW_ROD_TEXT = (
    "THE BOW IS PAINTED IN, and its grip is the marker: the short section of the bow that the front hand "
    "holds is pure cyan #00FFFF, one flat colour, about 90 pixels long; the rest of the bow is painted in "
    "its own colours. Paint no other weapon, no shield and no effects anywhere."
)

BADGE_TEXT = (
    "THE MARKER BADGE: a small pure green #00FF00 square, about 26 x 26 pixels, one flat colour with no "
    "outline, on the outside of the other forearm (the shield arm), in every cell where that forearm can "
    "be seen. It stays on that same forearm in every cell, the TALK cell too: it never moves to the other "
    "arm. Nothing else is cyan or green except where the background is stated."
)

LOOK_SHEET_TEXT = {
    "moves": MOVES.replace(
        "8. TALK: standing, one hand raised and open as if explaining, head tilted a little up.",
        "8. TALK: standing, the weapon hand raised and open as if explaining (EMPTY: no rod in this one), "
        "head tilted a little up.").replace(
        "1. STAND: relaxed, weight on both feet, arms loose, weapon held low or at rest.",
        "1. STAND: relaxed, weight on both feet, the rod held low and at rest."),
    "fight": (
        "SHEET (fight): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal "
        "cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on "
        "the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels "
        "above the bottom of the cell. FACING RIGHT in every cell. The rod is held in ONE hand, the front "
        "hand; the other arm carries the badge. The same sheet is used for swords with a shield and for "
        "greatswords and staffs, so on WIND-UP, STRIKE and SPECIAL the badge hand comes in close, just "
        "below the rod hand, as if about to take the grip too, but it does not touch the rod. In reading "
        "order:\n"
        "1. READY: combat stance, knees bent, weight forward, the rod up in guard, the badge arm raised in "
        "front of the body as if holding a shield.\n"
        "2. WIND-UP: coiled back, the rod drawn back over the shoulder, the badge hand close below the rod "
        "hand.\n"
        "3. STRIKE: lunging forward, front foot planted, the rod swung right through in front of the body, "
        "the badge hand close below the rod hand.\n"
        "4. SPECIAL: a generic flourish: the rod raised high overhead and brought down, the badge hand "
        "close below the rod hand, no glow and no effects.\n"
        "5. BLOCK: braced, the badge arm held up across the body, the rod held back, leaning into it.\n"
        "6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted, the rod "
        "still in hand.\n"
        "7. DOWN: lying flat on the back on the floor line, eyes closed, EMPTY handed (no rod in this one); "
        "this figure is long and low, keep it inside its cell.\n"
        "8. VICTORY: standing tall, the rod raised high in the fist, smiling."),
    "fight-bow": (
        "SHEET (fight, bow): one picture, 1536 x 1024 pixels, landscape. 4 columns by 2 rows of equal "
        "cells, 384 x 512 each, not drawn. One whole figure in each cell, centred, all the same size as on "
        "the moves sheet (about 400 pixels tall standing), feet on the same invisible floor line 40 pixels "
        "above the bottom of the cell. FACING RIGHT in every cell. The bow is a plain wooden recurve bow "
        "with a string, held in the front hand; an arrow is nocked where the pose says. In reading order:\n"
        "1. READY: bow held low and forward in the front hand, an arrow nocked, the string slack.\n"
        "2. DRAW: the string drawn back about halfway with the back hand, arrow pointing forward.\n"
        "3. LOOSE: the string just let go, the back hand open and thrown back, the bow arm straight, the "
        "arrow gone.\n"
        "4. VOLLEY: a quick high shot: the bow tipped up, the arrow drawn and pointing steeply up and "
        "forward.\n"
        "5. FULL DRAW: the string drawn all the way to the cheek, eyes along the arrow, aiming level.\n"
        "6. HURT: recoiling backward from a blow, head thrown back, wincing, one foot lifted, the bow "
        "still in hand.\n"
        "7. DOWN: lying flat on the back on the floor line, eyes closed, EMPTY handed (no bow in this "
        "one); keep it inside its cell.\n"
        "8. VICTORY: standing tall, the bow raised high in the front fist, smiling."),
}

#: What each weapon is, for the weapon pictures.
WEAPON_TEXT = {
    "dagger": "a plain steel dagger with a short wooden hilt",
    "shortsword": "a plain steel short sword with a small cross-guard and a leather-wrapped grip",
    "longsword": "a straight steel longsword with a cross-guard and a leather-wrapped grip",
    "rapier": "a slim steel rapier with a swept brass hilt",
    "scimitar": "a curved single-edged scimitar with a plain hilt",
    "axe": "a one-handed axe with a single bearded steel head on a wooden haft",
    "greatsword": "a big two-handed steel greatsword with a long grip",
    "hammer": "a one-handed warhammer with a square steel head and a wooden haft",
    "mace": "a flanged iron mace on a wooden haft",
    "staff": "a plain knotted wooden quarterstaff with a leather binding in the middle",
    "spear": "a long wooden spear with a leaf-shaped steel head",
    "bow": "a strung wooden recurve longbow, no arrow, upright",
    "crossbow": "a wooden crossbow with a steel prod and a trigger, no bolt loaded",
    "shield-round": "a round wooden shield with a steel boss and a steel rim, seen from the front",
    "shield-heater": "a heater-shaped wooden shield with a steel rim and a painted stripe, seen from the front",
}

HELM_TEXT = {
    "cap": "a close-fitting dark brown leather cap that covers the hair, with a short stiff brim at the front, "
           "a stitched seam over the crown and a darker band round the edge, so it reads as a cap and not as "
           "hair; the face and ears stay clear",
    "full": "a plain iron helm in neutral cool steel greys (no pink, purple or warm tint) with a rounded crown, "
            "a nasal bar and cheek guards that covers the hair; the face stays clear",
    "circlet": "a slim silver circlet with one small blue gem, sitting on the hairline",
}


def look_reference(look, base):
    """ChatGPT's earlier armour picture for a look, when there is one (front-facing, on black)."""
    name = LOOK_REFERENCE.get(look)
    if name is None:
        return None
    path = f"{ARMOURS}/armor-{name}{'-f' if base == 'female' else ''}.png"
    return path if os.path.exists(os.path.join(ROOT, path)) else None


#: A look's head has to match the hero-head template the hair is cut on, in the exact skin tones.
LOOK_HEAD = (
    "THE HEAD'S SIZE AND PLACE: the attached hero-head template (a grey figure with a peach bald head in "
    "each pose) shows how big the head is and where it sits on the shoulders. Paint this hero's head the "
    "same size, shape and height as the template's peach head in the matching pose (on the bow sheet, as "
    "in the template's first pose), the face turned the same way: not smaller, not bigger, not turned "
    "more toward the viewer. The game puts the player's hairstyle on top, cut to fit that head.\n"
    "SKIN AND EYES EXACTLY: every skin pixel (face, ears, neck, hands, any bare arm) is one of the four "
    "skin colours above exactly, as if picked with an eyedropper: no warmer, oranger or pinker peach, no "
    "in-between shades, no blending into the outline. Irises exactly #3C78D2. Nothing that isn't skin is "
    "in those colours or close to them (no tan or peach leather, fur or cloth)."
)


def look_cards(w, looks):
    """Four cards (moves and three fight sets) for each look and base."""
    for look in looks:
        for base, tmpl in (("male", "a man"), ("female", "a woman")):
            who = (f"CHARACTER: the hero, {tmpl} of average build in their twenties, wearing the {look} "
                   f"armour look: {LOOK_TEXT[look]}. No cloak, no cape, no hood, no helmet. No class: nothing "
                   f"that marks a fighter, a mage or an archer beyond the armour.\n{HERO_HEAD}\n{LOOK_HEAD}")
            style = STYLE.replace("The same face, hair, colours and clothes as the portrait, in every pose.",
                                  "The same face and clothes in every pose.").replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)")
            ref = "kael" if base == "male" else "sera"
            att = (f"`{portrait_of(ref)}` (style only) and `{TEMPLATES}/portrait-template-{base}.png` "
                   f"(the body type)")
            armour = look_reference(look, base)
            if armour:
                att += (f" and `{armour}` (design reference only: how the armour is built; it's front-facing "
                        f"on black, so don't copy its pose or background)")
            for sheet in gear_table.LOOK_SHEETS:
                head = f"{SOURCES}/hero-hair/templates/hero-head-{base}.{'moves' if sheet == 'moves' else 'fight'}.png"
                a = att + f" and `{head}` (the head's size and place)"
                a += "" if sheet == "moves" else ", and the moves picture once you have it"
                w(card(f"{look} look, {base}: {sheet}", a, f"{SOURCES}/looks/look-{look}-{base}.{sheet}.png",
                       prompt(who, BOW_ROD_TEXT if sheet == "fight-bow" else ROD_TEXT, BADGE_TEXT, style,
                              LOOK_SHEET_TEXT[sheet], MAGENTA, AVOID)))


def weapon_cards(w):
    """Four pictures, four weapons or shields each in 2 x 2 cells."""
    for n, picture in enumerate(gear_table.WEAPON_PICTURES, 1):
        cells = []
        for i, shape in enumerate(picture, 1):
            if shape is None:
                cells.append(f"{i}. empty: leave it plain magenta")
            elif shape.startswith("shield-"):
                size = gear_table.SHIELDS[shape[len("shield-"):]]
                cells.append(f"{i}. {WEAPON_TEXT[shape]}, about {size * 7} pixels tall; the cyan dot is where "
                             f"the forearm holds it, at the middle of the shield")
            else:
                size = gear_table.WEAPONS[shape]
                cells.append(f"{i}. {WEAPON_TEXT[shape]}, about {size * 7} pixels long from tip to pommel, "
                             f"lying flat and pointing RIGHT; the cyan dot is where the hand holds it")
        body = prompt(
            "WEAPON PICTURE: four separate pieces of gear, one in each quarter of the picture, in reading "
            "order (top row left to right, then the bottom row): " + "; ".join(cells) + ".",
            "Each piece is drawn on its own, with no hand and no person, centred in its quarter (512 x 512 "
            "pixels, not drawn), the sizes above showing how big each is next to the others. Weapons point "
            "exactly right, level, side-on. The cyan dot is one flat pure cyan #00FFFF circle about 14 pixels "
            "across, painted on the piece; nothing else is cyan.",
            STYLE.split("Appealing faces")[0].strip().replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
            MAGENTA + " 1024 x 1024.", AVOID)
        w(card(f"Weapons {n}", f"`{portrait_of('kael')}` (style only)", f"{SOURCES}/weapons/weapons-{n}.png",
               body))


def helmet_cards(w):
    """Each helmet painted on the hero-head templates, moves and fight."""
    for kind in gear_table.HELMS:
        for base in gear_table.BASES:
            for sheet in ("moves", "fight"):
                body = prompt(
                    f"HELMET LAYER: paint ONLY a helmet on this template: {HELM_TEXT[kind]}. Paint it on "
                    "each of the eight peach heads, in the same pose as that head (it follows the head as it "
                    "tilts, bobs in the run and falls with the head in the down pose). Paint it in its own "
                    "full colours (steel greys, brown leather, silver), outlined in deep brown-plum.",
                    STYLE.split("Appealing faces")[0].strip().replace(
                        "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
                    "Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. "
                    "Don't move, resize or redraw them. 1536 x 1024.", AVOID)
                w(card(f"{kind} helm, {base}, {sheet}",
                       f"`{SOURCES}/hero-hair/templates/hero-head-{base}.{sheet}.png`",
                       f"{SOURCES}/helmets/helm-{kind}-{base}.{sheet}.png", body))


def portrait_armour_cards(w):
    """Each hero portrait repeated in four looks (2 x 2), then the leather cap for each base."""
    for portrait, number, looks in gear_table.portrait_armour_pictures():
        base = portrait.split("-")[1]
        cells = "; ".join(f"{i + 1}. {look}: {LOOK_TEXT[look]}" for i, look in enumerate(looks))
        body = prompt(
            "PORTRAIT ARMOUR: the attached portrait repeated 2 x 2, one copy in each of the four busts of the "
            "template, in reading order. Face, hair, eyes and head are unchanged from the attached "
            "portrait's neutral (first) head, the same in all four; only the shoulders and chest change, "
            f"each in a different armour look: {cells}. No helmet, no hood, no cloak.",
            "Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, "
            "deep #7A4535. Irises clear medium blue #3C78D2. Hair in neutral grey shades only (near-white "
            "#E6E6E6 to deep #3C3C46), so the game can colour it.",
            STYLE.replace("Slightly stylised proportions: the head is about one fifth of the figure's "
                          "whole height, so the face reads when small. ", "").replace(
                "The same face, hair, colours and clothes as the portrait, in every pose.",
                "The same face in every cell.").replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
            GREEN + " 1024 x 1024.", AVOID)
        w(card(f"Portrait armour, {portrait}, picture {number}",
               f"`{TEMPLATES}/portrait-quad-{base}.png` and `{SOURCES}/portraits/{portrait}.png` (the "
               f"portrait to repeat: use its first, neutral head)",
               f"{SOURCES}/portrait-parts/armour-{portrait}-{number}.png", body))
    for base in gear_table.BASES:
        body = prompt(
            "PORTRAIT LAYERS: HATS, one per bust in reading order: 1. a brown leather cap that fits close and "
            "covers the hair; 2-4. leave empty. Paint ONLY the hat, sitting on the head as worn over short "
            "hair, in its own colours.",
            "Leave the four peach busts and the green exactly as they are: don't paint faces, don't move or "
            "resize anything. 1024 x 1024.",
            STYLE.split("Appealing faces")[0].strip().replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)"), AVOID)
        w(card(f"hats-{base}-3", f"`{TEMPLATES}/portrait-quad-layer-{base}.png` and `{portrait_of('kael')}` "
               "(style only)", f"{SOURCES}/portrait-parts/hats-{base}-3.png", body))


def townsfolk():
    """The hidden townsfolk who have no card yet: from the room files."""
    already = set(NPCS) | {p[0] for p in NEW_PEOPLE}
    return [p for p in npc_census.census() if p["id"] not in already]


def townsfolk_cards(w):
    """A job for every hidden townsperson: a moves sheet for movers, a standing sheet for the rest."""
    style = STYLE.replace("The same face, hair, colours and clothes as the portrait, in every pose.",
                          "The same face, hair, colours and clothes in every pose.").replace(
        "the attached dialogue portrait", "the attached standing townsperson (style only: a different person)")
    for p in townsfolk():
        name = p["name"] or p["id"]
        says = " ".join(f'"{s}"' for s in p["says"][:3])
        where = " and ".join(p["rooms"])
        who = (f"CHARACTER: {name} (file name {p['id']}), a townsperson met in {where}. What they say: {says} "
               "(the lines are only to show who they are: don't paint any text). Invent the person from the "
               "name, the place and the lines: their trade, their clothes, what they carry or hold, a face, "
               "hair, build and colours of their own, an ordinary friendly townsperson of a harbour-town "
               "fantasy world, no armour unless their name says so. Anyone else in the game with the same "
               "title is a different person, so don't paint a typical one. The whole figure from head to feet.")
        att = (f"`{SOURCES}/npcs/tomas.stand.png` (pixel style and proportions only: a different person, so "
               f"not his face or clothes)")
        if p["moves"]:
            w(card(f"{name} ({p['id']}): moves", att, f"{SOURCES}/npcs/{p['id']}.moves.png",
                   prompt(who + " They walk about, so the eight poses show them walking and running, "
                          "carrying what they carry.", style, MOVES, MAGENTA, AVOID)))
        else:
            w(card(f"{name} ({p['id']}): standing", att, f"{SOURCES}/npcs/{p['id']}.stand.png",
                   prompt(who, style, STAND, MAGENTA, AVOID)))


def gear_sections(w):
    """Sections 11 and 12: the gear pictures and the townsfolk with no sprite yet."""
    first, later = gear_table.LOOKS[:5], gear_table.LOOKS[5:]
    w(f"""## 11. Gear: armour looks, weapons, helmets and portrait shoulders

What the player and the Soul-Bound wear shows on their sprite. Armour is painted as whole posed sheets;
weapons, shields and helmets are separate pictures the game lays on. Order: weapons and the leather look
for men first (priority 1, so Claude can check the markers), then helmets, portrait armour, the leather cap
and the townsfolk (priority 2), then every other look, the most-worn first ({", ".join(first)}), then
{", ".join(later)} (priority 3).

Two colour markers are painted into every look sheet so Claude can find where the weapon goes: a cyan
`#00FFFF` rod in the weapon hand and a green `#00FF00` badge on the shield arm. Claude paints both out.
Nothing else in a look is cyan or green. A look sheet has no class effects.

Look sheets are named `looks/look-<look>-<base>.<sheet>.png`, where the sheet is `moves`, `fight`
(every weapon but the bow, held in one hand) or `fight-bow` (the bow is painted in).
""")
    w("### 11.1 Weapons and shields (4 pictures)\n")
    weapon_cards(w)
    w(f"### 11.2 The most-worn looks ({len(first) * len(gear_table.BASES) * len(gear_table.LOOK_SHEETS)} pictures)\n")
    look_cards(w, first)
    w("### 11.3 Helmets (12 pictures)\n\nPainted on the hero-head templates Claude made, like the hair.\n")
    helmet_cards(w)
    w("### 11.4 Portrait armour and the leather cap (38 pictures)\n\nThe same hero portrait four times, each "
      "in a different look, so the shoulders can be laid on the portrait.\n")
    portrait_armour_cards(w)
    w(f"### 11.5 The rest of the looks ({len(later) * len(gear_table.BASES) * len(gear_table.LOOK_SHEETS)} pictures)\n")
    look_cards(w, later)
    people = townsfolk()
    movers = sum(1 for p in people if p["moves"])
    w(f"""## 12. Townsfolk with no sprite yet ({len(people)} pictures)

Everyone the game hides today because they have no sprite: one picture each, made from the room files by
`tools/pixel/npc_census.py`, so the list can't drift. {movers} of them walk about and get a moves picture
(8 poses); the other {len(people) - movers} stand and get a standing picture (4 poses). Attach Tomas's sprite
for the pixel style only. Save as `npcs/<id>.moves.png` or `npcs/<id>.stand.png`.
""")
    townsfolk_cards(w)


# ------------------------------------------------------------------------------------------- writing

def load_cast():
    """The cast's portrait looks, each without the name it starts with (the card says the name)."""
    with open(CAST, encoding="utf-8") as f:
        cast = {c["id"]: dict(c) for c in json.load(f)}
    for c in cast.values():
        head, _, rest = c["look"].partition(": ")
        if rest and head.strip() in (c["name"], c["name"].split(" (")[0]):
            c["look"] = rest
    return cast


def portrait_of(cid):
    return f"{PORTRAITS}/{cid}/front-facing/portrait-{cid}.neutral.png"


def prompt(*parts):
    return "```text\n" + "\n\n".join(p.strip() for p in parts if p) + "\n```\n"


#: Every card as a job, in the brief's order, for the bundle ChatGPT works through on its own (--bundle).
JOBS = []


def card(title, attach, save, body):
    files = re.findall(r"`([^`]+\.png)`", attach)
    JOBS.append(dict(title=title, attach=files, needs_moves="moves picture" in attach, save=save,
                     prompt=body.strip().removeprefix("```text\n").removesuffix("\n```").strip()))
    return f"#### {title}\n\n- **Attach:** {attach}\n- **Save as:** `{save}`\n\n{body}\n"


def full_cards(out, cid, name, look, extra, kind):
    who = (f"CHARACTER: {name}. {look}\nBuild: {extra['build']}. The whole figure: {extra['body']}. "
           f"Holds: {extra['held']}.")
    attach = f"`{portrait_of(cid)}` (their dialogue portrait: the face, hair and colours to match)"
    out.append(card(f"{name}: moves", attach, f"{SOURCES}/{kind}/{cid}.moves.png",
                    prompt(who, STYLE, MOVES, MAGENTA, AVOID)))
    out.append(card(f"{name}: fight", attach + ", and the moves picture once you have it",
                    f"{SOURCES}/{kind}/{cid}.fight.png",
                    prompt(who + f"\nSPECIAL (cell 4): {extra['special']}.", STYLE, FIGHT, MAGENTA, AVOID)))


def hero_cards(w, classes):
    """Two cards (moves, fight) for each class and base of the player's and the Soul-Bound's sprites."""
    for code, shown, outfit, held, special in classes:
        for base, tmpl in (("male", "a man"), ("female", "a woman")):
            who = (f"CHARACTER: the hero, {tmpl} of average build in their twenties, dressed as a {shown} "
                   f"(the class): {outfit}. Holds: {held}.\n{HERO_HEAD}")
            style = STYLE.replace("The same face, hair, colours and clothes as the portrait, in every pose.",
                                  "The same face and clothes in every pose.").replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)")
            ref = "kael" if base == "male" else "sera"
            att = (f"`{portrait_of(ref)}` (style only) and `{TEMPLATES}/portrait-template-{base}.png` "
                   f"(the body type)")
            w(card(f"{shown}, {base}: moves", att, f"{SOURCES}/heroes/hero-{code}-{base}.moves.png",
                   prompt(who, style, MOVES, MAGENTA, AVOID)))
            w(card(f"{shown}, {base}: fight", att + ", and the moves picture",
                   f"{SOURCES}/heroes/hero-{code}-{base}.fight.png",
                   prompt(who + f"\nSPECIAL (cell 4): {special}.", style, FIGHT, MAGENTA, AVOID)))


def build(cast):
    out = []
    w = out.append
    w("# Characters for ChatGPT: the new art direction for the people in the game\n")
    w("Written by `tools/pixel/sprites_v2_prompts.py`; run it again after changing it, don't edit this file "
      "by hand.\n")
    w("""This brief replaces how the game draws its people. **The dialogue portraits stay exactly as they are**:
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
""")
    w("""## 1. Rules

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
""")

    # ---- 5. Main characters
    w("## 5. Main characters: fully animated (two pictures each)\n")
    w("Priority 0 is what a demo shows first: the four companions who join in Act 1, and the first fight.\n")
    w("### 5.1 Priority 0: the companions\n")
    for cid in ("sera", "mira", "kael", "brannock"):
        c = cast[cid]
        full_cards(out, cid, c["name"], c["look"], MAIN[cid], "characters")
    w("### 5.2 Priority 1: the first fights and the Watch\n")
    for cid in ("red-gull", "grell", "bandit", "watch", "brisk", "hale"):
        c = cast.get(cid)
        name = c["name"] if c else "A Charcoal-burner"
        look = c["look"] if c else ""
        attach_id = cid if c else "red-gull"
        if not c:
            # No portrait of their own: the bandits share the Red Gulls' style reference.
            extra = FOES[cid]
            who = (f"CHARACTER: {name}. Build: {extra['build']}. The whole figure: {extra['body']}. "
                   f"Holds: {extra['held']}.")
            att = f"`{portrait_of(attach_id)}` (for the style only: this is a different person)"
            w(card(f"{name}: moves", att, f"{SOURCES}/characters/{cid}.moves.png",
                   prompt(who, STYLE.replace("as the portrait", "as described"), MOVES, MAGENTA, AVOID)))
            w(card(f"{name}: fight", att, f"{SOURCES}/characters/{cid}.fight.png",
                   prompt(who + f"\nSPECIAL (cell 4): {extra['special']}.",
                          STYLE.replace("as the portrait", "as described"), FIGHT, MAGENTA, AVOID)))
        else:
            full_cards(out, cid, name, look, FOES[cid], "characters")
    w("### 5.3 Priority 1: the Hollowed and the knights\n")
    w("These have no portrait of their own; attach Grell's portrait for the style only.\n")
    for cid, desc in FOES_NO_PORTRAIT.items():
        special = ""
        if "SPECIAL:" in desc:
            desc, special = desc.split("; SPECIAL: ")
        who = f"CHARACTER: {desc}." + (f"\nSPECIAL (cell 4): {special}." if special else
                                       "\nSPECIAL (cell 4): a heavy overhead blow.")
        style = STYLE.replace("as the portrait", "as described").replace(
            "the attached dialogue portrait", "the attached dialogue portrait (style only: a different person)")
        att = f"`{portrait_of('grell')}` (style only)"
        w(card(f"{cid}: moves", att, f"{SOURCES}/characters/{cid}.moves.png",
               prompt(who.split("\nSPECIAL")[0], style, MOVES, MAGENTA, AVOID)))
        w(card(f"{cid}: fight", att + ", and the moves picture", f"{SOURCES}/characters/{cid}.fight.png",
               prompt(who, style, FIGHT, MAGENTA, AVOID)))
    w("### 5.4 Priority 3: later companions\n")
    for cid in ("valencia", "corra"):
        c = cast[cid]
        full_cards(out, cid, c["name"], c["look"], MAIN[cid], "characters")

    # ---- 6. Heroes
    w("""## 6. The player and the Soul-Bound in the world

The player and the Soul-Bound wear their class: one sprite per class and base, painted with a bald head
and fixed skin tones. The game recolours skin and eyes to the player's choice and puts their hairstyle on
top. A Stoneborn or Hearthling hero is the same sprite made shorter by the game (rows taken out, the way
a pixel artist shrinks a sprite), so there's nothing extra to paint for them.

Attach the base's front-facing portrait template for the body type (it's the same person as the creation
screen makes), and **Sera's or Kael's portrait for the style only**.

### 6.1 Priority 0: the eight base classes, man and woman (32 pictures)
""")
    hero_cards(w, CLASSES)
    w("### 6.2 Priority 2: the advanced classes the trainers teach (32 pictures)\n")
    hero_cards(w, ADVANCED)
    w(f"""### 6.3 Priority 1: hairstyles on the hero (20 pictures)

**Wait for Claude before painting these.** Once the first hero sprites are converted, Claude makes a hair
template for each base and sheet: `{SOURCES}/hero-hair/templates/hero-head-<base>.moves.png` and
`.fight.png`, the hero's sixteen poses as flat grey silhouettes with the bald heads flat peach, on magenta,
exactly where the sprites' heads are.

For each hairstyle and base, attach the template and paste:
""")
    for hid, shown, desc in HAIRS:
        for base in ("male", "female"):
            body = prompt(
                f"HAIR LAYER: paint ONLY hair on this template: {desc}. Paint it on each of the eight peach "
                "heads, in the same pose as that head (falling with gravity, swinging a little in the walk "
                "and run, flying back in the hurt pose, spread on the floor in the down pose). Paint the "
                "hair in neutral grey shades only (from near-white #E6E6E6 to deep #3C3C46), so the game "
                "can colour it; outline it in the deepest grey.",
                STYLE.split("Appealing faces")[0].strip(),
                "Leave everything else exactly as it is: the grey bodies, the peach faces and the magenta. "
                "Don't move, resize or redraw them. 1536 x 1024.", AVOID)
            for sheet in ("moves", "fight"):
                w(card(f"{shown} hair, {base}, {sheet}",
                       f"`{SOURCES}/hero-hair/templates/hero-head-{base}.{sheet}.png`",
                       f"{SOURCES}/hero-hair/{hid}-{base}.{sheet}.png", body))
    w("Beards, hats, ears and horns on the hero sprite are drawn by Claude from the portrait parts below "
      "(they're a few pixels at sprite size).\n")

    # ---- 7. Portrait parts
    w(f"""## 7. The player's and the Soul-Bound's dialogue portraits

These are built from layers, all painted on the same front-facing template every dialogue portrait was
painted on, so they line up exactly. The templates are in `{TEMPLATES}/` (made by
`tools/pixel/sprites_v2_templates.py`):

- `portrait-grid-<base>.png`: thirteen bald heads in a 4 x 4 grid, for a face's thirteen expressions;
- `portrait-layer-<base>.png`: the head and shoulders flat peach, for one hairstyle;
- `portrait-quad-layer-<base>.png`: four peach busts, for four small layers (beards, hats, ears, horns);
- `portrait-quad-<base>.png`: four grey busts, for four classes' shoulders.

Skin is painted in the four fixed skin tones and hair in neutral greys, so the game can colour them to the
player's choice; eyes have clear blue irises, which it recolours.

### 7.1 Priority 0: faces (12 pictures, thirteen expressions each)
""")
    expr = ", ".join(f"{i + 1}. {e}" for i, e in enumerate(EXPRESSIONS))
    for fid, shown, desc in FACES:
        for base, who in (("male", "a young man"), ("female", "a young woman")):
            body = prompt(
                f"PORTRAIT FACE, {shown}: paint {who}'s face on each of the thirteen bald heads, front-facing "
                f"as the template is, the same person in every cell: {desc}. BALD: no hair, no hat, no beard; "
                "plain human ears; eyebrows yes. Neck and bare shoulders in skin. The thirteen expressions in "
                f"reading order, one per head: {expr}. Keep each head exactly where and as big as the "
                "template's; the last three cells stay empty green.",
                "Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, "
                "deep #7A4535. Irises clear medium blue. Brows and lashes deep brown.",
                STYLE.replace("Slightly stylised proportions: the head is about one fifth of the figure's "
                              "whole height, so the face reads when small. ", "").replace(
                    "The same face, hair, colours and clothes as the portrait, in every pose.",
                    "Match the attached portrait's style, not its person.").replace(
                    "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
                GREEN + " 1024 x 1024.", AVOID)
            ref = "kael" if base == "male" else "sera"
            w(card(f"Face {shown}, {base}",
                   f"`{TEMPLATES}/portrait-grid-{base}.png` and `{portrait_of(ref)}` (style only)",
                   f"{SOURCES}/portrait-parts/face-{fid}-{base}.png", body))
    w("### 7.2 Priority 0: hairstyles (10 pictures)\n")
    for hid, shown, desc in HAIRS:
        for base in ("male", "female"):
            body = prompt(
                f"PORTRAIT HAIR, {shown}: paint ONLY hair on this front-facing template: {desc}. Hair that "
                "falls behind the head is painted behind the shoulders; a fringe may cross the forehead but "
                "never the eyes (the eyes sit on the template's middle guide line).",
                "Paint the hair in neutral grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in "
                "the deepest grey, so the game can colour it.",
                "Leave the peach head and shoulders and the green exactly as they are: don't paint a face, "
                "don't move or resize anything. 1024 x 1024.",
                STYLE.split("Appealing faces")[0].strip().replace(
                    "the attached dialogue portrait", "the attached dialogue portrait (style only)"), AVOID)
            ref = "kael" if base == "male" else "sera"
            w(card(f"Hair {shown}, {base}", f"`{TEMPLATES}/portrait-layer-{base}.png` and "
                   f"`{portrait_of(ref)}` (style only)", f"{SOURCES}/portrait-parts/hair-{hid}-{base}.png", body))
    w("### 7.3 Priority 1: beards, hats, ears and horns (four to a picture)\n")
    groups = [
        ("beards-male", "male", "BEARDS, one per bust in reading order: " + ", ".join(
            f"{i + 1}. {s.lower()}" for i, (_, s) in enumerate(BEARDS)) +
         ". Paint ONLY the facial hair, in neutral greys (near-white #E6E6E6 to deep #3C3C46), on the lower "
         "face where it grows; nothing else."),
    ]
    for base in ("male", "female"):
        for k in range(0, len(HATS), 4):
            chunk = HATS[k:k + 4]
            groups.append((f"hats-{base}-{k // 4 + 1}", base, "HATS, one per bust in reading order: " + "; ".join(
                f"{i + 1}. {d}" for i, (_, d) in enumerate(chunk)) +
                (f"; {len(chunk) + 1}-4. leave empty" if len(chunk) < 4 else "") +
                ". Paint ONLY the hat, sitting on the head as worn over short hair, in its own colours."))
        for k in range(0, len(PEOPLE), 4):
            chunk = PEOPLE[k:k + 4]
            groups.append((f"people-{base}-{k // 4 + 1}", base, "PEOPLES' EARS AND HORNS, one per bust in "
                           "reading order: " + "; ".join(f"{i + 1}. {d}" for i, (_, d) in enumerate(chunk)) +
                           (f"; {len(chunk) + 1}-4. leave empty" if len(chunk) < 4 else "") +
                           ". Paint ONLY these; ears and horns in their own colours, any skin on them in the "
                           "skin tones light #F2C29B, mid #D99A6C, shade #B06E4B, deep #7A4535."))
    for gid, base, what in groups:
        body = prompt(f"PORTRAIT LAYERS: {what}",
                      "Leave the four peach busts and the green exactly as they are: don't paint faces, don't "
                      "move or resize anything. 1024 x 1024.",
                      STYLE.split("Appealing faces")[0].strip().replace(
                          "the attached dialogue portrait", "the attached dialogue portrait (style only)"), AVOID)
        w(card(gid, f"`{TEMPLATES}/portrait-quad-layer-{base}.png` and `{portrait_of('kael')}` (style only)",
               f"{SOURCES}/portrait-parts/{gid}.png", body))
    w("### 7.4 Priority 1: the class outfits at the shoulders (4 pictures)\n")
    for base in ("male", "female"):
        for k in range(0, len(CLASSES), 4):
            chunk = CLASSES[k:k + 4]
            what = "; ".join(f"{i + 1}. {shown}: {outfit}" for i, (_, shown, outfit, _, _) in enumerate(chunk))
            body = prompt(
                f"PORTRAIT OUTFITS, one per bust in reading order, painted over the grey neck and shoulders as "
                f"the collar and shoulders of the outfit, as a dialogue portrait shows them: {what}.",
                "Leave the grey heads exactly as they are (no face, no hair) and the green as it is. Don't move "
                "or resize anything. 1024 x 1024.",
                STYLE.split("Appealing faces")[0].strip().replace(
                    "the attached dialogue portrait", "the attached dialogue portrait (style only)"), AVOID)
            w(card(f"Outfits {base} {k // 4 + 1}", f"`{TEMPLATES}/portrait-quad-{base}.png` and "
                   f"`{portrait_of('kael' if base == 'male' else 'sera')}` (style only)",
                   f"{SOURCES}/portrait-parts/outfits-{base}-{k // 4 + 1}.png", body))

    # ---- 7.5 Finished hero portraits
    w("""### 7.5 Priority 0: finished hero portraits (12 pictures, thirteen expressions each)

The player and the Soul-Bound pick one of these instead of a portrait stacked from layers. Each is one
whole person: face, hair and plain clothes painted together, so nothing lines up wrong. Skin is in the
four fixed tones, hair in greys and irises blue, so the game can still recolour them.
""")
    for base, who, looks in (("male", "a young man", HERO_PORTRAITS_MALE),
                             ("female", "a young woman", HERO_PORTRAITS_FEMALE)):
        for n, (fid, hid) in enumerate(looks, 1):
            face = next(d for f, _, d in FACES if f == fid)
            hair = next(d for h, _, d in HAIRS if h == hid)
            body = prompt(
                f"HERO PORTRAIT: paint {who} on each of the thirteen bald heads, front-facing as the template "
                f"is, the same person in every cell: {face}; {hair}. Plain human ears. Clothes: {HERO_CLOTHES}. "
                f"The thirteen expressions in reading order, one per head: {expr}. Keep each head exactly where "
                "and as big as the template's; the last three cells stay empty green.",
                "Skin in exactly these four tones and no others: light #F2C29B, mid #D99A6C, shade #B06E4B, "
                "deep #7A4535. Irises clear medium blue #3C78D2. Brows and lashes deep brown. Hair in neutral "
                "grey shades only (near-white #E6E6E6 to deep #3C3C46), outlined in the deepest grey, so the "
                "game can colour it.",
                STYLE.replace("Slightly stylised proportions: the head is about one fifth of the figure's "
                              "whole height, so the face reads when small. ", "").replace(
                    "The same face, hair, colours and clothes as the portrait, in every pose.",
                    "Match the attached portrait's style, not its person.").replace(
                    "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
                GREEN + " 1024 x 1024.", AVOID)
            ref = "kael" if base == "male" else "sera"
            w(card(f"Hero portrait, {base} {n}",
                   f"`{TEMPLATES}/portrait-grid-{base}.png` and `{portrait_of(ref)}` (style only)",
                   f"{SOURCES}/portraits/hero-{base}-{n}.png", body))

    # ---- 8. NPCs
    w("""## 8. Townsfolk: standing NPCs (one picture each)

Everyone here mostly stands where they are, the way NPCs stand in a fantasy MMO town; the game idles
them with a breath and a blink, shows the talk pose while they speak, and uses the step when a scene
walks them somewhere. Priority 2, in the order a player meets them.
""")
    for cid in NPCS:
        c = cast.get(cid)
        if not c:
            continue
        who = (f"CHARACTER: {c['name']}. {c['look']}\nThe whole figure: continue the outfit in the portrait down "
               "to the feet in the same colours and spirit (practical trousers or a skirt, boots or shoes "
               "that suit them), holding whatever their work suggests.")
        w(card(c["name"], f"`{portrait_of(cid)}` (their dialogue portrait)", f"{SOURCES}/npcs/{cid}.stand.png",
               prompt(who, STYLE, STAND, MAGENTA, AVOID)))

    # ---- 8.1 New people
    w("""### 8.1 Priority 1: the side quests' new people (portrait first, then the sprite)

These four speak in the side quests and have no dialogue portrait yet. Paint the portrait first (all
thirteen expressions on the grid template, in the style of the cast's portraits), then the sprite, attaching
the new portrait the way every other card attaches theirs.
""")
    expr = ", ".join(f"{i + 1}. {e}" for i, e in enumerate(EXPRESSIONS))
    for pid, name, base, look, kind, extra in NEW_PEOPLE:
        ref = "tomas" if base == "male" else "odelle"
        body = prompt(
            f"DIALOGUE PORTRAIT: {name}, {look}. Paint this person's front-facing dialogue portrait on each of "
            f"the thirteen busts, head and shoulders, exactly where and as big as the template's busts, the same "
            f"person in every cell, with hair, clothes and colours as described. The thirteen expressions in "
            f"reading order: {expr}. The last three cells stay empty green.",
            STYLE.replace("Slightly stylised proportions: the head is about one fifth of the figure's whole "
                          "height, so the face reads when small. ", "").replace(
                "The same face, hair, colours and clothes as the portrait, in every pose.",
                "Match the attached portrait's style, not its person.").replace(
                "the attached dialogue portrait", "the attached dialogue portrait (style only)"),
            GREEN + " 1024 x 1024.", AVOID)
        w(card(f"{name}: portrait", f"`{TEMPLATES}/portrait-grid-{base}.png` and `{portrait_of(ref)}` "
               "(style only)", f"{SOURCES}/portraits/{pid}.png", body))
        made = f"`{SOURCES}/portraits/{pid}.png` (their new portrait: the face, hair and colours to match)"
        who = f"CHARACTER: {name}, {look}."
        if kind == "characters":
            who += f"\nBuild: {extra['build']}. The whole figure: {extra['body']}. Holds: {extra['held']}."
            w(card(f"{name}: moves", made, f"{SOURCES}/characters/{pid}.moves.png",
                   prompt(who, STYLE, MOVES, MAGENTA, AVOID)))
            w(card(f"{name}: fight", made + ", and the moves picture", f"{SOURCES}/characters/{pid}.fight.png",
                   prompt(who + f"\nSPECIAL (cell 4): {extra['special']}.", STYLE, FIGHT, MAGENTA, AVOID)))
        else:
            w(card(f"{name}: standing", made, f"{SOURCES}/npcs/{pid}.stand.png",
                   prompt(who + "\nThe whole figure, head to feet, as described.", STYLE, STAND, MAGENTA,
                          AVOID)))

    # ---- 9. Fix-ups
    w("""## 9. Fix-up prompts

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
""")
    gear_sections(w)
    return "\n".join(out).rstrip() + "\n"


def priority(save):
    """A job's priority (0 first), the brief's §10."""
    name = os.path.basename(save)
    if "/weapons/" in save:
        return 1
    if "/looks/" in save:
        # The first look goes early so its markers can be checked before the rest are painted.
        return 1 if name.startswith("look-leather-male.") else 3
    if "/helmets/" in save or name.startswith("armour-") or name.endswith("-3.png") and name.startswith("hats-"):
        return 2
    if "/npcs/" in save and name.split(".")[0] in {p["id"] for p in townsfolk()}:
        return 2
    if "/characters/" in save:
        cid = name.split(".")[0]
        return 0 if cid in ("sera", "mira", "kael", "brannock") else 3 if cid in ("valencia", "corra") else 1
    if "/heroes/" in save:
        return 0 if any(name.startswith(f"hero-{c[0]}-") for c in CLASSES) else 2
    if "/portrait-parts/" in save:
        return 0 if name.startswith(("face-", "hair-")) else 1
    if "/portraits/hero-" in save:
        return 0
    if "/portraits/" in save or name.split(".")[0] in [p[0] for p in NEW_PEOPLE]:
        return 1
    if "/hero-hair/" in save:
        return 1
    return 2


AUTO = """# START HERE: Legend Quest character art (for ChatGPT, working on its own)

You are making the character art for Legend Quest, a side-on fantasy pixel-art RPG, by yourself, job
after job, without waiting to be asked. The owner (Caleb Kiatoukaysi) has approved every job in
`jobs.json`. Everything you need is in this folder:

- `jobs.json`: every picture to make, in order: its `id`, `priority`, the files to `attach`, the exact
  `prompt`, and where to `save` it.
- `progress.json`: what's done. **Read it first, update it after every job.** It's how you pick up again
  after a usage limit or a new chat.
- `attach/`: every picture a job attaches (the dialogue portraits, the templates), at the paths the jobs
  name.
- `output/`: where you save what you make, at the path the job's `save` gives.
- `BRIEF.md`: the whole brief for people (the rules, the sizes, why). Read §1 and §2 once.

## The loop

1. Open `progress.json`. Take the first job in `jobs.json` whose status there is `todo` (or missing),
   lowest `priority` first, in file order within a priority. Skip jobs whose status is `blocked`.
2. Attach every file in the job's `attach` list: most are in `attach/`; one under `output/` is a picture
   an earlier job makes (a new person's portrait). If `attach_output` is set, also attach that picture
   from `output/` (the moves picture a fight picture must match). If anything under `output/` isn't made
   yet, do that job first.
3. Generate ONE picture with the job's `prompt`, word for word. Don't add to it or shorten it.
4. Check what came back against **The checks** below. If it fails, ask again with the matching fix-up
   prompt from BRIEF.md §9 (attach the failed picture), up to 3 tries in all.
5. Save it as a PNG at `output/<save>`, exactly the size the prompt says (1536 x 1024, or 1024 x 1024
   for portrait parts). Don't crop, rescale or retouch it yourself.
6. Write the job into `progress.json`: `"status": "done"` (or `"needs-review"` with a `note` if it
   still fails after 3 tries), `"tries"`, and the date.
7. Go straight on to the next job. Don't stop to ask; don't summarise after each one. After every 10
   jobs, write one line in `progress.json`'s `log` saying where you are.

Start a new chat for each character (each `moves` + `fight` pair), and after about eight pictures in any
chat, because long chats drift. A new chat starts by reading this file and `progress.json` again.

When every priority-0 job is done, say so in `progress.json`'s `log` ("priority 0 complete") so the owner
can send it to Claude to convert while you carry on.

## The checks (every picture)

- The exact size, with the background the prompt says (flat magenta #FF00FF for sprites, flat green
  #00FF00 for portrait parts) and nothing else on it: no text, labels, grid lines, borders or shadow.
- The right number of figures (8 on a moves or fight sheet, 4 on a standing sheet, 13 heads on a face
  grid, 4 busts on a quad, 4 pieces on a weapon picture), each whole inside its cell, **all the same size**, feet on one line.
- Every sprite facing RIGHT.
- The same person as the attached portrait in every pose: face, hair, colours, clothes, and what they
  hold. A fight sheet matches its moves sheet.
- Real pixel art: crisp square pixels, flat colours, a one-pixel deep brown-plum outline, **no black**,
  no blur or soft painting.
- For look sheets: the cyan rod and the green badge are there as the prompt says (no rod only in the cells
  it names), and no other weapon. For weapon pictures: each piece alone, flat, pointing right, with its cyan
  dot. For townsfolk sheets: 8 poses when it's a moves sheet, 4 when it's a standing sheet.
- For hero sprites: a BALD head and the four fixed skin tones. For hair, beard, hat and ear layers:
  only that layer is painted; the template's peach, grey and green are left as they were.

## Never

- Never use another game's characters, names, art or logos; never attach another game's pictures.
- Never change a job's design: if a prompt seems wrong, do it as written and add a `note`.
- Never paint the `blocked` jobs (the hairstyles on the hero sprites): they wait for templates Claude
  makes from the finished hero sprites. Claude will put the templates in `attach/` and change their
  status to `todo`.
- Never overwrite a `done` picture unless the owner asks.

## If you're working in the Legend Quest checkout (Codex)

Also copy `output/` into the repository at the same paths (they all start with
`tools/source/pixel/sprites-v2/`), and commit each finished character under the owner's identity
(calebkkiatoukaysi-ksu) with a plain message and no co-author lines. Don't push unless the owner asks.
"""


MARKER = "<!-- generated below -->"
OWN_TEXT = "Write your own instructions above the marker line. Everything below it is rewritten each time.\n\n"


def start_here(path):
    """START-HERE.md: whatever is above the marker stays as it is, the generated text goes below it."""
    above = OWN_TEXT
    if os.path.exists(path):
        with open(path, encoding="utf-8", newline="") as f:
            old = f.read()
        above = old.split(MARKER)[0] if MARKER in old else old.rstrip("\r\n") + "\n\n"
    return above + MARKER + "\n\n" + AUTO


def write_bundle(folder, text):
    """The folder ChatGPT works through on its own: START-HERE.md, jobs.json, progress.json, attach/, output/."""
    os.makedirs(folder, exist_ok=True)
    jobs, seen = [], set()
    for k, j in enumerate(JOBS):
        rel = j["save"].replace(SOURCES + "/", "")
        jid = rel[:-4].replace("/", "--")
        if jid in seen:
            continue
        seen.add(jid)
        job = dict(id=jid, priority=priority(j["save"]), title=j["title"],
                   # A picture this brief makes (a new person's portrait) is attached from output/, once made.
                   attach=[f"output/{a}" if a.startswith(SOURCES) and not os.path.exists(os.path.join(ROOT, a))
                           else f"attach/{a}" for a in j["attach"]],
                   attach_output=(f"output/{re.sub(r'[.]fight[a-z-]*[.]png$', '.moves.png', j['save'])}"
                                  if j["needs_moves"] else None),
                   save=j["save"], prompt=j["prompt"])
        if "/hero-hair/" in j["save"]:
            job["blocked"] = "waits for Claude's hero-head templates"
        jobs.append(job)
    jobs.sort(key=lambda j: j["priority"])
    missing = []
    for j in jobs:
        for a in j["attach"]:
            if a.startswith("output/"):
                continue
            src = os.path.join(ROOT, a[len("attach/"):])
            dst = os.path.join(folder, a)
            if os.path.exists(src):
                os.makedirs(os.path.dirname(dst), exist_ok=True)
                shutil.copyfile(src, dst)
            elif "/hero-hair/templates/" not in a:
                missing.append(a)
    os.makedirs(os.path.join(folder, "output", SOURCES), exist_ok=True)
    with open(os.path.join(folder, "jobs.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(dict(about="Legend Quest character art jobs; see START-HERE.md", jobs=jobs), f, indent=2,
                  ensure_ascii=False)
    progress = os.path.join(folder, "progress.json")
    if not os.path.exists(progress):
        with open(progress, "w", encoding="utf-8", newline="\n") as f:
            json.dump(dict(log=[], jobs={j["id"]: dict(status="blocked" if j.get("blocked") else "todo")
                                         for j in jobs}), f, indent=2)
    path = os.path.join(folder, "START-HERE.md")
    new = start_here(path)
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(new)
    with open(os.path.join(folder, "BRIEF.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    counts = {p: sum(1 for j in jobs if j["priority"] == p) for p in sorted({j["priority"] for j in jobs})}
    print("wrote the bundle to", folder, f"({len(jobs)} jobs by priority {counts})")
    if missing:
        print("MISSING attachments:", *sorted(set(missing)), sep="\n  ")
        return 1
    return 0


def main(argv):
    text = build(load_cast())
    if "--bundle" in argv:
        return write_bundle(argv[argv.index("--bundle") + 1], text)
    if "--check" in argv:
        with open(OUT, encoding="utf-8") as f:
            if f.read().replace("\r\n", "\n") != text:
                print("docs/characters-for-ChatGPT.md is out of date: run tools/pixel/sprites_v2_prompts.py")
                return 1
        print("up to date")
        return 0
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print("wrote", os.path.relpath(OUT, ROOT), f"({text.count('#### ')} cards)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
