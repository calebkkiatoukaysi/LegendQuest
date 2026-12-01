using System;

namespace LegendQuest.Characters;

/// <summary>
/// The .json tools/import_character.py writes next to each imported picture: size, feet position,
/// head box for portraits, build, kind, and the original ChatGPT image size.
/// </summary>
/// <remarks>
/// All numbers are in the picture's pixels, where a standard adult is ImportedArt.FileHeight tall.
/// The feet point is the middle of the soles, and the picture is drawn from there. Read and checked
/// at startup.
/// </remarks>
/// <param name="Id">Whose picture it is. Also the file name.</param>
/// <param name="Build">Build it was scaled as: small, stout, standard, lean or big.</param>
/// <param name="Kind">Person or creature.</param>
/// <param name="Size">Picture width and height.</param>
/// <param name="Feet">Feet position: x, and y at the bottom of the soles.</param>
/// <param name="Head">Head box from the top of the head to the neck: left, top, width, height.</param>
/// <param name="Source">Width and height of the original ChatGPT image.</param>
public sealed record ImportedArtInfo(string Id, string Build, string Kind, int[] Size, float[] Feet, int[] Head, int[] Source)
{
    /// <summary>Valid builds.</summary>
    private static readonly string[] Builds = { "small", "stout", "standard", "lean", "big" };

    /// <summary>Whether it's a creature. A creature's shadow is based on its length instead of height.</summary>
    public bool Creature => Kind == "creature";

    /// <summary>Returns what's wrong with it, or null if it's valid.</summary>
    public string Problem()
    {
        if (Array.IndexOf(Builds, Build) < 0) return $"has the build {Build}, which isn't one of {string.Join(", ", Builds)}";
        if (Kind is not ("person" or "creature")) return $"is a {Kind}, not a person or a creature";
        if (Size is not { Length: 2 } || Size[0] <= 0 || Size[1] <= 0) return "has no size";
        if (Feet is not { Length: 2 } || Feet[0] < 0f || Feet[0] > Size[0] || Feet[1] <= 0f || Feet[1] > Size[1])
            return "has its feet outside the picture";
        if (Head is not { Length: 4 } || Head[2] <= 0 || Head[3] <= 0 || Head[0] < 0 || Head[1] < 0 || Head[0] + Head[2] > Size[0] || Head[1] + Head[3] > Size[1])
            return "has a head box that's nothing or isn't inside the picture";
        if (Source is not { Length: 2 } || Source[0] <= 0 || Source[1] <= 0) return "doesn't say how big the picture it came from was";
        return null;
    }
}
