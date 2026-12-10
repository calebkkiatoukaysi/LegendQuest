using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;
using LegendQuest.Dialogue;

namespace LegendQuest.Characters;

/// <summary>
/// Conversation portraits for the player and the Soul-Bound in the new art style, built from
/// ChatGPT's portrait parts on the front-facing templates (docs/characters-for-ChatGPT.md §7,
/// converted by tools/pixel/cut_portrait_parts.py). Layers: the face's thirteen expressions with
/// their skin and eyes, their class's collar and shoulders, hairstyle and beard tinted to their
/// hair color, any hat, and ancestry ears or horns. A finished hero portrait gets its armour look
/// below the chin (portrait-armour-&lt;look&gt;-&lt;portrait&gt;) and its helmet's hat.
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

    /// <summary>Finished hero portraits per base (hero-male-1 to 6, hero-female-1 to 6).</summary>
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

    /// <summary>The finished hero portrait a face picks: its place among its base's faces, wrapped to six.</summary>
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

    /// <summary>The finished hero portrait for a face and a hairstyle: the face's own, or its repaint with that
    /// hairstyle (hero-male-1-braid) if ChatGPT painted one.</summary>
    public static string HeroPortraitOf(string portrait, string onBase, string style)
    {
        string hero = HeroPortraitOf(portrait, onBase);
        return style is { Length: > 0 } && HasHero($"{hero}-{style}") ? $"{hero}-{style}" : hero;
    }

    /// <summary>A party member's finished hero portrait, with their hairstyle if it's painted for their face.</summary>
    public static string HeroPortrait(PartyMember member) =>
        HeroPortraitOf(member.Look?.Portrait, PeopleArt.BaseOf(member), member.Look?.HairStyle);

    /// <summary>The portrait a hairstyle repaint was made from (hero-male-1 for hero-male-1-braid). Its armour
    /// and painted hair colour are the repaint's too.</summary>
    public static string HeroBaseOf(string hero) =>
        hero is not null && hero.Split('-').Length > 3 ? hero[..hero.LastIndexOf('-')] : hero;

    /// <summary>The hairstyles a face's finished portrait comes in: its own first, then each repaint. Empty if there's no portrait.</summary>
    public static IReadOnlyList<string> HeroStylesOf(string portrait, string onBase)
    {
        var styles = new List<string>();
        if (HeroHairStyleOf(portrait, onBase, null) is not string own) return styles;
        styles.Add(own);
        string hero = HeroPortraitOf(portrait, onBase);
        foreach (string style in PeopleArt.Hairstyles)
            if (style != own && HasHero($"{hero}-{style}")) styles.Add(style);
        return styles;
    }

    /// <summary>Whether a finished hero portrait is there, painted in memory or loaded from Content. The list in
    /// portraits.json is asked first, so a missing one isn't a failed load every frame.</summary>
    private static bool HasHero(string hero) => InMemoryHeroes.ContainsKey(hero)
        || (Components.PortraitKit.RowsOf(hero) is not null && PeopleArt.LoadPortrait(hero) is not null);

    /// <summary>The hairstyle painted on each hero portrait, 1 to 6 (tools/pixel/sprites_v2_prompts.py's HERO_PORTRAITS).</summary>
    private static readonly string[] MaleHair = { "tousled", "cropped", "long", "tail", "braid", "tousled" };
    private static readonly string[] FemaleHair = { "long", "braid", "tail", "tousled", "cropped", "long" };

    /// <summary>The hair colour each hero portrait was painted with: the colour its mid grey stands for, measured
    /// against the grey repaint. A hero's hair is this until the player picks a colour.</summary>
    private static readonly Dictionary<string, Color> PaintedHair = new(StringComparer.Ordinal)
    {
        ["hero-male-1"] = new Color(209, 174, 168), ["hero-male-2"] = new Color(209, 173, 165), ["hero-male-3"] = new Color(209, 184, 173),
        ["hero-male-4"] = new Color(215, 179, 168), ["hero-male-5"] = new Color(212, 175, 168), ["hero-male-6"] = new Color(208, 177, 161),
        ["hero-female-1"] = new Color(211, 175, 169), ["hero-female-2"] = new Color(211, 177, 169), ["hero-female-3"] = new Color(204, 181, 174),
        ["hero-female-4"] = new Color(209, 176, 163), ["hero-female-5"] = new Color(204, 179, 174), ["hero-female-6"] = new Color(204, 178, 184),
    };

    /// <summary>The five greys a hero portrait's hair is painted in (tools/pixel/portrait_kit.py's HAIR_GREYS), tinted to the hair colour.</summary>
    internal static readonly Color[] HairGreys =
    {
        new(230, 230, 230), new(190, 190, 190), new(150, 150, 150), new(110, 110, 110), new(60, 60, 70),
    };

    /// <summary>The share of a neutral face in the greys before its hair counts as painted in them.</summary>
    private const float GreyHairShare = 0.02f;

    private static readonly Dictionary<string, bool> GreyHair = new(StringComparer.Ordinal);

    /// <summary>Whether the finished hero portraits are in, so the portrait decides the hair.</summary>
    public static bool HaveHeroPortraits => PeopleArt.LoadPortrait("hero-male-1") is not null;

    /// <summary>The hairstyle of a hero's finished portrait, so their sprite's hair matches it; null if there's no portrait.</summary>
    public static string HeroHairStyle(PartyMember member) => HeroHairStyleOf(member.Look?.Portrait, PeopleArt.BaseOf(member), member.Look?.HairStyle);

    /// <summary>The hairstyle of the finished portrait a face and hairstyle pick (the face's own if that
    /// hairstyle isn't painted for it), or null if there's no portrait.</summary>
    public static string HeroHairStyleOf(string portrait, string onBase, string style = null)
    {
        string hero = HeroPortraitOf(portrait, onBase);
        if (!HasHero(hero)) return null;
        if (HeroPortraitOf(portrait, onBase, style) != hero) return style;
        int n = int.Parse(hero[(hero.LastIndexOf('-') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        return (onBase == "female" ? FemaleHair : MaleHair)[n - 1];
    }

    /// <summary>Whether a finished hero portrait's hair is painted in the greys, so it takes any hair colour.
    /// The two whose braid ChatGPT missed (hero-male-5, hero-female-2) aren't yet.</summary>
    public static bool TakesHairColour(string hero)
    {
        if (!InMemoryHeroes.ContainsKey(hero) && GreyHair.TryGetValue(hero, out bool known)) return known;
        bool grey = false;
        if (Finished(hero) is (Color[] pixels, int grid))
        {
            int count = 0;
            for (int i = 0; i < grid * grid && i < pixels.Length; i++)
                if (IsHairGrey(pixels[i])) count++;
            grey = count >= grid * grid * GreyHairShare;
        }
        if (!InMemoryHeroes.ContainsKey(hero)) GreyHair[hero] = grey;
        return grey;
    }

    /// <summary>Whether a face picks a finished portrait whose hair takes any colour.</summary>
    public static bool FaceTakesHairColour(string portrait, string onBase, string style = null) =>
        TakesHairColour(HeroPortraitOf(portrait, onBase, style));

    /// <summary>The colour of a hero's hair, for the portrait and the sprite: the player's pick if their portrait
    /// takes it, else as the portrait was painted. Null if there's no finished portrait.</summary>
    public static Color? HeroHairColour(PartyMember member)
    {
        string hero = HeroPortrait(member);
        if (!HasHero(hero)) return null;
        if (TakesHairColour(hero) && Swatches.Pick(Swatches.Hair, member.Look?.HairTint ?? 0) is Color picked) return picked;
        return PaintedHair.TryGetValue(HeroBaseOf(hero), out Color painted) ? painted : Swatches.Hair[1].Colour;
    }

    private static bool IsHairGrey(Color c)
    {
        if (c.A < 255) return false;
        foreach (Color g in HairGreys)
            if (c.R == g.R && c.G == g.G && c.B == g.B) return true;
        return false;
    }

    private static readonly Dictionary<string, (Texture2D Sheet, string[] Rows)> Made = new(StringComparer.Ordinal);
    private static readonly Dictionary<(Texture2D, int, Point), Texture2D> Busts = new();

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

    /// <summary>Finished hero portraits the self-tests paint in memory, with their rows. Looked at before Content/Portraits.</summary>
    internal static readonly Dictionary<string, (Color[] Pixels, int Width, string[] Rows)> InMemoryHeroes = new(StringComparer.Ordinal);

    /// <summary>What a portrait is made from: the face sheet and its rows, the colours, the layers laid on it in order, and the cache key.</summary>
    /// <param name="Sheet">The finished hero portrait (hero-female-3), or the face part (portrait-face-bright-female).</param>
    /// <param name="Whole">Whether it's a finished hero portrait.</param>
    internal sealed record PortraitRecipe(string Sheet, bool Whole, string[] Rows, Color? Skin, Color? Eyes, Color Hair, (string Name, bool Grey)[] Layers, string Key);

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
        string armour = null;

        // A finished hero portrait has its own face, hair and clothes, so those layers and the beard
        // are skipped. Hair painted in the greys is tinted to the hero's hair colour. Its armour goes
        // on below the chin.
        string hero = HeroPortrait(member);
        string[] finishedRows = InMemoryHeroes.TryGetValue(hero, out var painted) ? painted.Rows
            : PeopleArt.LoadPortrait(hero) is not null ? Components.PortraitKit.RowsOf(hero) : null;
        bool whole = finishedRows is not null;
        var rows = new List<string>();
        if (whole)
        {
            face = hero;
            hair = HeroHairColour(member) ?? hair;
            hairLayer = null;
            outfit = null;
            beard = null;
            armour = ArmourOf(member, HeroBaseOf(hero), Listed(parts, "armour"));
            rows.AddRange(finishedRows);
        }
        else
            foreach (JsonElement r in rowList.EnumerateArray()) rows.Add(r.GetString());

        // Each layer over every expression: collar, armour, hair, beard, hat, ears or horns.
        var laid = new List<(string, bool)>();
        foreach ((string name, bool grey) in new[] { (outfit, false), (armour, false), (hairLayer, true), (beard, true), (hat, false), (people, false) })
            if (name is not null && (name == armour || layers.Contains(name))) laid.Add((name, grey));
        string key = string.Join("|", face, onBase, Swatches.Hex(skin), Swatches.Hex(eyes), Swatches.Hex(hair), hairLayer, beard, people, outfit, hat, armour);
        return new PortraitRecipe(whole ? hero : $"portrait-face-{face}-{onBase}", whole, rows.ToArray(), skin, eyes, hair, laid.ToArray(), key);
    }

    /// <summary>Builds a portrait's pixels from a recipe, or null if its face sheet isn't there.</summary>
    internal static Painted Paint(PortraitRecipe recipe)
    {
        if (PeopleArt.Portraits is not JsonElement parts) return null;
        (Color[] Pixels, int Width)? face = recipe.Whole ? Finished(recipe.Sheet) : Pixels(recipe.Sheet);
        if (face is not (Color[] from, int grid)) return null;
        Color[] pixels = (Color[])from.Clone();
        Color[] fixedSkin = parts.TryGetProperty("skin", out JsonElement s) ? PeopleArt.Colours(s) : null;
        Color[] fixedEyes = parts.TryGetProperty("eyes", out JsonElement e) ? PeopleArt.Colours(e) : null;
        PeopleArt.RecolourExact(pixels, fixedSkin, recipe.Skin, fixedEyes, recipe.Eyes);
        // A finished portrait's grey hair takes the hair colour, and stays over the armour, as it was painted.
        bool[] hairAt = null;
        if (recipe.Whole)
        {
            hairAt = new bool[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
                if (IsHairGrey(pixels[i]))
                {
                    hairAt[i] = true;
                    pixels[i] = PeopleArt.Tint(pixels[i], recipe.Hair);
                }
        }

        foreach ((string name, bool grey) in recipe.Layers)
        {
            if (Pixels("portrait-" + name) is not (Color[] layer, int width) || width != grid || layer.Length < grid * grid) continue;
            var over = new Color[grid * grid];
            Array.Copy(layer, over, over.Length);
            if (!grey) PeopleArt.RecolourExact(over, fixedSkin, recipe.Skin, null, null);
            for (int row = 0; row < recipe.Rows.Length; row++)
                for (int i = 0; i < over.Length; i++)
                {
                    Color c = over[i];
                    if (c.A < 255) continue;
                    int at = row * grid * grid + i;
                    if (hairAt is not null && hairAt[at] && name.StartsWith("armour-", StringComparison.Ordinal)) continue;
                    pixels[at] = grey ? PeopleArt.Tint(c, recipe.Hair) : c;
                }
        }
        return new Painted(pixels, grid, pixels.Length / grid, recipe.Rows);
    }

    /// <summary>The armour on a finished hero portrait: the worn look's, else the first look painted for that portrait, like the sprite. Null if none is.</summary>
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

    /// <summary>A finished hero portrait's pixels and width, or null.</summary>
    private static (Color[] Pixels, int Width)? Finished(string hero) =>
        InMemoryHeroes.TryGetValue(hero, out var painted) ? (painted.Pixels, painted.Width) : Read(PeopleArt.LoadPortrait(hero));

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
        return BustOf(sheet, 0, size);
    }

    /// <summary>A cast member's bust for the party cards, from the neutral face on their portrait sheet, or null if they have none.</summary>
    /// <param name="id">Party member id, like sera.</param>
    /// <param name="size">Bust size in screen pixels.</param>
    public static Texture2D CastBust(string id, Point size)
    {
        if (PeopleArt.Content is null || PortraitKit.RowsOf(id) is not string[] rows) return null;
        Texture2D sheet = PeopleArt.Content.Load<Texture2D>("Portraits/" + id);
        return BustOf(sheet, Math.Max(0, Array.IndexOf(rows, Expressions.Neutral)), size);
    }

    /// <summary>The head and shoulders of one face on a portrait sheet, scaled to a size. Cached.</summary>
    private static Texture2D BustOf(Texture2D sheet, int row, Point size)
    {
        if (Busts.TryGetValue((sheet, row, size), out Texture2D bust) && !bust.IsDisposed) return bust;
        int grid = sheet.Width;
        var face = new Color[grid * grid];
        sheet.GetData(0, new Rectangle(0, row * grid, grid, grid), face, 0, face.Length);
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
        Busts[(sheet, row, size)] = bust;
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
