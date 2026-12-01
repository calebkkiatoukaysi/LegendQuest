using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// A row of buff and debuff icons: green edge for buffs, red for debuffs, stack count in the corner,
/// time left underneath, a sweep over the part that's gone, and a flash when it's about to expire.
/// </summary>
/// <remarks>
/// Unit frames draw one under themselves; party frames draw one beside each member, without timers.
/// Icons are 24x24 at native size, so half the size of the hotbar icons. Permanent auras (passives,
/// stances) have no timer or sweep. Under FlashUnder seconds left, an aura pulses and its timer
/// turns gold and shows tenths.
/// </remarks>
public static class AuraRow
{
    /// <summary>Icon box size including the edge, the gap between boxes, and the space under a box for its timer, in screen pixels.</summary>
    public const int Box = 26;
    public const int Gap = 3;
    public const int TimerRoom = 15;

    /// <summary>Gap between boxes when timers are shown. Wider so two timers ("2.1", "24s") don't run together.</summary>
    public const int TimedGap = 9;

    /// <summary>Seconds left when an aura starts flashing, flash speed, and minimum flash brightness.</summary>
    public const float FlashUnder = 3f;
    private const float FlashRate = 3f;
    private const float FlashLeast = 0.35f;

    /// <summary>Darkness of the sweep over the expired part.</summary>
    private const float Veil = 0.5f;

    /// <summary>Box positions for a row of auras, from a corner, left to right (or right to left), wrapping every perRow.</summary>
    /// <param name="count">Number of auras.</param>
    /// <param name="at">Top left of the first box (top right if right to left), in screen pixels.</param>
    /// <param name="perRow">Boxes per row.</param>
    /// <param name="timers">Whether to leave room for timers under each box.</param>
    /// <param name="rightToLeft">Whether the row runs leftward.</param>
    public static Rectangle[] Layout(int count, Point at, int perRow, bool timers, bool rightToLeft = false)
    {
        var boxes = new Rectangle[count];
        int rowHeight = Box + Gap + (timers ? TimerRoom : 0);
        int step = Box + (timers ? TimedGap : Gap);
        for (int i = 0; i < count; i++)
        {
            int column = i % Math.Max(1, perRow), row = i / Math.Max(1, perRow);
            int x = rightToLeft ? at.X - Box - column * step : at.X + column * step;
            boxes[i] = new Rectangle(x, at.Y + row * rowHeight, Box, Box);
        }
        return boxes;
    }

    /// <summary>Screen area a row of auras covers, timers included, or an empty rectangle for none. Arguments are the same as Layout.</summary>
    public static Rectangle Area(int count, Point at, int perRow, bool timers, bool rightToLeft = false)
    {
        Rectangle area = Rectangle.Empty;
        foreach (Rectangle box in Layout(count, at, perRow, timers, rightToLeft))
        {
            var room = new Rectangle(box.X, box.Y, box.Width, box.Height + (timers ? TimerRoom : 0));
            area = area.IsEmpty ? room : Rectangle.Union(area, room);
        }
        return area;
    }

    /// <summary>Height of a row of auras, timers included.</summary>
    public static int Height(int count, int perRow, bool timers) =>
        count == 0 ? 0 : (count + perRow - 1) / perRow * (Box + Gap + (timers ? TimerRoom : 0));

    /// <summary>Index of the aura under the mouse, or -1. Arguments are the same as Layout.</summary>
    public static int At(Point mouse, int count, Point at, int perRow, bool timers, bool rightToLeft = false)
    {
        Rectangle[] boxes = Layout(count, at, perRow, timers, rightToLeft);
        for (int i = 0; i < boxes.Length; i++)
            if (boxes[i].Contains(mouse)) return i;
        return -1;
    }

    /// <summary>Draws the boxes: edge, icon and sweep, flashing near expiry. Use a point-sampled batch.</summary>
    public static void DrawArt(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<AuraView> auras, Point at, int perRow, bool timers, float alpha, bool rightToLeft = false)
    {
        if (auras is null) return;
        Rectangle[] boxes = Layout(auras.Count, at, perRow, timers, rightToLeft);
        for (int i = 0; i < auras.Count; i++)
        {
            AuraView aura = auras[i];
            Rectangle box = boxes[i];
            float a = alpha * Flash(kit, aura);
            spriteBatch.Draw(kit.Pixel, box, (aura.Beneficial ? HudKit.Good : HudKit.Bad) * a);
            var well = new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, box.Height - 2);
            kit.Icons.Draw(spriteBatch, aura.IconId, well.Location.ToVector2(), 1f, Color.White * a,
                aura.Beneficial ? HudIcons.BuffFallback : HudIcons.DebuffFallback);
            if (!aura.Lasting) kit.Icons.DrawSweep(spriteBatch, kit.Pixel, well, 1f - aura.Share, Veil * a, 0f);
        }
    }

    /// <summary>Draws stack counts and timers. Use a linear-sampled batch after DrawArt.</summary>
    public static void DrawWords(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<AuraView> auras, Point at, int perRow, bool timers, float alpha, bool rightToLeft = false)
    {
        if (auras is null) return;
        Rectangle[] boxes = Layout(auras.Count, at, perRow, timers, rightToLeft);
        for (int i = 0; i < auras.Count; i++)
        {
            AuraView aura = auras[i];
            Rectangle box = boxes[i];
            if (aura.Stacks > 1)
                HudKit.Outlined(spriteBatch, kit.Small, aura.Stacks.ToString(CultureInfo.InvariantCulture),
                    new Vector2(box.Right + 1, box.Bottom - kit.Small.LineSpacing + 3), Color.White * alpha, alpha, align: 1f);
            if (timers && !aura.Lasting)
            {
                Color colour = aura.Remaining < FlashUnder ? Palette.Gold : Palette.Bone;
                HudKit.Outlined(spriteBatch, kit.Small, HudKit.Seconds(aura.Remaining, unit: true),
                    new Vector2(box.Center.X, box.Bottom - 1), colour * alpha, alpha, align: 0.5f);
            }
        }
    }

    /// <summary>Fills a tooltip card for an aura: name, effect, stacks, time left and source.</summary>
    /// <param name="card">The card. It's cleared first.</param>
    /// <param name="aura">The aura.</param>
    public static void Describe(CombatCard card, AuraView aura)
    {
        card.Clear();
        card.Line(aura.Name.ToUpperInvariant(), aura.Beneficial ? HudKit.Good : CombatStyle.FoeLine);
        card.Line(aura.Text, Palette.Bone);
        card.Gap();
        string left = aura.Lasting ? "Lasts while it's on" : $"{HudKit.Seconds(aura.Remaining, unit: true)} left of {HudKit.Seconds(aura.Total, unit: true)}";
        if (aura.Stacks > 1) left += $" · {aura.Stacks} stacks";
        card.Line(left, Palette.Note);
        if (aura.Source is not null) card.Line("From " + aura.Source, Palette.Note);
    }

    /// <summary>Aura brightness this frame: full, or pulsing near expiry.</summary>
    private static float Flash(HudKit kit, AuraView aura) =>
        !aura.Lasting && aura.Remaining < FlashUnder ? kit.Pulse(FlashRate, FlashLeast) : 1f;
}
