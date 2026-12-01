using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// A figure converted to pixel art (PixelArt.Convert): its own small palette and each piece as a
/// grid of palette indexes, ready for PixelPoser to pose on the art-pixel grid.
/// </summary>
/// <remarks>
/// Pieces are stored at three times art pixel resolution (Sub) so a rotated limb can still be
/// drawn by majority color: each art pixel looks at the nine sub-cells under it and takes the most
/// common color. At rest that's the same as shrinking by majority color. Rotated, it's the
/// upscale-rotate-pick method pixel artists use, and it never blends two colors.
/// </remarks>
/// <param name="Colours">The palette. Index 0 is clear, the rest are opaque.</param>
/// <param name="Outline">Outline color drawn outside each palette color: deep brown-violet mixed with a bit of the color.</param>
/// <param name="Shade">Lighter line color drawn on each palette color along the edge of a piece in front.</param>
/// <param name="Pieces">Pieces by key: a bone name, or RigComposer's Cape, Weapon, Offhand or SideFoot.</param>
public sealed record PixelRig(Color[] Colours, Color[] Outline, Color[] Shade, IReadOnlyDictionary<string, PixelPiece> Pieces)
{
    /// <summary>Sub-cells per art pixel, in each direction.</summary>
    public const int Sub = 3;

    /// <summary>Bit marking a face feature sub-cell (eye, brow, mouth), which counts more when picking a pixel's color; and the mask for the palette index.</summary>
    public const byte Feature = 0x80, Number = 0x7f;

    /// <summary>
    /// For a pixel kit figure, each bone's joint on its build's grid, in art pixels from the feet.
    /// Pieces are posed around these since the kit draws builds on whole pixels, not at the painting's
    /// exact morph. Null for a figure converted from the painting, which uses the painting's joints.
    /// </summary>
    public IReadOnlyDictionary<string, Vector2> Joints { get; init; }

    /// <summary>For a pixel kit figure, piece keys back to front. Some may be pieces the painting doesn't have.</summary>
    public IReadOnlyList<string> Order { get; init; }

    /// <summary>For a pixel kit figure with a cape, where it hangs from (middle of its top edge), in art pixels from the feet.</summary>
    public Vector2? CapeHang { get; init; }
}

/// <summary>One piece of a pixel figure: a grid of palette indexes at Sub per art pixel, and its top left relative to the feet.</summary>
/// <param name="Left">Left edge, in sub-cells right of the feet.</param>
/// <param name="Top">Top edge, in sub-cells below the feet (so negative).</param>
/// <param name="Width">Width in sub-cells.</param>
/// <param name="Height">Height in sub-cells.</param>
/// <param name="Cells">Palette index of each sub-cell, row by row, 0 for clear, with PixelRig.Feature set on face features.</param>
public sealed record PixelPiece(int Left, int Top, int Width, int Height, byte[] Cells)
{
    private bool[] _near, _flat;

    /// <summary>How far around a sub-cell must be one color for it to be Flat. Matches how far an art pixel of a rotated, squashed piece reaches.</summary>
    private const int FlatReach = 2;

    /// <summary>
    /// For each sub-cell, whether it and every sub-cell within FlatReach are one color (and not a face
    /// feature). An art pixel centered on one takes that color without counting. Computed once and cached.
    /// </summary>
    public bool[] Flat
    {
        get
        {
            if (_flat is not null) return _flat;
            var flat = new bool[Cells.Length];
            for (int y = FlatReach; y < Height - FlatReach; y++)
            {
                for (int x = FlatReach; x < Width - FlatReach; x++)
                {
                    byte own = Cells[y * Width + x];
                    if (own == 0 || (own & PixelRig.Feature) != 0) continue;
                    bool same = true;
                    for (int dy = -FlatReach; dy <= FlatReach && same; dy++)
                        for (int dx = -FlatReach; dx <= FlatReach; dx++)
                            if (Cells[(y + dy) * Width + x + dx] != own)
                            {
                                same = false;
                                break;
                            }
                    flat[y * Width + x] = same;
                }
            }
            return _flat = flat;
        }
    }

    /// <summary>Width of Near in blocks: the piece's art pixels plus one on each side.</summary>
    public int NearWidth => (Width + PixelRig.Sub - 1) / PixelRig.Sub + 2;

    /// <summary>
    /// For each Sub by Sub block (one art pixel) plus a ring of blocks around the piece, whether any
    /// of the piece is in it or next to it, so PixelPoser can skip empty parts of a rotated piece's box
    /// quickly. Computed once and cached.
    /// </summary>
    public bool[] Near
    {
        get
        {
            if (_near is not null) return _near;
            int wide = NearWidth, tall = (Height + PixelRig.Sub - 1) / PixelRig.Sub + 2;
            var own = new bool[wide * tall];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (Cells[y * Width + x] != 0) own[(y / PixelRig.Sub + 1) * wide + x / PixelRig.Sub + 1] = true;
            var near = new bool[wide * tall];
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                    for (int dy = -1; dy <= 1 && !near[y * wide + x]; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < wide && ny < tall && own[ny * wide + nx]) near[y * wide + x] = true;
                        }
            return _near = near;
        }
    }
}

/// <summary>
/// Converts a painted figure to pixel art at its room size: one palette for the whole figure, and
/// each piece shrunk onto the art-pixel grid by majority color, never by averaging.
/// </summary>
/// <remarks>
/// <para>
/// Works on the figure as RigComposer built it, after morph, fit, skin tint and dyes, not on the
/// part atlases. A character's build stretches every part (most of the cast are morphed, some by
/// 50%), and parts from one base are scaled to fit the other. Stretched pixel art isn't pixel art
/// anymore, so the figure is shrunk last, once, at its exact draw size. The dyes and skin tints are
/// the painted look's own so they can't drift, and the palette is per character
/// (docs/pixel-art-brief.md §1: about 32 colors) whatever armor, helm and weapon they wear.
/// </para>
/// <para>
/// Steps: (1) Count every color and pick a palette of at most Colours, no two closer than Apart in
/// a perceptual color space, so brush texture becomes one flat color instead of speckles. Then
/// grade the palette so shadows lean violet and highlights warm. (2) In each piece, find the thin
/// dark ink lines (dark and too narrow for a LineWidth square) and mostly leave them out of the
/// vote, since a line thinner than an art pixel only survives as broken specks. The exception is
/// the face skin, where they're the eyes, brows and mouth, so they're marked as features and come
/// through as whole pixels. (3) Each sub-cell takes its majority palette color and is solid if at
/// least half covered. (4) Small specks are smoothed away. The outline isn't drawn here.
/// PixelPoser draws it around the posed figure so no line crosses a joint.
/// </para>
/// </remarks>
public static class PixelArt
{
    /// <summary>Max colors in a figure's palette.</summary>
    public const int Colours = 32;

    /// <summary>Minimum distance between two palette colors, in Oklab. Any closer and brush texture would speckle between them.</summary>
    private const float Apart = 0.052f;

    /// <summary>Minimum alpha (out of 255) for a painted pixel to count.</summary>
    private const int Solid = 128;

    /// <summary>Max luma (out of 255) for a pixel to count as ink, and the widest run of ink, in painting pixels, that's still a line rather than a dark area.</summary>
    private const int InkLuma = 62, LineWidth = 7;

    /// <summary>How much an ink line pixel counts toward its sub-cell being solid, and toward its color.</summary>
    private const float LineCover = 0.7f, LineVote = 0.12f;

    /// <summary>How much of a sub-cell must be covered to be solid, and how much must be feature ink to be a feature.</summary>
    private const float Cover = 0.5f, FeatureCover = 0.3f;

    /// <summary>
    /// For telling face features from hair and the jaw line: how far to look for skin in each
    /// direction from a non-skin pixel (in painting pixels), how many of the eight directions need
    /// skin, and how close to the cheek color counts as skin (in palette color space).
    /// </summary>
    private const int FeatureReach = 14, FeatureWays = 6;
    private const float SkinNear = 0.16f;

    /// <summary>The eight directions, x and y.</summary>
    private static readonly int[] WayX = { 1, 1, 0, -1, -1, -1, 0, 1 }, WayY = { 0, 1, 1, 1, 0, -1, -1, -1 };

    /// <summary>How much more hue and saturation differences count than lightness when picking the palette. Brush texture is mostly lightness, and different materials are mostly hue.</summary>
    private const float Chroma = 2f;

    /// <summary>How many smoothing passes each piece gets.</summary>
    private const int Smoothings = 2;

    /// <summary>Outline color before mixing (docs/pixel-art-brief.md §1), how much of the pixel's color is mixed in, and how much to darken toward it for lines inside the figure.</summary>
    private static readonly Vector3 Ink = new Vector3(42, 31, 61) / 255f;
    private const float OutlineOwn = 0.2f, ShadeDeep = 0.42f;

    /// <summary>Converts a figure's layers onto the art-pixel grid that its room picture's feet are on.</summary>
    /// <param name="layers">Each piece's key and its pixels on the whole canvas, premultiplied.</param>
    /// <param name="whole">The whole figure on the canvas, premultiplied. This is what shows at rest, so the palette favors it.</param>
    /// <param name="width">Canvas width.</param>
    /// <param name="height">Canvas height.</param>
    /// <param name="fileHeight">Standard adult height in canvas pixels.</param>
    /// <param name="feet">Feet position on the canvas.</param>
    /// <param name="face">The head box on the canvas, where ink lines on skin are features. Empty for none.</param>
    public static PixelRig Convert(IReadOnlyList<(string Key, Color[] Pixels)> layers, Color[] whole, int width, int height, float fileHeight, Vector2 feet, Rectangle face)
    {
        (Point room, Vector2 roomFeet) = ImportedFigure.RoomFrame(width, height, fileHeight, feet);
        // A canvas pixel's center, in sub-cells from the feet. An art pixel is two room pixels.
        float perX = (float)room.X / width * PixelRig.Sub / ArtSettings.ArtScale, perY = (float)room.Y / height * PixelRig.Sub / ArtSettings.ArtScale;
        float feetX = roomFeet.X * PixelRig.Sub / ArtSettings.ArtScale, feetY = roomFeet.Y * PixelRig.Sub / ArtSettings.ArtScale;
        var subX = new int[width + 1];
        var subY = new int[height + 1];
        for (int x = 0; x <= width; x++) subX[x] = (int)MathF.Floor((x + 0.5f) * perX - feetX);
        for (int y = 0; y <= height; y++) subY[y] = (int)MathF.Floor((y + 0.5f) * perY - feetY);

        var palette = new PaletteBuilder();
        palette.Count(whole, 1, 3f);
        foreach ((_, Color[] pixels) in layers) palette.Count(pixels, 2, 1f);
        palette.Build(Colours);

        var pieces = new Dictionary<string, PixelPiece>(StringComparer.Ordinal);
        foreach ((string key, Color[] pixels) in layers)
        {
            Rectangle box = Trimmed(pixels, width, height);
            if (box.IsEmpty) continue;
            bool head = key == "head" && !face.IsEmpty;
            if (Piece(pixels, width, box, subX, subY, palette, head ? face : Rectangle.Empty) is PixelPiece piece) pieces[key] = piece;
        }

        int n = palette.Colours.Length;
        var colours = new Color[n + 1];
        var outline = new Color[n + 1];
        var shade = new Color[n + 1];
        for (int i = 0; i < n; i++)
        {
            Vector3 c = palette.Colours[i];
            Vector3 line = Vector3.Lerp(Ink, c * 0.6f, OutlineOwn);
            colours[i + 1] = new Color(c);
            outline[i + 1] = new Color(line);
            shade[i + 1] = new Color(Vector3.Lerp(c, line, ShadeDeep));
        }
        return new PixelRig(colours, outline, shade, pieces);
    }

    /// <summary>Shrinks one piece onto the sub-cell grid: each sub-cell gets the majority palette color of its pixels, or clear.</summary>
    private static PixelPiece Piece(Color[] pixels, int stride, Rectangle box, int[] subX, int[] subY, PaletteBuilder palette, Rectangle face)
    {
        int bw = box.Width, bh = box.Height;
        var index = new byte[bw * bh];
        var ink = new bool[bw * bh];
        for (int y = 0; y < bh; y++)
        {
            for (int x = 0; x < bw; x++)
            {
                Color c = pixels[(box.Y + y) * stride + box.X + x];
                if (c.A < Solid) continue;
                int r = c.R * 255 / c.A, g = c.G * 255 / c.A, b = c.B * 255 / c.A;
                index[y * bw + x] = (byte)(palette.Nearest(r, g, b) + 1);
                ink[y * bw + x] = (r * 77 + g * 150 + b * 29) >> 8 < InkLuma;
            }
        }
        bool[] line = Lines(ink, bw, bh);
        bool[] feature = face.IsEmpty ? null : Features(index, ink, bw, bh, new Rectangle(face.X - box.X, face.Y - box.Y, face.Width, face.Height), palette);

        int left = subX[box.X], top = subY[box.Y];
        int cw = subX[box.Right - 1] - left + 1, ch = subY[box.Bottom - 1] - top + 1;
        var cells = new byte[cw * ch];
        Span<float> votes = stackalloc float[Colours + 1];
        Span<float> inked = stackalloc float[Colours + 1];
        bool any = false;
        int y0 = box.Y;
        for (int cy = 0; cy < ch; cy++)
        {
            int y1 = y0;
            while (y1 < box.Bottom && subY[y1] == top + cy) y1++;
            int x0 = box.X;
            for (int cx = 0; cx < cw; cx++)
            {
                int x1 = x0;
                while (x1 < box.Right && subX[x1] == left + cx) x1++;
                float cover = 0f, featured = 0f;
                votes.Clear();
                inked.Clear();
                for (int y = y0; y < y1; y++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        int at = (y - box.Y) * bw + x - box.X;
                        int i = index[at];
                        if (i == 0) continue;
                        float a = pixels[y * stride + x].A / 255f;
                        if (feature is not null && feature[at])
                        {
                            cover += a;
                            featured += a;
                            inked[i] += a;
                        }
                        else if (line[at])
                        {
                            cover += a * LineCover;
                            votes[i] += a * LineVote;
                            inked[i] += a * LineVote;
                        }
                        else
                        {
                            cover += a;
                            votes[i] += a;
                        }
                    }
                }
                // How many canvas pixels the sub-cell covers, inside or outside the piece's box.
                int area = Span(subX, x0, left + cx) * Span(subY, y0, top + cy);
                x0 = x1;
                if (cover < Cover * area || cover <= 0f) continue;
                int best = 0;
                bool isFeature = featured >= FeatureCover * area;
                if (!isFeature)
                    for (int i = 1; i <= Colours; i++)
                        if (votes[i] > votes[best]) best = i;
                if (best == 0)
                    for (int i = 1; i <= Colours; i++)
                        if (inked[i] > inked[best]) best = i;
                cells[cy * cw + cx] = (byte)(isFeature ? best | PixelRig.Feature : best);
                any |= best != 0;
            }
            y0 = y1;
        }
        if (!any) return null;
        for (int i = 0; i < Smoothings; i++) cells = Smoothed(cells, cw, ch);
        return new PixelPiece(left, top, cw, ch, cells);
    }

    /// <summary>
    /// Removes specks from a piece: each solid non-feature sub-cell takes the majority color of its
    /// nine neighbors if more of them have it than its own. A two-cell band (trim, a belt) keeps its
    /// color, a fleck of brush texture doesn't.
    /// </summary>
    private static byte[] Smoothed(byte[] cells, int width, int height)
    {
        var smoothed = (byte[])cells.Clone();
        Span<int> counts = stackalloc int[Colours + 1];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte own = cells[y * width + x];
                if (own == 0 || (own & PixelRig.Feature) != 0) continue;
                counts.Clear();
                int best = own;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int ny = y + dy;
                    if (ny < 0 || ny >= height) continue;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx;
                        if (nx < 0 || nx >= width) continue;
                        int n = cells[ny * width + nx] & PixelRig.Number;
                        if (n == 0) continue;
                        if (++counts[n] > counts[best]) best = n;
                    }
                }
                if (counts[best] > counts[own]) smoothed[y * width + x] = (byte)best;
            }
        }
        return smoothed;
    }

    /// <summary>
    /// Which head pixels are face features (eyes, brows, mouth) rather than hair, helm or the jaw line:
    /// non-skin pixels with skin almost all around them. Skin is the most common color in the middle
    /// of the face plus palette colors close to it.
    /// </summary>
    private static bool[] Features(byte[] index, bool[] ink, int width, int height, Rectangle face, PaletteBuilder palette)
    {
        // The cheek: the most common non-ink color in the lower middle of the head box.
        Span<int> counts = stackalloc int[Colours + 1];
        int cheek = 0;
        for (int y = Math.Max(0, face.Y + face.Height * 45 / 100); y < Math.Min(height, face.Y + face.Height * 85 / 100); y++)
        {
            for (int x = Math.Max(0, face.X + face.Width / 4); x < Math.Min(width, face.X + face.Width * 85 / 100); x++)
            {
                int i = index[y * width + x];
                if (i == 0 || ink[y * width + x]) continue;
                if (++counts[i] > counts[cheek]) cheek = i;
            }
        }
        var features = new bool[index.Length];
        if (cheek == 0) return features;
        Span<bool> skin = stackalloc bool[Colours + 1];
        for (int i = 1; i <= palette.Colours.Length; i++) skin[i] = palette.Distance(i - 1, cheek - 1) < SkinNear;

        // From each non-skin pixel, look in eight directions for skin before the figure's edge. An eye,
        // brow or mouth has skin almost all around it. The jaw line has nothing past it, and the hair
        // has skin on one side at most.
        for (int y = Math.Max(0, face.Y); y < Math.Min(height, face.Bottom); y++)
        {
            for (int x = Math.Max(0, face.X); x < Math.Min(width, face.Right); x++)
            {
                int own = index[y * width + x];
                if (own == 0 || skin[own]) continue;
                int ways = 0;
                for (int way = 0; way < 8 && ways + (8 - way) >= FeatureWays; way++)
                {
                    int dx = WayX[way], dy = WayY[way];
                    for (int t = 1; t <= FeatureReach; t++)
                    {
                        int px = x + dx * t, py = y + dy * t;
                        int i = px < 0 || py < 0 || px >= width || py >= height ? 0 : index[py * width + px];
                        if (i == 0) break;
                        if (!skin[i]) continue;
                        ways++;
                        break;
                    }
                }
                features[y * width + x] = ways >= FeatureWays;
            }
        }
        return features;
    }

    /// <summary>How many canvas columns (or rows) fall in a sub-cell, counting from the first one inside a box out to the sub-cell's edges.</summary>
    private static int Span(int[] sub, int first, int cell)
    {
        int a = Math.Min(first, sub.Length - 1), b = a;
        while (a > 0 && sub[a - 1] == cell) a--;
        while (b < sub.Length && sub[b] == cell) b++;
        return Math.Max(1, b - a);
    }

    /// <summary>
    /// Which ink pixels are lines: ones a LineWidth square of ink can't fit over. The ink is eroded by
    /// half a square and dilated back. Whatever doesn't come back was too thin to be an area.
    /// </summary>
    private static bool[] Lines(bool[] ink, int width, int height)
    {
        int reach = LineWidth / 2;
        bool[] worn = Box(Box(ink, width, height, reach, true, true), width, height, reach, false, true);
        bool[] grown = Box(Box(worn, width, height, reach, true, false), width, height, reach, false, false);
        var lines = new bool[ink.Length];
        for (int i = 0; i < ink.Length; i++) lines[i] = ink[i] && !grown[i];
        return lines;
    }

    /// <summary>A run of 2 * reach + 1 along rows or columns: true where all of it is true (erode) or any of it is (dilate).</summary>
    private static bool[] Box(bool[] from, int width, int height, int reach, bool across, bool all)
    {
        var to = new bool[from.Length];
        int lines = across ? height : width, length = across ? width : height, step = across ? 1 : width, lineStep = across ? width : 1;
        for (int l = 0; l < lines; l++)
        {
            int start = l * lineStep, count = 0;
            // Sliding count of true values in the window. Off the picture counts as false.
            for (int i = 0; i < Math.Min(reach, length); i++)
                if (from[start + i * step]) count++;
            for (int i = 0; i < length; i++)
            {
                if (i + reach < length && from[start + (i + reach) * step]) count++;
                if (i - reach - 1 >= 0 && from[start + (i - reach - 1) * step]) count--;
                to[start + i * step] = all ? count == 2 * reach + 1 : count > 0;
            }
        }
        return to;
    }

    /// <summary>Bounding box of the solid pixels. Empty if none.</summary>
    private static Rectangle Trimmed(Color[] pixels, int width, int height)
    {
        int x0 = width, y0 = height, x1 = -1, y1 = -1;
        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                if (pixels[row + x].A < Solid) continue;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                y1 = y;
            }
        }
        return x1 < 0 ? Rectangle.Empty : new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    /// <summary>
    /// Picks a figure's palette: colors counted in coarse bins, bins clustered in a perceptual color
    /// space (Oklab) starting from the most different, and each cluster's color graded. The same
    /// picture always gives the same palette.
    /// </summary>
    private sealed class PaletteBuilder
    {
        /// <summary>Five bits per channel: 32768 bins.</summary>
        private const int Bits = 5, Bins = 1 << (3 * Bits);

        /// <summary>Number of clustering passes.</summary>
        private const int Rounds = 8;

        /// <summary>Minimum share of the figure a bin needs to start its own cluster. Less than this is a stray speck.</summary>
        private const float Speck = 0.00008f;

        private readonly float[] _weight = new float[Bins];
        private readonly float[] _red = new float[Bins], _green = new float[Bins], _blue = new float[Bins];
        private readonly short[] _nearest = new short[Bins];
        private Vector3[] _labs;

        /// <summary>The palette, straight colors 0 to 1.</summary>
        public Vector3[] Colours { get; private set; }

        /// <summary>Distance between two palette colors in Oklab, before grading.</summary>
        public float Distance(int a, int b) => Vector3.Distance(_labs[a], _labs[b]);

        /// <summary>Counts every `stride`th solid pixel of a premultiplied picture, each worth `weight`.</summary>
        public void Count(Color[] pixels, int stride, float weight)
        {
            for (int i = 0; i < pixels.Length; i += stride)
            {
                Color c = pixels[i];
                if (c.A < Solid) continue;
                int r = c.R * 255 / c.A, g = c.G * 255 / c.A, b = c.B * 255 / c.A;
                int bin = Bin(r, g, b);
                _weight[bin] += weight;
                _red[bin] += r * weight;
                _green[bin] += g * weight;
                _blue[bin] += b * weight;
            }
        }

        private static int Bin(int r, int g, int b) => (r >> (8 - Bits)) << (2 * Bits) | (g >> (8 - Bits)) << Bits | b >> (8 - Bits);

        /// <summary>Clusters the counted colors into at most `count` colors, no two closer than Apart.</summary>
        public void Build(int count)
        {
            var bins = new List<int>();
            float all = 0f;
            for (int i = 0; i < Bins; i++)
            {
                if (_weight[i] <= 0f) continue;
                bins.Add(i);
                all += _weight[i];
            }
            var lab = new Vector3[bins.Count];
            var rgb = new Vector3[bins.Count];
            var weight = new float[bins.Count];
            int heaviest = 0;
            for (int k = 0; k < bins.Count; k++)
            {
                int i = bins[k];
                weight[k] = _weight[i];
                rgb[k] = new Vector3(_red[i], _green[i], _blue[i]) / (_weight[i] * 255f);
                lab[k] = Oklab(rgb[k]);
                if (weight[k] > weight[heaviest]) heaviest = k;
            }
            count = Math.Min(count, bins.Count);
            if (count == 0)
            {
                Colours = Array.Empty<Vector3>();
                _labs = Array.Empty<Vector3>();
                return;
            }

            // The first center is the most common color. Each next one is the color furthest from all the
            // centers so far (among ones common enough not to be specks), until none is further than Apart.
            // That way a small bright trim gets its own color, but brush texture doesn't get several.
            var centres = new List<Vector3> { lab[heaviest] };
            var far = new float[bins.Count];
            for (int k = 0; k < bins.Count; k++) far[k] = Vector3.DistanceSquared(lab[k], lab[heaviest]);
            float speck = all * Speck;
            while (centres.Count < count)
            {
                int pick = -1;
                float best = Apart * Apart;
                for (int k = 0; k < bins.Count; k++)
                {
                    if (far[k] <= best || weight[k] < speck) continue;
                    best = far[k];
                    pick = k;
                }
                if (pick < 0) break;
                centres.Add(lab[pick]);
                for (int k = 0; k < bins.Count; k++) far[k] = MathF.Min(far[k], Vector3.DistanceSquared(lab[k], lab[pick]));
            }

            var sums = new Vector3[centres.Count];
            var colour = new Vector3[centres.Count];
            var total = new float[centres.Count];
            for (int round = 0; round < Rounds; round++)
            {
                Array.Clear(sums);
                Array.Clear(colour);
                Array.Clear(total);
                for (int k = 0; k < bins.Count; k++)
                {
                    int o = Closest(centres, lab[k]);
                    sums[o] += lab[k] * weight[k];
                    colour[o] += rgb[k] * weight[k];
                    total[o] += weight[k];
                }
                for (int c = 0; c < centres.Count; c++)
                    if (total[c] > 0f) centres[c] = sums[c] / total[c];
            }

            var kept = new List<Vector3>();
            var labs = new List<Vector3>();
            for (int c = 0; c < centres.Count; c++)
            {
                if (total[c] <= 0f) continue;
                kept.Add(Graded(colour[c] / total[c]));
                labs.Add(centres[c]);
            }
            Colours = kept.ToArray();
            _labs = labs.ToArray();
            Array.Fill(_nearest, (short)-1);
        }

        /// <summary>Index of the palette color nearest an RGB color (0 to 255 per channel).</summary>
        public int Nearest(int r, int g, int b)
        {
            int bin = Bin(r, g, b);
            int found = _nearest[bin];
            if (found >= 0) return found;
            // A counted bin is looked up by its mean color. An uncounted one by the color itself.
            Vector3 c = _weight[bin] > 0f
                ? new Vector3(_red[bin], _green[bin], _blue[bin]) / (_weight[bin] * 255f)
                : new Vector3(r, g, b) / 255f;
            Vector3 lab = Oklab(c);
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < _labs.Length; i++)
            {
                float d = Vector3.DistanceSquared(lab, _labs[i]);
                if (d < least)
                {
                    least = d;
                    best = i;
                }
            }
            _nearest[bin] = (short)best;
            return best;
        }

        private static int Closest(List<Vector3> centres, Vector3 lab)
        {
            int best = 0;
            float least = float.MaxValue;
            for (int i = 0; i < centres.Count; i++)
            {
                float d = Vector3.DistanceSquared(lab, centres[i]);
                if (d < least)
                {
                    least = d;
                    best = i;
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Grades a palette color like pixel art ramps (docs/pixel-art-brief.md §1): a bit more contrast
    /// and saturation, with shadows shifted toward violet-blue and highlights toward warm gold, by
    /// fixed amounts.
    /// </summary>
    private static Vector3 Graded(Vector3 c)
    {
        float luma = RigComposer.Luma(c);
        // More saturation, then more contrast around the middle.
        c = Vector3.Lerp(new Vector3(luma), c, 1.12f);
        c = (c - new Vector3(0.5f)) * 1.06f + new Vector3(0.5f);
        float shadow = MathHelper.Clamp((0.42f - luma) / 0.42f, 0f, 1f), light = MathHelper.Clamp((luma - 0.62f) / 0.38f, 0f, 1f);
        c *= Vector3.Lerp(Vector3.One, new Vector3(0.9f, 0.88f, 1.14f), shadow * 0.55f);
        c *= Vector3.Lerp(Vector3.One, new Vector3(1.05f, 1.02f, 0.9f), light * 0.6f);
        return Vector3.Clamp(c, Vector3.Zero, Vector3.One);
    }

    /// <summary>Converts a color (0 to 1 per channel) to Oklab, with hue and saturation weighted by Chroma.</summary>
    private static Vector3 Oklab(Vector3 c)
    {
        static float Linear(float v) => v <= 0.04045f ? v / 12.92f : MathF.Pow((v + 0.055f) / 1.055f, 2.4f);
        float r = Linear(c.X), g = Linear(c.Y), b = Linear(c.Z);
        float l = MathF.Cbrt(0.4122214708f * r + 0.5363325363f * g + 0.0514459929f * b);
        float m = MathF.Cbrt(0.2119034982f * r + 0.6806995451f * g + 0.1073969566f * b);
        float s = MathF.Cbrt(0.0883024619f * r + 0.2817188376f * g + 0.6299787005f * b);
        return new Vector3(
            0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s,
            Chroma * (1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s),
            Chroma * (0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s));
    }
}
