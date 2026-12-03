using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// Conversation portraits for the player and the Soul-Bound in the new art style, built from
/// ChatGPT's portrait parts on the front-facing templates (docs/characters-for-ChatGPT.md §7,
/// converted by tools/pixel/cut_portrait_parts.py). Layers: the face's thirteen expressions with
/// their skin and eyes, their class's collar and shoulders, hairstyle and beard tinted to their
/// hair color, any hat, and ancestry ears or horns. Their armour look goes below the chin
/// (portrait-armour-&lt;look&gt;-&lt;portrait&gt;, painted for each of the twelve hero portraits)
/// in place of the collar.
/// </summary>
/// <remarks>
/// Each look's portrait is made once and cached: a sheet with one 96 x 96 face per expression, in
/// the face part's row order (Dialogue/Expressions.cs). With no face part for their face and base
/// there's no portrait and they keep their current one. Cast portraits are never changed. Only
/// heroes (PeopleArt.IsHero) get one.
/// </remarks>
public static class PlayerPortraits
{
    /// <summary>Maps the creation screen's faces (face-m01 on, face-f01 on, Story/13-art-prompts.md) to the brief's six portrait faces.</summary>
    private static readonly string[] MenFaces = { "bright", "freckled", "bright", "lashed", "stern", "scarred", "gentle", "lashed", "scarred", "stern" };
    private static readonly string[] WomenFaces = { "bright", "gentle", "bright", "freckled", "lashed", "gentle", "scarred", "stern", "stern", "gentle" };

    /// <summary>Maps the beards (beard-01 on) to the brief's four.</summary>
    private static readonly string[] Beards = { "stubble", "moustache", "moustache", "moustache", "beard", "beard", "beard", "full", "full", "full", "beard", "beard" };

    /// <summary>Maps ears (ears-01 on) and horns (horns-01 on) to the brief's ancestry layers.</summary>
    private static readonly string[] Ears = { "sylvan-ears", "wolf-ears", "bear-ears", "wolf-ears", "hawk-tufts", "sylvan-ears" };
    private static readonly string[] Horns = { "horns-curled", "horns-swept", "horns-swept", "horns-swept", "horns-swept", "horns-curled" };

    /// <summary>The portrait hat for each helmet Layer (hat-helm-male for helm-full).</summary>
    private static readonly Dictionary<string, string> Hats = new(StringComparer.Ordinal)
    {
        ["helm-full"] = "helm",
        ["helm-circlet"] = "circlet",
        ["helm-cap"] = "cap",
    };

    /// <summary>Hero portraits per base the armour layers were painted for (hero-male-1 to 6, hero-female-1 to 6).</summary>
    public const int HeroPortraitsPerBase = 6;

    /// <summary>The faces the creation screen offers: the first six men's and women's, one per hero portrait.</summary>
    public static IReadOnlyList<string> HeroFaces
    {
        get
        {
            var faces = new List<string>();
            foreach (string prefix in new[] { "face-m", "face-f" })
            {
                int taken = 0;
                foreach (string face in PartCatalog.PlayerFaces)
                    if (face.StartsWith(prefix, StringComparison.Ordinal) && taken++ < HeroPortraitsPerBase) faces.Add(face);
            }
            return faces;
        }
    }

    /// <summary>The hero portrait a face's armour layers belong to: its place among its base's faces, wrapped to six.</summary>
    public static string HeroPortraitOf(string portrait, string onBase)
    {
        string prefix = onBase == "female" ? "face-f" : "face-m";
        int index = 0, seen = 0;
        foreach (string face in PartCatalog.PlayerFaces)
        {
            if (!face.StartsWith(prefix, StringComparison.Ordinal)) continue;
            if (face == portrait) index = seen;
            seen++;
        }
        return $"hero-{onBase}-{index % HeroPortraitsPerBase + 1}";
    }

    private static readonly Dictionary<string, (Texture2D Sheet, string[] Rows)> Made = new(StringComparer.Ordinal);
    private static readonly Dictionary<(Texture2D, Point), Texture2D> Busts = new();

    /// <summary>A party member's portrait sheet and its expression rows, or null if they keep their current portrait.</summary>
    /// <param name="member">Who. Only the player and the Soul-Bound have one.</param>
    public static (Texture2D Sheet, string[] Rows)? For(PartyMember member)
    {
        if (!PeopleArt.IsHero(member) || PeopleArt.Portraits is null || PeopleArt.Device is null) return null;
        // What the portrait depends on, so it's only rebuilt when something changes.
        string seen = PeopleArt.Signature(member);
        if (Last.TryGetValue(member, out Remembered last) && last.Seen == seen) return last.Result;
        var result = Compose(member);
        Last.AddOrUpdate(member, new Remembered(seen, result));
        return result;
    }

    private sealed record Remembered(string Seen, (Texture2D Sheet, string[] Rows)? Result);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PartyMember, Remembered> Last = new();

    /// <summary>What a portrait is made from: the face sheet and its rows, the colours, the layers laid on it in order, and the cache key.</summary>
    /// <param name="Sheet">The face part (portrait-face-bright-female).</param>
    internal sealed record PortraitRecipe(string Sheet, string[] Rows, Color? Skin, Color? Eyes, Color Hair, (string Name, bool Grey)[] Layers, string Key);

    /// <summary>A portrait sheet's pixels, one face per row, before it becomes a texture.</summary>
    internal sealed record Painted(Color[] Pixels, int Width, int Height, string[] Rows);

    private static (Texture2D Sheet, string[] Rows)? Compose(PartyMember member)
    {
        if (Recipe(member) is not PortraitRecipe recipe) return null;
        if (Made.TryGetValue(recipe.Key, out var made)) return made.Sheet is null ? null : made;
        made = (null, null);
        if (Paint(recipe) is Painted painted)
        {
            var sheet = new Texture2D(PeopleArt.Device, painted.Width, painted.Height);
            sheet.SetData(painted.Pixels);
            made = (sheet, painted.Rows);
        }
        Made[recipe.Key] = made;
        return made.Sheet is null ? null : made;
    }

    /// <summary>What a party member's portrait is made from, or null if there's no face for them.</summary>
    internal static PortraitRecipe Recipe(PartyMember member)
    {
        if (PeopleArt.Portraits is not JsonElement parts) return null;
        CharacterLook look = member.Look ?? new CharacterLook();
        string onBase = PeopleArt.BaseOf(member);
        string face = FaceOf(look, onBase);
        if (!parts.TryGetProperty("faces", out JsonElement faces) || !faces.TryGetProperty($"{face}-{onBase}", out JsonElement rowList)) return null;
        HashSet<string> layers = Listed(parts, "layers");

        Color? skin = Swatches.Pick(Swatches.Skin, look.SkinTint);
        Color? eyes = Swatches.Pick(Swatches.Eyes, look.EyeTint);
        Color hair = Swatches.Pick(Swatches.Hair, look.HairTint) ?? Swatches.Hair[1].Colour;
        string hat = HatOf(member, onBase, layers);
        string hairStyle = hat?.StartsWith("hat-hood", StringComparison.Ordinal) == true ? null : PeopleArt.HairStyleOf(look);
        string hairLayer = hairStyle is null ? null : $"hair-{hairStyle}-{onBase}";
        // Until their own hairstyle is painted, use any on their base so they aren't bald.
        if (hairLayer is not null && !layers.Contains(hairLayer))
            foreach (string l in layers)
                if (l.StartsWith("hair-", StringComparison.Ordinal) && l.EndsWith("-" + onBase, StringComparison.Ordinal))
                {
                    hairLayer = l;
                    break;
                }
        string beard = onBase == "male" ? BeardOf(look) : null;
        string people = PeopleOf(look, onBase);
        string outfit = $"outfit-{PeopleArt.ClassCode(member.Class)}-{onBase}";
        // The armour was painted for the twelve hero portraits; the face's place among its base's faces
        // picks which. It covers the collar, so the class outfit only goes on with no armour.
        string armour = ArmourOf(member, HeroPortraitOf(look.Portrait, onBase), Listed(parts, "armour"));
        if (armour is not null) outfit = null;
        var rows = new List<string>();
        foreach (JsonElement r in rowList.EnumerateArray()) rows.Add(r.GetString());

        // Each layer over every expression: collar, armour, hair, beard, hat, ears or horns.
        var laid = new List<(string, bool)>();
        foreach ((string name, bool grey) in new[] { (outfit, false), (armour, false), (hairLayer, true), (beard, true), (hat, false), (people, false) })
            if (name is not null && (name == armour || layers.Contains(name))) laid.Add((name, grey));
        string key = string.Join("|", face, onBase, Swatches.Hex(skin), Swatches.Hex(eyes), Swatches.Hex(hair), hairLayer, beard, people, outfit, hat, armour);
        return new PortraitRecipe($"portrait-face-{face}-{onBase}", rows.ToArray(), skin, eyes, hair, laid.ToArray(), key);
    }

    /// <summary>Builds a portrait's pixels from a recipe, or null if its face sheet isn't there.</summary>
    internal static Painted Paint(PortraitRecipe recipe)
    {
        if (PeopleArt.Portraits is not JsonElement parts) return null;
        (Color[] Pixels, int Width)? face = Pixels(recipe.Sheet);
        if (face is not (Color[] from, int grid)) return null;
        Color[] pixels = (Color[])from.Clone();
        Color[] fixedSkin = parts.TryGetProperty("skin", out JsonElement s) ? PeopleArt.Colours(s) : null;
        Color[] fixedEyes = parts.TryGetProperty("eyes", out JsonElement e) ? PeopleArt.Colours(e) : null;
        PeopleArt.Recolour(pixels, fixedSkin, recipe.Skin, fixedEyes, recipe.Eyes);

        foreach ((string name, bool grey) in recipe.Layers)
        {
            if (Pixels("portrait-" + name) is not (Color[] layer, int width) || width != grid || layer.Length < grid * grid) continue;
            var over = new Color[grid * grid];
            Array.Copy(layer, over, over.Length);
            if (!grey) PeopleArt.Recolour(over, fixedSkin, recipe.Skin, null, null);
            for (int row = 0; row < recipe.Rows.Length; row++)
                for (int i = 0; i < over.Length; i++)
                {
                    Color c = over[i];
                    if (c.A < 255) continue;
                    pixels[row * grid * grid + i] = grey ? PeopleArt.Tint(c, recipe.Hair) : c;
                }
        }
        return new Painted(pixels, grid, pixels.Length / grid, recipe.Rows);
    }

    /// <summary>The armour for a hero portrait: the worn look's, else the first look painted for that portrait, like the sprite. Null if none is.</summary>
    /// <param name="member">Who.</param>
    /// <param name="hero">Their finished portrait (hero-female-3).</param>
    /// <param name="painted">The armour layers in people.json (armour-chain-hero-female-3).</param>
    internal static string ArmourOf(PartyMember member, string hero, HashSet<string> painted)
    {
        string worn = $"armour-{HeroGear.LookOf(member.WornIn(EquipmentSlot.Body))}-{hero}";
        if (painted.Contains(worn)) return worn;
        foreach (string look in HeroGear.Looks)
            if (painted.Contains($"armour-{look}-{hero}")) return $"armour-{look}-{hero}";
        return null;
    }

    /// <summary>The names in one of people.json's portrait lists (layers, armour).</summary>
    private static HashSet<string> Listed(JsonElement parts, string list)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (parts.TryGetProperty(list, out JsonElement listed))
            foreach (JsonElement l in listed.EnumerateArray()) names.Add(l.GetString());
        return names;
    }

    /// <summary>A portrait part's pixels and width: painted in memory by the self-tests, or loaded from Content. Null if it's missing.</summary>
    private static (Color[] Pixels, int Width)? Pixels(string name)
    {
        if (PeopleArt.InMemory.TryGetValue(name, out (Color[] Pixels, int Width) painted)) return painted;
        return Read(PeopleArt.Load(name));
    }

    private static (Color[] Pixels, int Width)? Read(Texture2D texture)
    {
        if (texture is null) return null;
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        return (pixels, texture.Width);
    }

    /// <summary>
    /// A portrait for non-conversation wells (the HUD, the party strip): the neutral face's head and
    /// shoulders fitted to the well, at a whole number of texels per pixel where possible. Null if the
    /// figure isn't a party member with a built portrait.
    /// </summary>
    /// <param name="figure">The figure.</param>
    /// <param name="size">The well's size.</param>
    public static Texture2D Bust(ImportedFigure figure, Point size)
    {
        if (PeopleArt.MemberOf(figure) is not PartyMember member || For(member) is not (Texture2D sheet, string[] rows)) return null;
        if (Busts.TryGetValue((sheet, size), out Texture2D bust) && !bust.IsDisposed) return bust;
        int grid = sheet.Width;
        var face = new Color[grid * grid];
        sheet.GetData(0, new Rectangle(0, 0, grid, grid), face, 0, face.Length);
        // The head and some shoulders: the top two thirds, the middle two thirds across.
        var crop = new Rectangle(grid / 6, grid / 24, grid * 2 / 3, grid * 2 / 3);
        float scale = MathF.Max((float)size.X / crop.Width, (float)size.Y / crop.Height);
        var pixels = new Color[size.X * size.Y];
        for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                int sx = crop.X + (int)((x - size.X / 2f) / scale + crop.Width / 2f);
                int sy = crop.Y + (int)((y - size.Y / 2f) / scale + crop.Height / 2f);
                if (sx >= 0 && sy >= 0 && sx < grid && sy < grid) pixels[y * size.X + x] = face[sy * grid + sx];
            }
        bust = new Texture2D(PeopleArt.Device, size.X, size.Y);
        bust.SetData(pixels);
        Busts[(sheet, size)] = bust;
        return bust;
    }

    private static string FaceOf(CharacterLook look, string onBase)
    {
        string part = look.Portrait;
        string[] table = onBase == "female" ? WomenFaces : MenFaces;
        if (part is not null && part.Length >= 8 && int.TryParse(part.AsSpan(part.Length - 2), out int n) && n >= 1)
            return table[(n - 1) % table.Length];
        return "bright";
    }

    private static string BeardOf(CharacterLook look)
    {
        string part = look.Extras is not null && look.Extras.TryGetValue("beard", out string b) ? b : null;
        if (string.IsNullOrEmpty(part) || !int.TryParse(part.AsSpan(part.Length - 2), out int n) || n < 1) return null;
        return "beard-" + Beards[(n - 1) % Beards.Length];
    }

    private static string PeopleOf(CharacterLook look, string onBase)
    {
        string Numbered(string kind, string[] table)
        {
            string part = look.Extras is not null && look.Extras.TryGetValue(kind, out string p) ? p : null;
            return !string.IsNullOrEmpty(part) && int.TryParse(part.AsSpan(part.Length - 2), out int n) && n >= 1 ? table[(n - 1) % table.Length] : null;
        }
        string chosen = Numbered("horns", Horns) ?? Numbered("ears", Ears);
        chosen ??= look.Ancestry switch
        {
            Ancestry.Sylvan => "sylvan-ears",
            Ancestry.Emberkin => look.Lineage % 2 == 0 ? "horns-curled" : "horns-swept",
            Ancestry.Wildkin => (look.Lineage % 3) switch { 0 => "wolf-ears", 1 => "hawk-tufts", _ => "bear-ears" },
            _ => null,
        };
        return chosen is null ? null : $"people-{chosen}-{onBase}";
    }

    /// <summary>The hat layer for their helmet, or null if they hide it, wear none, or it isn't painted.</summary>
    internal static string HatOf(PartyMember member, string onBase, HashSet<string> layers)
    {
        if (member.Look?.HideHelm == true || member.WornIn(EquipmentSlot.Head)?.Layer is not string worn || !Hats.TryGetValue(worn, out string hat)) return null;
        string layer = $"hat-{hat}-{onBase}";
        return layers.Contains(layer) ? layer : null;
    }
}
