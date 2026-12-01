using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// Party frames under the player frame (11-combat.md §1): a small row for each ally with face,
/// name, HP and Focus, downed state and death saves, and their auras to the side.
/// </summary>
/// <remarks>
/// Clicking a row targets that ally (for heals), so At returns the row under the mouse. The
/// targeted ally's row has a gold edge. When downed, the face greys, the health bar says DOWN, and
/// death saves replace the Focus bar. When out of the fight, the whole row dims. Auras beside a row
/// have no timers to keep rows short; hovering one shows its tooltip with the time.
/// </remarks>
public class PartyFrames
{
    /// <summary>Row position, size and gap, in screen pixels.</summary>
    public const int Left = PlayerFrame.Left;
    public const int Width = 262;
    public const int RowHeight = 60;
    public const int RowGap = 6;

    /// <summary>Row inset and face frame thickness, in screen pixels.</summary>
    private const int Inset = 4;
    private const int FaceEdge = 2;

    /// <summary>Face scale.</summary>
    private const float FaceScale = 2f;

    /// <summary>Health bar height, Focus bar height, and the gap between.</summary>
    private const int HealthHeight = 14;
    private const int FocusHeight = 6;
    private const int BarGap = 3;

    /// <summary>Max auras beside a row, and the gap between the row and them.</summary>
    private const int AurasBeside = 5;
    private const int AuraGap = 6;

    /// <summary>Opacity of a row for someone out of the fight.</summary>
    private const float OutDim = 0.5f;

    /// <summary>Face frame color. The targeted ally's uses Palette.Gold instead.</summary>
    private static readonly Color FaceFrame = new(246, 198, 96);

    /// <summary>Health bar color when downed: grey and full, with DOWN on it.</summary>
    private static readonly Color DownBar = new(64, 58, 66);

    private const string Down = "DOWN";

    private readonly HealthLag _lag = new();

    /// <summary>Top of the first row, in screen pixels: under the player frame and its auras. The HUD sets this each frame based on the aura count.</summary>
    public int Top { get; set; } = PlayerFrame.Top + FighterFrame.Height + 52;

    /// <summary>Row rectangles.</summary>
    public Rectangle[] Rows(int count)
    {
        var rows = new Rectangle[count];
        for (int i = 0; i < count; i++) rows[i] = new Rectangle(Left, Top + i * (RowHeight + RowGap), Width, RowHeight);
        return rows;
    }

    /// <summary>The row under the mouse, or -1.</summary>
    public int At(Point mouse, int count)
    {
        Rectangle[] rows = Rows(count);
        for (int i = 0; i < rows.Length; i++)
            if (rows[i].Contains(mouse)) return i;
        return -1;
    }

    /// <summary>The aura beside a row that the mouse is over, or null.</summary>
    public AuraView AuraAt(Point mouse, IReadOnlyList<FighterHudView> party)
    {
        Rectangle[] rows = Rows(party.Count);
        for (int i = 0; i < rows.Length; i++)
        {
            IReadOnlyList<AuraView> auras = Shown(party[i].Auras);
            int a = AuraRow.At(mouse, auras.Count, AurasAt(rows[i]), AurasBeside, false);
            if (a >= 0) return auras[a];
        }
        return null;
    }

    /// <summary>Screen areas covered by the auras beside each row, for rows that have any.</summary>
    public IEnumerable<Rectangle> AuraAreas(IReadOnlyList<FighterHudView> party)
    {
        Rectangle[] rows = Rows(party.Count);
        for (int i = 0; i < rows.Length; i++)
        {
            Rectangle area = AuraRow.Area(Shown(party[i].Auras).Count, AurasAt(rows[i]), AurasBeside, false);
            if (!area.IsEmpty) yield return area;
        }
    }

    /// <summary>Draws each row: panel, face, bars or death saves, and auras. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="party">Party members other than the player, in row order.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<FighterHudView> party, float alpha)
    {
        Rectangle[] rows = Rows(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            FighterHudView member = party[i];
            Rectangle row = rows[i];
            float a = alpha * (member.IsOut ? OutDim : 1f);
            CombatStyle.DrawPanel(spriteBatch, kit.Pixel, row, a);

            Rectangle face = FaceWell(row);
            Rectangle frame = face;
            frame.Inflate(FaceEdge, FaceEdge);
            spriteBatch.Draw(kit.Pixel, frame, (member.IsTarget ? Palette.Gold : FaceFrame) * a);
            spriteBatch.Draw(kit.Pixel, face, HudKit.BarBack * a);
            HudKit.Face(spriteBatch, member.Portrait, face, HudKit.FaceTint(member.IsDown, member.IsOut) * a);
            if (member.IsTarget) kit.Edge(spriteBatch, row, 2, Palette.Gold * a);

            Rectangle health = HealthBar(kit, row);
            float share = member.IsDown ? 0f : member.HealthShare;
            float lag = member.IsDown ? 0f : _lag.Step(member.Id, share, kit.Delta);
            kit.Bar(spriteBatch, health, member.IsDown ? 1f : 0f, DownBar, a);
            Rectangle inside = HudKit.Inside(health);
            kit.Fill(spriteBatch, inside, share, lag, HudKit.Lag, a * 0.85f);
            kit.Fill(spriteBatch, inside, 0f, share, HudKit.PartyHealth, a);
            if (member.TempHp > 0 && member.MaxHp > 0)
            {
                float temp = (float)member.TempHp / member.MaxHp;
                float from = MathF.Min(share, 1f - temp);
                kit.Fill(spriteBatch, inside, from, from + temp, HudKit.TempHp, a * 0.9f);
            }

            Rectangle focus = FocusBar(health);
            if (member.IsDown) DrawDeathSaves(spriteBatch, kit, member, focus, a);
            else if (member.MaxFocus > 0) kit.Bar(spriteBatch, focus, (float)member.Focus / member.MaxFocus, HudKit.Focus, a);

            AuraRow.DrawArt(spriteBatch, kit, Shown(member.Auras), AurasAt(row), AurasBeside, false, a);
        }
    }

    /// <summary>Draws each row's name, HP or DOWN, and aura stacks. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="party">Party members other than the player.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudKit kit, IReadOnlyList<FighterHudView> party, float alpha)
    {
        Rectangle[] rows = Rows(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            FighterHudView member = party[i];
            Rectangle row = rows[i];
            float a = alpha * (member.IsOut ? OutDim : 1f);
            Rectangle health = HealthBar(kit, row);
            Text.Draw(spriteBatch, kit.Words, member.Name.ToUpperInvariant(), health.X, row.Y + 1, (member.IsTarget ? Palette.Gold : Palette.Heading) * a,
                Palette.Shadow * a, width: health.Width);
            string hp = member.IsDown ? Down : member.Hp.ToString(CultureInfo.InvariantCulture) + " / " + member.MaxHp.ToString(CultureInfo.InvariantCulture);
            HudKit.Outlined(spriteBatch, kit.Small, hp, health.Center.ToVector2(), (member.IsDown ? Palette.Ember : Color.White) * a, a, align: 0.5f, middle: true);
            AuraRow.DrawWords(spriteBatch, kit, Shown(member.Auras), AurasAt(row), AurasBeside, false, a);
        }
    }

    /// <summary>Clears the health lags, for a new fight.</summary>
    public void Reset() => _lag.Clear();

    /// <summary>The auras that fit beside a row.</summary>
    private static IReadOnlyList<AuraView> Shown(IReadOnlyList<AuraView> auras)
    {
        if (auras is null) return Array.Empty<AuraView>();
        if (auras.Count <= AurasBeside) return auras;
        var shown = new AuraView[AurasBeside];
        for (int i = 0; i < AurasBeside; i++) shown[i] = auras[i];
        return shown;
    }

    /// <summary>Face rectangle: the bust at 2x on the left of the row.</summary>
    private static Rectangle FaceWell(Rectangle row)
    {
        int w = (int)(CombatArt.Bust.Width * FaceScale), h = (int)(CombatArt.Bust.Height * FaceScale);
        return new Rectangle(row.X + Inset + FaceEdge, row.Y + (row.Height - h) / 2, w, h);
    }

    /// <summary>Health bar rectangle: under the name, right of the face.</summary>
    private static Rectangle HealthBar(HudKit kit, Rectangle row)
    {
        Rectangle face = FaceWell(row);
        int left = face.Right + FaceEdge + 8;
        int top = row.Bottom - Inset - FocusHeight - BarGap - HealthHeight - 2;
        return new Rectangle(left, top, row.Right - Inset - 4 - left, HealthHeight);
    }

    /// <summary>Focus bar rectangle: under the health bar.</summary>
    private static Rectangle FocusBar(Rectangle health) => new(health.X, health.Bottom + BarGap, health.Width, FocusHeight);

    /// <summary>Where the auras beside a row start.</summary>
    private static Point AurasAt(Rectangle row) => new(row.Right + AuraGap, row.Y + (row.Height - AuraRow.Box) / 2);

    /// <summary>Draws small death save pips in place of the Focus bar.</summary>
    private static void DrawDeathSaves(SpriteBatch spriteBatch, HudKit kit, FighterHudView member, Rectangle focus, float alpha)
    {
        const int pip = 6, gap = 3;
        int x = focus.X;
        for (int i = 0; i < 6; i++)
        {
            bool success = i < 3;
            int n = success ? i : i - 3;
            bool lit = success ? n < member.DeathSuccesses : n < member.DeathFailures;
            Color colour = !lit ? HudKit.BarBack : success ? HudKit.Good : HudKit.Bad;
            var box = new Rectangle(x, focus.Y, pip, pip);
            spriteBatch.Draw(kit.Pixel, new Rectangle(box.X - 1, box.Y - 1, box.Width + 2, box.Height + 2), HudKit.BarEdge * alpha);
            spriteBatch.Draw(kit.Pixel, box, colour * alpha);
            x += pip + gap + (i == 2 ? gap * 2 : 0);
        }
    }
}
