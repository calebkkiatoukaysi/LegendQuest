using System;
using System.Collections.Generic;

namespace LegendQuest.Characters;

/// <summary>
/// Every option a look can have, by name, in the order CharacterLook indexes them.
/// </summary>
/// <remarks>
/// Colors come from character-palettes.png. Faces, hair, beards, hats, ears, horns, tails, skirt
/// and cape come from the sheets in Content/Paperdoll. All made by tools/generate_paperdoll.py.
/// Each color list matches its block of rows in the palette PNG (CharacterPalettes checks this),
/// and layer lists use the script's sheet names. The first of each color list is the base youth.
/// </remarks>
public static class LookOptions
{
    /// <summary>Skin options.</summary>
    public static IReadOnlyList<string> Skins { get; } = new[] { "FAIR", "PORCELAIN", "GOLDEN", "TAN", "BROWN", "DEEP" };

    /// <summary>A line about each ancestry for the creation screen, in Ancestry order.</summary>
    public static IReadOnlyList<string> Peoples { get; } = new[]
    {
        "Adaptable, from every corner of Fable.",
        "Long-lived forest folk who remember old wars.",
        "Mountain clans, short and broad. Master smiths.",
        "Born of a pact with a fire spirit. Often mistrusted.",
        "Clans with a beast's ears and tail: wolf, hawk and bear.",
        "Small, lucky, and clever with tools.",
    };

    /// <summary>An ancestry's lines by Lineage index: horns for Emberkin, beasts for Wildkin, NONE for the rest.</summary>
    public static IReadOnlyList<string> Lineages(Ancestry ancestry) => ancestry switch
    {
        Ancestry.Emberkin => EmberkinHorns,
        Ancestry.Wildkin => WildkinLines,
        _ => NoLines,
    };

    /// <summary>Emberkin horn options.</summary>
    private static readonly string[] EmberkinHorns = { "CURLED HORNS", "SWEPT HORNS" };

    /// <summary>Wildkin line options.</summary>
    private static readonly string[] WildkinLines = { "WOLF", "HAWK", "BEAR" };

    /// <summary>Nothing to pick.</summary>
    private static readonly string[] NoLines = { "NONE" };

    /// <summary>
    /// How many hats from the start of the list crowds can wear: none, bandana, tricorn and helm. The
    /// crown, hood and circlet are for story characters. This also keeps old seeds giving the same looks.
    /// </summary>
    private const int CrowdHats = 4;

    /// <summary>Hat options. The first is none.</summary>
    /// <remarks>Saves store the index, so new hats only go at the end. The crown is King Leon's, the hood and circlet are Princess Elara's.</remarks>
    public static IReadOnlyList<Option> Hats { get; } = new Option[]
    {
        new("NONE", null), new("BANDANA", "hat-bandana"), new("TRICORN", "hat-tricorn"), new("HELM", "hat-helm"),
        new("CROWN", "hat-crown"), new("HOOD", "hat-hood", HidesHair: true), new("CIRCLET", "hat-circlet"),
    };

    /// <summary>Face options. The first is the body sheet's own; the rest each have a face-(name) sheet.</summary>
    public static IReadOnlyList<Option> Faces { get; } = new Option[]
    {
        new("BRIGHT", null), new("GENTLE", "face-gentle"), new("LASHED", "face-lashed"),
        new("STERN", "face-stern"), new("FRECKLED", "face-freckled"), new("SCARRED", "face-scarred"),
    };

    /// <summary>Eye colors.</summary>
    public static IReadOnlyList<string> Eyes { get; } = new[] { "BLUE", "BROWN", "GREEN", "AMBER", "GREY", "VIOLET" };

    /// <summary>Hair styles, each with its own sheet.</summary>
    public static IReadOnlyList<Option> Hair { get; } = new Option[]
    {
        new("TOUSLED", "hair-tousled"), new("CROPPED", "hair-cropped"), new("LONG", "hair-long"),
        new("TIED BACK", "hair-tail"), new("BRAIDED", "hair-braid"), new("BALD", "hair-bald"),
    };

    /// <summary>Hair colors.</summary>
    public static IReadOnlyList<string> HairColours { get; } = new[]
    {
        "CHESTNUT", "BLACK", "GOLD", "COPPER", "SILVER", "MIDNIGHT", "ROSE", "LAVENDER",
    };

    /// <summary>Beard options. The first is none.</summary>
    public static IReadOnlyList<Option> Beards { get; } = new Option[]
    {
        new("NONE", null), new("STUBBLE", "beard-stubble"), new("MOUSTACHE", "beard-moustache"),
        new("BEARD", "beard-beard"), new("FULL BEARD", "beard-full"),
    };

    /// <summary>Shirt dyes.</summary>
    public static IReadOnlyList<string> Shirts { get; } = new[] { "CREAM", "WHITE", "SKY", "BLUSH", "OAT" };

    /// <summary>Vest dyes.</summary>
    public static IReadOnlyList<string> Vests { get; } = new[]
    {
        "WOAD", "TEAL", "FOREST", "CRIMSON", "PLUM", "OCHRE", "CHARCOAL", "ROSE",
    };

    /// <summary>Breeches (part of the body sheet) or a skirt over them.</summary>
    public static IReadOnlyList<Option> Legs { get; } = new Option[] { new("BREECHES", null), new("SKIRT", "skirt") };

    /// <summary>Dyes for the breeches or skirt.</summary>
    public static IReadOnlyList<string> LegsColours { get; } = new[] { "BARK", "CHARCOAL", "NAVY", "OLIVE", "SAND", "WINE" };

    /// <summary>Cloak options. The first is none, the rest are cloak dyes on the cape.</summary>
    public static IReadOnlyList<string> Cloaks { get; } = new[]
    {
        "NONE", "WOAD", "CRIMSON", "TEAL", "CHARCOAL", "OCHRE", "LAVENDER",
    };

    /// <summary>Wraps an index into a list's range so out of range values still work.</summary>
    /// <param name="index">The index.</param>
    /// <param name="count">The list length.</param>
    public static int Wrap(int index, int count) => (index % count + count) % count;

    /// <summary>A random look for the creation screen's RANDOM button.</summary>
    public static CharacterLook Random(Random random)
    {
        var ancestry = (Ancestry)random.Next(Enum.GetValues<Ancestry>().Length);
        return new CharacterLook
        {
            Ancestry = ancestry,
            Lineage = random.Next(Lineages(ancestry).Count),
            Skin = random.Next(Skins.Count),
            Face = random.Next(Faces.Count),
            Eyes = random.Next(Eyes.Count),
            Hair = random.Next(Hair.Count),
            HairColour = random.Next(HairColours.Count),
            // Most people don't have a beard or a hat.
            Beard = random.Next(3) == 0 ? random.Next(1, Beards.Count) : 0,
            Hat = random.Next(4) == 0 ? random.Next(1, CrowdHats) : 0,
            Shirt = random.Next(Shirts.Count),
            Vest = random.Next(Vests.Count),
            Legs = random.Next(Legs.Count),
            LegsColour = random.Next(LegsColours.Count),
            Cloak = random.Next(2) == 0 ? 0 : random.Next(1, Cloaks.Count),
        };
    }

    /// <summary>An option that may have its own sheet in Content/Paperdoll.</summary>
    /// <param name="Name">Name shown on screen.</param>
    /// <param name="Sheet">Its sheet, or null for none.</param>
    /// <param name="HidesHair">Whether it covers the whole head so the hair and ears aren't drawn. Only the hood does.</param>
    public sealed record Option(string Name, string Sheet, bool HidesHair = false);
}
