using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The pixel look's figures from the pixel kit (PixelKit): which of an outfit's parts the kit has
/// native pixel art for on its build, and the converted painting of the rest.
/// </summary>
/// <remarks>
/// <para>
/// It falls back slot by slot. The body is always the kit's (with none drawn for the build, the
/// whole figure is converted from the painting as before). The armor, the cape and what each hand
/// holds are each the kit's if it has them, else the painting's, converted. The head is all one or
/// all the other, since a painted hairstyle doesn't sit on a pixel-art skull: the kit's when it
/// has the face, the hair or helm, and any beard, ears or horns; an earring or a scar the kit
/// hasn't is just left off a kit head.
/// </para>
/// <para>
/// The painting's parts are put together again for this at the build's own morph (PixelKit.Snap),
/// so they sit on the kit's joints, and converted on their own, so the kit's colours stay exact.
/// </para>
/// </remarks>
public static partial class PartCatalog
{
    /// <summary>The extras small enough to leave off a kit head that hasn't them: jewellery and marks on the skin.</summary>
    private static bool SmallExtra(string id) => id.StartsWith("jewel-", StringComparison.Ordinal) || id.StartsWith("skin-", StringComparison.Ordinal);

    /// <summary>Whether a part is the painted catalogue's or the pixel kit's: for what someone wears in the pixel look.</summary>
    private static bool HasEither(string id) => Has(id) || PixelKit.Has(id);

    /// <summary>An outfit's figure from the kit, with the converted painting of what the kit hasn't; null if the kit hasn't its build.</summary>
    /// <param name="outfit">The outfit.</param>
    /// <param name="baseId">The base it's on.</param>
    private static PixelRig KitRig(Outfit outfit, string baseId)
    {
        if (!PixelKit.Ready || Skeleton.Current is null || !_file.Bases.TryGetValue(baseId, out PartsFile.BaseEntry b)) return null;
        Morph morph = outfit.Morph;
        bool Kit(string id) => PixelKit.Has(id, baseId, morph);
        if (!Kit(b.Body)) return null;

        var native = new List<string> { b.Body };
        var painted = new List<PartImage>();
        PartImage face = Part(outfit.Face);

        // The armor: the kit's, else their own painted, else the stand-in (the kit's, else the painted).
        PartImage armor = Part(outfit.Armor);
        string standIn = StandIns.FirstOrDefault(id => Kit(id) && (id.EndsWith("-f", StringComparison.Ordinal) == (baseId == "base-female")));
        if (Kit(outfit.KitArmor ?? outfit.Armor)) native.Add(outfit.KitArmor ?? outfit.Armor);
        else if (armor is not null && armor.Base == baseId) painted.AddRange(Drawn(armor));
        else if (standIn is not null) native.Add(standIn);
        else if (StandIn(baseId) is PartImage stand) painted.AddRange(Drawn(stand));

        // The head, all the kit's or all the painting's.
        string helm = OnBase(outfit.KitHelm ?? outfit.Helm, baseId);
        var extras = new List<string>();
        foreach (string extra in outfit.Extras) extras.Add(OnBase(extra, baseId));
        bool Worn(string extra) => Part(extra) is PartImage worn && worn.Base == baseId && worn.Slot is PartSlot.Facial or PartSlot.Marks;
        bool kitHead = Kit(b.Bald) && (outfit.Face is null || Kit(outfit.Face)) && (helm is null || Kit(helm))
            && extras.All(extra => Kit(extra) || SmallExtra(extra) || !Worn(extra));
        if (kitHead)
        {
            native.Add(b.Bald);
            native.Add(outfit.Face);
            native.Add(helm);
            native.AddRange(extras);
        }
        else
        {
            painted.Add(Images[b.Bald]);
            if (face is not null) painted.Add(face);
            if (Part(OnBase(outfit.Helm, baseId)) is PartImage hair) painted.AddRange(Drawn(hair));
            foreach (string extra in extras)
                if (Worn(extra)) painted.Add(Part(extra));
        }

        foreach ((string kit, string own) in new[] { (outfit.KitCape, outfit.Cape), (outfit.KitWeapon, outfit.Weapon), (outfit.KitOffhand, outfit.Offhand) })
        {
            if (Kit(kit ?? own)) native.Add(kit ?? own);
            else if (Part(own) is PartImage held) painted.AddRange(Drawn(held));
        }

        // With no skin picked, the painting's is the face's own: the kit's nearest.
        Tints tints = outfit.Tints;
        if (tints.Skin is null && face is not null)
            tints = tints with { Skin = new Color(Vector3.Clamp(new Vector3(b.Skin[0], b.Skin[1], b.Skin[2]) / 255f * face.SkinRatio, Vector3.Zero, Vector3.One)) };

        PixelRig converted = null;
        if (painted.Count > 0)
        {
            var sockets = b.Sockets.ToDictionary(s => s.Key, s => new Vector2(s.Value[0], s.Value[1]), StringComparer.Ordinal);
            var joints = b.Joints.ToDictionary(j => j.Key, j => new Vector2(j.Value[0], j.Value[1]), StringComparer.Ordinal);
            RigComposer.Result rest = RigComposer.Compose(sockets, b.Head, joints, Skeleton.Current, painted, PixelKit.Snap(morph), PaintFor(outfit.Tints, face, b), part => Fit(part, baseId));
            var layers = new List<(string Key, Color[] Pixels)>(rest.Layers.Count);
            foreach (RigComposer.Layer layer in rest.Layers) layers.Add((layer.Key, layer.Pixels));
            converted = PixelArt.Convert(layers, rest.Pixels, rest.Width, rest.Height, _file.StandardHeight, rest.Root, kitHead ? Rectangle.Empty : rest.Head);
        }
        return PixelKit.Assemble(baseId, morph, native, tints, converted, Skeleton.Current, painted.Any(RigComposer.HoldsShield));
    }

    /// <summary>
    /// What the pixel kit draws in a slot when it isn't what the painted look does: the part the
    /// outfit would have there if the kit's parts counted as made, or null when that's the same.
    /// </summary>
    private static string KitOnly(string kit, string painted) => kit == painted || !PixelKit.Has(kit) ? null : kit;
}
