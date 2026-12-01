using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The plain grey mannequin used for every walking person until ChatGPT's sprites for them are in
/// (docs/characters-for-ChatGPT.md). The skeleton still poses them and fight timing is the same.
/// Only the picture is a placeholder: flat grey limbs, near ones lighter, weapon and shield a
/// cooler grey, and a dark outline around the figure.
/// </summary>
/// <remarks>
/// <para>
/// Only ChatGPT art stays in the game. Everything else is a placeholder until ChatGPT paints it.
/// People were drawn by code (the pixel kit) or from Gemini paintings (the painted look), so
/// they're mannequins now. Anyone with their own sprite sheet (PeopleArt) is drawn from it as
/// before, and the beasts and dialogue portraits are already ChatGPT's. While this is on, the
/// painted look isn't offered and the world is always drawn as pixel art.
/// </para>
/// <para>
/// Set LQ_MANNEQUINS=0 to turn it off and see the code-drawn figures again.
/// </para>
/// </remarks>
public static class Mannequins
{
    /// <summary>Whether people without their own sprites are drawn as mannequins.</summary>
    public static bool On { get; } = Environment.GetEnvironmentVariable("LQ_MANNEQUINS") != "0";

    /// <summary>Outline color around the figure.</summary>
    public static readonly Color Outline = new(70, 64, 62);

    /// <summary>Color for a limb pixel (PixelPoser's limbs, 1 to 10), or for one where a limb in front crosses it.</summary>
    /// <param name="limb">The limb.</param>
    /// <param name="crossed">Whether a limb in front is next to this pixel, where the line between them goes.</param>
    public static Color Of(int limb, bool crossed)
    {
        Color colour = limb switch
        {
            6 => new Color(214, 206, 196),           // head
            5 => new Color(178, 170, 162),           // body
            1 or 3 => new Color(196, 188, 178),      // near arm and leg
            2 or 4 => new Color(150, 143, 136),      // far arm and leg
            7 => new Color(128, 120, 114),           // cape
            8 or 9 => new Color(132, 142, 158),      // weapon or shield
            _ => new Color(165, 158, 150),
        };
        return crossed ? Color.Lerp(colour, Outline, 0.35f) : colour;
    }
}
