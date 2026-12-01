using System.Collections.Generic;
using System.Globalization;

namespace LegendQuest.Characters;

/// <summary>
/// Everything a figure is built from: the face, the part in each slot, and the morph. A recipe
/// makes one (Of), and a party member's equipment changes it (PartCatalog.Dress).
/// </summary>
/// <remarks>
/// Outfits with the same parts and morph make the same picture, so PartCatalog keeps one figure
/// per Key and shares it.
/// </remarks>
/// <param name="Name">The recipe id. Used for the picture's id and in error messages.</param>
/// <param name="Face">The face part, which decides the base.</param>
/// <param name="Armor">The armor part, or null.</param>
/// <param name="Cape">The cape part, or null.</param>
/// <param name="Helm">Hair or helm (they share one slot), or null.</param>
/// <param name="Weapon">The near hand part, or null.</param>
/// <param name="Offhand">The far hand part, or null.</param>
/// <param name="Morph">Height and build scale relative to the base.</param>
/// <param name="Tints">The dye colors.</param>
public sealed record Outfit(string Name, string Face, string Armor, string Cape, string Helm, string Weapon, string Offhand, Morph Morph, Tints Tints = default)
{
    /// <summary>Facial parts and marks in draw order within their slots: beard, earrings, scar, pointed ears, horns.</summary>
    public IReadOnlyList<string> Extras { get; init; } = System.Array.Empty<string>();

    /// <summary>A recipe's outfit, optionally with a different face.</summary>
    /// <param name="name">The recipe's id.</param>
    /// <param name="recipe">The recipe.</param>
    /// <param name="face">Face to use instead of the recipe's, or null.</param>
    public static Outfit Of(string name, PartsFile.RecipeEntry recipe, string face = null) =>
        new(name, face ?? recipe.Face, recipe.Armor, recipe.Cape, recipe.Helm, recipe.Weapon, recipe.Offhand, new Morph(recipe.Morph[0], recipe.Morph[1]), Tints.Named(recipe.Tints)) { Base = recipe.Base, Extras = recipe.Extras ?? System.Array.Empty<string>() };

    /// <summary>
    /// What the pixel kit draws in a slot when it has a part the painted catalog doesn't (like a helm
    /// or cloak that was never painted). The painted look falls back to something else there, so the
    /// slot alone can't say. Null means same as the slot.
    /// </summary>
    public string KitArmor { get; init; }

    /// <inheritdoc cref="KitArmor"/>
    public string KitCape { get; init; }

    /// <inheritdoc cref="KitArmor"/>
    public string KitHelm { get; init; }

    /// <inheritdoc cref="KitArmor"/>
    public string KitWeapon { get; init; }

    /// <inheritdoc cref="KitArmor"/>
    public string KitOffhand { get; init; }

    /// <summary>The recipe's base, whether it exists yet or not. Until the face is painted it's that base's bare mannequin.</summary>
    public string Base { get; init; }

    /// <summary>The hair split from a face (hair-x for face-x). The importer makes it from a face painted with hair.</summary>
    /// <param name="face">The face's id.</param>
    public static string HairOf(string face) => face is not null && face.StartsWith("face-", System.StringComparison.Ordinal) ? "hair-" + face["face-".Length..] : null;

    /// <summary>Everything that changes the picture: parts, morph and dyes. Not the name.</summary>
    public string Key => string.Join("|", Base, Face, Armor, Cape, Helm, Weapon, Offhand, string.Join("+", Extras),
        Morph.Height.ToString("R", CultureInfo.InvariantCulture), Morph.Width.ToString("R", CultureInfo.InvariantCulture), Tints.Key,
        KitArmor, KitCape, KitHelm, KitWeapon, KitOffhand);

    /// <summary>
    /// The part slot an equipment slot fills: body armor to armor, cloak to cape, head to helm, and the
    /// hands to their own. Null for gloves, boots, amulets and rings, which draw nothing.
    /// </summary>
    /// <param name="slot">The equipment slot.</param>
    public static PartSlot? SlotFor(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.Body => PartSlot.Armor,
        EquipmentSlot.Cloak => PartSlot.Cape,
        EquipmentSlot.Head => PartSlot.Helm,
        EquipmentSlot.MainHand => PartSlot.Weapon,
        EquipmentSlot.OffHand => PartSlot.Offhand,
        _ => null,
    };
}
