using Microsoft.Xna.Framework;
using LegendQuest.Combat;

namespace LegendQuest.Components;

/// <summary>
/// Combat look settings: text and spell colors, and the ranged weapon projectile.
/// </summary>
/// <remarks>
/// Colors follow the game's bright fantasy look. Health colors are in Palette, since the party cards
/// use them outside fights too, and panels are HudPlate's. The static constructor throws on the first
/// fight if the projectile isn't on hud.png.
/// </remarks>
public static class CombatStyle
{
    /// <summary>Projectile for a ranged weapon attack.</summary>
    public const string Arrow = "arrow";

    /// <summary>Light for non-damage spells (inspiration, blessing). The Soul-Bond's gold.</summary>
    public static readonly Color Blessing = new(255, 222, 128);

    /// <summary>Color of vines from a spell that roots someone in place.</summary>
    public static readonly Color Nature = new(132, 204, 92);

    /// <summary>Color of enemy lines in the log, so they're easy to tell apart.</summary>
    public static readonly Color FoeLine = new(255, 178, 164);

    /// <summary>Color for Focus text (skill cost, Focus left). Light blue, readable on the panel.</summary>
    public static readonly Color FocusText = new(170, 214, 255);

    /// <summary>Color of the opportunist ring under an enemy, and the tint on a slot a skill would hit.</summary>
    public static readonly Color Threat = new(255, 132, 64);

    /// <summary>Checks that every projectile is on hud.png.</summary>
    /// <remarks>Throws on purpose.</remarks>
    static CombatStyle()
    {
        CombatIcons.Frames(Arrow);
    }
}
