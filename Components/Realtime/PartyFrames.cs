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
/// A row is hud.png's portrait frame with a plate beside it, the same shape as a party card outside
/// a fight (PartyStrip). Clicking a row targets that ally (for heals), so At returns the row under
/// the mouse. The targeted ally's row has a gold edge, and the row under the mouse a torchlight one.
/// When downed, the face fades, the health bar says DOWN, and death saves replace the Focus bar. When out of the fight, the whole row dims. Low
/// health pulses. Auras beside a row have no timers to keep rows short; hovering one shows its
/// tooltip with the time.
/// </remarks>
public class PartyFrames
{
    /// <summary>Row position, size and gap, in screen pixels.</summary>
    public const int Left = PlayerFrame.Left;
    public const int Width = 262;
    public const int RowHeight = 66;
    public const int RowGap = 4;

    /// <summary>Portrait frame scale, and how far the plate tucks under it, in screen pixels.</summary>
    public const float FaceScale = 2f;
    public const int Tuck = 6;

    /// <summary>Top offset of the name, and of the health bar, in a row.</summary>
    public const int NameDrop = 6;
    public const int HealthDrop = 33;

    /// <summary>Health bar height, Focus bar height, and the gap between.</summary>
    public const int HealthHeight = 14;
    private const int FocusHeight = 6;
    private const int BarGap = 2;

    /// <summary>Max auras beside a row, and the gap between the row and them.</summary>
    private const int AurasBeside = 5;
    private const int AuraGap = 6;

    /// <summary>Opacity of a row for someone out of the fight.</summary>
    private const float OutDim = 0.5f;

    /// <summary>Edge width around the targeted ally's row and the row under the mouse, and the hovered edge's strength. Same as a party card's outside a fight.</summary>
    private const int EdgeWidth = 2;
    private const float HoverStrength = 0.75f;

    private const string Down = "DOWN";

    private readonly HealthLag _lag = new();

    /// <summary>The row under the mouse, or -1. The HUD sets this each frame.</summary>
    public int Hovered { get; set; } = -1;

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

    /// <summary>Draws each row: plate, face, bars or death saves, and auras. Use a point-sampled batch.</summary>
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
            Rectangle frame = FaceFrame(row);
            kit.Plate(spriteBatch, PlateOf(row), a);
            Rectangle edge = PlateOf(row);
            edge.Inflate(EdgeWidth, EdgeWidth);
            if (member.IsTarget) kit.Edge(spriteBatch, edge, EdgeWidth, Palette.Gold * a);
            else if (i == Hovered) kit.Edge(spriteBatch, edge, EdgeWidth, Palette.Torch * (HoverStrength * a));

            kit.Art.Piece(spriteBatch, member.IsTarget ? "portrait-current" : "portrait-party", frame.Location.ToVector2(), FaceScale, Color.White * a);
            HudKit.Face(spriteBatch, member.Portrait, FaceWell(frame), HudKit.FaceTint(member.IsDown, member.IsOut) * a);

            Rectangle health = HealthBar(row);
            float share = member.IsDown ? 0f : member.HealthShare;
            float lag = member.IsDown ? 0f : _lag.Step(member.Id, share, kit.Delta);
            kit.Bar(spriteBatch, health, member.IsDown ? 1f : 0f, HudKit.DownBar, a);
            Rectangle inside = HudKit.Inside(health);
            kit.Fill(spriteBatch, inside, share, lag, HudKit.Lag, a * 0.85f);
            kit.Fill(spriteBatch, inside, 0f, share, kit.HealthFill(HudKit.PartyHealth, share), a);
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
            Rectangle health = HealthBar(row);
            Text.Draw(spriteBatch, kit.Words, member.Name.ToUpperInvariant(), health.X, row.Y + NameDrop, (member.IsTarget ? Palette.Gold : Palette.Heading) * a,
                Palette.Shadow * a, width: health.Width);
            string hp = member.IsDown ? Down : member.Hp.ToString(CultureInfo.InvariantCulture) + " / " + member.MaxHp.ToString(CultureInfo.InvariantCulture);
            HudKit.Outlined(spriteBatch, kit.Small, hp, health.Center.ToVector2(), (member.IsDown ? Palette.Ember : Color.White) * a, a, align: 0.5f, middle: true);
            AuraRow.DrawWords(spriteBatch, kit, Shown(member.Auras), AurasAt(row), AurasBeside, false, a);
        }
    }

    /// <summary>Clears the health lags, for a new fight.</summary>
    public void Reset() => _lag.Clear();

    /// <summary>The portrait frame of a row: hud.png's at 2x on its left end. PartyStrip's cards use the same shape.</summary>
    public static Rectangle FaceFrame(Rectangle row)
    {
        Rectangle piece = CombatIcons.Piece("portrait-party");
        int w = (int)(piece.Width * FaceScale), h = (int)(piece.Height * FaceScale);
        return new Rectangle(row.X, row.Y + (row.Height - h) / 2, w, h);
    }

    /// <summary>The well inside a portrait frame, where the face goes.</summary>
    public static Rectangle FaceWell(Rectangle frame)
    {
        int inset = (int)(CombatIcons.FrameInset * FaceScale);
        return new Rectangle(frame.X + inset, frame.Y + inset, (int)(CombatArt.Bust.Width * FaceScale), (int)(CombatArt.Bust.Height * FaceScale));
    }

    /// <summary>The plate of a row, beside the portrait frame and tucked a little under it.</summary>
    public static Rectangle PlateOf(Rectangle row)
    {
        int left = FaceFrame(row).Right - Tuck;
        return new Rectangle(left, row.Y, row.Right - left, row.Height);
    }

    /// <summary>Health bar rectangle of a row: under the name, on the plate.</summary>
    public static Rectangle HealthBar(Rectangle row)
    {
        Rectangle plate = PlateOf(row);
        int left = plate.X + Tuck + HudPlate.Lip - 4;
        return new Rectangle(left, row.Y + HealthDrop, plate.Right - HudPlate.Lip - left, HealthHeight);
    }

    /// <summary>The auras that fit beside a row.</summary>
    private static IReadOnlyList<AuraView> Shown(IReadOnlyList<AuraView> auras)
    {
        if (auras is null) return Array.Empty<AuraView>();
        if (auras.Count <= AurasBeside) return auras;
        var shown = new AuraView[AurasBeside];
        for (int i = 0; i < AurasBeside; i++) shown[i] = auras[i];
        return shown;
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
