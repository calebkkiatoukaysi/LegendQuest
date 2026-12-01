using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// Dye colors for the painted characters: skin, hair and eyes for the face, and Base and Trim for
/// their clothes. A look stores an index into each list, 0 meaning as painted.
/// </summary>
/// <remarks>
/// Each part's mask (tools/import_parts.py) marks where its skin, hair, eyes, Base and Trim are and
/// the color each was painted. A dye maps that color to the swatch and shades the rest of the
/// channel the same way (RigComposer.Dye), so cel shading and linework stay. Skin is tinted by
/// ratio instead, like the faces' own skins, so it keeps the warm shadows.
/// </remarks>
public static class Swatches
{
    /// <summary>One swatch: its creation screen name and color.</summary>
    /// <param name="Name">Name, in capitals.</param>
    /// <param name="Colour">Color, opaque.</param>
    public sealed record Swatch(string Name, Color Colour);

    /// <summary>Skin tones, palest to deepest, then Stoneborn grey and Emberkin ember.</summary>
    public static IReadOnlyList<Swatch> Skin { get; } = new Swatch[]
    {
        new("PORCELAIN", new Color(250, 222, 206)), new("FAIR", new Color(243, 204, 178)), new("PEACH", new Color(236, 188, 152)),
        new("GOLDEN", new Color(226, 176, 124)), new("TAN", new Color(210, 152, 104)), new("OLIVE", new Color(190, 146, 100)),
        new("BRONZE", new Color(166, 112, 74)), new("BROWN", new Color(132, 86, 58)), new("UMBER", new Color(102, 66, 46)),
        new("DEEP", new Color(78, 50, 36)), new("STONE", new Color(168, 160, 158)), new("EMBER", new Color(196, 96, 72)),
    };

    /// <summary>Hair colors, natural ones first.</summary>
    public static IReadOnlyList<Swatch> Hair { get; } = new Swatch[]
    {
        new("BLACK", new Color(34, 30, 34)), new("DARK BROWN", new Color(68, 44, 30)), new("CHESTNUT", new Color(118, 70, 40)),
        new("AUBURN", new Color(148, 62, 36)), new("COPPER", new Color(194, 98, 46)), new("HONEY", new Color(196, 142, 72)),
        new("GOLD", new Color(226, 184, 96)), new("PLATINUM", new Color(236, 226, 200)), new("SILVER", new Color(196, 200, 210)),
        new("WHITE", new Color(244, 244, 248)), new("ROSE", new Color(228, 122, 164)), new("LAVENDER", new Color(172, 140, 222)),
        new("MIDNIGHT", new Color(42, 56, 112)), new("TEAL", new Color(40, 142, 150)), new("CRIMSON", new Color(170, 30, 46)),
    };

    /// <summary>Eye colors.</summary>
    public static IReadOnlyList<Swatch> Eyes { get; } = new Swatch[]
    {
        new("BLUE", new Color(60, 120, 210)), new("SKY", new Color(110, 180, 236)), new("GREEN", new Color(66, 150, 84)),
        new("HAZEL", new Color(140, 120, 60)), new("BROWN", new Color(110, 66, 36)), new("AMBER", new Color(214, 140, 40)),
        new("GREY", new Color(140, 150, 160)), new("VIOLET", new Color(150, 90, 210)), new("RED", new Color(196, 40, 48)),
        new("GOLD", new Color(232, 192, 70)),
    };

    /// <summary>Cloth and metal colors for Base and Trim.</summary>
    public static IReadOnlyList<Swatch> Cloth { get; } = new Swatch[]
    {
        new("CRIMSON", new Color(150, 28, 40)), new("SCARLET", new Color(206, 46, 44)), new("EMBER", new Color(214, 96, 40)),
        new("OCHRE", new Color(200, 146, 50)), new("GOLD", new Color(222, 176, 70)), new("OLIVE", new Color(118, 120, 52)),
        new("FOREST", new Color(40, 98, 58)), new("MOSS", new Color(96, 140, 70)), new("TEAL", new Color(30, 128, 134)),
        new("SKY", new Color(96, 160, 220)), new("WOAD", new Color(52, 86, 164)), new("NAVY", new Color(36, 52, 104)),
        new("VIOLET", new Color(110, 64, 170)), new("PLUM", new Color(110, 40, 92)), new("ROSE", new Color(214, 110, 150)),
        new("IVORY", new Color(232, 222, 196)), new("SAND", new Color(196, 170, 128)), new("BROWN", new Color(110, 72, 44)),
        new("ASH", new Color(150, 150, 156)), new("CHARCOAL", new Color(58, 58, 66)), new("SILVER", new Color(200, 204, 214)),
        new("BRASS", new Color(184, 150, 80)),
    };

    /// <summary>The color for a look's index: null for 0 (as painted), otherwise swatch n, wrapping around.</summary>
    /// <param name="list">The list.</param>
    /// <param name="number">The look's index.</param>
    public static Color? Pick(IReadOnlyList<Swatch> list, int number) => number <= 0 ? null : list[(number - 1) % list.Count].Colour;

    /// <summary>The color of a named swatch, or null if the name is missing or not found.</summary>
    /// <param name="list">The list.</param>
    /// <param name="name">The swatch name, as Story/13-art-prompts.md §7 gives it.</param>
    public static Color? Named(IReadOnlyList<Swatch> list, string name)
    {
        if (name is null) return null;
        foreach (Swatch swatch in list)
            if (swatch.Name == name) return swatch.Colour;
        return null;
    }

    /// <summary>A swatch's name for a look's index. AS PAINTED for 0.</summary>
    /// <param name="list">The list.</param>
    /// <param name="number">The look's index.</param>
    public static string NameOf(IReadOnlyList<Swatch> list, int number) => number <= 0 ? "AS PAINTED" : list[(number - 1) % list.Count].Name;

    /// <summary>A color as six hex digits, or a dash for none. Used in an outfit's Key.</summary>
    /// <param name="colour">The color, or null.</param>
    public static string Hex(Color? colour) =>
        colour is Color c ? c.R.ToString("x2", CultureInfo.InvariantCulture) + c.G.ToString("x2", CultureInfo.InvariantCulture) + c.B.ToString("x2", CultureInfo.InvariantCulture) : "-";
}

/// <summary>Dye colors for a painted figure. Null leaves that one as painted.</summary>
/// <param name="Skin">Skin, body and face.</param>
/// <param name="Hair">Hair, eyebrows and beard.</param>
/// <param name="Eyes">Eyes.</param>
/// <param name="Base">The main material of their clothes.</param>
/// <param name="Trim">The second material of their clothes.</param>
public readonly record struct Tints(Color? Skin, Color? Hair, Color? Eyes, Color? Base, Color? Trim)
{
    /// <summary>The colors a look picks.</summary>
    public static Tints Of(CharacterLook look) => look is null ? default : new Tints(
        Swatches.Pick(Swatches.Skin, look.SkinTint), Swatches.Pick(Swatches.Hair, look.HairTint), Swatches.Pick(Swatches.Eyes, look.EyeTint),
        Swatches.Pick(Swatches.Cloth, look.BaseTint), Swatches.Pick(Swatches.Cloth, look.TrimTint));

    /// <summary>The colors a recipe names (Story/13-art-prompts.md §7): skin, hair and eyes.</summary>
    /// <param name="named">Maps any of "skin", "hair" and "eyes" to swatch names. Null for none.</param>
    public static Tints Named(IReadOnlyDictionary<string, string> named) => named is null ? default : new Tints(
        Swatches.Named(Swatches.Skin, named.GetValueOrDefault("skin")), Swatches.Named(Swatches.Hair, named.GetValueOrDefault("hair")),
        Swatches.Named(Swatches.Eyes, named.GetValueOrDefault("eyes")), null, null);

    /// <summary>These colors, falling back to another set wherever these are left as painted. Used for a look over its recipe.</summary>
    /// <param name="under">The fallback colors.</param>
    public Tints Over(Tints under) => new(Skin ?? under.Skin, Hair ?? under.Hair, Eyes ?? under.Eyes, Base ?? under.Base, Trim ?? under.Trim);

    /// <summary>All five, for an outfit's Key.</summary>
    public string Key => string.Join(",", Swatches.Hex(Skin), Swatches.Hex(Hair), Swatches.Hex(Eyes), Swatches.Hex(Base), Swatches.Hex(Trim));
}
