using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Items;

namespace LegendQuest.Components;

/// <summary>
/// The panel at the end of a fight: VICTORY with the experience, the gold and what the fallen
/// carried, or DEFEAT, and ENTER to go on.
/// </summary>
/// <remarks>
/// It comes up over the dimmed map once the last blow's been shown, and holds until it's been read
/// (a moment at least, so the click that won the fight doesn't also put it away). The loot is shown
/// the way the bag shows it, each thing in its well with its count, and it's already in the bag by
/// the time this is up. It comes in with a little life: the panel drops into place and settles, the
/// heading pops in over slow turning rays of its colour, the lines come up one after another, each
/// piece of loot pops into its well with a glint, and a level or a rank gained glows and twinkles.
/// </remarks>
public class CombatResult
{
    /// <summary>How wide the panel is, and how far in from its edges everything goes, in screen pixels.</summary>
    private const int Width = 660;
    private const int Inset = 28;

    /// <summary>How long it takes to come in, and how long before a press can put it away.</summary>
    private const float FadeInSeconds = 0.4f;
    private const float ReadySeconds = 0.7f;

    /// <summary>How big the heading is drawn, against the title font's own size.</summary>
    private const float HeadingScale = 0.62f;

    /// <summary>The room between the parts of the panel, and between two pieces of loot, in screen pixels.</summary>
    private const int PartGap = 16;
    private const int LootGap = 10;

    /// <summary>How many pieces of loot fit on a row.</summary>
    private const int LootPerRow = 7;

    /// <summary>How dark the map goes behind it.</summary>
    private const float Veil = 0.5f;

    private const string ContinueLine = "ENTER  ·  CONTINUE";

    /// <summary>How far above its place the panel starts, in screen pixels, and how long it takes to drop in and settle.</summary>
    private const float DropPixels = 48f, DropSeconds = 0.45f;

    /// <summary>When the heading pops, and how long a pop takes.</summary>
    private const float HeadingAt = 0.05f, PopSeconds = 0.3f;

    /// <summary>When the first line comes up, how long after it each next one does, and how far each rises into place.</summary>
    private const float LinesAt = 0.15f, LineStagger = 0.07f, LineRise = 10f;

    /// <summary>How long after the last line the loot starts popping in, and how long after each the next does.</summary>
    private const float LootAfter = 0.02f, LootStagger = 0.04f;

    /// <summary>How many rays turn behind the heading, and how long and wide they are, in screen pixels.</summary>
    private const int Rays = 12;
    private const float RayLength = 340f, RayWidth = 16f;

    private readonly ItemIcons _icons = new();
    private readonly List<(string Text, Color Colour)> _lines = new();
    private readonly List<(ItemDefinition Item, int Count)> _loot = new();

    private SpriteFont _title;
    private SpriteFont _font;
    private Texture2D _pixel;
    private string _heading;
    private Color _headingColour;
    private float _clock;

    /// <summary>Whether it's up.</summary>
    public bool Showing { get; private set; }

    /// <summary>Whether it's been up long enough to be put away, and everything on it has come in.</summary>
    public bool Ready => Showing && _clock >= MathF.Max(ReadySeconds, LootStart + _loot.Count * LootStagger + PopSeconds);

    /// <summary>Loads the fonts and the item icons.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the veil and the panel: the screen manager's BlankTexture.</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _title = content.Load<SpriteFont>("spectral-title");
        _font = content.Load<SpriteFont>("spectral-ui");
        _icons.LoadContent(content);
        _pixel = pixel;
    }

    /// <summary>Puts it up.</summary>
    /// <param name="heading">VICTORY or DEFEAT.</param>
    /// <param name="colour">The heading's colour.</param>
    /// <param name="lines">The lines under it, each with its colour: the experience, the gold.</param>
    /// <param name="loot">The items that went in the bag, by id, one entry each.</param>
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

    /// <summary>Takes it down.</summary>
    public void Hide() => Showing = false;

    /// <summary>Runs its clock.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    public void Update(GameTime gameTime)
    {
        if (Showing) _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;
    }

    /// <summary>Draws the veil, the panel and the loot's wells and icons. Goes in a point sampled batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with, in screen space, point-sampled, deferred.</param>
    /// <param name="alpha">How faded in the screen is.</param>
    public void DrawArt(SpriteBatch spriteBatch, float alpha)
    {
        if (!Showing) return;
        float shown = Shown(alpha);

        spriteBatch.Draw(_pixel, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), Palette.Veil * (Veil * shown));
        Rectangle panel = Panel();
        DrawRays(spriteBatch, panel, shown);
        CombatStyle.DrawPanel(spriteBatch, _pixel, panel, shown);
        DrawCelebrations(spriteBatch, panel, shown);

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

    /// <summary>When the loot starts popping in: a moment after the last line's come up.</summary>
    private float LootStart => LinesAt + _lines.Count * LineStagger + LootAfter;

    /// <summary>How far through its pop something starting at a moment is: 0 before, a little past 1 and settling on it.</summary>
    private float Pop(float at) => BackOut(MathHelper.Clamp((_clock - at) / PopSeconds, 0f, 1f));

    /// <summary>The "back" ease out: past 1 a little and back.</summary>
    private static float BackOut(float t)
    {
        const float C1 = 1.70158f, C3 = C1 + 1f;
        if (t <= 0f) return 0f;
        float u = t - 1f;
        return 1f + C3 * u * u * u + C1 * u * u;
    }

    /// <summary>A rectangle grown or shrunk about its middle.</summary>
    private static Rectangle Scaled(Rectangle r, float scale)
    {
        int w = (int)MathF.Round(r.Width * scale), h = (int)MathF.Round(r.Height * scale);
        return new Rectangle(r.Center.X - w / 2, r.Center.Y - h / 2, w, h);
    }

    /// <summary>Slow turning rays of the heading's colour behind the panel's top, swelling in with the heading.</summary>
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

    /// <summary>A level or a rank gained (a line in the heading's colour): a soft band of gold glowing behind it and stars twinkling at its ends.</summary>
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

    /// <summary>A four-pointed twinkle: two thin crossed bars and a small diamond in the middle.</summary>
    private void DrawTwinkle(SpriteBatch spriteBatch, Vector2 at, float size, Color colour)
    {
        if (size < 1f) return;
        spriteBatch.Draw(_pixel, at, null, colour, 0f, new Vector2(0.5f, 0.5f), new Vector2(size * 2f, 2f), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, at, null, colour, 0f, new Vector2(0.5f, 0.5f), new Vector2(2f, size * 2f), SpriteEffects.None, 0f);
        spriteBatch.Draw(_pixel, at, null, colour, MathHelper.PiOver4, new Vector2(0.5f, 0.5f), new Vector2(size * 0.45f, size * 0.45f), SpriteEffects.None, 0f);
    }

    /// <summary>How far in a line is, 0 to 1.</summary>
    private float LineShown(int index) => MathHelper.Clamp((_clock - (LinesAt + index * LineStagger)) / 0.25f, 0f, 1f);

    /// <summary>Where a line's top is, as it rises into place.</summary>
    private float LineTop(Rectangle panel, int index)
    {
        float rise = 1f - LineShown(index);
        return panel.Top + Inset + _title.LineSpacing * HeadingScale + PartGap + index * _font.LineSpacing + LineRise * rise * rise;
    }

    /// <summary>Writes the heading, the lines, the loot's counts and ENTER to go on. Goes in a linear sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with, in screen space, linear-sampled, deferred.</param>
    /// <param name="alpha">How faded in the screen is.</param>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        if (!Showing) return;
        float shown = Shown(alpha);
        Rectangle panel = Panel();

        // The heading pops in about its middle, a little past its size and back.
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

        Color prompt = (Ready ? Palette.Torch : Palette.Note) * shown;
        Text.Draw(spriteBatch, _font, ContinueLine, panel.Center.X, panel.Bottom - Inset - _font.LineSpacing, prompt, Palette.Shadow * shown, centred: true);
    }

    /// <summary>How far in it is, 0 to 1.</summary>
    private float Shown(float alpha) => MathHelper.Clamp(_clock / FadeInSeconds, 0f, 1f) * alpha;

    /// <summary>How many rows the loot takes.</summary>
    private int LootRows => (_loot.Count + LootPerRow - 1) / LootPerRow;

    /// <summary>Where the panel is: in the middle of the screen, as tall as what's on it.</summary>
    private Rectangle Panel()
    {
        int heading = (int)(_title.LineSpacing * HeadingScale);
        int loot = LootRows == 0 ? 0 : LootRows * (ItemIcons.Size + LootGap) + PartGap;
        int height = Inset * 2 + heading + PartGap + _lines.Count * _font.LineSpacing + PartGap + loot + _font.LineSpacing;
        // It drops in from a little above and settles.
        float drop = (1f - BackOut(MathHelper.Clamp(_clock / DropSeconds, 0f, 1f))) * DropPixels;
        return new Rectangle((LegendQuestGame.ScreenWidth - Width) / 2, (LegendQuestGame.ScreenHeight - height) / 2 - (int)MathF.Round(drop), Width, height);
    }

    /// <summary>Where one piece of loot's well is: in rows under the lines, each row centred.</summary>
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
