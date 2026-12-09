using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// Shared base for the player and target frames: a plate with a portrait at one end, the name and
/// subtitle, a health bar with damage lag and numbers, and the aura row under the plate.
/// </summary>
/// <remarks>
/// The player frame (PlayerFrame) has the face on the left and the Focus bar under health. The
/// target frame (TargetFrame) has it on the right, AC by the name, and the cast bar under health.
/// When downed, the health bar goes lavender and says DOWN, and the three death saves replace the bar
/// under it. Temp HP shows as a pale shield at the end of the health bar, with its number after the HP.
/// A party member's health pulses when it's low.
/// </remarks>
public abstract class FighterFrame
{
    /// <summary>Plate height, inner inset and spacing between parts, in screen pixels.</summary>
    public const int Height = 108;
    protected const int Inset = HudPlate.Lip;
    protected const int Spacing = 4;

    /// <summary>Portrait frame scale.</summary>
    private const float PortraitScale = 2f;

    /// <summary>Top offsets of the name and the subtitle line, and how far the bars sit above the plate's bottom, in screen pixels.</summary>
    private const int NameDrop = 7;
    private const int LineDrop = 34;
    private const int BarsRise = 16;

    /// <summary>Heights of the health bar and the bar under it, in screen pixels.</summary>
    protected const int HealthHeight = 18;
    protected const int UnderHeight = 12;

    /// <summary>Gap below the plate to the aura row, and auras per row.</summary>
    private const int AuraDrop = 8;
    protected const int AurasPerRow = 10;

    /// <summary>Text on a downed health bar.</summary>
    private const string Down = "DOWN";

    /// <summary>Gap between death save sockets.</summary>
    private const int SaveGap = 3;

    private readonly HealthLag _lag = new();

    /// <summary>Plate rectangle on screen.</summary>
    public abstract Rectangle Bounds { get; }

    /// <summary>Whether the face is on the right end instead of the left.</summary>
    protected abstract bool FaceRight { get; }

    /// <summary>The portrait frame's hud.png piece.</summary>
    protected abstract string PortraitPiece(FighterHudView fighter);

    /// <summary>Portrait frame rectangle.</summary>
    protected Rectangle PortraitFrame
    {
        get
        {
            Rectangle piece = CombatIcons.Piece("portrait-current");
            int w = (int)(piece.Width * PortraitScale), h = (int)(piece.Height * PortraitScale);
            Rectangle b = Bounds;
            return new Rectangle(FaceRight ? b.Right - Inset - w : b.X + Inset, b.Y + (b.Height - h) / 2, w, h);
        }
    }

    /// <summary>Area for the text and bars: the panel minus the portrait.</summary>
    protected Rectangle Body
    {
        get
        {
            Rectangle b = Bounds, p = PortraitFrame;
            int left = FaceRight ? b.X + Inset : p.Right + Inset;
            int right = FaceRight ? p.X - Inset : b.Right - Inset;
            return new Rectangle(left, b.Y + NameDrop, right - left, b.Height - NameDrop - BarsRise);
        }
    }

    /// <summary>Health bar rectangle: above the under bar, at the bottom of the plate.</summary>
    protected Rectangle HealthBar(HudKit kit)
    {
        Rectangle body = Body;
        return new Rectangle(body.X, Bounds.Bottom - BarsRise - UnderHeight - Spacing - HealthHeight, body.Width, HealthHeight);
    }

    /// <summary>Top of the subtitle line under the name.</summary>
    protected int LineTop => Bounds.Y + LineDrop;

    /// <summary>Rectangle of the bar under the health: Focus, cast, or death saves.</summary>
    protected Rectangle UnderBar(HudKit kit)
    {
        Rectangle health = HealthBar(kit);
        return new Rectangle(health.X, health.Bottom + Spacing, health.Width, UnderHeight);
    }

    /// <summary>Where the aura row starts: under the plate, on the face's side.</summary>
    public Point AurasAt => new(FaceRight ? Bounds.Right : Bounds.X, Bounds.Bottom + AuraDrop);

    /// <summary>Bottom of the aura row under the frame, timers included. Whatever goes below starts here.</summary>
    public int AurasBottom(FighterHudView fighter) => AurasAt.Y + AuraRow.Height(fighter?.Auras?.Count ?? 0, AurasPerRow, true);

    /// <summary>Screen area of the aura row under the frame, timers included, or an empty rectangle for none.</summary>
    public Rectangle AuraArea(FighterHudView fighter) => AuraRow.Area(fighter?.Auras?.Count ?? 0, AurasAt, AurasPerRow, true, FaceRight);

    /// <summary>The aura under the mouse, or null.</summary>
    public AuraView AuraAt(Point mouse, FighterHudView fighter)
    {
        if (fighter?.Auras is null) return null;
        int i = AuraRow.At(mouse, fighter.Auras.Count, AurasAt, AurasPerRow, true, FaceRight);
        return i >= 0 ? fighter.Auras[i] : null;
    }

    /// <summary>Clears the health lags, for a new fight.</summary>
    public void Reset() => _lag.Clear();

    /// <summary>Sets a health lag directly, for a screenshot of a hit just taken.</summary>
    /// <param name="id">Character id.</param>
    /// <param name="was">Health before the hit, 0 to 1.</param>
    /// <param name="share">Health now, 0 to 1.</param>
    public void ShowHit(string id, float was, float share) => _lag.Set(id, was, share);

    /// <summary>Draws the plate, face, bars and aura row. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="fighter">The fighter, or null for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter is null) return;
        kit.Plate(spriteBatch, Bounds, alpha);
        DrawAccent(spriteBatch, kit, fighter, alpha);

        Rectangle frame = PortraitFrame;
        kit.Art.Piece(spriteBatch, PortraitPiece(fighter), frame.Location.ToVector2(), PortraitScale, Color.White * alpha);
        int inset = (int)(CombatIcons.FrameInset * PortraitScale);
        var well = new Rectangle(frame.X + inset, frame.Y + inset, (int)(CombatArt.Bust.Width * PortraitScale), (int)(CombatArt.Bust.Height * PortraitScale));
        HudKit.Face(spriteBatch, fighter.Portrait, well, HudKit.FaceTint(fighter.IsDown, fighter.IsOut) * alpha);

        DrawHealth(spriteBatch, kit, fighter, alpha);
        if (fighter.IsDown) DrawDeathSaves(spriteBatch, kit, fighter, alpha);
        else DrawUnder(spriteBatch, kit, fighter, alpha);

        AuraRow.DrawArt(spriteBatch, kit, fighter.Auras, AurasAt, AurasPerRow, true, alpha, FaceRight);
    }

    /// <summary>Draws the name, subtitle, bar numbers and aura timers. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="kit">Shared HUD art.</param>
    /// <param name="fighter">The fighter, or null for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter is null) return;
        Rectangle body = Body;
        Color name = fighter.Foe ? CombatStyle.FoeLine : Palette.Heading;
        Text.Draw(spriteBatch, kit.Words, fighter.Name.ToUpperInvariant(), body.X, body.Y, name * alpha, Palette.Shadow * alpha, width: body.Width);
        if (fighter.Line is not null)
            Text.Draw(spriteBatch, kit.Small, fighter.Line.ToUpperInvariant(), body.X, LineTop, Palette.Note * alpha, Palette.Shadow * alpha,
                width: body.Width - AsideWidth(kit, fighter));
        DrawAside(spriteBatch, kit, fighter, alpha);

        Rectangle health = HealthBar(kit);
        if (fighter.IsDown)
        {
            HudKit.Outlined(spriteBatch, kit.Small, Down, health.Center.ToVector2(), Palette.Ember * alpha, alpha, align: 0.5f, middle: true);
        }
        else
        {
            string hp = fighter.Hp.ToString("N0", CultureInfo.InvariantCulture) + " / " + fighter.MaxHp.ToString("N0", CultureInfo.InvariantCulture);
            if (fighter.TempHp > 0) hp += "  +" + fighter.TempHp.ToString(CultureInfo.InvariantCulture);
            HudKit.Outlined(spriteBatch, kit.Small, hp, health.Center.ToVector2(), Color.White * alpha, alpha, align: 0.5f, middle: true);
        }
        if (!fighter.IsDown) DrawUnderWords(spriteBatch, kit, fighter, alpha);

        AuraRow.DrawWords(spriteBatch, kit, fighter.Auras, AurasAt, AurasPerRow, true, alpha, FaceRight);
    }

    /// <summary>Draws the bar under health: Focus for the player, cast for the target.</summary>
    protected abstract void DrawUnder(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha);

    /// <summary>Draws the numbers on the bar under health.</summary>
    protected abstract void DrawUnderWords(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha);

    /// <summary>Draws a mark on the plate under the art (the target's colored line).</summary>
    protected virtual void DrawAccent(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha) { }

    /// <summary>Draws anything at the far end of the name row (the target's AC).</summary>
    protected virtual void DrawAside(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha) { }

    /// <summary>Width of whatever's at the far end of the name row, so the subtitle doesn't overlap it.</summary>
    protected virtual float AsideWidth(HudKit kit, FighterHudView fighter) => 0f;

    /// <summary>Draws the health bar: lag, fill (pulsing when a party member is low), temp HP at the end, lavender when down.</summary>
    private void DrawHealth(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        Rectangle bar = HealthBar(kit);
        float share = fighter.IsDown ? 0f : fighter.HealthShare;
        float lag = fighter.IsDown ? 0f : _lag.Step(fighter.Id, share, kit.Delta);
        kit.Bar(spriteBatch, bar, fighter.IsDown ? 1f : 0f, HudKit.DownBar, alpha);
        Rectangle inside = HudKit.Inside(bar);
        kit.Fill(spriteBatch, inside, share, lag, HudKit.Lag, alpha * 0.85f);
        kit.Fill(spriteBatch, inside, 0f, share, fighter.Foe ? HudKit.FoeHealth : kit.HealthFill(HudKit.PartyHealth, share), alpha);
        if (fighter.TempHp > 0 && fighter.MaxHp > 0)
        {
            float temp = (float)fighter.TempHp / fighter.MaxHp;
            float from = MathF.Min(share, 1f - temp);
            kit.Fill(spriteBatch, inside, from, from + temp, HudKit.TempHp, alpha * 0.9f);
        }
    }

    /// <summary>Draws the three death save successes and failures as hud.png sockets, in place of the under bar.</summary>
    private void DrawDeathSaves(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        Rectangle under = UnderBar(kit);
        Rectangle socket = CombatIcons.Piece("death-save-empty");
        int x = under.X;
        for (int i = 0; i < 3; i++, x += socket.Width + SaveGap)
            kit.Art.Piece(spriteBatch, i < fighter.DeathSuccesses ? "death-save-success" : "death-save-empty", new Vector2(x, under.Y + 1), 1f, Color.White * alpha);
        x += socket.Width;
        for (int i = 0; i < 3; i++, x += socket.Width + SaveGap)
            kit.Art.Piece(spriteBatch, i < fighter.DeathFailures ? "death-save-failure" : "death-save-empty", new Vector2(x, under.Y + 1), 1f, Color.White * alpha);
    }
}
