"""The capes of the court, the realm and the enemies. Each hangs behind everything, from the shoulders."""

from ..registry import part
from ..wear import body_of
from .capes import clasp, drape


@part("cape-short-lavender", slot="cape", pack="cape-realm")
def short_lavender(p, fig):
    """A short lavender cape over the shoulders, to the middle of the back (Base), with a small silver clasp."""
    p.dye("base", "#a88cd8")
    b = body_of(fig)
    hips = fig.J["hips"][1]
    to = b.shoulder_y + 0.7 * (hips - b.shoulder_y)
    drape(p, fig, "base", to, flare=2.2, back=7.5, far=4.0, folds=4, by=-0.12)
    clasp(p, fig, "silver")
