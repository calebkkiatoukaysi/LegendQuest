using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// Nameplates over every character in a fight (11-combat.md §1): name, a thin health bar, and for
/// an enemy winding up a big attack, its icon and a warning bar that fills until it lands.
/// </summary>
/// <remarks>
/// Drawn in screen space at head positions from the screen, so they don't scale with the world.
/// Enemies have a red bar and a soft red name (brighter red if clicking them starts a fight); the
/// party has green and bone. The target's plate is brighter with gold brackets, and the rest are
/// slightly faded so it stands out. A downed fighter's bar is lavender with DOWN. While Alt is held,
/// the screen passes in HP numbers to show under the bar. The telegraph icon sits above the name
/// in an orange box that pulses faster as the bar fills.
/// </remarks>
public class Nameplates
{
    /// <summary>Health bar size, normal and for the target, in screen pixels.</summary>
    private const int BarWidth = 64;
    private const int BarHeight = 6;
    private const int TargetBarWidth = 76;
    private const int TargetBarHeight = 8;

    /// <summary>Bar height above the head, spacing between parts, and the warning bar height.</summary>
    private const int Lift = 10;
    private const int Spacing = 2;
    private const int WarnHeight = 5;

    /// <summary>Opacity of non-target plates.</summary>
    private const float Others = 0.88f;

    /// <summary>Telegraph color, and its pulse rate when the bar is empty and when full.</summary>
    private static readonly Color Warning = new(255, 140, 50);
    private const float PulseSlow = 2f;
    private const float PulseFast = 7f;

    /// <summary>Name colors (enemy, and enemy that starts a fight when clicked), and the downed bar color.</summary>
    private static readonly Color FoeName = CombatStyle.FoeLine;
    private static readonly Color HostileName = new(255, 110, 96);
    private static readonly Color DownBar = HudKit.DownBar;

    private const string Down = "DOWN";

    /// <summary>Minimum distance from the screen edges, in screen pixels.</summary>
    private const int Edge = 4;

    /// <summary>Plate center x: over the head, but clamped so the name and bar stay on screen.</summary>
    private static float Across(HudKit kit, NameplateView plate)
    {
        float half = MathF.Max(TargetBarWidth, kit.Small.MeasureString(plate.Name ?? string.Empty).X) / 2f + Edge;
        return Math.Clamp(plate.Head.X, half, MathF.Max(half, LegendQuestGame.ScreenWidth - half));
    }

    /// <summary>Health bar rectangle.</summary>
    private static Rectangle Bar(HudKit kit, NameplateView plate)
    {
        int w = plate.IsTarget ? TargetBarWidth : BarWidth, h = plate.IsTarget ? TargetBarHeight : BarHeight;
        return new Rectangle((int)MathF.Round(Across(kit, plate) - w / 2f), (int)MathF.Round(plate.Head.Y - Lift - h), w, h);
    }

    /// <summary>Top of the name text.</summary>
    private static float NameTop(HudKit kit, NameplateView plate) => Bar(kit, plate).Y - Spacing - kit.Small.LineSpacing + 2;

    /// <summary>Telegraph icon rectangle, above the name.</summary>
    private static Rectangle WarnIcon(HudKit kit, NameplateView plate)
    {
        int size = kit.Icons.Size + 2;
        float top = NameTop(kit, plate) - Spacing - WarnHeight - Spacing - size;
        return new Rectangle((int)MathF.Round(Across(kit, plate) - size / 2f), (int)MathF.Round(top), size, size);
    }

    /// <summary>Telegraph bar rectangle, under its icon and above the name.</summary>
    private static Rectangle WarnBar(HudKit kit, NameplateView plate)
    {
        Rectangle icon = WarnIcon(kit, plate);
        return new Rectangle((int)MathF.Round(Across(kit, plate) - BarWidth / 2f), icon.Bottom + Spacing, BarWidth, WarnHeight);
    }

    /// <summary>Top of everything the plate draws, so the target marker can sit above it.</summary>
    public static float Top(HudKit kit, NameplateView plate) => plate.Telegraph is not null ? WarnIcon(kit, plate).Y : NameTop(kit, plate);

    /// <summary>
    /// Screen area the plate covers (target chevron, telegraph, name, bar, and DOWN or HP), so popups
    /// can stay clear of it.
    /// </summary>
    public static Rectangle Bounds(HudKit kit, NameplateView plate)
    {
        Rectangle bar = Bar(kit, plate);
        float wide = MathF.Max(TargetBarWidth, kit.Small.MeasureString(plate.Name ?? string.Empty).X);
        string inBar = plate.IsDown ? Down : plate.Numbers;
        if (inBar is not null) wide = MathF.Max(wide, kit.Small.MeasureString(inBar).X);
        float top = Top(kit, plate) - (plate.IsTarget ? TargetMarker.ChevronRoom : 0);
        float bottom = inBar is null ? bar.Bottom : bar.Bottom + 1 + kit.Small.LineSpacing;
        float centre = Across(kit, plate);
        return new Rectangle((int)MathF.Floor(centre - wide / 2f), (int)MathF.Floor(top), (int)MathF.Ceiling(wide), (int)MathF.Ceiling(bottom - top));
    }

    /// <summary>Draws the bars, target brackets and telegraphs. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="plates">All plates, back to front, so nearer ones draw on top.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<NameplateView> plates, float alpha)
    {
        foreach (NameplateView plate in plates)
        {
            float a = alpha * (plate.IsTarget ? 1f : Others);
            Rectangle bar = Bar(kit, plate);
            Color fill = plate.IsDown ? DownBar : plate.Foe ? HudKit.FoeHealth : HudKit.PartyHealth;
            kit.Bar(spriteBatch, bar, plate.IsDown ? 1f : plate.HealthShare, fill, a);
            if (plate.IsTarget) DrawBrackets(spriteBatch, kit, bar, a);

            if (plate.Telegraph is TelegraphView warn)
            {
                float pulse = kit.Pulse(MathHelper.Lerp(PulseSlow, PulseFast, warn.Progress), 0.4f);
                Rectangle icon = WarnIcon(kit, plate);
                spriteBatch.Draw(kit.Pixel, icon, Warning * (pulse * alpha));
                kit.Icons.Draw(spriteBatch, warn.IconId ?? "telegraph", new Vector2(icon.X + 1, icon.Y + 1), 1f, Color.White * alpha, "telegraph");
                kit.Bar(spriteBatch, WarnBar(kit, plate), warn.Progress, Warning, alpha);
            }
        }
    }

    /// <summary>Draws names, DOWN, and HP while Alt is held. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="plates">All plates, back to front.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<NameplateView> plates, float alpha)
    {
        foreach (NameplateView plate in plates)
        {
            float a = alpha * (plate.IsTarget ? 1f : Others);
            Color name = plate.Foe ? (plate.Hostile ? HostileName : FoeName) : Palette.Bone;
            if (plate.IsTarget) name = Color.Lerp(name, Color.White, 0.35f);
            HudKit.Outlined(spriteBatch, kit.Small, plate.Name, new Vector2(Across(kit, plate), NameTop(kit, plate)), name * a, a, align: 0.5f);

            Rectangle bar = Bar(kit, plate);
            string inBar = plate.IsDown ? Down : plate.Numbers;
            if (inBar is not null)
                HudKit.Outlined(spriteBatch, kit.Small, inBar, new Vector2(bar.Center.X, bar.Bottom + 1), (plate.IsDown ? Palette.Ember : Color.White) * a, a, align: 0.5f);
        }
    }

    /// <summary>Draws gold corner brackets around the target's bar.</summary>
    private static void DrawBrackets(SpriteBatch spriteBatch, HudKit kit, Rectangle bar, float alpha)
    {
        const int reach = 3, arm = 5;
        Color gold = Palette.Gold * alpha;
        int left = bar.X - reach, right = bar.Right + reach - 1, top = bar.Y - reach, bottom = bar.Bottom + reach - 1;
        foreach ((int x, int y, int dx, int dy) in new[] { (left, top, 1, 1), (right, top, -1, 1), (left, bottom, 1, -1), (right, bottom, -1, -1) })
        {
            spriteBatch.Draw(kit.Pixel, new Rectangle(dx > 0 ? x : x - arm + 1, y, arm, 1), gold);
            spriteBatch.Draw(kit.Pixel, new Rectangle(x, dy > 0 ? y : y - arm + 1, 1, arm), gold);
        }
    }
}
