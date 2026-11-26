"""
The head: the bald skull every face, hairstyle, beard and helm is drawn on, in each of the four
head sizes, three-quarters on and facing right like the body.

At this size a head is placed by hand, not computed: each size's outline is a list of rows, and its
landmarks (where the brows, eyes, nose, mouth and ear go) are whole pixels, so a face reads as a
face: eyes two or three pixels with a glint, a brow over each, a mouth that reads. Everything on
the head is drawn about the neck (0, 0 here is the build's neck anchor) from these landmarks, so a
hairstyle or a helm fits every face and every size.
"""

from . import canvas
from .canvas import lathe
from .palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE

#: The grown head's outline: for each row from the crown down, its first and last pixel across, from the neck anchor.
OUTLINE = (-14, [(-3, 2), (-5, 4), (-6, 5), (-7, 5), (-7, 5), (-7, 5), (-7, 5), (-7, 5), (-7, 5), (-6, 5), (-5, 5), (-3, 5), (-2, 4), (-1, 4), (0, 3)])

#: The grown head's landmarks. brow: the row the brows are on. eye: the eyes' top row (they're two rows).
#: near/far: each eye's left pixel. nose: the tip. mouth: its row and its first and last pixel.
#: ear: its left pixel and top row.
MARKS = dict(brow=-9, eye=-7, near=-1, far=3, nose=(5, -5), mouth=(-2, 1, 3), ear=(-4, -7), top=-14, left=-7, right=5)

#: The smaller heads are the grown one with whole rows and columns taken out, the way a pixel artist
#: shrinks a sprite by hand: a row of forehead, the column at the back of the skull, then the row
#: between nose and mouth and the column between the eyes. So everything drawn on the head (a face,
#: a hairstyle, a helm) is drawn once, on the grown head, and fits all four.
SEAMS = {
    "a": ((), ()),
    "b": ((-11,), (-6,)),
    "c": ((-11, -4), (-6, 2)),
    "d": ((-12, -11, -4), (-6, -5, 2)),
}


def shrink(pieces, cls):
    """Head pieces drawn on the grown head, with a smaller head's rows and columns taken out. The neck anchor stays put."""
    rows, cols = SEAMS[cls]
    if not rows and not cols:
        return pieces
    np = canvas.np
    out = {}
    for key, (left, top, w, h, data) in pieces.items():
        ys = [y for y in range(top, top + h) if y not in rows]
        xs = [x for x in range(left, left + w) if x not in cols]
        if not ys or not xs:
            continue
        cut = data[np.ix_([y - top for y in ys], [x - left for x in xs])]

        def moved(v, seams):
            return v + sum(1 for s in seams if s < 0 and v < s) - sum(1 for s in seams if s >= 0 and v > s)
        out[key] = (moved(xs[0], cols), moved(ys[0], rows), len(xs), len(ys), np.ascontiguousarray(cut))
    return out


class Head:
    """The grown head's outline and landmarks, for whatever is drawn on it."""

    def __init__(self, cls="a", male=True):
        #: The size it will be shrunk to; it's always drawn as the grown head.
        self.cls = cls
        self.male = male
        self.top, self.rows = OUTLINE
        self.m = dict(MARKS)
        self.bottom = self.top + len(self.rows) - 1
        self.left, self.right = self.m["left"], self.m["right"]

    def row(self, y):
        """A row's first and last pixel, or None above the crown or below the chin."""
        i = y - self.top
        return self.rows[i] if 0 <= i < len(self.rows) else None

    def mask(self):
        m = canvas.np.zeros((canvas.HEIGHT, canvas.WIDTH), bool)
        for i, (x0, x1) in enumerate(self.rows):
            m[canvas.OY + self.top + i, canvas.OX + x0:canvas.OX + x1 + 1] = True
        return m

    def form(self):
        """The skull as a lit form: round, its front turned right, the brow catching the light."""
        rows = []
        for i, (x0, x1) in enumerate(self.rows):
            rows.append((self.top + i + 0.5, x0, x1 + 1))
        f = lathe([(self.top, rows[0][1], rows[0][2])] + rows + [(self.bottom + 1, rows[-1][1], rows[-1][2])], front=0.42, roundness=0.86, slope=0.5, smooth=False)
        f.mask = self.mask()
        return f


def draw_head(part, head):
    """The bald head: the skull and the ear."""
    L = part["head"]
    m = head.m
    f = head.form()
    L.put(f, "skin")
    PX, PY = canvas.PX, canvas.PY
    # The back of the skull turns away from the light, and the jaw's underside is in the neck's shadow.
    L.shade(f.where(PX < head.left + 2.2), -0.16)
    L.shade(f.where(PY > head.bottom - 0.2), -0.14)
    # The ear: a lit rim and its hollow.
    ex, ey = m["ear"]
    for dy in range(3):
        L.dot(ex, ey + dy, "skin", BASE if dy < 2 else SHADOW, keep=False)
        L.dot(ex + 1, ey + dy, "skin", SHADOW, keep=False)
    L.dot(ex + 1, ey + 1, "skin", DEEP, keep=False)
    return L
