"""
The capes of the court, the realm and the enemies. Each hangs behind everything, from the shoulders.

The cape's piece is drawn before the body, so only what stands out past the figure is ever seen:
its edge down the back (the picture's left), a little past the far side, the line of it lying over
the shoulders, and its hem beside and between the legs. So that a cape reads, cloak() stands it
well off the back, flares it to its hem, and lays a yoke over the shoulders that shows above them.
What's seen of a cloak from the front is mostly its inside, so a lined cloak shows its lining
(Trim) between the turned edges of its outside (Base).

Tails and a pedlar's pack are cape parts too: they hang at the back and swing with it.
"""

import math

from .. import canvas
from ..canvas import PX, PY, Form, ball, box, edge, limb, lathe, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import body_of
from .capes import clasp, drape

np = canvas.np

#: How deep a ragged hem is cut, column by column, and where a cloak in strips is slit.
RAGS = (0, 1, 3, 1, 0, 0, 2, 4, 2, 0, 1, 0, 3, 3, 1, 0, 2, 0, 0, 4, 1)
STRIPS = (0, 0, 1, 11, 2, 0, 0, 3, 15, 15, 1, 0, 0, 5, 0, 9, 1, 0, 0, 13, 13, 2, 0, 1, 7, 0, 0)


def _knee(fig):
    return (fig.J["knee_near"][1] + fig.J["knee_far"][1]) / 2.0


def _ankle(fig):
    return (fig.J["ankle_near"][1] + fig.J["ankle_far"][1]) / 2.0


def _hips(fig):
    return fig.J["hips"][1]


def _calf(fig, t=0.5):
    return _knee(fig) + t * (_ankle(fig) - _knee(fig))


def _mid_back(fig, t=0.7):
    sy = body_of(fig).shoulder_y
    return sy + t * (_hips(fig) - sy)


def cloak(p, fig, outer, to, flare=5.5, back=4.5, far=2.5, lining=None, wrap=2, by=-0.04, folds=(-0.5, 0.0, 0.5), yoke=True, billow=1.0):
    """
    A cloak from the shoulders to the height `to`. `back` is how far it stands off the near shoulder
    (the back, on the left) and `far` off the far one; `flare` how much wider its hem is. With a
    `yoke` it lies over the shoulders and shows above them. With `lining`, its inside is that
    material between edges of `outer` `wrap` pixels wide. `folds` are where its folds fall, across it
    (-1 its back edge, 1 its front). Returns its form.
    """
    b = body_of(fig)
    J = fig.J
    L = p["cape"]
    sy = b.shoulder_y
    sn, sf = J["shoulder_near"], J["shoulder_far"]
    top = sy - (5.6 if yoke else 2.4)
    l0, r0 = sn[0] - back, sf[0] + far
    h = to - top
    rows = [(top, l0 + 3.0, r0 - 3.0), (top + 2.2, l0, r0), (top + 0.3 * h, l0 - flare * 0.35 * billow, r0 + flare * 0.15),
            (top + 0.68 * h, l0 - flare * 0.8, r0 + flare * 0.4), (to, l0 - flare, r0 + flare * 0.55)]
    f = lathe(rows, front=-0.1, roundness=0.8, slope=0.5)
    L.put(f, outer, by=by)
    if lining:
        inside = f.mask.copy()
        for k in range(1, wrap + 1):
            inside &= shift(f.mask, k, 0) & shift(f.mask, -k, 0)
        inside &= PY > top + 4.5
        L.put(Form(inside, f.light), lining, by=by - 0.1)
        L.set(inside & edge(inside, "left"), SHADOW)
    width = np.maximum(1.0, np.interp(PY, [top, to], [r0 - l0, r0 - l0 + flare * 1.55]))
    for u in folds:
        L.shade(f.mask & (np.abs(f.u - u) < 1.2 / width) & (f.t > 0.22), -0.17)
    return f


def hem(L, f, tone=DEEP):
    """The hem's dark under edge, on whatever is left of the cloak."""
    L.set(L.mask & edge(L.mask, "bottom") & (PY > f.box()[1] + 8), tone)


def ragged(L, f, cuts=RAGS, start=0):
    """A torn hem: each column cut short by so much, the same every time."""
    found = f.box()
    if not found:
        return
    x0, y0, x1, y1 = found
    for x in range(x0, x1):
        cut = cuts[(x - x0 + start) % len(cuts)]
        col = np.flatnonzero(f.mask[:, canvas.OX + x])
        if cut and col.size:
            bottom = int(col[-1])
            L.erase(box(x, bottom - canvas.OY - cut + 1, x + 1, bottom - canvas.OY + 1).mask)


def singed(p, L, f, depth=2):
    """A burnt hem: the last pixels of every column charred."""
    p.colour("scorch", "#4e4044")
    last = L.mask & edge(L.mask, "bottom") & (PY > f.box()[1] + 10)
    burnt = last
    for k in range(1, depth):
        burnt = burnt | (shift(last, 0, -k) & L.mask & (np.floor(PX).astype(int) % 3 != k % 3))
    L.put(burnt, "scorch", light=0.45)
    L.set(last, SHADOW)


def edged(L, f, material, sides="left right bottom", wide=1):
    """A trim along the cloak's edges."""
    e = edge(L.mask, sides) & L.mask & (PY > f.box()[1] + 3)
    band = e
    if wide > 1:
        bottom = edge(L.mask, "bottom") & L.mask
        for k in range(1, wide):
            band = band | (shift(bottom, 0, -k) & L.mask)
    L.put(band, material, light=0.62)
    L.set(band & edge(L.mask, "left"), SHADOW)
    return band


def hood_roll(p, fig, material, by=0.0):
    """A hood lying down the back: a fat fold behind the neck, standing clear of the shoulder."""
    b = body_of(fig)
    L = p["cape"]
    nk = fig.J["neck"]
    sn = fig.J["shoulder_near"]
    f = ball(((nk[0] + sn[0]) / 2.0 - 2.5, b.shoulder_y - 4.6), 6.2, 3.6)
    L.put(f, material, by=by)
    L.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    return f


@part("cape-short-lavender", slot="cape", pack="cape-realm")
def short_lavender(p, fig):
    """A short lavender cape over the shoulders, to the middle of the back (Base), with a small silver clasp."""
    p.dye("base", "#a88cd8")
    b = body_of(fig)
    hips = fig.J["hips"][1]
    to = b.shoulder_y + 0.7 * (hips - b.shoulder_y)
    drape(p, fig, "base", to, flare=2.2, back=7.5, far=4.0, folds=4, by=-0.12)
    clasp(p, fig, "silver")


@part("cape-ash", slot="cape", pack="cape-realm")
def cape_ash(p, fig):
    """Brenna's ash-grey cloak (Base): long, to the calf, its hood down, ragged and singed at the hem."""
    p.dye("base", "#a39f9a")
    L = p["cape"]
    f = cloak(p, fig, "base", _calf(fig, 0.55), flare=6.0, back=5.0)
    ragged(L, f)
    singed(p, L, f)
    hood_roll(p, fig, "base", by=0.04)


@part("cape-campaign", slot="cape", pack="cape-realm")
def cape_campaign(p, fig):
    """Aldric's old campaign cloak: faded brick red (Base), to the knee, patched (Trim) and singed at the hem."""
    p.dye("base", "#b0604c")
    p.dye("trim", "#8a6a58")
    L = p["cape"]
    to = _knee(fig) + 3.0
    f = cloak(p, fig, "base", to, flare=5.5, back=5.0)
    ragged(L, f, start=5)
    # Two square patches where the back shows: stitched on, a tone off the cloth.
    x0, y0, x1, y1 = f.box()
    for px, py in ((x0 + 3, int(to) - 13), (x0 + 6, int(_hips(fig)) - 12)):
        patch = box(px, py, px + 4, py + 4).mask & L.mask
        L.put(patch, "trim", light=0.58)
        L.set(patch & edge(patch, "bottom right"), SHADOW)
    singed(p, L, f)


@part("cape-corwin", slot="cape", pack="cape-realm")
def cape_corwin(p, fig):
    """Sir Corwin's white cloak (Base), to the calf, edged in gold (Trim)."""
    p.dye("base", "white")
    p.dye("trim", "gold", "metal")
    L = p["cape"]
    f = cloak(p, fig, "base", _calf(fig, 0.6), flare=6.0, back=5.0, by=0.0)
    edged(L, f, "trim", wide=2)


@part("cape-elara-hooded", slot="cape", pack="cape-realm")
def cape_elara_hooded(p, fig):
    """Elara's plain wool cloak (Base), to the calf: no ornament at all."""
    p.dye("base", "#706a6e")
    L = p["cape"]
    f = cloak(p, fig, "base", _calf(fig, 0.6), flare=5.5, back=5.0)
    hem(L, f)


@part("cape-gilded", slot="cape", pack="cape-realm")
def cape_gilded(p, fig):
    """A Gilded knight's short white cape (Base), to the middle of the back, edged with a thin gold line (Trim)."""
    p.dye("base", "white")
    p.dye("trim", "gold", "metal")
    L = p["cape"]
    f = cloak(p, fig, "base", _mid_back(fig, 0.8), flare=3.0, back=8.0, far=4.5, by=0.0, folds=(-0.45, 0.3))
    edged(L, f, "trim")


@part("cape-leon", slot="cape", pack="cape-realm")
def cape_leon(p, fig):
    """King Leon's cloak: long, heavy and plain, from the shoulders to the floor (Base)."""
    p.dye("base", "navy")
    L = p["cape"]
    f = cloak(p, fig, "base", -1.0, flare=8.0, back=5.5, far=3.0, folds=(-0.6, -0.2, 0.25, 0.6))
    hem(L, f)


@part("cape-old-woman", slot="cape", pack="cape-realm")
def cape_old_woman(p, fig):
    """An old woman's short dusty-rose cape (Base), its hood down, to the middle of the back."""
    p.dye("base", "#b4687c")
    L = p["cape"]
    f = cloak(p, fig, "base", _mid_back(fig, 0.8), flare=3.0, back=8.0, far=4.5, folds=(-0.45, 0.3))
    hem(L, f)
    hood_roll(p, fig, "base", by=0.05)


@part("cape-royal", slot="cape", pack="cape-realm")
def cape_royal(p, fig):
    """The palace's ochre-gold cloak (Base), from the shoulders to the knee, lined in white (Trim)."""
    p.dye("base", "#d49c30")
    p.dye("trim", "white")
    L = p["cape"]
    f = cloak(p, fig, "base", _knee(fig) + 2.0, flare=5.5, back=5.5, far=3.0, lining="trim", wrap=4, by=0.0)
    hem(L, f, SHADOW)


def _velvet(p, fig, outer, lining, to, tear=None, flare=7.5):
    p.dye("base", outer)
    p.dye("trim", lining)
    L = p["cape"]
    f = cloak(p, fig, "base", to, flare=flare, back=5.5, far=3.0, lining="trim", wrap=3, folds=(-0.45, 0.0, 0.45))
    if tear is not None:
        ragged(L, f, start=tear)
    hem(L, f)
    return f


@part("cape-severin", slot="cape", pack="cape-realm")
def cape_severin(p, fig):
    """Severin's long velvet cape: dusk-dark (Base), lined in wine red (Trim), from the shoulders to the ground."""
    _velvet(p, fig, "#4e4458", "#9a2a40", -1.0)


@part("cape-valencia", slot="cape", pack="cape-realm")
def cape_valencia(p, fig):
    """Valencia's long cape: warm charcoal (Base), lined with wine red (Trim), from the shoulders to the ground."""
    _velvet(p, fig, "#5e5456", "#8e2c44", -1.0, flare=6.5)


@part("cape-thrall-knight", slot="cape", pack="cape-realm")
def cape_thrall_knight(p, fig):
    """A thrall-knight's cape: dusk-dark (Base) lined in wine red (Trim), to the calf, ragged at the hem."""
    _velvet(p, fig, "#544a58", "#8a2638", _calf(fig, 0.6), tear=3, flare=6.0)


@part("cape-varkhul", slot="cape", pack="cape-realm")
def cape_varkhul(p, fig):
    """Varkhul's tattered ash-grey cloak (Base): hanging in strips to the calf, scorched at the edges."""
    p.dye("base", "#948e8a")
    L = p["cape"]
    f = cloak(p, fig, "base", _calf(fig, 0.75), flare=8.0, back=6.0, far=3.5, folds=(-0.3, 0.35))
    ragged(L, f, cuts=STRIPS)
    singed(p, L, f, depth=3)


@part("cape-severin-wings", slot="cape", pack="cape-realm")
def cape_severin_wings(p, fig):
    """Severin's cape spread like the wings of a huge bat: wine red inside (Trim), dusk-dark along its arms and ribs (Base), its edge stretched into points."""
    p.dye("base", "#4e4458")
    p.dye("trim", "#9a2a40")
    b = body_of(fig)
    J = fig.J
    L = p["cape"]
    sy = b.shoulder_y
    s = (_hips(fig) - sy) / 21.6
    # What still hangs down the back, between the wings.
    cloak(p, fig, "base", _calf(fig, 0.5), flare=3.0, back=3.0, far=2.0, lining="trim", wrap=2, yoke=True)
    for side, root, k in ((-1, J["shoulder_near"], 1.0), (1, J["shoulder_far"], 0.86)):
        def at(dx, dy):
            return (root[0] + side * dx * k * s, sy + dy * s)
        tips = [at(27, -13), at(29, 6), at(23, 22), at(13, 34)]
        dips = [at(21, 0), at(20, 15), at(12, 25)]
        outline = [at(-3, -6), at(12, -14), tips[0], dips[0], tips[1], dips[1], tips[2], dips[2], tips[3], at(2, 30)]
        web = poly(outline, light=0.5 if side < 0 else 0.56)
        L.put(web, "trim")
        # The membrane sags between the ribs: lighter down the middle of each span.
        for a, c in zip(tips[:-1], tips[1:]):
            mid = ((a[0] + c[0]) / 2.0 * 0.6 + root[0] * 0.4, (a[1] + c[1]) / 2.0 * 0.6 + (sy + 6 * s) * 0.4)
            L.shade(ball(mid, 4.5 * s, 5.5 * s).mask & web.mask, 0.12)
        # The arm of the wing along its top, and a rib to every point.
        L.put(limb(at(-1, -5), at(12, -13), [(0, 1.8), (1, 1.5)]), "base", by=0.05)
        L.put(limb(at(12, -13), tips[0], [(0, 1.5), (1, 0.8)]), "base", by=0.05)
        for tip in tips[1:]:
            L.put(limb(at(12, -12), tip, [(0, 1.1), (1, 0.6)]), "base", by=-0.04)
        L.set(web.mask & edge(L.mask, "bottom") & L.of("trim"), DEEP)


@part("cape-tail-bear", slot="cape", pack="cape-realm")
def tail_bear(p, fig):
    """A Wildkin bear's tail: short, round and furry, at the seat."""
    p.colour("bear", "#544440", "hair")
    b = body_of(fig)
    L = p["cape"]
    hp = fig.J["hips"]
    # Low, at the seat: below the hanging hand and behind the thigh, or the arm would hide it.
    left = fig.J["hip_near"][0] - b.r["hip"]
    cx, cy = left - 6.5, hp[1] + 9.5
    L.put(ball((cx, cy), 5.6, 5.0), "bear")
    L.put(ball((cx + 5.0, cy - 1.0), 3.6, 3.2), "bear", by=-0.05)
    # Fur: tufts off the outline, and the light on top.
    L.dots([(int(cx - 6), int(cy + 1)), (int(cx - 3), int(cy + 5)), (int(cx - 5), int(cy - 4))], "bear", BASE, keep=False)
    L.stroke([(int(cx - 2), int(cy - 3)), (int(cx), int(cy - 3))], "bear", LIGHT, over=True)
    L.set(L.mask & edge(L.mask, "bottom"), DEEP)


@part("cape-tamsin", slot="cape", pack="cape-realm")
def cape_tamsin(p, fig):
    """Tamsin's short teal ranger's cloak (Base), to the middle of the back, and below it a fan of barred brown-and-cream hawk's tail feathers."""
    p.dye("base", "#1e8a8c")
    p.colour("feather", "#e8dab4")
    p.colour("bar", "#7a5434")
    b = body_of(fig)
    L = p["cape"]
    hp = fig.J["hips"]
    left, _ = b.torso_edges(hp[1])
    root = (left + 3.0, hp[1] + 1.0)
    length = 1.2 * (_knee(fig) - hp[1])
    # The fan: four feathers from the small of the back, down and back, the outermost first.
    for i, deg in enumerate((218, 234, 250, 266)):
        a = math.radians(deg)
        n = length * (0.86 if i in (0, 3) else 1.0)
        tip = (root[0] + math.cos(a) * n, root[1] - math.sin(a) * n)
        f = limb(root, tip, [(0, 1.0), (0.55, 2.7), (1, 1.8)], flat=0.5)
        L.put(f, "feather", by=0.06 - 0.05 * i)
        for t in (0.4, 0.6, 0.8, 0.97):
            L.put(f.mask & (np.abs(f.t - t) < 0.04), "bar", light=0.55)
        L.set(f.mask & edge(f.mask, "right") & (f.t > 0.3), SHADOW)
    f = cloak(p, fig, "base", _mid_back(fig, 0.8), flare=3.0, back=8.0, far=4.5, folds=(-0.45, 0.3))
    L.set(f.mask & edge(f.mask, "bottom"), DEEP)


@part("cape-pedlar-pack", slot="cape", pack="cape-realm")
def pedlar_pack(p, fig):
    """A pedlar's pack frame on the back, loaded high: a rolled cloth bundle on top (Base), a second under it (Trim), a coil of rope, a copper pot and a lantern hung off the frame."""
    p.dye("base", "#b84a3c")
    p.dye("trim", "#4f7f9a")
    b = body_of(fig)
    L = p["cape"]
    sy = b.shoulder_y
    hp = fig.J["hips"]
    sn = fig.J["shoulder_near"]
    x1 = sn[0] + 1.0                    # the frame's front edge, behind the shoulder
    x0 = x1 - 11.0                      # and its back
    top, foot = sy - 15.0, hp[1] + 3.0
    xi0, xi1, ti, fi = int(math.floor(x0)), int(math.floor(x1)), int(math.floor(top)), int(math.floor(foot))
    # The frame: two uprights and three rungs.
    L.put(box(xi0, ti, xi0 + 2, fi, light=0.5), "wood")
    L.put(box(xi1 - 1, ti + 4, xi1 + 1, fi, light=0.62), "wood")
    for y in (ti + 9, int((ti + fi) / 2) + 3, fi - 2):
        L.put(box(xi0, y, xi1 + 1, y + 2, light=0.56), "wood")
        L.set(box(xi0, y + 1, xi1 + 1, y + 2).mask, SHADOW)
    # The load: a sack filling the frame, and two rolled bundles across the top.
    L.put(lathe([(sy - 4.0, x0 + 1.0, x1 - 0.5), (sy + 4.0, x0 - 1.0, x1), (foot - 3.0, x0, x1)], front=-0.2, roundness=0.85), "oatmeal", by=-0.04)
    L.put(limb((x0 - 2.0, sy - 6.5), (x1 + 0.5, sy - 6.5), 3.2), "trim")
    L.put(limb((x0 - 0.5, sy - 12.0), (x1 - 0.5, sy - 12.0), 3.0), "base")
    for x in (xi0 + 2, xi1 - 3):
        L.set(box(x, ti, x + 1, int(sy) - 3).mask & L.of("base", "trim"), SHADOW)
    # The rope, coiled on the sack; the pot and the lantern swinging off the back.
    cx, cy = x0 + 5.5, sy + 4.5
    ring = ball((cx, cy), 3.6).mask & ~ball((cx, cy), 1.6).mask
    L.put(ring, "rope", light=0.62)
    L.set(ring & edge(ring, "bottom"), SHADOW)
    L.put(ball((x0 - 2.5, hp[1] - 4.0), 3.4, 3.0), "copper")
    L.put(box(int(x0 - 5), int(hp[1] - 8), int(x0 + 1), int(hp[1] - 7), light=0.7), "copper")
    lx, ly = int(x0 - 4), int(sy - 1)
    L.put(box(lx, ly, lx + 4, ly + 6, light=0.6), "brass")
    L.put(box(lx + 1, ly + 1, lx + 3, ly + 5, light=0.7), "flame")
    L.dot(lx + 1, ly + 3, "flame", SHINE)
    L.put(box(lx + 1, ly - 2, lx + 3, ly, light=0.5), "brass")
