using System;
using System.Collections.Generic;
using LegendQuest.Rules;

namespace LegendQuest.Characters;

/// <summary>
/// Everyone who can join the party: you and the Soul-Bound as the creation screen starts them, and
/// the companions the story recruits.
/// </summary>
/// <remarks>
/// You and the Soul-Bound are made on the creation screen, so these are just starting values. The
/// Soul-Bound has no name until you give one. Companions' ancestries, classes and looks come from
/// the story. Their scores are the 5e standard array placed the way their class recommends
/// (ClassCatalog). Some have their own weapons from the story: Sera's bow, Kael's twin daggers and
/// Brannock's round shield. Mira uses her class's kit.
/// </remarks>
public static class Origins
{
    /// <summary>Your id. You're always first in a new party.</summary>
    public const string You = "you";

    /// <summary>The Soul-Bound's id. The arrival, conversations and tokens look them up by it.</summary>
    public const string SoulBound = "soulbound";

    /// <summary>Max party size. Anyone else recruited waits at camp.</summary>
    public const int PartySize = 4;

    /// <summary>
    /// Hard cap on the party: PartySize plus one, for the part of the story where someone comes back to
    /// a full party. Recruiting still stops at PartySize.
    /// </summary>
    public const int MostInParty = PartySize + 1;

    private static readonly Origin[] Table =
    {
        // You and the Soul-Bound, before the creation screen changes them.
        new() { Id = You, Name = "Wanderer", Class = ClassId.Fighter, Look = new CharacterLook { Portrait = "face-m03" } },
        new() { Id = SoulBound, Name = string.Empty, Class = ClassId.Rogue, Look = new CharacterLook { Hair = 2, HairColour = 1, Vest = 3, Portrait = "face-f04" } },

        // Sylvan Wildcaller, the Mirewood's warden: braid, green and brown leathers, short cape.
        new()
        {
            Id = "sera", Name = "Sera", Class = ClassId.Druid,
            Look = new CharacterLook { Ancestry = Ancestry.Sylvan, Skin = 1, Face = 3, Eyes = 2, Hair = 4, HairColour = 2, Shirt = 4, Vest = 2, LegsColour = 3, Cloak = 5 },
            Kit = ClassCatalog.Kit("shortbow", "leather-armour"),
        },
        // Emberkin Shadowstep from the Low Ring: swept horns, ember tail, red sash, dark cloak.
        new()
        {
            Id = "kael", Name = "Kael", Class = ClassId.Rogue,
            Look = new CharacterLook { Ancestry = Ancestry.Emberkin, Lineage = 1, Skin = 3, Face = 0, Eyes = 3, Hair = 1, HairColour = 1, Shirt = 4, Vest = 3, LegsColour = 1, Cloak = 4 },
            Kit = ClassCatalog.Kit("dagger", "dagger", "leather-armour"),
        },
        // Human Lightbearer from Doomward: faded scholar's robes, hair tied back.
        new()
        {
            Id = "mira", Name = "Mira", Class = ClassId.Cleric,
            Look = new CharacterLook { Skin = 0, Face = 1, Eyes = 1, Hair = 3, HairColour = 3, Shirt = 0, Vest = 4, Legs = 1, LegsColour = 4 },
        },
        // Stoneborn Warden, the Royal Guard's disgraced captain: braided beard, battered plate.
        new()
        {
            Id = "brannock", Name = "Brannock", Class = ClassId.Paladin,
            Look = new CharacterLook { Ancestry = Ancestry.Stoneborn, Skin = 2, Face = 3, Eyes = 1, Hair = 1, HairColour = 3, Beard = 4, Shirt = 4, Vest = 6, LegsColour = 1 },
            Kit = ClassCatalog.Kit("longsword", "wooden-shield", "chain-mail"),
        },
    };

    private static readonly Dictionary<string, Origin> ById = new();

    /// <summary>Indexes the table and checks each companion's kit is allowed for their class.</summary>
    /// <remarks>Throws on purpose so a typo shows up at startup.</remarks>
    static Origins()
    {
        foreach (Origin origin in Table)
        {
            if (origin.Kit is not null && ClassCatalog.Get(origin.Class).KitProblem(origin.Kit) is string problem)
                throw new InvalidOperationException($"Origin {origin.Id}'s kit {problem}.");
            if (!ById.TryAdd(origin.Id, origin)) throw new InvalidOperationException($"Two origins are called {origin.Id}.");
        }
    }

    /// <summary>Whether an origin with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>A new party member from their origin, with their class's recommended scores.</summary>
    /// <param name="id">Who. Must exist.</param>
    public static PartyMember Create(string id) => ById[id].Create();

    /// <summary>Starting kit for someone as a given class: a companion's own kit, or the class's starting kit.</summary>
    /// <remarks>For re-equipping an existing character, like an old save's party or you when the creation screen changes your class.</remarks>
    /// <param name="id">Origin id. Anyone without an origin gets the class's kit.</param>
    /// <param name="classId">Their class.</param>
    public static IReadOnlyList<string> KitFor(string id, ClassId classId) =>
        ById.TryGetValue(id ?? string.Empty, out Origin origin) ? origin.KitFor(classId) : ClassCatalog.Get(classId).StartingKit;

    /// <summary>Someone's name before they've joined, for lines that mention them.</summary>
    public static string NameOf(string id) => ById.TryGetValue(id, out Origin origin) ? origin.Name : id;
}
