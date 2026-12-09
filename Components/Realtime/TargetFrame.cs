using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The target frame at the top center (11-combat.md §1): face on the right, name, type, AC, HP,
/// cast bar while casting, and auras underneath.
/// </summary>
/// <remarks>
/// AC sits at the end of the line under the name. An enemy gets a red frame, red health and a red
/// line along the top of the plate; an ally targeted for a heal gets the party frame and green. When
/// a boss is up, its wide frame takes the top center and the HUD moves this frame below it (via Top),
/// for an add or ally target.
/// </remarks>
public class TargetFrame : FighterFrame
{
    /// <summary>Frame width and default top, in screen pixels.</summary>
    public const int Width = 440;
    public const int DefaultTop = 16;

    /// <summary>Thickness of the colored line along the top of the plate, in screen pixels.</summary>
    private const int AccentHeight = 2;

    /// <summary>Frame top, in screen pixels. Moved under the boss frame when there is one.</summary>
    public int Top { get; set; } = DefaultTop;

    /// <inheritdoc />
    public override Rectangle Bounds => new((LegendQuestGame.ScreenWidth - Width) / 2, Top, Width, Height);

    /// <inheritdoc />
    protected override bool FaceRight => true;

    /// <inheritdoc />
    protected override string PortraitPiece(FighterHudView fighter) => fighter.Foe ? "portrait-foe" : "portrait-party";

    /// <inheritdoc />
    protected override void DrawAccent(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        Rectangle b = Bounds;
        Color colour = fighter.Foe ? HudKit.FoeHealth : HudKit.PartyHealth;
        spriteBatch.Draw(kit.Pixel, new Rectangle(b.X + HudPlate.Rim, b.Y + HudPlate.Rim, b.Width - HudPlate.Rim * 2, AccentHeight), colour * alpha);
    }

    /// <inheritdoc />
    protected override void DrawUnder(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter.Casting is not null) CastBar.DrawArt(spriteBatch, kit, CastArea(kit), fighter.Casting, fighter.Foe, alpha);
    }

    /// <inheritdoc />
    protected override void DrawUnderWords(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter.Casting is not null) CastBar.DrawWords(spriteBatch, kit, CastArea(kit), fighter.Casting, alpha);
    }

    /// <inheritdoc />
    protected override void DrawAside(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter.ArmourClass <= 0) return;
        Rectangle body = Body;
        Text.Draw(spriteBatch, kit.Small, ArmourClass(fighter), body.Right, LineTop, Palette.Bone * alpha, Palette.Shadow * alpha, rightAligned: true);
    }

    /// <inheritdoc />
    protected override float AsideWidth(HudKit kit, FighterHudView fighter) =>
        fighter.ArmourClass > 0 ? kit.Small.MeasureString(ArmourClass(fighter)).X + 12f : 0f;

    /// <summary>Cast bar rectangle: under the health, with room at the end for the lock.</summary>
    private Rectangle CastArea(HudKit kit)
    {
        Rectangle under = UnderBar(kit);
        return new Rectangle(under.X, under.Y, under.Width - 14, under.Height + 4);
    }

    /// <summary>AC text.</summary>
    private static string ArmourClass(FighterHudView fighter) => "AC " + fighter.ArmourClass.ToString(CultureInfo.InvariantCulture);
}
