using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Items;

namespace LegendQuest.Components;

/// <summary>
/// The end-of-fight panel: VICTORY with XP, gold and loot, or DEFEAT, and ENTER to continue.
/// </summary>
/// <remarks>
/// Shows over the dimmed map after the last hit plays, on the forms' panel at the forms' size. It
/// stays up for a minimum time so the click that won the fight doesn't also close it, and the ENTER
/// key cap lights up once it can be closed. Loot is drawn like the inventory, and it's already in
/// the bag by now. It animates in: the panel drops in, the heading pops over rotating rays, lines
/// come in one by one, loot pops in with a glint, and level-ups glow and twinkle.
/// </remarks>
public class CombatResult
{
    /// <summary>Panel width and inset, in screen pixels.</summary>
    private const int Width = 660;
    private const int Inset = 34;

    /// <summary>Fade-in time, and the minimum time before a key can close it, in seconds.</summary>
    private const float FadeInSeconds = 0.4f;
    private const float ReadySeconds = 0.7f;

    /// <summary>Heading scale relative to the title font.</summary>
    private const float HeadingScale = 0.62f;

    /// <summary>Gap between sections and between loot slots, in screen pixels.</summary>
    private const int PartGap = 16;
    private const int LootGap = 10;

    /// <summary>Loot slots per row.</summary>
    private const int LootPerRow = 7;

    /// <summary>How much the map behind is darkened.</summary>
    private const float Veil = 0.5f;

    /// <summary>The key that closes it, and how faint it is until it can.</summary>
    private static readonly KeyHint[] ContinueHints = { new("ENTER", "CONTINUE") };
    private const float WaitingDim = 0.45f;

    /// <summary>How far above its spot the panel starts (screen pixels), and how long the drop takes.</summary>
    private const float DropPixels = 48f, DropSeconds = 0.45f;

    /// <summary>When the heading pops in, and how long a pop takes, in seconds.</summary>
    private const float HeadingAt = 0.05f, PopSeconds = 0.3f;

    /// <summary>When the first line appears, the delay between lines, and how far each rises into place.</summary>
    private const float LinesAt = 0.15f, LineStagger = 0.07f, LineRise = 10f;

    /// <summary>Delay after the last line before loot starts, and the delay between loot items.</summary>
    private const float LootAfter = 0.02f, LootStagger = 0.04f;

    /// <summary>Number of rays behind the heading, and their length and width in screen pixels.</summary>
    private const int Rays = 12;
    private const float RayLength = 340f, RayWidth = 16f;

    private readonly ItemIcons _icons = new();
    private readonly List<(string Text, Color Colour)> _lines = new();
    private readonly List<(ItemDefinition Item, int Count)> _loot = new();
    private readonly KeyHints _hints = new();

    private SpriteFont _title;
    private SpriteFont _font;
    private Texture2D _pixel;
    private Texture2D _panel;
    private string _heading;
    private Color _headingColour;
    private float _clock;

    /// <summary>Whether the panel is up.</summary>
    public bool Showing { get; private set; }

    /// <summary>Whether it can be closed: up long enough and everything has animated in.</summary>
    public bool Ready => Showing && _clock >= MathF.Max(ReadySeconds, LootStart + _loot.Count * LootStagger + PopSeconds);

    /// <summary>Loads the fonts, the panel, the key cap and item icons.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the veil and rays (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _title = content.Load<SpriteFont>("spectral-title");
        _font = content.Load<SpriteFont>("spectral-ui");
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _icons.LoadContent(content);
        _hints.LoadContent(content);
        _pixel = pixel;
    }

    /// <summary>Shows the panel.</summary>
    /// <param name="heading">VICTORY or DEFEAT.</param>
    /// <param name="colour">Heading color.</param>
    /// <param name="lines">Lines under the heading with their colors, like XP and gold.</param>
    /// <param name="loot">Item ids added to the bag, one entry per item.</param>
    public void Show(string heading, Color colour, IEnumerable<(string Text, Color Colour)> lines, IEnumerable<string> loot)
    {
        _heading = heading;
        _headingColour = colour;
        _lines.Clear();
        _lines.AddRange(lines);
        _loot.Clear();
        foreach (string id in loot)
        {
            int at = _loot.FindIndex(each => each.Item.Id == id);
            if (at >= 0) _loot[at] = (_loot[at].Item, _loot[at].Count + 1);
            else _loot.Add((ItemCatalog.Get(id), 1));
        }
        _clock = 0f;
        Showing = true;
    }

    /// <summary>Hides the panel.</summary>
    public void Hide() => Showing = false;

    /// <summary>Advances the animation clock.</summary>
    public void Update(GameTime gameTime)
    {
        if (Showing) _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;
    }

    /// <summary>Draws the veil, panel, loot slots and icons, and the ENTER key cap. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, deferred batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawArt(SpriteBatch spriteBatch, float alpha)
    {
        if (!Showing) return;
        float shown = Shown(alpha);

        spriteBatch.Draw(_pixel, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), Palette.Veil * (Veil * shown));
        Rectangle panel = Panel();
        DrawRays(spriteBatch, panel, shown);
        HudPlate.Draw(spriteBatch, _panel, panel, shown, HudPlate.FormScale);
        DrawCelebrations(spriteBatch, panel, shown);
        _hints.DrawCaps(spriteBatch, ContinueHints, HintsAt(panel), shown * (Ready ? 1f : WaitingDim));

        for (int i = 0; i < _loot.Count; i++)
        {
            float pop = Pop(LootStart + i * LootStagger);
            if (pop <= 0f) continue;
            Rectangle slot = Scaled(LootSlot(i), pop);
            _icons.DrawWell(spriteBatch, slot, WellLook.Plain, shown * MathF.Min(1f, pop));
            _icons.DrawItem(spriteBatch, slot, _loot[i].Item, shown * MathF.Min(1f, pop));
            float glint = _clock - (LootStart + i * LootStagger + PopSeconds * 0.6f);
            if (glint is > 0f and < 0.3f) DrawTwinkle(spriteBatch, new Vector2(slot.Right - 8, slot.Top + 8), 14f * (1f - glint / 0.3f), Color.White * shown);
        }
    }

    /// <summary>When loot starts popping in, just after the last line.</summary>
    private float LootStart => LinesAt + _lines.Count * LineStagger + LootAfter;

    /// <summary>Pop progress for something starting at a given time: 0 before, overshoots 1 a bit, then settles.</summary>
    private float Pop(float at) => BackOut(MathHelper.Clamp((_clock - at) / PopSeconds, 0f, 1f));

    /// <summary>"Back" ease-out: overshoots 1 slightly and comes back.</summary>
    private static float BackOut(float t)
    {
        const float C1 = 1.70158f, C3 = C1 + 1f;
        if (t <= 0f) return 0f;
        float u = t - 1f;
        return 1f + C3 * u * u * u + C1 * u * u;
    }

    /// <summary>Scales a rectangle around its center.</summary>
    private static Rectangle Scaled(Rectangle r, float scale)
    {
        int w = (int)MathF.Round(r.Width * scale), h = (int)MathF.Round(r.Height * scale);
        return new Rectangle(r.Center.X - w / 2, r.Center.Y - h / 2, w, h);
    }

    /// <summary>Rotating rays in the heading color behind the top of the panel.</summary>
    private void DrawRays(SpriteBatch spriteBatch, Rectangle panel, float shown)
    {
        float swell = MathHelper.Clamp((_clock - HeadingAt) / PopSeconds, 0f, 1f);
        if (swell <= 0f) return;
        var centre = new Vector2(panel.Center.X, panel.Top + Inset + _title.LineSpacing * HeadingScale * 0.5f);
        for (int i = 0; i < Rays; i++)
        {
            float angle = _clock * 0.35f + i * MathHelper.TwoPi / Rays;
            float length = RayLength * swell * (i % 2 == 0 ? 1f : 0.7f);
            spriteBatch.Draw(_pixel, centre, null, _headingColour * (0.32f * shown), angle, new Vector2(0f, 0.5f), new Vector2(length, RayWidth), SpriteEffects.None, 0f);
        }
    }

    /// <summary>Glow and twinkles behind level-up and rank-up lines (lines in the heading color).</summary>
    private void DrawCelebrations(SpriteBatch spriteBatch, Rectangle panel, float shown)
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            if (_lines[i].Colour != Palette.Heading) continue;
            float since = _clock - (LinesAt + i * LineStagger);
            if (since <= 0f) continue;
            float y = LineTop(panel, i) + _font.LineSpacing / 2f;
            float width = _font.MeasureString(_lines[i].Text).X;
            float pulse = 0.5f + 0.5f * MathF.Sin(since * 4f);
            float grow = MathHelper.Clamp(since / 0.3f, 0f, 1f);
            var band = new Rectangle((int)(panel.Center.X - (width / 2f + 24f) * grow), (int)(y - _font.LineSpacing * 0.5f), (int)((width + 48f) * grow), _font.LineSpacing);
            spriteBatch.Draw(_pixel, band, Palette.Gold * ((0.16f + 0.14f * pulse) * shown));
            for (int side = -1; side <= 1; side += 2)
            {
                float twinkle = 0.5f + 0.5f * MathF.Sin(since * 6f + side * 1.7f);
                DrawTwinkle(spriteBatch, new Vector2(panel.Center.X + side * (width / 2f + 16f), y), (6f + 8f * twinkle) * grow, Palette.Gold * shown);
            }
        }
    }

    /// <summary>A four-point twinkle: two thin crossed bars and a small diamond.</summary>
    private void DrawTwinkle(SpriteBatch spriteBatch, Vector2 at, float size, Color colour)
    {
        if (size < 1f) return;
        spriteBatch.Draw(_pixel, at, null, colour, 0f, new Vector2(0.5f, 0.5f), new Vector2(size * 2f, 2f), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, at, null, colour, 0f, new Vector2(0.5f, 0.5f), new Vector2(2f, size * 2f), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, at, null, colour, MathHelper.PiOver4, new Vector2(0.5f, 0.5f), new Vector2(size * 0.45f, size * 0.45f), SpriteEffects.None, 0f);
    }

    /// <summary>Fade-in progress of a line, 0 to 1.</summary>
    private float LineShown(int index) => MathHelper.Clamp((_clock - (LinesAt + index * LineStagger)) / 0.25f, 0f, 1f);

    /// <summary>Y of a line's top as it rises into place.</summary>
    private float LineTop(Rectangle panel, int index)
    {
        float rise = 1f - LineShown(index);
        return panel.Top + Inset + _title.LineSpacing * HeadingScale + PartGap + index * _font.LineSpacing + LineRise * rise * rise;
    }

    /// <summary>Draws the heading, lines, loot counts and the continue prompt. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        if (!Showing) return;
        float shown = Shown(alpha);
        Rectangle panel = Panel();

        // The heading pops in from its center, overshooting a little.
        float pop = Pop(HeadingAt);
        if (pop > 0f)
        {
            Vector2 natural = _title.MeasureString(_heading);
            var middle = new Vector2(panel.Center.X, panel.Top + Inset + natural.Y * HeadingScale / 2f);
            float headingShown = shown * MathF.Min(1f, pop);
            spriteBatch.DrawString(_title, _heading, middle + Palette.ShadowOffset, Palette.Shadow * headingShown, 0f, natural / 2f, HeadingScale * pop, SpriteEffects.None, 0f);
            spriteBatch.DrawString(_title, _heading, middle, _headingColour * headingShown, 0f, natural / 2f, HeadingScale * pop, SpriteEffects.None, 0f);
        }

        for (int i = 0; i < _lines.Count; i++)
        {
            float lineShown = shown * LineShown(i);
            if (lineShown <= 0f) continue;
            (string text, Color colour) = _lines[i];
            Text.Draw(spriteBatch, _font, text, panel.Center.X, MathF.Round(LineTop(panel, i)), colour * lineShown, Palette.Shadow * lineShown, centred: true, width: Width - Inset * 2);
        }

        for (int i = 0; i < _loot.Count; i++)
        {
            if (_loot[i].Count < 2 || _clock < LootStart + i * LootStagger + PopSeconds) continue;
            Rectangle slot = LootSlot(i);
            Text.Draw(spriteBatch, _font, "x" + _loot[i].Count, slot.Right - 4, slot.Bottom - _font.LineSpacing, Palette.Gold * shown, Palette.Shadow * shown, rightAligned: true);
        }

        _hints.DrawWords(spriteBatch, ContinueHints, HintsAt(panel), Ready ? Palette.Torch : Palette.Note, shown * (Ready ? 1f : WaitingDim), outlined: false);
    }

    /// <summary>Where the ENTER key cap goes: centered along the bottom of the panel.</summary>
    private Vector2 HintsAt(Rectangle panel) =>
        new(MathF.Round(panel.Center.X - _hints.Measure(ContinueHints) / 2f), panel.Bottom - Inset - KeyHints.Height + 6f);

    /// <summary>Overall fade-in, 0 to 1.</summary>
    private float Shown(float alpha) => MathHelper.Clamp(_clock / FadeInSeconds, 0f, 1f) * alpha;

    /// <summary>Rows of loot.</summary>
    private int LootRows => (_loot.Count + LootPerRow - 1) / LootPerRow;

    /// <summary>The panel rectangle: centered, sized to its content.</summary>
    private Rectangle Panel()
    {
        int heading = (int)(_title.LineSpacing * HeadingScale);
        int loot = LootRows == 0 ? 0 : LootRows * (ItemIcons.Size + LootGap) + PartGap;
        int height = Inset * 2 + heading + PartGap + _lines.Count * _font.LineSpacing + PartGap + loot + (int)KeyHints.Height;
        // Drops in from a bit above and settles.
        float drop = (1f - BackOut(MathHelper.Clamp(_clock / DropSeconds, 0f, 1f))) * DropPixels;
        return new Rectangle((LegendQuestGame.ScreenWidth - Width) / 2, (LegendQuestGame.ScreenHeight - height) / 2 - (int)MathF.Round(drop), Width, height);
    }

    /// <summary>A loot slot's rectangle. Rows sit under the lines, each centered.</summary>
    private Rectangle LootSlot(int index)
    {
        Rectangle panel = Panel();
        int row = index / LootPerRow, column = index % LootPerRow;
        int inRow = Math.Min(LootPerRow, _loot.Count - row * LootPerRow);
        int width = inRow * ItemIcons.Size + (inRow - 1) * LootGap;
        int top = panel.Top + Inset + (int)(_title.LineSpacing * HeadingScale) + PartGap + _lines.Count * _font.LineSpacing + PartGap;
        return new Rectangle(panel.Center.X - width / 2 + column * (ItemIcons.Size + LootGap), top + row * (ItemIcons.Size + LootGap), ItemIcons.Size, ItemIcons.Size);
    }
}
