using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Story;

namespace LegendQuest.Components;

/// <summary>
/// A full-screen story painting with parallax sway between its layers, plus animated effects: rain,
/// lightning, water glints, a swinging lantern, and the two heroes as silhouettes with the
/// Soul-Bond mark glowing between them.
/// </summary>
/// <remarks>
/// Uses the title background's sway for any painting: the view drifts side to side on a slow sine,
/// and each layer moves by its depth, like the parallax tutorial's layers but without scrolling.
/// Layers are a bit wider than the screen so the edge never shows. The effects for each painting are
/// in Story/Paintings.cs, and they're all computed from the clock (raindrop positions, lightning
/// timing, glint spots), so nothing is random and nothing is stored per drop. The figures are made
/// from the heroes' baked sheets, standing facing away, turned into silhouettes once: dark, with a
/// hint of their own shading, and a rim light on edges facing the backlight.
/// </remarks>
public class PaintingSprite
{
    /// <summary>Screen pixels per art pixel. Same as the title screen.</summary>
    private const float Scale = 4f;

    /// <summary>Canvas size for every layer, in art pixels. Same as the title screen.</summary>
    private const int CanvasWidth = 416;
    private const int CanvasHeight = 277;

    /// <summary>How far the nearest layer sways each way (art pixels), and the sway period in seconds.</summary>
    private const float SwayReach = 6f;
    private const float SwaySeconds = 22f;

    /// <summary>weather.png cells: a white cell for the flash, then a near and a far raindrop. Must match WEATHER_CELL in tools/generate_paintings.py.</summary>
    private static readonly Point WeatherCell = new(8, 16);
    private static readonly Rectangle FlashCell = new(0, 0, 1, 1);
    private const int NearDrop = 1;
    private const int FarDrop = 2;

    /// <summary>Rain settings: one in NearEvery drops is near; fall speeds (art pixels/second, varied by RainSpread); slant per pixel down; opacity for each kind; and full sway, since it's in front.</summary>
    private const int NearEvery = 3;
    private const float NearSpeed = 300f;
    private const float FarSpeed = 190f;
    private const float RainSpread = 0.3f;
    private const float RainSlant = 0.25f;
    private const float NearRain = 0.8f;
    private const float FarRain = 0.45f;
    private const float RainDepth = 1f;
    private const int RainSeed = 61;

    /// <summary>bolts.png: bolts side by side, each starting at the middle of its top edge. Must match BOLT_CELL.</summary>
    private static readonly Point BoltCell = new(44, 92);
    private const int BoltFrames = 2;

    /// <summary>Lightning timing: the first strike soon after the painting shows, then a varying gap between ShortestGap and LongestGap.</summary>
    private const float FirstStrike = 1.5f;
    private const float ShortestGap = 5f;
    private const float LongestGap = 11f;
    private const int StrikeSeed = 41;

    /// <summary>Flash timing after a strike: full until FlashHold, DipStrength until FlashDip, SecondStrength until FlashSecond, then fades over FlashFade. The bolt shows during the full and second parts.</summary>
    private const float FlashHold = 0.06f;
    private const float FlashDip = 0.11f;
    private const float FlashSecond = 0.18f;
    private const float FlashFade = 0.6f;
    private const float DipStrength = 0.3f;
    private const float SecondStrength = 0.75f;

    /// <summary>Flash color and strength on the sky, and its strength on everything in front.</summary>
    private static readonly Color SkyFlash = new(196, 210, 255);
    private const float SkyFlashStrength = 0.5f;
    private const float FrontFlashStrength = 0.2f;

    /// <summary>glint.png: a speck, a plus and a small star. Must match GLINT_CELL. Each glint moves every GlintSeconds and is lit for the first GlintLit of that.</summary>
    private const int GlintCell = 5;
    private const int GlintFrames = 3;
    private const float GlintSeconds = 1.8f;
    private const float GlintLit = 0.4f;
    private const int GlintSeed = 23;

    /// <summary>sigil.png: the Soul-Bond glow, then its mark, each centered on its spot. Must match SIGIL_CELL. They pulse every SigilSeconds; the glow from SigilLow to full, the mark from MarkLow.</summary>
    private const int SigilCell = 24;
    private const float SigilSeconds = 2.4f;
    private const float SigilLow = 0.35f;
    private const float MarkLow = 0.7f;

    /// <summary>lantern.png: the lantern from swung left to swung right, each hanging from the middle of its top edge. Must match LANTERN_CELL and LANTERN_SWING. One full swing takes LanternSeconds.</summary>
    private static readonly Point LanternCell = new(16, 26);
    private const int LanternFrames = 5;
    private const float LanternSeconds = 2.8f;

    /// <summary>The standing-facing-away frame on a walking sheet (column 0, row 3), and its feet position.</summary>
    private static readonly Rectangle StandingAway = new(0, 144, 32, 48);
    private static readonly Vector2 Feet = new(16, 46);

    /// <summary>Silhouette settings: how much of the figure's own shading shows through, how directly an edge must face the light to get rim light, and the minimum rim strength.</summary>
    private const float Detail = 0.18f;
    private const float RimFrom = 0.25f;
    private const float RimLeast = 0.35f;

    /// <summary>The eight neighbors of a pixel, for finding silhouette edges.</summary>
    private static readonly Point[] Around = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(1, 1), new(-1, 1), new(1, -1), new(-1, -1) };

    private readonly Dictionary<string, List<(string Name, Texture2D Texture, float Depth)>> _loaded = new();
    private readonly Dictionary<string, Texture2D[]> _figures = new();
    private Texture2D _weather;
    private Texture2D _bolts;
    private Texture2D _glint;
    private Texture2D _sigil;
    private Texture2D _lantern;
    private float _clock;
    private float _lastStrike;
    private float _nextStrike = FirstStrike;
    private int _strikes;

    /// <summary>Loads the layers of the paintings asked for, and the effect sprites if there are any.</summary>
    /// <remarks>Only the ones a conversation shows, since loading all of them for every conversation stalled its opening.</remarks>
    /// <param name="content">Content manager. The layers unload with it.</param>
    /// <param name="ids">The painting ids to load.</param>
    public void LoadContent(ContentManager content, IEnumerable<string> ids)
    {
        foreach (string id in ids)
        {
            if (_loaded.ContainsKey(id)) continue;
            var layers = new List<(string, Texture2D, float)>();
            foreach ((string layer, float depth) in Paintings.Get(id).Layers)
            {
                string asset = $"Paintings/{id}-{layer}";
                Texture2D texture = content.Load<Texture2D>(asset);
                if (texture.Width != CanvasWidth || texture.Height != CanvasHeight)
                    throw new InvalidOperationException($"{asset} must be {CanvasWidth}x{CanvasHeight}, got {texture.Width}x{texture.Height}.");
                layers.Add((layer, texture, depth));
            }
            _loaded[id] = layers;
        }
        if (_loaded.Count == 0) return;
        _weather = content.Load<Texture2D>("Paintings/weather");
        _bolts = content.Load<Texture2D>("Paintings/bolts");
        _glint = content.Load<Texture2D>("Paintings/glint");
        _sigil = content.Load<Texture2D>("Paintings/sigil");
        _lantern = content.Load<Texture2D>("Paintings/lantern");
    }

    /// <summary>Makes the hero silhouettes for every painting that has them, from their baked sheets.</summary>
    /// <remarks>The silhouettes are kept until Unload. The sheets aren't kept, so the caller can dispose them.</remarks>
    /// <param name="you">The player's baked sheet.</param>
    /// <param name="soulBound">The Soul-Bound's baked sheet.</param>
    public void SetFigures(Texture2D you, Texture2D soulBound)
    {
        Unload();
        Texture2D[] sheets = { you, soulBound };
        foreach (string id in Paintings.All)
        {
            Painting painting = Paintings.Get(id);
            if (painting.Figures.Count == 0) continue;

            var figures = new Texture2D[sheets.Length];
            for (int i = 0; i < sheets.Length; i++) figures[i] = Silhouette(sheets[i], painting, painting.Figures[i]);
            _figures[id] = figures;
        }
    }

    /// <summary>Disposes the silhouettes. The layers belong to the content manager.</summary>
    public void Unload()
    {
        foreach (Texture2D[] figures in _figures.Values)
            foreach (Texture2D figure in figures) figure.Dispose();
        _figures.Clear();
    }

    /// <summary>Advances the clock and the lightning strikes.</summary>
    public void Update(GameTime gameTime)
    {
        _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        while (_clock >= _nextStrike)
        {
            _lastStrike = _nextStrike;
            _strikes++;
            _nextStrike += ShortestGap + Hash(_strikes, 0, StrikeSeed) * (LongestGap - ShortestGap);
        }
    }

    /// <summary>Draws a painting full screen: layers back to front with their effects, then rain and flash on top.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="id">Painting id.</param>
    /// <param name="alpha">Fade-in amount.</param>
    public void Draw(SpriteBatch spriteBatch, string id, float alpha)
    {
        if (!_loaded.TryGetValue(id, out var layers)) return;

        Painting painting = Paintings.Get(id);
        bool lightning = !painting.Lightning.IsEmpty;
        for (int i = 0; i < layers.Count; i++)
        {
            (string name, Texture2D texture, float depth) = layers[i];
            DrawArt(spriteBatch, texture, texture.Bounds, Vector2.Zero, depth, Color.White * alpha);
            if (i == 0 && lightning) DrawLightning(spriteBatch, painting, depth, alpha);
            if (name == painting.WaterLayer) DrawGlints(spriteBatch, painting, depth, alpha);
            if (name == painting.FiguresLayer) DrawFigures(spriteBatch, id, painting, depth, alpha);
            if (name == painting.LanternLayer) DrawLantern(spriteBatch, painting, depth, alpha);
            if (i == layers.Count - 1 && !painting.Motes.IsEmpty) DrawMotes(spriteBatch, painting, depth, alpha);
        }

        DrawRain(spriteBatch, painting, lightning, alpha);
        if (lightning) DrawFlash(spriteBatch, Color.White * (Flash() * FrontFlashStrength * alpha));
    }

    /// <summary>Draws the bolt (while it shows) and the sky flash behind the front layers.</summary>
    private void DrawLightning(SpriteBatch spriteBatch, Painting painting, float depth, float alpha)
    {
        if (_strikes == 0) return;

        float since = _clock - _lastStrike;
        if (since < FlashHold || since >= FlashDip && since < FlashSecond)
        {
            Rectangle zone = painting.Lightning;
            var top = new Vector2(zone.Left + Hash(_strikes, 1, StrikeSeed) * zone.Width - BoltCell.X / 2f, zone.Top);
            var source = new Rectangle(_strikes % BoltFrames * BoltCell.X, 0, BoltCell.X, BoltCell.Y);
            DrawArt(spriteBatch, _bolts, source, top, depth, Color.White * alpha);
        }
        DrawFlash(spriteBatch, SkyFlash * (Flash() * SkyFlashStrength * alpha));
    }

    /// <summary>Current flash brightness from the last strike, 0 to 1.</summary>
    private float Flash()
    {
        if (_strikes == 0) return 0f;

        float since = _clock - _lastStrike;
        if (since < FlashHold) return 1f;
        if (since < FlashDip) return DipStrength;
        if (since < FlashSecond) return SecondStrength;
        return SecondStrength * MathF.Max(0f, 1f - (since - FlashSecond) / FlashFade);
    }

    /// <summary>Fills the screen with a color, for the flash.</summary>
    private void DrawFlash(SpriteBatch spriteBatch, Color colour) =>
        spriteBatch.Draw(_weather, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), FlashCell, colour);

    /// <summary>Draws the rain. Each drop falls along a slanted line and wraps to the top. Slightly brighter during a flash.</summary>
    private void DrawRain(SpriteBatch spriteBatch, Painting painting, bool lightning, float alpha)
    {
        float travel = CanvasHeight + WeatherCell.Y;
        float flash = lightning ? Flash() : 0f;
        for (int i = 0; i < painting.Rain; i++)
        {
            bool near = i % NearEvery == 0;
            float speed = (near ? NearSpeed : FarSpeed) * (1f - RainSpread / 2f + RainSpread * Hash(i, 0, RainSeed));
            float y = (Hash(i, 1, RainSeed) * travel + speed * _clock) % travel - WeatherCell.Y;
            float x = Hash(i, 2, RainSeed) * (CanvasWidth + RainSlant * travel) - RainSlant * y;
            var source = new Rectangle((near ? NearDrop : FarDrop) * WeatherCell.X, 0, WeatherCell.X, WeatherCell.Y);
            float strength = MathF.Min(1f, (near ? NearRain : FarRain) * (1f + flash));
            DrawArt(spriteBatch, _weather, source, new Vector2(x, y), RainDepth, Color.White * (strength * alpha));
        }
    }

    /// <summary>Draws the water glints. Each appears in a new spot, grows to a star and fades.</summary>
    private void DrawGlints(SpriteBatch spriteBatch, Painting painting, float depth, float alpha)
    {
        Rectangle water = painting.Water;
        for (int i = 0; i < painting.Glints; i++)
        {
            float cycle = _clock / GlintSeconds + Hash(i, 0, GlintSeed);
            int round = (int)cycle;
            float lit = (cycle - round) / GlintLit;
            if (lit >= 1f) continue;

            float strength = MathF.Sin(lit * MathF.PI);
            int frame = Math.Min(GlintFrames - 1, (int)(strength * GlintFrames));
            var at = new Vector2(water.Left + Hash(i, round, GlintSeed + 1) * water.Width - GlintCell / 2,
                water.Top + Hash(i, round, GlintSeed + 2) * water.Height - GlintCell / 2);
            DrawArt(spriteBatch, _glint, new Rectangle(frame * GlintCell, 0, GlintCell, GlintCell), at, depth, painting.GlintColour * (strength * alpha));
        }
    }

    /// <summary>Rising points of light. Each stays aligned to the art pixel grid as the layer sways.</summary>
    private void DrawMotes(SpriteBatch spriteBatch, Painting painting, float depth, float alpha)
    {
        Rectangle area = painting.Motes;
        const int seed = 83;
        for (int i = 0; i < 14; i++)
        {
            float cycle = _clock / (1.8f + Hash(i, 0, seed)) + Hash(i, 1, seed);
            int turn = (int)cycle;
            float life = cycle - turn;
            float x = area.Left + Hash(i, turn, seed + 1) * (area.Width - 6)
                + 3 + 3 * MathF.Sin(life * MathHelper.TwoPi);
            float y = area.Bottom - life * area.Height;
            float glow = MathF.Sin(life * MathF.PI) * (0.4f + Hash(i, turn, seed + 2) * 0.4f);
            DrawArt(spriteBatch, _weather, FlashCell, new Vector2(x, y), depth, painting.MoteColour * (glow * alpha));
        }
    }

    /// <summary>Draws the hero silhouettes (if set) and the pulsing Soul-Bond mark between them.</summary>
    private void DrawFigures(SpriteBatch spriteBatch, string id, Painting painting, float depth, float alpha)
    {
        if (!_figures.TryGetValue(id, out Texture2D[] figures)) return;

        for (int i = 0; i < figures.Length; i++)
            DrawArt(spriteBatch, figures[i], figures[i].Bounds, painting.Figures[i] - Feet, depth, Color.White * alpha);

        if (painting.Sigil is not Vector2 sigil) return;
        float pulse = 0.5f + 0.5f * MathF.Sin(_clock / SigilSeconds * MathHelper.TwoPi);
        Vector2 corner = sigil - new Vector2(SigilCell / 2f);
        DrawArt(spriteBatch, _sigil, new Rectangle(0, 0, SigilCell, SigilCell), corner, depth, Color.White * ((SigilLow + (1f - SigilLow) * pulse) * alpha));
        DrawArt(spriteBatch, _sigil, new Rectangle(SigilCell, 0, SigilCell, SigilCell), corner, depth, Color.White * ((MarkLow + (1f - MarkLow) * pulse) * alpha));
    }

    /// <summary>Draws the swinging lantern.</summary>
    private void DrawLantern(SpriteBatch spriteBatch, Painting painting, float depth, float alpha)
    {
        if (painting.Lantern is not Vector2 hook) return;

        float swing = MathF.Sin(_clock / LanternSeconds * MathHelper.TwoPi);
        int frame = (int)MathF.Round((swing + 1f) / 2f * (LanternFrames - 1));
        var source = new Rectangle(frame * LanternCell.X, 0, LanternCell.X, LanternCell.Y);
        DrawArt(spriteBatch, _lantern, source, hook - new Vector2(LanternCell.X / 2, 0f), depth, Color.White * alpha);
    }

    /// <summary>Draws part of a texture with its top left at a canvas point, on a layer with the given sway depth.</summary>
    private void DrawArt(SpriteBatch spriteBatch, Texture2D texture, Rectangle source, Vector2 canvas, float depth, Color colour) =>
        spriteBatch.Draw(texture, ToScreen(canvas, depth), source, colour, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);

    /// <summary>Screen position of a canvas point right now, for a layer with the given sway depth.</summary>
    /// <remarks>Rounded to whole art pixels so nothing shimmers. The canvas center is the screen center.</remarks>
    private Vector2 ToScreen(Vector2 canvas, float depth)
    {
        float sway = MathF.Round(MathF.Sin(_clock / SwaySeconds * MathHelper.TwoPi) * SwayReach * depth);
        return new Vector2(
            LegendQuestGame.ScreenWidth / 2f + (MathF.Round(canvas.X) - CanvasWidth / 2f + sway) * Scale,
            LegendQuestGame.ScreenHeight / 2f + (MathF.Round(canvas.Y) - CanvasHeight / 2f) * Scale);
    }

    /// <summary>Makes a silhouette from the standing-facing-away frame: filled with the painting's shadow color (with a hint of the original shading), and edges facing the backlight get rim light, brighter the more directly they face it.</summary>
    private static Texture2D Silhouette(Texture2D sheet, Painting painting, Vector2 feet)
    {
        int width = StandingAway.Width, height = StandingAway.Height;
        var pixels = new Color[width * height];
        sheet.GetData(0, StandingAway, pixels, 0, pixels.Length);

        var shaded = new Color[pixels.Length];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = pixels[y * width + x];
                if (pixel.A == 0) continue;

                float light = (pixel.R * 0.3f + pixel.G * 0.59f + pixel.B * 0.11f) / 255f;
                Color shade = Color.Lerp(painting.Shadow, painting.Rim, light * Detail);

                Vector2 toLight = painting.Backlight - (feet + new Vector2(x, y) - Feet);
                if (toLight != Vector2.Zero) toLight.Normalize();
                float facing = 0f;
                foreach (Point step in Around)
                {
                    int nx = x + step.X, ny = y + step.Y;
                    bool open = nx < 0 || ny < 0 || nx >= width || ny >= height || pixels[ny * width + nx].A == 0;
                    if (open) facing = MathF.Max(facing, Vector2.Dot(Vector2.Normalize(step.ToVector2()), toLight));
                }
                if (facing > RimFrom)
                    shade = Color.Lerp(shade, painting.Rim, RimLeast + (1f - RimLeast) * (facing - RimFrom) / (1f - RimFrom));
                shaded[y * width + x] = shade;
            }
        }

        var silhouette = new Texture2D(sheet.GraphicsDevice, width, height);
        silhouette.SetData(shaded);
        return silhouette;
    }

    /// <summary>A repeatable 0..1 hash of three ints. Same as hash01 in tools/pixels.py.</summary>
    private static float Hash(int a, int b, int seed)
    {
        unchecked
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + seed * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
