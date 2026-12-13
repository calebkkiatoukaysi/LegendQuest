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

/// <summary>A character's sprite sheet in the new art style, ready to draw: a row of frames facing right.</summary>
/// <param name="Texture">The frames, side by side.</param>
/// <param name="Frames">Frame count: 16 (moves then fight), 8 (moves only) or 4 (a townsperson's stand, blink, talk and step).</param>
/// <param name="Frame">Frame size, in texels (one art pixel each).</param>
/// <param name="Feet">Feet position in a frame, in texels.</param>
public sealed record PeopleSheet(Texture2D Texture, int Frames, Point Frame, Vector2 Feet)
{
    /// <summary>Whether it's a townsperson's four standing frames.</summary>
    public bool Standing => Frames == 4;

    /// <summary>A hero built on a look: the fight set it used (fight or fight-bow). Null on a class sheet.</summary>
    public string Set { get; init; }

    /// <summary>A hero built on a look: each frame's grip after shortening, or null where nothing's in hand.</summary>
    public GripPoint?[] Grips { get; init; }

    /// <summary>The same frames without the main weapon, for walkers that draw it themselves. Null if there's no weapon.</summary>
    public Texture2D Bare { get; init; }

    /// <summary>The main weapon walkers draw on the hand, or null.</summary>
    public WeaponLayer Weapon { get; init; }

    /// <summary>Whether the main weapon is in the hand on a frame. The bow set has its bow painted in.</summary>
    public bool Holds(int frame) => Weapon is not null && Grips is { } grips && frame >= 0 && frame < grips.Length && grips[frame] is not null
        && !(Set == "fight-bow" && frame >= 8);
}

/// <summary>A main weapon drawn at run time: its turned cells, each cell's grip, and how far the tip is from the grip.</summary>
public sealed record WeaponLayer(Texture2D Texture, Point Cell, Point[] Grips, float Length);

/// <summary>Where a hand grips in a frame (texels) and the angle toward the weapon's tip (degrees, 0 is right, clockwise).</summary>
public readonly record struct GripPoint(Point At, float Degrees);

/// <summary>Where the off-hand item goes in a frame (texels), and whether it's in front of the body.</summary>
public readonly record struct OffHandPoint(Point At, bool Front);

/// <summary>
/// Character sprites (docs/characters-for-ChatGPT.md): each character painted whole by ChatGPT in
/// the style of their dialogue portrait, cut by tools/pixel/cut_character.py into Content/People/v2,
/// one sheet each, listed in people.json.
/// </summary>
/// <remarks>
/// <para>
/// Anyone with a sheet is drawn from it (WalkerSprite.DrawPeople) instead of their parts figure. The
/// skeleton still plays every clip, so fight timing and events don't change. Anyone without one is
/// drawn as before. A walker finds its sheet through its Art: ImportedArt tags each figure it hands
/// out with who it belongs to (an id or a party member).
/// </para>
/// <para>
/// The player and the Soul-Bound are drawn from their armour's look (look-&lt;armour&gt;-&lt;base&gt;)
/// with their weapon, shield and helmet laid on (HeroGear). Until a look is painted they use their
/// class's hero sheet (hero-&lt;class&gt;-&lt;base&gt;) with only the helmet. Both are painted bald
/// with the skin on four fixed tones and blue eyes, and come with a marks sheet that says how much of
/// each pixel is skin and iris. The sheet is recolored by those marks to their chosen skin and eyes,
/// their hairstyle's grey layer is tinted and placed on each frame's head, and Stoneborn or
/// Hearthling heroes are made shorter by removing rows below the head (never by scaling). Each
/// look's sheet is made once and cached, and the one it replaces is freed.
/// </para>
/// </remarks>
public static class PeopleArt
{
    /// <summary>Folder of the sheets, under Content.</summary>
    public const string Folder = "People/v2";

    /// <summary>What a hero's or a look's marks sheet is called after its sheet (hero-druid-male-marks). Red is how much of a pixel is skin, blue how much is iris.</summary>
    internal const string MarksSuffix = "-marks";

    /// <summary>Height of Stoneborn and Hearthling heroes relative to the sheet's adult (docs/characters-for-ChatGPT.md §2: 80 and 65 art pixels to 100).</summary>
    private const float StoneShare = 0.8f, HearthShare = 0.65f;

    /// <summary>Reference grey for hair shading. A pixel this light becomes the hair color exactly.</summary>
    private const float HairMid = 190f;

    /// <summary>Speaker ids whose sheets use another name (foes drawn as one of the Cast).</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["red-gull-thug"] = "red-gull",
        ["bosun-grell"] = "grell",
        ["highwayman-hob"] = "hob",
        ["refugee-mother"] = "hedda",
        ["elara-hooded"] = "elara",
    };

    /// <summary>Maps the creation screen's hairs (hair-01 on, Story/13-art-prompts.md §4.8) to the brief's five hero hairstyles.</summary>
    private static readonly string[] HairStyles =
    {
        "cropped", "cropped", "tousled", "tousled", "cropped", "cropped", "cropped", "tousled", "tail", "cropped",
        "cropped", "cropped", "cropped", "tousled", "long", "tousled", "tousled", "tousled", "long", "tousled",
        "long", "tail", "tousled", "cropped", "tail", "tail", "long", "braid", "long", "long",
    };

    /// <summary>The five hero hairstyles the creation screen offers, in its order.</summary>
    public static readonly string[] Hairstyles = { "cropped", "tousled", "long", "tail", "braid" };

    private sealed class Tag
    {
        public string Id;
        public PartyMember Member;
    }

    internal sealed class SheetInfo
    {
        public string Id;
        public int Frames;
        public Rectangle[] Heads;
        public Color[] Skin;
        public Color[] Eyes;
        public string Hero;
        public int Height;

        // Looks only: the sets that were cut, and the grip and off-hand points of all 24 frames.
        public HashSet<string> Sets = new(StringComparer.Ordinal);
        public GripPoint?[] Grips;
        public OffHandPoint?[] OffHand;

        // Helmets only: whether it hides the hair.
        public bool CoversHair;
    }

    /// <summary>A weapon's 16 turned cells, or a shield's one picture, and where the hand holds each.</summary>
    internal sealed class GearInfo
    {
        public Point Cell;
        public Point[] Grips;
    }

    private static readonly ConditionalWeakTable<ImportedFigure, Tag> Tags = new();
    private static readonly Dictionary<string, SheetInfo> Sheets = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, SheetInfo> Hairs = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, PeopleSheet> Made = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, SheetInfo> Looks = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, SheetInfo> Helms = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, GearInfo> Weapons = new(StringComparer.Ordinal);
    internal static readonly Dictionary<string, GearInfo> Shields = new(StringComparer.Ordinal);

    /// <summary>Sheets the self-tests paint in memory, by texture name. Looked at before Content.</summary>
    internal static readonly Dictionary<string, (Color[] Pixels, int Width)> InMemory = new(StringComparer.Ordinal);

    /// <summary>Hero sheets nobody wears any more. Their textures are disposed at the start of the next frame.</summary>
    private static readonly List<PeopleSheet> Retiring = new();
    private static ContentManager _content;
    private static GraphicsDevice _device;
    private static Point _frame = new(144, 144);
    private static Vector2 _feet = new(72, 140);
    private static int _density = 1;

    /// <summary>Texels per art pixel in the sheets (people.json's density). At 2 a texel is one screen pixel, so ChatGPT's painting keeps its detail.</summary>
    public static int Density => _density;

    /// <summary>World pixels per texel: a sheet is drawn at this scale.</summary>
    public static float TexelSize => ImportedFigure.Texel * ArtSettings.ArtScale / _density;

    /// <summary>The portrait parts listed in people.json (PlayerPortraits), or null if there are none.</summary>
    internal static JsonElement? Portraits { get; private set; }

    /// <summary>Reads people.json if the build has one and prepares to load its sheets. Without it nothing changes.</summary>
    /// <param name="services">The game's services, for the sheets' own content manager.</param>
    /// <param name="device">Graphics device for recolored sheets.</param>
    public static void LoadContent(IServiceProvider services, GraphicsDevice device)
    {
        _device = device;
        _content ??= new ContentManager(services, "Content");
        ReadManifest(Path.Combine(AppContext.BaseDirectory, "Content", Folder, "people.json"));
    }

    /// <summary>Reads the sheet list from people.json, replacing what was read before. Needs no graphics device.</summary>
    /// <param name="path">The people.json file.</param>
    /// <returns>False if there's no such file (then there are no sheets).</returns>
    public static bool ReadManifest(string path)
    {
        if (!File.Exists(path))
        {
            ReadJson("{}");
            return false;
        }
        ReadJson(File.ReadAllText(path));
        return true;
    }

    /// <summary>Reads the sheet list from people.json's text, replacing what was read before.</summary>
    internal static void ReadJson(string json)
    {
        Sheets.Clear();
        Hairs.Clear();
        Made.Clear();
        Looks.Clear();
        Helms.Clear();
        Weapons.Clear();
        Shields.Clear();
        Portraits = null;
        using JsonDocument doc = JsonDocument.Parse(json);
        JsonElement root = doc.RootElement;
        if (root.TryGetProperty("frame", out JsonElement frame)) _frame = new Point(frame[0].GetInt32(), frame[1].GetInt32());
        if (root.TryGetProperty("feet", out JsonElement feet)) _feet = new Vector2(feet[0].GetSingle(), feet[1].GetSingle());
        _density = root.TryGetProperty("density", out JsonElement density) ? Math.Max(1, density.GetInt32()) : 1;
        if (root.TryGetProperty("sheets", out JsonElement sheets))
            foreach (JsonProperty sheet in sheets.EnumerateObject()) Sheets[sheet.Name] = Info(sheet.Name, sheet.Value);
        if (root.TryGetProperty("hair", out JsonElement hairs))
            foreach (JsonProperty hair in hairs.EnumerateObject()) Hairs[hair.Name] = Info(hair.Name, hair.Value);
        if (root.TryGetProperty("portraits", out JsonElement portraits)) Portraits = portraits.Clone();
        if (root.TryGetProperty("looks", out JsonElement looks))
            foreach (JsonProperty look in looks.EnumerateObject()) Looks[look.Name] = Info(look.Name, look.Value);
        if (root.TryGetProperty("helms", out JsonElement helms))
            foreach (JsonProperty helm in helms.EnumerateObject()) Helms[helm.Name] = Info(helm.Name, helm.Value);
        if (root.TryGetProperty("weapons", out JsonElement weapons))
            foreach (JsonProperty weapon in weapons.EnumerateObject())
            {
                var grips = new List<Point>();
                foreach (JsonElement g in weapon.Value.GetProperty("grips").EnumerateArray()) grips.Add(Pair(g));
                Weapons[weapon.Name] = new GearInfo { Cell = Pair(weapon.Value.GetProperty("cell")), Grips = grips.ToArray() };
            }
        if (root.TryGetProperty("shields", out JsonElement shields))
            foreach (JsonProperty shield in shields.EnumerateObject())
                Shields[shield.Name] = new GearInfo { Cell = Pair(shield.Value.GetProperty("cell")), Grips = new[] { Pair(shield.Value.GetProperty("grip")) } };
    }

    private static Point Pair(JsonElement e) => new(e[0].GetInt32(), e[1].GetInt32());

    /// <summary>
    /// The id a room NPC's figure is asked for: their creature, their cast member, or their own id if
    /// they have a look or a sheet of their own, otherwise their townsfolk sheet. So the innkeeper on
    /// the baker's sheet shows her own painted sprite once there is one.
    /// </summary>
    public static string NpcArtId(LegendQuest.World.MapNpc npc) =>
        npc.Creature ?? npc.Cast ?? (npc.Look is not null || Resolve(npc.Id) is not null ? npc.Id : npc.Sheet);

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
        if (e.TryGetProperty("sheets", out JsonElement sets))
            foreach (JsonElement set in sets.EnumerateArray()) info.Sets.Add(set.GetString());
        if (e.TryGetProperty("grips", out JsonElement grips))
        {
            info.Grips = new GripPoint?[grips.GetArrayLength()];
            int i = 0;
            foreach (JsonElement g in grips.EnumerateArray())
                info.Grips[i++] = g.ValueKind == JsonValueKind.Null ? null : new GripPoint(Pair(g), g[2].GetSingle());
        }
        if (e.TryGetProperty("offhand", out JsonElement offHand))
        {
            info.OffHand = new OffHandPoint?[offHand.GetArrayLength()];
            int i = 0;
            foreach (JsonElement o in offHand.EnumerateArray())
                info.OffHand[i++] = o.ValueKind == JsonValueKind.Null ? null : new OffHandPoint(Pair(o), o[2].GetInt32() == 1);
        }
        if (e.TryGetProperty("covers_hair", out JsonElement covers)) info.CoversHair = covers.GetBoolean();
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

    /// <summary>
    /// Records whose figure ImportedArt.Get returned, if they have a sheet. Clears the record if it's
    /// someone else's, so a shared figure never shows the wrong person.
    /// </summary>
    /// <param name="figure">The figure, or null.</param>
    /// <param name="id">Who it was requested for.</param>
    /// <returns>The same figure.</returns>
    public static ImportedFigure Tagged(ImportedFigure figure, string id)
    {
        if (figure is null || Sheets.Count == 0) return figure;
        if (Resolve(id) is not null) Tags.AddOrUpdate(figure, new Tag { Id = id });
        else if (Tags.TryGetValue(figure, out Tag tag) && tag.Id != id) Tags.Remove(figure);
        return figure;
    }

    /// <summary>Records that a figure from ImportedArt.For is a party member's, so heroes use their class sheet and companions their own.</summary>
    /// <param name="figure">The figure, or null.</param>
    /// <param name="member">Whose it is.</param>
    /// <returns>The same figure.</returns>
    public static ImportedFigure Tagged(ImportedFigure figure, PartyMember member)
    {
        if (figure is null || member is null) return figure;
        Tags.AddOrUpdate(figure, new Tag { Id = member.Id, Member = member });
        return figure;
    }

    /// <summary>The party member a figure was made for, or null.</summary>
    public static PartyMember MemberOf(ImportedFigure figure) =>
        figure is not null && Tags.TryGetValue(figure, out Tag tag) ? tag.Member : null;

    /// <summary>Whether someone uses a hero sheet: the player or the Soul-Bound.</summary>
    public static bool IsHero(PartyMember member) => member is not null && (member.Id == Origins.You || member.Id == Origins.SoulBound);

    /// <summary>The sheet name for someone: their own, an alias, the cast member or creature an enemy is drawn as, or null.</summary>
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

    /// <summary>A class's code as used in hero sheet names: Fighter is fighter, LodgeRanger is lodge-ranger.</summary>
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

    /// <summary>A party member's base: from their chosen face, otherwise from their pronouns.</summary>
    public static string BaseOf(PartyMember member)
    {
        string face = member.Look?.Portrait;
        if (face is not null && face.StartsWith("face-f", StringComparison.Ordinal)) return "female";
        if (face is not null && face.StartsWith("face-m", StringComparison.Ordinal)) return "male";
        return member.Pronouns == Pronouns.She ? "female" : "male";
    }

    /// <summary>The hero sheet name for a party member if their class and base have one, or null.</summary>
    public static string HeroId(PartyMember member)
    {
        string id = $"hero-{ClassCode(member.Class)}-{BaseOf(member)}";
        return Sheets.ContainsKey(id) ? id : null;
    }

    /// <summary>A party member's hero hairstyle, or null for bald. Older saves only have a hair part.</summary>
    public static string HairStyleOf(CharacterLook look)
    {
        if (look?.HairStyle is string style) return style.Length == 0 ? null : style;
        string part = look?.HairPart;
        if (part == string.Empty) return null;
        if (part is not null && part.StartsWith("hair-", StringComparison.Ordinal) &&
            int.TryParse(part.AsSpan(5, Math.Min(2, part.Length - 5)), out int n) && n >= 1)
            return HairStyles[(n - 1) % HairStyles.Length];
        return "tousled";
    }

    /// <summary>The sheet to draw a figure with, or null to draw it normally.</summary>
    public static PeopleSheet SheetFor(ImportedFigure art)
    {
        if (art is null || Sheets.Count == 0 || !Tags.TryGetValue(art, out Tag tag)) return null;
        if (tag.Member is PartyMember member)
        {
            if (IsHero(member)) return HeroSheet(member);
            return Resolve(member.Id) is string own ? Plain(own) : null;
        }
        return Resolve(tag.Id) is string id ? Plain(id) : null;
    }

    /// <summary>Until their own hairstyle is painted, any hairstyle painted for their base (so a hero who chose hair isn't bald). Null if none.</summary>
    private static string AnyHair(string onBase)
    {
        foreach (string id in Hairs.Keys)
            if (id.EndsWith("-" + onBase, StringComparison.Ordinal)) return id;
        return null;
    }

    private sealed record Remembered(string Seen, PeopleSheet Sheet);

    private static readonly ConditionalWeakTable<PartyMember, Remembered> LastHero = new();

    /// <summary>A hero's sheet, rebuilt only when something it depends on changes. The sheet it replaces is retired.</summary>
    internal static PeopleSheet HeroSheet(PartyMember member)
    {
        string seen = Signature(member);
        LastHero.TryGetValue(member, out Remembered last);
        if (last is not null && last.Seen == seen) return last.Sheet;
        PeopleSheet sheet = Hero(member);
        LastHero.AddOrUpdate(member, new Remembered(seen, sheet));
        if (last?.Sheet is PeopleSheet old && !ReferenceEquals(old, sheet)) Retire(old);
        return sheet;
    }

    /// <summary>Drops a hero sheet from the cache unless another hero still wears it. Its texture goes next frame, since a SpriteBatch may still hold it.</summary>
    private static void Retire(PeopleSheet old)
    {
        foreach (KeyValuePair<PartyMember, Remembered> other in LastHero)
            if (ReferenceEquals(other.Value.Sheet, old)) return;
        foreach (KeyValuePair<string, PeopleSheet> made in Made)
            if (ReferenceEquals(made.Value, old))
            {
                Made.Remove(made.Key);
                break;
            }
        Retiring.Add(old);
    }

    /// <summary>Disposes the hero sheets retired since the last frame. Called at the start of each Draw.</summary>
    public static void NextFrame()
    {
        foreach (PeopleSheet old in Retiring)
        {
            old.Texture?.Dispose();
            old.Bare?.Dispose();
        }
        Retiring.Clear();
    }

    /// <summary>Whether a hero sheet is waiting to be disposed (for the self-tests).</summary>
    internal static bool IsRetiring(PeopleSheet sheet) => Retiring.Exists(s => ReferenceEquals(s, sheet));

    /// <summary>Whether a hero sheet is still in the cache (for the self-tests).</summary>
    internal static bool IsCached(PeopleSheet sheet)
    {
        foreach (PeopleSheet made in Made.Values)
            if (ReferenceEquals(made, sheet)) return true;
        return false;
    }

    /// <summary>Everything a hero's sheet and portrait depend on, as one string: class, look, headwear and gear.</summary>
    internal static string Signature(PartyMember member)
    {
        CharacterLook l = member.Look ?? new CharacterLook();
        string extras = l.Extras is null ? "" : string.Join(",", l.Extras);
        string Layer(EquipmentSlot slot) => member.WornIn(slot)?.Layer ?? "-";
        return string.Join("|", member.Class, l.Ancestry, l.Lineage, l.Portrait, l.HairPart, HairStyleOf(l) ?? "bald", l.SkinTint, l.HairTint, l.EyeTint, l.HideHelm, extras,
            Layer(EquipmentSlot.Head), Layer(EquipmentSlot.Body), Layer(EquipmentSlot.MainHand), Layer(EquipmentSlot.OffHand), member.Pronouns);
    }

    /// <summary>A sheet as cut, loaded the first time.</summary>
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

    /// <summary>What a hero's sheet is made from: their gear, colours, hair and height, and the cache key for all of it.</summary>
    internal sealed record HeroRecipe(HeroGear Gear, Color? Skin, Color? Eyes, string HairId, Color HairColour, float Share, string Key);

    /// <summary>A hero sheet's pixels, before it becomes a texture.</summary>
    internal sealed record Composed(Color[] Pixels, int Width, int Height, int Frames, GripPoint?[] Grips, Color[] Bare = null);

    /// <summary>A hero's recipe, or null if there's nothing to draw them with (then their parts figure is drawn).</summary>
    internal static HeroRecipe Recipe(PartyMember member)
    {
        if (HeroGear.For(member) is not HeroGear gear) return null;
        CharacterLook look = member.Look ?? new CharacterLook();
        Color? skin = Swatches.Pick(Swatches.Skin, look.SkinTint);
        Color? eyes = Swatches.Pick(Swatches.Eyes, look.EyeTint);
        // The same hairstyle and colour as their portrait: a finished one's, else their picks.
        Color hairColour = PlayerPortraits.HeroHairColour(member) ?? Swatches.Pick(Swatches.Hair, look.HairTint) ?? Swatches.Hair[1].Colour;
        string style = gear.Hair ? PlayerPortraits.HeroHairStyle(member) ?? HairStyleOf(look) : null;
        string hairId = style is null ? null : $"{style}-{BaseOf(member)}";
        if (hairId is not null && !Hairs.ContainsKey(hairId)) hairId = AnyHair(BaseOf(member));
        float share = look.Ancestry switch { Ancestry.Stoneborn => StoneShare, Ancestry.Hearthling => HearthShare, _ => 1f };
        string key = string.Join("|", gear.Sheet, gear.Set ?? "-", gear.Weapon ?? "-", gear.OffHand ?? "-", gear.Helm ?? "-",
            Swatches.Hex(skin), Swatches.Hex(eyes), hairId ?? "-", Swatches.Hex(hairColour), share);
        return new HeroRecipe(gear, skin, eyes, hairId, hairColour, share, key);
    }

    /// <summary>A hero sheet made for a party member: their look and gear, skin, eyes, hair and ancestry height.</summary>
    private static PeopleSheet Hero(PartyMember member)
    {
        if (Recipe(member) is not HeroRecipe recipe) return null;
        if (Made.TryGetValue(recipe.Key, out PeopleSheet made)) return made;
        if (Compose(recipe) is not Composed built) return null;
        // The headless self-tests have no graphics device. They check the pixels through Compose.
        Texture2D texture = null, bare = null;
        WeaponLayer weapon = null;
        if (_device is not null)
        {
            texture = new Texture2D(_device, built.Width, built.Height);
            texture.SetData(built.Pixels);
            weapon = built.Bare is not null ? WeaponLayerOf(recipe.Gear.Weapon) : null;
            if (weapon is not null)
            {
                bare = new Texture2D(_device, built.Width, built.Height);
                bare.SetData(built.Bare);
            }
        }
        made = new PeopleSheet(texture, built.Frames, _frame, _feet) { Set = recipe.Gear.Set, Grips = built.Grips, Bare = bare, Weapon = weapon };
        Made[recipe.Key] = made;
        return made;
    }

    /// <summary>Builds a hero sheet's pixels from a recipe, or null if its sheet isn't there.</summary>
    internal static Composed Compose(HeroRecipe recipe)
    {
        HeroGear gear = recipe.Gear;
        if (Pixels(gear.Sheet) is not (Color[] strip, int stripWidth)) return null;
        SheetInfo info = gear.Look is null ? Sheets[gear.Sheet] : Looks[gear.Look];
        int h = strip.Length / stripWidth, w, frames;
        Color[] pixels;
        int[] from;
        if (gear.Look is null)
        {
            // The class sheet as it is.
            frames = info.Frames;
            w = stripWidth;
            pixels = (Color[])strip.Clone();
            from = new int[frames];
            for (int f = 0; f < frames; f++) from[f] = f;
        }
        else
        {
            // A look: its 8 walking frames, then the 8 frames of the grip's fight set.
            frames = 16;
            w = frames * _frame.X;
            pixels = new Color[w * h];
            int set = 8 * (1 + Array.IndexOf(HeroGear.Sets, gear.Set));
            from = new int[frames];
            for (int f = 0; f < frames; f++)
            {
                from[f] = f < 8 ? f : set + f - 8;
                for (int y = 0; y < h; y++) Array.Copy(strip, y * stripWidth + from[f] * _frame.X, pixels, y * w + f * _frame.X, _frame.X);
            }
        }
        Rectangle[] heads = Pick(info.Heads, from);
        GripPoint?[] grips = Pick(info.Grips, from);
        OffHandPoint?[] offHand = Pick(info.OffHand, from);

        // The sheet's marks, for the same frames: how much of each pixel is skin, and how much is iris.
        var skinAt = new byte[pixels.Length];
        var irisAt = new byte[pixels.Length];
        if (Pixels(gear.Sheet + MarksSuffix) is (Color[] marks, int marksWidth) && marksWidth == stripWidth && marks.Length == strip.Length)
            for (int f = 0; f < frames; f++)
                for (int y = 0; y < h; y++)
                {
                    int read = y * stripWidth + from[f] * _frame.X, write = y * w + f * _frame.X;
                    for (int x = 0; x < _frame.X; x++)
                    {
                        skinAt[write + x] = marks[read + x].R;
                        irisAt[write + x] = marks[read + x].B;
                    }
                }

        // The crown's greys are worked out before recolouring, while the skin is still as painted.
        (bool[] face, bool[] eyes) = FaceOf(skinAt, irisAt);
        byte[] crown = CrownGreysOf(pixels, skinAt, info.Skin);
        if (info.Skin is { Length: > 0 })
        {
            bool blueEyed = info.Eyes is { Length: > 0 };
            Recolour(pixels, skinAt, irisAt, info.Skin[0], recipe.Skin, blueEyed ? info.Eyes[0] : default, blueEyed ? recipe.Eyes : null);
        }
        if (recipe.HairId is not null && Pixels("hair-" + recipe.HairId) is (Color[] hair, int hairWidth) && hairWidth == w)
            LayHead(pixels, w, frames, heads, hair, Hairs[recipe.HairId], recipe.HairColour, face, eyes, crown, skinAt);
        if (gear.Helm is not null && Pixels(gear.Helm) is (Color[] helm, int helmWidth) && helmWidth == w)
            LayHead(pixels, w, frames, heads, helm, Helms[gear.Helm["helm-".Length..]], null);

        if (recipe.Share < 1f)
        {
            int rows = (int)MathF.Round((info.Height > 0 ? info.Height : 98 * _density) * (1f - recipe.Share));
            for (int f = 0; f < frames; f++)
            {
                Dropped dropped = Shorten(pixels, w, _frame, f, rows, heads is not null && f < heads.Length ? heads[f] : Rectangle.Empty, (int)_feet.Y);
                // Grip and off-hand points move with the rows taken out, so the gear still lands in the hand.
                if (grips?[f] is GripPoint g) grips[f] = g with { At = dropped.Move(g.At) };
                if (offHand?[f] is OffHandPoint o) offHand[f] = o with { At = dropped.Move(o.At) };
            }
        }

        Color[] bare = null;
        // Gear goes on after shortening, so weapons and shields never lose rows. The class sheet gets none.
        if (gear.Look is not null)
        {
            HeroGear.Picture weapon = Picture(gear.Weapon), off = Picture(gear.OffHand);
            // Walkers draw the weapon themselves so it can swing between frames. The inventory uses the baked one.
            bare = weapon is not null ? (Color[])pixels.Clone() : null;
            for (int f = 0; f < frames; f++)
            {
                // The bow is painted into its own fight frames.
                bool held = gear.Set != "fight-bow" || f < 8;
                // A two-hander's handle goes through both hands when they're close. The grips kept for arrows and trails match.
                if (gear.TwoHands && grips is not null) grips[f] = HeroGear.BothHands(grips[f], offHand?[f]);
                HeroGear.Lay(pixels, w, _frame, f, grips?[f], offHand?[f], held ? weapon : null, off);
                if (bare is not null) HeroGear.Lay(bare, w, _frame, f, grips?[f], offHand?[f], null, off);
            }
        }
        return new Composed(pixels, w, h, frames, grips, bare);
    }

    /// <summary>The per-frame values of the frames a hero sheet was made from, or null.</summary>
    private static T[] Pick<T>(T[] all, int[] from)
    {
        if (all is null) return null;
        var picked = new T[from.Length];
        for (int f = 0; f < from.Length; f++) picked[f] = from[f] < all.Length ? all[from[f]] : default;
        return picked;
    }

    /// <summary>Weapon textures for walkers, by id. Shared by every sheet, so they're never retired.</summary>
    private static readonly Dictionary<string, WeaponLayer> WeaponLayers = new(StringComparer.Ordinal);

    /// <summary>A weapon's turned cells as a texture, with each cell's grip and the tip's distance from the grip. Null if it isn't painted.</summary>
    private static WeaponLayer WeaponLayerOf(string id)
    {
        if (id is null || _device is null) return null;
        if (WeaponLayers.TryGetValue(id, out WeaponLayer kept) && !kept.Texture.IsDisposed) return kept;
        if (Picture(id) is not HeroGear.Picture picture) return null;
        Point cell = picture.Info.Cell, grip = picture.Info.Grips[0];
        // Cell 0 points right, so the tip is the furthest painted column. A soft edge pixel under half doesn't count.
        int tip = grip.X;
        for (int y = 0; y < cell.Y; y++)
            for (int x = 0; x < cell.X; x++)
                if (picture.Pixels[y * picture.Width + x].A >= 128) tip = Math.Max(tip, x);
        var texture = new Texture2D(_device, picture.Width, picture.Pixels.Length / picture.Width);
        texture.SetData(picture.Pixels);
        return WeaponLayers[id] = new WeaponLayer(texture, cell, picture.Info.Grips, tip - grip.X + 1);
    }

    /// <summary>A weapon's or shield's picture and grip points, or null if it isn't painted.</summary>
    private static HeroGear.Picture Picture(string id)
    {
        if (id is null) return null;
        GearInfo info = id.StartsWith("shield-", StringComparison.Ordinal) ? Shields.GetValueOrDefault(id["shield-".Length..]) : Weapons.GetValueOrDefault(id["weapon-".Length..]);
        return info is not null && Pixels(id) is (Color[] pixels, int width) ? new HeroGear.Picture(pixels, width, info) : null;
    }

    /// <summary>A sheet's pixels and width: painted in memory by the self-tests, or loaded from Content. Null if it's missing.</summary>
    private static (Color[] Pixels, int Width)? Pixels(string id)
    {
        if (InMemory.TryGetValue(id, out (Color[] Pixels, int Width) painted)) return painted;
        if (_content is null) return null;
        if (id.EndsWith(MarksSuffix, StringComparison.Ordinal)) return MarksPixels(id);
        if (Plain(id) is not PeopleSheet sheet) return null;
        var pixels = new Color[sheet.Texture.Width * sheet.Texture.Height];
        sheet.Texture.GetData(pixels);
        return (pixels, sheet.Texture.Width);
    }

    /// <summary>A marks sheet's pixels. Marks are only read while a hero is made, never drawn, so the texture is loaded on its own and let go straight after.</summary>
    private static (Color[] Pixels, int Width)? MarksPixels(string id)
    {
        using var reader = new ContentManager(_content.ServiceProvider, _content.RootDirectory);
        try
        {
            var texture = reader.Load<Texture2D>(Folder + "/" + id);
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            return (pixels, texture.Width);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>How far across the head box (from the back) the face starts, and how far down the brow is when a frame shows no eyes.</summary>
    private const float FaceFront = 0.45f, BrowDepth = 0.35f;

    /// <summary>How far down from the top of the head the hairline is at the front, as a share of the head's width.</summary>
    private const float CrownFront = 0.3f;

    /// <summary>The hair grey that bare crown skin turns into, for each fixed skin tone, lightest first.</summary>
    private static readonly byte[] CrownGreys = { 150, 110, 60, 60 };

    /// <summary>A mark this strong (of 255) makes a pixel count as face or eye for the hair. A pixel this solid counts as painted.</summary>
    private const byte Marked = 128;

    /// <summary>Which pixels of a sheet are its face (skin or iris, marked at least half), and which are the eyes.</summary>
    internal static (bool[] Face, bool[] Eyes) FaceOf(byte[] skinAt, byte[] irisAt)
    {
        var face = new bool[skinAt.Length];
        var eyes = new bool[skinAt.Length];
        for (int p = 0; p < skinAt.Length; p++)
        {
            eyes[p] = irisAt[p] >= Marked;
            face[p] = eyes[p] || skinAt[p] >= Marked;
        }
        return (face, eyes);
    }

    /// <summary>
    /// The hair grey each skin pixel would turn into as bare crown, or 0 where there's no skin. It goes by how
    /// light the painted skin is against the fixed tones: a pixel at a tone gets that tone's grey, one between
    /// two tones a grey between theirs.
    /// </summary>
    internal static byte[] CrownGreysOf(Color[] pixels, byte[] skinAt, Color[] fixedSkin)
    {
        var greys = new byte[pixels.Length];
        if (fixedSkin is null || fixedSkin.Length == 0) return greys;
        var light = new float[fixedSkin.Length];
        for (int i = 0; i < light.Length; i++) light[i] = RigComposer.Luma(fixedSkin[i].ToVector3());
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (skinAt[p] == 0 || c.A == 0) continue;
            // Pixels are premultiplied, so a soft one is lightened back by its alpha.
            float l = RigComposer.Luma(c.ToVector3());
            if (c.A < 255) l *= 255f / c.A;
            float grey = CrownGreys[Math.Min(light.Length, CrownGreys.Length) - 1];
            for (int i = 0; i < light.Length; i++)
            {
                byte own = CrownGreys[Math.Min(i, CrownGreys.Length - 1)];
                if (l >= light[i])
                {
                    grey = i == 0 ? own : MathHelper.Lerp(own, CrownGreys[Math.Min(i - 1, CrownGreys.Length - 1)], (l - light[i]) / MathF.Max(light[i - 1] - light[i], 1e-4f));
                    break;
                }
            }
            greys[p] = (byte)MathF.Round(grey);
        }
        return greys;
    }

    /// <summary>
    /// Lays a head layer (hair, tinted, or a helmet as painted) on each frame, lined up with the frame's head by
    /// the top middle. Given the face, hair is left off it: the skin and eyes in the front part of the head
    /// from the brow down, so a long hairstyle never covers the face. The fringe and the hair at the back stay.
    /// The hair was cut on one hero's head, so on a bigger head it can leave bare skin on top: given the
    /// crown's greys, that skin takes the hair colour first, shade for shade, and the hair goes over it.
    /// </summary>
    private static void LayHead(Color[] pixels, int width, int frames, Rectangle[] heads, Color[] layer, SheetInfo layerInfo, Color? tint,
        bool[] face = null, bool[] eyes = null, byte[] crown = null, byte[] skinAt = null)
    {
        for (int f = 0; f < frames && f < layerInfo.Frames; f++)
        {
            Point by = Point.Zero;
            Rectangle clear = Rectangle.Empty;
            if (heads is not null && layerInfo.Heads is not null && f < heads.Length && f < layerInfo.Heads.Length)
            {
                Rectangle to = heads[f], from = layerInfo.Heads[f];
                by = new Point(to.Center.X - from.Center.X, to.Top - from.Top);
                if (face is not null && to.Width > 0)
                {
                    int left = to.X + (int)MathF.Ceiling(to.Width * FaceFront);
                    int brow = Brow(eyes, width, f, to) ?? to.Y + (int)MathF.Ceiling(to.Height * BrowDepth);
                    clear = new Rectangle(left, brow, Math.Max(0, to.Right - left), Math.Max(0, to.Bottom - brow));
                    // A lying head's box is wider than tall and has no top to speak of, so it's left alone.
                    if (crown is not null && skinAt is not null && tint is Color hair && to.Width * 4 <= to.Height * 5)
                        Crown(pixels, crown, skinAt, width, f, to, left, brow, hair);
                }
            }
            Lay(pixels, layer, width, _frame, f, by, tint, face, clear);
        }
    }

    /// <summary>
    /// Gives the skin on top of a frame's head the hair colour: in each column of the head box, from the first
    /// painted pixel down to the brow at the back of the head, or only to the hairline at the front. A pixel
    /// that's part skin takes that much of it.
    /// </summary>
    private static void Crown(Color[] pixels, byte[] crown, byte[] skinAt, int width, int f, Rectangle head, int front, int brow, Color hair)
    {
        int x0 = f * _frame.X, hairline = (int)MathF.Ceiling(head.Width * CrownFront);
        for (int x = Math.Max(0, head.X); x < Math.Min(_frame.X, head.Right); x++)
        {
            int top = -1;
            for (int y = Math.Max(0, head.Y - 3 * _density); y < Math.Min(_frame.Y, brow) && top < 0; y++)
                if (pixels[y * width + x0 + x].A >= Marked) top = y;
            if (top < 0) continue;
            int end = Math.Min(brow, x >= front ? top + hairline : brow);
            for (int y = top; y < end; y++)
            {
                int at = y * width + x0 + x;
                if (crown[at] == 0) continue;
                Color was = pixels[at];
                Color dyed = Tint(new Color(crown[at], crown[at], crown[at]), hair);
                pixels[at] = was.A == 255 && skinAt[at] == 255 ? dyed : Mix(was, dyed.ToVector3() * (was.A / 255f), skinAt[at]);
            }
        }
    }

    /// <summary>The row above a frame's highest eye pixel inside its head box, or null if it shows no eyes.</summary>
    private static int? Brow(bool[] eyes, int width, int f, Rectangle head)
    {
        if (eyes is null) return null;
        for (int y = Math.Max(0, head.Y); y < Math.Min(_frame.Y, head.Bottom); y++)
            for (int x = Math.Max(0, head.X); x < Math.Min(_frame.X, head.Right); x++)
                if (eyes[y * width + f * _frame.X + x]) return y - 1;
        return null;
    }

    /// <summary>
    /// Recolours a hero sheet by its marks. Skin is scaled, per channel, by the picked skin over the fixed
    /// lightest tone, so a pixel painted at that tone becomes the picked skin and the painted shading and blush
    /// stay as they were against it. Iris becomes the picked eye colour, as light as the pixel was against
    /// the fixed iris, so its dark rim and lighter parts stay. A pixel marked part skin or part iris changes
    /// by that much. Pixels are premultiplied, and a soft pixel keeps its alpha.
    /// </summary>
    /// <param name="pixels">The sheet.</param>
    /// <param name="skinAt">How much of each pixel is skin, 0 to 255.</param>
    /// <param name="irisAt">How much of each pixel is iris, 0 to 255.</param>
    /// <param name="fixedLight">The lightest fixed skin tone the sheet is painted in.</param>
    /// <param name="skin">The picked skin, or null to leave it as painted.</param>
    /// <param name="fixedIris">The iris colour the sheet is painted in.</param>
    /// <param name="eyes">The picked eye colour, or null to leave it as painted.</param>
    internal static void Recolour(Color[] pixels, byte[] skinAt, byte[] irisAt, Color fixedLight, Color? skin, Color fixedIris, Color? eyes)
    {
        if (skin is null && eyes is null) return;
        Vector3 light = Vector3.Max(fixedLight.ToVector3(), new Vector3(1e-3f));
        float irisLight = MathF.Max(RigComposer.Luma(fixedIris.ToVector3()), 1e-3f);
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (c.A == 0) continue;
            if (skin is Color s && skinAt[p] > 0)
                c = Mix(c, s.ToVector3() * (c.ToVector3() / light), skinAt[p]);
            if (eyes is Color e && irisAt[p] > 0)
                c = Mix(c, e.ToVector3() * (RigComposer.Luma(c.ToVector3()) / irisLight), irisAt[p]);
            pixels[p] = c;
        }
    }

    /// <summary>A premultiplied pixel moved toward a colour by a mark (255 is all the way). Its alpha stays, and no channel goes over it.</summary>
    private static Color Mix(Color from, Vector3 to, byte by)
    {
        Vector3 limit = new(from.A / 255f);
        to = Vector3.Clamp(to, Vector3.Zero, limit);
        if (by < 255) to = Vector3.Lerp(from.ToVector3(), to, by / 255f);
        return new Color(to) { A = from.A };
    }

    /// <summary>One premultiplied pixel over another.</summary>
    internal static Color Over(Color top, Color under)
    {
        int clear = 255 - top.A;
        return new Color((byte)(top.R + (under.R * clear + 127) / 255), (byte)(top.G + (under.G * clear + 127) / 255),
            (byte)(top.B + (under.B * clear + 127) / 255), (byte)(top.A + (under.A * clear + 127) / 255));
    }

    /// <summary>
    /// Swaps the portrait parts' fixed skin tones for a skin (keeping each shade's ratio to the lightest, per
    /// channel) and their iris for the eyes. The portrait parts are cut in exact colours with hard alpha.
    /// </summary>
    internal static void RecolourExact(Color[] pixels, Color[] fixedSkin, Color? skin, Color[] fixedEyes, Color? eyes)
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

    /// <summary>Tints a pixel of a grey layer: its lightness relative to HairMid times the color. The grey is premultiplied, and the tinted pixel keeps its alpha.</summary>
    internal static Color Tint(Color grey, Color colour)
    {
        float k = grey.R / HairMid;
        return new Color(Vector3.Clamp(colour.ToVector3() * k, Vector3.Zero, new Vector3(grey.A / 255f))) { A = grey.A };
    }

    /// <summary>Draws one frame of a layer, offset, over a sheet frame. A grey layer is tinted with the colour; without one it's laid as painted. A soft edge blends.</summary>
    private static void Lay(Color[] into, Color[] layer, int width, Point frame, int f, Point by, Color? colour,
        bool[] keep = null, Rectangle keepIn = default)
    {
        int x0 = f * frame.X;
        for (int y = 0; y < frame.Y; y++)
            for (int x = 0; x < frame.X; x++)
            {
                Color g = layer[y * width + x0 + x];
                if (g.A == 0) continue;
                int tx = x + by.X, ty = y + by.Y;
                if (tx < 0 || ty < 0 || tx >= frame.X || ty >= frame.Y) continue;
                if (keep is not null && keep[ty * width + x0 + tx] && keepIn.Contains(tx, ty)) continue;
                if (colour is Color c) g = Tint(g, c);
                int at = ty * width + x0 + tx;
                into[at] = g.A == 255 ? g : Over(g, into[at]);
            }
    }

    /// <summary>
    /// Makes a frame shorter by removing evenly spaced rows between the bottom of the head and the
    /// feet, so the head keeps its size and the feet stay on their line (like a pixel artist would, and
    /// like the SEAMS in tools/pixel/kit/head.py). A lying-down figure loses columns along its length
    /// instead, away from the head. Returns what it took out, so points in the frame can move with it.
    /// </summary>
    internal static Dropped Shorten(Color[] pixels, int width, Point frame, int f, int count, Rectangle head, int feet)
    {
        int x0 = f * frame.X;
        // The figure's box, by its solid pixels: a soft edge under half doesn't stretch it.
        int top = frame.Y, bottom = -1, left = frame.X, right = -1;
        for (int y = 0; y < frame.Y; y++)
            for (int x = 0; x < frame.X; x++)
                if (pixels[y * width + x0 + x].A >= Marked)
                {
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                }
        if (bottom < 0) return default;
        var cut = new Color[frame.X * frame.Y];
        Dropped dropped;
        bool lying = bottom - top < frame.Y / 3 && right - left > bottom - top;
        if (!lying)
        {
            int from = head.IsEmpty ? top + (bottom - top) / 5 : head.Bottom + 1, to = Math.Min(feet, bottom) - 2;
            count = Math.Min(count, Math.Max(0, (to - from) / 2));
            var drop = new HashSet<int>();
            for (int k = 0; k < count; k++) drop.Add(from + (int)((k + 0.5f) * (to - from) / count));
            dropped = new Dropped(drop, null, false);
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
            // The head is at one end. Columns come out of the rest, which closes up toward the head.
            bool headLeft = head.IsEmpty || head.Center.X < (left + right) / 2;
            int from = headLeft ? (head.IsEmpty ? left : head.Right) + 1 : left + 1, to = headLeft ? right - 1 : (head.IsEmpty ? right : head.Left) - 1;
            count = Math.Min(count / 2, Math.Max(0, (to - from) / 2));
            var drop = new HashSet<int>();
            for (int k = 0; k < count; k++) drop.Add(from + (int)((k + 0.5f) * (to - from) / Math.Max(1, count)));
            dropped = new Dropped(null, drop, headLeft);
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
        return dropped;
    }

    /// <summary>The rows (or, lying down, columns) Shorten took out of a frame.</summary>
    internal readonly record struct Dropped(HashSet<int> Rows, HashSet<int> Columns, bool TowardLeft)
    {
        /// <summary>Where a point in the frame ends up. Rows close up toward the feet, columns toward the head.</summary>
        public Point Move(Point p)
        {
            int by = 0;
            if (Rows is not null)
            {
                foreach (int row in Rows) if (row > p.Y) by++;
                return new Point(p.X, p.Y + by);
            }
            if (Columns is not null)
            {
                foreach (int column in Columns) if (TowardLeft ? column < p.X : column > p.X) by++;
                return new Point(TowardLeft ? p.X - by : p.X + by, p.Y);
            }
            return p;
        }
    }

    /// <summary>Loads a sheet texture through the sheets' content manager, or null if it's missing.</summary>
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

    /// <summary>Loads a dialogue portrait sheet from Content/Portraits, or null if it's missing.</summary>
    internal static Texture2D LoadPortrait(string id)
    {
        try
        {
            return _content?.Load<Texture2D>("Portraits/" + id);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>Graphics device for the sheets.</summary>
    internal static GraphicsDevice Device => _device;

    /// <summary>The content manager the sheets load with. Null before LoadContent.</summary>
    internal static ContentManager Content => _content;
}
