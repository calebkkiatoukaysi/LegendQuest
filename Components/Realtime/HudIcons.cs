using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The real-time HUD icons, looked up by id: class skills ("fighter-cleave"), hotbar actions
/// ("drink-potion", "soul-link-strike"), enemy telegraphs ("foe-hook-pull") and auras ("burning",
/// "hexed"). Also makes the textures for the hotbar's cooldown sweeps and glints.
/// </summary>
/// <remarks>
/// <para>
/// tools/generate_combat_art.py draws the icons onto Combat/skills.png and Combat/auras.png (24x24
/// cells) and writes Combat/icons.json with each sheet's ids in cell order. This reads that index,
/// so nothing depends on enum order and a new skill only needs its icon drawn.
/// </para>
/// <para>
/// The cooldown sweep is a texture of SweepFrames frames made once at load: frame k covers the last
/// k/SweepFrames of the circle, clockwise from 12 o'clock, cropped to the slot's square and
/// antialiased. A cooldown at 2.4 of 12 seconds is one frame drawn dark over the icon. 120 frames
/// is one step every 3 degrees, too fine to notice. The glint is a soft diagonal band in a strip
/// three wells wide; sliding a well-sized window along it moves the band across a slot.
/// </para>
/// </remarks>
public class HudIcons
{
    /// <summary>Path of the icon index in the content folder.</summary>
    public const string IndexPath = "Combat/icons.json";

    /// <summary>Expected format line in the index.</summary>
    private const string Format = "LegendQuest hud icons 1";

    /// <summary>Sweep frame size (a hotbar well on screen), and frame count.</summary>
    public const int SweepSize = 48;
    public const int SweepFrames = 120;
    private const int SweepColumns = 12;

    /// <summary>Samples per side for antialiasing each sweep pixel.</summary>
    private const int SweepSamples = 4;

    /// <summary>Glint band width in pixels, and its slant.</summary>
    private const float GlintWidth = 7f;
    private const float GlintLean = 0.6f;

    /// <summary>Icons to use for an id with no icon: buff or debuff.</summary>
    public const string BuffFallback = "buff";
    public const string DebuffFallback = "debuff";

    private readonly Dictionary<string, (Texture2D Sheet, Rectangle Source)> _icons = new(StringComparer.Ordinal);
    private readonly HashSet<string> _passives = new(StringComparer.Ordinal);
    private readonly List<string> _ids = new();

    /// <summary>Icon size, in art pixels.</summary>
    public int Size { get; private set; } = 24;

    /// <summary>Every icon id, in sheet order.</summary>
    public IReadOnlyList<string> Ids => _ids;

    /// <summary>The cooldown sweep frames.</summary>
    public Texture2D Sweep { get; private set; }

    /// <summary>The glint strip: three wells wide, with the band in the middle.</summary>
    public Texture2D Glint { get; private set; }

    /// <summary>Loads the index and its sheets, and makes the sweep and glint textures.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="device">The graphics device, for the generated textures.</param>
    /// <exception cref="InvalidOperationException">If the index can't be read, or a sheet is too small for its icons.</exception>
    public void LoadContent(ContentManager content, GraphicsDevice device)
    {
        IconsFile file;
        using (Stream stream = TitleContainer.OpenStream(Path.Combine(content.RootDirectory, IndexPath)))
        {
            try
            {
                file = JsonSerializer.Deserialize<IconsFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (JsonException unreadable)
            {
                throw new InvalidOperationException($"Content/{IndexPath} isn't readable: {unreadable.Message}", unreadable);
            }
        }
        if (file?.Format != Format)
            throw new InvalidOperationException($"Content/{IndexPath} says it's \"{file?.Format}\", not \"{Format}\". Run tools/generate_combat_art.py.");

        Size = file.Size;
        foreach (IconsFile.SheetEntry entry in file.Sheets)
        {
            var sheet = content.Load<Texture2D>(entry.Asset);
            int rows = (entry.Icons.Length + file.Columns - 1) / file.Columns;
            if (sheet.Width < file.Columns * Size || sheet.Height < rows * Size)
                throw new InvalidOperationException($"{entry.Asset}.png is {sheet.Width}x{sheet.Height}, too small for its {entry.Icons.Length} icons. Run tools/generate_combat_art.py.");
            for (int i = 0; i < entry.Icons.Length; i++)
            {
                var source = new Rectangle(i % file.Columns * Size, i / file.Columns * Size, Size, Size);
                if (!_icons.TryAdd(entry.Icons[i], (sheet, source)))
                    throw new InvalidOperationException($"Content/{IndexPath} has two icons called {entry.Icons[i]}.");
                _ids.Add(entry.Icons[i]);
            }
        }
        foreach (string passive in file.Passives ?? Array.Empty<string>()) _passives.Add(passive);

        Sweep = MakeSweep(device);
        Glint = MakeGlint(device);
    }

    /// <summary>Frees the sweep and glint. They're made here, so the content manager doesn't free them.</summary>
    public void Unload()
    {
        Sweep?.Dispose();
        Glint?.Dispose();
    }

    /// <summary>Whether there's an icon with this id.</summary>
    public bool Has(string id) => id is not null && _icons.ContainsKey(id);

    /// <summary>Whether an id is a passive skill (its icon has a gold rim).</summary>
    public bool IsPassive(string id) => id is not null && _passives.Contains(id);

    /// <summary>Draws an icon by id, or the fallback if there's none.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="id">Icon id.</param>
    /// <param name="at">Top left, in screen pixels.</param>
    /// <param name="scale">Draw scale: 1 in an aura row, 2 on the hotbar.</param>
    /// <param name="colour">Tint.</param>
    /// <param name="fallback">Icon to draw if id isn't found.</param>
    public void Draw(SpriteBatch spriteBatch, string id, Vector2 at, float scale, Color colour, string fallback = BuffFallback)
    {
        if (!_icons.TryGetValue(id ?? string.Empty, out (Texture2D Sheet, Rectangle Source) icon) && !_icons.TryGetValue(fallback ?? string.Empty, out icon))
            return;
        spriteBatch.Draw(icon.Sheet, at, icon.Source, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <summary>The sweep frame that covers a fraction of the circle, clockwise from 12 o'clock.</summary>
    /// <param name="remaining">Fraction still covered, 0 to 1.</param>
    /// <returns>Source rectangle on Sweep, or empty for none.</returns>
    public static Rectangle SweepFrame(float remaining)
    {
        int frame = (int)MathF.Ceiling(MathHelper.Clamp(remaining, 0f, 1f) * SweepFrames);
        if (frame <= 0) return Rectangle.Empty;
        int index = frame - 1;
        return new Rectangle(index % SweepColumns * SweepSize, index / SweepColumns * SweepSize, SweepSize, SweepSize);
    }

    /// <summary>Draws the cooldown sweep over a well, with a pale hand along its leading edge.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="pixel">One white pixel.</param>
    /// <param name="well">The well, in screen pixels.</param>
    /// <param name="remaining">Fraction still covered, 0 to 1.</param>
    /// <param name="veil">Sweep darkness.</param>
    /// <param name="hand">Hand brightness, or 0 for none.</param>
    public void DrawSweep(SpriteBatch spriteBatch, Texture2D pixel, Rectangle well, float remaining, float veil, float hand)
    {
        Rectangle frame = SweepFrame(remaining);
        if (frame.IsEmpty) return;
        spriteBatch.Draw(Sweep, well, frame, Palette.Plum * veil);
        if (hand <= 0f || remaining >= 1f) return;

        // The hand goes from the center out to the edge of the square, along the sweep's leading edge.
        float angle = (1f - remaining) * MathHelper.TwoPi - MathHelper.PiOver2;
        var centre = new Vector2(well.Center.X, well.Center.Y);
        var way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        float reach = well.Width / 2f / MathF.Max(MathF.Abs(way.X), MathF.Abs(way.Y));
        spriteBatch.Draw(pixel, centre, null, Color.White * hand, angle, new Vector2(0f, 0.5f), new Vector2(reach, 2f), SpriteEffects.None, 0f);
    }

    /// <summary>Makes the sweep frames: frame k covers the last k/SweepFrames of the circle, clockwise from 12 o'clock.</summary>
    private static Texture2D MakeSweep(GraphicsDevice device)
    {
        int rows = (SweepFrames + SweepColumns - 1) / SweepColumns;
        int width = SweepColumns * SweepSize, height = rows * SweepSize;
        var pixels = new Color[width * height];

        // Precompute each sample's angle as a fraction of the circle, clockwise from 12.
        int samples = SweepSamples * SweepSamples;
        var turns = new float[SweepSize * SweepSize * samples];
        float half = SweepSize / 2f;
        for (int y = 0; y < SweepSize; y++)
            for (int x = 0; x < SweepSize; x++)
                for (int s = 0; s < samples; s++)
                {
                    float sx = x + (s % SweepSamples + 0.5f) / SweepSamples - half;
                    float sy = y + (s / SweepSamples + 0.5f) / SweepSamples - half;
                    float turn = MathF.Atan2(sx, -sy) / MathHelper.TwoPi;
                    turns[(y * SweepSize + x) * samples + s] = turn < 0f ? turn + 1f : turn;
                }

        for (int frame = 0; frame < SweepFrames; frame++)
        {
            float from = 1f - (frame + 1f) / SweepFrames;
            int ox = frame % SweepColumns * SweepSize, oy = frame / SweepColumns * SweepSize;
            for (int y = 0; y < SweepSize; y++)
                for (int x = 0; x < SweepSize; x++)
                {
                    int covered = 0;
                    for (int s = 0; s < samples; s++)
                        if (turns[(y * SweepSize + x) * samples + s] >= from) covered++;
                    byte a = (byte)(255 * covered / samples);
                    pixels[(oy + y) * width + ox + x] = new Color(a, a, a, a);
                }
        }

        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Makes the glint strip: three wells wide, with a soft white diagonal band in the middle.</summary>
    private static Texture2D MakeGlint(GraphicsDevice device)
    {
        int width = SweepSize * 3, height = SweepSize;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float across = x - width / 2f + (y - height / 2f) * GlintLean;
                float a = MathF.Exp(-(across * across) / (GlintWidth * GlintWidth));
                byte v = (byte)(255 * a);
                pixels[y * width + x] = new Color(v, v, v, v);
            }
        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Combat/icons.json as written by tools/generate_combat_art.py.</summary>
    private sealed class IconsFile
    {
        public string Format { get; set; }
        public int Size { get; set; }
        public int Columns { get; set; }
        public SheetEntry[] Sheets { get; set; }
        public string[] Passives { get; set; }

        public sealed class SheetEntry
        {
            public string Asset { get; set; }
            public string[] Icons { get; set; }
        }
    }
}
