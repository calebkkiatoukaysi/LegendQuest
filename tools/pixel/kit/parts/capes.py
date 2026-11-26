"""
The capes, cloaks and tails: what hangs behind a figure, on the cape's own piece, which is drawn
before everything else and swings about the middle of its top edge.

A cape hangs from the shoulders, so only what shows past the body matters: its edge down the back
(the picture's left), a sliver past the far side, and its hem between and beside the legs. Each is
a turned shape from the shoulders down to its hem (drape()), folds as columns of shade, a darker
hem, and whatever marks it out: a hood lying on the back, a trim band, a clasp.
"""

import math

from .. import canvas
from ..canvas import PX, PY, ball, box, edge, limb, lathe, poly, shift
from ..palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE
from ..registry import part
from ..wear import body_of

np = canvas.np


def drape(p, fig, material, to, flare=3.0, back=2.5, far=1.5, by=-0.06, hem=None, folds=4, ragged=False):
    """
    A cape from the shoulders down to the height `to`: `back` is how far it stands off the near
    shoulder (the back, on the left), `far` off the far one, and `flare` how much wider its hem is
    than its shoulders. Darker than what's in front of it by `by`. Returns its form.
    """
    b = body_of(fig)
    J = fig.J
    L = p["cape"]
    sy = b.shoulder_y
    sn, sf = J["shoulder_near"], J["shoulder_far"]
    top = sy - 2.2
    l0, r0 = sn[0] - back, sf[0] + far
    mid = (top + to) / 2.0
    rows = [(top, l0 + 1.5, r0 - 1.5), (top + 2.5, l0, r0), (mid, l0 - flare * 0.55, r0 + flare * 0.3), (to, l0 - flare, r0 + flare * 0.55)]
    f = lathe(rows, front=-0.1, roundness=0.8, slope=0.5)
    L.put(f, material, by=by)
    found = f.box()
    if found and folds:
        x0, y0, x1, y1 = found
        for x in range(x0 + 2, x1 - 1, folds):
            L.shade(f.mask & (np.abs(PX - 0.5 - x + (PY - y0) * 0.04) < 0.6) & (f.t > 0.18), -0.16)
    last = f.mask & edge(f.mask, "bottom")
    if ragged and found:
        x0, y0, x1, y1 = found
        xs = np.floor(PX).astype(int)
        L.erase(last & (xs % 5 == 1))
        last = L.mask & edge(L.mask, "bottom")
    if hem:
        L.trim(last | (shift(last, 0, -1) & L.mask), hem)
    else:
        L.set(last, DEEP)
    return f


def hood_down(p, fig, material, by=-0.02):
    """A hood lying on the back of the shoulders: a soft roll behind the neck."""
    b = body_of(fig)
    J = fig.J
    L = p["cape"]
    sy = b.shoulder_y
    nk = J["neck"]
    f = ball((nk[0] - 3.6, sy - 2.0), 4.6, 3.0)
    L.put(f, material, by=by)
    L.set(f.mask & edge(f.mask, "bottom"), SHADOW)
    return f


def clasp(p, fig, material="brass"):
    """A clasp at the throat, on the cape's piece: it shows only if nothing worn covers it."""
    b = body_of(fig)
    nk = fig.J["neck"]
    x, y = int(math.floor(nk[0] + 2)), int(math.floor(b.shoulder_y - 2))
    p["cape"].dot(x, y, material, LIGHT)
    p["cape"].dot(x - 1, y, material, BASE)


def _knee(fig):
    return (fig.J["knee_near"][1] + fig.J["knee_far"][1]) / 2.0


def _hips(fig):
    return fig.J["hips"][1]


def _ankle(fig):
    return (fig.J["ankle_near"][1] + fig.J["ankle_far"][1]) / 2.0


@part("cape-sb", slot="cape", pack="cape")
def cape_sb(p, fig):
    """The Soul-Bound's long charcoal cape, to the calves, a little worn at the hem (Base)."""
    p.dye("base", "charcoal")
    to = _knee(fig) + 0.45 * (_ankle(fig) - _knee(fig))
    drape(p, fig, "base", to, flare=4.5, back=3.5, far=2.0, ragged=True)


@part("cape-sera", slot="cape", pack="cape")
def cape_sera(p, fig):
    """Sera's short dark-moss shoulder cape, its hood down, to the middle of the back (Base)."""
    p.dye("base", "#3f5a30")
    b = body_of(fig)
    to = b.shoulder_y + 0.62 * (_hips(fig) - b.shoulder_y)
    drape(p, fig, "base", to, flare=2.0, back=7.5, far=4.0, folds=4, by=-0.16)
    hood_down(p, fig, "base")
    clasp(p, fig, "wood-pale")


def _watch_cape(p, fig, captain):
    p.dye("base", "navy")
    p.dye("trim", "gold" if captain else "brass")
    b = body_of(fig)
    to = b.shoulder_y + (0.9 if captain else 0.66) * (_hips(fig) - b.shoulder_y)
    drape(p, fig, "base", to, flare=2.0, back=7.5, far=4.0, folds=4, by=-0.16, hem="trim" if captain else None)
    clasp(p, fig, "trim")


@part("cape-watch", slot="cape", pack="cape")
def cape_watch(p, fig):
    """The Watch's short navy cape, to the middle of the back (Base), with a brass clasp (Trim)."""
    _watch_cape(p, fig, False)


@part("cape-watch-captain", slot="cape", pack="cape")
def cape_watch_captain(p, fig):
    """The Watch captain's cape: navy, to the hips, edged in gold."""
    _watch_cape(p, fig, True)


@part("cape-travelling", slot="cape", pack="cape")
def cape_travelling(p, fig):
    """The shop's travelling cloak: long, hooded, olive-brown wool (Base)."""
    p.dye("base", "#5a5434")
    to = _knee(fig) + 0.3 * (_ankle(fig) - _knee(fig))
    drape(p, fig, "base", to, flare=4.2, back=3.5, far=2.0)
    hood_down(p, fig, "base")
    clasp(p, fig, "brass")


@part("cape-protection", slot="cape", pack="cape")
def cape_protection(p, fig):
    """The cloak of protection: a fine long cloak (Base) with a broad trim band above its hem (Trim) and a jewelled clasp."""
    p.dye("base", "#2f5a78")
    p.dye("trim", "gold")
    L = p["cape"]
    to = _knee(fig) + 0.5 * (_ankle(fig) - _knee(fig))
    f = drape(p, fig, "base", to, flare=4.5, back=3.5, far=2.0)
    band = f.mask & (PY > to - 5.0) & (PY <= to - 2.0) & L.mask
    L.trim(band, "trim")
    L.set(band & edge(band, "bottom"), SHADOW)
    hood_down(p, fig, "base")
    clasp(p, fig, "trim")
    nk = fig.J["neck"]
    L.dot(int(math.floor(nk[0] + 2)), int(math.floor(body_of(fig).shoulder_y - 1)), "gem-blue", LIGHT)


@part("cape-blanket", slot="cape", pack="cape")
def cape_blanket(p, fig):
    """A coarse blanket round the shoulders, to the hips, striped at its ends (Base)."""
    p.dye("base", "#8c7f6a")
    p.colour("stripe", "#5c5248")
    L = p["cape"]
    to = _hips(fig) + 5.0
    f = drape(p, fig, "base", to, flare=2.6, back=3.0, far=2.2, folds=5)
    stripe = f.mask & L.mask & (PY > to - 4.0) & (PY <= to - 2.0)
    L.trim(stripe, "stripe")


@part("cape-tail-ember", slot="cape", pack="cape")
def tail_ember(p, fig):
    """An Emberkin's tail: thin and crimson, from the small of the back, curving down and back to the knee, its tip a live ember."""
    b = body_of(fig)
    J = fig.J
    L = p["cape"]
    hp = J["hips"]
    left, _ = b.torso_edges(hp[1] - 1.0)
    knee = _knee(fig)
    x0, y0 = left + 2.0, hp[1] - 1.5
    drop = knee - y0
    pts = [(x0, y0), (x0 - 4.0, y0 + drop * 0.18), (x0 - 7.0, y0 + drop * 0.5), (x0 - 7.5, y0 + drop * 0.8), (x0 - 10.0, y0 + drop * 1.0), (x0 - 12.5, y0 + drop * 0.92)]
    radii = [1.7, 1.5, 1.3, 1.1, 0.9]
    for i, (a, c) in enumerate(zip(pts[:-1], pts[1:])):
        L.put(limb(a, c, [(0, radii[i]), (1, radii[i] - 0.15)]), "crimson")
    # The tip: red through orange to yellow.
    tip = pts[-1]
    L.put(ball((tip[0] + 1.2, tip[1] + 0.3), 1.6), "ember-glow", by=-0.2)
    L.put(ball((tip[0] - 0.4, tip[1] - 0.4), 1.5), "ember-glow", by=0.12)
    L.dot(int(math.floor(tip[0] - 1.2)), int(math.floor(tip[1] - 1.2)), "flame", SHINE)
    L.dot(int(math.floor(tip[0] - 0.4)), int(math.floor(tip[1] - 0.6)), "flame", LIGHT)
