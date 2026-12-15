using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Save;

namespace LegendQuest.World;

/// <summary>
/// Self-test checks for the people setting in zone files: a room with people = 1.5 comes out in
/// world pixels 1.5 times smaller than a street, bad values are turned down, and an old save made
/// inside before the change lands back on the floor. Runs headless as part of --simulate selftest.
/// </summary>
public static class ZoneSelfTests
{
    /// <summary>Checks the people setting, the loader's checks on it, and mending an old save.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool People()
    {
        var problems = new List<string>();
        try
        {
            Check(problems);
        }
        catch (Exception error) when (error is InvalidOperationException or KeyNotFoundException)
        {
            problems.Add(error.Message);
        }

        foreach (string problem in problems) Console.WriteLine("  zones: " + problem);
        Console.WriteLine(problems.Count == 0 ? "Zones: people = 1.5 rooms load at zoom 6, bad values are turned down, and an old save inside lands on the floor." : $"Zones: FAIL ({problems.Count})");
        return problems.Count == 0;
    }

    private static void Check(List<string> problems)
    {
        // A shop-sized room at people = 1.5: canvas pixels over 6, 150 tall, zoom 6.
        RoomDefinition room = Parse(Room("people = 1.5")).Rooms[0];
        Vector2 start = room.Spawns["start"].Feet;
        if (Vector2.Distance(start, new Vector2(200f, 740f) / 6f) > 0.001f) problems.Add($"a spawn at 200 740 in a people = 1.5 room should be at 33.3 123.3, got {start}");
        if (room.Zoom != 6 || MathF.Abs(room.Height - 150f) > 0.001f || MathF.Abs(room.Width - 1600f / 6f) > 0.001f)
            problems.Add($"a 1600 wide people = 1.5 room should be zoom 6, 266.7 by 150, got zoom {room.Zoom}, {room.Width} by {room.Height}");
        if (Vector2.Distance(room.Place(new Vector2(600f, 600f)), new Vector2(100f, 100f)) > 0.001f) problems.Add("Place should turn canvas 600 600 into 100 100 at people = 1.5");

        // The default is 1, the street scale.
        RoomDefinition street = Parse(Room(null)).Rooms[0];
        if (street.Zoom != 4 || street.Spawns["start"].Feet != new Vector2(50f, 185f)) problems.Add("a room without people should be at the street scale, zoom 4");

        // Only values that keep the zoom whole, and only before anything with a position.
        foreach (string bad in new[] { "people = 1.3", "people = 0.75", "people = 2.5", "people = big" })
        {
            string why = Fails(Room(bad));
            if (why is null || !why.Contains("people")) problems.Add($"{bad} should be turned down, got {why ?? "no error"}");
        }
        string after = Fails(Room(null).Replace("tiles = interior", "people = 1.5\ntiles = interior"));
        if (after is null || !after.Contains("before")) problems.Add($"people after the floor should be turned down, got {after ?? "no error"}");

        // A save from before people = 1.5 has the party off the new floor. It lands on the room's
        // nearest spawn, not the zone's start in another room.
        ZoneCatalog.LoadAll();
        RoomDefinition cellar = ZoneCatalog.Get("gilded-flagon").Room("cellar");
        var save = new SaveData { ZoneId = "gilded-flagon", RoomId = "cellar", Party = new List<PartyMember> { new() } };
        save.LeaderMember.Feet = cellar.Spawns["cellar-foot"].Feet * cellar.People;
        SaveSystem.MendRooms(save);
        if (save.RoomId != "cellar" || save.LeaderMember.Feet != cellar.Spawns["cellar-foot"].Feet)
            problems.Add($"an old save in the cellar should land on cellar-foot, got {save.RoomId} {save.LeaderMember.Feet}");
    }

    /// <summary>A one-room zone 1600 wide with the floor and spawn every interior has, and an extra setting line after width.</summary>
    private static string Room(string setting)
    {
        var text = new StringBuilder();
        text.AppendLine("[zone]\nid = test\nname = Test\nmusic = Exploring\n[room inside]\nname = Inside\nkind = interior\nwidth = 1600");
        if (setting is not null) text.AppendLine(setting);
        text.AppendLine("floor = 0 600, 1600 600, 1600 860, 0 860\ntiles = interior\ntiletop = 0\nlegend = s floor-stone");
        for (int row = 0; row < 15; row++) text.AppendLine("row = " + new string('s', 25));
        text.AppendLine("spawn start = 200 740 · facing right");
        return text.ToString();
    }

    private static ZoneDefinition Parse(string text) => ZoneLoader.Parse("test", text);

    /// <summary>The loader's error for a zone, or null if it reads.</summary>
    private static string Fails(string text)
    {
        try
        {
            Parse(text);
            return null;
        }
        catch (InvalidOperationException error)
        {
            return error.Message;
        }
    }
}
