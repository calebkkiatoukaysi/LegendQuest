"""
The twenty shared faces (ten men's, ten women's): only the features, drawn on the bald head from
its landmarks, so each reads as a different person at a glance and any hair, beard or helm goes
over any of them. The brows are the hair's colour and the irises the eyes', by role.

A face is a few choices (FACES): how the eyes are drawn, the brows' weight and tilt, the nose, the
mouth, and the marks of age or character. Add a face by adding a row.
"""

from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part

#: eyes: open | big | narrow | lidded | small.
#: brow: (weight: 1 thin, 2 full, 3 heavy; tilt: -1 stern, 0 level, 1 soft; low: whether it sits right on the eye).
#: nose: straight | snub | big | flat | long.   mouth: line | smile | smirk | small | thin | wide | set.   then any marks.
FACES = {
    "face-m01": dict(eyes="big", brow=(1, 1, False), nose="snub", mouth="small", marks=("freckles",)),
    "face-m02": dict(eyes="big", brow=(1, 0, False), nose="straight", mouth="small"),
    "face-m03": dict(eyes="open", brow=(2, 0, False), nose="straight", mouth="line"),
    "face-m04": dict(eyes="narrow", brow=(2, -1, False), nose="straight", mouth="smirk"),
    "face-m05": dict(eyes="open", brow=(3, 0, False), nose="big", mouth="set"),
    "face-m06": dict(eyes="small", brow=(3, -1, True), nose="flat", mouth="wide"),
    "face-m07": dict(eyes="open", brow=(1, 1, False), nose="snub", mouth="smile", marks=("laugh",)),
    "face-m08": dict(eyes="lidded", brow=(1, -1, False), nose="long", mouth="thin"),
    "face-m09": dict(eyes="narrow", brow=(3, -1, True), nose="big", mouth="set", marks=("lines", "nick")),
    "face-m10": dict(eyes="lidded", brow=(3, 1, False), nose="big", mouth="thin", marks=("lines", "hollow")),
    "face-f01": dict(eyes="big", brow=(1, 1, False), nose="snub", mouth="small", lips=True, marks=("freckles",)),
    "face-f02": dict(eyes="big", brow=(1, 1, False), nose="snub", mouth="small", lips=True, lashes=True),
    "face-f03": dict(eyes="open", brow=(1, 0, False), nose="straight", mouth="line", lips=True, lashes=True),
    "face-f04": dict(eyes="open", brow=(1, -1, False), nose="snub", mouth="smirk", lips=True, lashes=True),
    "face-f05": dict(eyes="lidded", brow=(1, 0, False), nose="straight", mouth="thin", lips=True, lashes=True),
    "face-f06": dict(eyes="open", brow=(1, 1, False), nose="snub", mouth="small", lips=True, marks=("blush",)),
    "face-f07": dict(eyes="narrow", brow=(2, 0, False), nose="straight", mouth="set", lips=True, marks=("chin-scar",)),
    "face-f08": dict(eyes="open", brow=(2, 1, False), nose="big", mouth="smile", lips=True, marks=("laugh", "blush")),
    "face-f09": dict(eyes="narrow", brow=(1, -1, False), nose="long", mouth="thin", lips=True, marks=("lines",)),
    "face-f10": dict(eyes="lidded", brow=(1, 1, False), nose="snub", mouth="smile", lips=True, marks=("lines", "hollow")),
}


def draw_face(L, head, spec):
    """Draws a face's features on a head's layer."""
    m = head.m
    e, bx, fx = m["eye"], m["near"], m["far"]
    small = False
    eyes = spec["eyes"]
    lashes = spec.get("lashes", False)

    # Only the eyes themselves are kept through the poser's tidying (and count double when the head
    # turns); a lid, a brow or a mouth is a short line that survives on its own, and kept it would
    # thicken into a mask whenever the head tilts.
    def skin(x, y, tone):
        L.dot(x, y, "skin", tone, keep=False)

    def eye(x, y, tone):
        # The lid and lash line is the skin's own dark line, softer than ink: near black, the eyes read as a mask.
        if tone == LINE:
            L.dot(x, y, "skin", LINE if x < fx else DEEP, keep=False)
        else:
            L.dot(x, y, "eyes", tone)

    # --- the eyes: the near one three pixels, the far one two, both looking where the figure faces.
    if eyes in ("open", "big"):
        for x in (bx, bx + 1, bx + 2, fx, fx + 1):
            eye(x, e, LINE)
        L.dot(bx, e + 1, "eye-white", BASE)
        eye(bx + 1, e + 1, SHADOW)
        eye(bx + 2, e + 1, DEEP)
        eye(fx, e + 1, SHADOW)
        eye(fx + 1, e + 1, DEEP)
        if eyes == "big":
            # A taller eye: the iris runs up into the lid's row with a glint on it, the lid a row higher.
            eye(bx + 1, e, SHINE)
            eye(bx + 2, e, DEEP)
            eye(fx, e, LIGHT)
            eye(fx + 1, e, DEEP)
            L.dot(bx, e, "eye-white", BASE)
            for x in (bx, bx + 1, bx + 2, fx, fx + 1):
                eye(x, e - 1, LINE)
        if lashes:
            eye(bx - 1, e - (1 if eyes == "big" else 0), LINE)
    elif eyes == "narrow":
        for x in (bx, bx + 1, bx + 2, fx, fx + 1):
            eye(x, e, LINE)
        L.dot(bx, e + 1, "eye-white", SHADOW)
        eye(bx + 1, e + 1, SHADOW)
        eye(bx + 2, e + 1, DEEP)
        eye(fx, e + 1, SHADOW)
        eye(fx + 1, e + 1, DEEP)
    elif eyes == "lidded":
        for x in (bx, bx + 1, bx + 2, fx, fx + 1):
            skin(x, e, SHADOW)
            eye(x, e + 1, LINE)
        eye(bx + 1, e + 1, SHADOW)
        eye(fx, e + 1, SHADOW)
        if lashes:
            eye(bx - 1, e + 1, LINE)
    else:  # small
        eye(bx + 1, e, LINE)
        eye(bx + 2, e, LINE)
        eye(bx + 1, e + 1, SHADOW)
        eye(bx + 2, e + 1, DEEP)
        eye(fx, e, LINE)
        eye(fx, e + 1, DEEP)

    # --- the brows, the hair's colour.
    weight, tilt, low = spec["brow"]
    by = m["brow"] + (1 if low else 0)
    if eyes == "big":
        by = min(by, e - 3) if not small else e - 2
    tone = SHADOW if weight == 1 else DEEP
    near = [(bx + i, by) for i in range(3)]
    far = [(fx, by), (fx + 1, by)]
    if weight == 3:
        near = [(bx - 1 + i, by) for i in range(4)]
    if tilt < 0:      # stern: the inner ends pulled down
        near[-1] = (near[-1][0], by + 1)
        far[0] = (far[0][0], by + 1)
    elif tilt > 0:    # soft: the outer end lowered
        near[0] = (near[0][0], by + 1)
    lid = e - 1 if eyes == "big" else e
    for x, y in near + far:
        if y < lid:
            L.dot(x, y, "hair", tone, keep=False)

    # --- the nose: a lit tip on the profile and the shade under it.
    nx, ny = m["nose"]
    nose = spec["nose"]
    if nose != "flat":
        skin(nx + 1, ny, BASE)
        if nose in ("big", "long"):
            skin(nx + 1, ny - 1, BASE)
        if nose == "big":
            skin(nx + 1, ny + 1, SHADOW)
    skin(nx, ny, LIGHT)
    skin(nx, ny + 1, SHADOW)
    if nose != "snub":
        skin(nx - 1, ny + 1, SHADOW)

    # --- the mouth.
    my, x0, x1 = m["mouth"]
    mouth = spec["mouth"]
    lips = spec.get("lips", False)
    material, tone = ("lip", SHADOW) if lips else ("skin", DEEP)
    xs = list(range(x0, x1 + 1))
    if mouth == "small":
        xs = xs[-2:]
    elif mouth == "wide":
        xs = [x0 - 1] + xs
    for x in xs:
        L.dot(x, my, material, tone, keep=False)
    if mouth == "smile":
        skin(xs[0] - 1, my - 1, SHADOW)
    elif mouth == "smirk":
        skin(xs[-1], my, BASE)
        L.dot(xs[-1], my - 1, material, tone, keep=False)
    elif mouth == "set":
        skin(xs[0], my + 1, SHADOW)
    elif mouth == "thin":
        skin(xs[0], my, SHADOW)
    if lips and mouth not in ("thin", "set") and not small:
        for x in xs[-2:]:
            L.dot(x, my + 1, "lip", BASE, keep=False)

    # --- the marks of age and character.
    marks = spec.get("marks", ())
    if "freckles" in marks:
        skin(bx + 1, e + 3, SHADOW)
        if not small:
            skin(bx + 3, e + 3, SHADOW)
    if "blush" in marks:
        L.dot(bx, e + 3, "blush", BASE, keep=False)
        L.dot(bx + 1, e + 3, "blush", BASE, keep=False)
    if "laugh" in marks:
        skin(bx - 1, e + 2, SHADOW)
    if "lines" in marks:
        skin(bx, e + 2, SHADOW)
        skin(bx + 1, e + 2, SHADOW)
        skin(x0 - 1, my - 1, SHADOW)
    if "hollow" in marks:
        skin(bx, e + 4, SHADOW)
        skin(bx, e + 3, SHADOW)
    if "nick" in marks:
        skin(near[1][0], near[1][1], LIGHT)
    if "chin-scar" in marks:
        skin(x1, my + 2, LIGHT)


@part(*FACES, slot="face", pack="face")
def face(p, head):
    draw_face(p["head"], head, FACES[p.id])
