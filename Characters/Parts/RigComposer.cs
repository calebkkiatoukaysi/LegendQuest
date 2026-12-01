using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// One part cut off its atlas page: premultiplied pixels, optional mask, slot, base, pivot, and the
/// painted colors of its dye channels.
/// </summary>
/// <param name="Id">Its id in parts.json.</param>
/// <param name="Slot">Its slot.</param>
/// <param name="Base">The base it was painted on.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
/// <param name="Pixels">Pixels, premultiplied, row by row.</param>
/// <param name="Mask">Mask, row by row, or null. Red is how much each pixel is skin, green and blue how much it's in each dye channel.</param>
/// <param name="Pivot">Its socket in its own pixels.</param>
/// <param name="SkinRatio">For a face, its skin relative to the base's. 1 for anything else.</param>
/// <param name="Tones">Painted color of each of the two dye channels, 0 to 1, or null for a missing one.</param>
/// <param name="Bone">For a body or armor piece, its bone. Null for a whole part.</param>
/// <param name="HeldKind">The held item's kind from its source, or null for older parts.</param>
public sealed record PartImage(string Id, PartSlot Slot, string Base, int Width, int Height, Color[] Pixels, Color[] Mask, Vector2 Pivot, Vector3 SkinRatio, Vector3?[] Tones,
    string Bone = null, string HeldKind = null);

/// <summary>How a part is colored when built: skin multiplied by a ratio, and the two dye channels dyed to swatches.</summary>
/// <param name="SkinRatio">RGB multiplier for the skin. 1 means unchanged.</param>
/// <param name="First">Swatch for the first dye channel (armor Base, face hair), or null for as painted.</param>
/// <param name="Second">Swatch for the second (armor Trim, face eyes), or null for as painted.</param>
public readonly record struct Paint(Vector3 SkinRatio, Color? First = null, Color? Second = null)
{
    /// <summary>No change.</summary>
    public static readonly Paint Plain = new(Vector3.One);
}

/// <summary>
/// Builds a figure from its parts the way the game draws it: each part at its socket, moved and
/// scaled by the morph, colored (Paint), and drawn into the piece it moves with. Body and armor
/// come in bone pieces, each into its bone's picture. The head, face and hair or helm go into the
/// head's. The cape goes into one behind everything that moves with the torso, and each held item
/// into one just under its hand. Each picture rotates around its bone's joint (Skeleton) and the
/// clips (ClipLibrary) move them.
/// </summary>
public static class RigComposer
{
    /// <summary>The cape's picture: behind everything, moves with the torso.</summary>
    public const string Cape = "cape";

    /// <summary>What the near hand holds: just under it, moves with it.</summary>
    public const string Weapon = "weapon";

    /// <summary>What the far hand holds: just under it, moves with it.</summary>
    public const string Offhand = "offhand";

    /// <summary>
    /// The near foot drawn side-on: the far foot's picture (which is painted that way) at the near
    /// ankle, a bit bigger since it's closer. The near foot's own picture is three-quarter view, which
    /// looks right standing but wrong running, so clips that swap foot_near for "side" (jog and run)
    /// use this one.
    /// </summary>
    public const string SideFoot = NearFoot + ".side";

    /// <summary>How much bigger the side-on near foot is than the far foot it's made from.</summary>
    private const float SideFootScale = 1.08f;

    private const string NearFoot = "foot_near", FarFoot = "foot_far";

    /// <summary>The bone the cape moves with, and the hands that hold things.</summary>
    private const string Torso = "torso", NearHand = "hand_near", FarHand = "hand_far", HeadBone = "head";

    /// <summary>A built figure: the whole picture (premultiplied), its size, root, head box, pieces back to front, and each bone's joint, all on the picture.</summary>
    /// <param name="Pixels">The whole figure, premultiplied, row by row.</param>
    /// <param name="Width">Width.</param>
    /// <param name="Height">Height.</param>
    /// <param name="Root">The root (the ground between the feet).</param>
    /// <param name="Head">The head box.</param>
    /// <param name="Layers">Pieces back to front.</param>
    /// <param name="Joints">Each bone's joint, by bone name.</param>
    public sealed record Result(Color[] Pixels, int Width, int Height, Vector2 Root, Rectangle Head, IReadOnlyList<Layer> Layers, IReadOnlyDictionary<string, Vector2> Joints)
    {
        /// <summary>The figure as pixel art once converted (PixelArt.Convert). Null until then.</summary>
        public PixelRig Pixel { get; set; }
    }

    /// <summary>One piece of a figure on the whole picture's canvas.</summary>
    /// <param name="Key">Which piece: a bone name, Cape, Weapon or Offhand.</param>
    /// <param name="Bone">The bone it moves with.</param>
    /// <param name="Pixels">Its pixels on the whole canvas, premultiplied.</param>
    /// <param name="Pivot">Its bone's joint on the canvas.</param>
    public sealed record Layer(string Key, string Bone, Color[] Pixels, Vector2 Pivot);

    /// <summary>
    /// Builds parts into a figure on the base these sockets, head box and joints belong to. Each part
    /// goes at its slot's socket (Sockets.Of), moved and scaled by the morph and its fit, colored by its
    /// paint, in slot order within each piece.
    /// </summary>
    /// <param name="sockets">The base's sockets, in part pixels.</param>
    /// <param name="head">The base's head box: left, top, width, height.</param>
    /// <param name="joints">The base's joints by name, in part pixels.</param>
    /// <param name="skeleton">The skeleton: bones, joints and draw order.</param>
    /// <param name="parts">The parts.</param>
    /// <param name="morph">The figure's shape.</param>
    /// <param name="paint">How each part is colored.</param>
    /// <param name="fit">Extra scale per part to fit this base (PartCatalog.Fit). 1 if null.</param>
    public static Result Compose(IReadOnlyDictionary<string, Vector2> sockets, float[] head, IReadOnlyDictionary<string, Vector2> joints, Skeleton skeleton,
        IEnumerable<PartImage> parts, Morph morph, Func<PartImage, Paint> paint, Func<PartImage, Vector2> fit = null)
    {
        Vector2 root = sockets[Sockets.Root];
        List<PartImage> inOrder = parts.OrderBy(p => p.Slot).ToList();
        // A skin mark (freckles, a scar, soot) only shows over skin, so skin coverage is only
        // tracked when there is one.
        bool marked = inOrder.Any(OnSkin);
        var placed = new List<(Color[] Pixels, int Width, int Height, int Left, int Top, string Key, Color[] Mask, bool OnSkin)>();
        foreach (PartImage part in inOrder)
        {
            Vector2 at = morph.Move(sockets[Sockets.Of(part.Slot)], root);
            Vector2 scale = morph.ScaleOf(part.Slot) * (fit?.Invoke(part) ?? Vector2.One);
            int width = Math.Max(1, (int)MathF.Round(part.Width * scale.X));
            int height = Math.Max(1, (int)MathF.Round(part.Height * scale.Y));
            int left = (int)MathF.Round(at.X - part.Pivot.X * width / part.Width);
            int top = (int)MathF.Round(at.Y - part.Pivot.Y * height / part.Height);
            Color[] pixels = Painted(part, paint(part));
            bool resized = width != part.Width || height != part.Height;
            if (resized) pixels = ImportedFigure.Scaled(pixels, part.Width, part.Height, width, height);
            Color[] mask = marked && !OnSkin(part) ? part.Mask : null;
            if (mask is not null && resized) mask = ImportedFigure.Scaled(mask, part.Width, part.Height, width, height);
            placed.Add((pixels, width, height, left, top, KeyOf(part), mask, OnSkin(part)));
        }
        if (placed.Count == 0) throw new ArgumentException("There are no parts to put together.", nameof(parts));

        // The canvas holds every part, plus the root under the feet with a row or two to spare.
        int x0 = Math.Min(placed.Min(p => p.Left), (int)MathF.Floor(root.X) - 1), y0 = placed.Min(p => p.Top);
        int x1 = Math.Max(placed.Max(p => p.Left + p.Width), (int)MathF.Ceiling(root.X) + 1);
        int y1 = Math.Max(placed.Max(p => p.Top + p.Height), (int)MathF.Ceiling(root.Y) + 2);
        int canvasWidth = x1 - x0, canvasHeight = y1 - y0;

        // Each piece's own picture, with its parts drawn in slot order.
        var pieces = new Dictionary<string, Color[]>(StringComparer.Ordinal);
        var skins = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach ((Color[] pixels, int width, int height, int left, int top, string key, Color[] mask, bool onSkin) in placed)
        {
            if (!pieces.TryGetValue(key, out Color[] layer)) pieces[key] = layer = new Color[canvasWidth * canvasHeight];
            if (!marked)
            {
                Over(layer, canvasWidth, pixels, width, height, left - x0, top - y0);
                continue;
            }
            if (!skins.TryGetValue(key, out byte[] skin)) skins[key] = skin = new byte[canvasWidth * canvasHeight];
            if (onSkin) OverSkin(layer, skin, canvasWidth, pixels, width, height, left - x0, top - y0);
            else
            {
                Over(layer, canvasWidth, pixels, width, height, left - x0, top - y0);
                Covered(skin, canvasWidth, pixels, mask, width, height, left - x0, top - y0);
            }
        }
        var at0 = new Vector2(x0, y0);
        var jointAt = new Dictionary<string, Vector2>(StringComparer.Ordinal);
        for (int i = 0; i < skeleton.Count; i++)
            jointAt[skeleton.Names[i]] = morph.Move(joints[skeleton.Joints[i]], root) - at0;

        // Back to front: the cape, then the bones in draw order, each held item just under its hand.
        // A shield is the opposite: it's painted face-on, so it goes over the fist holding it.
        bool shield = inOrder.Any(HoldsShield);
        List<string> order = Order(skeleton, shield);
        order.Remove(SideFoot);
        var layers = new List<Layer>();
        var canvas = new Color[canvasWidth * canvasHeight];
        foreach (string key in order)
        {
            if (!pieces.TryGetValue(key, out Color[] layer)) continue;
            string bone = RidesOn(key);
            layers.Add(new Layer(key, bone, layer, jointAt[bone]));
            Over(canvas, canvasWidth, layer, canvasWidth, canvasHeight, 0, 0);
            // The near foot's side-on picture goes right after it in the order. It isn't on the whole picture.
            if (key == NearFoot && pieces.TryGetValue(FarFoot, out Color[] far) && jointAt.ContainsKey(FarFoot))
                layers.Add(new Layer(SideFoot, bone, Moved(far, canvasWidth, canvasHeight, jointAt[FarFoot], jointAt[NearFoot], SideFootScale), jointAt[bone]));
        }

        // The head box goes where the head ended up: on the neck after the morph, at the head's size.
        Vector2 neck = sockets[Sockets.Neck], neckAt = morph.Move(neck, root);
        float s = morph.HeadScale;
        float headLeft = neckAt.X + (head[0] - neck.X) * s - x0, headTop = neckAt.Y + (head[1] - neck.Y) * s - y0;
        var box = new Rectangle((int)MathF.Floor(headLeft), (int)MathF.Floor(headTop), (int)MathF.Ceiling(head[2] * s), (int)MathF.Ceiling(head[3] * s));
        box = Rectangle.Intersect(box, new Rectangle(0, 0, canvasWidth, canvasHeight));
        return new Result(canvas, canvasWidth, canvasHeight, root - at0, box, layers, jointAt);
    }

    /// <summary>Whether a part is a shield in the far hand, which goes over the fist holding it.</summary>
    public static bool HoldsShield(PartImage part) => part.Slot == PartSlot.Offhand && (part.HeldKind == "shield" || IsShield(part.Id));

    /// <summary>
    /// Every piece key back to front: the cape, then the bones in draw order, each held item just under
    /// its hand (a shield over it instead), and the near foot's side-on picture after its own.
    /// </summary>
    /// <param name="skeleton">The skeleton.</param>
    /// <param name="shield">Whether the far hand holds a shield.</param>
    public static List<string> Order(Skeleton skeleton, bool shield)
    {
        var order = new List<string> { Cape };
        foreach (string bone in skeleton.Draw)
        {
            if (bone == NearHand) order.Add(Weapon);
            if (bone == FarHand && !shield) order.Add(Offhand);
            order.Add(bone);
            if (bone == NearFoot) order.Add(SideFoot);
            if (bone == FarHand && shield) order.Add(Offhand);
        }
        return order;
    }

    /// <summary>Redraws a premultiplied picture around another point and scaled: what was at `from` ends up at `to`. Bilinear.</summary>
    private static Color[] Moved(Color[] pixels, int width, int height, Vector2 from, Vector2 to, float scale)
    {
        var moved = new Color[pixels.Length];
        for (int y = 0; y < height; y++)
        {
            float sy = from.Y + (y - to.Y) / scale;
            int y0 = (int)MathF.Floor(sy);
            if (y0 < 0 || y0 >= height - 1) continue;
            float fy = sy - y0;
            for (int x = 0; x < width; x++)
            {
                float sx = from.X + (x - to.X) / scale;
                int x0 = (int)MathF.Floor(sx);
                if (x0 < 0 || x0 >= width - 1) continue;
                float fx = sx - x0;
                Color a = pixels[y0 * width + x0], b = pixels[y0 * width + x0 + 1], c = pixels[(y0 + 1) * width + x0], d = pixels[(y0 + 1) * width + x0 + 1];
                if ((a.A | b.A | c.A | d.A) == 0) continue;
                float wa = (1f - fx) * (1f - fy), wb = fx * (1f - fy), wc = (1f - fx) * fy, wd = fx * fy;
                moved[y * width + x] = new Color(
                    (int)MathF.Round(a.R * wa + b.R * wb + c.R * wc + d.R * wd), (int)MathF.Round(a.G * wa + b.G * wb + c.G * wc + d.G * wd),
                    (int)MathF.Round(a.B * wa + b.B * wb + c.B * wc + d.B * wd), (int)MathF.Round(a.A * wa + b.A * wb + c.A * wc + d.A * wd));
            }
        }
        return moved;
    }

    /// <summary>Which piece a part goes into: its bone for body or armor pieces, the head for headwear, or the cape or held item's own.</summary>
    private static string KeyOf(PartImage part) => part.Bone ?? part.Slot switch
    {
        PartSlot.Cape => Cape,
        PartSlot.Weapon => Weapon,
        PartSlot.Offhand => Offhand,
        PartSlot.Head or PartSlot.Face or PartSlot.Facial or PartSlot.Helm or PartSlot.Marks => HeadBone,
        _ => Torso,
    };

    /// <summary>The bone a piece moves with.</summary>
    public static string RidesOn(string key) => key switch
    {
        Cape => Torso,
        Weapon => NearHand,
        Offhand => FarHand,
        SideFoot => NearFoot,
        _ => key,
    };

    /// <summary>
    /// Colors a part by its paint, keeping it premultiplied. Each pixel's skin is multiplied toward the
    /// ratio by how much of it is skin, then dyed in each channel by how much it's in that channel.
    /// Returns the part's own pixels if nothing changes.
    /// </summary>
    private static Color[] Painted(PartImage part, Paint paint)
    {
        bool skin = paint.SkinRatio != Vector3.One;
        Vector3? first = paint.First is Color f && part.Tones is { Length: 2 } && part.Tones[0] is not null ? f.ToVector3() : null;
        Vector3? second = paint.Second is Color g && part.Tones is { Length: 2 } && part.Tones[1] is not null ? g.ToVector3() : null;
        if (part.Mask is null || !skin && first is null && second is null) return part.Pixels;

        var painted = new Color[part.Pixels.Length];
        for (int i = 0; i < painted.Length; i++)
        {
            Color c = part.Pixels[i], m = part.Mask[i];
            if (c.A == 0 || m.R == 0 && (first is null || m.G == 0) && (second is null || m.B == 0))
            {
                painted[i] = c;
                continue;
            }
            float a = c.A / 255f;
            var v = new Vector3(c.R, c.G, c.B) / (255f * a);
            if (skin && m.R > 0) v *= Vector3.One + m.R / 255f * (paint.SkinRatio - Vector3.One);
            if (first is Vector3 one && m.G > 0) v = Vector3.Lerp(v, Dye(v, part.Tones[0].Value, one), m.G / 255f);
            if (second is Vector3 two && m.B > 0) v = Vector3.Lerp(v, Dye(v, part.Tones[1].Value, two), m.B / 255f);
            v = Vector3.Clamp(v, Vector3.Zero, Vector3.One) * a;
            painted[i] = new Color((int)MathF.Round(v.X * 255f), (int)MathF.Round(v.Y * 255f), (int)MathF.Round(v.Z * 255f), c.A);
        }
        return painted;
    }

    /// <summary>
    /// Dyes a color to a swatch. A pixel as bright as its channel's painted color becomes the swatch,
    /// darker ones darken the swatch by as much, lighter ones lighten it toward white, so the cel
    /// shading and lines still show. tools/import_parts.py's dye does the same for its previews.
    /// </summary>
    /// <param name="colour">The color, straight alpha, 0 to 1.</param>
    /// <param name="painted">The channel's painted color.</param>
    /// <param name="swatch">The swatch.</param>
    public static Vector3 Dye(Vector3 colour, Vector3 painted, Vector3 swatch)
    {
        float y = Luma(colour), reference = MathF.Max(Luma(painted), 0.02f);
        if (y <= reference) return swatch * (y / reference);
        return swatch + (Vector3.One - swatch) * ((y - reference) / MathF.Max(1e-3f, 1f - reference));
    }

    /// <summary>Brightness of a color, 0 to 1, used for dye shading.</summary>
    public static float Luma(Vector3 colour) => 0.299f * colour.X + 0.587f * colour.Y + 0.114f * colour.Z;

    /// <summary>Whether a far hand item is a shield, by id (same check as tools/weapon_alone.py). Its face points at us, so the fist goes behind it.</summary>
    public static bool IsShield(string id) => id is not null && (id.Contains("shield", StringComparison.Ordinal) || id.Contains("buckler", StringComparison.Ordinal));

    /// <summary>Prefix of skin mark ids: freckles, scars, soot, tattoos.</summary>
    private const string SkinMark = "skin-";

    /// <summary>Whether a part is a skin mark, which only shows over skin (not over an eye, brow, beard or the face outline).</summary>
    private static bool OnSkin(PartImage part) => part.Slot == PartSlot.Facial && part.Id.StartsWith(SkinMark, StringComparison.Ordinal);

    /// <summary>Updates how much of each pixel of a piece is skin after a part is drawn on it: the part's mask red, weighted by its alpha.</summary>
    private static void Covered(byte[] skin, int canvasWidth, Color[] pixels, Color[] mask, int width, int height, int left, int top)
    {
        for (int y = 0; y < height; y++)
        {
            int row = (top + y) * canvasWidth + left;
            for (int x = 0; x < width; x++)
            {
                int a = pixels[y * width + x].A;
                if (a == 0) continue;
                int own = mask is null ? 0 : mask[y * width + x].R;
                skin[row + x] = (byte)((skin[row + x] * (255 - a) + own * a + 127) / 255);
            }
        }
    }

    /// <summary>Draws a premultiplied picture over a piece, only where the piece is skin.</summary>
    private static void OverSkin(Color[] canvas, byte[] skin, int canvasWidth, Color[] pixels, int width, int height, int left, int top)
    {
        for (int y = 0; y < height; y++)
        {
            int row = (top + y) * canvasWidth + left;
            for (int x = 0; x < width; x++)
            {
                Color s = pixels[y * width + x];
                int k = skin[row + x];
                if (s.A == 0 || k == 0) continue;
                int r = (s.R * k + 127) / 255, g = (s.G * k + 127) / 255, b = (s.B * k + 127) / 255, a = (s.A * k + 127) / 255;
                Color d = canvas[row + x];
                int keep = 255 - a;
                canvas[row + x] = new Color(
                    Math.Min(255, r + (d.R * keep + 127) / 255),
                    Math.Min(255, g + (d.G * keep + 127) / 255),
                    Math.Min(255, b + (d.B * keep + 127) / 255),
                    Math.Min(255, a + (d.A * keep + 127) / 255));
            }
        }
    }

    /// <summary>Draws a premultiplied picture over a premultiplied canvas.</summary>
    private static void Over(Color[] canvas, int canvasWidth, Color[] pixels, int width, int height, int left, int top)
    {
        for (int y = 0; y < height; y++)
        {
            int row = (top + y) * canvasWidth + left;
            for (int x = 0; x < width; x++)
            {
                Color s = pixels[y * width + x];
                if (s.A == 0) continue;
                if (s.A == 255)
                {
                    canvas[row + x] = s;
                    continue;
                }
                Color d = canvas[row + x];
                int keep = 255 - s.A;
                canvas[row + x] = new Color(
                    Math.Min(255, s.R + (d.R * keep + 127) / 255),
                    Math.Min(255, s.G + (d.G * keep + 127) / 255),
                    Math.Min(255, s.B + (d.B * keep + 127) / 255),
                    Math.Min(255, s.A + (d.A * keep + 127) / 255));
            }
        }
    }
}
