"""
Clothes and armour, drawn round a build's body: the tailor's pieces every armour is cut from.

Each helper lays a garment's piece on the right bone's layer by growing the body's own form a
little (body.Body), so a sleeve is a sleeve on every build, man or woman, slight or stout, with no
drawing per build. Its light is the form's, so cloth is shaded like the limb under it; the helpers
then add what a pixel artist adds by hand: a darker hem, the shade a belt or a skirt casts, a lit
edge on plate.

    w = Wear(p, fig)
    w.shirt("linen"); w.trousers("brown"); w.boots("leather", top=0.4); w.belt("leather", "brass")

`side` is "near", "far" or "both". Lengths along a limb are 0 at its upper joint to 1 at its lower.
"""

from . import canvas
from .body import Body, SIDE_FOOT, _mix
from .canvas import PX, PY, ball, box, edge, grow, lathe, limb, poly, shift
from .palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE

np = canvas.np


def body_of(fig):
    if getattr(fig, "_body", None) is None:
        fig._body = Body(fig)
    return fig._body


def sides(side):
    return ("far", "near") if side == "both" else (side,)


class Wear:
    """A part being dressed on a build."""

    def __init__(self, p, fig):
        self.p = p
        self.fig = fig
        self.b = body_of(fig)
        self.J = fig.J

    # --- arms -------------------------------------------------------------------------------

    def sleeve(self, material, side="both", to=1.0, grow=0.7, puff=0.0, flare=0.0, cuff=None, upper=True):
        """A sleeve from the shoulder to `to` along the whole arm (0.5 the elbow, 1 the wrist). `cuff` is a material for its last pixels."""
        for s in sides(side):
            up, low = self.p["arm_%s_up" % s], self.p["arm_%s_low" % s]
            if upper:
                f = self.b.arm_up(s, grow, cap=puff)
                if to < 0.5:
                    f = f.along(-1, to * 2)
                up.put(f, material)
                if to < 0.5:
                    self._hem(up, f, cuff or material)
            if to > 0.5:
                f = self.b.arm_low(s, grow, flare=flare).along(-1, (to - 0.5) * 2)
                low.put(f, material)
                if to < 1.0 or cuff:
                    self._hem(low, f, cuff or material)

    def _hem(self, layer, form, material, tone=None):
        """The last row of a sleeve or a leg: its end, drawn darker (or in a cuff's material)."""
        end = form.mask & (form.t >= form.t[form.mask].max() - 0.16) if form.mask.any() else form.mask
        if layer.part.material(material) != layer.mat[end].max(initial=0):
            layer.trim(end, material)
        else:
            layer.shade(end, -0.16)

    def bracer(self, material, side="both", t0=0.12, t1=0.92, grow=0.9, edge_tone=None):
        """A bracer or vambrace on the forearm."""
        for s in sides(side):
            low = self.p["arm_%s_low" % s]
            f = self.b.arm_low(s, grow).along(t0, t1)
            low.put(f, material)
            ends = f.mask & ((f.t <= t0 + 0.14) | (f.t >= t1 - 0.14))
            low.shade(ends, -0.18) if edge_tone is None else low.set(ends, edge_tone)

    def glove(self, material, side="both", cuff=0.0, grow=0.45):
        """A glove: the fist, and `cuff` of the forearm above it."""
        for s in sides(side):
            self.p["hand_%s" % s].put(self.b.fist(s, grow), material)
            cy = self.b.fist_centre(s)[1]
            self.p["hand_%s" % s].shade(self.b.fist(s, grow).where(PY > cy + 0.6), -0.18)
            if cuff:
                f = self.b.arm_low(s, grow + 0.2).along(1.0 - cuff, 1.5)
                self.p["arm_%s_low" % s].put(f, material)

    def pauldron(self, material, side="near", size=1.6, drop=0.45, rim=None, layers=1):
        """A shoulder plate: a cap swelling the shoulder, a lit rim along its lower edge (or `rim` material), stacked in `layers` lames."""
        for s in sides(side):
            up = self.p["arm_%s_up" % s]
            f = self.b.arm_up(s, 0.6, cap=size).along(-1, drop)
            up.put(f, material, by=0.06)
            for i in range(layers):
                t = drop * (i + 1) / layers
                band = f.mask & (f.t > t - 0.09) & (f.t <= t + 0.02)
                if rim:
                    up.trim(band, rim)
                else:
                    up.set(band & ~edge(f.mask, "left"), DEEP if i < layers - 1 else SHADOW)

    # --- legs -------------------------------------------------------------------------------

    def legs(self, material, grow=0.6, to=1.0, flare=0.0, seat=True, side="both"):
        """Trousers or hose: the seat on the trunk, then each leg down to `to` (0.5 the knee, 1 the ankle)."""
        if seat:
            torso = self.p["torso"]
            f = self.b.torso(grow).where(PY > self.J["hips"][1] - 1.0)
            torso.put(f, material)
        for s in sides(side):
            up, low = self.p["leg_%s_up" % s], self.p["leg_%s_low" % s]
            f = self.b.thigh(s, grow, flare=flare if to <= 0.5 else 0.0)
            if to < 0.5:
                f = f.along(-1, to * 2)
            up.put(f, material)
            if to > 0.5:
                g = self.b.shin(s, grow, flare=flare).along(-1, (to - 0.5) * 2)
                low.put(g, material)
                if to < 1.0:
                    low.shade(g.mask & (g.t >= (to - 0.5) * 2 - 0.12), -0.16)

    def boots(self, material, top=0.45, grow=0.8, cuff=None, sole="leather-dark", toe=0.6, cap=None, side="both"):
        """Boots: the foot, and the shin from `top` along it (0 the knee, 1 the ankle) down. `cuff` turns the top over in a material; `cap` is a toe cap's."""
        for s in sides(side):
            low, foot = self.p["leg_%s_low" % s], self.p["foot_%s" % s]
            g = self.b.shin(s, grow, flare=0.2).along(top, 1.6)
            low.put(g, material)
            rim = g.mask & (g.t <= top + 0.1)
            if cuff:
                wide = self.b.shin(s, grow + 0.7).along(top - 0.02, top + 0.2)
                low.put(wide, cuff)
                low.shade(wide.mask & (wide.t >= top + 0.1), -0.2)
            else:
                low.set(rim, SHADOW)
            self._foot(foot, self.b.foot(s, grow * 0.6, toe), material, sole, cap, front=(s == "near"))
        self._foot(self.p[SIDE_FOOT], self.b.foot_side(self.J["ankle_near"], 1.0, grow * 0.6, toe), material, sole, cap, front=False)

    def _foot(self, layer, form, material, sole, cap, front):
        layer.put(form, material)
        if cap:
            x0, y0, x1, y1 = form.box()
            layer.trim(form.where(PY > y1 - 3.2) if front else form.where(PX > x1 - 3.4), cap)
        if sole:
            x0, y0, x1, y1 = form.box()
            layer.trim(form.where(PY > y1 - 1.1), sole, tone=DEEP)

    def shoes(self, material, sole="leather-dark", grow=0.5, toe=0.3, side="both"):
        """Low shoes: only the feet."""
        for s in sides(side):
            self._foot(self.p["foot_%s" % s], self.b.foot(s, grow, toe), material, sole, None, front=(s == "near"))
        self._foot(self.p[SIDE_FOOT], self.b.foot_side(self.J["ankle_near"], 1.0, grow, toe), material, sole, None, front=False)

    def greave(self, material, side="both", t0=0.05, t1=0.85, grow=1.0, knee=None):
        """A greave on the shin, and with `knee` a knee cop in that material."""
        for s in sides(side):
            low = self.p["leg_%s_low" % s]
            f = self.b.shin(s, grow).along(t0, t1)
            low.put(f, material, by=0.04)
            low.shade(f.mask & (f.t >= t1 - 0.1), -0.2)
            if knee:
                k = self.J["knee_" + s]
                cop = ball((k[0] + 0.4, k[1] + 0.3), self.b.r["knee"] + grow + 0.5)
                low.put(cop, knee, by=0.08)
                low.set(cop.mask & edge(cop.mask, "bottom"), SHADOW)

    def cuisse(self, material, side="both", t0=0.1, t1=0.85, grow=0.9):
        """A plate or a pad on the thigh."""
        for s in sides(side):
            up = self.p["leg_%s_up" % s]
            f = self.b.thigh(s, grow).along(t0, t1)
            up.put(f, material)
            up.shade(f.mask & (f.t >= t1 - 0.1), -0.2)

    # --- the trunk --------------------------------------------------------------------------

    def top(self, material, grow=0.6, to=None, neck="round", layer=None):
        """
        What covers the trunk from the shoulders down to `to` (a height; the hips if not given).
        `neck`: "round" leaves the neck bare; "high" is a collar up it; "v" opens a V down the chest;
        "wide" a wide scoop.
        """
        torso = layer or self.p["torso"]
        to = self.J["hips"][1] + 0.5 if to is None else to
        f = self.b.torso(grow).where(PY <= to)
        sy = self.b.shoulder_y
        nk = self.J["neck"]
        front = self.b.chest_line()
        if neck == "v":
            cx = front(sy + 2.0)
            depth = 6.5
            f = f.without((PY < sy + depth - 2.2) & (np.abs(PX - cx) * 1.25 + (PY - (sy - 3.5)) < depth))
        elif neck == "wide":
            f = f.without((PY < sy + 1.2) & (np.abs(PX - nk[0]) < 4.2))
        elif neck == "round":
            f = f.without((PY < sy - 1.4) & (np.abs(PX - nk[0]) < 3.2))
        torso.put(f, material)
        if neck == "high":
            collar = self.b.neck(grow + 0.3).where(PY > self.fig.neck[1] + 0.2)
            torso.put(collar, material, by=-0.06)
        return f

    def opening(self, material, width=1.6, top=None, to=None, layer=None, by=0.0):
        """A strip down the trunk's front ridge in another material: a shirt showing in an open coat, a placket."""
        torso = layer or self.p["torso"]
        sy = self.b.shoulder_y
        top = sy - 2.5 if top is None else top
        to = self.J["hips"][1] if to is None else to
        front = self.b.chest_line()
        ys = PY
        cx = np.interp(ys[:, 0], np.arange(top - 2, to + 3, 1.0), [front(y) for y in np.arange(top - 2, to + 3, 1.0)])[:, None]
        m = (np.abs(PX - cx) <= width) & (PY >= top) & (PY <= to)
        torso.trim(m, material, by=by)
        return m & torso.mask

    def front_line(self, top=None, to=None, layer=None, tone=SHADOW, dx=0.0):
        """A line down the trunk's front ridge in the tone given, on whatever's there: a coat's closing, a seam."""
        torso = layer or self.p["torso"]
        sy = self.b.shoulder_y
        top = sy - 1.0 if top is None else top
        to = self.J["hips"][1] if to is None else to
        front = self.b.chest_line()
        m = np.zeros_like(torso.mask)
        for y in range(int(np.floor(top)), int(np.ceil(to))):
            x = int(np.floor(front(y + 0.5) + dx))
            m[canvas.OY + y, canvas.OX + x] = True
        torso.set(m, tone)
        return m

    def buttons(self, material, top=None, to=None, every=3, dx=1.0, tone=LIGHT, layer=None):
        """Buttons down the front, one every so many pixels."""
        torso = layer or self.p["torso"]
        sy = self.b.shoulder_y
        top = sy + 1.0 if top is None else top
        to = self.J["hips"][1] - 1.0 if to is None else to
        front = self.b.chest_line()
        y = top
        while y <= to:
            x, yy = int(np.floor(front(y) + dx)), int(np.floor(y))
            if torso.mat[canvas.OY + yy, canvas.OX + x]:
                torso.dot(x, yy, material, tone)
            y += every

    def belt(self, material, buckle=None, y=None, height=2, layer=None, grow=0.9, dx=0.0):
        """A belt round the waist at a height (the hips' if not given), with the shade it casts and a buckle on the front ridge."""
        torso = layer or self.p["torso"]
        y = self.J["hips"][1] - 1.5 if y is None else y
        y0 = int(round(y))
        f = self.b.torso(grow).where((PY > y0) & (PY < y0 + height))
        torso.put(f, material)
        under = self.b.torso(grow).where((PY > y0 + height) & (PY < y0 + height + 1)).mask
        for L in (torso, self.p["skirt"]) if "skirt" in self.p.layers else (torso,):
            L.shade(under, -0.2)
        if buckle:
            cx = int(np.floor(self.b.chest_line()(y0 + 1) + dx))
            for yy in range(y0, y0 + height):
                torso.dot(cx, yy, buckle, LIGHT if yy == y0 else BASE)
                torso.dot(cx - 1, yy, buckle, BASE if yy == y0 else SHADOW)
        return f

    def skirt(self, material, to, flare=1.5, top=None, split=None, layer="skirt", back=0.0, grow=0.9, hem=None, front=0.3, under=None):
        """
        What hangs from the waist on the skirt's own piece, which swings: a tunic's skirt, a coat's
        tails, a gown. `to` is the height its hem reaches; `flare` how much wider than the hips the
        hem is each side; `back` extra at the back (a coat's tail). `split` is a height from which
        it's open down the front ridge. `hem` is a material for its last row. Under a skirt that
        falls past the knees the legs are drawn as its underskirt (in `under`, or its own material in
        shade) wherever nothing else has dressed them, so a stride or a crouch never bares a leg;
        under=False leaves them.
        """
        L = self.p[layer]
        hp = self.J["hips"]
        top = hp[1] - 1.5 if top is None else top
        l0, r0 = self.b.torso_edges(top, grow)
        l1, r1 = self.b.torso_edges(hp[1] + 1.5, grow)
        mid = (to + hp[1] + 1.5) / 2.0
        rows = [(top, l0, r0), (hp[1] + 1.5, l1, r1), (mid, l1 - flare * 0.6 - back * 0.6, r1 + flare * 0.6), (to, l1 - flare - back, r1 + flare)]
        f = lathe(rows, front=front, roundness=0.9, slope=0.8)
        if split is not None:
            cx = self.b.chest_line()(hp[1])
            lean = (PY - split) * 0.22
            f = f.without((PY > split) & (np.abs(PX - cx - 0.5) < 0.6 + lean))
        L.put(f, material)
        last = f.mask & edge(f.mask, "bottom")
        if hem:
            L.trim(last | shift(last, 0, -1) & f.mask, hem)
        else:
            L.set(last, SHADOW)
        if under is not False and to > max(self.J["knee_near"][1], self.J["knee_far"][1]) + 3.0:
            for s in ("far", "near"):
                for key, form in (("leg_%s_up" % s, self.b.thigh(s, 0.5)), ("leg_%s_low" % s, self.b.shin(s, 0.5).along(-1.0, 0.88))):
                    legs = self.p[key]
                    legs.put(form.where(~legs.mask), under or material, by=-0.22)
        return f

    def folds(self, form, layer, every=4, depth=-0.17, start=0.25, lean=0.0):
        """Soft folds down something that hangs: every so many pixels across, a column in shade from `start` of the way down."""
        L = self.p[layer] if isinstance(layer, str) else layer
        found = form.box()
        if not found:
            return
        x0, y0, x1, y1 = found
        for x in range(x0 + every - 1, x1 - 1, every):
            m = form.mask & (np.abs(PX - 0.5 - x - (PY - y0) * lean) < 0.6) & (form.t > start)
            L.shade(m, depth)

    def collar(self, material, height=2.0, grow=0.5, by=0.0):
        """A stand collar round the base of the neck."""
        torso = self.p["torso"]
        sy = self.b.shoulder_y
        f = self.b.neck(grow).where((PY > sy - 3.4 - height) & (PY <= sy - 2.0))
        torso.put(f, material, by=by)
        return f

    def strap(self, material, a, b, width=1, layer="torso", tone=None):
        """A strap across a piece from a to b, only where the piece already is, lit as what's under it."""
        L = self.p[layer]
        L.trim(canvas.line([a, b], width), material, tone=tone)

    def chest(self, material, grow=1.0, top=None, to=None, by=0.05):
        """A breastplate or a jerkin's body: the trunk from just under the collarbone to `to` (the waist if not given), a little proud of it."""
        torso = self.p["torso"]
        sy = self.b.shoulder_y
        top = sy - 0.5 if top is None else top
        to = self.b.waist_y + 1.5 if to is None else to
        f = self.b.torso(grow).where((PY >= top) & (PY <= to))
        torso.put(f, material, by=by)
        torso.set(f.mask & edge(f.mask, "bottom"), SHADOW)
        return f
