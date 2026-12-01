namespace LegendQuest;

/// <summary>
/// The classes a character can be. ClassCatalog has the details.
/// </summary>
/// <remarks>
/// Saves store the class by name, so don't rename values. Reordering is fine.
/// The first eight use SRD names; ClassCatalog has their in-story names. The advanced classes
/// after them are the ids from 10-classes.md §3 in PascalCase. Add new ones at the end.
/// </remarks>
public enum ClassId
{
    /// <summary>Armor, weapons, and getting back up.</summary>
    Fighter,

    /// <summary>Fast, quiet, and deadly against a target that's busy with someone else.</summary>
    Rogue,

    /// <summary>Heals, and calls down holy light.</summary>
    Cleric,

    /// <summary>Spells out of a book.</summary>
    Wizard,

    /// <summary>Oath-bound: protects the party and heals.</summary>
    Paladin,

    /// <summary>Nature magic and a beast companion.</summary>
    Druid,

    /// <summary>Pact magic that drains life.</summary>
    Warlock,

    /// <summary>Songs that buff the party, and persuasion.</summary>
    Bard,

    /// <summary>The Watch's defender: holds the line and makes arrests.</summary>
    Watchblade,

    /// <summary>Old Tomas's nets and hooks: control and healing from the back row.</summary>
    Netcaster,

    /// <summary>Captain Odelle's crew: a skirmisher with a cutlass and ship's guns.</summary>
    Deckhand,

    /// <summary>The Rangers' Lodge: bow, hawk, and keeping count of everything.</summary>
    LodgeRanger,

    /// <summary>The Arcanum Spire's battlefield caster.</summary>
    Battlemage,

    /// <summary>Doomward's bruiser, who fights in ash.</summary>
    Ashwalker,

    /// <summary>Brannock's shield: the best defender.</summary>
    Bulwark,

    /// <summary>Mira's healing, which cauterizes.</summary>
    EmberMender,

    /// <summary>Kael's thieving and twin blades.</summary>
    Lanerunner,

    /// <summary>Pedlar Mags's jack-of-all-trades class.</summary>
    Wayfarer,

    /// <summary>The Gilded Order's sun knight.</summary>
    GildedKnight,

    /// <summary>Valencia's blood magic, paid for with HP.</summary>
    Hemomancer,

    /// <summary>Sister Orla's healing and bees.</summary>
    Hivekeeper,

    /// <summary>Lady Isadora's light illusions, from her journal.</summary>
    Glasswright,

    /// <summary>Mother Anselle's protector-healers.</summary>
    Lamplighter,

    /// <summary>Elara's commander and duelist.</summary>
    Crownsworn,

    /// <summary>Thessaly's time magic, unlocked after the coronation.</summary>
    Hourwarden,
}
