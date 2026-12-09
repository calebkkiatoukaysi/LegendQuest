using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// Shared resources for the real-time HUD: fonts, combat art, the white pixel, and helpers for
/// drawing bars, outlined text, faces and times.
/// </summary>
/// <remarks>
/// Loaded once by the combat screen and passed to each component, so frames, hotbar and nameplates
/// all use the same sheets and fonts. HUD text also appears over the world, so small numbers
/// (timers, costs, stacks) get a full dark outline instead of the drop shadow used elsewhere. An
/// outline reads on both bright icons and grass.
/// </remarks>
public class HudKit
{
    /// <summary>Fonts: names and lines (Spectral Light 17), slot timers (Spectral Medium 18), and small numbers (Spectral Medium 12).</summary>
    public const string WordsFont = "spectral-detail";
    public const string TimerFont = "spectral-timer";
    public const string SmallFont = "spectral-small";

    /// <summary>Bar background and edge colors.</summary>
    public static readonly Color BarBack = new(44, 36, 92);
    public static readonly Color BarEdge = new(42, 22, 62);

    /// <summary>Bar fill colors: party health, enemy health, Focus, temp HP, and the damage lag.</summary>
    public static readonly Color PartyHealth = CombatStyle.PartyHealth;
    public static readonly Color FoeHealth = CombatStyle.FoeHealth;
    public static readonly Color Focus = new(78, 150, 240);
    public static readonly Color TempHp = new(168, 214, 255);
    public static readonly Color Lag = new(255, 214, 150);

    /// <summary>Edge colors for buffs and debuffs.</summary>
    public static readonly Color Good = new(110, 206, 104);
    public static readonly Color Bad = new(226, 72, 58);

    /// <summary>Outline thickness, in screen pixels.</summary>
    private const float OutlineReach = 1f;

    /// <summary>The older combat sheets (hud.png frames, pips and rings).</summary>
    public CombatArt Art { get; } = new();

    /// <summary>Real-time icons, sweep and glint.</summary>
    public HudIcons Icons { get; } = new();

    /// <summary>One white pixel.</summary>
    public Texture2D Pixel { get; private set; }

    /// <summary>Soft round glow texture.</summary>
    public Texture2D Glow { get; private set; }

    /// <summary>High-resolution target ellipse, drawn with linear sampling.</summary>
    public Texture2D TargetRing { get; private set; }

    /// <summary>Total HUD time in seconds (for pulses and flashes), and last frame's duration.</summary>
    public float Clock { get; private set; }
    public float Delta { get; private set; }

    /// <summary>The HUD fonts.</summary>
    public SpriteFont Words { get; private set; }
    public SpriteFont Timer { get; private set; }
    public SpriteFont Small { get; private set; }

    /// <summary>Loads the sheets, icon index, fonts and glow.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="device">The graphics device.</param>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, GraphicsDevice device, Texture2D pixel)
    {
        Art.LoadContent(content);
        Icons.LoadContent(content, device);
        Pixel = pixel;
        Glow = content.Load<Texture2D>("glow");
        TargetRing = content.Load<Texture2D>("target-ring");
        Words = content.Load<SpriteFont>(WordsFont);
        Timer = content.Load<SpriteFont>(TimerFont);
        Small = content.Load<SpriteFont>(SmallFont);
    }

    /// <summary>Advances the clock. Call once per frame, before drawing.</summary>
    public void Update(GameTime gameTime)
    {
        Delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Clock += Delta;
    }

    /// <summary>A value pulsing between `least` and 1, `rate` times per second, for flashing or breathing effects.</summary>
    /// <param name="rate">Pulses per second.</param>
    /// <param name="least">Minimum value.</param>
    public float Pulse(float rate, float least) => MathHelper.Lerp(least, 1f, 0.5f + 0.5f * MathF.Cos(Clock * rate * MathHelper.TwoPi));

    /// <summary>Formats a time for a timer: whole seconds from 3 up ("12"), tenths under 3 ("2.5"), minutes from 60 ("2m").</summary>
    /// <param name="seconds">Time, in seconds.</param>
    /// <param name="unit">Whether whole seconds get an "s" ("12s"), as the aura rows show them.</param>
    public static string Seconds(float seconds, bool unit = false)
    {
        if (seconds >= 60f) return ((int)MathF.Ceiling(seconds / 60f)).ToString(CultureInfo.InvariantCulture) + "m";
        if (seconds >= 3f) return ((int)MathF.Ceiling(seconds)).ToString(CultureInfo.InvariantCulture) + (unit ? "s" : string.Empty);
        return MathF.Max(0f, MathF.Ceiling(seconds * 10f) / 10f).ToString("0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>Draws a bar: dark background, fill up to a fraction, lit top row, and dark edge.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="area">Bar area including the edge, in screen pixels.</param>
    /// <param name="share">Fill amount, 0 to 1.</param>
    /// <param name="fill">Fill color.</param>
    /// <param name="alpha">Opacity.</param>
    public void Bar(SpriteBatch spriteBatch, Rectangle area, float share, Color fill, float alpha)
    {
        spriteBatch.Draw(Pixel, area, BarEdge * alpha);
        Rectangle inside = Inside(area);
        spriteBatch.Draw(Pixel, inside, BarBack * alpha);
        Fill(spriteBatch, inside, 0f, share, fill, alpha);
    }

    /// <summary>Fills part of a bar's inside between two fractions, with a lit top and shaded bottom.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="inside">The bar's inside, in screen pixels.</param>
    /// <param name="from">Start, 0 to 1.</param>
    /// <param name="to">End, 0 to 1.</param>
    /// <param name="fill">Fill color.</param>
    /// <param name="alpha">Opacity.</param>
    public void Fill(SpriteBatch spriteBatch, Rectangle inside, float from, float to, Color fill, float alpha)
    {
        int left = inside.X + (int)MathF.Round(inside.Width * MathHelper.Clamp(from, 0f, 1f));
        int right = inside.X + (int)MathF.Round(inside.Width * MathHelper.Clamp(to, 0f, 1f));
        if (right <= left) return;
        var part = new Rectangle(left, inside.Y, right - left, inside.Height);
        spriteBatch.Draw(Pixel, part, fill * alpha);
        if (inside.Height >= 4)
        {
            spriteBatch.Draw(Pixel, new Rectangle(part.X, part.Y, part.Width, Math.Max(1, inside.Height / 4)), Color.Lerp(fill, Color.White, 0.35f) * alpha);
            spriteBatch.Draw(Pixel, new Rectangle(part.X, part.Bottom - 1, part.Width, 1), Color.Lerp(fill, Color.Black, 0.35f) * alpha);
        }
    }

    /// <summary>A bar's inside: one pixel in from its edge.</summary>
    public static Rectangle Inside(Rectangle area) => new(area.X + 1, area.Y + 1, area.Width - 2, area.Height - 2);

    /// <summary>Draws a border of the given thickness just inside a box.</summary>
    public void Edge(SpriteBatch spriteBatch, Rectangle area, int thickness, Color colour)
    {
        spriteBatch.Draw(Pixel, new Rectangle(area.Left, area.Top, area.Width, thickness), colour);
        spriteBatch.Draw(Pixel, new Rectangle(area.Left, area.Bottom - thickness, area.Width, thickness), colour);
        spriteBatch.Draw(Pixel, new Rectangle(area.Left, area.Top + thickness, thickness, area.Height - thickness * 2), colour);
        spriteBatch.Draw(Pixel, new Rectangle(area.Right - thickness, area.Top + thickness, thickness, area.Height - thickness * 2), colour);
    }

    /// <summary>Draws text with a dark outline all around it.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="font">The font.</param>
    /// <param name="text">The text.</param>
    /// <param name="at">Anchor point, in screen pixels.</param>
    /// <param name="colour">Text color, with any fade applied.</param>
    /// <param name="alpha">Outline opacity.</param>
    /// <param name="align">Horizontal anchor: 0 left, 0.5 center, 1 right. Vertical anchor is the top unless middle is set.</param>
    /// <param name="middle">Whether the anchor is the line's vertical middle instead of its top.</param>
    public static void Outlined(SpriteBatch spriteBatch, SpriteFont font, string text, Vector2 at, Color colour, float alpha, float align = 0f, bool middle = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        Vector2 size = font.MeasureString(text);
        var position = new Vector2(MathF.Round(at.X - size.X * align), MathF.Round(at.Y - (middle ? font.LineSpacing / 2f : 0f)));
        Color outline = new Color(30, 14, 50) * (0.85f * alpha);
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (dx != 0 || dy != 0)
                    spriteBatch.DrawString(font, text, position + new Vector2(dx, dy) * OutlineReach, outline);
        spriteBatch.DrawString(font, text, position, colour);
    }

    /// <summary>Draws a face into a well: the bust from their sheet, or their imported portrait. Darker if down or out.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="portrait">Face source.</param>
    /// <param name="well">The well, in screen pixels.</param>
    /// <param name="tint">Tint color.</param>
    public static void Face(SpriteBatch spriteBatch, PortraitView portrait, Rectangle well, Color tint)
    {
        if (portrait is null) return;
        if (Characters.PlayerPortraits.CastBust(portrait.Id, well.Size) is Texture2D cast) spriteBatch.Draw(cast, well, tint);
        else if (portrait.Art is not null) spriteBatch.Draw(portrait.Art.Portrait(well.Size), well, tint);
        else if (portrait.Sheet is not null) spriteBatch.Draw(portrait.Sheet, well, CombatArt.FaceOf(portrait.Shape, portrait.Sheet), tint);
    }

    /// <summary>Face tint: white normally, grey when down, dark when out of the fight.</summary>
    /// <param name="down">Whether they're down.</param>
    /// <param name="out">Whether they're out of the fight.</param>
    public static Color FaceTint(bool down, bool @out) => @out ? new Color(70, 70, 80) : down ? new Color(140, 130, 140) : Color.White;
}
