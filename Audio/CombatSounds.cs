using System;
using System.Collections.Generic;

namespace LegendQuest.Audio;

/// <summary>
/// Real-time combat sounds by key, and how each is played: its weapon family or spell school, how
/// much its pitch varies, whether it ducks the music, and when in a swing its whoosh peaks.
/// </summary>
/// <remarks>
/// Keys are kebab-case strings (hit-axe, cast-fire, crit). Each key has takes 1 to 3 at
/// Content/Sfx/Combat/&lt;key&gt;-&lt;take&gt;.wav, built by tools/generate_audio.py, and
/// AudioManager.PlayCombat cycles through them. The README's "Music and sound" section says when
/// each plays. No MonoGame types here, so both screens and the engine can use it.
/// </remarks>
public static class CombatSounds
{
    /// <summary>Number of takes of each sound on disk.</summary>
    public const int Takes = 3;

    /// <summary>The folder under Content with the takes.</summary>
    public const string Folder = "Sfx/Combat/";

    /// <summary>The weapon families, each with a swing-&lt;family&gt; and a hit-&lt;family&gt;.</summary>
    public static readonly IReadOnlyList<string> Families = new[]
    {
        "light-blade", "heavy-blade", "axe", "blunt", "polearm", "bow", "crossbow", "unarmed", "claw", "bite",
    };

    /// <summary>The spell schools, each with a cast-&lt;school&gt; and an impact-&lt;school&gt;.</summary>
    public static readonly IReadOnlyList<string> Schools = new[]
    {
        "fire", "frost", "lightning", "radiant", "necrotic", "force", "psychic", "nature", "thunder", "poison", "blood",
    };

    /// <summary>Sounds that don't belong to a family or school.</summary>
    public static readonly IReadOnlyList<string> Others = new[]
    {
        "crit", "block", "dodge", "miss", "heal", "buff", "debuff", "aura-tick", "telegraph", "boss-phase",
        "knockdown", "body-fall", "death", "downed", "revive", "potion", "soul-link", "ui-press", "ui-denied",
        "cooldown-ready", "level-up", "victory", "defeat",
    };

    /// <summary>Every key, in the order the generator builds them.</summary>
    public static IReadOnlyList<string> Keys { get; } = BuildKeys();

    /// <summary>Keys with fixed pitch. They're tuned to the battle music, so shifting them would put them out of tune.</summary>
    private static readonly HashSet<string> Tuned = new()
    {
        "crit", "heal", "buff", "cast-radiant", "impact-radiant", "cooldown-ready", "level-up", "victory", "defeat",
        "soul-link", "revive", "boss-phase", "debuff", "cast-necrotic", "impact-necrotic", "cast-nature",
    };

    /// <summary>Keys that briefly duck the music so they stand out.</summary>
    private static readonly HashSet<string> Big = new()
    {
        "crit", "boss-phase", "knockdown", "soul-link", "impact-thunder", "level-up", "death", "downed",
    };

    /// <summary>UI keys: barely any pitch change, since a click that changes every press sounds broken.</summary>
    private static readonly HashSet<string> Interface = new() { "ui-press", "ui-denied" };

    /// <summary>When each family's whoosh peaks after the swing starts, in ms. tools/generate_audio.py builds them this way (SWING_LEAD).</summary>
    private static readonly Dictionary<string, int> Leads = new()
    {
        ["light-blade"] = 80, ["heavy-blade"] = 140, ["axe"] = 140, ["blunt"] = 160, ["polearm"] = 100,
        ["bow"] = 0, ["crossbow"] = 0, ["unarmed"] = 70, ["claw"] = 70, ["bite"] = 100,
    };

    /// <summary>Weapon family for each ItemCatalog weapon id (or the base a named weapon uses).</summary>
    private static readonly Dictionary<string, string> WeaponFamilies = new()
    {
        ["dagger"] = "light-blade", ["shortsword"] = "light-blade", ["rapier"] = "light-blade", ["scimitar"] = "light-blade",
        ["longsword"] = "heavy-blade", ["greatsword"] = "heavy-blade",
        ["handaxe"] = "axe", ["battleaxe"] = "axe",
        ["warhammer"] = "blunt", ["mace"] = "blunt", ["quarterstaff"] = "blunt",
        ["spear"] = "polearm",
        ["shortbow"] = "bow", ["longbow"] = "bow",
        ["light-crossbow"] = "crossbow",
    };

    /// <summary>Family for each engine weapon kind (Story/11-combat.md), for a fighter with no item.</summary>
    private static readonly Dictionary<string, string> KindFamilies = new()
    {
        ["one-hand"] = "light-blade", ["two-hand"] = "heavy-blade", ["polearm"] = "polearm", ["dagger"] = "light-blade",
        ["unarmed"] = "unarmed", ["hook"] = "light-blade", ["staff"] = "blunt", ["bow"] = "bow", ["crossbow"] = "crossbow",
    };

    /// <summary>Whether a key is one of the combat sounds.</summary>
    public static bool IsKey(string key) => key is not null && KeySet.Contains(key);

    private static readonly HashSet<string> KeySet = new(BuildKeys());

    /// <summary>How far the pitch can shift either way each time it plays (1 is an octave).</summary>
    /// <remarks>Blows and swings vary most, 0.08 (about a semitone), others 0.05, hotbar clicks 0.02, and music-tuned sounds not at all.</remarks>
    public static float PitchSpread(string key)
    {
        if (Tuned.Contains(key)) return 0f;
        if (Interface.Contains(key)) return 0.02f;
        if (key.StartsWith("swing-", StringComparison.Ordinal) || key.StartsWith("hit-", StringComparison.Ordinal)) return 0.08f;
        return 0.05f;
    }

    /// <summary>Whether a key ducks the music when it plays.</summary>
    public static bool Ducks(string key) => Big.Contains(key);

    /// <summary>How long before the hit to start a family's swing so the whoosh peaks on impact. 0 for bows and crossbows, which play on release.</summary>
    public static int SwingLeadMs(string family) => family is not null && Leads.TryGetValue(family, out int ms) ? ms : 0;

    /// <summary>A weapon's family from its item id or base (ItemDefinition.Base ?? Id). Null means unarmed.</summary>
    public static string FamilyOfWeapon(string weapon) =>
        weapon is not null && WeaponFamilies.TryGetValue(weapon, out string family) ? family : "unarmed";

    /// <summary>The family for an engine weapon kind (one-hand, two-hand, polearm, dagger, unarmed, hook, staff, bow, crossbow).</summary>
    public static string FamilyOfKind(string kind) =>
        kind is not null && KindFamilies.TryGetValue(kind, out string family) ? family : "unarmed";

    /// <summary>The spell school a damage type sounds like, or null for the three weapon types (the weapon makes the sound).</summary>
    /// <remarks>Cold uses frost and acid uses poison. There's no separate acid sound.</remarks>
    public static string SchoolOf(DamageType type) => type switch
    {
        DamageType.Fire => "fire",
        DamageType.Cold => "frost",
        DamageType.Lightning => "lightning",
        DamageType.Thunder => "thunder",
        DamageType.Radiant => "radiant",
        DamageType.Necrotic => "necrotic",
        DamageType.Poison or DamageType.Acid => "poison",
        DamageType.Psychic => "psychic",
        DamageType.Force => "force",
        _ => null,
    };

    /// <summary>The swing key for a family.</summary>
    public static string Swing(string family) => "swing-" + family;

    /// <summary>The hit key for a family.</summary>
    public static string Hit(string family) => "hit-" + family;

    /// <summary>The cast key for a school.</summary>
    public static string Cast(string school) => "cast-" + school;

    /// <summary>The impact key for a school.</summary>
    public static string Impact(string school) => "impact-" + school;

    private static List<string> BuildKeys()
    {
        var keys = new List<string>();
        foreach (string family in Families) keys.Add(Swing(family));
        foreach (string family in Families) keys.Add(Hit(family));
        keys.AddRange(new[] { "crit", "block", "dodge", "miss" });
        foreach (string school in Schools)
        {
            keys.Add(Cast(school));
            keys.Add(Impact(school));
        }
        foreach (string other in Others)
            if (!keys.Contains(other)) keys.Add(other);
        return keys;
    }
}
