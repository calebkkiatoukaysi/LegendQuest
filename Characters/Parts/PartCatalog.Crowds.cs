using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// Everyone else in the painted art: townsfolk, crowds, and cast members without their own recipe
/// yet. Each is built from shared parts (a set face, a library hair, work clothes, dyed) instead of
/// the old pixel figures.
/// </summary>
/// <remarks>
/// A crowd look comes from the person's id and name and never changes, so the same deckhand looks
/// the same every time. It picks a gender (from the name, else random), a face for their age (child
/// for a brat, elder for a grandmother), a hairstyle, clothes (by trade if the name says: see
/// CrowdClothes), and skin, hair, eye and clothing colors. Children and Hearthlings are small,
/// Stoneborn are stout. The game registers who needs one while loading (Crowd), and ImportedArt.Get
/// falls back to it (CrowdFigure), so rooms, scenes, fights and portraits all use it. Prewarm builds
/// them with the recipes so rooms don't stall.
/// </remarks>
public static partial class PartCatalog
{
    /// <summary>Words in a name that mark a woman, a man, a child, or someone old.</summary>
    private static readonly string[] WomanWords = { "woman", "wife", "girl", "lady", "maid", "mother", "sister", "widow", "matron", "grandmother", "granny", "aunt", "daughter", "nun", "queen", "duchess", "fishwife", "laundress", "seamstress", "barmaid", "her " };
    private static readonly string[] ManWords = { "man", "boy", "lad", "father", "brother", "son", "grandfather", "uncle", "king", "duke", "lord", "monk", "friar", "fisherman", "his " };
    private static readonly string[] ChildWords = { "child", "brat", "urchin", "boy", "girl", "kid", "lad ", "orphan", "little" };
    private static readonly string[] OldWords = { "old", "elder", "grand", "granny", "widow", "aged", "veteran" };

    /// <summary>Set faces by age (Story/13 §4.0 order): child, young, grown and old, for each base.</summary>
    private static readonly int[] ChildFaces = { 1 }, YoungFaces = { 2, 3, 4 }, GrownFaces = { 3, 4, 5, 6, 7, 8 }, OldFaces = { 9, 10 };

    /// <summary>Library hairstyles for crowds: shorter for men, longer for women (each on their own base).</summary>
    private static readonly int[] MenHairs = { 2, 3, 4, 5, 6, 7, 10, 13, 14, 17, 18, 19, 22, 24, 25, 26, 32, 42 };
    private static readonly int[] WomenHairs = { 15, 16, 18, 20, 21, 22, 23, 25, 27, 28, 29, 30, 31, 32, 33, 34, 35, 37, 38, 39, 40, 45 };

    /// <summary>
    /// Crowd clothing dyes (Swatches.Cloth indexes), everyday harbor town colors: earthy, muted base
    /// colors with slightly brighter trim. The vivid swatches are for the cast and the player.
    /// </summary>
    private static readonly int[] CrowdBases = { 4, 6, 7, 8, 11, 12, 14, 16, 17, 18, 19, 20, 22 };
    private static readonly int[] CrowdTrims = { 1, 4, 5, 6, 8, 9, 12, 16, 17, 18, 19, 20, 22 };

    /// <summary>
    /// Crowd clothes by trade, from the name (Story/13 §5's everyday armors): a deckhand gets sailor
    /// clothes, a porter a carrier's, a barmaid a tavern apron. Only clothes painted on their base are
    /// used. Otherwise they get everyday clothes.
    /// </summary>
    private static readonly (string[] Words, string[] Clothes)[] Trades =
    {
        (new[] { "sailor", "deckhand", "bosun", "cook", "rope", "dock", "fisher", "fishmonger", "gutter", "boatman", "lookout" }, new[] { "armor-sailor", "armor-fisher" }),
        (new[] { "porter", "carrier", "carter", "courier", "messenger", "runner" }, new[] { "armor-porter", "armor-courier", "armor-road" }),
        (new[] { "smith", "blacksmith", "apprentice", "farrier", "armourer" }, new[] { "armor-smith" }),
        (new[] { "baker", "innkeeper", "barmaid", "barkeep", "potboy", "tavern" }, new[] { "armor-baker", "armor-tavern", "armor-tavern-m" }),
        (new[] { "bard", "busker", "minstrel", "musician", "singer" }, new[] { "armor-busker" }),
        (new[] { "clerk", "customs", "harbourmaster", "scribe", "notary" }, new[] { "armor-clerk", "armor-clerk-f" }),
        (new[] { "merchant", "seller", "vendor", "trader", "stall", "pedlar", "shopkeeper", "customer" }, new[] { "armor-merchant", "armor-trader" }),
        (new[] { "maid", "servant", "laundress", "seamstress" }, new[] { "armor-maid" }),
        (new[] { "chapel", "worshipper", "priest", "priestess", "acolyte", "pilgrim" }, new[] { "armor-temple", "armor-pilgrim" }),
        (new[] { "noble", "lord", "lady", "courtier", "duke", "duchess" }, new[] { "armor-noble", "armor-noble-gown" }),
        (new[] { "watchman" }, new[] { "armor-watch" }),
        (new[] { "refugee", "beggar", "vagrant" }, new[] { "armor-refugee-man", "armor-refugee-woman", "armor-refugee-man-f" }),
        (new[] { "traveller", "wanderer" }, new[] { "armor-traveller", "armor-traveller-f", "armor-road" }),
        (new[] { "farmer", "farmhand", "woodcutter", "labourer", "worker", "gardener" }, new[] { "armor-villager-man", "armor-villager-woman", "armor-road" }),
    };

    /// <summary>Clothes for children, old townsfolk, and everyone else (everyday town clothes, with townsfolk ones twice as likely).</summary>
    private static readonly string[] ChildClothes = { "armor-urchin", "armor-urchin-f", "armor-child-cove", "armor-child-cove-f" };
    private static readonly string[] OldClothes = { "armor-elder-coat", "armor-elder-woman" };
    private static readonly string[] EverydayClothes =
    {
        "armor-villager-man", "armor-villager-man", "armor-villager-woman", "armor-villager-woman", "armor-sailor", "armor-merchant", "armor-courier",
        "armor-road", "armor-tavern-m", "armor-clerk", "armor-clerk-f", "armor-trader", "armor-maid", "armor-refugee-woman", "armor-traveller", "armor-traveller-f",
    };

    /// <summary>Morphs for children and for the small and stout ancestries (Story/13 §3.2).</summary>
    private static readonly Morph ChildMorph = new(0.72f, 0.8f), SmallMorph = new(0.74f, 0.82f), StoutMorph = new(0.86f, 1.28f);

    /// <summary>Crowd looks by the id ImportedArt.Get is called with.</summary>
    private static readonly Dictionary<string, Outfit> Crowds = new(StringComparer.Ordinal);

    /// <summary>
    /// Gives someone a crowd look if they need one: anyone who isn't a creature and has no recipe of
    /// their own. The id is the one ImportedArt.Get will be called with.
    /// </summary>
    /// <param name="id">Who.</param>
    /// <param name="name">Their name, which hints at who they are.</param>
    /// <param name="ancestry">Their ancestry, if known.</param>
    public static void Crowd(string id, string name, Ancestry? ancestry = null)
    {
        if (id is null || _file is null || Crowds.ContainsKey(id) || _file.Recipes.ContainsKey(id) || PlayerFaces.Count == 0) return;
        if (CrowdOutfit(id, name ?? string.Empty, ancestry) is Outfit outfit) Crowds[id] = outfit;
    }

    /// <summary>Someone's crowd figure, or null if they don't have one.</summary>
    public static ImportedFigure CrowdFigure(string id) => id is not null && Crowds.TryGetValue(id, out Outfit outfit) ? Build(outfit) : null;

    /// <summary>The crowd looks, for Prewarm.</summary>
    private static IEnumerable<Outfit> CrowdOutfits => Crowds.Values;

    /// <summary>A crowd look, the same every time for the same id and name. Null if there's no base for it.</summary>
    private static Outfit CrowdOutfit(string id, string name, Ancestry? ancestry)
    {
        var dice = new Random(StableHash(id));
        string lower = " " + name.ToLowerInvariant() + " ";
        bool woman = Has(lower, WomanWords) ? true : Has(lower, ManWords) ? false : dice.Next(2) == 0;
        bool child = Has(lower, ChildWords);
        bool old = !child && Has(lower, OldWords);

        string prefix = woman ? "face-f" : "face-m";
        int[] ages = child ? ChildFaces : old ? OldFaces : dice.Next(5) == 0 ? YoungFaces : GrownFaces;
        string face = Painted(prefix, ages, dice) ?? Painted(prefix, GrownFaces, dice);
        if (face is null || FaceBase(face) is not string onBase) return null;

        int[] hairs = woman ? WomenHairs : MenHairs;
        string hair = null;
        for (int tries = 0; tries < hairs.Length && hair is null; tries++)
        {
            string pick = "hair-" + hairs[dice.Next(hairs.Length)].ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            if (Has(pick)) hair = pick;
        }
        // Some old men are bald or thinning.
        if (old && !woman && dice.Next(3) == 0) hair = Has("hair-11") ? "hair-11" : hair;

        Morph morph = child ? ChildMorph : ancestry switch
        {
            Ancestry.Hearthling => SmallMorph,
            Ancestry.Stoneborn => StoutMorph,
            _ => new Morph(0.96f + (float)dice.NextDouble() * 0.08f, 0.94f + (float)dice.NextDouble() * 0.12f),
        };
        // Grey for the old, otherwise any non-bright hair color.
        int hairTint = old ? 9 + dice.Next(2) : 1 + dice.Next(7);
        var tints = new Tints(
            Swatches.Pick(Swatches.Skin, 1 + dice.Next(10)),
            Swatches.Pick(Swatches.Hair, hairTint),
            Swatches.Pick(Swatches.Eyes, 1 + dice.Next(9)),
            Swatches.Pick(Swatches.Cloth, CrowdBases[dice.Next(CrowdBases.Length)]),
            Swatches.Pick(Swatches.Cloth, CrowdTrims[dice.Next(CrowdTrims.Length)]));
        string armor = CrowdClothes(lower, onBase, child, old, dice);
        return new Outfit(id, face, armor, null, hair, null, null, morph, tints) { Base = onBase };
    }

    /// <summary>
    /// Picks crowd clothes: a child's, else their trade's (Trades), else an old townsfolk's, else
    /// everyday. Only clothes painted on their base count. If none are painted, the stand-in (or null).
    /// </summary>
    private static string CrowdClothes(string name, string onBase, bool child, bool old, Random dice)
    {
        var pick = new List<string>();
        void Add(string[] clothes)
        {
            foreach (string id in clothes)
                if (Part(id) is PartImage armor && armor.Base == onBase) pick.Add(id);
        }

        if (child) Add(ChildClothes);
        foreach ((string[] words, string[] clothes) in Trades)
            if (pick.Count == 0 && Has(name, words)) Add(clothes);
        if (pick.Count == 0 && old) Add(OldClothes);
        if (pick.Count == 0) Add(EverydayClothes);
        return pick.Count > 0 ? pick[dice.Next(pick.Count)] : StandIn(onBase)?.Id;
    }

    /// <summary>A random painted set face with one of these numbers, or null if none are painted.</summary>
    private static string Painted(string prefix, int[] numbers, Random dice)
    {
        int start = dice.Next(numbers.Length);
        for (int k = 0; k < numbers.Length; k++)
        {
            string face = prefix + numbers[(start + k) % numbers.Length].ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            if (Has(face)) return face;
        }
        return null;
    }

    private static bool Has(string text, string[] words)
    {
        foreach (string word in words)
            if (text.Contains(" " + word, StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>A string hash that's the same every run (string.GetHashCode isn't).</summary>
    private static int StableHash(string text)
    {
        unchecked
        {
            int hash = (int)2166136261;
            foreach (char c in text) hash = (hash ^ c) * 16777619;
            return hash & int.MaxValue;
        }
    }
}
