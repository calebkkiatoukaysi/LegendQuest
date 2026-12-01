"""
Names and sizes shared by the gear jobs (sprites_v2_prompts.py) and the gear cutters
(cut_character.py, cut_weapon.py, cut_portrait_parts.py), so both sides agree.

Armour looks are keyed by the item Layer without "armour-" (Items/ItemCatalog.cs). Travelling
clothes and no armour use "clothes". Weapons and shields use the Layer without its prefix.

Written by Caleb Kiatoukaysi for Legend Quest.
"""

BASES = ("male", "female")

# Armour looks, most-worn first (leather is 12 classes' starting armour, then chain 4, scale 4, robes 3, hide 2).
LOOKS = ("leather", "chain", "scale", "robe", "hide", "clothes", "padded", "studded", "chain-shirt", "plate")

# The sheets of a look, in the order they sit in the cut strip (8 frames each, 24 in all).
# Every weapon is painted in one hand. Two-handers swing two-handed in fights by moving the weapon
# through the off hand, so there's no two-hand sheet.
LOOK_SHEETS = ("moves", "fight", "fight-bow")
LOOK_FRAMES = 8 * len(LOOK_SHEETS)

# Grip marker: a plain rod in the weapon hand. Off-hand marker: a small badge on the off forearm.
ROD = (0, 255, 255)
BADGE = (0, 255, 0)
MARKER_TOLERANCE = 60

# Frames of each set where the off-hand item (shield or second blade) is in front of the body.
# Index within the set's 8 frames. Everywhere else the far arm is turned away, so it's behind.
OFFHAND_FRONT = {
    "moves": (),
    "fight": (0, 4),  # ready with the shield up, block
    "fight-bow": (),
}

# Frames that may have nothing in hand (no rod): talk on the moves sheet, down on every fight set.
EMPTY_HANDED = {
    "moves": (7,),
    "fight": (6,),
    "fight-bow": (6,),
}

# Weapon shapes and their length in art pixels next to a 98-pixel hero, tip to pommel.
WEAPONS = {
    "dagger": 16, "shortsword": 26, "longsword": 34, "rapier": 34, "scimitar": 30, "axe": 28,
    "greatsword": 46, "hammer": 32, "mace": 28, "staff": 56, "spear": 60, "bow": 44, "crossbow": 34,
}

# Shields and their height in art pixels.
SHIELDS = {"round": 26, "heater": 28}

# Weapon pictures: four cells each (2 x 2, reading order). None is an empty cell.
WEAPON_PICTURES = (
    ("dagger", "shortsword", "longsword", "rapier"),
    ("scimitar", "axe", "greatsword", "hammer"),
    ("mace", "staff", "spear", "bow"),
    ("crossbow", "shield-round", "shield-heater", None),
)

# Rotations cut for each weapon (22.5 degree steps). 0 points right, angles turn clockwise on screen.
ANGLES = 16

# Helmets by Layer (helm-<kind>) and whether they hide the hair.
HELMS = {"cap": True, "full": True, "circlet": False}

# Hero portraits that get armour shoulders (Content/Portraits/hero-<base>-<n>.png).
HERO_PORTRAITS = tuple(f"hero-{base}-{n}" for base in BASES for n in range(1, 7))


def portrait_armour_pictures():
    """(portrait, picture number, looks in its 2 x 2 cells) for every portrait-armour job."""
    out = []
    for portrait in HERO_PORTRAITS:
        for k in range(0, len(LOOKS), 4):
            out.append((portrait, k // 4 + 1, LOOKS[k:k + 4]))
    return out
