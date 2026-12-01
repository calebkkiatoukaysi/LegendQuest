using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// Draws one pose of a pixel figure (PixelRig) as a sprite frame on the art-pixel grid. Each piece
/// is rotated and scaled by its bone, and each art pixel takes the majority color of the nine
/// sub-cells under it. Then a lighter line is drawn where one limb crosses another, and a dark
/// outline around the whole figure.
/// </summary>
/// <remarks>
/// <para>
/// A walker keeps one of these and only asks for a new frame when its pose steps (12 times a
/// second), so frames are real sprite frames: drawn one texel per art pixel, never rotated or
/// scaled on screen, so they can't shimmer or show non-square pixels. Pieces are added back to
/// front (Add), then the frame is finished once, either on the poser's own texture (End) or on one
/// to cache (Bake), since a clip's steps repeat (PixelFrames). The outline goes around the posed
/// figure, not each piece, so no line crosses an elbow or knee and the overlap closes the joints.
/// </para>
/// <para>
/// The texture has the picture on the left and the figure's white silhouette beside it for the
/// hit flash, so the flash brightens inside the outline instead of whiting it out.
/// </para>
/// </remarks>
public sealed class PixelPoser : IDisposable
{
    /// <summary>Clear art pixels kept around a frame, for the outline.</summary>
    private const int Margin = 1;

    /// <summary>How many of the nine sub-cells must be solid for an art pixel to be solid. Fewer if the middle one is, so a one-pixel bowstave or blade tip doesn't break into dashes when rotated.</summary>
    private const int Solid = 5, SolidMiddle = 3;

    /// <summary>How many sub-cells a face feature counts as when picking a pixel's color, so a half-pixel eye still gets drawn.</summary>
    private const int FeatureWeight = 2;

    /// <summary>Bit on a pixel's limb marking a face feature (tidying leaves it alone), and the mask for the limb bits.</summary>
    private const int Kept = 64, Limb = 63;

    /// <summary>How far a piece can move (or its far end swing) before the frame is redrawn, in art pixels.</summary>
    private const float Still = 0.12f;

    /// <summary>Added before truncating to an int and removed after, so it rounds down on both sides of zero. A multiple of PixelRig.Sub.</summary>
    private const int Lift = 3072;

    /// <summary>Max frame width and height, in art pixels. Way more than anyone holding the longest spear overhead.</summary>
    private const int Most = 512;

    private readonly struct Draw
    {
        public readonly PixelPiece Piece;
        public readonly Linear2 Linear, Inverse;
        public readonly Vector2 Rest, Now;
        public readonly int Limb;
        public readonly Rectangle Box;

        public Draw(PixelPiece piece, Linear2 linear, Linear2 inverse, Vector2 rest, Vector2 now, int limb, Rectangle box)
        {
            Piece = piece;
            Linear = linear;
            Inverse = inverse;
            Rest = rest;
            Now = now;
            Limb = limb;
            Box = box;
        }
    }

    private readonly List<Draw> _draws = new(), _drawn = new();
    private PixelRig _drawnRig;
    private PixelRig _rig;
    private byte[] _index = Array.Empty<byte>(), _owner = Array.Empty<byte>(), _limb = Array.Empty<byte>();
    private Color[] _upload = Array.Empty<Color>();
    private readonly int[] _counts = new int[256];
    private readonly byte[] _taps = new byte[9];
    private readonly float[] _stepX = new float[9], _stepY = new float[9];
    private Texture2D _texture;

    /// <summary>The last frame finished on the poser's own texture, and whether it's still the last one drawn into the buffer.</summary>
    private PixelFrame _own;
    private bool _ownIsLast;

    /// <summary>The last frame finished for caching.</summary>
    private PixelFrame _baked;

    /// <summary>Starts a frame of a figure.</summary>
    public void Begin(PixelRig rig)
    {
        _rig = rig;
        _draws.Clear();
    }

    /// <summary>
    /// Adds a piece over the ones before it. The point on the piece at `rest` art pixels from the feet
    /// is drawn at `now`, and the rest of the piece is rotated and scaled around it by `linear`.
    /// </summary>
    /// <param name="key">The piece's key.</param>
    /// <param name="linear">Rotation and scale.</param>
    /// <param name="rest">The pivot's rest position, in art pixels from the feet.</param>
    /// <param name="now">Where the pivot is drawn, in art pixels from the feet.</param>
    public void Add(string key, Linear2 linear, Vector2 rest, Vector2 now)
    {
        if (_rig is null || !_rig.Pieces.TryGetValue(key, out PixelPiece piece)) return;
        float det = linear.M11 * linear.M22 - linear.M12 * linear.M21;
        if (MathF.Abs(det) < 1e-4f) return;
        var inverse = new Linear2(linear.M22 / det, -linear.M12 / det, -linear.M21 / det, linear.M11 / det);

        // The box the piece lands in: its four corners, transformed.
        float l = (float)piece.Left / PixelRig.Sub, t = (float)piece.Top / PixelRig.Sub;
        float r = l + (float)piece.Width / PixelRig.Sub, b = t + (float)piece.Height / PixelRig.Sub;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        Span<Vector2> corners = stackalloc Vector2[] { new(l, t), new(r, t), new(l, b), new(r, b) };
        foreach (Vector2 corner in corners)
        {
            Vector2 p = now + linear.Apply(corner - rest);
            x0 = MathF.Min(x0, p.X);
            y0 = MathF.Min(y0, p.Y);
            x1 = MathF.Max(x1, p.X);
            y1 = MathF.Max(y1, p.Y);
        }
        if (!(x1 - x0 < Most) || !(y1 - y0 < Most)) return;
        var box = new Rectangle((int)MathF.Floor(x0) - 1, (int)MathF.Floor(y0) - 1, (int)MathF.Ceiling(x1 - MathF.Floor(x0)) + 2, (int)MathF.Ceiling(y1 - MathF.Floor(y0)) + 2);
        _draws.Add(new Draw(piece, linear, inverse, rest, now, LimbOf(key), box));
    }

    /// <summary>Finishes the frame on the poser's own texture: draws pieces, limb lines and the outline, unless nothing moved a pixel since last time.</summary>
    /// <param name="device">Graphics device for the texture.</param>
    /// <returns>The frame, or null if there's nothing to draw.</returns>
    public PixelFrame End(GraphicsDevice device)
    {
        if (_rig is null || _draws.Count == 0) return null;
        if (_own is not null && _ownIsLast && Unmoved()) return _own;
        if (!Render(out int w, out int h, out Rectangle all)) return null;
        if (_texture is null || _texture.Width < w * 2 || _texture.Height < h)
        {
            int tw = Math.Max(_texture?.Width ?? 128, Grown(w * 2)), th = Math.Max(_texture?.Height ?? 128, Grown(h));
            _texture?.Dispose();
            _texture = new Texture2D(device, tw, th);
        }
        _texture.SetData(0, new Rectangle(0, 0, w * 2, h), _upload, 0, w * 2 * h);
        _own = new PixelFrame(_texture, new Rectangle(0, 0, w, h), new Rectangle(w, 0, w, h), new Vector2(-all.X, -all.Y));
        _ownIsLast = true;
        _baked = null;
        return _own;
    }

    /// <summary>Finishes the frame on its own texture to be cached (PixelFrames).</summary>
    /// <param name="device">Graphics device for the texture.</param>
    /// <returns>The frame, or null if there's nothing to draw.</returns>
    public PixelFrame Bake(GraphicsDevice device)
    {
        if (_rig is null || _draws.Count == 0) return null;
        // Most steps of a breath look the same as the step before, so reuse that frame.
        if (_baked is not null && !_ownIsLast && !_baked.Texture.IsDisposed && Unmoved()) return _baked;
        if (!Render(out int w, out int h, out Rectangle all)) return null;
        _ownIsLast = false;
        var texture = new Texture2D(device, w * 2, h);
        texture.SetData(0, new Rectangle(0, 0, w * 2, h), _upload, 0, w * 2 * h);
        return _baked = new PixelFrame(texture, new Rectangle(0, 0, w, h), new Rectangle(w, 0, w, h), new Vector2(-all.X, -all.Y));
    }

    /// <summary>Draws the frame into the upload buffer: pieces front to back, tidying, limb lines, outline and white silhouette.</summary>
    private bool Render(out int w, out int h, out Rectangle all)
    {
        _drawnRig = _rig;
        _drawn.Clear();
        _drawn.AddRange(_draws);
        all = _draws[0].Box;
        for (int i = 1; i < _draws.Count; i++) all = Rectangle.Union(all, _draws[i].Box);
        all.Inflate(Margin, Margin);
        if (all.Width > Most || all.Height > Most) all = Rectangle.Intersect(all, new Rectangle(-Most / 2, -Most + 32, Most, Most));
        w = all.Width;
        h = all.Height;
        if (w <= 0 || h <= 0) return false;
        if (_index.Length < w * h)
        {
            _index = new byte[w * h];
            _owner = new byte[w * h];
            _limb = new byte[w * h];
        }
        Array.Clear(_index, 0, w * h);
        Array.Clear(_owner, 0, w * h);

        // Front to back, so pixels covered by a nearer piece aren't computed for the ones behind.
        for (int d = _draws.Count - 1; d >= 0; d--) Lay(_draws[d], d + 1, all);
        Tidy(w, h);

        if (_upload.Length < w * 2 * h) _upload = new Color[w * 2 * h];
        Paint(w, h);
        return true;
    }

    /// <summary>
    /// Whether the requested frame matches the last one drawn to within Still of an art pixel: same
    /// pieces, same order, none moved enough to change a pixel. True for most of a breath, so a
    /// standing figure only redraws a few times a second. The difference is always measured from the
    /// drawn frame, so a slow drift still catches up.
    /// </summary>
    private bool Unmoved()
    {
        if (_drawnRig != _rig || _drawn.Count != _draws.Count) return false;
        for (int i = 0; i < _draws.Count; i++)
        {
            Draw a = _draws[i], b = _drawn[i];
            if (a.Piece != b.Piece || a.Rest != b.Rest) return false;
            if (MathF.Abs(a.Now.X - b.Now.X) > Still || MathF.Abs(a.Now.Y - b.Now.Y) > Still) return false;
            float reach = Math.Max(a.Piece.Width, a.Piece.Height) / (float)PixelRig.Sub;
            float turned = MathF.Max(MathF.Max(MathF.Abs(a.Linear.M11 - b.Linear.M11), MathF.Abs(a.Linear.M12 - b.Linear.M12)),
                MathF.Max(MathF.Abs(a.Linear.M21 - b.Linear.M21), MathF.Abs(a.Linear.M22 - b.Linear.M22)));
            if (turned * reach > Still) return false;
        }
        return true;
    }

    /// <summary>Disposes the texture.</summary>
    public void Dispose()
    {
        _texture?.Dispose();
        _texture = null;
        _own = null;
    }

    /// <summary>Rounds a size up to the next 64 so the texture isn't remade every time a frame grows a pixel.</summary>
    private static int Grown(int size) => (size + 63) / 64 * 64;

    /// <summary>
    /// The limb a piece belongs to. Pieces of the same limb (upper arm, forearm, hand) are joined with
    /// no line between them. A line is drawn where one limb crosses another.
    /// </summary>
    private static int LimbOf(string key) => key switch
    {
        "arm_near_up" or "arm_near_low" or "hand_near" => 1,
        "arm_far_up" or "arm_far_low" or "hand_far" => 2,
        "leg_near_up" or "leg_near_low" or "foot_near" or RigComposer.SideFoot => 3,
        "leg_far_up" or "leg_far_low" or "foot_far" => 4,
        "torso" or "skirt" or "hips" or "spine" or "chest" => 5,
        "head" => 6,
        RigComposer.Cape => 7,
        RigComposer.Weapon => 8,
        RigComposer.Offhand => 9,
        _ => 10,
    };

    /// <summary>Draws one piece into the frame: each art pixel in its box takes the majority color of the nine sub-cells under it.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Lay(in Draw draw, int order, Rectangle all)
    {
        PixelPiece piece = draw.Piece;
        Rectangle box = Rectangle.Intersect(draw.Box, all);
        Linear2 inv = draw.Inverse;
        byte[] cells = piece.Cells;
        int pw = piece.Width, ph = piece.Height, w = all.Width;
        bool[] near = piece.Near, flat = piece.Flat;
        int nw = piece.NearWidth, nh = near.Length / nw;
        byte[] taps = _taps;
        float[] stepX = _stepX, stepY = _stepY;
        int[] counts = _counts;
        byte[] index = _index, owner = _owner, limbs = _limb;
        byte mine = (byte)Math.Min(255, order), limb = (byte)draw.Limb;
        for (int k = 0; k < 9; k++)
        {
            int dx = k % 3 - 1, dy = k / 3 - 1;
            // Kept above zero so the cast rounds down.
            stepX[k] = inv.M11 * dx + inv.M12 * dy + Lift;
            stepY[k] = inv.M21 * dx + inv.M22 * dy + Lift;
        }
        for (int y = box.Top; y < box.Bottom; y++)
        {
            // The art pixel's center, mapped back to the piece at rest, in sub-cells.
            float oy = y + 0.5f - draw.Now.Y, ox = box.Left + 0.5f - draw.Now.X;
            float ax = (draw.Rest.X + inv.M11 * ox + inv.M12 * oy) * PixelRig.Sub - piece.Left;
            float ay = (draw.Rest.Y + inv.M21 * ox + inv.M22 * oy) * PixelRig.Sub - piece.Top;
            float alongX = inv.M11 * PixelRig.Sub, alongY = inv.M21 * PixelRig.Sub;
            for (int x = box.Left; x < box.Right; x++, ax += alongX, ay += alongY)
            {
                // Nothing of the piece nearby. True for most of a rotated piece's box.
                int bx = (int)(ax + Lift) / PixelRig.Sub - Lift / PixelRig.Sub + 1, by = (int)(ay + Lift) / PixelRig.Sub - Lift / PixelRig.Sub + 1;
                if (bx < 0 || by < 0 || bx >= nw || by >= nh || !near[by * nw + bx]) continue;

                int at = (y - all.Y) * w + x - all.X;
                if (index[at] != 0) continue;
                // Well inside a flat patch, every sub-cell under the pixel is that color.
                int mx = (int)(ax + Lift) - Lift, my = (int)(ay + Lift) - Lift;
                if (mx >= 0 && my >= 0 && mx < pw && my < ph && flat[my * pw + mx])
                {
                    index[at] = cells[my * pw + mx];
                    owner[at] = mine;
                    limbs[at] = limb;
                    continue;
                }

                int solid = 0;
                for (int k = 0; k < 9; k++)
                {
                    int sx = (int)(ax + stepX[k]) - Lift, sy = (int)(ay + stepY[k]) - Lift;
                    byte tap = sx >= 0 && sy >= 0 && sx < pw && sy < ph ? cells[sy * pw + sx] : (byte)0;
                    taps[k] = tap;
                    if (tap != 0) solid++;
                }
                if (solid < (taps[4] != 0 ? SolidMiddle : Solid)) continue;

                // Most common color, with face features counting three times. The middle sub-cell wins ties.
                int best = 0, most = 0, middle = taps[4] & PixelRig.Number;
                for (int k = 0; k < 9; k++)
                {
                    int tap = taps[k] & PixelRig.Number;
                    if (tap == 0) continue;
                    int count = counts[tap] += (taps[k] & PixelRig.Feature) != 0 ? FeatureWeight : 1;
                    if (count > most || count == most && tap == middle)
                    {
                        most = count;
                        best = tap;
                    }
                }
                bool feature = false;
                for (int k = 0; k < 9; k++)
                {
                    counts[taps[k] & PixelRig.Number] = 0;
                    feature |= (taps[k] & PixelRig.Feature) != 0 && (taps[k] & PixelRig.Number) == best;
                }

                index[at] = (byte)best;
                owner[at] = mine;
                limbs[at] = (byte)(feature ? Kept | limb : limb);
            }
        }
    }

    /// <summary>
    /// Cleans up the frame like a pixel artist would: drops lone pixels sticking out, fills one-pixel
    /// holes, and recolors specks that don't match their neighbors (except face features, since an
    /// eye is only a pixel or two).
    /// </summary>
    private void Tidy(int w, int h)
    {
        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int at = y * w + x;
                byte up = _index[at - w], down = _index[at + w], left = _index[at - 1], right = _index[at + 1];
                byte own = _index[at];
                int around = (up != 0 ? 1 : 0) + (down != 0 ? 1 : 0) + (left != 0 ? 1 : 0) + (right != 0 ? 1 : 0);
                if (own == 0)
                {
                    if (around < 4) continue;
                    // A hole: take the color next to it and that color's piece.
                    _index[at] = left;
                    _owner[at] = _owner[at - 1];
                    _limb[at] = _limb[at - 1];
                    continue;
                }
                if (around == 0)
                {
                    _index[at] = 0;
                    _owner[at] = 0;
                    continue;
                }
                if ((_limb[at] & Kept) != 0 || around < 4) continue;
                // A speck inside the figure (at most one of its eight neighbors matches, so it isn't part of a
                // line) takes the color that three of its four side neighbors have.
                int alike = (own == up ? 1 : 0) + (own == down ? 1 : 0) + (own == left ? 1 : 0) + (own == right ? 1 : 0)
                    + (own == _index[at - w - 1] ? 1 : 0) + (own == _index[at - w + 1] ? 1 : 0) + (own == _index[at + w - 1] ? 1 : 0) + (own == _index[at + w + 1] ? 1 : 0);
                if (alike > 1) continue;
                byte most = up == down && (up == left || up == right) ? up : left == right && (left == up || left == down) ? left : (byte)0;
                if (most != 0 && most != own) _index[at] = most;
            }
        }
    }

    /// <summary>Colors the frame: each pixel its palette color, darker along the edge of a limb in front; the outline in clear pixels next to the figure; and the white silhouette for the flash.</summary>
    private void Paint(int w, int h)
    {
        Color[] colours = _rig.Colours, outline = _rig.Outline, shade = _rig.Shade;
        int stride = w * 2;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                byte own = _index[at];
                Color colour, flash = Color.Transparent;
                if (own != 0)
                {
                    bool crossed = Crossed(at, x, y, w, h);
                    colour = Mannequins.On ? Mannequins.Of(_limb[at] & Limb, crossed) : crossed ? shade[own] : colours[own];
                    flash = Color.White;
                }
                else
                {
                    // The outline uses the color of the pixel below first, so a lit top edge keeps a lighter line.
                    byte beside = y + 1 < h && _index[at + w] != 0 ? _index[at + w]
                        : y > 0 && _index[at - w] != 0 ? _index[at - w]
                        : x > 0 && _index[at - 1] != 0 ? _index[at - 1]
                        : x + 1 < w && _index[at + 1] != 0 ? _index[at + 1] : (byte)0;
                    colour = beside == 0 ? Color.Transparent : Mannequins.On ? Mannequins.Outline : outline[beside];
                }
                _upload[y * stride + x] = colour;
                _upload[y * stride + w + x] = flash;
            }
        }
    }

    /// <summary>Whether a pixel is next to one from a limb in front of it. That's where the line between limbs goes, on the one behind.</summary>
    private bool Crossed(int at, int x, int y, int w, int h)
    {
        int order = _owner[at], limb = _limb[at] & Limb;
        return x > 0 && Over(at - 1, order, limb) || x + 1 < w && Over(at + 1, order, limb)
            || y > 0 && Over(at - w, order, limb) || y + 1 < h && Over(at + w, order, limb);
    }

    private bool Over(int at, int order, int limb) => _index[at] != 0 && _owner[at] > order && (_limb[at] & Limb) != limb;
}
