"""
What a hand holds: the smith's pieces every weapon and held thing is made from.

A held part is drawn about its grip, (0, 0), lying exactly as the painted one does (held.json,
measured by measure_held.py), because the clips swing it by turning the hand. spec() gives where
its two ends are for the hand size being drawn; the helpers here draw blades, hilts, shafts, heads,
bows and shields along whatever line that is, straight onto the pixel grid at that angle, so a
blade's edges are clean runs and never a turned picture.
"""

import json
import math
import os

from . import canvas
from .canvas import PX, PY, ball, edge, limb, line, poly, slab
from .palette import BASE, DEEP, LIGHT, LINE, SHADOW, SHINE

np = canvas.np

_specs = None


class Spec:
    """How a held thing lies in the hand: its far end, its near end, and unit vectors along it and across it."""

    def __init__(self, tip, butt, scale=1.0):
        self.tip = (tip[0] * scale, tip[1] * scale)
        self.butt = (butt[0] * scale, butt[1] * scale)
        length = math.hypot(*self.tip) or 1.0
        self.length = length
        self.d = (self.tip[0] / length, self.tip[1] / length)
        self.n = (-self.d[1], self.d[0])
        self.scale = scale

    def at(self, along, across=0.0):
        """A point so far along from the grip (toward the tip) and so far across."""
        return (self.d[0] * along + self.n[0] * across, self.d[1] * along + self.n[1] * across)

    def flipped(self):
        """The same line the other way about: for a polearm, whose head is at its upper end."""
        return Spec(self.butt, self.tip)


def spec(pid, on, like=None):
    """A painted held part's lie, at a hand size. `like` names another part to lie as, for one that was never painted."""
    global _specs
    if _specs is None:
        with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "held.json"), encoding="utf-8") as f:
            _specs = json.load(f)
    entry = _specs.get(pid) or _specs[like]
    return Spec(entry["tip"], entry["butt"], on.held)


def blade(L, s, start, length, width, material="steel", point=4.0, curve=0.0, fuller=True, back=None):
    """
    A blade from `start` along the line for `length`: two faces meeting at a ridge, the upper one
    lit, tapering to a point over its last `point` pixels. `curve` bows it (a scimitar, a cutlass):
    how far its middle sits off the line. `back` thickens the back edge only (a single-edged blade).
    """
    steps = max(2, int(length / 3)) if curve else 1
    half = width / 2.0
    for i in range(steps):
        t0, t1 = i / steps, (i + 1) / steps
        a0, a1 = start + length * t0, start + length * t1
        c0, c1 = curve * math.sin(math.pi * t0 * 0.9), curve * math.sin(math.pi * t1 * 0.9)
        last = i == steps - 1
        body_end = a1 - (point if last else 0)
        if body_end > a0:
            L.put(slab(s.at(a0, c0), s.at(body_end, c1 if not last else curve * math.sin(math.pi * 0.9 * (body_end - start) / length)), half, half, light=0.66, bevel=0.2 if fuller else 0.0), material)
        if last:
            cb = curve * math.sin(math.pi * 0.9 * (body_end - start) / length) if curve else 0.0
            tip = poly([s.at(body_end - 0.5, cb - half), s.at(a1, c1 + (half * 0.6 if back else 0.0)), s.at(body_end - 0.5, cb + half)], light=0.72)
            L.put(tip, material)
    return L


def hilt(L, s, guard=4.0, grip=("leather-dark", 5.0), pommel=("steel", 1.2), guard_material="steel", guard_at=3.0, guard_thick=0.8, wrap=None):
    """A hilt: the grip back from the guard through the hand, a cross-guard across the line, and a pommel at the end."""
    material, back = grip
    L.put(slab(s.at(-back), s.at(guard_at), 0.8, 0.8, light=0.5), material)
    if wrap:
        for a in np.arange(-back + 1, guard_at - 0.5, 2.0):
            x, y = s.at(a)
            L.dot(int(math.floor(x)), int(math.floor(y)), wrap, BASE, keep=False)
    if pommel:
        L.put(ball(s.at(-back - pommel[1] * 0.6), pommel[1] + 0.35), pommel[0])
    if guard:
        L.put(slab(s.at(guard_at, -guard), s.at(guard_at, guard), guard_thick, guard_thick, light=0.62), guard_material)
        for side in (-guard, guard):
            x, y = s.at(guard_at, side)
            L.dot(int(math.floor(x)), int(math.floor(y)), guard_material, SHADOW, keep=False)


def shaft(L, a, b, material="wood", width=1.0, by=0.0):
    """A shaft or a staff from a to b: a thin round pole."""
    L.put(limb(a, b, width, round_start=False, round_end=False), material, by=by)


def bow(L, s, top, bottom, belly=8.0, material="wood", string="linen", thick=1.1, tips=None):
    """
    A strung bow along the line from `bottom` to `top` (distances along it from the grip): the stave
    an arc through the hand, bowed out by `belly`, and the string the straight chord between its
    ends, which so passes behind the hand.
    """
    grip = (0.0 - bottom) / (top - bottom)
    off = math.sin(math.pi * grip)

    def stave(a):
        t = (a - bottom) / (top - bottom)
        return s.at(a, belly * (math.sin(math.pi * t) - off))
    n = 16
    pts = [stave(bottom + (top - bottom) * i / n) for i in range(n + 1)]
    a, b = pts[0], pts[-1]
    L.stroke([(int(math.floor(a[0])), int(math.floor(a[1]))), (int(math.floor(b[0])), int(math.floor(b[1])))], string, SHADOW)
    for i, (p0, p1) in enumerate(zip(pts[:-1], pts[1:])):
        k = abs((i + 0.5) / n - grip) / max(grip, 1 - grip)
        L.put(limb(p0, p1, thick * (1.0 - 0.5 * k)), material)
    if tips:
        for q in (a, b):
            L.dot(int(math.floor(q[0])), int(math.floor(q[1])), tips, BASE, keep=False)
    L.put(limb(stave(-2.5), stave(2.5), thick + 0.3), "leather")


def round_shield(L, centre, radius, face="wood", rim="iron", boss="iron", planks=True, rim_width=1.6, emblem=None):
    """A round shield seen face on: a rim, a planked or plain face lit from above, and a boss."""
    f = ball(centre, radius, squash=0.55)
    L.put(f, rim)
    inner = ball(centre, radius - rim_width, squash=0.5)
    L.put(inner, face)
    if planks:
        for x in range(int(centre[0] - radius) + 3, int(centre[0] + radius), 4):
            L.set(inner.mask & (np.floor(PX) == x), SHADOW)
    if emblem:
        emblem(L, inner)
    if boss:
        b = ball(centre, max(2.0, radius * 0.26))
        L.put(b, boss, by=0.08)
    L.shade(inner.mask & (PY > centre[1] + radius * 0.45), -0.14)
    return inner


def kite_shield(L, centre, width, height, face="steel", rim="iron", boss=None, emblem=None):
    """A heater shield seen face on: straight across the top, drawing down to a point."""
    cx, cy = centre
    top, bottom = cy - height * 0.45, cy + height * 0.55
    rows = [(top, cx - width / 2, cx + width / 2), (top + height * 0.45, cx - width / 2, cx + width / 2),
            (top + height * 0.78, cx - width * 0.32, cx + width * 0.32), (bottom, cx - 0.6, cx + 0.6)]
    f = canvas.lathe(rows, front=0.1, roundness=0.6, slope=0.4, smooth=False)
    L.put(f, rim)
    inner = canvas.Form(canvas.shrink(f.mask, 1), f.light)
    L.put(inner, face, by=0.04)
    if emblem:
        emblem(L, inner)
    if boss:
        L.put(ball((cx, cy - height * 0.08), 1.8), boss, by=0.1)
    return inner
