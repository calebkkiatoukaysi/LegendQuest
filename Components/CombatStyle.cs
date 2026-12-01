using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Components;

/// <summary>
/// Combat look settings: bar, text and spell colors, the ranged weapon projectile, and the panel style.
/// </summary>
/// <remarks>
/// Colors follow the game's bright fantasy look. The static constructor throws on the first fight
/// if the projectile isn't on hud.png.
/// </remarks>
public static class CombatStyle
{
    /// <summary>Projectile for a ranged weapon attack.</summary>
    public const string Arrow = "arrow";

    /// <summary>Panel border layers, outside in: plum outline, marble, gold line. In screen pixels.</summary>
    private const int OutlineThickness = 2;
    private const int MarbleThickness = 2;
    private const int GoldThickness = 1;

    /// <summary>Party HP bar color.</summary>
    public static readonly Color PartyHealth = new(110, 206, 104);

    /// <summary>Enemy HP bar color.</summary>
    public static readonly Color FoeHealth = new(226, 72, 58);

    /// <summary>Light for non-damage spells (inspiration, blessing). The Soul-Bond's gold.</summary>
    public static readonly Color Blessing = new(255, 222, 128);

    /// <summary>Color of vines from a spell that roots someone in place.</summary>
    public static readonly Color Nature = new(132, 204, 92);

    /// <summary>Combat panel fill (log, cards, frames). Periwinkle, slightly see-through.</summary>
    public static readonly Color PanelFill = new Color(78, 72, 160) * 0.9f;

    /// <summary>Gold line inside the panel border. Same gold as the hotbar.</summary>
    public static readonly Color PanelRim = Palette.Trim;

    /// <summary>Marble border colors: lit top/left and shaded bottom/right.</summary>
    private static readonly Color MarbleLit = new(255, 251, 240);
    private static readonly Color MarbleShade = new(216, 196, 182);

    /// <summary>Color of enemy lines in the log, so they're easy to tell apart.</summary>
    public static readonly Color FoeLine = new(240, 164, 150);

    /// <summary>Color for Focus text (skill cost, Focus left). Light blue, readable on the panel.</summary>
    public static readonly Color FocusText = new(150, 200, 255);

    /// <summary>Color of the opportunist ring under an enemy, and the tint on a slot a skill would hit.</summary>
    public static readonly Color Threat = new(255, 132, 64);

    /// <summary>Checks that every projectile is on hud.png.</summary>
    /// <remarks>Throws on purpose.</remarks>
    static CombatStyle()
    {
        CombatIcons.Frames(Arrow);
    }

    /// <summary>Draws a combat panel: plum outline with rounded corners, marble border, gold line, and fill.</summary>
    /// <param name="spriteBatch">Screen-space, deferred batch.</param>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    /// <param name="area">Panel area, in screen pixels.</param>
    /// <param name="alpha">Opacity.</param>
    public static void DrawPanel(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area, float alpha)
    {
        int o = OutlineThickness, m = MarbleThickness, g = GoldThickness;
        Ring(spriteBatch, pixel, area, o, Palette.Plum * alpha, Palette.Plum * alpha, o);
        Rectangle marble = Deflate(area, o);
        Ring(spriteBatch, pixel, marble, m, MarbleLit * alpha, MarbleShade * alpha, 0);
        // Round the outline's corners by stepping one more pixel in over the marble.
        foreach (Point corner in new[] { new Point(marble.Left, marble.Top), new Point(marble.Right - 1, marble.Top), new Point(marble.Left, marble.Bottom - 1), new Point(marble.Right - 1, marble.Bottom - 1) })
            spriteBatch.Draw(pixel, new Rectangle(corner.X, corner.Y, 1, 1), Palette.Plum * alpha);
        Rectangle gold = Deflate(marble, m);
        Ring(spriteBatch, pixel, gold, g, PanelRim * alpha, Color.Lerp(PanelRim, new Color(150, 90, 40), 0.45f) * alpha, 0);
        spriteBatch.Draw(pixel, Deflate(gold, g), PanelFill * alpha);
    }

    /// <summary>Shrinks a rectangle by the same amount on every side.</summary>
    private static Rectangle Deflate(Rectangle area, int by) => new(area.X + by, area.Y + by, area.Width - by * 2, area.Height - by * 2);

    /// <summary>Draws a border just inside a rectangle: top/left in one color, bottom/right in another, with outer corners cut back.</summary>
    private static void Ring(SpriteBatch spriteBatch, Texture2D pixel, Rectangle area, int thickness, Color lit, Color shade, int cut)
    {
        int side = Math.Max(cut, thickness);
        spriteBatch.Draw(pixel, new Rectangle(area.Left + cut, area.Top, area.Width - cut * 2, thickness), lit);
        spriteBatch.Draw(pixel, new Rectangle(area.Left, area.Top + side, thickness, area.Height - side * 2), lit);
        spriteBatch.Draw(pixel, new Rectangle(area.Left + cut, area.Bottom - thickness, area.Width - cut * 2, thickness), shade);
        spriteBatch.Draw(pixel, new Rectangle(area.Right - thickness, area.Top + side, thickness, area.Height - side * 2), shade);
    }
}
