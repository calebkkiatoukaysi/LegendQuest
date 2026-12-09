using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The wide boss frame at the top of the screen (11-combat.md §1, §5.2): name and title, a pip per
/// phase, a full-width health bar with a tick at each phase threshold, the cast bar under it, and
/// its auras.
/// </summary>
/// <remarks>
/// Pips are diamonds: past phases rose, the current one gold and pulsing, future ones hollow.
/// The phase name ("ENRAGED") goes before them. The health bar has the same damage lag as the other
/// frames, with the percent in the middle and the HP on the right. The cast bar is centered under
/// the frame and a quarter of the screen wide, so a boss's big wind-up is easy to see. Its auras
/// go in the space left of the cast bar, four to a row, so the two never overlap. A red line along
/// the top of the plate marks it as the foe that matters.
/// </remarks>
public class BossFrame
{
    /// <summary>Frame width, top and height, in screen pixels.</summary>
    public const int Width = 760;
    public const int Top = 12;
    public const int Height = 78;

    /// <summary>Inner inset, health bar height, and the cast bar's size and gap below the frame.</summary>
    private const int Inset = HudPlate.Lip;
    private const int HealthHeight = 20;
    private const int NameDrop = 7;
    private const int AccentHeight = 3;
    private const int CastWidth = 420;
    private const int CastHeight = 22;
    private const int CastDrop = 8;

    /// <summary>Phase pip size, gap between pips, and pulse rate of the current one.</summary>
    private const int Pip = 12;
    private const int PipGap = 8;
    private const float BreatheRate = 1.2f;

    /// <summary>Auras per row under the frame: as many as fit left of the cast bar.</summary>
    private const int AurasPerRow = 4;

    /// <summary>Pip colors: done, current, upcoming.</summary>
    private static readonly Color PipDone = Palette.BlossomDeep;
    private static readonly Color PipNow = Palette.Gold;
    private static readonly Color PipToCome = HudKit.BarBack;

    private readonly HealthLag _lag = new();

    /// <summary>Frame rectangle on screen.</summary>
    public static Rectangle Bounds => new((LegendQuestGame.ScreenWidth - Width) / 2, Top, Width, Height);

    /// <summary>Cast bar area: centered under the frame.</summary>
    public static Rectangle CastArea => new((LegendQuestGame.ScreenWidth - CastWidth) / 2, Top + Height + CastDrop, CastWidth, CastHeight);

    /// <summary>Bottom of everything the frame draws below itself (the cast bar).</summary>
    public static int Bottom => CastArea.Bottom;

    /// <summary>Where the aura row starts: under the frame on the left.</summary>
    public static Point AurasAt => new(Bounds.X, Bounds.Bottom + CastDrop);

    /// <summary>Screen area of the boss's aura row, timers included, or an empty rectangle for none.</summary>
    public static Rectangle AuraArea(BossView boss) => AuraRow.Area(boss?.Fighter.Auras?.Count ?? 0, AurasAt, AurasPerRow, true);

    /// <summary>The boss aura under the mouse, or null.</summary>
    public static AuraView AuraAt(Point mouse, BossView boss)
    {
        if (boss?.Fighter.Auras is null) return null;
        int i = AuraRow.At(mouse, boss.Fighter.Auras.Count, AurasAt, AurasPerRow, true);
        return i >= 0 ? boss.Fighter.Auras[i] : null;
    }

    /// <summary>Draws the plate, pips, health bar with ticks, cast bar and auras. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="boss">The boss, or null for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudKit kit, BossView boss, float alpha)
    {
        if (boss is null) return;
        FighterHudView fighter = boss.Fighter;
        Rectangle bounds = Bounds;
        kit.Plate(spriteBatch, bounds, alpha);
        spriteBatch.Draw(kit.Pixel, new Rectangle(bounds.X + HudPlate.Rim, bounds.Y + HudPlate.Rim, bounds.Width - HudPlate.Rim * 2, AccentHeight), HudKit.FoeHealth * alpha);

        for (int i = 0; i < boss.Phases; i++)
        {
            Vector2 centre = PipCentre(i, boss.Phases);
            Color colour = i < boss.Phase - 1 ? PipDone : i == boss.Phase - 1 ? PipNow * kit.Pulse(BreatheRate, 0.7f) : PipToCome;
            Diamond(spriteBatch, kit, centre, Pip + 4, HudKit.BarEdge * alpha);
            Diamond(spriteBatch, kit, centre, Pip, colour * alpha);
            if (i == boss.Phase - 1) Diamond(spriteBatch, kit, centre - new Vector2(0f, 2f), 4, Color.White * (0.8f * alpha));
        }

        Rectangle bar = HealthBar;
        float share = fighter.HealthShare;
        float lag = _lag.Step(fighter.Id, share, kit.Delta);
        kit.Bar(spriteBatch, bar, 0f, Color.Transparent, alpha);
        Rectangle inside = HudKit.Inside(bar);
        kit.Fill(spriteBatch, inside, share, lag, HudKit.Lag, alpha * 0.85f);
        kit.Fill(spriteBatch, inside, 0f, share, HudKit.FoeHealth, alpha);
        if (boss.Thresholds is not null)
            foreach (float threshold in boss.Thresholds)
            {
                int x = inside.X + (int)MathF.Round(inside.Width * threshold);
                spriteBatch.Draw(kit.Pixel, new Rectangle(x - 1, bar.Y - 3, 3, bar.Height + 6), HudKit.BarEdge * alpha);
                spriteBatch.Draw(kit.Pixel, new Rectangle(x, bar.Y - 2, 1, bar.Height + 4), Palette.Gold * alpha);
            }

        if (fighter.Casting is not null) CastBar.DrawArt(spriteBatch, kit, CastArea, fighter.Casting, true, alpha);
        AuraRow.DrawArt(spriteBatch, kit, fighter.Auras, AurasAt, AurasPerRow, true, alpha);
    }

    /// <summary>Draws the name, title, phase, health percent and HP, cast text and aura timers. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="boss">The boss, or null for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudKit kit, BossView boss, float alpha)
    {
        if (boss is null) return;
        FighterHudView fighter = boss.Fighter;
        Rectangle bounds = Bounds;
        string name = fighter.Name.ToUpperInvariant();
        float nameY = bounds.Y + NameDrop;
        Text.Draw(spriteBatch, kit.Words, name, bounds.X + Inset, nameY, Palette.Gold * alpha, Palette.Shadow * alpha);
        Vector2 first = PipCentre(0, boss.Phases);
        if (boss.Title is not null)
        {
            float after = bounds.X + Inset + kit.Words.MeasureString(name).X + 14;
            Text.Draw(spriteBatch, kit.Small, boss.Title.ToUpperInvariant(), after, first.Y - kit.Small.LineSpacing / 2f, Palette.Note * alpha, Palette.Shadow * alpha);
        }
        if (boss.PhaseName is not null)
            Text.Draw(spriteBatch, kit.Small, boss.PhaseName, first.X - Pip - 8, first.Y - kit.Small.LineSpacing / 2f, CombatStyle.FoeLine * alpha, Palette.Shadow * alpha,
                rightAligned: true);

        Rectangle bar = HealthBar;
        string percent = ((int)MathF.Ceiling(fighter.HealthShare * 100f)).ToString(CultureInfo.InvariantCulture) + "%";
        HudKit.Outlined(spriteBatch, kit.Small, percent, bar.Center.ToVector2(), Color.White * alpha, alpha, align: 0.5f, middle: true);
        string hp = fighter.Hp.ToString("N0", CultureInfo.InvariantCulture) + " / " + fighter.MaxHp.ToString("N0", CultureInfo.InvariantCulture);
        HudKit.Outlined(spriteBatch, kit.Small, hp, new Vector2(bar.Right - 6, bar.Center.Y), Palette.Bone * alpha, alpha, align: 1f, middle: true);

        if (fighter.Casting is not null) CastBar.DrawWords(spriteBatch, kit, CastArea, fighter.Casting, alpha);
        AuraRow.DrawWords(spriteBatch, kit, fighter.Auras, AurasAt, AurasPerRow, true, alpha);
    }

    /// <summary>Clears the health lag, for a new fight.</summary>
    public void Reset() => _lag.Clear();

    /// <summary>Sets the health lag directly, for a screenshot of a hit just taken.</summary>
    /// <param name="id">Boss id.</param>
    /// <param name="was">Health before the hit, 0 to 1.</param>
    /// <param name="share">Health now, 0 to 1.</param>
    public void ShowHit(string id, float was, float share) => _lag.Set(id, was, share);

    /// <summary>Health bar rectangle: full frame width, along the bottom.</summary>
    private static Rectangle HealthBar
    {
        get
        {
            Rectangle b = Bounds;
            return new Rectangle(b.X + Inset, b.Bottom - Inset - HealthHeight, b.Width - Inset * 2, HealthHeight);
        }
    }

    /// <summary>Center of a phase pip. Pips sit in a row at the right of the name line.</summary>
    private static Vector2 PipCentre(int index, int count)
    {
        Rectangle b = Bounds;
        float right = b.Right - Inset - Pip / 2f - 2f;
        return new Vector2(right - (count - 1 - index) * (Pip + PipGap), b.Y + Inset + Pip / 2f + 6f);
    }

    /// <summary>Draws a diamond (a square rotated 45 degrees), `size` across its points.</summary>
    private static void Diamond(SpriteBatch spriteBatch, HudKit kit, Vector2 centre, int size, Color colour)
    {
        float side = size / MathF.Sqrt(2f);
        spriteBatch.Draw(kit.Pixel, centre, null, colour, MathHelper.PiOver4, new Vector2(0.5f, 0.5f), side, SpriteEffects.None, 0f);
    }
}
