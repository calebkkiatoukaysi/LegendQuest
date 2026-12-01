using System.Collections.Generic;

namespace LegendQuest.Characters;

/// <summary>
/// Townsfolk sheets, by the id a map's npc sheet= uses.
/// </summary>
/// <remarks>
/// Each is Content/People/(id).png, cut from my pictures by tools/cut_supplied.py, which lists the
/// same ids. They're already dressed, so unlike the party there's nothing to recolor. They only
/// stand and walk, so the sheets end after the walk columns.
/// </remarks>
public static class Townsfolk
{
    /// <summary>Every sheet.</summary>
    public static IReadOnlyList<string> All { get; } = new[]
    {
        "elder", "trader", "baker", "smith", "flower-seller", "traveller", "seamstress", "courier",
        "pilgrim", "weaver", "farmhand", "old-man", "maid", "porter", "old-woman", "child", "youth",
    };

    /// <summary>Whether a sheet with this id exists.</summary>
    /// <param name="id">The id from the map file.</param>
    public static bool Contains(string id)
    {
        foreach (string sheet in All)
            if (sheet == id) return true;
        return false;
    }

    /// <summary>Content name to load a sheet with.</summary>
    /// <param name="id">The sheet.</param>
    public static string Texture(string id) => "People/" + id;
}
