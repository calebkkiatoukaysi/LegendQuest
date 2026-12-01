using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The player frame in the top left (11-combat.md §1): face, name and class, HP, Focus, and auras
/// underneath with their timers.
/// </summary>
/// <remarks>
/// The Focus bar is blue with a tick every 10. The hovered slot's cost shows pale at the end, or
/// the whole bar goes red if there isn't enough. Passives are permanent auras, so they show in the
/// row with no timer.
/// </remarks>
public class PlayerFrame : FighterFrame
{
    /// <summary>Frame position and width, in screen pixels.</summary>
    public const int Left = 16;
    public const int Top = 16;
    public const int Width = 372;

    /// <summary>Focus per tick mark, and space on the right of the bar for its number.</summary>
    private const int FocusTick = 10;
    private const int NumberRoom = 34;

    /// <summary>Focus cost of the hovered slot, previewed on the Focus bar, or 0.</summary>
    public int Spend { get; set; }

    /// <inheritdoc />
    public override Rectangle Bounds => new(Left, Top, Width, Height);

    /// <inheritdoc />
    protected override bool FaceRight => false;

    /// <inheritdoc />
    protected override string PortraitPiece(FighterHudView fighter) => "portrait-current";

    /// <summary>Focus bar rectangle on screen, for a tutorial that points at it.</summary>
    public Rectangle FocusArea(HudKit kit) => FocusBar(kit);

    /// <summary>Focus bar rectangle: the under bar minus space for the number.</summary>
    private Rectangle FocusBar(HudKit kit)
    {
        Rectangle under = UnderBar(kit);
        return new Rectangle(under.X, under.Y, under.Width - NumberRoom, under.Height);
    }

    /// <inheritdoc />
    protected override void DrawUnder(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter.MaxFocus <= 0) return;
        Rectangle bar = FocusBar(kit);
        float have = MathHelper.Clamp((float)fighter.Focus / fighter.MaxFocus, 0f, 1f);
        float spend = MathHelper.Clamp((float)Spend / fighter.MaxFocus, 0f, 1f);
        kit.Bar(spriteBatch, bar, 0f, Color.Transparent, alpha);
        Rectangle inside = HudKit.Inside(bar);
        if (Spend > fighter.Focus)
        {
            kit.Fill(spriteBatch, inside, 0f, have, HudKit.Bad, alpha);
        }
        else
        {
            kit.Fill(spriteBatch, inside, 0f, have - spend, HudKit.Focus, alpha);
            kit.Fill(spriteBatch, inside, have - spend, have, Color.Lerp(HudKit.Focus, Color.White, 0.6f), alpha);
        }
        for (int i = FocusTick; i < fighter.MaxFocus; i += FocusTick)
        {
            int x = inside.X + (int)System.MathF.Round(inside.Width * (float)i / fighter.MaxFocus);
            spriteBatch.Draw(kit.Pixel, new Rectangle(x, inside.Y, 1, inside.Height), HudKit.BarEdge * (0.55f * alpha));
        }
    }

    /// <inheritdoc />
    protected override void DrawUnderWords(SpriteBatch spriteBatch, HudKit kit, FighterHudView fighter, float alpha)
    {
        if (fighter.MaxFocus <= 0) return;
        Rectangle bar = FocusBar(kit);
        Color colour = Spend > fighter.Focus ? Palette.Ember : CombatStyle.FocusText;
        HudKit.Outlined(spriteBatch, kit.Small, fighter.Focus.ToString(CultureInfo.InvariantCulture), new Vector2(UnderBar(kit).Right, bar.Center.Y),
            colour * alpha, alpha, align: 1f, middle: true);
    }
}
