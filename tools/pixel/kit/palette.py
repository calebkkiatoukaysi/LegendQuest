"""
The pixel kit's colours: every material is a ramp of tones made from one key colour the way a pixel
artist builds one by hand, and every colour on a kit piece is "this ramp, this tone".

A ramp is eight colours:

    0 line     the dark line drawn inside a figure (a seam, the edge under a belt)
    1 deep     the deepest shadow
    2 shadow   the shadow
    3 base     the key colour
    4 light    the lit tone
    5 shine    the highlight (a glint on metal, the band on hair)
    6 outline  the outline outside a pixel of this material: deep brown-violet with some of the ramp
    7 rim      the outline beside the ramp's lit tones, lighter, so a lit top edge isn't boxed in

Shadows lean toward cool violet-blue and highlights toward warm gold by fixed amounts
(docs/pixel-art-brief.md §1), and nothing is ever pure black: the darkest line is the brief's
#2a1f3d mixed with the material.

Because a piece only says "ramp, tone", recolouring is exact: the game swaps a whole ramp for the
skin, hair, eye or dye colour picked (palette.json holds a ramp for every swatch in
Characters/Parts/Swatches.cs, in each material's style), and no mask can drift.
"""

import colorsys
import json
import math
import os
import re

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))

#: The brief's outline ink.
INK = (42, 31, 61)

LINE, DEEP, SHADOW, BASE, LIGHT, SHINE, OUTLINE, RIM = range(8)
TONES = 8

#: Where shadows and highlights lean, as hues in Oklch degrees: violet-blue and warm gold.
COOL, WARM = 285.0, 100.0


def hex_rgb(colour):
    """A colour as (r, g, b), from '#rrggbb' or a tuple."""
    if isinstance(colour, str):
        colour = colour.lstrip("#")
        return tuple(int(colour[i:i + 2], 16) for i in (0, 2, 4))
    return tuple(int(c) for c in colour[:3])


def rgb_hex(rgb):
    return "#%02x%02x%02x" % tuple(max(0, min(255, int(round(c)))) for c in rgb[:3])


def _lin(c):
    c /= 255.0
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def _gam(c):
    c = max(0.0, min(1.0, c))
    return 255.0 * (12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055)


def oklab(rgb):
    r, g, b = (_lin(c) for c in rgb)
    l = 0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b
    m = 0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b
    s = 0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b
    l, m, s = (math.copysign(abs(v) ** (1 / 3), v) for v in (l, m, s))
    return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s)


def from_oklab(lab):
    L, a, b = lab
    l = (L + 0.3963377774 * a + 0.2158037573 * b) ** 3
    m = (L - 0.1055613458 * a - 0.0638541728 * b) ** 3
    s = (L - 0.0894841775 * a - 1.2914855480 * b) ** 3
    return (_gam(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
            _gam(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
            _gam(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s))


def oklch(rgb):
    L, a, b = oklab(rgb)
    return L, math.hypot(a, b), math.degrees(math.atan2(b, a)) % 360.0


def from_oklch(L, C, h):
    """A colour from lightness, chroma and hue, with the chroma brought in until it's a real colour."""
    for _ in range(24):
        a, b = C * math.cos(math.radians(h)), C * math.sin(math.radians(h))
        l = (L + 0.3963377774 * a + 0.2158037573 * b) ** 3
        m = (L - 0.1055613458 * a - 0.0638541728 * b) ** 3
        s = (L - 0.0894841775 * a - 1.2914855480 * b) ** 3
        lin = (4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
               -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
               -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s)
        if all(-0.002 <= v <= 1.002 for v in lin):
            break
        C *= 0.92
    return tuple(_gam(v) for v in lin)


def mix(a, b, t):
    """A colour t of the way from a to b, straight in sRGB (as the game mixes its outline)."""
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def _toward(h, target, amount):
    """A hue moved toward another by so many degrees, the short way round, never past it."""
    d = (target - h + 540.0) % 360.0 - 180.0
    return (h + math.copysign(min(abs(d), amount), d)) % 360.0


#: How each kind of material is graded. For each of deep, shadow, light and shine: how much of the
#: way to black (shadows) or to white (lights) it goes, how far its hue leans (degrees), and what
#: its chroma is multiplied by. `floor` is the least chroma a shadow or light has, so a grey still
#: gets cool shadows and warm lights; `cuts` are the light levels (0 to 1) where one tone gives way
#: to the next: deep|shadow|base|light|shine.
STYLES = {
    "cloth": dict(deep=(0.46, 34, 1.00), shadow=(0.24, 20, 1.06), light=(0.20, 14, 0.92), shine=(0.40, 22, 0.74),
                  floor=0.022, cuts=(0.16, 0.45, 0.70, 0.95)),
    "leather": dict(deep=(0.48, 36, 0.95), shadow=(0.25, 20, 1.04), light=(0.22, 16, 0.95), shine=(0.46, 26, 0.80),
                    floor=0.024, cuts=(0.17, 0.45, 0.70, 0.92)),
    "metal": dict(deep=(0.58, 40, 1.10), shadow=(0.32, 24, 1.10), light=(0.34, 16, 0.80), shine=(0.74, 24, 0.45),
                  floor=0.030, cuts=(0.20, 0.45, 0.66, 0.88)),
    "skin": dict(deep=(0.42, 46, 1.12), shadow=(0.20, 26, 1.14), light=(0.26, 12, 0.86), shine=(0.48, 18, 0.66),
                 floor=0.03, cuts=(0.15, 0.43, 0.73, 0.97)),
    "hair": dict(deep=(0.50, 36, 1.00), shadow=(0.27, 22, 1.05), light=(0.22, 18, 0.95), shine=(0.46, 30, 0.80),
                 floor=0.03, cuts=(0.18, 0.45, 0.70, 0.90)),
    "wood": dict(deep=(0.46, 34, 0.95), shadow=(0.24, 20, 1.02), light=(0.20, 14, 0.95), shine=(0.40, 22, 0.80),
                 floor=0.024, cuts=(0.17, 0.45, 0.70, 0.94)),
    "glow": dict(deep=(0.50, 30, 1.20), shadow=(0.26, 16, 1.15), light=(0.30, 22, 0.90), shine=(0.66, 34, 0.55),
                 floor=0.05, cuts=(0.15, 0.36, 0.62, 0.84)),
}


def ramp(key, style="cloth"):
    """The eight colours of a material's ramp from its key colour, as hex strings."""
    spec = STYLES[style]
    rgb = hex_rgb(key)
    L, C, h = oklch(rgb)
    floor = spec["floor"]

    def tone(which, cool):
        amount, lean, chroma = spec[which]
        if cool:
            l2 = L * (1.0 - amount)
            # A dark key has little room under it: its shadows keep some lift so they still read.
            l2 = max(l2, 0.115 + 0.05 * (1.0 - amount))
            c2 = max(C * chroma, floor * (1.0 if C > 0.02 else 1.25))
            h2 = _toward(h, COOL, lean) if C > 0.012 else COOL
        else:
            l2 = L + (1.0 - L) * amount
            # A dark key's lights have to step up enough to be seen at all.
            l2 = max(l2, L + 0.07 * (1 if which == "light" else 2))
            l2 = min(l2, 0.985)
            c2 = max(C * chroma, floor * 0.8) * min(1.0, (1.0 - l2) / 0.14 + 0.25)
            h2 = _toward(h, WARM, lean) if C > 0.012 else WARM
        return from_oklch(l2, c2, h2)

    deep, shadow, light, shine = tone("deep", True), tone("shadow", True), tone("light", False), tone("shine", False)
    base = tuple(float(c) for c in rgb)
    line = mix(INK, deep, 0.42)
    outline = mix(INK, tuple(c * 0.6 for c in base), 0.22)
    rim = mix(INK, shadow, 0.5)
    return [rgb_hex(c) for c in (line, deep, shadow, base, light, shine, outline, rim)]


def fixed(colours, style="cloth"):
    """A ramp given tone by tone (deep, shadow, base, light, shine), for something hand-picked like an eye; the lines are made from it."""
    deep, shadow, base, light, shine = (hex_rgb(c) for c in colours)
    line = mix(INK, deep, 0.42)
    outline = mix(INK, tuple(c * 0.6 for c in base), 0.22)
    rim = mix(INK, shadow, 0.5)
    return [rgb_hex(c) for c in (line, deep, shadow, base, light, shine, outline, rim)]


def eye_ramp(key):
    """An eye's ramp: the lash line, the pupil, the iris in shade, the iris, the lit iris and the glint."""
    rgb = hex_rgb(key)
    L, C, h = oklch(rgb)
    iris = from_oklch(min(0.74, max(0.42, L)), max(C, 0.05), h)
    dark = from_oklch(max(0.2, min(0.74, max(0.42, L)) * 0.55), max(C, 0.04) * 0.9, _toward(h, COOL, 20))
    lit = from_oklch(min(0.86, max(0.42, L) + 0.16), max(C, 0.05) * 0.9, _toward(h, WARM, 10))
    pupil = mix(INK, dark, 0.25)
    glint = (250, 248, 240)
    return fixed([rgb_hex(pupil), rgb_hex(dark), rgb_hex(iris), rgb_hex(lit), rgb_hex(glint)])


def skin_ramp(key):
    """A skin's ramp. Skin shadows go warm and rich (toward red-violet) rather than grey, and the lit tone toward peach-gold."""
    rgb = hex_rgb(key)
    L, C, h = oklch(rgb)
    if C < 0.03:
        # The Stoneborn's grey: an ordinary cool ramp, a little warmer in the light.
        return ramp(key, "skin")
    red = 22.0
    deep = from_oklch(max(0.16, L * 0.56), C * 1.10, _toward(_toward(h, red, 30), COOL - 360 if h < 105 else COOL, 10))
    shadow = from_oklch(L * 0.80, C * 1.22, _toward(h, red, 16))
    light = from_oklch(min(0.97, L + (1 - L) * 0.30), C * 0.80, _toward(h, WARM, 10))
    shine = from_oklch(min(0.985, L + (1 - L) * 0.55), C * 0.55, _toward(h, WARM, 16))
    base = tuple(float(c) for c in rgb)
    line = mix(INK, deep, 0.5)
    outline = mix(INK, tuple(c * 0.55 for c in base), 0.3)
    rim = mix(INK, shadow, 0.5)
    return [rgb_hex(c) for c in (line, deep, shadow, base, light, shine, outline, rim)]


#: The materials every part can name. Add one here rather than a one-off colour, so the cast shares a palette.
MATERIALS = {
    # Metals.
    "steel": ("metal", "#9aa3b4"),
    "iron": ("metal", "#6c7080"),
    "dark-iron": ("metal", "#4b4c5c"),
    "silver": ("metal", "#c2c8d6"),
    "gold": ("metal", "#dba63c"),
    "old-gold": ("metal", "#b08a3e"),
    "brass": ("metal", "#c2963e"),
    "bronze": ("metal", "#a8703a"),
    "copper": ("metal", "#c06a3a"),
    # Leathers.
    "leather": ("leather", "#7a4c2c"),
    "leather-dark": ("leather", "#4c3226"),
    "leather-tan": ("leather", "#a8713e"),
    "leather-pale": ("leather", "#c49a62"),
    "leather-black": ("leather", "#33303a"),
    "leather-red": ("leather", "#8a2f2a"),
    # Woods and the like.
    "wood": ("wood", "#8a5a32"),
    "wood-dark": ("wood", "#5c3b26"),
    "wood-pale": ("wood", "#c69c62"),
    "wood-ash": ("wood", "#a89878"),
    "bone": ("wood", "#e2d8bc"),
    "horn": ("wood", "#6a5548"),
    "rope": ("cloth", "#b89a62"),
    "tar": ("cloth", "#2e2c36"),
    # Cloths.
    "linen": ("cloth", "#e6dcc0"),
    "oatmeal": ("cloth", "#cdbb94"),
    "white": ("cloth", "#eeeae0"),
    "navy": ("cloth", "#2e3c6e"),
    "blue": ("cloth", "#3f5fa8"),
    "cove-blue": ("cloth", "#6f8fae"),
    "ink-blue": ("cloth", "#2c3a64"),
    "sky": ("cloth", "#78aede"),
    "crimson": ("cloth", "#a8262e"),
    "brick": ("cloth", "#b23a2c"),
    "raspberry": ("cloth", "#b02a52"),
    "ember": ("cloth", "#d8562a"),
    "moss": ("cloth", "#5c7a3a"),
    "forest": ("cloth", "#2f6240"),
    "olive": ("cloth", "#6e6c3a"),
    "mustard": ("cloth", "#c89a34"),
    "parchment": ("cloth", "#d6c49a"),
    "brown": ("cloth", "#6e4a30"),
    "dark-brown": ("cloth", "#4a3428"),
    "grey": ("cloth", "#868892"),
    "charcoal": ("cloth", "#3c3c48"),
    "black": ("cloth", "#2a2832"),
    "plum": ("cloth", "#6e2c5c"),
    "violet": ("cloth", "#6a44a8"),
    "undies": ("cloth", "#3a3440"),
    # Faces.
    "eye-white": ("cloth", "#f2ede4"),
    "lip": ("skin", "#c8705e"),
    "blush": ("skin", "#e0907a"),
    "tooth": ("cloth", "#f0ece2"),
    # Things that glow.
    "ember-glow": ("glow", "#f08a2a"),
    "gem-blue": ("glow", "#3aa0e8"),
    "gem-red": ("glow", "#e0364a"),
    "gem-green": ("glow", "#3ac87a"),
    "gem-violet": ("glow", "#a060e8"),
    "flame": ("glow", "#f8c040"),
}

#: The skin, hair and eye colour a part is drawn in until the game picks one.
DEFAULT_SKIN, DEFAULT_HAIR, DEFAULT_EYES = "#ecbc98", "#764628", "#6e4224"


def material(name):
    """A named material's style and ramp."""
    style, key = MATERIALS[name]
    return style, ramp(key, style)


def swatches():
    """The game's swatches, read from Characters/Parts/Swatches.cs so the two can't drift: {list: [(NAME, '#rrggbb')]}."""
    text = open(os.path.join(ROOT, "Characters", "Parts", "Swatches.cs"), encoding="utf-8").read()
    found = {}
    for which in ("Skin", "Hair", "Eyes", "Cloth"):
        start = text.index("IReadOnlyList<Swatch> %s " % which)
        body = text[start:text.index("};", start)]
        found[which.lower()] = [(m.group(1), "#%02x%02x%02x" % tuple(int(m.group(i)) for i in (2, 3, 4)))
                                for m in re.finditer(r'new\("([^"]+)",\s*new Color\((\d+),\s*(\d+),\s*(\d+)\)\)', body)]
        if not found[which.lower()]:
            raise SystemExit("No %s swatches found in Swatches.cs" % which)
    return found


def palette_file():
    """What palette.json holds: every style's cuts, and a ramp for every swatch the game can pick, in each style a dye can be."""
    lists = swatches()
    return {
        "version": 1,
        "tones": ["line", "deep", "shadow", "base", "light", "shine", "outline", "rim"],
        "skin": {key[1:]: skin_ramp(key) for _, key in lists["skin"]},
        "hair": {key[1:]: ramp(key, "hair") for _, key in lists["hair"]},
        "eyes": {key[1:]: eye_ramp(key) for _, key in lists["eyes"]},
        "dye": {style: {key[1:]: ramp(key, style) for _, key in lists["cloth"]} for style in ("cloth", "leather", "metal")},
    }


def write_palette(path):
    with open(path, "w", encoding="utf-8", newline="\n") as out:
        json.dump(palette_file(), out, indent=1)
        out.write("\n")


if __name__ == "__main__":
    # A swatch card of every material, for a look.
    from PIL import Image, ImageDraw
    names = list(MATERIALS)
    lists = swatches()
    rows = [(n, material(n)[1]) for n in names] + [("skin " + n, skin_ramp(k)) for n, k in lists["skin"]] \
        + [("hair " + n, ramp(k, "hair")) for n, k in lists["hair"]] + [("eyes " + n, eye_ramp(k)) for n, k in lists["eyes"]] \
        + [("dye " + n, ramp(k, "cloth")) for n, k in lists["cloth"]]
    half = (len(rows) + 1) // 2
    card = Image.new("RGB", (2 * 330, half * 18 + 4), (132, 150, 128))
    draw = ImageDraw.Draw(card)
    for i, (name, tones) in enumerate(rows):
        x, y = (i // half) * 330, (i % half) * 18 + 2
        for t, colour in enumerate(tones):
            draw.rectangle([x + 4 + t * 22, y, x + 4 + t * 22 + 21, y + 15], fill=hex_rgb(colour))
        draw.text((x + 4 + 8 * 22 + 6, y + 2), name, fill=(20, 20, 30))
    out = os.path.join(ROOT, "..", "kit-shots", "palette.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    card.save(out)
    print(out)
