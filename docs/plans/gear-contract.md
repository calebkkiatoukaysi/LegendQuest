# Gear data contract (people.json)

Shared by the cutters and the game. All points are in frame texels (one art pixel each) unless said otherwise. The frame is `people.json["frame"]` (144 x 144) with feet at `people.json["feet"]` (72, 140). Sheets face right.

Angles are degrees. 0 points right (+x), and angles turn clockwise on screen (y grows down). A grip angle is the direction from the hand toward the weapon's tip.

## looks

`Content/People/v2/look-<look>-<base>.png` is one row of 24 frames of 144 x 144: moves (0-7), fight (8-15), fight-bow (16-23). A set that isn't painted yet is left empty (fully transparent). Every weapon but the bow is painted in one hand, on the fight set.

```json
"looks": {
  "leather-male": {
    "frames": 24,
    "sheets": ["moves", "fight"],
    "height": 98,
    "heads": [[x, y, w, h], ... 24],
    "skin": ["f2c29b", "d99a6c", "b06e4b", "7a4535"],
    "eyes": ["3c78d2"],
    "grips": [[x, y, deg] or null, ... 24],
    "offhand": [[x, y, front] or null, ... 24]
  }
}
```

- `sheets` lists only the sets that were cut.
- `grips[f]` is where the weapon hand holds the rod, and the rod's angle. Null means nothing in hand on that frame.
- A two-hander with nothing in the off hand runs its handle from `offhand[f]` through `grips[f]` when they're within 14 texels, so both fists are on it. The game does this, not the cutter, so `grips` in people.json keeps the rod's own angle.
- `offhand[f]` is the badge centre on the off forearm. `front` is 1 when the off-hand item draws in front of the body on that frame, else 0 (from `gear_table.OFFHAND_FRONT`).
- Fight-bow cells in order: ready, draw, loose, volley, full draw, hurt, down, victory. The bow is painted in, and its grip is the bow hand.

## weapons and shields

`Content/People/v2/weapon-<shape>.png` is one row of 16 cells, each `cell` texels, the weapon rotated by `i * 22.5` degrees in cell `i`.

```json
"weapons": {
  "longsword": {"cell": [w, h], "angles": 16, "grips": [[x, y], ... 16]}
},
"shields": {
  "round": {"cell": [w, h], "grip": [x, y]}
}
```

`grips[i]` is the grip point inside cell `i`. Lay a weapon by putting that point on the frame's grip point, using the cell whose angle is nearest the frame's grip angle. A shield is `Content/People/v2/shield-<shape>.png`, one picture, laid with `grip` on the frame's off-hand point.

## helms

`Content/People/v2/helm-<kind>-<base>.png` is one row of 16 frames (moves then fight), painted on the hero-head template, in full colour (not tinted).

```json
"helms": {
  "full-male": {"frames": 16, "hero": "hero-bard-male", "heads": [[x, y, w, h], ... 16], "covers_hair": true}
}
```

Placed like hair: frame `f`'s head box is lined up to the target sheet's head box by top centre. For a look strip's frames 16-23, use the helmet's fight frame at the same position (8 + f % 8).

## portrait armour

`Content/People/v2/portrait-armour-<look>-<portrait>.png` is 96 x 96 (the portrait grid). It holds only the rows below that portrait's chin row, lined up with the portrait. It's listed in `people.json["portraits"]["armour"]` as `"armour-<look>-<portrait>"`, for example `"armour-chain-hero-female-3"`.
