using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The plain grey mannequin every walking person is drawn as until ChatGPT's own sprites for them
/// arrive (docs/characters-for-ChatGPT.md). The skeleton still poses them and the fight's timing is
/// unchanged; only the picture is a placeholder: each limb a flat grey, the near ones lighter, the
/// weapon and shield a cooler grey, and one dark outline round the whole figure.
/// </summary>
/// <remarks>
/// <para>
/// The owner's rule (2026-11-30): the game's art is ChatGPT's, and anything else is a placeholder
/// until ChatGPT paints it. The people were drawn by code (the pixel kit) or from Gemini's paintings
/// (the painted look), so they're mannequins now; someone with their own sprite sheet (PeopleArt)
/// is drawn from it as before, and the beasts and the dialogue portraits are ChatGPT's already.
/// While this is on, the painted look isn't offered: the world is always drawn as pixel art.
/// </para>
/// <para>
/// LQ_MANNEQUINS=0 in the environment turns it off, to look at the code-drawn figures again.
/// </para>
/// </remarks>
public static class Mannequins
{
    /// <summary>Whether people without their own sprites are drawn as mannequins.</summary>
    public static bool On { get; } = Environment.GetEnvironmentVariable("LQ_MANNEQUINS") != "0";

    /// <summary>The outline round the figure.</summary>
    public static readonly Color Outline = new(70, 64, 62);

    /// <summary>The colour of a pixel of a limb (PixelPoser's limbs, 1 to 10), and of one where a limb in front crosses it.</summary>
    /// <param name="limb">The limb.</param>
    /// <param name="crossed">Whether a limb in front of this one is beside it, where the line between them goes.</param>
    public static Color Of(int limb, bool crossed)
    {
        Color colour = limb switch
        {
            6 => new Color(214, 206, 196),           // the head
            5 => new Color(178, 170, 162),           // the body
            1 or 3 => new Color(196, 188, 178),      // the near arm and leg
            2 or 4 => new Color(150, 143, 136),      // the far arm and leg
            7 => new Color(128, 120, 114),           // a cape
            8 or 9 => new Color(132, 142, 158),      // a weapon or a shield
            _ => new Color(165, 158, 150),
        };
        return crossed ? Color.Lerp(colour, Outline, 0.35f) : colour;
    }
}
