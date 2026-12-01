using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using LegendQuest.Characters;
using LegendQuest.Items;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Save;

/// <summary>
/// Everything one save slot stores about a game.
/// </summary>
/// <remarks>
/// Plain data only, no sprites or textures, so it serializes and I can hand-edit saves while
/// testing. Fields get added as the systems that own them get built. A new field with a default
/// doesn't need a version bump. Things on a map (a chest, a trigger, a waypoint) are stored as
/// "map/id" so two maps can each have a chest called chest.
/// </remarks>
public class SaveData
{
    /// <summary>Healing potions a new party starts with.</summary>
    public const int StartingPotions = 2;

    /// <summary>The save file format version. See SaveSystem.CurrentVersion.</summary>
    public int Version { get; set; } = SaveSystem.CurrentVersion;

    /// <summary>When the game was first started, in UTC.</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>When the slot was last written, in UTC. This is the date the slot shows.</summary>
    public DateTime SavedUtc { get; set; }

    /// <summary>Time played in this game, in seconds.</summary>
    /// <remarks>A number instead of a TimeSpan so the file is easy to edit by hand. The game uses Playtime.</remarks>
    public double PlaytimeSeconds { get; set; }

    /// <summary>The zone the party is in. A zone uses its old map's id.</summary>
    public string ZoneId { get; set; } = string.Empty;

    /// <summary>The room in ZoneId the party is in. The party's positions are within it.</summary>
    public string RoomId { get; set; }

    /// <summary>Where the last zone exit was. A building's exit comes back here. Null if there hasn't been one.</summary>
    public string BackZone { get; set; }

    /// <summary>The room in BackZone the exit was in.</summary>
    public string BackRoom { get; set; }

    /// <summary>X position to come back out at in BackRoom, in world pixels: in front of the door, or in from the edge.</summary>
    public float BackX { get; set; }

    /// <summary>Y position to come back out at in BackRoom, in world pixels.</summary>
    public float BackY { get; set; }

    /// <summary>Every room visited, as zone/room. The zone map lets you jump to any of them.</summary>
    public HashSet<string> Visited { get; set; } = new();

    /// <summary>Everyone in the party, in order, with their positions in the room.</summary>
    public List<PartyMember> Party { get; set; } = new();

    /// <summary>Index in Party of the character you control.</summary>
    public int Leader { get; set; }

    /// <summary>Members recruited while the party was full, waiting at camp.</summary>
    public List<PartyMember> Camp { get; set; } = new();

    /// <summary>Members who left for a while (a script's Leave), until a Rejoin brings them back.</summary>
    /// <remarks>Not in the party or at camp, so they can't be picked, talked to, swapped in or taken into a fight. They keep their gear, HP and everything else.</remarks>
    public List<PartyMember> Away { get; set; } = new();

    /// <summary>The party's gold.</summary>
    public int Gold { get; set; }

    /// <summary>Key items the story has given, by KeyItems id.</summary>
    public List<string> Items { get; set; } = new();

    /// <summary>The party's shared bag: everything that isn't a key item or being worn. Bag wraps it.</summary>
    public List<ItemStack> Inventory { get; set; } = new();

    /// <summary>The encounter id of the fight that was starting when this was saved, or null.</summary>
    /// <remarks>
    /// Every story fight autosaves as it starts, after its trigger or conversation is used up, so
    /// loading that save couldn't restart the fight by itself. This records which fight it was and
    /// loading restarts it, so LOAD LAST SAVE after a loss puts you back in the fight, not on the map
    /// with the fight gone.
    /// </remarks>
    public string Fight { get; set; }

    /// <summary>The current objective shown in the corner of the screen, or null.</summary>
    /// <remarks>Just a line for now. The journal and quests will replace it.</remarks>
    public string Objective { get; set; }

    /// <summary>Your voice, picked at the start.</summary>
    public Voice Voice { get; set; }

    /// <summary>Who you're romancing, by origin id, or null.</summary>
    public string Romance { get; set; }

    /// <summary>Story meters that changed from their start value, by Meters id. Missing ones are at their start.</summary>
    public Dictionary<string, int> Meters { get; set; } = new();

    /// <summary>Every flag that's set. Levers, triggers, conversations and quests set them, and doors read them.</summary>
    public HashSet<string> Flags { get; set; } = new();

    /// <summary>Tutorial tips already shown, by id, so each only shows once.</summary>
    public HashSet<string> Tips { get; set; } = new();

    /// <summary>Chests and doors that were opened, as map/id.</summary>
    public HashSet<string> Opened { get; set; } = new();

    /// <summary>One-time triggers that already fired, as map/id.</summary>
    public HashSet<string> Triggered { get; set; } = new();

    /// <summary>Waypoints found, as map/id. Fast travel goes between these.</summary>
    public HashSet<string> Waypoints { get; set; } = new();

    /// <summary>What everyone holds in their sockets, as hold and drop cues left it: by who (origin id or map id), then by socket (hand_front, neck, belt_front), the item id.</summary>
    /// <remarks>
    /// Legacy characters don't draw any of it. It's kept so that whatever draws held items later finds
    /// them where the story left them, like the herring around your neck from the voyage or Tomas's
    /// hook on your belt.
    /// </remarks>
    public Dictionary<string, Dictionary<string, string>> Sockets { get; set; } = new();

    /// <summary>Fields in the file that this build has no property for.</summary>
    /// <remarks>
    /// Without this, System.Text.Json drops unknown fields on read, so a field I remove later would be
    /// gone before Upgrade could move it. The Black Box needed this for its version 2.
    /// </remarks>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Extra { get; set; }

    /// <summary>PlaytimeSeconds as a TimeSpan.</summary>
    [JsonIgnore]
    public TimeSpan Playtime => TimeSpan.FromSeconds(PlaytimeSeconds);

    /// <summary>The character you control.</summary>
    [JsonIgnore]
    public PartyMember LeaderMember => Party[Leader];

    /// <summary>The party's bag, for adding, removing and counting items. It works directly on Inventory.</summary>
    [JsonIgnore]
    public Inventory Bag => new(Inventory);

    /// <summary>You, the player character (not whoever is being controlled). Always in the party, and first in a new game.</summary>
    [JsonIgnore]
    public PartyMember You => Member(Origins.You) ?? Party[0];

    /// <summary>A party member by id, or null if they aren't in the party.</summary>
    /// <param name="id">Their origin id.</param>
    public PartyMember Member(string id)
    {
        foreach (PartyMember member in Party)
            if (member.Id == id) return member;
        return null;
    }

    /// <summary>Whether someone is in the party. Not if they're at camp or away.</summary>
    /// <param name="id">Their origin id.</param>
    public bool InParty(string id) => Member(id) is not null;

    /// <summary>A meter's value.</summary>
    /// <param name="id">The meter's id in Story.Meters.</param>
    public int Meter(string id) =>
        Meters.TryGetValue(id, out int value) ? value : Story.Meters.Get(id).Start;

    /// <summary>Sets a meter, clamped to its range.</summary>
    /// <param name="id">The meter.</param>
    /// <param name="value">The new value.</param>
    public void SetMeter(string id, int value)
    {
        MeterDefinition meter = Story.Meters.Get(id);
        Meters[id] = Math.Clamp(value, meter.Min, meter.Max);
    }

    /// <summary>The starting save for a new game: you and the Soul-Bound at the start of the opening zone, no playtime, and StartingPotions in the bag.</summary>
    /// <remarks>Only the leader is placed at the start. The room puts the rest behind them on load.</remarks>
    /// <param name="you">You, as made on the creation screen.</param>
    /// <param name="soulBound">The Soul-Bound, as made on the second creation pass.</param>
    public static SaveData NewGame(PartyMember you, PartyMember soulBound)
    {
        ZoneCatalog.TryResolve(ZoneCatalog.Opening, ZoneLoader.StartSpawn, out RoomDefinition room, out MapSpawn start);
        var game = new SaveData { ZoneId = ZoneCatalog.Opening, RoomId = room.Id, Party = new List<PartyMember> { you, soulBound } };
        game.LeaderMember.Feet = start.Feet;
        game.LeaderMember.Facing = start.Facing;
        game.Visited.Add(ZoneCatalog.Opening + "/" + room.Id);

        game.Bag.Add(ItemCatalog.HealingPotion, StartingPotions);
        return game;
    }
}
