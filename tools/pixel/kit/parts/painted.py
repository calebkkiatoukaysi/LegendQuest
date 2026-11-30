"""
Outfits converted from the painted sprites (ChatGPT's, as the game's atlas has them) into kit
pieces, standing in for the kit's own drawing of the same id.

One converter does them all (convert.py): each painted piece is laid on the build's own grid
through the same scaling the kit lays the build's joints with, so it lands on the build's bones
without being fitted by hand; its outline is taken off (the poser draws the figure's); its colours
are sorted into a few materials, each a ramp of the kit's, the two biggest declared Base and Trim
so the outfit dyes; and it's closed up against the kit body under it, which isn't quite the
painted body's shape. An outfit is added by adding its id to OUTFITS.

Where the kit's own drawing reads better at true size, the id is left out and the kit's stays
(see KEPT, with why).
"""

from .. import canvas, convert, rig
from ..body import draw_body
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part

np = canvas.np

#: The converted outfits, and the pack each is saved in (the pack the kit's own drawing of it was in).
OUTFITS = {
}

#: Outfits the converter was tried on and the kit's own drawing kept, with why. ChatGPT's sprites
#: are painted at about twice the kit's resolution (a painted block is ~3.5 atlas pixels, an art
#: pixel 6.9), so a two-to-one reduction loses the laces, straps and trims that carry them, and at
#: true size the kit's drawing of the same design reads cleaner every time it was tried.
KEPT = {
    "armor-sera": "the laced boots, the belt pouches and the tunic's trim blur to brown and green patches; the kit's green tunic is the same design, clean",
    "armor-brannock": "reads, but the mail sleeves and the plate's trim are noise at true size; the kit's plate and kilt is the same design",
    "armor-kael": "the straps and wraps blur; the kit's drawing was redrawn by hand to ChatGPT's design instead (parts/armor_cast.py)",
}

#: To look at a conversion without keeping it: LQ_KIT_PAINTED=armor-sera,armor-kael python -m tools.pixel.kit.review sera kael
import os as _os
for _pid in filter(None, _os.environ.get("LQ_KIT_PAINTED", "").split(",")):
    OUTFITS.setdefault(_pid, "armor-cast")

_bodies = {}


def body_masks(fig):
    """The kit body's pieces on a build, as masks: what an outfit has to close up against."""
    key = fig.build.key
    if key not in _bodies:
        bare = rig.Part(rig.PartDef("bare", "body"), fig)
        draw_body(bare, fig)
        _bodies[key] = {name: layer.mat > 0 for name, layer in bare.layers.items()}
    return _bodies[key]


def settle(mat, tone, rounds=1):
    """Clean clusters: each pixel takes the material and tone commonest among itself (counted three times) and its eight neighbours."""
    for _ in range(rounds):
        solid = mat > 0
        code = np.where(solid, mat.astype(np.int32) * 8 + tone, 0)
        best, most = code.copy(), np.zeros(code.shape, np.int16)
        for value in np.unique(code[solid]):
            count = 2 * (code == value).astype(np.int16)
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    count += canvas.shift(code, dx, dy) == value
            better = count > most
            best[better], most[better] = value, count[better]
        mat = np.where(solid, best // 8, 0).astype(np.uint8)
        tone = np.where(solid, best % 8, 0).astype(np.int8)
    return mat, tone


def draw_outfit(p, fig):
    pid = p.id
    mats = convert.materials(pid)
    index, dyes = [], ["base", "trim"]
    for i, m in enumerate(mats):
        if m["skin"]:
            # Painted bare skin: left clear, so the kit body's skin (in the figure's own colour) shows.
            index.append(0)
            continue
        name = dyes.pop(0) if dyes else "c%d" % i
        if name in ("base", "trim"):
            p.dye(name, m["key"], m["style"])
        else:
            p.colour(name, m["key"], m["style"])
        index.append(p.material(name))
    index = np.array(index, np.uint8)
    # For each material, the nearest that isn't skin.
    fallback = np.arange(len(mats))
    for i, m in enumerate(mats):
        if m["skin"]:
            others = [j for j in range(len(mats)) if not mats[j]["skin"]]
            fallback[i] = min(others, key=lambda j: float(((mats[j]["centre"] - m["centre"]) ** 2).sum())) if others else i
    bodies = body_masks(fig)
    OX, OY = canvas.OX, canvas.OY
    for key in convert.piece_keys(pid):
        left, top, covered, rgb = convert.body_cells(pid, key, fig.W, fig.H)
        if not covered.any():
            continue
        which, tone = convert.cut_outfit(pid, covered, rgb)
        mat = np.zeros((canvas.HEIGHT, canvas.WIDTH), np.uint8)
        tones = np.zeros((canvas.HEIGHT, canvas.WIDTH), np.int8)
        h, w = covered.shape
        rows, cols = slice(OY + top, OY + top + h), slice(OX + left, OX + left + w)
        if not key.startswith(("arm_", "hand_", "torso")):
            # Only an arm, a hand or the neck is ever bare: a skin-coloured patch on a leg or a boot is leather.
            which = np.where(index[which] == 0, fallback[which], which)
        mat[rows, cols] = np.where(covered, index[which], 0)
        tones[rows, cols] = np.where(covered, tone, 0)
        mat, tones = close_up(mat, tones, bodies.get(key))
        mat, tones = settle(mat, tones)
        L = p[key]
        solid = mat > 0
        L.mat[solid] = mat[solid]
        L.tone[solid] = tones[solid]
    side_foot(p, bodies)


def close_up(mat, tone, body):
    """
    An outfit's piece closed up against the kit body under it: where the body's own edge shows as
    a sliver beside the cloth (the painted body was a little narrower there), the cloth is carried
    out over it. Bare skin the outfit means to show (an arm below a sleeve, a neck) is wider than
    a sliver and is left.
    """
    if body is None:
        return mat, tone
    for _ in range(2):
        solid = mat > 0
        bare = body & ~solid
        if not bare.any():
            break
        for dx in (1, -1):
            # A bare body pixel with cloth on one side and nothing (or cloth) two along on the other.
            near = canvas.shift(solid, dx, 0)
            beyond = canvas.shift(body & ~solid, -dx, 0) & canvas.shift(body & ~solid, -2 * dx, 0)
            take = bare & near & ~beyond
            src_m, src_t = canvas.shift(mat, dx, 0), canvas.shift(tone, dx, 0)
            mat = np.where(take, src_m, mat)
            tone = np.where(take, src_t, tone)
            solid = mat > 0
            bare = body & ~solid
    return mat, tone


def side_foot(p, bodies):
    """The near foot side on (the runs swap it in): the kit body's, in the boot's material."""
    from ..rig import SIDE_FOOT
    foot = p.layers.get("foot_near")
    shape = bodies.get(SIDE_FOOT)
    if foot is None or shape is None or not (foot.mat > 0).any():
        return
    values = foot.mat[foot.mat > 0]
    material = int(np.bincount(values).argmax())
    L = p[SIDE_FOOT]
    L.mat[shape] = material
    L.tone[shape] = BASE
    L.tone[shape & canvas.edge(shape, "bottom")] = DEEP
    L.tone[shape & canvas.edge(shape, "top")] = LIGHT


def register(ids, pack):
    part(*ids, slot="armor", pack=pack, replace=True)(draw_outfit)


for _pack in sorted(set(OUTFITS.values())):
    register([pid for pid in OUTFITS if OUTFITS[pid] == _pack], _pack)
