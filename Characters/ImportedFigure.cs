using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.World;

namespace LegendQuest.Characters;

/// <summary>
/// An imported picture ready to draw: the figure at room size, its feet, its size and shadow,
/// and its face cut out for portraits of any size.
/// </summary>
/// <remarks>
/// <para>
/// Built from premultiplied pixels at file size (a standard adult is ImportedArt.FileHeight tall).
/// The room copy is shrunk once to canvas size (ImportedArt.RoomHeight) so the point-sampled batch
/// draws one texel per canvas pixel, with the feet on a whole texel. Shrinking averages areas and
/// growing blends the two nearest pixels, both premultiplied so edges don't darken.
/// </para>
/// <para>
/// A portrait is a box around the middle of the head box, FaceReach times its longer side tall,
/// starting FaceLift above it, with the shape of the well it's for. Each size is made once and
/// cached. tools/import_character.py's preview cuts the same box.
/// </para>
/// </remarks>
public sealed class ImportedFigure
{
    /// <summary>World pixels per texel of Picture (one canvas pixel in a room).</summary>
    public const float Texel = 1f / ZoneCatalog.RoomScale;

    /// <summary>Portrait box height relative to the head box's longer side, and how far above the head box it starts.</summary>
    private const float FaceReach = 1.4f;
    private const float FaceLift = 0.1f;

    /// <summary>Minimum alpha (out of 255) for a pixel to be drawn in the pixel-art portrait.</summary>
    private const int PixelSolid = 128;

    /// <summary>Widest portrait box ratio. Wider wells get transparent sides.</summary>
    private const float WidestFace = 1.5f;

    /// <summary>Person shadow: width relative to height, and depth relative to width (03-art-overhaul.md §2.4, 60 by 18 for a 196-tall figure).</summary>
    private const float PersonShadow = 60f / 196f;
    private const float PersonShadowDepth = 0.3f;

    /// <summary>Creature shadow: width relative to length, and depth relative to width.</summary>
    private const float CreatureShadow = 0.85f;
    private const float CreatureShadowDepth = 0.22f;

    private readonly GraphicsDevice _device;
    private readonly Dictionary<Point, Texture2D> _portraits = new();

    /// <summary>The area around the head kept for portraits, and where it sits on the picture.</summary>
    private readonly Color[] _face;
    private Texture2D _pixelPortrait;
    private readonly Rectangle _faceArea;

    /// <summary>Head box center x, portrait box top, and head box longer side, in picture pixels.</summary>
    private readonly float _faceMiddle;
    private readonly float _faceTop;
    private readonly float _headSide;

    /// <summary>Builds a figure from its picture.</summary>
    /// <param name="device">Graphics device for the textures.</param>
    /// <param name="info">Size, feet, head box and kind.</param>
    /// <param name="pixels">The picture, premultiplied, info.Size big, row by row.</param>
    /// <param name="fileHeight">Standard adult height in picture pixels: ImportedArt.FileHeight for imports, the parts' own for a figure built from parts.</param>
    /// <param name="hasBody">Whether it has a body for rooms. A parts figure without armor art only has a face for portraits.</param>
    /// <param name="onBase">For a parts figure, the base it's built on (base-male, base-female), so it uses the clips for those proportions.</param>
    public ImportedFigure(GraphicsDevice device, ImportedArtInfo info, Color[] pixels, float fileHeight = ImportedArt.FileHeight, bool hasBody = true,
        IReadOnlyList<RigComposer.Layer> layers = null, IReadOnlyDictionary<string, Vector2> joints = null, float rigPx = 0f,
        string onBase = null, PixelRig pixel = null)
    {
        _device = device;
        HasBody = hasBody;
        Base = onBase;
        Pixel = pixel;
        int width = info.Size[0], height = info.Size[1];

        (Point room, Vector2 feet) = RoomFrame(width, height, fileHeight, new Vector2(info.Feet[0], info.Feet[1]));
        int roomWidth = room.X, roomHeight = room.Y;
        Picture = new Texture2D(device, roomWidth, roomHeight);
        Picture.SetData(Scaled(pixels, width, height, roomWidth, roomHeight));
        Feet = feet;
        Size = new Vector2(roomWidth, Feet.Y) * Texel;
        float shadow = info.Creature ? Size.X * CreatureShadow : Size.Y * PersonShadow;
        Shadow = new Vector2(shadow, shadow * (info.Creature ? CreatureShadowDepth : PersonShadowDepth));

        _headSide = Math.Max(info.Head[2], info.Head[3]);
        _faceMiddle = info.Head[0] + info.Head[2] / 2f;
        _faceTop = info.Head[1] - _headSide * FaceLift;
        float tall = _headSide * FaceReach, wide = tall * WidestFace;
        var kept = new Rectangle((int)MathF.Floor(_faceMiddle - wide / 2f), (int)MathF.Floor(_faceTop), (int)MathF.Ceiling(wide) + 1, (int)MathF.Ceiling(tall) + 1);
        _faceArea = Rectangle.Intersect(kept, new Rectangle(0, 0, width, height));
        _face = new Color[_faceArea.Width * _faceArea.Height];
        for (int y = 0; y < _faceArea.Height; y++)
            Array.Copy(pixels, (_faceArea.Y + y) * width + _faceArea.X, _face, y * _faceArea.Width, _faceArea.Width);

        // Each piece is shrunk on the full canvas like the whole picture so they line up,
        // then trimmed.
        var rig = new List<Piece>();
        if (layers is not null)
        {
            var across = new Vector2((float)roomWidth / width, (float)roomHeight / height);
            foreach (RigComposer.Layer layer in layers)
            {
                Color[] small = Scaled(layer.Pixels, width, height, roomWidth, roomHeight);
                Rectangle box = Trimmed(small, roomWidth, roomHeight);
                if (box.IsEmpty) continue;
                var cut = new Color[box.Width * box.Height];
                for (int y = 0; y < box.Height; y++) Array.Copy(small, (box.Y + y) * roomWidth + box.X, cut, y * box.Width, box.Width);
                var texture = new Texture2D(device, box.Width, box.Height);
                texture.SetData(cut);
                rig.Add(new Piece(layer.Key, layer.Bone, texture, new Vector2(box.X, box.Y), layer.Pivot * across));
            }
            if (joints is not null)
            {
                var placed = new Dictionary<string, Vector2>(StringComparer.Ordinal);
                foreach ((string bone, Vector2 joint) in joints) placed[bone] = joint * across;
                Joints = placed;
                RigPx = rigPx * across.Y;
                if (pixel?.Order is not null && pixel.Joints is not null) AddKitPieces(device, rig, pixel, placed);
            }
        }
        Rig = rig;
    }

    /// <summary>
    /// Adds a piece for each pixel kit part the painting doesn't have (cape, helm hand, a weapon that
    /// was never painted) in draw order, so posing and piece queries (holds a weapon, blade tip, cape
    /// swing) see it. Placed against the painting's joint the same way the kit places it.
    /// </summary>
    private static void AddKitPieces(GraphicsDevice device, List<Piece> rig, PixelRig pixel, Dictionary<string, Vector2> joints)
    {
        const int scale = ArtSettings.ArtScale, sub = PixelRig.Sub;
        for (int k = 0; k < pixel.Order.Count; k++)
        {
            string key = pixel.Order[k];
            if (rig.Exists(piece => piece.Key == key) || !pixel.Pieces.TryGetValue(key, out PixelPiece cells)) continue;
            string bone = RigComposer.RidesOn(key);
            if (!joints.TryGetValue(bone, out Vector2 joint) || !pixel.Joints.TryGetValue(bone, out Vector2 kitJoint)) continue;

            int wide = (cells.Width + sub - 1) / sub, tall = (cells.Height + sub - 1) / sub;
            var picture = new Color[wide * scale * tall * scale];
            for (int y = 0; y < tall; y++)
            {
                for (int x = 0; x < wide; x++)
                {
                    int cx = Math.Min(cells.Width - 1, x * sub + sub / 2), cy = Math.Min(cells.Height - 1, y * sub + sub / 2);
                    int number = cells.Cells[cy * cells.Width + cx] & PixelRig.Number;
                    if (number == 0) continue;
                    for (int dy = 0; dy < scale; dy++)
                        for (int dx = 0; dx < scale; dx++)
                            picture[(y * scale + dy) * wide * scale + x * scale + dx] = pixel.Colours[number];
                }
            }
            var texture = new Texture2D(device, wide * scale, tall * scale);
            texture.SetData(picture);
            Vector2 offset = joint + (new Vector2(cells.Left, cells.Top) / sub - kitJoint) * scale;

            // Before the first painted piece drawn after it.
            int at = rig.Count;
            for (int i = 0; i < rig.Count && at == rig.Count; i++)
            {
                int theirs = -1;
                for (int j = 0; j < pixel.Order.Count; j++)
                    if (pixel.Order[j] == rig[i].Key) theirs = j;
                if (theirs > k) at = i;
            }
            rig.Insert(at, new Piece(key, bone, texture, offset, joint, PixelOnly: true));
        }
    }

    /// <summary>
    /// Size of a picture after shrinking to room size, and its feet on a whole pixel. PixelArt.Convert
    /// lays its grid from the same feet so both looks stand on the same spot.
    /// </summary>
    internal static (Point Size, Vector2 Feet) RoomFrame(int width, int height, float fileHeight, Vector2 feet)
    {
        float shrink = ImportedArt.RoomHeight / fileHeight;
        int roomWidth = Math.Max(1, (int)MathF.Round(width * shrink)), roomHeight = Math.Max(1, (int)MathF.Round(height * shrink));
        return (new Point(roomWidth, roomHeight), new Vector2(MathF.Round(feet.X * roomWidth / width), MathF.Round(feet.Y * roomHeight / height)));
    }

    /// <summary>The figure as pixel art for the pixel look (ArtSettings), or null if it wasn't converted.</summary>
    public PixelRig Pixel { get; }

    /// <summary>One piece of a figure at room size.</summary>
    /// <param name="Key">Which piece: a bone name, or RigComposer's Cape, Weapon or Offhand.</param>
    /// <param name="Bone">The bone it moves with.</param>
    /// <param name="Picture">Its trimmed picture.</param>
    /// <param name="Offset">Its top left on the whole picture.</param>
    /// <param name="Pivot">Its bone's joint on the whole picture, which it rotates around.</param>
    /// <param name="PixelOnly">Only the pixel kit has it. The painted look doesn't draw or count it.</param>
    public sealed record Piece(string Key, string Bone, Texture2D Picture, Vector2 Offset, Vector2 Pivot, bool PixelOnly = false);

    /// <summary>For a parts figure, each bone's joint on the whole picture. Null for a whole picture.</summary>
    public IReadOnlyDictionary<string, Vector2> Joints { get; }

    /// <summary>For a parts figure, picture pixels per clip unit.</summary>
    public float RigPx { get; }

    /// <summary>For a parts figure, the base it's built on (base-male, base-female). Null for a whole picture.</summary>
    public string Base { get; }

    /// <summary>Pieces back to front for a parts figure. Empty for a whole picture, which moves as one.</summary>
    public IReadOnlyList<Piece> Rig { get; }

    /// <summary>Frees its textures. Only for temporary figures like menu ones (PartCatalog.Large); room figures last the whole game.</summary>
    public void Dispose()
    {
        Picture.Dispose();
        foreach (Piece piece in Rig) piece.Picture.Dispose();
        foreach (Texture2D portrait in _portraits.Values) portrait.Dispose();
        _pixelPortrait?.Dispose();
        _portraits.Clear();
    }

    /// <summary>Bounding box of the non-transparent pixels. Empty if it's all clear.</summary>
    private static Rectangle Trimmed(Color[] pixels, int width, int height)
    {
        int x0 = width, y0 = height, x1 = -1, y1 = -1;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (pixels[y * width + x].A == 0) continue;
                if (x < x0) x0 = x;
                if (x > x1) x1 = x;
                if (y < y0) y0 = y;
                y1 = y;
            }
        }
        return x1 < 0 ? Rectangle.Empty : new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    /// <summary>The figure at room size, one texel per canvas pixel, facing right.</summary>
    public Texture2D Picture { get; }

    /// <summary>Whether it has a body for rooms. If not, only portraits use it and the room keeps the old look.</summary>
    public bool HasBody { get; }

    /// <summary>Feet position in Picture on a whole texel: x, and y at the bottom of the soles.</summary>
    public Vector2 Feet { get; }

    /// <summary>Figure size: width, and height up from the feet, in world pixels.</summary>
    public Vector2 Size { get; }

    /// <summary>Shadow width and depth, in world pixels.</summary>
    public Vector2 Shadow { get; }

    /// <summary>The face for a portrait well of a given size. Made once and cached.</summary>
    /// <param name="size">The well's size, in pixels.</param>
    public Texture2D Portrait(Point size)
    {
        // The player's and Soul-Bound's portrait built from the new portrait parts, if they exist.
        if (PlayerPortraits.Bust(this, size) is Texture2D composed) return composed;
        if (_portraits.TryGetValue(size, out Texture2D portrait)) return portrait;
        portrait = new Texture2D(_device, size.X, size.Y);
        portrait.SetData(Face(size));
        _portraits[size] = portrait;
        return portrait;
    }

    /// <summary>
    /// The face as pixel art for conversation wells next to the painted pixel portraits (PortraitKit):
    /// same box, `grid` pixels square, each pixel solid or clear, with a plum outline (Palette.Plum).
    /// Made once and cached.
    /// </summary>
    /// <param name="grid">Size in pixels: PortraitKit.Grid.</param>
    public Texture2D PixelPortrait(int grid)
    {
        if (_pixelPortrait is not null && _pixelPortrait.Width == grid) return _pixelPortrait;
        Color[] face = Face(new Point(grid, grid));
        var solid = new bool[face.Length];
        for (int i = 0; i < face.Length; i++)
        {
            Color c = face[i];
            solid[i] = c.A >= PixelSolid;
            // Undo the premultiply so a solid pixel gets its full color.
            face[i] = solid[i] ? new Color(c.R * 255 / c.A, c.G * 255 / c.A, c.B * 255 / c.A, 255) : Color.Transparent;
        }
        for (int y = 0; y < grid; y++)
        {
            for (int x = 0; x < grid; x++)
            {
                if (solid[y * grid + x]) continue;
                bool edge = x > 0 && solid[y * grid + x - 1] || x < grid - 1 && solid[y * grid + x + 1]
                    || y > 0 && solid[(y - 1) * grid + x] || y < grid - 1 && solid[(y + 1) * grid + x];
                if (edge) face[y * grid + x] = Palette.Plum;
            }
        }
        _pixelPortrait?.Dispose();
        _pixelPortrait = new Texture2D(_device, grid, grid);
        _pixelPortrait.SetData(face);
        return _pixelPortrait;
    }

    /// <summary>The face box shaped and sized like a well, premultiplied.</summary>
    private Color[] Face(Point size)
    {
        float tall = _headSide * FaceReach, wide = tall * size.X / size.Y;
        var box = new Rectangle((int)MathF.Round(_faceMiddle - wide / 2f), (int)MathF.Round(_faceTop), Math.Max(1, (int)MathF.Round(wide)), Math.Max(1, (int)MathF.Round(tall)));
        var crop = new Color[box.Width * box.Height];
        for (int y = 0; y < box.Height; y++)
        {
            for (int x = 0; x < box.Width; x++)
            {
                int px = box.X + x - _faceArea.X, py = box.Y + y - _faceArea.Y;
                if (px >= 0 && py >= 0 && px < _faceArea.Width && py < _faceArea.Height) crop[y * box.Width + x] = _face[py * _faceArea.Width + px];
            }
        }
        return Scaled(crop, box.Width, box.Height, size.X, size.Y);
    }

    /// <summary>
    /// A portrait cut straight from a parts picture without building a figure. Same box as Portrait.
    /// Used for menu thumbnails (PartCatalog.ThumbnailWhenReady).
    /// </summary>
    /// <param name="device">Graphics device for the texture.</param>
    /// <param name="pixels">The picture, premultiplied, row by row.</param>
    /// <param name="width">Picture width.</param>
    /// <param name="height">Picture height.</param>
    /// <param name="head">The head box.</param>
    /// <param name="size">Portrait size.</param>
    internal static Texture2D PortraitOf(GraphicsDevice device, Color[] pixels, int width, int height, Rectangle head, Point size)
    {
        float side = Math.Max(head.Width, head.Height);
        float middle = head.X + head.Width / 2f, top = head.Y - side * FaceLift;
        float tall = side * FaceReach, wide = tall * size.X / size.Y;
        var box = new Rectangle((int)MathF.Round(middle - wide / 2f), (int)MathF.Round(top), Math.Max(1, (int)MathF.Round(wide)), Math.Max(1, (int)MathF.Round(tall)));
        var crop = new Color[box.Width * box.Height];
        for (int y = 0; y < box.Height; y++)
        {
            int py = box.Y + y;
            if (py < 0 || py >= height) continue;
            for (int x = 0; x < box.Width; x++)
            {
                int px = box.X + x;
                if (px >= 0 && px < width) crop[y * box.Width + x] = pixels[py * width + px];
            }
        }
        var portrait = new Texture2D(device, size.X, size.Y);
        portrait.SetData(Scaled(crop, box.Width, box.Height, size.X, size.Y));
        return portrait;
    }

    /// <summary>Resizes a premultiplied picture, horizontally then vertically. Shrinking averages the covered area, growing blends the two nearest pixels.</summary>
    internal static Color[] Scaled(Color[] pixels, int width, int height, int toWidth, int toHeight)
    {
        (int First, float[] Weights)[] across = Taps(width, toWidth), down = Taps(height, toHeight);

        var wide = new float[height * toWidth * 4];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < toWidth; x++)
            {
                (int first, float[] weights) = across[x];
                int at = (y * toWidth + x) * 4;
                for (int k = 0; k < weights.Length; k++)
                {
                    Color c = pixels[y * width + first + k];
                    float w = weights[k];
                    wide[at] += c.R * w;
                    wide[at + 1] += c.G * w;
                    wide[at + 2] += c.B * w;
                    wide[at + 3] += c.A * w;
                }
            }
        }

        var scaled = new Color[toWidth * toHeight];
        for (int y = 0; y < toHeight; y++)
        {
            (int first, float[] weights) = down[y];
            for (int x = 0; x < toWidth; x++)
            {
                float r = 0f, g = 0f, b = 0f, a = 0f;
                for (int k = 0; k < weights.Length; k++)
                {
                    int from = ((first + k) * toWidth + x) * 4;
                    float w = weights[k];
                    r += wide[from] * w;
                    g += wide[from + 1] * w;
                    b += wide[from + 2] * w;
                    a += wide[from + 3] * w;
                }
                int alpha = Math.Clamp((int)MathF.Round(a), 0, 255);
                scaled[y * toWidth + x] = new Color(
                    Math.Min(alpha, Math.Clamp((int)MathF.Round(r), 0, 255)),
                    Math.Min(alpha, Math.Clamp((int)MathF.Round(g), 0, 255)),
                    Math.Min(alpha, Math.Clamp((int)MathF.Round(b), 0, 255)),
                    alpha);
            }
        }
        return scaled;
    }

    /// <summary>For resizing a row or column: which source pixels each new pixel uses, starting where, and with what weights.</summary>
    private static (int First, float[] Weights)[] Taps(int from, int to)
    {
        var taps = new (int First, float[] Weights)[to];
        double step = (double)from / to;
        for (int i = 0; i < to; i++)
        {
            if (step >= 1.0)
            {
                double start = i * step, end = start + step;
                int first = (int)Math.Floor(start), last = Math.Min(from - 1, (int)Math.Ceiling(end) - 1);
                var weights = new float[last - first + 1];
                for (int k = first; k <= last; k++) weights[k - first] = (float)(Math.Max(0.0, Math.Min(end, k + 1) - Math.Max(start, k)) / step);
                taps[i] = (first, weights);
                continue;
            }

            double centre = (i + 0.5) * step - 0.5;
            int left = (int)Math.Floor(centre);
            float t = (float)(centre - left);
            taps[i] = left < 0 ? (0, new[] { 1f })
                : left >= from - 1 ? (from - 1, new[] { 1f })
                : (left, new[] { 1f - t, t });
        }
        return taps;
    }
}
