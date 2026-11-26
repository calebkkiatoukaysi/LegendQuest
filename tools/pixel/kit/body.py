"""
The base bodies, the man's and the woman's, for any build: each limb a form the clothes are then
drawn round (Body's forms take a `grow`, how many pixels thicker than the skin), so everything worn
fits every build by construction.

The figure stands three-quarters on, facing right: the near arm and leg (the figure's right) are on
the left of the picture and the far ones on the right, a little slighter and in shade. The far foot
is side on, toes forward; the near foot is toes to the viewer, with a side-on one of its own for
the runs (the game's foot_near.side).
"""

import math

from . import canvas
from .canvas import ball, lathe, limb, poly
from .palette import DEEP, LIGHT, LINE, SHADOW
from .rig import SIDE_FOOT

#: How much slighter the far limbs are than the near.
FAR = 0.93


def _mix(a, b, t):
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)


class Body:
    """A build's body as forms: what the skin is drawn with, and what clothes are drawn round."""

    def __init__(self, fig):
        self.fig = fig
        J = fig.J
        self.J = J
        male = fig.male
        self.male = male
        # Limbs thicken with the build's width, a little less than the frame widens.
        lw = 0.32 + 0.68 * fig.W
        self.lw = lw
        self.W = fig.W
        if male:
            self.r = dict(shoulder=3.25 * lw, arm=2.75 * lw, elbow=2.5 * lw, fore=2.55 * lw, wrist=1.85 * lw, fist=2.55 * lw,
                          hip=4.55 * lw, thigh=4.2 * lw, knee=3.25 * lw, calf=3.45 * lw, ankle=2.2 * lw)
        else:
            self.r = dict(shoulder=2.6 * lw, arm=2.2 * lw, elbow=2.0 * lw, fore=2.05 * lw, wrist=1.55 * lw, fist=2.15 * lw,
                          hip=4.7 * lw, thigh=4.2 * lw, knee=3.0 * lw, calf=3.05 * lw, ankle=1.9 * lw)
        self.shoulder_y = (J["shoulder_near"][1] + J["shoulder_far"][1]) / 2.0
        self.waist_y = J["hips"][1] - 0.30 * (J["hips"][1] - self.shoulder_y)
        self.crotch_y = max(J["hip_near"][1], J["hip_far"][1]) + 4.6

    # --- arms -------------------------------------------------------------------------------

    def _far(self, side):
        return FAR if side == "far" else 1.0

    def arm_up(self, side, grow=0.0, cap=0.0):
        """The upper arm, shoulder to elbow. `cap` swells the shoulder (a pauldron, a puffed sleeve)."""
        r, k = self.r, self._far(side)
        a, b = self.J["shoulder_" + side], self.J["elbow_" + side]
        return limb(a, b, [(0.0, r["shoulder"] * k + grow + cap), (0.3, r["arm"] * k + grow + cap * 0.4), (1.0, r["elbow"] * k + grow)])

    def arm_low(self, side, grow=0.0, flare=0.0):
        """The forearm, elbow to wrist. `flare` widens it toward the wrist (a loose cuff)."""
        r, k = self.r, self._far(side)
        a, b = self.J["elbow_" + side], self.J["wrist_" + side]
        return limb(a, b, [(0.0, r["elbow"] * k + grow), (0.28, r["fore"] * k + grow), (1.0, r["wrist"] * k + grow + flare)])

    def fist_centre(self, side):
        wrist = self.J["wrist_" + side]
        hand = self.fig.S["hand." + side]
        return _mix(wrist, hand, 0.8)

    def fist(self, side, grow=0.0):
        """The closed hand."""
        r = self.r["fist"] * self._far(side) + grow
        c = self.fist_centre(side)
        wrist = self.J["wrist_" + side]
        form = limb(_mix(wrist, c, 0.35), c, [(0.0, r * 0.82), (1.0, r)])
        return form

    # --- legs -------------------------------------------------------------------------------

    def thigh(self, side, grow=0.0, flare=0.0):
        r, k = self.r, self._far(side)
        a, b = self.J["hip_" + side], self.J["knee_" + side]
        return limb(a, b, [(0.0, r["hip"] * k + grow), (0.35, r["thigh"] * k + grow), (1.0, r["knee"] * k + grow + flare)])

    def shin(self, side, grow=0.0, flare=0.0):
        r, k = self.r, self._far(side)
        a, b = self.J["knee_" + side], self.J["ankle_" + side]
        return limb(a, b, [(0.0, r["knee"] * k + grow), (0.3, r["calf"] * k + grow), (0.8, (r["ankle"] + 0.25) * k + grow + flare * 0.7), (1.0, r["ankle"] * k + grow + flare)])

    def foot(self, side, grow=0.0, toe=0.0):
        """The foot: the far one side on, toes to the right; the near one toes to the viewer. `toe` lengthens it (a boot's toe)."""
        return self.foot_side(self.J["ankle_far"], FAR, grow, toe) if side == "far" else self.foot_front(grow, toe)

    def foot_side(self, ankle, k=1.0, grow=0.0, toe=0.0):
        """A foot side on from an ankle: the heel behind, the toes forward, flat on the ground."""
        r = self.r["ankle"] * k
        ax, ay = ankle
        length = (6.2 + 1.6 * (self.lw - 1.0)) * k * (0.92 if not self.male else 1.0) * (0.55 + 0.45 * self.fig.H) + toe
        heel = ax - r * 1.05 - grow
        top = ay - 0.4
        ground = 0.0
        # The ankle down to the heel, then the arch out to the toes.
        rows = [
            (top, ax - r - grow, ax + r + grow),
            (top + (ground - top) * 0.45, heel, ax + r + 0.9 + grow),
            (ground - 2.6 - grow * 0.5, heel - 0.3, ax + length * 0.62 + grow),
            (ground - 1.2, heel - 0.3, ax + length + grow),
            (ground + 0.01, heel, ax + length - 0.4 + grow),
        ]
        return lathe(rows, front=0.15, roundness=0.75, slope=0.9, smooth=False)

    def foot_front(self, grow=0.0, toe=0.0):
        """The near foot, toes to the viewer: a wedge widening to the toes."""
        r = self.r["ankle"]
        ax, ay = self.J["ankle_near"]
        ground = 0.0
        half = (2.75 + 0.6 * (self.lw - 1.0)) * (0.9 if not self.male else 1.0) + grow
        cx = ax - 0.6
        rows = [
            (ay - 0.4, ax - r - grow, ax + r + grow),
            (ay + (ground - ay) * 0.5, cx - half * 0.86, cx + half * 0.86),
            (ground - 1.6, cx - half - toe * 0.3, cx + half + toe * 0.3),
            (ground + 0.01 + toe * 0.3, cx - half * 0.92 - toe * 0.3, cx + half * 0.92 + toe * 0.3),
        ]
        return lathe(rows, front=0.1, roundness=0.8, slope=1.1, smooth=False)

    # --- the trunk --------------------------------------------------------------------------

    def torso_rows(self, grow=0.0):
        J, W, lw = self.J, self.W, self.lw
        sn, sf, nk, hp, hn, hf = J["shoulder_near"], J["shoulder_far"], J["neck"], J["hips"], J["hip_near"], J["hip_far"]
        sy = self.shoulder_y
        g = grow
        if self.male:
            waist_l, waist_r = hp[0] - 6.3 * W, hp[0] + 5.5 * W
            chest_l, chest_r = sn[0] - 0.2, sf[0] + 1.1
            hip_l, hip_r = hn[0] - 4.3 * lw, hf[0] + 4.1 * lw
        else:
            waist_l, waist_r = hp[0] - 5.0 * W, hp[0] + 4.3 * W
            chest_l, chest_r = sn[0] + 0.2, sf[0] + 1.5
            hip_l, hip_r = hn[0] - 4.9 * lw, hf[0] + 4.5 * lw
        mid = (hn[0] + hf[0]) / 2.0
        return [
            (sy - 3.3 - g, nk[0] - 3.2 - g, nk[0] + 2.9 + g),
            (sy - 1.9 - g * 0.6, sn[0] + 1.6 - g, sf[0] - 1.4 + g),
            (sy + 0.4, sn[0] - 0.9 - g, sf[0] + 0.7 + g),
            (sy + 5.0, chest_l - g, chest_r + g),
            (self.waist_y, waist_l - g, waist_r + g),
            (hp[1] + 1.0, hip_l - g, hip_r + g),
            (hn[1] + 2.6, hip_l - 0.2 - g, hip_r + 0.2 + g),
            (self.crotch_y + g, mid - 2.6 - g, mid + 2.6 + g),
        ]

    def torso(self, grow=0.0):
        """The trunk, from the base of the neck to the crotch."""
        return lathe(self.torso_rows(grow), front=0.32, roundness=0.92, slope=0.6)

    def neck(self, grow=0.0):
        """The neck, from between the shoulders up into the head."""
        nk = self.J["neck"]
        r = (2.55 if self.male else 2.0) * (0.5 + 0.5 * self.lw) + grow
        top = (self.fig.neck[0] - 0.6, self.fig.neck[1] - 1.0)
        return limb((nk[0] - 0.3, self.shoulder_y - 1.5), top, [(0.0, r + 0.5), (1.0, r)])

    def chest_line(self, rows=None):
        """The x of the trunk's front ridge (the breastbone, turned three-quarters) at a height."""
        rows = rows or self.torso_rows()

        def at(y):
            ys = [r[0] for r in rows]
            ls = [r[1] for r in rows]
            rs = [r[2] for r in rows]
            left, right = canvas.np.interp(y, ys, ls), canvas.np.interp(y, ys, rs)
            return (left + right) / 2.0 + 0.32 * (right - left) / 2.0
        return at

    def torso_edges(self, y, grow=0.0):
        rows = self.torso_rows(grow)
        ys = [r[0] for r in rows]
        return float(canvas.np.interp(y, ys, [r[1] for r in rows])), float(canvas.np.interp(y, ys, [r[2] for r in rows]))


def draw_body(part, fig):
    """The bare body: skin, in its underwear."""
    body = Body(fig)
    J = fig.J
    np = canvas.np

    for side in ("far", "near"):
        part["arm_%s_up" % side].put(body.arm_up(side), "skin")
        part["arm_%s_low" % side].put(body.arm_low(side), "skin")
        hand = part["hand_%s" % side]
        fist = body.fist(side)
        hand.put(fist, "skin")
        # The knuckles: a darker row across the fist's lower third, the thumb a lit pixel over it.
        cx, cy = body.fist_centre(side)
        hand.shade(fist.where(canvas.PY > cy + 0.6), -0.2)

        part["leg_%s_up" % side].put(body.thigh(side), "skin")
        part["leg_%s_low" % side].put(body.shin(side), "skin")
        part["foot_%s" % side].put(body.foot(side), "skin")
    part[SIDE_FOOT].put(body.foot_side(J["ankle_near"], 1.0), "skin")

    torso = part["torso"]
    torso.put(body.neck(), "skin", by=-0.1)
    trunk = body.torso()
    torso.put(trunk, "skin")
    # The head's shadow on the neck, and the hollow of the throat.
    torso.shade(body.neck().where(canvas.PY < fig.neck[1] + 2.5), -0.22)

    sy = body.shoulder_y
    front = body.chest_line()
    if fig.male:
        # The chest's lower edge and the line down the belly, as shade rather than ink.
        chest_y = sy + 6.4
        left, right = body.torso_edges(chest_y)
        torso.shade(trunk.where((canvas.PY > chest_y) & (canvas.PY < chest_y + 1.4) & (canvas.PX > left + 1.6) & (canvas.PX < right - 1.2)), -0.2)
        shorts = trunk.where(canvas.PY > J["hips"][1] - 1.2)
        torso.trim(shorts, "undies")
        torso.set(shorts.mask & canvas.edge(shorts.mask, "top"), LIGHT)
    else:
        bust_y = sy + 5.2
        left, right = body.torso_edges(bust_y)
        band = trunk.where((canvas.PY > bust_y - 2.6) & (canvas.PY < bust_y + 1.6))
        torso.shade(trunk.where((canvas.PY > bust_y + 1.6) & (canvas.PY < bust_y + 3.0)), -0.2)
        torso.trim(band, "undies")
        briefs = trunk.where(canvas.PY > J["hips"][1] + 0.4)
        torso.trim(briefs, "undies")
    return body
