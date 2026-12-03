using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace LegendQuest.Characters;

/// <summary>
/// How a character looks: ancestry, skin, face, eyes, hair, beard, hat and clothing colors.
/// Everything except the ancestry is an index into one of the LookOptions lists.
/// </summary>
/// <remarks>
/// Saved as indexes, not colors, like PlayerLook in The Black Box, so presets can change without
/// breaking saves. An index past the end of its list wraps around. Armor from the paperdoll goes
/// on top of this.
/// </remarks>
public class CharacterLook
{
    /// <summary>The character's ancestry.</summary>
    public Ancestry Ancestry { get; set; }

    /// <summary>Emberkin horns or Wildkin beast line. Ignored for other ancestries.</summary>
    public int Lineage { get; set; }

    /// <summary>Skin index.</summary>
    public int Skin { get; set; }

    /// <summary>Face index. The first is the one drawn on the body sheet.</summary>
    public int Face { get; set; }

    /// <summary>Eye color index.</summary>
    public int Eyes { get; set; }

    /// <summary>Hair style index.</summary>
    public int Hair { get; set; }

    /// <summary>Hair color index. Beards use the same color.</summary>
    public int HairColour { get; set; }

    /// <summary>Beard index. The first is no beard.</summary>
    public int Beard { get; set; }

    /// <summary>Hat index. The first is no hat. A hood hides the hair and ears.</summary>
    public int Hat { get; set; }

    /// <summary>Shirt dye index.</summary>
    public int Shirt { get; set; }

    /// <summary>Vest dye index.</summary>
    public int Vest { get; set; }

    /// <summary>Breeches or a skirt.</summary>
    public int Legs { get; set; }

    /// <summary>Dye index for the breeches or skirt.</summary>
    public int LegsColour { get; set; }

    /// <summary>Cloak index. The first is no cloak.</summary>
    public int Cloak { get; set; }

    /// <summary>
    /// Face part id used for portraits (see PartCatalog.PlayerFaces), or null for the paperdoll face.
    /// The paperdoll is still drawn in rooms until their armor has art.
    /// </summary>
    public string Portrait { get; set; }

    /// <summary>
    /// Hair part id (see PartCatalog.PlayerHairs), shown when no helm is worn or the helm is hidden.
    /// Null uses the face's own hair, empty means bald.
    /// </summary>
    public string HairPart { get; set; }

    /// <summary>
    /// Hairstyle for the painted hero (PeopleArt.Hairstyles), on both the sprite and the portrait.
    /// Empty means bald. Null uses HairPart, for older saves.
    /// </summary>
    public string HairStyle { get; set; }

    /// <summary>
    /// Chosen extras by kind (see PartCatalog.ExtraKinds): extra id, or empty for none. Kinds not in
    /// here use the recipe's. Null means all come from the recipe.
    /// </summary>
    public Dictionary<string, string> Extras { get; set; }

    /// <summary>Skin tint: 0 for the face's own, or an index into Swatches.Skin starting at 1.</summary>
    public int SkinTint { get; set; }

    /// <summary>Hair, eyebrow and beard tint: 0 as painted, or an index into Swatches.Hair starting at 1.</summary>
    public int HairTint { get; set; }

    /// <summary>Eye tint: 0 as painted, or an index into Swatches.Eyes starting at 1.</summary>
    public int EyeTint { get; set; }

    /// <summary>
    /// Base (main material) tint for worn gear: 0 as painted, or an index into Swatches.Cloth starting
    /// at 1. New gear gets the same dye.
    /// </summary>
    public int BaseTint { get; set; }

    /// <summary>Trim (second material) tint: 0 as painted, or an index into Swatches.Cloth starting at 1.</summary>
    public int TrimTint { get; set; }

    /// <summary>Hides the worn helm in the drawing. It still counts for stats.</summary>
    public bool HideHelm { get; set; }

    /// <summary>Hides the worn cape in the drawing. It still counts for stats.</summary>
    public bool HideCape { get; set; }

    /// <summary>Height change from the recipe, in steps of HeightPerStep.</summary>
    public int HeightStep { get; set; }

    /// <summary>Build change from the recipe, in steps of BuildPerStep.</summary>
    public int BuildStep { get; set; }

    /// <summary>Step ranges. One height step is 2% taller, one build step is 4% broader.</summary>
    public const int ShortestStep = -4, TallestStep = 4, SlightestStep = -3, BroadestStep = 6;
    public const float HeightPerStep = 0.02f, BuildPerStep = 0.04f;

    /// <summary>Height and build scale from the recipe, with the steps clamped to their range.</summary>
    [JsonIgnore]
    public Morph PaintedMorph => new(
        1f + HeightPerStep * Math.Clamp(HeightStep, ShortestStep, TallestStep),
        1f + BuildPerStep * Math.Clamp(BuildStep, SlightestStep, BroadestStep));

    /// <summary>Returns a copy so changing one look doesn't change another.</summary>
    public CharacterLook Copy()
    {
        var copy = (CharacterLook)MemberwiseClone();
        if (Extras is not null) copy.Extras = new Dictionary<string, string>(Extras);
        return copy;
    }

    /// <summary>All the fields as one key, for caching one baked sheet per look. Not saved.</summary>
    [JsonIgnore]
    public string Key => string.Join(",", Ancestry, Lineage, Skin, Face, Eyes, Hair, HairColour, Beard, Hat, Shirt, Vest, Legs, LegsColour, Cloak);
}
