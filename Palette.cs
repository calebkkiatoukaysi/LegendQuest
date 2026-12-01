using Microsoft.Xna.Framework;

namespace LegendQuest;

/// <summary>
/// Colors and shadows used by more than one screen. Colors only one class uses stay in that class.
/// </summary>
/// <remarks>
/// The UI matches the title painting: cream marble and gold around periwinkle enamel, sky-blue gems,
/// and plum instead of black for outlines, shadows and veils. tools/ui_theme.py has the same colors
/// for the art its scripts draw (panel, buttons, slots, hotbar).
/// </remarks>
public static class Palette
{
    /// <summary>How far text shadows sit down and right of the text.</summary>
    public static readonly Vector2 ShadowOffset = new(2f, 2f);

    /// <summary>The plum used instead of black: outlines, shadows, veils.</summary>
    public static readonly Color Plum = new(58, 34, 82);

    /// <summary>The normal text shadow. Deep plum so it's soft instead of harsh.</summary>
    public static readonly Color Shadow = new Color(30, 14, 50) * 0.6f;

    /// <summary>A bit heavier, for the forms over the title screen.</summary>
    public static readonly Color FormShadow = new Color(30, 14, 50) * 0.7f;

    /// <summary>Heavier still, for button labels on lit plates.</summary>
    public static readonly Color LabelShadow = new Color(30, 14, 50) * 0.75f;

    /// <summary>The veil forms put over the screen. Twilight violet so the room dims to dusk instead of going dark.</summary>
    public static readonly Color Veil = new(44, 30, 82);

    /// <summary>Panel enamel fill (ENAMEL in tools/ui_theme.py), a deeper shade, and its light lip.</summary>
    public static readonly Color Enamel = new(86, 80, 168);
    public static readonly Color EnamelDeep = new(48, 42, 108);
    public static readonly Color EnamelLight = new(128, 122, 210);

    /// <summary>The gold used for frames.</summary>
    public static readonly Color Trim = new(246, 198, 96);

    /// <summary>A form's heading.</summary>
    public static readonly Color Heading = new(255, 246, 226);

    /// <summary>The soft lavender line under a form's heading that explains it.</summary>
    public static readonly Color Note = new(206, 198, 240);

    /// <summary>Sunlight, for moving forward: start, continue, resume.</summary>
    public static readonly Color Torch = new(255, 196, 92);

    /// <summary>Rose red, for anything final or that can't be undone: quitting, erasing.</summary>
    public static readonly Color Ember = new(250, 112, 128);

    /// <summary>Cream, for choices that don't commit you to anything.</summary>
    public static readonly Color Bone = new(252, 246, 236);

    /// <summary>Narrator lines. A bit cooler than speech.</summary>
    public static readonly Color Narration = new(216, 228, 255);

    /// <summary>Gold for the Soul-Bond, a pass, and anything royal.</summary>
    public static readonly Color Gold = new(255, 214, 108);

    /// <summary>Dark text on something pale, like the number on a die.</summary>
    public static readonly Color Ink = new(34, 26, 48);
}
