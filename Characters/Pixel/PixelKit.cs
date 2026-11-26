using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The pixel kit: the characters' parts as native pixel art, drawn on the art-pixel grid by
/// tools/pixel/kit (docs/pixel-kit.md) rather than converted from the paintings. The pixel look
/// puts a figure together from these wherever a part has them, and from the converted painting
/// (PixelArt.Convert) for whatever doesn't yet.
/// </summary>
/// <remarks>
/// <para>
/// A part is drawn once for each build it's worn on: a base and a Morph rounded to the steps the
/// creation screen moves in (BuildKey), since pixel art can't be stretched. What's on the head is
/// drawn for a head size and what's held for a hand size instead. Every piece of every part of a
/// build is on one grid about the same joints, so any armour, helm and weapon line up in any pose.
/// </para>
/// <para>
/// A pixel is "this material, this tone". A material is a ramp of eight colours (line, deep,
/// shadow, base, light, shine, and the outline beside its dark and its lit tones), and may have a
/// role: skin, hair, eyes, or a dye channel (base, trim). Colouring a figure swaps a whole ramp for
/// the swatch picked (palette.json has one for every swatch, in each material's style), so a dye is
/// exact and nothing drifts.
/// </para>
/// <para>
/// The packs (Content/Characters/Kit/*.kit) are read once as the game starts: the six bytes
/// "LQKIT1", a length and that much JSON (each part's slot, anchor, materials and, for each
/// variant, where each piece's pixels are and where it goes), then a length and the pixels,
/// deflated. tools/pixel/kit/build.py writes them and says the same.
/// </para>
/// </remarks>
public static class PixelKit
{
    /// <summary>Where the packs are, under Content.</summary>
    public const string Folder = "Characters/Kit";

    /// <summary>The steps a build's height and width are rounded to, in hundredths: the creation screen's own. tools/pixel/kit/rig.py's snap does the same sum.</summary>
    public const int HeightStep = 2, WidthStep = 4;

    /// <summary>The tones of a ramp, in order.</summary>
    private const int Line = 0, Light = 4, Outline = 6, Rim = 7, Tones = 8;

    /// <summary>The bits of a pack's pixel: its tone plus one, its material, and whether it's kept through the poser's tidying.</summary>
    private const int ToneBits = 7, MaterialShift = 3, MaterialBits = 15, KeepBit = 128;

    /// <summary>One of a part's materials: its ramp as drawn, its role (skin, hair, eyes, base, trim) or null, and its style, which picks the dye's ramp.</summary>
    private sealed record Material(Color[] Ramp, string Role, string Style);

    /// <summary>Where one piece of a part is in its pack's pixels, its size, and where its top left goes from its part's anchor, in art pixels.</summary>
    private readonly record struct Cut(int Offset, int Width, int Height, int Left, int Top);

    /// <summary>A part: its slot, the anchor its pieces are placed from, whether it's a shield (drawn over its fist), its materials, its pack's pixels, and its pieces for each variant.</summary>
    private sealed record Part(string Id, PartSlot Slot, string Anchor, bool Shield, Material[] Materials, byte[] Pixels, Dictionary<string, Dictionary<string, Cut>> Variants);

    /// <summary>A build's skeleton on the art-pixel grid: each bone's joint and each anchor, in art pixels from the feet.</summary>
    private sealed record Figure(Dictionary<string, Vector2> Joints, Dictionary<string, Point> Anchors);

    private static readonly Dictionary<string, Part> Parts = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Figure> Figures = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Dictionary<uint, Color[]>> Swatch = new(StringComparer.Ordinal);

    /// <summary>Whether there's a kit at all.</summary>
    public static bool Ready => Figures.Count > 0;

    /// <summary>How many parts the kit has, for the checks.</summary>
    public static int Count => Parts.Count;

    /// <summary>Reads the packs and the palette in the built game. With none, the pixel look converts the paintings as it did.</summary>
    /// <remarks>Throws on a pack it can't read, naming it, so a bad build of the kit stops the game as it starts.</remarks>
    public static void LoadAll()
    {
        Parts.Clear();
        Figures.Clear();
        Swatch.Clear();
        string folder = Path.Combine(AppContext.BaseDirectory, "Content", Folder);
        if (!Directory.Exists(folder)) return;
        string palette = Path.Combine(folder, "palette.json");
        if (!File.Exists(palette)) return;
        try
        {
            ReadPalette(palette);
            string[] packs = Directory.GetFiles(folder, "*.kit");
            Array.Sort(packs, StringComparer.Ordinal);
            foreach (string pack in packs) ReadPack(pack);
            if (Problem() is string problem) throw new InvalidDataException(problem + ".");
        }
        catch (Exception unreadable) when (unreadable is JsonException or InvalidDataException or KeyNotFoundException or FormatException or EndOfStreamException)
        {
            throw new InvalidOperationException($"Content/{Folder} isn't readable: {unreadable.Message} Run python -m tools.pixel.kit.build.", unreadable);
        }
    }

    /// <summary>What's wrong with the kit as it was read, or null: a part in no slot, a piece off its pack's pixels, a pixel of a material its part hasn't.</summary>
    public static string Problem()
    {
        foreach (Part part in Parts.Values)
        {
            if (part.Materials.Length == 0) return $"{part.Id} has no materials";
            foreach ((string variant, Dictionary<string, Cut> pieces) in part.Variants)
            {
                foreach ((string key, Cut cut) in pieces)
                {
                    if (cut.Width <= 0 || cut.Height <= 0 || cut.Offset < 0 || cut.Offset + cut.Width * cut.Height > part.Pixels.Length)
                        return $"{part.Id}'s {key} for {variant} is off its pack's pixels";
                    for (int i = 0; i < cut.Width * cut.Height; i++)
                    {
                        byte pixel = part.Pixels[cut.Offset + i];
                        if (pixel == 0) continue;
                        int tone = (pixel & ToneBits) - 1;
                        if (tone < 0 || tone > 5 || ((pixel >> MaterialShift) & MaterialBits) >= part.Materials.Length)
                            return $"{part.Id}'s {key} for {variant} has a pixel that isn't a tone of one of its materials";
                    }
                }
            }
            if (part.Slot == PartSlot.Body)
                foreach (string variant in part.Variants.Keys)
                    if (!Figures.ContainsKey(variant)) return $"{part.Id} is drawn for {variant}, which has no joints";
        }
        return null;
    }

    private static void ReadPalette(string path)
    {
        using JsonDocument file = JsonDocument.Parse(File.ReadAllText(path));
        foreach (string role in new[] { "skin", "hair", "eyes" })
            Swatch[role] = Ramps(file.RootElement.GetProperty(role));
        foreach (JsonProperty style in file.RootElement.GetProperty("dye").EnumerateObject())
            Swatch["dye:" + style.Name] = Ramps(style.Value);
    }

    private static Dictionary<uint, Color[]> Ramps(JsonElement table)
    {
        var ramps = new Dictionary<uint, Color[]>();
        foreach (JsonProperty swatch in table.EnumerateObject())
            ramps[uint.Parse(swatch.Name, NumberStyles.HexNumber, CultureInfo.InvariantCulture)] = Ramp(swatch.Value);
        return ramps;
    }

    private static Color[] Ramp(JsonElement tones)
    {
        var ramp = new Color[Tones];
        int i = 0;
        foreach (JsonElement tone in tones.EnumerateArray())
        {
            if (i >= Tones) break;
            uint rgb = uint.Parse(tone.GetString().TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            ramp[i++] = new Color((int)(rgb >> 16 & 255), (int)(rgb >> 8 & 255), (int)(rgb & 255));
        }
        if (i != Tones) throw new InvalidDataException("a ramp hasn't eight tones.");
        return ramp;
    }

    private static void ReadPack(string path)
    {
        string name = Path.GetFileName(path);
        using FileStream file = File.OpenRead(path);
        using var reader = new BinaryReader(file);
        byte[] magic = reader.ReadBytes(6);
        if (magic.Length != 6 || magic[0] != 'L' || magic[1] != 'Q' || magic[2] != 'K' || magic[3] != 'I' || magic[4] != 'T' || magic[5] != '1')
            throw new InvalidDataException($"{name} isn't a kit pack.");
        byte[] header = reader.ReadBytes(reader.ReadInt32());
        var pixels = new byte[reader.ReadInt32()];
        using (var inflate = new ZLibStream(file, CompressionMode.Decompress, leaveOpen: true))
            inflate.ReadExactly(pixels);

        using JsonDocument doc = JsonDocument.Parse(header);
        if (doc.RootElement.TryGetProperty("figures", out JsonElement figures))
        {
            foreach (JsonProperty figure in figures.EnumerateObject())
            {
                var joints = new Dictionary<string, Vector2>(StringComparer.Ordinal);
                foreach (JsonProperty joint in figure.Value.GetProperty("joints").EnumerateObject())
                    joints[joint.Name] = new Vector2(joint.Value[0].GetSingle(), joint.Value[1].GetSingle());
                var anchors = new Dictionary<string, Point>(StringComparer.Ordinal) { ["feet"] = Point.Zero };
                foreach (JsonProperty anchor in figure.Value.GetProperty("anchors").EnumerateObject())
                    anchors[anchor.Name] = new Point(anchor.Value[0].GetInt32(), anchor.Value[1].GetInt32());
                Figures[figure.Name] = new Figure(joints, anchors);
            }
        }
        foreach (JsonProperty entry in doc.RootElement.GetProperty("parts").EnumerateObject())
        {
            if (!Sockets.TryParse(entry.Value.GetProperty("slot").GetString(), out PartSlot slot))
                throw new InvalidDataException($"{name}'s {entry.Name} is in no slot the game has.");
            var materials = new List<Material>();
            foreach (JsonElement material in entry.Value.GetProperty("materials").EnumerateArray())
                materials.Add(new Material(Ramp(material.GetProperty("ramp")), material.GetProperty("role").GetString(), material.GetProperty("style").GetString()));
            var variants = new Dictionary<string, Dictionary<string, Cut>>(StringComparer.Ordinal);
            foreach (JsonProperty variant in entry.Value.GetProperty("variants").EnumerateObject())
            {
                var pieces = new Dictionary<string, Cut>(StringComparer.Ordinal);
                foreach (JsonProperty piece in variant.Value.EnumerateObject())
                    pieces[piece.Name] = new Cut(piece.Value[0].GetInt32(), piece.Value[1].GetInt32(), piece.Value[2].GetInt32(), piece.Value[3].GetInt32(), piece.Value[4].GetInt32());
                variants[variant.Name] = pieces;
            }
            Parts[entry.Name] = new Part(entry.Name, slot, entry.Value.GetProperty("anchor").GetString(), entry.Value.GetProperty("shield").GetBoolean(), materials.ToArray(), pixels, variants);
        }
    }

    /// <summary>A morph rounded to the build steps: what a figure in the pixel look is drawn as.</summary>
    /// <param name="morph">The morph.</param>
    public static Morph Snap(Morph morph)
    {
        (int height, int width) = Steps(morph);
        return new Morph(height / 100f, width / 100f);
    }

    private static (int Height, int Width) Steps(Morph morph)
    {
        int height = (int)MathF.Round(morph.Height * 100f), width = (int)MathF.Round(morph.Width * 100f);
        return ((height + HeightStep / 2) / HeightStep * HeightStep, (width + WidthStep / 2) / WidthStep * WidthStep);
    }

    /// <summary>The three names a part's variant for a build can go by: the build itself, its head size on its base, and its hand size.</summary>
    private static (string Build, string Head, string Held) Keys(string onBase, Morph morph)
    {
        (int height, int width) = Steps(morph);
        string letter = onBase == "base-female" ? "f" : "m";
        string size = height >= 92 ? "a" : height >= 82 ? "b" : height >= 72 ? "c" : "d";
        return (string.Create(CultureInfo.InvariantCulture, $"{letter}/{height:000}x{width:000}"), letter + "/" + size, size);
    }

    /// <summary>Whether the kit has a part at all, in any variant.</summary>
    /// <param name="id">The part's id.</param>
    public static bool Has(string id) => id is not null && Parts.ContainsKey(id);

    /// <summary>Whether the kit has a part drawn for a base and a morph.</summary>
    /// <param name="id">The part's id.</param>
    /// <param name="onBase">The base.</param>
    /// <param name="morph">The morph.</param>
    public static bool Has(string id, string onBase, Morph morph) => id is not null && Parts.TryGetValue(id, out Part part) && Pieces(part, Keys(onBase, morph)) is not null;

    /// <summary>Whether the kit's part is a shield, which is drawn over the fist that holds it.</summary>
    /// <param name="id">The part's id.</param>
    public static bool IsShield(string id) => id is not null && Parts.TryGetValue(id, out Part part) && part.Shield;

    private static Dictionary<string, Cut> Pieces(Part part, (string Build, string Head, string Held) keys) =>
        part.Variants.TryGetValue(keys.Build, out Dictionary<string, Cut> pieces) || part.Variants.TryGetValue(keys.Head, out pieces) || part.Variants.TryGetValue(keys.Held, out pieces) ? pieces : null;

    /// <summary>One layer of a piece being put together: a part's cut of it and where it goes, or the converted painting's.</summary>
    private readonly record struct Lay(Part Part, Cut Cut, Point At, Color[][] Ramps, bool OnSkin);

    /// <summary>
    /// A figure put together from the kit: the parts named, each in its build's variant, coloured,
    /// with the converted painting of whatever the kit hasn't laid over them piece by piece. Null if
    /// the kit hasn't this build's joints (no body drawn for it).
    /// </summary>
    /// <param name="onBase">The base.</param>
    /// <param name="morph">The figure's morph; it's drawn on the build nearest it.</param>
    /// <param name="ids">The parts to draw from the kit; any it hasn't for this build are left out.</param>
    /// <param name="tints">The colours picked.</param>
    /// <param name="converted">The rest of the figure, converted from the painting, on the same build; or null for none.</param>
    /// <param name="skeleton">The skeleton, for the order the pieces are drawn in.</param>
    /// <param name="paintedShield">Whether what the converted painting holds in the far hand is a shield.</param>
    public static PixelRig Assemble(string onBase, Morph morph, IEnumerable<string> ids, Tints tints, PixelRig converted, Skeleton skeleton, bool paintedShield)
    {
        (string Build, string Head, string Held) keys = Keys(onBase, morph);
        if (!Figures.TryGetValue(keys.Build, out Figure figure)) return null;

        // Each piece's layers, in slot order.
        var lays = new Dictionary<string, List<Lay>>(StringComparer.Ordinal);
        var worn = new List<Part>();
        foreach (string id in ids)
            if (id is not null && Parts.TryGetValue(id, out Part part) && Pieces(part, keys) is not null) worn.Add(part);
        worn.Sort((a, b) => a.Slot.CompareTo(b.Slot));
        bool shield = false;
        foreach (Part part in worn)
        {
            Point anchor = figure.Anchors.GetValueOrDefault(part.Anchor);
            Color[][] ramps = Coloured(part, tints);
            bool onSkin = part.Slot == PartSlot.Facial && part.Id.StartsWith("skin-", StringComparison.Ordinal);
            foreach ((string key, Cut cut) in Pieces(part, keys))
            {
                if (!lays.TryGetValue(key, out List<Lay> list)) lays[key] = list = new List<Lay>();
                list.Add(new Lay(part, cut, new Point(anchor.X + cut.Left, anchor.Y + cut.Top), ramps, onSkin));
            }
            shield |= part.Slot == PartSlot.Offhand && part.Shield;
        }
        if (converted is not null && converted.Pieces.ContainsKey(RigComposer.Offhand) && !lays.ContainsKey(RigComposer.Offhand)) shield = paintedShield;

        var palette = new PaletteMaker();
        int[] remap = converted is null ? null : palette.Take(converted);
        var pieces = new Dictionary<string, PixelPiece>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (string key in RigComposer.Order(skeleton, shield))
        {
            lays.TryGetValue(key, out List<Lay> own);
            PixelPiece painted = null;
            converted?.Pieces.TryGetValue(key, out painted);
            if (own is null && painted is null) continue;
            pieces[key] = Piece(own, painted, remap, palette);
            order.Add(key);
        }
        if (pieces.Count == 0) return null;

        Vector2? hang = null;
        if (pieces.TryGetValue(RigComposer.Cape, out PixelPiece cape))
            hang = new Vector2(cape.Left + cape.Width / 2f, cape.Top) / PixelRig.Sub;
        return new PixelRig(palette.Colours.ToArray(), palette.Outlines.ToArray(), palette.Shades.ToArray(), pieces)
        {
            Joints = figure.Joints,
            Order = order,
            CapeHang = hang,
        };
    }

    /// <summary>One piece put together on the sub-cell grid: the kit's layers in slot order, each art pixel a block of sub-cells, then the converted painting's over them.</summary>
    private static PixelPiece Piece(List<Lay> own, PixelPiece painted, int[] remap, PaletteMaker palette)
    {
        const int sub = PixelRig.Sub;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        if (own is not null)
        {
            foreach (Lay lay in own)
            {
                x0 = Math.Min(x0, lay.At.X * sub);
                y0 = Math.Min(y0, lay.At.Y * sub);
                x1 = Math.Max(x1, (lay.At.X + lay.Cut.Width) * sub);
                y1 = Math.Max(y1, (lay.At.Y + lay.Cut.Height) * sub);
            }
        }
        if (painted is not null)
        {
            x0 = Math.Min(x0, painted.Left);
            y0 = Math.Min(y0, painted.Top);
            x1 = Math.Max(x1, painted.Left + painted.Width);
            y1 = Math.Max(y1, painted.Top + painted.Height);
        }
        int width = x1 - x0, height = y1 - y0;
        var cells = new byte[width * height];
        bool[] skin = null;
        if (own is not null)
        {
            foreach (Lay lay in own)
            {
                if (lay.OnSkin && skin is null) continue;
                skin ??= new bool[width * height];
                Part part = lay.Part;
                for (int y = 0; y < lay.Cut.Height; y++)
                {
                    for (int x = 0; x < lay.Cut.Width; x++)
                    {
                        byte pixel = part.Pixels[lay.Cut.Offset + y * lay.Cut.Width + x];
                        if (pixel == 0) continue;
                        int material = (pixel >> MaterialShift) & MaterialBits, tone = (pixel & ToneBits) - 1;
                        int left = lay.At.X * sub - x0 + x * sub, top = lay.At.Y * sub - y0 + y * sub;
                        // A mark on the skin (freckles, a scar) shows only where what's under it is skin.
                        if (lay.OnSkin && !skin[top * width + left]) continue;
                        Color[] ramp = lay.Ramps[material];
                        byte cell = (byte)palette.Number(ramp[tone], tone >= Light ? ramp[Rim] : ramp[Outline], ramp[Line]);
                        if ((pixel & KeepBit) != 0) cell |= PixelRig.Feature;
                        bool isSkin = part.Materials[material].Role == "skin";
                        for (int dy = 0; dy < sub; dy++)
                        {
                            int row = (top + dy) * width + left;
                            for (int dx = 0; dx < sub; dx++)
                            {
                                cells[row + dx] = cell;
                                skin[row + dx] = isSkin;
                            }
                        }
                    }
                }
            }
        }
        if (painted is not null)
        {
            for (int y = 0; y < painted.Height; y++)
            {
                int row = (painted.Top - y0 + y) * width + painted.Left - x0;
                for (int x = 0; x < painted.Width; x++)
                {
                    byte cell = painted.Cells[y * painted.Width + x];
                    if (cell == 0) continue;
                    cells[row + x] = (byte)(remap[cell & PixelRig.Number] | (cell & PixelRig.Feature));
                }
            }
        }
        return new PixelPiece(x0, y0, width, height, cells);
    }

    /// <summary>A part's ramps as this figure wears them: those with a role swapped for the swatch picked, the rest as drawn.</summary>
    private static Color[][] Coloured(Part part, Tints tints)
    {
        var ramps = new Color[part.Materials.Length][];
        bool hair = part.Slot == PartSlot.Helm && part.Id.StartsWith("hair-", StringComparison.Ordinal);
        // What's held is never dyed, like the painting's.
        bool dyed = part.Slot is PartSlot.Armor or PartSlot.Cape || part.Slot == PartSlot.Helm && !hair;
        for (int i = 0; i < ramps.Length; i++)
        {
            Material material = part.Materials[i];
            Color? picked = material.Role switch
            {
                "skin" => tints.Skin,
                "hair" => tints.Hair,
                "eyes" => tints.Eyes,
                "base" when dyed => tints.Base,
                "trim" when dyed => tints.Trim,
                _ => null,
            };
            string table = material.Role is "base" or "trim" ? "dye:" + material.Style : material.Role;
            ramps[i] = picked is Color colour && table is not null && (Swatch.TryGetValue(table, out Dictionary<uint, Color[]> swatches) || Swatch.TryGetValue("dye:cloth", out swatches))
                ? Nearest(swatches, colour) : material.Ramp;
        }
        return ramps;
    }

    /// <summary>The ramp for a colour: its own swatch's, or the nearest swatch's for a colour that isn't one.</summary>
    private static Color[] Nearest(Dictionary<uint, Color[]> swatches, Color colour)
    {
        if (swatches.TryGetValue((uint)(colour.R << 16 | colour.G << 8 | colour.B), out Color[] ramp)) return ramp;
        int best = int.MaxValue;
        foreach ((uint rgb, Color[] each) in swatches)
        {
            int dr = (int)(rgb >> 16 & 255) - colour.R, dg = (int)(rgb >> 8 & 255) - colour.G, db = (int)(rgb & 255) - colour.B;
            int far = dr * dr * 3 + dg * dg * 4 + db * db * 2;
            if (far < best)
            {
                best = far;
                ramp = each;
            }
        }
        return ramp;
    }

    /// <summary>A figure's palette as it's put together: each colour once, with the outline drawn beside it and the line drawn on it where another limb crosses.</summary>
    private sealed class PaletteMaker
    {
        private readonly Dictionary<(uint, uint), int> _numbers = new();

        public List<Color> Colours { get; } = new() { Color.Transparent };

        public List<Color> Outlines { get; } = new() { Color.Transparent };

        public List<Color> Shades { get; } = new() { Color.Transparent };

        /// <summary>The number of a colour with an outline, added if it's new. Past the most a figure can have, the nearest there is.</summary>
        public int Number(Color colour, Color outline, Color shade)
        {
            (uint, uint) key = (colour.PackedValue, outline.PackedValue);
            if (_numbers.TryGetValue(key, out int number)) return number;
            if (Colours.Count > PixelRig.Number)
            {
                int best = int.MaxValue;
                number = 1;
                for (int i = 1; i < Colours.Count; i++)
                {
                    Color c = Colours[i];
                    int far = (c.R - colour.R) * (c.R - colour.R) + (c.G - colour.G) * (c.G - colour.G) + (c.B - colour.B) * (c.B - colour.B);
                    if (far < best)
                    {
                        best = far;
                        number = i;
                    }
                }
                return _numbers[key] = number;
            }
            Colours.Add(colour);
            Outlines.Add(outline);
            Shades.Add(shade);
            return _numbers[key] = Colours.Count - 1;
        }

        /// <summary>Takes a converted figure's palette in, and gives each of its numbers' new number.</summary>
        public int[] Take(PixelRig rig)
        {
            var remap = new int[rig.Colours.Length];
            for (int i = 1; i < rig.Colours.Length; i++) remap[i] = Number(rig.Colours[i], rig.Outline[i], rig.Shade[i]);
            return remap;
        }
    }
}
