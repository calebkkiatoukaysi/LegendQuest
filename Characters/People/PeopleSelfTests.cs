using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using LegendQuest.World;

namespace LegendQuest.Characters;

/// <summary>
/// Self-test checks for the character sprites (people.json): which sheet a room NPC is drawn with.
/// Runs headless as part of --simulate selftest.
/// </summary>
public static class PeopleSelfTests
{
    /// <summary>Checks that NPCs use their own sheet when they have one, and the aliases.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool NpcSheets()
    {
        var problems = new List<string>();
        string path = Path.Combine(AppContext.BaseDirectory, "Content", PeopleArt.Folder, "people.json");
        if (!PeopleArt.ReadManifest(path))
        {
            Console.WriteLine("People: no people.json in the build, nothing to check.");
            return true;
        }

        // A townsfolk-sheet NPC with their own painted sheet uses it.
        string innkeeper = PeopleArt.NpcArtId(Npc("innkeeper", "baker"));
        if (innkeeper != "innkeeper") problems.Add($"the innkeeper (sheet baker) is drawn as {innkeeper ?? "nothing"}, not innkeeper");
        if (PeopleArt.NpcArtId(Npc("shopkeeper", "trader")) != "shopkeeper") problems.Add("the chandler (sheet trader) isn't drawn from shopkeeper");

        // Without their own sheet they keep the townsfolk sheet.
        string customer = PeopleArt.NpcArtId(Npc("no-such-person", "trader"));
        if (customer != "trader") problems.Add($"an NPC with no sheet of their own is drawn as {customer ?? "nothing"}, not their townsfolk sheet trader");

        if (PeopleArt.Resolve("refugee-mother") != "hedda") problems.Add($"refugee-mother resolves to {PeopleArt.Resolve("refugee-mother") ?? "nothing"}, not hedda");
        if (PeopleArt.Resolve("elara-hooded") != "elara") problems.Add($"elara-hooded resolves to {PeopleArt.Resolve("elara-hooded") ?? "nothing"}, not elara");

        Console.WriteLine(problems.Count == 0
            ? "People: NPCs use their own sheet first, and the aliases hold."
            : "People FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    /// <summary>A plain townsfolk NPC on a sheet, for the checks.</summary>
    private static MapNpc Npc(string id, string sheet) =>
        new(id, id, Vector2.Zero, Direction.Right, sheet, null, null, null, Array.Empty<string>(), null, 0f, MapPresence.Always);
}
