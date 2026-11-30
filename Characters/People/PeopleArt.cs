using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Characters;

/// <summary>A character's sprite sheet in the new art direction, ready to draw: a row of frames facing right.</summary>
/// <param name="Texture">The frames, side by side.</param>
/// <param name="Frames">How many: 16 (moves then fight), 8 (moves only) or 4 (a townsperson's stand, blink, talk and step).</param>
/// <param name="Frame">How big one frame is, in texels (an art pixel each).</param>
/// <param name="Feet">Where the feet are in a frame, in texels.</param>
public sealed record PeopleSheet(Texture2D Texture, int Frames, Point Frame, Vector2 Feet)
{
    /// <summary>Whether it's a townsperson's four standing frames.</summary>
    public bool Standing => Frames == 4;
}

/// <summary>
/// The people's own sprites (docs/characters-for-ChatGPT.md): each character painted whole by ChatGPT in
/// the style of their dialogue portrait, cut by tools/pixel/cut_character.py into Content/People/v2,
/// one sheet per character, with people.json saying what's there.
/// </summary>
/// <remarks>
/// <para>
/// Whoever has a sheet is drawn as it (WalkerSprite.DrawPeople) instead of their figure from parts,
/// whose skeleton still plays every clip, so the fight's timing and events are unchanged; whoever
/// hasn't is drawn as before. A walker finds its sheet through its Art: ImportedArt tags each figure
/// it hands out with whose it is (an id, or a party member), here.
/// </para>
/// <para>
/// The player and the Soul-Bound are drawn as their class's hero sheet (hero-&lt;class&gt;-&lt;base&gt;),
/// painted bald in four fixed skin tones with blue irises: recoloured to the skin and eyes they picked,
/// with their hairstyle's grey layer tinted their hair colour and moved onto each frame's head, and,
/// for a Stoneborn or a Hearthling, made shorter by taking rows out under the head (never by scaling).
/// Each look's sheet is made once and kept.
/// </para>
/// </remarks>
public static class PeopleArt
{
    /// <summary>Where the sheets are, under Content.</summary>
    public const string Folder = "People/v2";

    /// <summary>How tall a Stoneborn and a Hearthling hero stand against the sheet's grown-up (docs/characters-for-ChatGPT.md §2: 80 and 65 art pixels to 100).</summary>
    private const float StoneShare = 0.8f, HearthShare = 0.65f;

    /// <summary>The grey the hair's shades are measured against: a pixel this light is the hair colour itself.</summary>
    private const float HairMid = 190f;

    /// <summary>Speakers' ids the sheets are under another name (the foes drawn as one of the Cast).</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["red-gull-thug"] = "red-gull",
        ["bosun-grell"] = "grell",
        ["highwayman-hob"] = "hob",
    };

    /// <summary>The creation screen's hairs (hair-01 on, Story/13-art-prompts.md §4.8) as the brief's five hero hairstyles.</summary>
    private static readonly string[] HairStyles =
    {
        "cropped", "cropped", "tousled", "tousled", "cropped", "cropped", "cropped", "tousled", "tail", "cropped",
        "cropped", "cropped", "cropped", "tousled", "long", "tousled", "tousled", "tousled", "long", "tousled",
        "long", "tail", "tousled", "cropped", "tail", "tail", "long", "braid", "long", "long",
    };

    private sealed class Tag
    {
        public string Id;
        public PartyMember Member;
    }

    private sealed class SheetInfo
    {
        public string Id;
        public int Frames;
        public Rectangle[] Heads;
        public Color[] Skin;
        public Color[] Eyes;
        public string Hero;
        public int Height;
    }

    private static readonly ConditionalWeakTable<ImportedFigure, Tag> Tags = new();
    private static readonly Dictionary<string, SheetInfo> Sheets = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SheetInfo> Hairs = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, PeopleSheet> Made = new(StringComparer.Ordinal);
    private static ContentManager _content;
    private static GraphicsDevice _device;
    private static Point _frame = new(144, 144);
    private static Vector2 _feet = new(72, 140);

    /// <summary>The portrait parts people.json lists (PlayerPortraits), or null if there are none.</summary>
    internal static JsonElement? Portraits { get; private set; }

    /// <summary>Whether there's any sheet at all.</summary>
    public static bool Any => Sheets.Count > 0;

    /// <summary>Reads people.json if the build has one and gets ready to load its sheets. Nothing's there until ChatGPT's pictures are cut, and then nobody changes.</summary>
    /// <param name="services">The game's services, for a content manager of the sheets' own.</param>
    /// <param name="device">The device to make recoloured sheets on.</param>
    public static void LoadContent(IServiceProvider services, GraphicsDevice device)
    {
        _device = device;
        _content ??= new ContentManager(services, "Content");
        Sheets.Clear();
        Hairs.Clear();
        Made.Clear();
        Portraits = null;
        string path = Path.Combine(AppContext.BaseDirectory, "Content", Folder, "people.json");
        if (!File.Exists(path)) return;
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = doc.RootElement;
        if (root.TryGetProperty("frame", out JsonElement frame)) _frame = new Point(frame[0].GetInt32(), frame[1].GetInt32());
        if (root.TryGetProperty("feet", out JsonElement feet)) _feet = new Vector2(feet[0].GetSingle(), feet[1].GetSingle());
        if (root.TryGetProperty("sheets", out JsonElement sheets))
            foreach (JsonProperty sheet in sheets.EnumerateObject()) Sheets[sheet.Name] = Info(sheet.Name, sheet.Value);
        if (root.TryGetProperty("hair", out JsonElement hairs))
            foreach (JsonProperty hair in hairs.EnumerateObject()) Hairs[hair.Name] = Info(hair.Name, hair.Value);
        if (root.TryGetProperty("portraits", out JsonElement portraits)) Portraits = portraits.Clone();
    }

    private static SheetInfo Info(string id, JsonElement e)
    {
        var info = new SheetInfo { Id = id, Frames = e.GetProperty("frames").GetInt32() };
        if (e.TryGetProperty("heads", out JsonElement heads))
        {
            info.Heads = new Rectangle[heads.GetArrayLength()];
            int i = 0;
            foreach (JsonElement h in heads.EnumerateArray()) info.Heads[i++] = new Rectangle(h[0].GetInt32(), h[1].GetInt32(), h[2].GetInt32(), h[3].GetInt32());
        }
        if (e.TryGetProperty("skin", out JsonElement skin)) info.Skin = Colours(skin);
        if (e.TryGetProperty("eyes", out JsonElement eyes)) info.Eyes = Colours(eyes);
        if (e.TryGetProperty("hero", out JsonElement hero)) info.Hero = hero.GetString();
        if (e.TryGetProperty("height", out JsonElement height)) info.Height = height.GetInt32();
        return info;
    }

    internal static Color[] Colours(JsonElement list)
    {
        var colours = new Color[list.GetArrayLength()];
        int i = 0;
        foreach (JsonElement hex in list.EnumerateArray())
        {
            int v = Convert.ToInt32(hex.GetString(), 16);
            colours[i++] = new Color((v >> 16) & 255, (v >> 8) & 255, v & 255);
        }
        return colours;
    }

    /// <summary>Notes whose a figure ImportedArt.Get handed out is, if they've a sheet (and forgets a note for someone else, so a shared figure never shows the wrong person).</summary>
    /// <param name="figure">The figure, or null.</param>
    /// <param name="id">Who it was asked for.</param>
    /// <returns>The same figure.</returns>
    public static ImportedFigure Tagged(ImportedFigure figure, string id)
    {
        if (figure is null || Sheets.Count == 0) return figure;
        if (Resolve(id) is not null) Tags.AddOrUpdate(figure, new Tag { Id = id });
        else if (Tags.TryGetValue(figure, out Tag tag) && tag.Id != id) Tags.Remove(figure);
        return figure;
    }

    /// <summary>Notes that a figure ImportedArt.For handed out is a party member's, so the player and the Soul-Bound can be drawn as their class's hero and a companion as their own sheet.</summary>
    /// <param name="figure">The figure, or null.</param>
    /// <param name="member">Whose.</param>
    /// <returns>The same figure.</returns>
    public static ImportedFigure Tagged(ImportedFigure figure, PartyMember member)
    {
        if (figure is null || member is null) return figure;
        Tags.AddOrUpdate(figure, new Tag { Id = member.Id, Member = member });
        return figure;
    }

    /// <summary>The party member a figure was handed out for, or null.</summary>
    /// <param name="figure">The figure.</param>
    public static PartyMember MemberOf(ImportedFigure figure) =>
        figure is not null && Tags.TryGetValue(figure, out Tag tag) ? tag.Member : null;

    /// <summary>Whether someone is drawn as a hero sheet: the player or the Soul-Bound.</summary>
    public static bool IsHero(PartyMember member) => member is not null && (member.Id == Origins.You || member.Id == Origins.SoulBound);

    /// <summary>A sheet's name for someone: their own, an alias's, the cast member or creature an enemy is drawn as, or null if there's none.</summary>
    /// <param name="id">Who.</param>
    public static string Resolve(string id)
    {
        if (id is null || Sheets.Count == 0) return null;
        if (Sheets.ContainsKey(id)) return id;
        if (Aliases.TryGetValue(id, out string alias) && Sheets.ContainsKey(alias)) return alias;
        string whole = id.Split('.')[0];
        if (Sheets.ContainsKey(whole)) return whole;
        if (EnemyCatalog.Exists(id) && EnemyCatalog.Get(id) is EnemyDefinition enemy)
        {
            if (enemy.Cast is not null && Sheets.ContainsKey(enemy.Cast)) return enemy.Cast;
            if (enemy.Creature is not null && Sheets.ContainsKey(enemy.Creature)) return enemy.Creature;
        }
        return null;
    }

    /// <summary>A class's code as the brief names its hero sheets: Fighter fighter, LodgeRanger lodge-ranger.</summary>
    public static string ClassCode(ClassId id)
    {
        string name = id.ToString();
        var code = new System.Text.StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i])) code.Append('-');
            code.Append(char.ToLowerInvariant(name[i]));
        }
        return code.ToString();
    }

    /// <summary>Which base a party member is built on: the base of the face they picked, else by their pronouns.</summary>
    public static string BaseOf(PartyMember member)
    {
        string face = member.Look?.Portrait;
        if (face is not null && face.StartsWith("face-f", StringComparison.Ordinal)) return "female";
        if (face is not null && face.StartsWith("face-m", StringComparison.Ordinal)) return "male";
        return member.Pronouns == Pronouns.She ? "female" : "male";
    }

    /// <summary>The hero sheet's name for a party member, if there's a sheet for their class and base; or null.</summary>
    public static string HeroId(PartyMember member)
    {
        string id = $"hero-{ClassCode(member.Class)}-{BaseOf(member)}";
        return Sheets.ContainsKey(id) ? id : null;
    }

    /// <summary>The hairstyle a party member's hair part is as a hero sheet's hair, or null for none (bald, or a hood).</summary>
    public static string HairStyleOf(CharacterLook look)
    {
        string part = look?.HairPart;
        if (part == string.Empty) return null;
        if (part is not null && part.StartsWith("hair-", StringComparison.Ordinal) &&
            int.TryParse(part.AsSpan(5, Math.Min(2, part.Length - 5)), out int n) && n >= 1)
            return HairStyles[(n - 1) % HairStyles.Length];
        return "tousled";
    }

    /// <summary>The sheet a figure is drawn as, or null to draw it as it is.</summary>
    /// <param name="art">The walker's figure.</param>
    public static PeopleSheet SheetFor(ImportedFigure art)
    {
        if (art is null || Sheets.Count == 0 || !Tags.TryGetValue(art, out Tag tag)) return null;
        if (tag.Member is PartyMember member)
        {
            if (IsHero(member))
            {
                string seen = Signature(member);
                if (LastHero.TryGetValue(member, out Remembered last) && last.Seen == seen) return last.Sheet;
                PeopleSheet sheet = HeroId(member) is string hero ? Hero(hero, member) : null;
                LastHero.AddOrUpdate(member, new Remembered(seen, sheet));
                return sheet;
            }
            return Resolve(member.Id) is string own ? Plain(own) : null;
        }
        return Resolve(tag.Id) is string id ? Plain(id) : null;
    }

    /// <summary>Until their own hairstyle's painted, any that is on their base (so a hero isn't bald when they chose hair); null if none is.</summary>
    private static string AnyHair(string onBase)
    {
        foreach (string id in Hairs.Keys)
            if (id.EndsWith("-" + onBase, StringComparison.Ordinal)) return id;
        return null;
    }

    private sealed record Remembered(string Seen, PeopleSheet Sheet);

    private static readonly ConditionalWeakTable<PartyMember, Remembered> LastHero = new();

    /// <summary>Everything a hero's sheet and portrait are made from, as one string: their class, their look and what's on their head.</summary>
    internal static string Signature(PartyMember member)
    {
        CharacterLook l = member.Look ?? new CharacterLook();
        string extras = l.Extras is null ? "" : string.Join(",", l.Extras);
        member.Equipment.TryGetValue(EquipmentSlot.Head, out string head);
        return string.Join("|", member.Class, l.Ancestry, l.Lineage, l.Portrait, l.HairPart, l.SkinTint, l.HairTint, l.EyeTint, l.HideHelm, extras, head, member.Pronouns);
    }

    /// <summary>A sheet as it was cut, loaded the first time.</summary>
    private static PeopleSheet Plain(string id)
    {
        if (Made.TryGetValue(id, out PeopleSheet made)) return made;
        PeopleSheet sheet = null;
        try
        {
            int frames = Sheets.TryGetValue(id, out SheetInfo info) ? info.Frames : Hairs.TryGetValue(id[(id.IndexOf('-') + 1)..], out SheetInfo hair) ? hair.Frames : 1;
            sheet = new PeopleSheet(_content.Load<Texture2D>(Folder + "/" + id), frames, _frame, _feet);
        }
        catch (ContentLoadException)
        {
        }
        Made[id] = sheet;
        return sheet;
    }

    /// <summary>A hero sheet made for a party member's look: their skin, their eyes, their hair on top, their people's height.</summary>
    private static PeopleSheet Hero(string id, PartyMember member)
    {
        CharacterLook look = member.Look ?? new CharacterLook();
        Color? skin = Swatches.Pick(Swatches.Skin, look.SkinTint);
        Color? eyes = Swatches.Pick(Swatches.Eyes, look.EyeTint);
        Color hairColour = Swatches.Pick(Swatches.Hair, look.HairTint) ?? Swatches.Hair[1].Colour;
        string style = HairStyleOf(look);
        string hairId = style is null ? null : $"{style}-{BaseOf(member)}";
        if (hairId is not null && !Hairs.ContainsKey(hairId)) hairId = AnyHair(BaseOf(member));
        float share = look.Ancestry switch { Ancestry.Stoneborn => StoneShare, Ancestry.Hearthling => HearthShare, _ => 1f };
        string key = string.Join("|", id, Swatches.Hex(skin), Swatches.Hex(eyes), hairId ?? "-", Swatches.Hex(hairColour), share);
        if (Made.TryGetValue(key, out PeopleSheet made)) return made;

        PeopleSheet plain = Plain(id);
        if (plain is null) return null;
        SheetInfo info = Sheets[id];
        int w = plain.Texture.Width, h = plain.Texture.Height;
        var pixels = new Color[w * h];
        plain.Texture.GetData(pixels);
        Recolour(pixels, info.Skin, skin, info.Eyes, eyes);

        if (hairId is not null && Plain("hair-" + hairId) is PeopleSheet hairSheet && hairSheet.Texture.Width == w)
        {
            SheetInfo hairInfo = Hairs[hairId];
            var hair = new Color[w * h];
            hairSheet.Texture.GetData(hair);
            for (int f = 0; f < info.Frames && f < hairInfo.Frames; f++)
            {
                // The hair's head (the template's hero's) onto this hero's head in the frame, by the top middle.
                Point by = Point.Zero;
                if (info.Heads is not null && hairInfo.Heads is not null && f < info.Heads.Length && f < hairInfo.Heads.Length)
                {
                    Rectangle to = info.Heads[f], from = hairInfo.Heads[f];
                    by = new Point(to.Center.X - from.Center.X, to.Top - from.Top);
                }
                Lay(pixels, hair, w, _frame, f, by, hairColour);
            }
        }

        if (share < 1f)
        {
            int rows = (int)MathF.Round((info.Height > 0 ? info.Height : 98) * (1f - share));
            for (int f = 0; f < info.Frames; f++)
                Shorten(pixels, w, _frame, f, rows, info.Heads is not null && f < info.Heads.Length ? info.Heads[f] : Rectangle.Empty, (int)_feet.Y);
        }

        var texture = new Texture2D(_device, w, h);
        texture.SetData(pixels);
        made = plain with { Texture = texture };
        Made[key] = made;
        return made;
    }

    /// <summary>The fixed skin tones to a skin (each kept in its shade's proportion to the lightest, channel by channel), and the iris to the eyes. Premultiplied pixels with hard alpha, so an opaque one's colour is its colour.</summary>
    internal static void Recolour(Color[] pixels, Color[] fixedSkin, Color? skin, Color[] fixedEyes, Color? eyes)
    {
        if (fixedSkin is null || fixedSkin.Length == 0) return;
        var to = new Color[fixedSkin.Length];
        if (skin is Color s)
        {
            Vector3 light = fixedSkin[0].ToVector3();
            for (int i = 0; i < to.Length; i++)
            {
                Vector3 ratio = fixedSkin[i].ToVector3() / Vector3.Max(light, new Vector3(1e-3f));
                to[i] = new Color(Vector3.Clamp(s.ToVector3() * ratio, Vector3.Zero, Vector3.One));
            }
        }
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (c.A < 255) continue;
            if (skin is not null)
            {
                for (int i = 0; i < fixedSkin.Length; i++)
                    if (c.R == fixedSkin[i].R && c.G == fixedSkin[i].G && c.B == fixedSkin[i].B)
                    {
                        pixels[p] = to[i];
                        goto next;
                    }
            }
            if (eyes is Color e && fixedEyes is not null)
                foreach (Color iris in fixedEyes)
                    if (c.R == iris.R && c.G == iris.G && c.B == iris.B)
                    {
                        pixels[p] = e;
                        break;
                    }
            next:;
        }
    }

    /// <summary>A grey layer's pixel tinted a colour: its lightness against HairMid times the colour.</summary>
    internal static Color Tint(Color grey, Color colour)
    {
        float k = grey.R / HairMid;
        return new Color(Vector3.Clamp(colour.ToVector3() * k, Vector3.Zero, Vector3.One));
    }

    /// <summary>Lays one frame of a grey layer, tinted and moved, over a sheet's frame.</summary>
    private static void Lay(Color[] into, Color[] layer, int width, Point frame, int f, Point by, Color colour)
    {
        int x0 = f * frame.X;
        for (int y = 0; y < frame.Y; y++)
            for (int x = 0; x < frame.X; x++)
            {
                Color g = layer[y * width + x0 + x];
                if (g.A < 255) continue;
                int tx = x + by.X, ty = y + by.Y;
                if (tx < 0 || ty < 0 || tx >= frame.X || ty >= frame.Y) continue;
                into[ty * width + x0 + tx] = Tint(g, colour);
            }
    }

    /// <summary>
    /// Makes one frame shorter by taking rows out between the bottom of the head and the feet, evenly
    /// spaced, so the head keeps its size and the feet stay on their line (the way a pixel artist
    /// shrinks a sprite, as tools/pixel/kit/head.py's SEAMS do). A figure lying down loses columns
    /// across its length instead, away from its head.
    /// </summary>
    private static void Shorten(Color[] pixels, int width, Point frame, int f, int count, Rectangle head, int feet)
    {
        int x0 = f * frame.X;
        int top = frame.Y, bottom = -1, left = frame.X, right = -1;
        for (int y = 0; y < frame.Y; y++)
            for (int x = 0; x < frame.X; x++)
                if (pixels[y * width + x0 + x].A > 0)
                {
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                }
        if (bottom < 0) return;
        var cut = new Color[frame.X * frame.Y];
        bool lying = bottom - top < frame.Y / 3 && right - left > bottom - top;
        if (!lying)
        {
            int from = head.IsEmpty ? top + (bottom - top) / 5 : head.Bottom + 1, to = Math.Min(feet, bottom) - 2;
            count = Math.Min(count, Math.Max(0, (to - from) / 2));
            var drop = new HashSet<int>();
            for (int k = 0; k < count; k++) drop.Add(from + (int)((k + 0.5f) * (to - from) / count));
            int write = frame.Y - 1;
            for (int y = frame.Y - 1; y >= 0; y--)
            {
                if (drop.Contains(y)) continue;
                for (int x = 0; x < frame.X; x++) cut[write * frame.X + x] = pixels[y * width + x0 + x];
                write--;
            }
        }
        else
        {
            // The head's at one end: columns come out of the rest, which closes up toward the head.
            bool headLeft = head.IsEmpty || head.Center.X < (left + right) / 2;
            int from = headLeft ? (head.IsEmpty ? left : head.Right) + 1 : left + 1, to = headLeft ? right - 1 : (head.IsEmpty ? right : head.Left) - 1;
            count = Math.Min(count / 2, Math.Max(0, (to - from) / 2));
            var drop = new HashSet<int>();
            for (int k = 0; k < count; k++) drop.Add(from + (int)((k + 0.5f) * (to - from) / Math.Max(1, count)));
            int write = headLeft ? 0 : frame.X - 1, step = headLeft ? 1 : -1;
            for (int x = headLeft ? 0 : frame.X - 1; x >= 0 && x < frame.X; x += step)
            {
                if (drop.Contains(x)) continue;
                for (int y = 0; y < frame.Y; y++) cut[y * frame.X + write] = pixels[y * width + x0 + x];
                write += step;
            }
        }
        for (int y = 0; y < frame.Y; y++)
            Array.Copy(cut, y * frame.X, pixels, y * width + x0, frame.X);
    }

    /// <summary>A sheet's texture loaded through the sheets' content manager, or null if it isn't there.</summary>
    internal static Texture2D Load(string name)
    {
        try
        {
            return _content?.Load<Texture2D>(Folder + "/" + name);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>The device sheets are made on.</summary>
    internal static GraphicsDevice Device => _device;
}
