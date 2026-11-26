"""
The pixel kit's drawing board: shapes drawn straight onto the art-pixel grid the way a pixel artist
lays them down, never shrunk from something bigger.

The idea that keeps the shading clean: nothing here picks a colour pixel by pixel. A shape (a limb,
a torso, a blade) lays down a *material* and a *light level* for each pixel it covers, from its own
form and one fixed light (above and a little in front, so a figure can be mirrored). Details drawn
over it (a belt, a trim, a seam) take the light that's already there, so a strap across a chest is
lit like the chest. Only at the end is each pixel's light cut into its material's few tones
(palette.STYLES' cuts), and the result tidied: single stray pixels of a tone joined to their
neighbours, spurs trimmed off the silhouette, pinholes filled. That gives flat, clean clusters with
no pillow shading (the light has a direction), no banding (tones follow the form, and thin slivers
are merged) and no noise.

A pixel can instead be given its tone outright (an eye, a rivet, a drawn line), and marked `keep`
so neither the tidying here nor the game's poser smooths it away.

Coordinates are a figure's own: x to the right, y down, the origin on the ground between the feet,
so everything above the ground has a negative y. A pixel (x, y) covers x..x+1, y..y+1 and is
sampled at its middle.
"""

import math

import numpy as np

from . import palette

#: The board: wide and tall enough for the tallest figure holding the longest pike overhead.
WIDTH, HEIGHT = 288, 288
OX, OY = 144, 228

#: The light: from above and a little in front (toward the viewer and the way the figure faces).
_L = np.array([0.46, -0.58, 0.67])
LIGHT_DIR = _L / np.linalg.norm(_L)

#: How a surface's facing becomes a light level: one facing the viewer squarely lands in its base tone.
LIGHT_GAIN, LIGHT_FLOOR = 0.80, 0.15

_YY, _XX = np.mgrid[0:HEIGHT, 0:WIDTH]
PX = (_XX - OX + 0.5).astype(np.float32)
PY = (_YY - OY + 0.5).astype(np.float32)


def lambert(nx, ny, nz):
    """The light level of a surface facing (nx, ny, nz), nz toward the viewer."""
    return np.clip(LIGHT_GAIN * (nx * LIGHT_DIR[0] + ny * LIGHT_DIR[1] + nz * LIGHT_DIR[2]) + LIGHT_FLOOR, 0.0, 1.0)


def _window(x0, y0, x1, y1):
    """The board's slices covering a box in figure coordinates, a pixel to spare."""
    c0, c1 = max(0, int(math.floor(x0)) + OX - 1), min(WIDTH, int(math.ceil(x1)) + OX + 2)
    r0, r1 = max(0, int(math.floor(y0)) + OY - 1), min(HEIGHT, int(math.ceil(y1)) + OY + 2)
    return slice(r0, max(r0, r1)), slice(c0, max(c0, c1))


class Form:
    """A shape on the board: which pixels it covers, how lit each is, and (for some shapes) how far along and across it each is."""

    def __init__(self, mask=None, light=None, t=None, u=None):
        self.mask = np.zeros((HEIGHT, WIDTH), bool) if mask is None else mask
        self.light = np.zeros((HEIGHT, WIDTH), np.float32) if light is None else light
        self.t = t
        self.u = u

    def copy(self):
        return Form(self.mask.copy(), self.light.copy(), None if self.t is None else self.t.copy(), None if self.u is None else self.u.copy())

    def where(self, mask):
        """This form only where a mask is."""
        return Form(self.mask & mask, self.light, self.t, self.u)

    def without(self, mask):
        return Form(self.mask & ~mask, self.light, self.t, self.u)

    def along(self, t0, t1):
        """This form between two places along it (0 its start, 1 its end)."""
        return Form(self.mask & (self.t >= t0) & (self.t <= t1), self.light, self.t, self.u)

    def across(self, u0, u1):
        """This form between two places across it (-1 its back edge, 1 its front edge)."""
        return Form(self.mask & (self.u >= u0) & (self.u <= u1), self.light, self.t, self.u)

    def lit(self, by):
        """This form brighter (or darker) all over."""
        return Form(self.mask, np.clip(self.light + by, 0, 1), self.t, self.u)

    def __or__(self, other):
        """Two forms as one: where both are, the second's light."""
        light = np.where(other.mask, other.light, self.light)
        return Form(self.mask | other.mask, light.astype(np.float32))

    def any(self):
        return bool(self.mask.any())

    def box(self):
        """The box round it in figure coordinates (x0, y0, x1, y1), x1 and y1 past the last pixel; None if empty."""
        return mask_box(self.mask)


def mask_box(mask):
    rows = np.flatnonzero(mask.any(axis=1))
    if rows.size == 0:
        return None
    cols = np.flatnonzero(mask.any(axis=0))
    return int(cols[0]) - OX, int(rows[0]) - OY, int(cols[-1]) + 1 - OX, int(rows[-1]) + 1 - OY


def _radius(t, radii):
    """A limb's radius at places along it: one number, a (start, end) pair, or a list of (t, radius) points joined by straight runs."""
    if np.isscalar(radii):
        return np.full_like(t, float(radii))
    if len(radii) == 2 and np.isscalar(radii[0]):
        return radii[0] + (radii[1] - radii[0]) * t
    ts = np.array([p[0] for p in radii], np.float32)
    rs = np.array([p[1] for p in radii], np.float32)
    return np.interp(t, ts, rs).astype(np.float32)


def limb(a, b, radii, flat=0.0, round_start=True, round_end=True):
    """
    A limb from a to b: a rounded, tapering tube, lit as one. `radii` is its half-width along it (see
    _radius). `flat` (0 to 1) flattens its curve, for something like a sleeve of stiff cloth or a
    board. Its ends are rounded unless told otherwise, so two limbs that share a joint close it at
    any bend.
    """
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    length2 = max(dx * dx + dy * dy, 1e-6)
    rmax = float(np.max(_radius(np.linspace(0, 1, 9, dtype=np.float32), radii))) + 1.0
    win = _window(min(ax, bx) - rmax, min(ay, by) - rmax, max(ax, bx) + rmax, max(ay, by) + rmax)
    px, py = PX[win], PY[win]
    raw = ((px - ax) * dx + (py - ay) * dy) / length2
    t = np.clip(raw, 0.0, 1.0)
    cx, cy = ax + t * dx, ay + t * dy
    ox, oy = px - cx, py - cy
    r = np.maximum(_radius(t, radii), 0.05)
    dist = np.hypot(ox, oy)
    inside = dist <= r
    if not round_start:
        inside &= raw >= 0.0
    if not round_end:
        inside &= raw <= 1.0
    nx, ny = ox / r, oy / r
    if flat:
        nx, ny = nx * (1.0 - flat), ny * (1.0 - flat)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.0, 1.0))
    length = math.sqrt(length2)
    side = (dx * oy - dy * ox) / length  # positive on the right of a->b, looking along it

    form = Form()
    form.mask[win] = inside
    form.light[win] = lambert(nx, ny, nz)
    form.t = np.zeros((HEIGHT, WIDTH), np.float32)
    form.u = np.zeros((HEIGHT, WIDTH), np.float32)
    form.t[win] = np.clip(raw, -0.5, 1.5)
    form.u[win] = np.clip(side / r, -1.0, 1.0)
    return form


def ball(centre, rx, ry=None, squash=1.0):
    """A ball (or an egg, rx by ry), lit as one. `squash` under 1 flattens how round its face is."""
    cx, cy = centre
    ry = rx if ry is None else ry
    win = _window(cx - rx, cy - ry, cx + rx, cy + ry)
    nx, ny = (PX[win] - cx) / rx, (PY[win] - cy) / ry
    inside = nx * nx + ny * ny <= 1.0
    nxs, nys = nx * squash, ny * squash
    nz = np.sqrt(np.clip(1.0 - nxs * nxs - nys * nys, 0.0, 1.0))
    form = Form()
    form.mask[win] = inside
    form.light[win] = lambert(nxs, nys, nz)
    form.u = np.zeros((HEIGHT, WIDTH), np.float32)
    form.t = np.zeros((HEIGHT, WIDTH), np.float32)
    form.u[win] = np.clip(nx, -1, 1)
    form.t[win] = np.clip((ny + 1) / 2, 0, 1)
    return form


def lathe(rows, front=0.0, roundness=1.0, slope=0.55, smooth=True):
    """
    A turned shape, like a torso, a skirt or a head: for each height its left and right edge, given
    as a few rows (y, left, right) top to bottom and joined between. It's lit as round across
    (`roundness` under 1 flattens it), with the part that faces the viewer most at `front` across
    (-1 its left edge, 1 its right: a body turned three-quarters to the right has its front right
    of its middle), and tilted up or down where it widens or narrows by `slope`.
    """
    rows = sorted(rows)
    ys = np.array([r[0] for r in rows], np.float32)
    ls = np.array([r[1] for r in rows], np.float32)
    rs = np.array([r[2] for r in rows], np.float32)
    win = _window(float(ls.min()), float(ys[0]), float(rs.max()), float(ys[-1]))
    px, py = PX[win], PY[win]
    if smooth and len(rows) > 2:
        left, right = _smooth(ys, ls, py), _smooth(ys, rs, py)
    else:
        left, right = np.interp(py, ys, ls), np.interp(py, ys, rs)
    inside = (px >= left) & (px <= right) & (py >= ys[0]) & (py <= ys[-1])
    half = np.maximum((right - left) / 2.0, 0.25)
    mid = (left + right) / 2.0
    u = np.clip((px - mid) / half, -1.0, 1.0)
    # The front ridge moved off the middle: u is stretched so `front` is where the surface faces us.
    v = np.where(u < front, (u - front) / (1.0 + front + 1e-6), (u - front) / (1.0 - front + 1e-6))
    nx = v * roundness
    # Widening downward faces up (lit); narrowing downward faces down (shaded).
    dy = 0.75
    grow = (np.interp(py + dy, ys, rs - ls) - np.interp(py - dy, ys, rs - ls)) / (2 * dy) / 2.0
    ny = np.clip(-grow * slope, -0.7, 0.7)
    nz = np.sqrt(np.clip(1.0 - nx * nx - ny * ny, 0.02, 1.0))
    form = Form()
    form.mask[win] = inside
    form.light[win] = lambert(nx, ny, nz)
    form.u = np.zeros((HEIGHT, WIDTH), np.float32)
    form.t = np.zeros((HEIGHT, WIDTH), np.float32)
    form.u[win] = u
    form.t[win] = np.clip((py - ys[0]) / max(float(ys[-1] - ys[0]), 1e-3), 0, 1)
    return form


def _smooth(ys, vs, at):
    """A curve through points, smooth (Catmull-Rom by height), read at many heights."""
    out = np.interp(at, ys, vs).astype(np.float32)
    n = len(ys)
    for i in range(n - 1):
        y0, y1 = ys[i], ys[i + 1]
        sel = (at >= y0) & (at <= y1)
        if not sel.any():
            continue
        p0 = vs[i - 1] if i > 0 else vs[i] - (vs[i + 1] - vs[i])
        p3 = vs[i + 2] if i + 2 < n else vs[i + 1] + (vs[i + 1] - vs[i])
        s = (at[sel] - y0) / max(float(y1 - y0), 1e-6)
        p1, p2 = vs[i], vs[i + 1]
        out[sel] = 0.5 * ((2 * p1) + (-p0 + p2) * s + (2 * p0 - 5 * p1 + 4 * p2 - p3) * s * s + (-p0 + 3 * p1 - 3 * p2 + p3) * s ** 3)
    return out


def poly(points, light=0.6):
    """A flat shape with straight sides, evenly lit."""
    pts = np.array(points, np.float32)
    win = _window(float(pts[:, 0].min()), float(pts[:, 1].min()), float(pts[:, 0].max()), float(pts[:, 1].max()))
    px, py = PX[win], PY[win]
    inside = np.zeros(px.shape, bool)
    n = len(pts)
    for i in range(n):
        x0, y0 = pts[i]
        x1, y1 = pts[(i + 1) % n]
        if y0 == y1:
            continue
        cross = ((y0 <= py) & (py < y1)) | ((y1 <= py) & (py < y0))
        xs = x0 + (py - y0) * (x1 - x0) / (y1 - y0)
        inside ^= cross & (px < xs)
    form = Form()
    form.mask[win] = inside
    form.light[win] = light
    return form


def box(x0, y0, x1, y1, light=0.6):
    """A flat box of whole pixels: x0..x1 and y0..y1, the last ones left out."""
    form = Form()
    form.mask[OY + int(y0):OY + int(y1), OX + int(x0):OX + int(x1)] = True
    form.light[form.mask] = light
    return form


def slab(a, b, half_a, half_b=None, light=0.6, bevel=0.0):
    """
    A flat blade or board from a to b, so wide at each end. With `bevel`, it's lit as two faces
    meeting along its middle (a blade's ridge): the face that turns up brighter, the other darker.
    """
    half_b = half_a if half_b is None else half_b
    ax, ay = a
    bx, by = b
    dx, dy = bx - ax, by - ay
    length = max(math.hypot(dx, dy), 1e-6)
    nx, ny = -dy / length, dx / length
    form = poly([(ax + nx * half_a, ay + ny * half_a), (bx + nx * half_b, by + ny * half_b),
                 (bx - nx * half_b, by - ny * half_b), (ax - nx * half_a, ay - ny * half_a)], light)
    side = ((PX - ax) * nx + (PY - ay) * ny)
    along = ((PX - ax) * dx + (PY - ay) * dy) / (length * length)
    half = half_a + (half_b - half_a) * np.clip(along, 0, 1)
    form.u = np.clip(side / np.maximum(half, 0.25), -1, 1).astype(np.float32)
    form.t = np.clip(along, 0, 1).astype(np.float32)
    if bevel:
        # Which face looks up: the one whose outward side points up the screen.
        up = -1.0 if ny > 0 else 1.0
        form.light = np.where(form.u * up > 0, light + bevel, light - bevel).astype(np.float32) * form.mask
    return form


def line_pixels(points):
    """The pixels of a line through points, one pixel wide and pixel-perfect: no doubled corners, so it never looks jagged."""
    out = []
    for (x0, y0), (x1, y1) in zip(points[:-1], points[1:]):
        x0, y0, x1, y1 = int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            if not out or out[-1] != (x0, y0):
                out.append((x0, y0))
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy
    # Drop the corner pixel of every L, which is what makes a hand-drawn line look clean.
    clean = []
    i = 0
    while i < len(out):
        if 0 < i < len(out) - 1:
            (px, py), (cx, cy), (nx, ny) = out[i - 1] if not clean else clean[-1], out[i], out[i + 1]
            if (px == cx or py == cy) and (nx == cx or ny == cy) and px != nx and py != ny:
                i += 1
                continue
        clean.append(out[i])
        i += 1
    return clean


def line(points, width=1, light=0.6):
    """A line through points as a form: pixel-perfect at one pixel wide, or thickened."""
    form = Form()
    for x, y in line_pixels(points):
        if width <= 1:
            if 0 <= OY + y < HEIGHT and 0 <= OX + x < WIDTH:
                form.mask[OY + y, OX + x] = True
        else:
            lo, hi = -(width // 2), width - width // 2
            form.mask[OY + y + lo:OY + y + hi, OX + x + lo:OX + x + hi] = True
    form.light[form.mask] = light
    return form


def shift(mask, dx, dy):
    """A mask moved by whole pixels, nothing wrapping round."""
    out = np.zeros_like(mask)
    h, w = mask.shape
    xs0, xs1 = max(0, -dx), min(w, w - dx)
    ys0, ys1 = max(0, -dy), min(h, h - dy)
    if xs0 < xs1 and ys0 < ys1:
        out[ys0 + dy:ys1 + dy, xs0 + dx:xs1 + dx] = mask[ys0:ys1, xs0:xs1]
    return out


def grow(mask, by=1, diagonal=False):
    """A mask a pixel bigger all round (or more); with `diagonal`, corner to corner too."""
    out = mask
    for _ in range(by):
        m = out
        out = m | shift(m, 1, 0) | shift(m, -1, 0) | shift(m, 0, 1) | shift(m, 0, -1)
        if diagonal:
            out = out | shift(m, 1, 1) | shift(m, -1, 1) | shift(m, 1, -1) | shift(m, -1, -1)
    return out


def shrink(mask, by=1):
    return ~grow(~mask, by)


def edge(mask, sides="all"):
    """
    The pixels of a mask along its edge. `sides` picks which: "all", or any of "top", "bottom",
    "left" (the back), "right" (the front) together, e.g. "bottom left" for the edge in shadow.
    """
    if sides == "all":
        sides = "top bottom left right"
    out = np.zeros_like(mask)
    if "top" in sides:
        out |= mask & ~shift(mask, 0, 1)
    if "bottom" in sides:
        out |= mask & ~shift(mask, 0, -1)
    if "left" in sides:
        out |= mask & ~shift(mask, 1, 0)
    if "right" in sides:
        out |= mask & ~shift(mask, -1, 0)
    return out


class Layer:
    """One piece being drawn: a material, a light level, maybe a set tone, and a keep mark for every pixel."""

    def __init__(self, part, key, bias=0.0):
        self.part = part
        self.key = key
        #: Added to every light level as the tones are cut: a far limb is drawn a little darker.
        self.bias = bias
        self.mat = np.zeros((HEIGHT, WIDTH), np.uint8)
        self.light = np.zeros((HEIGHT, WIDTH), np.float32)
        self.tone = np.full((HEIGHT, WIDTH), -1, np.int8)
        self.keep = np.zeros((HEIGHT, WIDTH), bool)

    @property
    def mask(self):
        return self.mat > 0

    def of(self, *materials):
        """Where the piece is one of some materials."""
        out = np.zeros((HEIGHT, WIDTH), bool)
        for name in materials:
            out |= self.mat == self.part.material(name)
        return out

    def put(self, form, material, by=0.0, tone=None, keep=False, light=None, over=None):
        """
        Lays a shape down in a material. Its light is the shape's own, plus `by`; or `light` (a
        number) to set it; or, with over=True, the light already there (a detail on a surface).
        With `tone`, every pixel is that tone outright.
        """
        mask = form.mask if isinstance(form, Form) else form
        if over is True:
            mask = mask & self.mask
        if not mask.any():
            return self
        if over is None and isinstance(form, Form) and light is None:
            self.light[mask] = np.clip(form.light[mask] + by, 0, 1)
        elif light is not None:
            self.light[mask] = light
        else:
            self.light[mask] = np.clip(self.light[mask] + by, 0, 1)
        self.mat[mask] = self.part.material(material)
        self.tone[mask] = -1 if tone is None else tone
        self.keep[mask] = keep
        return self

    def trim(self, form, material, by=0.0, tone=None, keep=False):
        """A detail laid over what's there, lit as what's under it: a belt, a band, a seam."""
        return self.put(form, material, by=by, tone=tone, keep=keep, over=True)

    def shade(self, mask, by):
        """Darkens (or, with a positive number, lights) part of what's drawn: a cast shadow, a fold."""
        mask = (mask.mask if isinstance(mask, Form) else mask) & self.mask
        self.light[mask] = np.clip(self.light[mask] + by, 0, 1)
        return self

    def set(self, mask, tone, keep=False):
        """Gives part of what's drawn a tone outright, whatever its light: a drawn line, a glint."""
        mask = (mask.mask if isinstance(mask, Form) else mask) & self.mask
        self.tone[mask] = tone
        if keep:
            self.keep[mask] = True
        return self

    def dot(self, x, y, material, tone, keep=True):
        """One pixel, placed by hand."""
        r, c = OY + int(y), OX + int(x)
        if 0 <= r < HEIGHT and 0 <= c < WIDTH:
            self.mat[r, c] = self.part.material(material)
            self.tone[r, c] = tone
            self.keep[r, c] = keep
        return self

    def dots(self, pixels, material, tone, keep=True):
        for x, y in pixels:
            self.dot(x, y, material, tone, keep)
        return self

    def stroke(self, points, material, tone, keep=False, over=False):
        """A pixel-perfect line in a tone. With over=True only where the piece already is."""
        for x, y in line_pixels(points):
            r, c = OY + y, OX + x
            if 0 <= r < HEIGHT and 0 <= c < WIDTH and (not over or self.mat[r, c]):
                self.mat[r, c] = self.part.material(material)
                self.tone[r, c] = tone
                self.keep[r, c] = keep
        return self

    def erase(self, mask):
        mask = mask.mask if isinstance(mask, Form) else mask
        self.mat[mask] = 0
        self.tone[mask] = -1
        self.keep[mask] = False
        return self

    def finish(self):
        """The piece tidied and cut out: (left, top, width, height, bytes, keep) or None if there's nothing on it."""
        found = mask_box(self.mat > 0)
        if found is None:
            return None
        # Worked on a cut of the board a pixel bigger than the piece, which is all the tidying looks at.
        x0, y0, x1, y1 = found
        rows, cols = slice(max(0, OY + y0 - 1), OY + y1 + 1), slice(max(0, OX + x0 - 1), OX + x1 + 1)
        mat, light, set_tone, keep = self.mat[rows, cols].copy(), self.light[rows, cols], self.tone[rows, cols].copy(), self.keep[rows, cols].copy()
        _tidy_shape(mat, light, set_tone, keep)
        tone = set_tone.copy()
        lit = np.clip(light + self.bias, 0, 1)
        for index, spec in self.part.specs():
            sel = (mat == index) & (tone < 0)
            if not sel.any():
                continue
            cuts = palette.STYLES[spec["style"]]["cuts"]
            tone[sel] = (np.digitize(lit[sel], cuts) + palette.DEEP).astype(np.int8)  # deep..shine
        tone = _tidy_tones(mat, tone, keep | (set_tone >= 0))
        solid = mat > 0
        ys, xs = np.flatnonzero(solid.any(axis=1)), np.flatnonzero(solid.any(axis=0))
        if ys.size == 0:
            return None
        r, c = slice(ys[0], ys[-1] + 1), slice(xs[0], xs[-1] + 1)
        mat, tone, keep = mat[r, c], tone[r, c], keep[r, c]
        cells = np.where(mat > 0, (mat.astype(np.int32) - 1) * palette.TONES + tone.astype(np.int32) + 1, 0).astype(np.uint8)
        return cols.start + int(xs[0]) - OX, rows.start + int(ys[0]) - OY, cells.shape[1], cells.shape[0], cells, keep.copy()


def _tidy_shape(mat, light, tone, keep):
    """Trims a lone pixel sticking out of a piece and fills a pinhole in it, unless it was placed by hand."""
    for _ in range(2):
        m = mat > 0
        n = shift(m, 1, 0).astype(np.int8) + shift(m, -1, 0) + shift(m, 0, 1) + shift(m, 0, -1)
        spur = m & (n == 0) & ~keep
        mat[spur] = 0
        m = mat > 0
        n = shift(m, 1, 0).astype(np.int8) + shift(m, -1, 0) + shift(m, 0, 1) + shift(m, 0, -1)
        hole = ~m & (n == 4)
        if hole.any():
            mat[hole] = shift(mat, 1, 0)[hole]
            light[hole] = shift(light, 1, 0)[hole]
            tone[hole] = -1
        if not spur.any() and not hole.any():
            break


def _tidy_tones(mat, tone, fixed):
    """
    Joins stray pixels of a tone to their neighbours: a pixel none of whose four neighbours shares its
    tone and material (a single-pixel speck of shading) takes the tone most of its neighbours of the
    same material have. Twice, so a pair of specks side by side goes too. Pixels given a tone by hand
    are left.
    """
    tone = tone.copy()
    solid = mat > 0
    for _ in range(2):
        same = np.zeros(tone.shape, np.int8)
        counts = np.zeros((palette.TONES,) + tone.shape, np.int8)
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nm, nt = shift(mat, dx, dy), shift(tone, dx, dy)
            alike = (nm == mat) & solid
            same += alike & (nt == tone)
            for k in range(palette.TONES):
                counts[k] += alike & (nt == k)
        speck = solid & (same == 0) & ~fixed & (counts.sum(axis=0) > 0)
        if not speck.any():
            break
        best = counts.argmax(axis=0).astype(np.int8)
        tone[speck] = best[speck]
    return tone
