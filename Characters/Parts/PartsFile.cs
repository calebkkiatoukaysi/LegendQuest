using System.Collections.Generic;

namespace LegendQuest.Characters;

/// <summary>
/// Content/Characters/Parts/parts.json as written by tools/import_parts.py: the cut scale, sockets
/// and slots, skeleton, atlas pages, bases, parts and recipes.
/// </summary>
/// <remarks>Read once at startup by PartCatalog.LoadAll, which checks every value.</remarks>
/// <param name="Version">File layout version. PartCatalog reads FileVersion.</param>
/// <param name="Scale">Part size relative to the bases' 1024 by 1536 canvas.</param>
/// <param name="StandardHeight">Standard adult height in part pixels, crown to soles.</param>
/// <param name="Canvas">The base canvas at Scale: width and height.</param>
/// <param name="Sockets">Every socket the importer knows.</param>
/// <param name="SlotSockets">The socket each slot's parts hang from, according to the importer.</param>
/// <param name="Order">Slots back to front, according to the importer.</param>
/// <param name="Bones">Skeleton bones, parents first: name, parent (null for root) and joint (tools/rig/skeleton.py).</param>
/// <param name="Draw">Bone pieces back to front, as drawn at rest.</param>
/// <param name="Pages">Atlas pages by name (Content/Characters/Parts/(name).png) and their sizes.</param>
/// <param name="Bases">Every base by id.</param>
/// <param name="Parts">Every part by id.</param>
/// <param name="Recipes">Every character recipe by id, from Story/13-art-prompts.md §7.</param>
/// <param name="Gear">What each item draws on each base, from §7.1.</param>
/// <param name="Own">Party members' own starting kit pieces by recipe id, from §7.2.</param>
public sealed record PartsFile(
    int Version,
    float Scale,
    float StandardHeight,
    int[] Canvas,
    string[] Sockets,
    Dictionary<string, string> SlotSockets,
    string[] Order,
    string[][] Bones,
    string[] Draw,
    Dictionary<string, int[]> Pages,
    Dictionary<string, PartsFile.BaseEntry> Bases,
    Dictionary<string, PartsFile.PartEntry> Parts,
    Dictionary<string, PartsFile.RecipeEntry> Recipes,
    PartsFile.GearEntry[] Gear,
    Dictionary<string, PartsFile.OwnEntry[]> Own)
{
    /// <summary>A base: its sockets, head box and joints in part pixels on the scaled canvas, and the ids of its body and bald head.</summary>
    /// <param name="Sockets">Every socket, x and y.</param>
    /// <param name="Head">Head box, crown to chin: left, top, width, height. Portraits crop around it.</param>
    /// <param name="Body">Id of the body from the jaw down.</param>
    /// <param name="Bald">Id of the bald head.</param>
    /// <param name="Skin">Cheek skin color, 0 to 255. Chosen skin tints are relative to this.</param>
    /// <param name="Joints">Every skeleton joint, x and y: the center of each painted ball.</param>
    /// <param name="RigPx">Part pixels per clip unit (clips are written for a figure 161.5 units tall).</param>
    public sealed record BaseEntry(Dictionary<string, float[]> Sockets, float[] Head, string Body, string Bald, float[] Skin, Dictionary<string, float[]> Joints, float RigPx);

    /// <summary>An item and what it draws in one equipment slot: a part per base, or null for nothing.</summary>
    /// <param name="Item">Item id in ItemCatalog.</param>
    /// <param name="Slot">Equipment slot: body, cloak, head, mainhand or offhand.</param>
    /// <param name="Parts">Part by base id. Null on a base where it draws nothing.</param>
    public sealed record GearEntry(string Item, string Slot, Dictionary<string, string> Parts);

    /// <summary>One of a character's starting items and the part it's drawn as.</summary>
    /// <param name="Slot">Equipment slot.</param>
    /// <param name="Item">Item id in ItemCatalog.</param>
    /// <param name="Part">The part, or null if another piece already shows it.</param>
    public sealed record OwnEntry(string Slot, string Item, string Part);

    /// <summary>A part: slot, base, socket, atlas location (whole or split into bone pieces), pivot, mask, and skin for a face.</summary>
    /// <param name="Slot">Slot name.</param>
    /// <param name="Base">The base it was painted on.</param>
    /// <param name="Socket">The socket it hangs from.</param>
    /// <param name="Page">Its atlas page. Null for a part in pieces.</param>
    /// <param name="Rect">Its rectangle on the page: left, top, width, height. Null for a part in pieces.</param>
    /// <param name="Pivot">Its socket in its own pixels, from its top left.</param>
    /// <param name="MaskRect">Its mask's rectangle on the page (same size as Rect), or null. Red is skin, green and blue are the two dye channels (armor Base and Trim, face hair and eyes).</param>
    /// <param name="Skin">For a face, its skin relative to the base's (RGB). Null otherwise.</param>
    /// <param name="Tones">The painted color of each dye channel, 0 to 255, or null for a missing channel. Null if it has no dye channels.</param>
    /// <param name="Pieces">Body or armor pieces by bone, with atlas locations. Null for a whole part.</param>
    /// <param name="Name">Display name for a library hair or extra on the creation screen. Null otherwise.</param>
    /// <param name="Kind">Painted kind of a split held item, so shields draw over the fist without relying on names.</param>
    public sealed record PartEntry(string Slot, string Base, string Socket, string Page, int[] Rect, float[] Pivot, int[] MaskRect, float[] Skin, float[][] Tones,
        Dictionary<string, PieceEntry> Pieces, string Name = null, string Kind = null);

    /// <summary>One bone piece of a part: atlas location, the part's socket in its own pixels, and its mask.</summary>
    /// <param name="Page">Its atlas page.</param>
    /// <param name="Rect">Its rectangle on the page: left, top, width, height.</param>
    /// <param name="Pivot">The part's socket in its own pixels, from its top left.</param>
    /// <param name="MaskRect">Its mask's rectangle on the page (same size as Rect), or null.</param>
    public sealed record PieceEntry(string Page, int[] Rect, float[] Pivot, int[] MaskRect);

    /// <summary>A recipe: the part in each slot (null for none) and the morph.</summary>
    /// <param name="Face">The face.</param>
    /// <param name="Armor">The armor.</param>
    /// <param name="Cape">The cape.</param>
    /// <param name="Helm">Hair or helm (one slot), or null.</param>
    /// <param name="Weapon">The weapon.</param>
    /// <param name="Morph">Height, then width.</param>
    /// <param name="Base">The base its face and armor are painted on, whether made yet or not. Until the face exists they're the bare mannequin.</param>
    /// <param name="Tints">Recolors by swatch name (Swatches): any of "skin", "hair" and "eyes". Faces are shared, so this tells people with the same face apart.</param>
    /// <param name="Extras">Facial parts and marks (beard, earrings, scar, pointed ears, horns). Null or empty for none.</param>
    /// <param name="Offhand">The separate part in the far hand, or null.</param>
    public sealed record RecipeEntry(string Face, string Armor, string Cape, string Helm, string Weapon, float[] Morph, string Base,
        Dictionary<string, string> Tints = null, string[] Extras = null, string Offhand = null);
}
