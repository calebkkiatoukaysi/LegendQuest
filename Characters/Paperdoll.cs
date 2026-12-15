using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Items;

namespace LegendQuest.Characters;

/// <summary>
/// Bakes a look and worn gear into one sheet: every needed layer drawn over the body in
/// PaperdollOrder, then recolored to the look's presets.
/// </summary>
/// <remarks>
/// <para>
/// Baked once per change, not per frame, like the palette swap. Whoever bakes a sheet owns it and
/// disposes it. WalkerSprite then animates it like any other sheet. Every layer uses the body's
/// layout (ten frames across: standing, four walk steps, then wind-up, strike, cast, hurt and
/// downed; one row per facing), so pixels line up across layers. There are three bodies: lean (most
/// ancestries), stout (Stoneborn) and small (Hearthling), each with its own folder of layers. Each
/// screen that bakes has its own Paperdoll and content manager.
/// </para>
/// <para>
/// Gear uses ItemDefinition.Layer names (armour-plate, weapon-bow, etc.). Metal and leather are
/// drawn in their own key shades, so a gear layer can take a tint after a colon
/// (weapon-longsword:gold, armour-leather:black), which swaps its keys for that row of
/// gear-palettes.png. That way one sheet makes several items. A helm replaces the look's hat, and
/// a great helm hides the hair and ears like a hood.
/// </para>
/// <para>
/// Every layer is checked to exist for every body when the Paperdoll loads, so a missing sheet
/// fails at startup. Each layer is only read (and size checked) the first time it's baked, since
/// most looks only use a few of the two hundred.
/// </para>
/// </remarks>
public class Paperdoll
{
    /// <summary>Separates a gear layer's name from its tint: weapon-longsword:gold.</summary>
    private const char TintMark = ':';

    /// <summary>The gear layer for a cloak. Not its own sheet but the two cape halves in the look's cloak dye (woad if the look has no cloak).</summary>
    private const string Cloak = "cloak";

    /// <summary>Each body's folder under Content/Paperdoll. The lean body's are at the top level.</summary>
    private static readonly Dictionary<Build, string> Folders = new()
    {
        [Build.Lean] = "Paperdoll/",
        [Build.Stout] = "Paperdoll/Stout/",
        [Build.Small] = "Paperdoll/Small/",
    };

    /// <summary>Sheets every body always has: the body, the two cape halves, and every ancestry's parts.</summary>
    private static readonly string[] Always =
    {
        "body", "cape-back", "cape-front", "ears-pointed", "ears-wolf", "ears-hawk", "ears-bear",
        "horns-curl", "horns-swept", "tail-ember-back", "tail-ember-front", "tail-wolf-back", "tail-wolf-front",
    };

    /// <summary>Every gear layer by ItemDefinition.Layer name, and its slot. All but the cloak are sheets in every body folder.</summary>
    private static readonly Dictionary<string, PaperdollSlot> GearSlots = new()
    {
        ["armour-padded"] = PaperdollSlot.Armour,
        ["armour-leather"] = PaperdollSlot.Armour,
        ["armour-studded"] = PaperdollSlot.Armour,
        ["armour-hide"] = PaperdollSlot.Armour,
        ["armour-chain-shirt"] = PaperdollSlot.Armour,
        ["armour-scale"] = PaperdollSlot.Armour,
        ["armour-chain"] = PaperdollSlot.Armour,
        ["armour-plate"] = PaperdollSlot.Armour,
        ["armour-robe"] = PaperdollSlot.Armour,
        ["helm-cap"] = PaperdollSlot.Hat,
        ["helm-full"] = PaperdollSlot.Hat,
        ["helm-circlet"] = PaperdollSlot.Hat,
        ["gloves"] = PaperdollSlot.Hands,
        ["gauntlets"] = PaperdollSlot.Hands,
        ["boots-leather"] = PaperdollSlot.Boots,
        ["boots-iron"] = PaperdollSlot.Boots,
        [Cloak] = PaperdollSlot.CapeBack,
        ["shield-round"] = PaperdollSlot.Shield,
        ["shield-heater"] = PaperdollSlot.Shield,
        ["weapon-dagger"] = PaperdollSlot.Weapon,
        ["weapon-shortsword"] = PaperdollSlot.Weapon,
        ["weapon-longsword"] = PaperdollSlot.Weapon,
        ["weapon-rapier"] = PaperdollSlot.Weapon,
        ["weapon-scimitar"] = PaperdollSlot.Weapon,
        ["weapon-axe"] = PaperdollSlot.Weapon,
        ["weapon-greatsword"] = PaperdollSlot.Weapon,
        ["weapon-hammer"] = PaperdollSlot.Weapon,
        ["weapon-mace"] = PaperdollSlot.Weapon,
        ["weapon-staff"] = PaperdollSlot.Weapon,
        ["weapon-spear"] = PaperdollSlot.Weapon,
        ["weapon-bow"] = PaperdollSlot.Weapon,
        ["weapon-crossbow"] = PaperdollSlot.Weapon,
    };

    /// <summary>Gear that covers the whole head so the hair and ears aren't drawn: the great helm. It also covers the face, but it's drawn on top so nothing needs hiding.</summary>
    private static readonly HashSet<string> HidesHair = new() { "helm-full" };

    /// <summary>Metal tints, in gear-palettes.png order after the metal keys.</summary>
    private static readonly string[] MetalTints = { "iron", "blackened", "bronze", "gold" };

    /// <summary>Leather tints, in gear-palettes.png order after the leather keys, which come after the metal block.</summary>
    private static readonly string[] LeatherTints = { "dark", "black", "tan", "red" };

    /// <summary>Facing directions, which are the sheet's rows from top to bottom.</summary>
    private static readonly Direction[] Directions = Enum.GetValues<Direction>();

    private readonly CharacterPalettes _palettes = new();
    private readonly Dictionary<string, Color[]> _layers = new();
    private readonly Dictionary<string, Dictionary<Color, Color>> _tints = new();
    private ContentManager _content;
    private int _width;
    private int _height;

    /// <summary>Body types.</summary>
    private enum Build { Lean, Stout, Small }

    /// <summary>Checks the gear tables against each other and against every item that draws something.</summary>
    /// <remarks>Throws on purpose so an item naming a missing layer shows up at startup.</remarks>
    static Paperdoll()
    {
        foreach (string helm in HidesHair)
        {
            if (!GearSlots.TryGetValue(helm, out PaperdollSlot slot) || slot != PaperdollSlot.Hat)
                throw new InvalidOperationException($"{helm} hides the hair, but it isn't a gear layer that goes in the Hat slot.");
        }
        if (MetalTints.Concat(LeatherTints).Distinct().Count() != MetalTints.Length + LeatherTints.Length)
            throw new InvalidOperationException("Two of the paperdoll's tints have the same name.");
        foreach (ItemDefinition item in ItemCatalog.All)
        {
            if (item.Layer is not null && !GearSlots.ContainsKey(NameOf(item.Layer)))
                throw new InvalidOperationException($"Item {item.Id} draws {item.Layer}, which isn't one of the paperdoll's gear layers.");
        }
    }

    /// <summary>Loads the palettes, gear tints and the lean body (which sets the layer size), and the first time, checks every layer exists for every body.</summary>
    /// <remarks>Throws if a layer is missing, which means tools/generate_paperdoll.py hasn't been run since it was added.</remarks>
    /// <param name="content">Content manager. Layers are loaded through it later when needed.</param>
    public void LoadContent(ContentManager content)
    {
        _content = content;
        _palettes.LoadContent(content);
        LoadTints(content);

        Texture2D body = content.Load<Texture2D>(Folders[Build.Lean] + "body");
        _width = body.Width;
        _height = body.Height;

        if (_layersChecked) return;
        foreach (string folder in Folders.Values)
        {
            foreach (string name in Always) Check(folder + name);
            foreach (IReadOnlyList<LookOptions.Option> list in new[] { LookOptions.Faces, LookOptions.Hair, LookOptions.Beards, LookOptions.Legs, LookOptions.Hats })
                foreach (LookOptions.Option option in list)
                    if (option.Sheet is not null) Check(folder + option.Sheet);
            foreach (string name in GearSlots.Keys)
                if (name != Cloak) Check(folder + name);
        }
        _layersChecked = true;
    }

    /// <summary>Whether every layer has been checked this run. The files don't change while the game runs, and opening them all again slowed every screen that loads a paperdoll.</summary>
    private static bool _layersChecked;

    /// <summary>Bakes a look and its gear into a new sheet.</summary>
    /// <param name="device">Graphics device for the texture.</param>
    /// <param name="look">The look.</param>
    /// <param name="gear">Worn gear layers, each with an optional tint after a colon (GearOf builds this from a party member), or null. At most one per slot.</param>
    /// <returns>A new texture. The caller must dispose it.</returns>
    public Texture2D Compose(GraphicsDevice device, CharacterLook look, IReadOnlyList<string> gear = null)
    {
        string folder = Folders[BuildOf(look.Ancestry)];
        Dictionary<PaperdollSlot, string> worn = Wear(gear);
        var pixels = new Color[_width * _height];

        // Each row of frames is one facing, in Directions order.
        int band = _width * (_height / Directions.Length);
        foreach (Direction facing in Directions)
        {
            int start = (int)facing * band;
            foreach (PaperdollSlot slot in PaperdollOrder.Of(facing))
            {
                if (Sheet(slot, look, worn) is not string layer) continue;

                Color[] source = Pixels(folder + NameOf(layer));
                Dictionary<Color, Color> tint = TintOf(layer) is string name ? _tints[name] : null;
                for (int i = start; i < start + band; i++)
                {
                    Color colour = source[i];
                    if (colour.A == 0) continue;
                    pixels[i] = tint is not null && tint.TryGetValue(colour, out Color tinted) ? tinted : colour;
                }
            }
        }

        _palettes.Recolour(pixels, look);

        var sheet = new Texture2D(device, _width, _height);
        sheet.SetData(pixels);
        return sheet;
    }

    /// <summary>Cache key for a baked sheet: the look plus the gear in a fixed order. Same key means the sheet can be shared.</summary>
    /// <param name="look">The look.</param>
    /// <param name="gear">Worn gear layers, or null.</param>
    public static string Key(CharacterLook look, IReadOnlyList<string> gear) =>
        gear is null || gear.Count == 0
            ? look.Key
            : look.Key + "|" + string.Join(",", gear.OrderBy(layer => layer, StringComparer.Ordinal));

    /// <summary>
    /// A party member's gear layers for Compose: each worn item's Layer, except an off-hand weapon,
    /// since paperdoll weapons are all drawn in the weapon hand.
    /// </summary>
    public static IReadOnlyList<string> GearOf(PartyMember member)
    {
        var gear = new List<string>();
        foreach ((EquipmentSlot slot, string id) in member.Equipment)
        {
            ItemDefinition item = ItemCatalog.Get(id);
            if (item.Layer is null || slot == EquipmentSlot.OffHand && item.Kind == ItemKind.Weapon) continue;
            gear.Add(item.Layer);
        }
        return gear;
    }

    /// <summary>Which body an ancestry uses.</summary>
    private static Build BuildOf(Ancestry ancestry) => ancestry switch
    {
        Ancestry.Stoneborn => Build.Stout,
        Ancestry.Hearthling => Build.Small,
        _ => Build.Lean,
    };

    /// <summary>The layer for a slot given the look and worn gear (with tint if any), or null if nothing goes there.</summary>
    private static string Sheet(PaperdollSlot slot, CharacterLook look, IReadOnlyDictionary<PaperdollSlot, string> worn) => slot switch
    {
        PaperdollSlot.Body => "body",
        PaperdollSlot.CapeBack => Cloaked(look, worn) ? "cape-back" : null,
        PaperdollSlot.CapeFront => Cloaked(look, worn) ? "cape-front" : null,
        PaperdollSlot.Legs => Pick(LookOptions.Legs, look.Legs),
        PaperdollSlot.Face => Pick(LookOptions.Faces, look.Face),
        PaperdollSlot.Beard => Pick(LookOptions.Beards, look.Beard),
        PaperdollSlot.Hair => HairHidden(look, worn) ? null : Pick(LookOptions.Hair, look.Hair),
        PaperdollSlot.Hat => worn.GetValueOrDefault(PaperdollSlot.Hat) ?? Pick(LookOptions.Hats, look.Hat),
        PaperdollSlot.Ears => HairHidden(look, worn) ? null : Ears(look),
        PaperdollSlot.Horns => look.Ancestry == Ancestry.Emberkin ? Line(look) == 0 ? "horns-curl" : "horns-swept" : null,
        PaperdollSlot.TailBack => Tail(look) is string tail ? tail + "-back" : null,
        PaperdollSlot.TailFront => Tail(look) is string tail ? tail + "-front" : null,
        // The rest are gear only: boots, armor, gloves, shield and weapon.
        _ => worn.GetValueOrDefault(slot),
    };

    /// <summary>Whether they have a cape: from their look or a worn cloak.</summary>
    private static bool Cloaked(CharacterLook look, IReadOnlyDictionary<PaperdollSlot, string> worn) =>
        look.Cloak > 0 || worn.ContainsKey(PaperdollSlot.CapeBack);

    /// <summary>Whether the hair and ears are covered: by a worn helm that hides them, or by the look's hood when there's no helm.</summary>
    private static bool HairHidden(CharacterLook look, IReadOnlyDictionary<PaperdollSlot, string> worn) =>
        worn.TryGetValue(PaperdollSlot.Hat, out string helm)
            ? HidesHair.Contains(NameOf(helm))
            : LookOptions.Hats[LookOptions.Wrap(look.Hat, LookOptions.Hats.Count)].HidesHair;

    /// <summary>Ancestry ears: pointed for Sylvan, beast ears for Wildkin.</summary>
    private static string Ears(CharacterLook look) => look.Ancestry switch
    {
        Ancestry.Sylvan => "ears-pointed",
        Ancestry.Wildkin => Line(look) switch { 0 => "ears-wolf", 1 => "ears-hawk", _ => "ears-bear" },
        _ => null,
    };

    /// <summary>Ancestry tail, if any: Emberkin, and the Wildkin wolf line.</summary>
    private static string Tail(CharacterLook look) => look.Ancestry switch
    {
        Ancestry.Emberkin => "tail-ember",
        Ancestry.Wildkin when Line(look) == 0 => "tail-wolf",
        _ => null,
    };

    /// <summary>Their lineage index, wrapped.</summary>
    private static int Line(CharacterLook look) => LookOptions.Wrap(look.Lineage, LookOptions.Lineages(look.Ancestry).Count);

    /// <summary>The sheet for an index into a list, wrapped.</summary>
    private static string Pick(IReadOnlyList<LookOptions.Option> options, int index) =>
        options[LookOptions.Wrap(index, options.Count)].Sheet;

    /// <summary>A gear layer's name without its tint.</summary>
    private static string NameOf(string layer) => layer.Split(TintMark)[0];

    /// <summary>A gear layer's tint after the colon, or null if none.</summary>
    private static string TintOf(string layer)
    {
        int mark = layer.IndexOf(TintMark);
        return mark < 0 ? null : layer[(mark + 1)..];
    }

    /// <summary>Maps a list of gear layers to slots, with checks.</summary>
    /// <remarks>Throws if a layer or tint doesn't exist, if the cloak has a tint (it uses the look's dye), or if two layers want the same slot. Any of those is a bug in the caller.</remarks>
    private Dictionary<PaperdollSlot, string> Wear(IReadOnlyList<string> gear)
    {
        var worn = new Dictionary<PaperdollSlot, string>();
        if (gear is null) return worn;

        foreach (string layer in gear)
        {
            string name = NameOf(layer);
            if (!GearSlots.TryGetValue(name, out PaperdollSlot slot))
                throw new ArgumentException($"There's no paperdoll gear layer called {name}.", nameof(gear));
            if (TintOf(layer) is string tint && (name == Cloak || !_tints.ContainsKey(tint)))
                throw new ArgumentException($"{layer} can't be tinted {tint}: the tints are {string.Join(", ", MetalTints.Concat(LeatherTints))}, and a cloak takes the look's dye.", nameof(gear));
            if (!worn.TryAdd(slot, layer))
                throw new ArgumentException($"{worn[slot]} and {layer} both go in the {slot} slot.", nameof(gear));
        }
        return worn;
    }

    /// <summary>Reads gear-palettes.png: metal keys and a row per tint, then the same for leather.</summary>
    /// <remarks>Throws if a tint has no row, which means the script and these names don't match.</remarks>
    private void LoadTints(ContentManager content)
    {
        Texture2D palettes = content.Load<Texture2D>("gear-palettes");
        int rows = 2 + MetalTints.Length + LeatherTints.Length;
        if (palettes.Height != rows)
            throw new InvalidOperationException($"gear-palettes.png has {palettes.Height} rows; Paperdoll needs {rows}. Run tools/generate_paperdoll.py.");

        var pixels = new Color[palettes.Width * palettes.Height];
        palettes.GetData(pixels);

        int row = 0;
        foreach (string[] tints in new[] { MetalTints, LeatherTints })
        {
            int keys = row++;
            foreach (string tint in tints)
            {
                var swap = new Dictionary<Color, Color>();
                for (int x = 0; x < palettes.Width; x++) swap[pixels[keys * palettes.Width + x]] = pixels[row * palettes.Width + x];
                _tints[tint] = swap;
                row++;
            }
        }
    }

    /// <summary>Checks a layer is built by opening and closing its file the way the content manager would, without loading it.</summary>
    /// <remarks>Throws if it's missing.</remarks>
    private void Check(string name)
    {
        try
        {
            TitleContainer.OpenStream(Path.Combine(_content.RootDirectory, name + ".xnb")).Dispose();
        }
        catch (IOException missing)
        {
            throw new InvalidOperationException($"Content/{name}.png isn't there: every paperdoll layer has to be drawn for every body. Run tools/generate_paperdoll.py.", missing);
        }
    }

    /// <summary>A layer's pixels, loaded the first time and cached.</summary>
    /// <remarks>Throws if the layer isn't the body's size, which means it was drawn for a different layout and tools/generate_paperdoll.py needs rerunning.</remarks>
    private Color[] Pixels(string name)
    {
        if (!_layers.TryGetValue(name, out Color[] pixels))
        {
            Texture2D texture = _content.Load<Texture2D>(name);
            if (texture.Width != _width || texture.Height != _height)
                throw new InvalidOperationException($"Content/{name}.png is {texture.Width} by {texture.Height}; every paperdoll layer has to be the body's {_width} by {_height}. Run tools/generate_paperdoll.py.");

            pixels = new Color[_width * _height];
            texture.GetData(pixels);
            _layers[name] = pixels;
        }
        return pixels;
    }
}
