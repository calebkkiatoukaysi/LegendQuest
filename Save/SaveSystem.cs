using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Save;

/// <summary>
/// Reads, writes and erases the save slots: three numbered ones, the quicksave and the autosave.
/// </summary>
/// <remarks>
/// The Black Box's SaveSystem with two more slots. Each slot is one JSON file in local app data,
/// written with System.Text.Json since it ships with .NET. Not next to the exe, because a clean
/// build wipes bin/. Nothing here throws: a bad file shows up as an unreadable slot the player can
/// erase, not a crash on the title screen.
/// </remarks>
public static class SaveSystem
{
    /// <summary>Number of numbered slots. They come first, from 0.</summary>
    public const int NumberedSlots = 3;

    /// <summary>The slot F5 writes to.</summary>
    public const int QuickSlot = NumberedSlots;

    /// <summary>The slot the game writes to automatically, between maps and before fights.</summary>
    public const int AutoSlot = NumberedSlots + 1;

    /// <summary>Total slots, including the quicksave and autosave.</summary>
    public const int SlotCount = NumberedSlots + 2;

    /// <summary>The save file version this build writes.</summary>
    /// <remarks>Bump it when an existing field changes meaning or is removed, and add a step to Upgrade. A new field with a default doesn't need a bump.</remarks>
    public const int CurrentVersion = 10;

    /// <summary>Writes indented JSON so saves can be read and edited during development.</summary>
    /// <remarks>Enums are stored by name, so reordering is safe but renaming breaks saves. A number where a name should be counts as unreadable.</remarks>
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    /// <summary>Why the last read, write or erase failed, or null if it didn't.</summary>
    public static string LastError { get; private set; }

    /// <summary>The folder the slots are in.</summary>
    /// <remarks>Settable so the proof run can use a scratch folder and never touch a real slot.</remarks>
    public static string Folder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LegendQuest", "Saves");

    /// <summary>Reads every slot, in order.</summary>
    /// <returns>One SaveSlot per slot, including empty and unreadable ones.</returns>
    public static SaveSlot[] ReadAll()
    {
        var slots = new SaveSlot[SlotCount];
        for (int i = 0; i < slots.Length; i++) slots[i] = Read(i);
        return slots;
    }

    /// <summary>The most recently written slot, which CONTINUE loads.</summary>
    /// <returns>The newest readable slot, or null if no slot has a game.</returns>
    public static SaveSlot Latest()
    {
        SaveSlot latest = null;
        foreach (SaveSlot slot in ReadAll())
        {
            if (slot.HasGame && (latest is null || slot.Data.SavedUtc > latest.Data.SavedUtc)) latest = slot;
        }
        return latest;
    }

    /// <summary>Reads one slot.</summary>
    /// <param name="slot">Which slot, 0 to SlotCount - 1.</param>
    /// <returns>The slot's state. Never null and never throws.</returns>
    public static SaveSlot Read(int slot)
    {
        string path = PathFor(slot);

        try
        {
            if (!File.Exists(path)) return new SaveSlot { Index = slot, State = SaveSlotState.Empty };

            string text = File.ReadAllText(path);
            SaveData data = JsonSerializer.Deserialize<SaveData>(text, Options);

            // A file with just "null" is valid JSON and deserializes to null. Catch it here.
            if (data is null) return Unreadable(slot, "the file is empty");

            // A save from a newer build has fields this one would silently drop if it wrote the slot back.
            if (data.Version > CurrentVersion) return Unreadable(slot, "it was saved by a newer version of the game");

            // Tile map fields that SaveData no longer has, for saves written in the tile map days.
            TileMapFields tiles = data.Version < 8 ? JsonSerializer.Deserialize<TileMapFields>(text, Options) : null;
            data = Upgrade(data, tiles);
            Mend(data);

            // Loading it would put you in a zone that doesn't exist.
            if (!ZoneCatalog.Contains(data.ZoneId)) return Unreadable(slot, "it's in a zone called " + data.ZoneId + ", which this build doesn't have");
            return new SaveSlot { Index = slot, State = SaveSlotState.Occupied, Data = data };
        }
        catch (JsonException e)
        {
            return Unreadable(slot, "the file is not readable as a save: " + e.Message);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Unreadable(slot, e.Message);
        }
    }

    /// <summary>Writes one slot, stamping it with the current time and version.</summary>
    /// <remarks>
    /// Writes to a .tmp first and then swaps it in, so if the game dies mid-write the slot still has
    /// the old save instead of half a new one. File.Replace also keeps the old one as a .bak.
    /// </remarks>
    /// <param name="slot">Which slot, 0 to SlotCount - 1.</param>
    /// <param name="data">The game to write.</param>
    /// <returns>True if the slot now holds this game.</returns>
    public static bool Write(int slot, SaveData data)
    {
        if (data is null) return Fail("there is nothing to save");

        string path = PathFor(slot);
        string temporary = path + ".tmp";

        data.Version = CurrentVersion;
        data.SavedUtc = DateTime.UtcNow;
        if (data.CreatedUtc == default) data.CreatedUtc = data.SavedUtc;

        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(temporary, JsonSerializer.Serialize(data, Options));

            if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
            else File.Move(temporary, path);

            LastError = null;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Don't leave a half-written temp file around looking like a save.
            TryDelete(temporary);
            return Fail(e.Message);
        }
    }

    /// <summary>Erases one slot and its backup.</summary>
    /// <param name="slot">Which slot, 0 to SlotCount - 1.</param>
    /// <returns>True if the slot is now empty, including if it was already empty.</returns>
    public static bool Delete(int slot)
    {
        string path = PathFor(slot);

        try
        {
            TryDelete(path + ".tmp");
            TryDelete(path + ".bak");
            TryDelete(path);

            LastError = null;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail(e.Message);
        }
    }

    /// <summary>The file path for a slot.</summary>
    /// <param name="slot">Which slot, 0 to SlotCount - 1.</param>
    internal static string PathFor(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "There are only " + SlotCount + " slots.");

        string name = slot switch
        {
            QuickSlot => "quicksave",
            AutoSlot => "autosave",
            _ => "slot" + slot,
        };
        return Path.Combine(Folder, name + ".json");
    }

    /// <summary>Upgrades a save from an older build to CurrentVersion.</summary>
    /// <remarks>
    /// One step per version, each falling through to the next, like The Black Box's.
    /// <list type="bullet">
    /// <item>v2: v1 had one X, Y and Facing for you, before parties. v2 gives you the starting party with its leader there.</item>
    /// <item>v3: v2's party was you, Valen and four placeholders. v3 puts the Soul-Bound in Valen's place (keeping his name and he/him) and drops the placeholders, since the story recruits companions. A v2 game started at the harbor, so the Prologue is marked done (otherwise the ship never arrives).</item>
    /// <item>v4: items. Everyone in the party and at camp gets their gear (a companion's own, or their class's), and the bag gets the starting potions.</item>
    /// <item>v5: the act became a meter. A game that hasn't seen Act 1's last card is in Act 1, otherwise Act 2.</item>
    /// <item>v6: sockets. The herring and Tomas's hook, if given, go on your neck and belt.</item>
    /// <item>v7 kept room fields next to the tile map fields, but only the tile map ones were kept up to date.</item>
    /// <item>v8: rooms. Finds the zone and room from the map and the leader's position, places the party there, does the same for the last building exit, and marks every room of every seen map as visited (IntoRooms).</item>
    /// <item>v9: levels. Everyone is set to the story level for the chapter the flags say, with no XP toward the next, at their new max HP. Nothing is spent, since rest resources went away with Focus (PartyMember no longer reads Spent, so it's dropped on read). A fight in progress restarts from the beginning, like every loaded fight (SaveData.Fight).</item>
    /// <item>v10: class ranks. Everyone knows their class at the rank they joined at (10-classes.md section 6) plus the points from every story fight the flags say was won (IntoClassRanks).</item>
    /// </list>
    /// Old fields only survive the read because of SaveData.Extra, and the tile map ones because Read
    /// reads them separately.
    /// </remarks>
    /// <param name="data">The save as read from disk.</param>
    /// <param name="tiles">The tile map fields from the same file for saves older than v8, otherwise null.</param>
    /// <returns>The same game in the shape this build expects.</returns>
    private static SaveData Upgrade(SaveData data, TileMapFields tiles)
    {
        if (data.Version < 2)
        {
            data.Party = new List<PartyMember> { Origins.Create(Origins.You) };
            data.Leader = 0;
            if (data.Extra is not null)
            {
                if (data.Extra.Remove("X", out JsonElement x) && x.TryGetSingle(out float feetX)) data.LeaderMember.X = feetX;
                if (data.Extra.Remove("Y", out JsonElement y) && y.TryGetSingle(out float feetY)) data.LeaderMember.Y = feetY;
                if (data.Extra.Remove("Facing", out JsonElement facing) && facing.ValueKind == JsonValueKind.String
                    && Enum.TryParse(facing.GetString(), out Direction way))
                    data.LeaderMember.Facing = way;
            }
        }

        if (data.Version < 3)
        {
            var kept = new List<PartyMember>();
            PartyMember you = null, soulBound = null;

            // Mend hasn't run yet, so a party or flag list nulled by hand is still null here.
            data.Party ??= new List<PartyMember>();
            data.Flags ??= new HashSet<string>();
            foreach (PartyMember member in data.Party)
            {
                if (member?.Id == Origins.You) you = member;
                else if (member?.Id == OldValen) soulBound = member;
            }

            you ??= data.Party.Find(member => member is not null) ?? Origins.Create(Origins.You);
            you.Id = Origins.You;
            kept.Add(you);

            PartyMember fresh = Origins.Create(Origins.SoulBound);
            fresh.Pronouns = Pronouns.He;
            if (soulBound is not null)
            {
                fresh.Name = soulBound.Name;
                fresh.Look = soulBound.Look;
                fresh.Class = soulBound.Class;
                fresh.Scores = soulBound.Scores;
                fresh.Feet = soulBound.Feet;
            }
            else
            {
                fresh.Name = UpgradedSoulBoundName;
                fresh.Feet = you.Feet;
            }
            kept.Add(fresh);

            data.Party = kept;
            data.Leader = 0;
            data.Flags.Add(Prologue.Done);
        }

        if (data.Version < 4)
        {
            // Mend hasn't run yet, so a list nulled by hand, or an entry in it, can still be null.
            data.Party ??= new List<PartyMember>();
            data.Camp ??= new List<PartyMember>();
            data.Inventory ??= new List<ItemStack>();
            foreach (PartyMember member in data.Party.Concat(data.Camp))
            {
                if (member is null) continue;
                member.Scores ??= new();
                member.Equipment ??= new Dictionary<EquipmentSlot, string>();
                member.PutOn(Origins.KitFor(member.Id, member.Class));
            }
            data.Bag.Add(ItemCatalog.HealingPotion, SaveData.StartingPotions);
        }

        if (data.Version < 5)
        {
            // Mend hasn't run yet here either.
            data.Flags ??= new HashSet<string>();
            data.Meters ??= new Dictionary<string, int>();
            data.SetMeter(Meters.Act, data.Flags.Contains(Act1Done) ? 2 : 1);
        }

        if (data.Version < 6)
        {
            // Mend hasn't run yet here either.
            data.Items ??= new List<string>();
            data.Sockets ??= new Dictionary<string, Dictionary<string, string>>();
            foreach ((string item, string socket) in WornFromTheStart)
            {
                if (!data.Items.Contains(item)) continue;
                if (!data.Sockets.TryGetValue(Origins.You, out Dictionary<string, string> yours))
                    data.Sockets[Origins.You] = yours = new Dictionary<string, string>();
                yours[socket] = item;
            }
        }

        if (data.Version < 8) IntoRooms(data, tiles);

        if (data.Version < 9) IntoLevels(data);

        if (data.Version < 10) IntoClassRanks(data);

        data.Version = CurrentVersion;
        return data;
    }

    /// <summary>Sets everyone in the party, at camp and away to the story's level for the current chapter, with no XP toward the next and full HP.</summary>
    /// <remarks>Mend hasn't run yet, so a list or entry can be null and max HP can't be worked out (their gear may be missing). HP is set higher than anyone can have, and Mend clamps it to their max.</remarks>
    /// <param name="data">The save.</param>
    private static void IntoLevels(SaveData data)
    {
        data.Flags ??= new HashSet<string>();
        int level = LevelFromStory(data.Flags);
        foreach (PartyMember member in (data.Party ?? Enumerable.Empty<PartyMember>()).Concat(data.Camp ?? Enumerable.Empty<PartyMember>()).Concat(data.Away ?? Enumerable.Empty<PartyMember>()))
        {
            if (member is null) continue;
            member.Level = level;
            member.Xp = 0;
            member.Hp = int.MaxValue;
        }
    }

    /// <summary>Gives everyone in the party, at camp and away their current class as a known class, with the class points the story would have given by now (ClassRanks.PointsFromStory): their join rank plus every story fight the flags say was won.</summary>
    /// <remarks>
    /// Saves from before ranks had every skill on the bar, so a save from late in the story shouldn't
    /// come back at rank 1 with half the bar locked. Mend hasn't run yet, so a list or entry can be null.
    /// </remarks>
    /// <param name="data">The save.</param>
    private static void IntoClassRanks(SaveData data)
    {
        data.Flags ??= new HashSet<string>();
        foreach (PartyMember member in (data.Party ?? Enumerable.Empty<PartyMember>()).Concat(data.Camp ?? Enumerable.Empty<PartyMember>()).Concat(data.Away ?? Enumerable.Empty<PartyMember>()))
        {
            if (member is null) continue;
            member.ClassPoints ??= new Dictionary<ClassId, int>();
            int points = ClassRanks.PointsFromStory(member.Id, data.Flags);
            member.ClassPoints[member.Class] = Math.Max(points, member.ClassPoints.GetValueOrDefault(member.Class));
        }
    }

    /// <summary>The story's party level for the chapter the flags say the game is in: the last chapter that's open (LevelTable.ForChapter), or the Prologue's.</summary>
    /// <param name="flags">The game's flags.</param>
    private static int LevelFromStory(ISet<string> flags)
    {
        foreach ((string flag, int act, int chapter) in ChapterOpenedBy)
            if (flags.Contains(flag)) return LevelTable.ForChapter(act, chapter);
        return LevelTable.ForChapter(0, 0);
    }

    /// <summary>The flag that opens each built chapter, latest first (the one that closes the chapter before it).</summary>
    private static readonly (string Flag, int Act, int Chapter)[] ChapterOpenedBy =
    {
        (Act1Chapter4.ChapterDone, 1, 5),
        (Act1Chapter3.ChapterDone, 1, 4),
        (Act1Chapter2.Paid, 1, 3),
        (Act1Chapter1.BoardRead, 1, 2),
        (Prologue.Done, 1, 1),
    };

    /// <summary>Works out where a tile map save is in the rooms: zone and room, the party's position, the room of the last building exit, and every visited room.</summary>
    /// <remarks>
    /// A zone uses its map's id. The room is the one whose legacy rectangle the leader's feet were in,
    /// with the leader the same fraction along it and halfway down the floor. If there's no room
    /// there, the zone's start. The rest of the party stands with the leader and the room puts them
    /// behind on load. The way back is worked out the same from BackMap, BackX and BackY. Every room of
    /// every map in Seen counts as visited, plus this one. The room fields a v7 file kept were never
    /// kept up to date, so they're recalculated and dropped from Extra with the tile map ones.
    /// </remarks>
    /// <param name="data">The save. Mend may not have run yet, so its party can be missing.</param>
    /// <param name="tiles">The tile map fields from the same file.</param>
    private static void IntoRooms(SaveData data, TileMapFields tiles)
    {
        foreach (string gone in TileMapExtras) data.Extra?.Remove(gone);
        data.Visited ??= new HashSet<string>();
        data.ZoneId = tiles.MapId ?? string.Empty;
        data.RoomId = null;
        if (!ZoneCatalog.Contains(data.ZoneId)) return;

        PartyMember leader = data.Party is { Count: > 0 } ? data.Party[Math.Clamp(data.Leader, 0, data.Party.Count - 1)] : null;
        (RoomDefinition room, Vector2 feet) = Locate(data.ZoneId, leader?.Feet ?? Vector2.Zero);
        data.RoomId = room.Id;
        foreach (PartyMember member in data.Party ?? Enumerable.Empty<PartyMember>())
            if (member is not null) member.Feet = feet;

        data.BackZone = data.BackRoom = null;
        if (tiles.BackMap is string back && ZoneCatalog.Contains(back))
        {
            (RoomDefinition backRoom, Vector2 backFeet) = Locate(back, new Vector2(data.BackX, data.BackY));
            data.BackZone = back;
            data.BackRoom = backRoom.Id;
            (data.BackX, data.BackY) = (backFeet.X, backFeet.Y);
        }

        foreach (string map in tiles.Seen?.Keys ?? Enumerable.Empty<string>())
        {
            if (!ZoneCatalog.Contains(map)) continue;
            foreach (RoomDefinition seen in ZoneCatalog.Get(map).Rooms) data.Visited.Add(map + "/" + seen.Id);
        }
        data.Visited.Add(data.ZoneId + "/" + data.RoomId);
    }

    /// <summary>Converts feet on an old tile map to its zone: the room whose legacy rectangle they're in, the same fraction along it, halfway down its floor. Or the zone's start if no room is there.</summary>
    /// <param name="zone">The zone, which is the map's id.</param>
    /// <param name="mapFeet">Feet position on the map, in its world pixels.</param>
    private static (RoomDefinition Room, Vector2 Feet) Locate(string zone, Vector2 mapFeet)
    {
        ZoneDefinition definition = ZoneCatalog.Get(zone);
        Vector2 tile = mapFeet / Tilemap.TileSize;
        foreach ((Rectangle old, string id) in definition.Legacy)
        {
            if (!old.Contains(tile)) continue;

            RoomDefinition room = definition.Room(id);
            float along = (tile.X - old.X) / old.Width;
            float x = RoomMargin + along * (room.Width - 2f * RoomMargin);
            return (room, new Vector2(x, (room.BackEdgeAt(x) + room.FrontEdgeAt(x)) / 2f));
        }

        ZoneCatalog.TryResolve(zone, ZoneLoader.StartSpawn, out RoomDefinition start, out MapSpawn at);
        return (start, at.Feet);
    }

    /// <summary>How far in from each end of a room an old save's leader can land, in world pixels (the converter's margin, 64 canvas pixels).</summary>
    private const float RoomMargin = 16f;

    /// <summary>Fields a save older than v8 has that this build doesn't: the tile map fields (read separately as TileMapFields), and the room fields a v7 file kept next to them, which get recalculated.</summary>
    private static readonly string[] TileMapExtras = { "MapId", "BackMap", "Seen", "RoomX", "RoomY", "BackRoomX", "BackRoomY" };

    /// <summary>Fields from tile map saves that SaveData no longer has, read separately from the same file for IntoRooms.</summary>
    private sealed class TileMapFields
    {
        /// <summary>The map the party was on, which is the zone id.</summary>
        public string MapId { get; set; }

        /// <summary>The map the last building exit went back to. BackX and BackY were the position on it.</summary>
        public string BackMap { get; set; }

        /// <summary>Maps that were at least partly seen, by id.</summary>
        public Dictionary<string, byte[]> Seen { get; set; }
    }

    /// <summary>Valen's id before the Soul-Bound replaced him.</summary>
    private const string OldValen = "valen";

    /// <summary>The Soul-Bound's name for a v2 save that never had Valen, since the Soul-Bound has no default name.</summary>
    private const string UpgradedSoulBoundName = "Valen";

    /// <summary>The flag Act 1's last card sets. Means a v4 save is in Act 2.</summary>
    private const string Act1Done = "act1-done";

    /// <summary>Key items a scene puts on you when it gives them, and their socket: the voyage's herring on your neck, Tomas's hook on your belt. A v5 save that has them gets them there.</summary>
    private static readonly (string Item, string Socket)[] WornFromTheStart = { ("herring-charm", "neck"), ("tomas-hook", "belt_front") };

    /// <summary>Restores anything a hand-edited file left out or set to null, so nothing that reads the save has to check.</summary>
    /// <remarks>
    /// A save with an empty party gets the starting party with no position, which puts them at the map's
    /// start, and one with more than Origins.MostInParty loses the extras. Unknown items in the bag or
    /// worn are dropped, the bag is re-stacked the way Inventory keeps it, and anything worn in the wrong
    /// slot goes back in the bag. Out-of-range HP is clamped after equipment, since gear can raise max HP.
    /// Away members are fixed the same way as the party and camp. Empty sockets are dropped, and so is
    /// anyone left holding nothing. A party in a missing room, or with its leader off the floor, goes to
    /// the zone's start. A way back to a missing room is cleared, and the current room counts as visited.
    /// </remarks>
    /// <param name="data">The upgraded save.</param>
    private static void Mend(SaveData data)
    {
        data.Flags ??= new();
        data.Tips ??= new();
        data.Opened ??= new();
        data.Triggered ??= new();
        data.Waypoints ??= new();
        data.Sockets ??= new();
        foreach (Dictionary<string, string> held in data.Sockets.Values)
        {
            if (held is null) continue;
            foreach (string socket in new List<string>(held.Keys))
                if (string.IsNullOrEmpty(held[socket])) held.Remove(socket);
        }
        foreach (string who in new List<string>(data.Sockets.Keys))
            if (data.Sockets[who] is not { Count: > 0 }) data.Sockets.Remove(who);

        data.Camp ??= new();
        data.Away ??= new();
        if (data.Fight is not null && !EncounterCatalog.Exists(data.Fight)) data.Fight = null;
        data.Items ??= new();
        data.Meters ??= new();
        data.Camp.RemoveAll(member => member is null);
        data.Away.RemoveAll(member => member is null);
        data.Items.RemoveAll(item => !KeyItems.Exists(item));
        foreach (string meter in new List<string>(data.Meters.Keys))
        {
            if (Meters.Exists(meter)) data.SetMeter(meter, data.Meters[meter]);
            else data.Meters.Remove(meter);
        }
        MendBag(data);

        data.Party ??= new();
        data.Party.RemoveAll(member => member is null);
        if (data.Party.Count > Origins.MostInParty) data.Party.RemoveRange(Origins.MostInParty, data.Party.Count - Origins.MostInParty);
        if (data.Party.Count == 0) data.Party = new List<PartyMember> { Origins.Create(Origins.You), Origins.Create(Origins.SoulBound) };
        if (data.Leader < 0 || data.Leader >= data.Party.Count) data.Leader = 0;

        foreach (PartyMember member in data.Party.Concat(data.Camp).Concat(data.Away))
        {
            member.Name ??= string.Empty;
            member.Scores ??= new();
            member.Look ??= new();
            member.Xp = Math.Max(0, member.Xp);
            member.Level = Math.Clamp(member.Level, 1, LevelTable.MaxLevel);
            member.ClassPoints ??= new();
            foreach (ClassId known in new List<ClassId>(member.ClassPoints.Keys))
            {
                if (!Enum.IsDefined(known)) member.ClassPoints.Remove(known);
                else member.ClassPoints[known] = Math.Max(0, member.ClassPoints[known]);
            }
            MendEquipment(member, data.Bag);
            member.Hp = Math.Clamp(member.Hp, 0, member.MaxHp);
        }

        MendRooms(data);
    }

    /// <summary>Fixes the room fields: a valid room, the party on its floor, a way back that leads somewhere and stands on a floor, and the room in Visited.</summary>
    /// <remarks>
    /// A save made inside before the interiors got people = 1.5 has the party's feet where they were
    /// at the old size, so they're off the smaller floor now. Feet off the floor go to the room's
    /// spawn nearest where they were (the old spot shrunk by the room's people), and so does a way
    /// back that's off its floor.
    /// </remarks>
    /// <param name="data">The save, with its party already fixed.</param>
    internal static void MendRooms(SaveData data)
    {
        data.Visited ??= new();
        if (!ZoneCatalog.Contains(data.ZoneId)) return;

        ZoneDefinition zone = ZoneCatalog.Get(data.ZoneId);
        RoomDefinition room = zone.Room(data.RoomId ?? string.Empty);
        MapSpawn start = null;
        if (room is null) ZoneCatalog.TryResolve(zone.Id, ZoneLoader.StartSpawn, out room, out start);
        else if (!room.OnFloor(data.LeaderMember.Feet)) start = NearestSpawn(room, data.LeaderMember.Feet);
        if (start is not null)
        {
            data.RoomId = room.Id;
            foreach (PartyMember member in data.Party)
            {
                member.Feet = start.Feet;
                member.Facing = start.Facing;
            }
        }

        RoomDefinition back = data.BackZone is not null && ZoneCatalog.Contains(data.BackZone) ? ZoneCatalog.Get(data.BackZone).Room(data.BackRoom ?? string.Empty) : null;
        if (back is null) data.BackZone = data.BackRoom = null;
        else if (!back.OnFloor(new Vector2(data.BackX, data.BackY)))
        {
            Vector2 spot = NearestSpawn(back, new Vector2(data.BackX, data.BackY)).Feet;
            (data.BackX, data.BackY) = (spot.X, spot.Y);
        }
        data.Visited.Add(zone.Id + "/" + data.RoomId);
    }

    /// <summary>The room's spawn nearest to saved feet that are off its floor, taking them as an old save's at the street size (shrunk by the room's people).</summary>
    private static MapSpawn NearestSpawn(RoomDefinition room, Vector2 feet)
    {
        Vector2 was = feet / room.People;
        MapSpawn nearest = null;
        foreach (MapSpawn spawn in room.Spawns.Values)
            if (nearest is null || Vector2.DistanceSquared(spawn.Feet, was) < Vector2.DistanceSquared(nearest.Feet, was)) nearest = spawn;
        return nearest;
    }

    /// <summary>Drops anything in the bag that isn't a known item, and re-stacks the rest the way Inventory keeps them.</summary>
    /// <param name="data">The save.</param>
    private static void MendBag(SaveData data)
    {
        List<ItemStack> read = data.Inventory ?? new List<ItemStack>();
        data.Inventory = new List<ItemStack>();

        Inventory bag = data.Bag;
        foreach (ItemStack stack in read)
            if (stack is not null && ItemCatalog.Exists(stack.Id) && stack.Count > 0) bag.Add(stack.Id, stack.Count);
    }

    /// <summary>Drops worn things that aren't items, and moves anything worn in the wrong slot into the bag.</summary>
    /// <param name="member">The party member.</param>
    /// <param name="bag">The party's bag.</param>
    private static void MendEquipment(PartyMember member, Inventory bag)
    {
        member.Equipment ??= new();
        foreach ((EquipmentSlot slot, string id) in new List<KeyValuePair<EquipmentSlot, string>>(member.Equipment))
        {
            if (ItemCatalog.Exists(id) && ItemCatalog.Get(id).Fits(slot)) continue;

            member.Equipment.Remove(slot);
            if (ItemCatalog.Exists(id)) bag.Add(id);
        }
    }

    /// <summary>Deletes a file if it exists, and does nothing if it doesn't.</summary>
    /// <param name="path">The file to delete.</param>
    private static void TryDelete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Records why an operation failed and returns false.</summary>
    /// <param name="reason">What went wrong.</param>
    private static bool Fail(string reason)
    {
        LastError = reason;
        return false;
    }

    /// <summary>Records why a slot couldn't be read and returns it as unreadable.</summary>
    /// <param name="slot">Which slot couldn't be read.</param>
    /// <param name="reason">What went wrong.</param>
    private static SaveSlot Unreadable(int slot, string reason)
    {
        LastError = reason;
        return new SaveSlot { Index = slot, State = SaveSlotState.Unreadable };
    }
}
