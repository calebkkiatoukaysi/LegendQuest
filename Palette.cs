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

    /// <summary>What the screen fades through between rooms, scenes and the title, instead of black.</summary>
    public static readonly Color Fade = new(58, 34, 82);

    /// <summary>Deep plum for drop shadows under panels, figures and dice. Scale it down to soften it.</summary>
    public static readonly Color Shade = new(30, 14, 50);

    /// <summary>The fill behind the row the keys are on, and the fainter one under the mouse.</summary>
    public static readonly Color RowPicked = new Color(128, 122, 210) * 0.7f;
    public static readonly Color RowHover = new Color(128, 122, 210) * 0.32f;

    /// <summary>The fill behind a row that's just sitting in a list.</summary>
    public static readonly Color RowPlain = new Color(48, 42, 108) * 0.4f;

    /// <summary>A well set into a panel: a name box, a chip, a bar's empty track.</summary>
    public static readonly Color Well = new Color(48, 42, 108) * 0.85f;

    /// <summary>The tint for a skill icon that isn't unlocked yet. Lavender, so it fades instead of going grey.</summary>
    public static readonly Color Locked = new Color(206, 198, 240) * 0.45f;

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

    /// <summary>Cream marble (MARBLE in tools/ui_theme.py), its shade, and its deepest shade.</summary>
    public static readonly Color Marble = new(244, 232, 212);
    public static readonly Color MarbleShade = new(216, 196, 182);
    public static readonly Color MarbleDeep = new(166, 136, 152);

    /// <summary>The banner blue the buttons are enamelled in, lit and shaded.</summary>
    public static readonly Color Banner = new(84, 110, 210);
    public static readonly Color BannerLight = new(138, 170, 244);
    public static readonly Color BannerDeep = new(56, 74, 160);

    /// <summary>The sky-blue gem: its colour, shadow and glint.</summary>
    public static readonly Color SkyGem = new(104, 190, 246);
    public static readonly Color SkyGemDeep = new(44, 104, 186);
    public static readonly Color SkyGemGlint = new(232, 250, 255);

    /// <summary>Pink blossom: its colour, shadow and glint.</summary>
    public static readonly Color Blossom = new(244, 126, 168);
    public static readonly Color BlossomDeep = new(176, 58, 108);
    public static readonly Color BlossomGlint = new(255, 226, 236);

    /// <summary>The soft backing behind floating text: tooltips, toasts, banners.</summary>
    public static readonly Color Backing = new Color(48, 42, 108) * 0.88f;

    /// <summary>The outline round text drawn over the world.</summary>
    public static readonly Color Outline = new Color(30, 14, 50) * 0.85f;

    // HUD

    /// <summary>Party health, in and out of fights, and a foe's.</summary>
    public static readonly Color Health = new(110, 206, 104);
    public static readonly Color FoeHealth = new(226, 72, 58);

    /// <summary>The empty part of a bar: the enamel a step under the panel's fill.</summary>
    public static readonly Color BarWell = new(66, 60, 140);

    /// <summary>Lavender for what would be grey: a downed fighter's bar, a locked cast, a slot you can't use.</summary>
    public static readonly Color Faded = new(150, 140, 204);
    public static readonly Color FadedDeep = new(104, 92, 160);

    /// <summary>The drop shadow under a HUD plate.</summary>
    public static readonly Color PlateShadow = new Color(30, 14, 50) * 0.35f;
}
