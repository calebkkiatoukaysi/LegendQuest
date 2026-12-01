namespace LegendQuest;

/// <summary>
/// A layer in the paperdoll stack. Each gets one sheet, or nothing, when a character is baked.
/// </summary>
/// <remarks>
/// PaperdollOrder has the draw order for each facing; Paperdoll picks the sheet for each slot from
/// the look and gear. Capes and tails get two slots each: a back half and a front half.
/// </remarks>
public enum PaperdollSlot
{
    /// <summary>The back half of a cape or cloak.</summary>
    CapeBack,

    /// <summary>The back half of a tail.</summary>
    TailBack,

    /// <summary>The body in underclothes: skin, eyes, shirt, vest and breeches.</summary>
    Body,

    /// <summary>Boots or greaves.</summary>
    Boots,

    /// <summary>A skirt over the breeches, if the look has one.</summary>
    Legs,

    /// <summary>Body armor or a robe.</summary>
    Armour,

    /// <summary>Gloves or gauntlets.</summary>
    Hands,

    /// <summary>A face other than the body's default.</summary>
    Face,

    /// <summary>A beard.</summary>
    Beard,

    /// <summary>The front half of a cape or cloak: the shoulder drape from the front, all of it from behind.</summary>
    CapeFront,

    /// <summary>The hair.</summary>
    Hair,

    /// <summary>A hat from the look, or a helm worn instead.</summary>
    Hat,

    /// <summary>Ancestry ears.</summary>
    Ears,

    /// <summary>Ancestry horns.</summary>
    Horns,

    /// <summary>The part of a tail that shows in front, seen from behind.</summary>
    TailFront,

    /// <summary>A shield, on the arm without the weapon.</summary>
    Shield,

    /// <summary>The weapon in their hand.</summary>
    Weapon,
}
