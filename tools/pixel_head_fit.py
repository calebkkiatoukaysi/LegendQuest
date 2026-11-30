"""Fit modular pixel hair to the actual painted model head without blurring its palette.

Only gaps beside the head are repaired. Facial pixels and the outer hair silhouette
remain separate, so hair swapping, dyeing and head-bone animation still work.
Written for Legend Quest by Caleb Kiatoukaysi; public domain.
"""
import numpy as np
from scipy import ndimage as nd


def seam_pixels(head, hair, radius=12):
    """Background pockets between scalp and hair, in the 1024x1536 source canvas."""
    head, hair = head > .5, hair > .5
    solid = head | hair
    yy, xx = np.ogrid[-radius:radius+1, -radius:radius+1]
    disk = xx*xx + yy*yy <= radius*radius
    closed = nd.binary_closing(solid, structure=disk)
    enclosed = nd.binary_fill_holes(solid) & ~solid
    candidates = (closed | enclosed) & ~solid
    # Never bridge distant locks or fill the intentional opening around the body.
    near_head = nd.distance_transform_edt(~head) <= radius*2
    near_hair = nd.distance_transform_edt(~hair) <= radius*2
    candidates &= near_head & near_hair
    labels, count = nd.label(candidates)
    touches_head, touches_hair = np.zeros(count+1, bool), np.zeros(count+1, bool)
    touches_head[np.unique(labels[nd.binary_dilation(head)])] = True
    touches_hair[np.unique(labels[nd.binary_dilation(hair)])] = True
    joined = touches_head & touches_hair
    joined[0] = False
    return joined[labels]


def stitch(colour, alpha, mask, head):
    """Extend the hair's existing edge colours into cracks, without painting over the face."""
    fill = seam_pixels(head, alpha)
    if not fill.any():
        return colour, alpha, mask
    _, nearest = nd.distance_transform_edt(alpha <= .5, return_indices=True)
    colour, alpha = colour.copy(), alpha.copy()
    colour[fill] = colour[nearest[0][fill], nearest[1][fill]]
    alpha[fill] = 1.
    if mask is not None:
        mask = mask.copy()
        mask[fill] = mask[nearest[0][fill], nearest[1][fill]]
    return colour, alpha, mask


def finish(layer, head_layer, canvas):
    """Close seams on the final atlas grid, including holes inside the hair cap.

    Both layers use the model's canvas and neck socket. Repairing after shrinking
    prevents the resampling filter from opening another one-pixel crack.
    """
    w, h = canvas
    rgba = np.zeros((h, w, 4), np.uint8)
    x, y = layer.at
    lw, lh = layer.size
    rgba[y:y+lh, x:x+lw] = layer.rgba
    head = np.zeros((h, w), bool)
    hx, hy = head_layer.at
    hw, hh = head_layer.size
    head[hy:hy+hh, hx:hx+hw] = head_layer.rgba[..., 3] > 127
    mask = None
    if layer.mask is not None:
        mask = np.zeros_like(rgba)
        mask[y:y+lh, x:x+lw] = layer.mask
    near_head = nd.distance_transform_edt(~head) <= 48
    for _ in range(16):
        hair = rgba[..., 3] > 127
        solid = head | hair
        holes = nd.binary_fill_holes(solid) & ~solid
        labels, count = nd.label(holes)
        areas = np.bincount(labels.ravel(), minlength=count+1)
        small = (areas <= 2000)
        small[0] = False
        fill = seam_pixels(head, hair, radius=6) | (small[labels] & near_head)
        if not fill.any():
            break
        _, nearest = nd.distance_transform_edt(~hair, return_indices=True)
        rgba[fill] = rgba[nearest[0][fill], nearest[1][fill]]
        rgba[fill, 3] = 255
        if mask is not None:
            mask[fill] = mask[nearest[0][fill], nearest[1][fill]]
    else:
        raise ValueError('Head/hair seam did not converge on the final pixel grid')
    # These are pixel sprites: a half-transparent remnant inside a repaired
    # opening would still show the sky as a dotted fringe.
    rgba[..., 3] = np.where(rgba[..., 3] > 127, 255, 0)
    rgba[rgba[..., 3] == 0] = 0
    # A faint template jaw trace can survive a gold-hair cut; conversely, the
    # braid fastening can lose its thin connector when alpha becomes binary.
    labels, count = nd.label(rgba[..., 3] > 0)
    areas = np.bincount(labels.ravel(), minlength=count+1)
    areas[0] = 0
    main = labels == areas.argmax()
    distance, nearest = nd.distance_transform_edt(~main, return_indices=True)
    to_head = nd.distance_transform_edt(~head)
    head_rows = np.nonzero(head)[0]
    lower_face = head_rows.min() + .6*(head_rows.max()-head_rows.min())
    for ident in range(1, count+1):
        if not 100 <= areas[ident] <= 200 or ident == areas.argmax():
            continue
        component = labels == ident
        cy, cx = np.nonzero(component)
        if to_head[component].min() <= 3 and cy.min() >= lower_face:
            rgba[component] = 0
        elif distance[component].min() <= 6:
            k = np.argmin(distance[cy, cx])
            sy, sx = int(cy[k]), int(cx[k])
            ey, ex = int(nearest[0, sy, sx]), int(nearest[1, sy, sx])
            py = np.r_[np.full(abs(ex-sx)+1, sy), np.arange(min(sy, ey), max(sy, ey)+1)]
            px = np.r_[np.arange(min(sx, ex), max(sx, ex)+1), np.full(abs(ey-sy)+1, ex)]
            rgba[py, px] = rgba[ey, ex]
            if mask is not None:
                mask[py, px] = mask[ey, ex]
    yy, xx = np.nonzero(rgba[..., 3])
    left, top, right, bottom = xx.min(), yy.min(), xx.max()+1, yy.max()+1
    return type(layer)(rgba[top:bottom, left:right], (int(left), int(top)),
                       mask[top:bottom, left:right] if mask is not None else None)
