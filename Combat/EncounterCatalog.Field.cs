using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.World;

namespace LegendQuest.Combat;

/// <summary>
/// A field: foes that stay in a wild room after the story passes it. Click one to fight, or
/// aggressive ones come at you. It refills a minute after it's won, or when you re-enter the room
/// (Story/11-combat.md §2.1).
/// </summary>
/// <param name="Encounter">The fight's EncounterCatalog id. A Random fight whose foes are all npcs in this room.</param>
/// <param name="Zone">The zone the room is in.</param>
/// <param name="Room">The room.</param>
/// <param name="Aggressive">True if the foes start the fight when you get within EncounterCatalog.AggroReach. Otherwise they wait to be clicked.</param>
/// <param name="Presence">When they're there (e.g. once the story fight that cleared the way is won).</param>
/// <param name="Foes">Who stands where.</param>
public sealed record FieldGround(string Encounter, string Zone, string Room, bool Aggressive, MapPresence Presence, IReadOnlyList<FieldFoe> Foes);

/// <summary>One foe in a field: its npc id and where it stands, or null if the zone file already places it.</summary>
/// <param name="Npc">Their npc id, as named in the encounter's foe line.</param>
/// <param name="At">Where their feet go in zone canvas pixels (a room is 900 tall), facing left. Null if the zone file places them.</param>
public sealed record FieldFoe(string Npc, Vector2? At = null);

/// <summary>
/// Field fights: foes that stay in a wild room after its story fight, so the player can fight them
/// again for XP and class points (Story/08-random-encounters.md §3 says what goes where;
/// Story/12-rooms.md §7 says how they stand).
/// </summary>
/// <remarks>
/// <para>
/// Each is a normal EncounterKind.Random fight (Check applies the same rules), worth random fight
/// XP and 15 CP, with the foes' own loot. Its foes are room npcs: either already in the zone file
/// (the vault's sleeping constructs) or placed by FieldGround. Zone files are written by
/// tools/rooms, never by hand. ExploreScreen.Field handles the red names, click to fight, aggro
/// and refilling.
/// </para>
/// <para>
/// None of them are part of the story: the Mirewood pack after the first pack scene, the leftover
/// raiders at Thornbridge's river after the chapter, and the vault's constructs (asleep until woken,
/// as the vault banter says). They aren't in All, so the story order, the simulator's "all" and
/// expected ranks only count story fights. Field lists them.
/// </para>
/// </remarks>
public static partial class EncounterCatalog
{
    /// <summary>Seconds before a won field refills while you're still in the room. Leaving and coming back refills it at once.</summary>
    public const float FieldRespawnSeconds = 60f;

    /// <summary>How close you can get to an aggressive field foe before it attacks, in world pixels (11-combat.md §2.1).</summary>
    public const float AggroReach = 120f;

    /// <summary>The field fights, in story order of their rooms.</summary>
    private static readonly EncounterDefinition[] FieldTable =
    {
        // Mirewood, after the scene at its edge (A1-C2-01): three more gloomfangs. They attack anyone on the path.
        new()
        {
            Id = "rnd-mirewood-gloomfangs", Name = "Gloomfangs in the Deep", Kind = EncounterKind.Random, ExpectedLevel = 2,
            Foes = new[] { Npc("gloomfang", "field-wolf-1", F(1)), Npc("gloomfang", "field-wolf-2", F(2)), Npc("gloomfang", "field-wolf-3", F(3)) },
        },

        // Thornbridge's river, once Chapter 4 starts (Elara's summons, A1-C4-01), not right after the
        // raid: two Hollowed who missed the raid. They attack anyone on the bank.
        new()
        {
            Id = "rnd-thornbridge-hollowed", Name = "Stragglers of the Raid", Kind = EncounterKind.Random, ExpectedLevel = 2,
            Foes = new[] { Npc("hollowed-footman", "field-hollowed-1", F(1)), Npc("hollowed-footman", "field-hollowed-2", F(2)) },
        },

        // The vault's four constructs, two by the stair and two in the halls. Each sleeps until woken
        // and is its own fight.
        Construct(1), Construct(2), Construct(3), Construct(4),
    };

    /// <summary>Where each field's foes stand and when they're there.</summary>
    private static readonly FieldGround[] Grounds =
    {
        new("rnd-mirewood-gloomfangs", "mirewood", "deep", true, new MapPresence(Act1Chapter2.EdgeDone, null),
            new[] { new FieldFoe("field-wolf-1", new Vector2(1160, 726)), new FieldFoe("field-wolf-2", new Vector2(1340, 806)), new FieldFoe("field-wolf-3", new Vector2(1540, 742)) }),
        new("rnd-thornbridge-hollowed", "thornbridge", "river-edge", true, new MapPresence(Act1Chapter4.SummonsDone, null),
            new[] { new FieldFoe("field-hollowed-1", new Vector2(1120, 712)), new FieldFoe("field-hollowed-2", new Vector2(1260, 790)) }),
        new("rnd-vault-construct-1", "old-crown-vault", "entrance", false, MapPresence.Always, new[] { new FieldFoe("construct-1") }),
        new("rnd-vault-construct-2", "old-crown-vault", "entrance", false, MapPresence.Always, new[] { new FieldFoe("construct-2") }),
        new("rnd-vault-construct-3", "old-crown-vault", "halls", false, MapPresence.Always, new[] { new FieldFoe("construct-3") }),
        new("rnd-vault-construct-4", "old-crown-vault", "halls", false, MapPresence.Always, new[] { new FieldFoe("construct-4") }),
    };

    /// <summary>A vault construct, by its number in the zone file.</summary>
    private static EncounterDefinition Construct(int number) => new()
    {
        Id = $"rnd-vault-construct-{number}", Name = "A Vault Construct", Kind = EncounterKind.Random, ExpectedLevel = 3,
        Foes = new[] { Npc("vault-construct", $"construct-{number}", F(1)) },
    };

    /// <summary>The fields in a room, whether or not they're active right now.</summary>
    public static IEnumerable<FieldGround> GroundsIn(string zone, string room) => Grounds.Where(each => each.Zone == zone && each.Room == room);

    /// <summary>The field a room's foe npc belongs to, or null if none.</summary>
    public static FieldGround GroundOf(string zone, string room, string npc) =>
        Grounds.FirstOrDefault(each => each.Zone == zone && each.Room == room && each.Foes.Any(foe => foe.Npc == npc));

    /// <summary>Every room with a field, for BattleFloor.Check.</summary>
    /// <remarks>Call after ZoneCatalog.LoadAll.</remarks>
    public static IEnumerable<RoomDefinition> FieldRooms() => Grounds.Select(each => ZoneCatalog.Get(each.Zone).Room(each.Room)).Distinct();

    /// <summary>
    /// Checks every field against the zones: its fight is a Random one in the table, its room exists,
    /// placed foes aren't already in the room (and stand on its floor), unplaced ones are, and its
    /// foes match its fight's exactly.
    /// </summary>
    /// <remarks>Throws on purpose. Call after ZoneCatalog.LoadAll.</remarks>
    public static void ValidateField()
    {
        var seen = new HashSet<string>();
        foreach (FieldGround ground in Grounds)
        {
            string name = $"Field {ground.Encounter} in {ground.Zone}/{ground.Room}";
            if (!seen.Add(ground.Encounter)) throw new InvalidOperationException($"{name} is laid out twice.");
            if (!ById.TryGetValue(ground.Encounter, out EncounterDefinition fight) || fight.Kind != EncounterKind.Random || !FieldTable.Contains(fight))
                throw new InvalidOperationException($"{name} has no Random fight of that id in the field table.");
            if (fight.Waves.Count > 0 || fight.Guests.Count > 0 || fight.Supports.Count > 0 || fight.Victory is not null || fight.Then is not null)
                throw new InvalidOperationException($"{name}: a field is its foes alone, with nothing to set or say after.");

            RoomDefinition room = ZoneCatalog.Get(ground.Zone)?.Room(ground.Room)
                ?? throw new InvalidOperationException($"{name}: there's no such room.");
            var npcs = new HashSet<string>(fight.Foes.Select(foe => foe.Npc));
            if (fight.Foes.Any(foe => foe.Npc is null) || !npcs.SetEquals(ground.Foes.Select(foe => foe.Npc)))
                throw new InvalidOperationException($"{name}: its foes have to be its fight's npcs, each once.");

            foreach (FieldFoe foe in ground.Foes)
            {
                bool there = room.Npcs.Any(npc => npc.Id == foe.Npc);
                if (foe.At is null && !there) throw new InvalidOperationException($"{name}: {foe.Npc} isn't in the room's zone file, and the field doesn't put them down.");
                if (foe.At is Vector2 at)
                {
                    if (there) throw new InvalidOperationException($"{name}: {foe.Npc} is in the zone file already, and the field puts them down again.");
                    if (!room.OnFloor(at / ZoneCatalog.RoomScale)) throw new InvalidOperationException($"{name}: {foe.Npc} stands off the room's floor at {at}.");
                }
            }
        }
    }
}
