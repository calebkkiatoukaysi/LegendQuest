using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// The player's and the Soul-Bound's conversation portraits in the new art direction, put together
/// from the portrait parts ChatGPT painted on the front-facing templates (docs/characters-for-ChatGPT.md
/// §7, converted by tools/pixel/cut_portrait_parts.py): their face's thirteen expressions with the skin
/// and eyes they picked, then their class's collar and shoulders, their hairstyle and beard tinted their
/// hair colour, a hat they wear, and their people's ears or horns.
/// </summary>
/// <remarks>
/// A portrait is made once for each look and kept: a sheet one 96 x 96 face to an expression, in the
/// order the face part's rows are (Dialogue/Expressions.cs's). Without a face part for their face and
/// base, there's no portrait and they keep the one they have now. The cast's portraits are never
/// touched: only someone drawn as a hero (PeopleArt.IsHero) gets one.
/// </remarks>
public static class PlayerPortraits
{
    /// <summary>The creation screen's faces (face-m01 on, face-f01 on: Story/13-art-prompts.md) as the brief's six portrait faces.</summary>
    private static readonly string[] MenFaces = { "bright", "freckled", "bright", "lashed", "stern", "scarred", "gentle", "lashed", "scarred", "stern" };
    private static readonly string[] WomenFaces = { "bright", "gentle", "bright", "freckled", "lashed", "gentle", "scarred", "stern", "stern", "gentle" };

    /// <summary>The beards (beard-01 on) as the brief's four.</summary>
    private static readonly string[] Beards = { "stubble", "moustache", "moustache", "moustache", "beard", "beard", "beard", "full", "full", "full", "beard", "beard" };

    /// <summary>The ears (ears-01 on) and horns (horns-01 on) as the brief's peoples' layers.</summary>
    private static readonly string[] Ears = { "sylvan-ears", "wolf-ears", "bear-ears", "wolf-ears", "hawk-tufts", "sylvan-ears" };
    private static readonly string[] Horns = { "horns-curled", "horns-swept", "horns-swept", "horns-swept", "horns-swept", "horns-curled" };

    /// <summary>The hats the brief paints, found by a word in what's worn on the head.</summary>
    private static readonly string[] Hats = { "bandana", "tricorn", "helm", "crown", "hood", "circlet" };

    private static readonly Dictionary<string, (Texture2D Sheet, string[] Rows)> Made = new(StringComparer.Ordinal);
    private static readonly Dictionary<(Texture2D, Point), Texture2D> Busts = new();

    /// <summary>A party member's portrait sheet and the expressions on it, or null if they keep the portrait they have.</summary>
    /// <param name="member">Who: only the player and the Soul-Bound have one.</param>
    public static (Texture2D Sheet, string[] Rows)? For(PartyMember member)
    {
        if (!PeopleArt.IsHero(member) || PeopleArt.Portraits is null || PeopleArt.Device is null) return null;
        // What the portrait depends on, so it's only worked out again when one of them changes.
        string seen = PeopleArt.Signature(member);
        if (Last.TryGetValue(member, out Remembered last) && last.Seen == seen) return last.Result;
        var result = Compose(member);
        Last.AddOrUpdate(member, new Remembered(seen, result));
        return result;
    }

    private sealed record Remembered(string Seen, (Texture2D Sheet, string[] Rows)? Result);

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<PartyMember, Remembered> Last = new();

    private static (Texture2D Sheet, string[] Rows)? Compose(PartyMember member)
    {
        if (PeopleArt.Portraits is not JsonElement parts) return null;
        CharacterLook look = member.Look ?? new CharacterLook();
        string onBase = PeopleArt.BaseOf(member);
        string face = FaceOf(look, onBase);
        if (!parts.TryGetProperty("faces", out JsonElement faces) || !faces.TryGetProperty($"{face}-{onBase}", out JsonElement rowList)) return null;
        var layers = new HashSet<string>(StringComparer.Ordinal);
        if (parts.TryGetProperty("layers", out JsonElement listed))
            foreach (JsonElement l in listed.EnumerateArray()) layers.Add(l.GetString());

        Color? skin = Swatches.Pick(Swatches.Skin, look.SkinTint);
        Color? eyes = Swatches.Pick(Swatches.Eyes, look.EyeTint);
        Color hair = Swatches.Pick(Swatches.Hair, look.HairTint) ?? Swatches.Hair[1].Colour;
        string hat = HatOf(member, onBase, layers);
        string hairStyle = hat?.StartsWith("hat-hood", StringComparison.Ordinal) == true ? null : PeopleArt.HairStyleOf(look);
        string hairLayer = hairStyle is null ? null : $"hair-{hairStyle}-{onBase}";
        // Until their own hairstyle's painted, any that is on their base, so they aren't bald.
        if (hairLayer is not null && !layers.Contains(hairLayer))
            foreach (string l in layers)
                if (l.StartsWith("hair-", StringComparison.Ordinal) && l.EndsWith("-" + onBase, StringComparison.Ordinal))
                {
                    hairLayer = l;
                    break;
                }
        string beard = BeardOf(look);
        string people = PeopleOf(look, onBase);
        string outfit = $"outfit-{PeopleArt.ClassCode(member.Class)}-{onBase}";
        string key = string.Join("|", face, onBase, Swatches.Hex(skin), Swatches.Hex(eyes), Swatches.Hex(hair), hairLayer, beard, people, outfit, hat);
        if (Made.TryGetValue(key, out var made)) return made.Sheet is null ? null : made;

        Texture2D faceSheet = PeopleArt.Load($"portrait-face-{face}-{onBase}");
        if (faceSheet is null)
        {
            Made[key] = (null, null);
            return null;
        }
        var rows = new List<string>();
        foreach (JsonElement r in rowList.EnumerateArray()) rows.Add(r.GetString());
        int grid = faceSheet.Width;
        var pixels = new Color[faceSheet.Width * faceSheet.Height];
        faceSheet.GetData(pixels);
        Color[] fixedSkin = parts.TryGetProperty("skin", out JsonElement s) ? PeopleArt.Colours(s) : null;
        Color[] fixedEyes = parts.TryGetProperty("eyes", out JsonElement e) ? PeopleArt.Colours(e) : null;
        PeopleArt.Recolour(pixels, fixedSkin, skin, fixedEyes, eyes);

        // Each layer over every expression: the collar, the hair, the beard, the hat, the ears or horns.
        foreach ((string name, bool grey) in new[] { (outfit, false), (hairLayer, true), (beard, true), (hat, false), (people, false) })
        {
            if (name is null || !layers.Contains(name) || PeopleArt.Load("portrait-" + name) is not Texture2D layer || layer.Width != grid) continue;
            var over = new Color[grid * grid];
            layer.GetData(0, new Rectangle(0, 0, grid, grid), over, 0, over.Length);
            if (!grey) PeopleArt.Recolour(over, fixedSkin, skin, null, null);
            for (int row = 0; row < rows.Count; row++)
                for (int i = 0; i < over.Length; i++)
                {
                    Color c = over[i];
                    if (c.A < 255) continue;
                    pixels[row * grid * grid + i] = grey ? PeopleArt.Tint(c, hair) : c;
                }
        }
        var sheet = new Texture2D(PeopleArt.Device, faceSheet.Width, faceSheet.Height);
        sheet.SetData(pixels);
        made = (sheet, rows.ToArray());
        Made[key] = made;
        return made;
    }

    /// <summary>A figure's portrait for a well that isn't a conversation's (the HUD, the party strip): the neutral face's head and shoulders fitted to the well, a whole number of texels to a pixel where it can; or null if the figure isn't a party member with a composed portrait.</summary>
    /// <param name="figure">The figure.</param>
    /// <param name="size">The well's size.</param>
    public static Texture2D Bust(ImportedFigure figure, Point size)
    {
        if (PeopleArt.MemberOf(figure) is not PartyMember member || For(member) is not (Texture2D sheet, string[] rows)) return null;
        if (Busts.TryGetValue((sheet, size), out Texture2D bust) && !bust.IsDisposed) return bust;
        int grid = sheet.Width;
        var face = new Color[grid * grid];
        sheet.GetData(0, new Rectangle(0, 0, grid, grid), face, 0, face.Length);
        // The head and a little of the shoulders: the top two thirds, the middle two thirds across.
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

    private static string HatOf(PartyMember member, string onBase, HashSet<string> layers)
    {
        if (member.Look?.HideHelm == true || !member.Equipment.TryGetValue(EquipmentSlot.Head, out string worn) || worn is null) return null;
        foreach (string hat in Hats)
            if (worn.Contains(hat, StringComparison.OrdinalIgnoreCase) && layers.Contains($"hat-{hat}-{onBase}")) return $"hat-{hat}-{onBase}";
        return null;
    }
}
