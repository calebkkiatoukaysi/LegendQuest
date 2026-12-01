using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Combat;

/// <summary>
/// Source rectangles for all combat art: ability icons, condition icons, and the HUD pieces
/// (hotbar slots, portraits, pips, bars, rings, projectiles). Sheets are under Content/Combat/.
/// </summary>
/// <remarks>
/// <para>
/// tools/generate_combat_art.py draws the sheets. It reads this file and the AbilityId and
/// ConditionId enums first, and stops if the names, positions or sizes don't match its own.
/// </para>
/// <para>
/// Names are the script's ("fire-bolt"). Lookups ignore hyphens and case, so "FireBolt" finds the
/// same icon. The static constructor checks every AbilityId and ConditionId has an icon in enum
/// order and throws if not, so a missing icon shows up the first time a fight draws.
/// </para>
/// </remarks>
public static class CombatIcons
{
    /// <summary>Content name of the ability icon sheet.</summary>
    public const string AbilitySheet = "Combat/abilities";

    /// <summary>Content name of the condition icon sheet.</summary>
    public const string ConditionSheet = "Combat/conditions";

    /// <summary>Content name of the sheet with all the other HUD pieces.</summary>
    public const string HudSheet = "Combat/hud";

    /// <summary>Ability icon size in art pixels. ICON in the script.</summary>
    public const int AbilitySize = 24;

    /// <summary>Ability icons per row. COLUMNS in the script.</summary>
    public const int AbilityColumns = 16;

    /// <summary>Condition icon size in art pixels. CONDITION in the script.</summary>
    public const int ConditionSize = 12;

    /// <summary>
    /// Inset in art pixels from a slot or portrait frame's edge to the well where the icon (24x24)
    /// or face (24x26) goes. FRAME_INSET in the script.
    /// </summary>
    public const int FrameInset = 3;

    /// <summary>
    /// First cell for the non-ability icons (start of the fourth row), leaving room for more
    /// abilities. EXTRAS_FROM in the script.
    /// </summary>
    private const int ExtrasFrom = 48;

    /// <summary>Width of hud.png in pixels. HUD_WIDTH in the script.</summary>
    private const int HudWidth = 256;

    /// <summary>Height of hud.png in pixels. HUD_HEIGHT in the script.</summary>
    private const int HudHeight = 132;

    /// <summary>
    /// Ability icons in AbilityId order. The cell number is (int)id. ABILITIES in the script.
    /// </summary>
    private static readonly string[] Abilities =
    {
        "attack", "off-hand-attack", "dash", "disengage", "dodge", "help", "drink-potion",
        "throw-alchemists-fire", "soul-link-strike", "second-wind", "defence", "sneak-attack",
        "cunning-dash", "cunning-disengage", "sacred-flame", "healing-word", "cure-wounds", "fire-bolt",
        "ray-of-frost", "magic-missile", "lay-on-hands", "protection", "produce-flame", "entangle",
        "eldritch-blast", "hex", "vicious-mockery", "bardic-inspiration", "multiattack", "pack-tactics",
        "trip", "smoke-bomb", "blasting-charge", "thorn-burst", "drink-elixir", "backstab",
    };

    /// <summary>
    /// Non-ability icons on the ability sheet, from ExtrasFrom: End Turn, and the ranged Attack
    /// for bows and crossbows. EXTRAS in the script.
    /// </summary>
    private static readonly string[] Extras = { "end-turn", "ranged-attack" };

    /// <summary>Condition icons in ConditionId order. CONDITIONS in the script.</summary>
    private static readonly string[] Conditions =
    {
        "downed", "prone", "slowed", "disengaged", "dodging", "restrained", "hexed", "inspired", "stable",
        "helped", "mocked", "marked", "taunted", "burning", "bleeding", "frozen", "poisoned", "stunned", "blinded",
        "frightened", "charmed",
    };

    /// <summary>
    /// Every piece of hud.png: name, first frame, and frame count (frames go left to right). HUD in the script.
    /// </summary>
    /// <remarks>
    /// Frames have a well FrameInset in: draw the frame, then the icon or face. Disabled slots draw
    /// the icon greyed too. Pips come full, spent and preview. Focus pieces are three-sliced (3 px
    /// caps, middle stretched): track, then fill, then preview or over, with a tick every ten.
    /// Death saves are 10x10. The Soul-Link sigil has five states: gold, violet flicker, violet,
    /// broken grey, and grey with gold coming back. Target rings spin over four frames. The slot
    /// plate's frames are plain, reachable foe, reachable ally, taken, and Shift target. The support
    /// banner is three-sliced (4, stretched, 4), and progress ring frame k is k eighths full.
    /// Projectiles point right, centered in the frame, so they can be rotated.
    /// </remarks>
    private static readonly (string Name, Rectangle Source, int Frames)[] Pieces =
    {
        ("hotbar-normal", new Rectangle(0, 0, 30, 30), 1),
        ("hotbar-hover", new Rectangle(30, 0, 30, 30), 1),
        ("hotbar-disabled", new Rectangle(60, 0, 30, 30), 1),
        ("hotbar-selected", new Rectangle(90, 0, 30, 30), 1),
        ("portrait-party", new Rectangle(120, 0, 30, 32), 1),
        ("portrait-foe", new Rectangle(150, 0, 30, 32), 1),
        ("portrait-current", new Rectangle(180, 0, 30, 32), 1),
        ("death-save-empty", new Rectangle(210, 0, 10, 10), 1),
        ("death-save-success", new Rectangle(220, 0, 10, 10), 1),
        ("death-save-failure", new Rectangle(230, 0, 10, 10), 1),
        ("soul-link-gold", new Rectangle(0, 32, 24, 24), 1),
        ("soul-link-flicker", new Rectangle(24, 32, 24, 24), 1),
        ("soul-link-violet", new Rectangle(48, 32, 24, 24), 1),
        ("soul-link-broken", new Rectangle(72, 32, 24, 24), 1),
        ("soul-link-pulse", new Rectangle(96, 32, 24, 24), 1),
        ("target-foe", new Rectangle(120, 32, 24, 12), 4),
        ("target-ally", new Rectangle(120, 44, 24, 12), 4),
        ("arrow", new Rectangle(0, 56, 16, 16), 1),
        ("fire-bolt", new Rectangle(16, 56, 16, 16), 4),
        ("frost-ray", new Rectangle(80, 56, 16, 16), 4),
        ("radiant-mote", new Rectangle(144, 56, 16, 16), 4),
        ("eldritch-blast", new Rectangle(0, 72, 16, 16), 4),
        ("magic-missile", new Rectangle(64, 72, 16, 16), 4),
        ("flask", new Rectangle(128, 72, 16, 16), 4),
        ("action", new Rectangle(0, 88, 12, 12), 1),
        ("action-spent", new Rectangle(12, 88, 12, 12), 1),
        ("action-preview", new Rectangle(24, 88, 12, 12), 1),
        ("bonus", new Rectangle(36, 88, 12, 12), 1),
        ("bonus-spent", new Rectangle(48, 88, 12, 12), 1),
        ("bonus-preview", new Rectangle(60, 88, 12, 12), 1),
        ("reaction", new Rectangle(72, 88, 12, 12), 1),
        ("reaction-spent", new Rectangle(84, 88, 12, 12), 1),
        ("reaction-preview", new Rectangle(96, 88, 12, 12), 1),
        ("focus-track", new Rectangle(108, 88, 8, 8), 1),
        ("focus-fill", new Rectangle(116, 88, 8, 8), 1),
        ("focus-preview", new Rectangle(124, 88, 8, 8), 1),
        ("focus-over", new Rectangle(132, 88, 8, 8), 1),
        ("focus-tick", new Rectangle(140, 88, 2, 8), 1),
        ("shift", new Rectangle(142, 88, 12, 12), 1),
        ("shift-spent", new Rectangle(154, 88, 12, 12), 1),
        ("shift-preview", new Rectangle(166, 88, 12, 12), 1),
        ("shift-chevron", new Rectangle(178, 88, 10, 8), 2),
        ("slot-plate", new Rectangle(0, 100, 28, 10), 5),
        ("support-banner", new Rectangle(140, 100, 12, 16), 1),
        ("progress-ring", new Rectangle(0, 116, 16, 16), 9),
    };

    /// <summary>Ability sheet cells (extras included), keyed by name without hyphens.</summary>
    private static readonly Dictionary<string, int> AbilityCells = new();

    /// <summary>Condition sheet cells, keyed by name without hyphens.</summary>
    private static readonly Dictionary<string, int> ConditionCells = new();

    /// <summary>Each piece's first frame and frame count, keyed by name without hyphens.</summary>
    private static readonly Dictionary<string, (Rectangle Source, int Frames)> PieceSources = new();

    /// <summary>Builds the lookups and checks them against the enums and each other.</summary>
    /// <remarks>Throws on purpose, so a missing icon or overlapping pieces show up the first time a fight draws.</remarks>
    static CombatIcons()
    {
        CheckOrder(Enum.GetNames<AbilityId>(), Abilities, nameof(AbilityId));
        CheckOrder(Enum.GetNames<ConditionId>(), Conditions, nameof(ConditionId));

        if (Abilities.Length > ExtrasFrom)
            throw new InvalidOperationException($"There are {Abilities.Length} ability icons, which runs into the extras at cell {ExtrasFrom}. Move EXTRAS_FROM in tools/generate_combat_art.py and ExtrasFrom here down a row.");

        for (int i = 0; i < Abilities.Length; i++) Add(AbilityCells, Abilities[i], i, "ability icon");
        for (int i = 0; i < Extras.Length; i++) Add(AbilityCells, Extras[i], ExtrasFrom + i, "ability icon");
        for (int i = 0; i < Conditions.Length; i++) Add(ConditionCells, Conditions[i], i, "condition icon");

        var hud = new Rectangle(0, 0, HudWidth, HudHeight);
        for (int i = 0; i < Pieces.Length; i++)
        {
            (string name, Rectangle source, int frames) = Pieces[i];
            if (frames < 1)
                throw new InvalidOperationException($"The hud piece {name} has {frames} frames.");
            Rectangle strip = Strip(source, frames);
            if (!hud.Contains(strip))
                throw new InvalidOperationException($"The hud piece {name} ({strip}) runs off hud.png, which is {HudWidth}x{HudHeight}.");
            for (int j = 0; j < i; j++)
            {
                if (strip.Intersects(Strip(Pieces[j].Source, Pieces[j].Frames)))
                    throw new InvalidOperationException($"The hud pieces {Pieces[j].Name} and {name} overlap.");
            }
            if (!PieceSources.TryAdd(Key(name), (source, frames)))
                throw new InvalidOperationException($"Two hud pieces are called {name}.");
        }
    }

    /// <summary>An ability's icon.</summary>
    public static Rectangle Ability(AbilityId id) => AbilityCell((int)id);

    /// <summary>An ability sheet icon by name: an ability, or an extra ("end-turn", "ranged-attack").</summary>
    /// <remarks>Throws if there's no such icon. TryAbility doesn't.</remarks>
    public static Rectangle Ability(string name) =>
        TryAbility(name, out Rectangle source) ? source : throw new KeyNotFoundException($"There's no ability icon called {name}.");

    /// <summary>An ability sheet icon by name, if there is one.</summary>
    /// <param name="name">The name, hyphenated or as the enum spells it.</param>
    /// <param name="source">Its rectangle on the sheet, or empty if none.</param>
    public static bool TryAbility(string name, out Rectangle source)
    {
        bool found = AbilityCells.TryGetValue(Key(name), out int cell);
        source = found ? AbilityCell(cell) : Rectangle.Empty;
        return found;
    }

    /// <summary>A condition's icon.</summary>
    public static Rectangle Condition(ConditionId id) => ConditionCell((int)id);

    /// <summary>A condition's icon by name.</summary>
    /// <remarks>Throws if there's no such icon.</remarks>
    public static Rectangle Condition(string name) =>
        ConditionCells.TryGetValue(Key(name), out int cell) ? ConditionCell(cell) : throw new KeyNotFoundException($"There's no condition icon called {name}.");

    /// <summary>One frame of a hud.png piece.</summary>
    /// <remarks>Throws if there's no such piece.</remarks>
    /// <param name="name">The piece name ("hotbar-hover", "target-foe").</param>
    /// <param name="frame">Frame index from 0. It wraps, so a running count animates it.</param>
    public static Rectangle Piece(string name, int frame = 0)
    {
        if (!PieceSources.TryGetValue(Key(name), out (Rectangle Source, int Frames) piece))
            throw new KeyNotFoundException($"There's no hud piece called {name}.");
        int wrapped = ((frame % piece.Frames) + piece.Frames) % piece.Frames;
        return new Rectangle(piece.Source.X + wrapped * piece.Source.Width, piece.Source.Y, piece.Source.Width, piece.Source.Height);
    }

    /// <summary>How many frames a hud.png piece has.</summary>
    /// <remarks>Throws if there's no such piece.</remarks>
    public static int Frames(string name) =>
        PieceSources.TryGetValue(Key(name), out (Rectangle Source, int Frames) piece) ? piece.Frames : throw new KeyNotFoundException($"There's no hud piece called {name}.");

    /// <summary>Checks a loaded sheet is the size these tables expect.</summary>
    /// <remarks>Throws if not. That means the sheet came from a different version of the script, and it's better to fail on load than draw the wrong icons.</remarks>
    /// <param name="asset">AbilitySheet, ConditionSheet or HudSheet.</param>
    /// <param name="sheet">The loaded sheet.</param>
    public static void CheckSheet(string asset, Texture2D sheet)
    {
        int abilityRows = (ExtrasFrom + Extras.Length + AbilityColumns - 1) / AbilityColumns;
        Point expected = asset switch
        {
            AbilitySheet => new Point(AbilityColumns * AbilitySize, abilityRows * AbilitySize),
            ConditionSheet => new Point(Conditions.Length * ConditionSize, ConditionSize),
            HudSheet => new Point(HudWidth, HudHeight),
            _ => throw new ArgumentException($"{asset} isn't one of the combat sheets.", nameof(asset)),
        };
        if (sheet.Width != expected.X || sheet.Height != expected.Y)
            throw new InvalidOperationException($"{asset}.png is {sheet.Width}x{sheet.Height}; CombatIcons expects {expected.X}x{expected.Y}. Run tools/generate_combat_art.py.");
    }

    /// <summary>Checks a name table matches an enum's order one for one.</summary>
    private static void CheckOrder(string[] enumNames, string[] names, string enumName)
    {
        for (int i = 0; i < Math.Max(enumNames.Length, names.Length); i++)
        {
            string wanted = i < enumNames.Length ? enumNames[i] : null;
            string have = i < names.Length ? names[i] : null;
            if (wanted == null)
                throw new InvalidOperationException($"CombatIcons has an icon called {have} at {i}, past the end of {enumName}.");
            if (have == null || Key(wanted) != Key(have))
                throw new InvalidOperationException($"{enumName}.{wanted} is number {i}, but CombatIcons has {have ?? "nothing"} there. Draw its icon in tools/generate_combat_art.py and put its name here in the same place.");
        }
    }

    /// <summary>Adds one name to a lookup. Throws if it's already there.</summary>
    private static void Add(Dictionary<string, int> cells, string name, int cell, string what)
    {
        if (!cells.TryAdd(Key(name), cell)) throw new InvalidOperationException($"Two {what}s are called {name}.");
    }

    /// <summary>The lookup key for a name: no hyphens, lower case.</summary>
    private static string Key(string name) => (name ?? string.Empty).Replace("-", string.Empty).ToLowerInvariant();

    /// <summary>A cell on the ability sheet.</summary>
    private static Rectangle AbilityCell(int cell) =>
        new(cell % AbilityColumns * AbilitySize, cell / AbilityColumns * AbilitySize, AbilitySize, AbilitySize);

    /// <summary>A cell on the condition sheet.</summary>
    private static Rectangle ConditionCell(int cell) => new(cell * ConditionSize, 0, ConditionSize, ConditionSize);

    /// <summary>The full strip of a piece's frames, for the fit and overlap checks.</summary>
    private static Rectangle Strip(Rectangle first, int frames) => new(first.X, first.Y, first.Width * frames, first.Height);
}
