using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The slots a character is built from, in draw order (back to front).
/// </summary>
/// <remarks>
/// Body and Head belong to the base: its body from the jaw down and its bald head, which is only
/// drawn when there's no face. The rest are the parts a recipe names (Story/13-art-prompts.md §7).
/// Armor covers the whole body below the jaw so it's drawn over the base, the face goes over the
/// armor since hair and beards fall over it, and the weapon goes last, in the near hand.
/// </remarks>
public enum PartSlot
{
    Cape,
    Body,
    Armor,
    Head,
    Face,

    /// <summary>Things on the face that aren't the face: beard or moustache, earrings, a scar or freckles. Can have several, drawn over the face and under the hair.</summary>
    Facial,
    Helm,

    /// <summary>Ancestry features: pointed ears, horns, beast ears or feathers. Can have several, drawn over the hair or helm.</summary>
    Marks,
    Weapon,
    Offhand,
}

/// <summary>
/// The sockets every base has: the points on its body that parts hang from, measured by
/// tools/import_parts.py and stored in Content/Characters/Parts/parts.json.
/// </summary>
/// <remarks>
/// <para>
/// Every part is painted in place on a base, so its pivot (its socket in its own pixels) is where
/// that socket was. Drawn with the pivot on the socket, a part lands on the pixel it was painted
/// on. A morph moves the sockets, not the art: the body stretches away from the root by the
/// morph's height and width and the other sockets move with it, so a head keeps its own size on
/// a broad neck and a weapon stays in a moved hand.
/// </para>
/// <para>
/// This table must match the importer's SLOT_SOCKET. PartCatalog.LoadAll checks it.
/// </para>
/// </remarks>
public static class Sockets
{
    /// <summary>The ground between the feet. The body scales around it and the figure stands on it.</summary>
    public const string Root = "root";

    /// <summary>The middle of the jaw seam. The head (face, helm, or bald head) sits on it.</summary>
    public const string Neck = "neck";

    /// <summary>The top of the head.</summary>
    public const string Crown = "crown";

    /// <summary>The middle of the chest, where things like heals and hits land.</summary>
    public const string Chest = "chest";

    /// <summary>The back at shoulder height, where a cape hangs from.</summary>
    public const string Back = "back";

    /// <summary>The near hand (the lit one on the left), which holds the weapon.</summary>
    public const string NearHand = "hand.near";

    /// <summary>The far hand, which holds the off-hand item.</summary>
    public const string FarHand = "hand.far";

    /// <summary>Every socket, in the order the importer writes them.</summary>
    public static readonly string[] All = { Root, Neck, Crown, Chest, Back, NearHand, FarHand };

    /// <summary>The socket a slot's part hangs from.</summary>
    public static string Of(PartSlot slot) => slot switch
    {
        PartSlot.Cape => Back,
        PartSlot.Body or PartSlot.Armor => Root,
        PartSlot.Head or PartSlot.Face or PartSlot.Facial or PartSlot.Helm or PartSlot.Marks => Neck,
        PartSlot.Weapon => NearHand,
        PartSlot.Offhand => FarHand,
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, "a slot with no socket"),
    };

    /// <summary>A slot's name as written in parts.json.</summary>
    public static string Name(PartSlot slot) => slot.ToString().ToLowerInvariant();

    /// <summary>Parses a parts.json slot name.</summary>
    public static bool TryParse(string name, out PartSlot slot)
    {
        foreach (PartSlot each in Enum.GetValues<PartSlot>())
        {
            if (Name(each) == name)
            {
                slot = each;
                return true;
            }
        }
        slot = default;
        return false;
    }
}

/// <summary>
/// How much taller and broader than the base someone is: the "h × w" from Story/13-art-prompts.md
/// §7. The body stretches by it. The head and weapon sit on their sockets at their own sizes.
/// </summary>
/// <param name="Height">Height scale, 1 being the base.</param>
/// <param name="Width">Width scale, 1 being the base.</param>
public readonly record struct Morph(float Height, float Width)
{
    /// <summary>Min and max morph value, in either direction.</summary>
    public const float Least = 0.3f, Most = 2.5f;

    /// <summary>Head scale. A short body keeps more of its head size than it loses in height (kids have big heads). Tall or broad bodies keep it as is.</summary>
    public float HeadScale => MathF.Sqrt(MathF.Min(1f, Height));

    /// <summary>Where a socket ends up on the morphed body: scaled away from the root.</summary>
    /// <param name="socket">The socket on the base.</param>
    /// <param name="root">The base's root.</param>
    public Vector2 Move(Vector2 socket, Vector2 root) => root + (socket - root) * new Vector2(Width, Height);

    /// <summary>How a slot's part is scaled: the head at its own size, a weapon with the height, the rest with the body.</summary>
    public Vector2 ScaleOf(PartSlot slot) => slot switch
    {
        PartSlot.Head or PartSlot.Face or PartSlot.Facial or PartSlot.Helm or PartSlot.Marks => new Vector2(HeadScale),
        PartSlot.Weapon or PartSlot.Offhand => new Vector2(Height),
        _ => new Vector2(Width, Height),
    };
}
