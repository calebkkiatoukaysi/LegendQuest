using System;
using System.Collections.Generic;
using System.Linq;
using LegendQuest.Characters;
using LegendQuest.Dialogue;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Combat;

/// <summary>
/// Every fight in the story so far, by encounter id (Story/09-registry.md lists them).
/// </summary>
/// <remarks>
/// Foes already in a room are its npcs (Content/Zones) and walk from where they stand to their
/// slots. Everyone else appears in a slot on the foes' side (guard waves, the second raid, the
/// sapper chief). Slots use 11-combat.md §1's numbers: F(1)-F(4) is the foes' front row and
/// B(5)-B(8) the back. Allies follow §4.1: guests stand in the party's rows, supports help from
/// behind. Each fight is started by the conversation before it (DialogueEffect.Fight). Winning
/// sets its flag and plays the conversation after it (Then). None can be lost and continued;
/// a loss goes to game over.
///
/// In real time (11-combat.md §5.4 and §6.1) rounds become seconds. A support acts every 6 s from
/// its FromSeconds (or (FromRound - 1) × 6 s), a wave walks in from the room's edge at AtSeconds
/// (sooner if the field is clear), a guest joins at FromSeconds, and the guard wave lasts
/// EndsAfterSeconds. The turn-based screen still uses rounds.
/// </remarks>
public static partial class EncounterCatalog
{
    /// <summary>Kael stops the duel at this share of his HP (30%, per the story).</summary>
    private const float KaelYields = 0.3f;

    /// <summary>Rounds the den must be held while Sera draws the rot out of the crystal.</summary>
    private const int CrystalRounds = 5;

    /// <summary>The same in real time, in seconds (11-combat.md §6.1).</summary>
    private const int CrystalSeconds = 45;

    /// <summary>Companions who help before joining, by origin id.</summary>
    private const string Sera = "sera";
    private const string Mira = "mira";
    private const string Kael = "kael";

    /// <summary>Flag that brings the Lodge's wardens: Tamsin was told the Lodge sent you (A1-C2-01).</summary>
    public const string LodgeTold = "lodge-told";

    private static readonly EncounterDefinition[] Table =
    {
        // P-05: the tutorial. Three wraiths climb over the port rail: two in reach of the first swing and
        // one behind, so there's a front row to learn on and a back row to learn about. Odelle's crew
        // help from the rail with boat-hooks.
        new()
        {
            Id = "p-05-wraiths", Name = "Sea-wraiths", Kind = EncounterKind.Tutorial, Victory = Prologue.WraithsBeaten, Then = "p-05-wraiths-after",
            Foes = new[] { Npc("sea-wraith", "wraith-1", F(1)), Npc("sea-wraith", "wraith-2", F(2)), Npc("sea-wraith", "wraith-3", B(5)) },
            Supports = new[]
            {
                new EncounterSupport("odelle-crew", "Odelle's crew", "odelle",
                    new SupportAbility("A boat-hook: 2d6 to a wraith", SupportTarget.RandomFoe, Dice("2d6"), DamageType.Piercing)) { EverySeconds = 4 },
            },
        },

        // A1-C1-01: three thugs and Grell around Tomas on the docks. It's a nonlethal brawl with cudgels,
        // since Grell has to be on his knees begging afterward. Grell is in the front. Tomas throws his
        // net from 4 s, one Gull every 5 s for 4 s, because four on two was too hard for every class
        // but the Swordhand (Arcanist won 60%, Hexblade 54%).
        new()
        {
            Id = "a1-c1-01-gulls", Name = "The Red Gulls", Victory = Act1Chapter1.GullsBeaten, Then = "a1-c1-01-gulls-after", Nonlethal = true,
            Foes = new[]
            {
                Npc("red-gull-thug", "gull-1", F(2)), Npc("red-gull-thug", "gull-2", F(3)), Npc("red-gull-thug", "gull-3", F(4)),
                Npc("bosun-grell", "grell", F(1)),
            },
            Supports = new[]
            {
                new EncounterSupport("tomas", "Old Tomas", "tomas",
                    new SupportAbility("A net over one Gull: Restrained 4 s", SupportTarget.RandomFoe, DiceExpression.None, DamageType.Bludgeoning,
                        ConditionId.Restrained, 1) { ConditionMs = 4000 },
                    FromRound: 3) { FromSeconds = 4, EverySeconds = 5 },
            },
        },

        // A1-C2-01: the pack at the Mirewood's edge. Sera tracks the same pack and shoots from the
        // treeline from round 3. Her last arrow takes the last wolf, which is where the next scene starts.
        new()
        {
            Id = "a1-c2-01-gloomfangs", Name = "Gloomfang Wolves", Victory = Act1Chapter2.GloomfangsBeaten, Then = "a1-c2-01-gloomfangs-after",
            Foes = new[] { Npc("gloomfang", "wolf-1", F(1)), Npc("gloomfang", "wolf-2", F(2)), Npc("gloomfang", "wolf-3", F(3)), Npc("gloomfang", "wolf-4", F(4)) },
            Supports = new[]
            {
                new EncounterSupport("sera-treeline", "Sera, in the trees", Sera,
                    new SupportAbility("An arrow from the trees: 1d8 to a wolf", SupportTarget.RandomFoe, Dice("1d8"), DamageType.Piercing),
                    FromRound: 3) { FromSeconds = 8 },
            },
        },

        // A1-C2-02: the Thornmother in her den, taking two slots. If Tamsin was told the Lodge sent you,
        // the Lodge wardens shoot from the quarry lip. The crystal choice comes after; one option leads
        // to the guard wave.
        new()
        {
            Id = "a1-c2-02-thornmother", Name = "The Thornmother", Kind = EncounterKind.Boss, Music = Track.Boss,
            Victory = Act1Chapter2.ThornmotherBeaten, Then = "a1-c2-02-thornmother-after",
            Foes = new[] { Npc("thornmother", "thornmother", F(1)) },
            Supports = new[]
            {
                new EncounterSupport("lodge-wardens", "The Lodge's wardens", "tamsin",
                    new SupportAbility("Arrows from the quarry lip: 1d8 to the Thornmother", SupportTarget.Foe, Dice("1d8"), DamageType.Piercing,
                        Foe: "thornmother"),
                    When: LodgeTold),
            },
        },

        // A1-C2-02, the compromise: hold the den while Sera draws the rot out of the crystal. She sits
        // out at the crystal with her progress ring filling. The quarry's corrupted come down the passage
        // a few at a time (the pack, the courier's dead escort, then a straggler). Survive until she's done.
        new()
        {
            Id = "a1-c2-02-guard-wave", Name = "Guarding the Crystal", Victory = Act1Chapter2.CrystalGuarded, Then = "a1-c2-02-guard-wave-after",
            SitsOut = new[] { Sera }, EndsAfterRounds = CrystalRounds, EndsAfterSeconds = CrystalSeconds,
            Foes = new[] { Spawn("gloomfang", F(1)), Spawn("gloomfang", F(2)), Spawn("gloomfang", F(3)) },
            Waves = new[]
            {
                new EncounterWave(2, new[] { Spawn("hollowed-footman", F(4)) }, null) { AtSeconds = 12 },
                new EncounterWave(3, new[] { Spawn("gloomfang", F(1)) }, null) { AtSeconds = 24 },
            },
            Supports = new[] { new EncounterSupport("sera-crystal", "Sera, at the crystal", Sera, null, Progress: true) },
        },

        // A1-C3-02: the Hollowed come out of the treeline at Thornbridge, with more behind. Mira fights
        // from the back before she's joined. The Watch arrives late: Brisk and two guards from round 4.
        new()
        {
            Id = "a1-c3-02-raid", Name = "The Raid on Thornbridge", Victory = Act1Chapter3.RaidBeaten, Then = "a1-c3-02-raid-after",
            Foes = new[]
            {
                Npc("hollowed-footman", "hollowed-1", F(1)), Npc("hollowed-footman", "hollowed-2", F(2)), Npc("hollowed-footman", "hollowed-3", F(3)),
                Npc("hollowed-hexer", "hollowed-4", B(5)),
            },
            Waves = new[]
            {
                new EncounterWave(3, new[] { Spawn("hollowed-footman", F(4)), Spawn("hollowed-hexer", B(6)), Spawn("hollowed-footman", F(1)) },
                    "Where's the Watch?! Where's the king's army?!") { AtSeconds = 18 },
            },
            Guests = new[] { new EncounterGuest(Mira, Row.Back) },
            Supports = new[]
            {
                new EncounterSupport("thornbridge-watch", "Sergeant Brisk and the Watch", "brisk",
                    new SupportAbility("Watch crossbows: 1d6 to a raider", SupportTarget.RandomFoe, Dice("1d6"), DamageType.Piercing),
                    FromRound: 4) { FromSeconds = 12 },
            },
        },

        // A1-C4-02: Kael's duel on his shelf. Nobody dies and nobody helps. He calls it off when he's hurt
        // enough, which brings the sappers up through the floor right after the truce. His doubles (his
        // second phase) don't count: the fight ends when Kael himself yields.
        new()
        {
            Id = "a1-c4-02-kael", Name = "Kael", Kind = EncounterKind.MiniBoss, Victory = Act1Chapter4.KaelTruce, Then = "a1-c4-02-kael-after",
            YieldsAt = KaelYields, Nonlethal = true, EndsAtFoe = Kael, EndsAtHealthShare = KaelYields,
            Foes = new[] { Npc("kael-duel", "kael", F(1)) },
        },

        // A1-C4-02, after the truce: the sappers come up through the floor with their chief behind them,
        // two more follow at 16 s, and Kael fights with you.
        new()
        {
            Id = "a1-c4-02-sappers", Name = "The Sappers", LootTable = "old-crown-vault", Victory = Act1Chapter4.SappersBeaten, Then = "a1-c4-02-sappers-after",
            Foes = new[]
            {
                Npc("hollowed-sapper", "sapper-1", F(1)), Npc("hollowed-sapper", "sapper-2", F(2)), Npc("hollowed-sapper", "sapper-3", F(3)),
                Spawn("sapper-chief", B(5)),
            },
            Waves = new[]
            {
                new EncounterWave(2, new[] { Spawn("hollowed-sapper", F(1)), Spawn("hollowed-sapper", F(2)) }, "More of them, up through the floor!") { AtSeconds = 16 },
            },
            Guests = new[] { new EncounterGuest(Kael) },
        },

        // Side quests (SideQuests), all open from Act 1 chapter 1 and tuned for it. SQ-Cellar: the whelps
        // in the Flagon's cellar, three, or two if the lamp drove one off down the culvert (it comes back
        // at 12 s, so the lamp buys a head start). SQ-Ledger: two Red Gulls guarding the warehouse clerk,
        // a brawl like the harbor one, and a bruiser and another thug out of the back at 8 s.
        // SQ-Tollroad: Hob and his charcoal-burners at the fork, who yield instead of dying.
        new()
        {
            Id = SideQuests.WhelpsFight, Name = "Black-eyed Whelps", Victory = SideQuests.CellarCleared, Then = "sq-cellar-whelps-after", ExpectedLevel = 1,
            Foes = new[] { Npc("black-eyed-whelp", "whelp-1", F(1)), Npc("black-eyed-whelp", "whelp-2", F(2)), Npc("black-eyed-whelp", "whelp-3", F(3)) },
        },
        new()
        {
            Id = SideQuests.FewWhelpsFight, Name = "Black-eyed Whelps", Victory = SideQuests.CellarCleared, Then = "sq-cellar-whelps-after", ExpectedLevel = 1,
            Foes = new[] { Npc("black-eyed-whelp", "whelp-1", F(1)), Npc("black-eyed-whelp", "whelp-2", F(2)) },
            Waves = new[] { new EncounterWave(2, new[] { Spawn("black-eyed-whelp", F(3)) }, "The third one's back up the culvert!") { AtSeconds = 12 } },
        },
        new()
        {
            Id = SideQuests.GullsFight, Name = "The Warehouse Gulls", Victory = SideQuests.LedgerGullsBeaten, Then = "sq-ledger-gulls-after", Nonlethal = true, ExpectedLevel = 1,
            Foes = new[] { Npc("red-gull-thug", "ledger-gull-1", F(1)), Npc("red-gull-thug", "ledger-gull-2", F(2)) },
            Waves = new[]
            {
                new EncounterWave(2, new[] { Spawn("red-gull-bruiser", F(3)), Spawn("red-gull-thug", F(4)) }, "More Gulls, out from behind the crates!") { AtSeconds = 8 },
            },
        },
        new()
        {
            Id = SideQuests.BanditsFight, Name = "The Tollroad Bandits", Victory = SideQuests.TollroadBeaten, Then = "sq-tollroad-bandits-after", Nonlethal = true, ExpectedLevel = 1,
            Foes = new[] { Npc("highwayman-hob", "hob", F(1)), Npc("highwayman", "toll-1", F(2)), Npc("highwayman", "toll-2", F(3)) },
        },
        // Watchblade trial (10-classes.md §4.3): two of Hale's sergeants, fought alone at rank 1,
        // nonlethal. It's on the Harbourside since the Watch House isn't built. Losing gets a line from
        // Hale and another try, not game over.
        new()
        {
            Id = "trial-watch", Name = "Two Rounds with the Watch", Kind = EncounterKind.Trial, Victory = "trial-watch-done", Then = "trial-watch-after",
            Lost = "trial-watch-lost", Nonlethal = true, Alone = true, ExpectedLevel = 3,
            Foes = new[] { Spawn("sergeant-brisk", F(1)), Spawn("watch-sergeant", F(2)) },
        },
    };

    private static readonly Dictionary<string, EncounterDefinition> ById = new();

    /// <summary>Builds the lookup and checks every encounter.</summary>
    /// <remarks>Throws on purpose, so a fight with a missing foe or guest, or one that can't start, shows up at launch. Support figures are checked later in ValidateAfterZones.</remarks>
    static EncounterCatalog()
    {
        foreach (EncounterDefinition row in Table.Concat(FieldTable))
        {
            Check(row);
            if (!ById.TryAdd(row.Id, row)) throw new InvalidOperationException($"Two encounters are called {row.Id}.");
        }
    }

    /// <summary>Every encounter, in story order.</summary>
    public static IEnumerable<EncounterDefinition> All => Table;

    /// <summary>True if an encounter with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>One encounter. The id must exist.</summary>
    public static EncounterDefinition Get(string id) => ById[id];

    /// <summary>True if a fight has a foe with this npc id or EnemyCatalog id, at the start or in any wave.</summary>
    public static bool HasFoe(EncounterDefinition encounter, string foe)
    {
        foreach (EncounterFoe each in encounter.Foes)
            if (each.Npc == foe || each.Enemy == foe) return true;
        foreach (EncounterWave wave in encounter.Waves)
            foreach (EncounterFoe each in wave.Foes)
                if (each.Enemy == foe) return true;
        return false;
    }

    /// <summary>Every room a built fight happens in: rooms where all of a fight's map foes stand together, once each, in zone order.</summary>
    /// <remarks>Call after ZoneCatalog.LoadAll. A fight with no map foes happens where its scene plays, and so far each of those follows a fight in the same room, so the room is already listed.</remarks>
    public static IReadOnlyList<RoomDefinition> FightRooms()
    {
        var rooms = new List<RoomDefinition>();
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            foreach (RoomDefinition room in zone.Rooms)
            {
                var here = new HashSet<string>();
                foreach (MapNpc npc in room.Npcs) here.Add(npc.Id);

                bool hosts = false;
                foreach (EncounterDefinition row in Table)
                {
                    bool all = true, any = false;
                    foreach (EncounterFoe foe in row.Foes)
                    {
                        if (foe.Npc is null) continue;
                        any = true;
                        all &= here.Contains(foe.Npc);
                    }
                    hosts |= any && all;
                }
                if (hosts) rooms.Add(room);
            }
        }
        return rooms;
    }

    /// <summary>Checks every support figure exists: a zone npc (by id or cast id), a cast member, an origin, an enemy, a creature or a townsfolk sheet.</summary>
    /// <remarks>Throws on purpose. Call after ZoneCatalog.LoadAll, since a support figure is often someone already in the room (Odelle, Tomas, Brisk).</remarks>
    public static void ValidateAfterZones()
    {
        var people = new HashSet<string>();
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            foreach (RoomDefinition room in zone.Rooms)
            {
                foreach (MapNpc npc in room.Npcs)
                {
                    people.Add(npc.Id);
                    if (npc.Cast is not null) people.Add(npc.Cast);
                }
            }
        }

        foreach (EncounterDefinition row in Table)
        {
            foreach (EncounterSupport support in row.Supports)
            {
                string figure = support.Figure;
                bool drawn = people.Contains(figure) || Cast.Get(figure) is not null || Origins.Exists(figure) || EnemyCatalog.Exists(figure)
                    || Creatures.Get(figure) is not null || Townsfolk.Contains(figure);
                if (!drawn)
                    throw new InvalidOperationException($"Encounter {row.Id}'s support {support.Id} is drawn as {figure}, who isn't anyone a zone puts down, one of the cast, an origin, an enemy, a creature or a townsfolk sheet.");
            }
        }
    }

    /// <summary>A foe that's already a room npc and walks to its slot.</summary>
    private static EncounterFoe Npc(string enemy, string npc, Slot slot) => new(enemy, npc, slot);

    /// <summary>A foe that appears in its slot.</summary>
    private static EncounterFoe Spawn(string enemy, Slot slot) => new(enemy, null, slot);

    /// <summary>A slot in the foes' front row, 1 to 4 from the left.</summary>
    private static Slot F(int number) =>
        number is >= 1 and <= Slot.FoeLanes ? Slot.Of(Side.Foes, number) : throw new ArgumentOutOfRangeException(nameof(number), number, "The foes' front row is 1 to 4.");

    /// <summary>A slot in the foes' back row, 5 to 8 from the left.</summary>
    private static Slot B(int number) =>
        number is > Slot.FoeLanes and <= 2 * Slot.FoeLanes ? Slot.Of(Side.Foes, number) : throw new ArgumentOutOfRangeException(nameof(number), number, "The foes' back row is 5 to 8.");

    /// <summary>Parses a support's dice.</summary>
    private static DiceExpression Dice(string text) => DiceExpression.Parse(text);

    /// <summary>Checks one encounter and throws with the problem if it can't be fought.</summary>
    private static void Check(EncounterDefinition row)
    {
        string name = $"Encounter {row.Id}";
        if (string.IsNullOrWhiteSpace(row.Name)) throw new InvalidOperationException($"{name} has no name.");
        if (row.Foes.Count == 0) throw new InvalidOperationException($"{name} has nobody to fight.");
        if (!Enum.IsDefined(row.Kind)) throw new InvalidOperationException($"{name} is a kind of fight that isn't an EncounterKind.");
        if (!Enum.IsDefined(row.Music)) throw new InvalidOperationException($"{name} plays a song that isn't a Track.");
        if (row.LootTable is not null && !LootTableCatalog.Exists(row.LootTable))
            throw new InvalidOperationException($"{name} is won with loot table {row.LootTable}, which isn't in LootTableCatalog.");
        if (row.YieldsAt is < 0f or >= 1f) throw new InvalidOperationException($"{name} has foes yielding at {row.YieldsAt:P0} of their hit points.");
        if (row.Then is not null && DialogueCatalog.Get(row.Then) is null) throw new InvalidOperationException($"{name} goes on to conversation {row.Then}, which isn't in DialogueCatalog.");
        if (row.Lost is not null && DialogueCatalog.Get(row.Lost) is null) throw new InvalidOperationException($"{name} is lost into conversation {row.Lost}, which isn't in DialogueCatalog.");

        if (row.FreezeZones.Count > 0) throw new InvalidOperationException($"{name} has freeze zones, which come with M7/M8.");
        if (row.Rooms.Count > 0) throw new InvalidOperationException($"{name} goes across rooms, which comes with M7/M8.");
        foreach (EncounterWave wave in row.Waves)
            if (wave.Interlude is not null) throw new InvalidOperationException($"{name}'s wave on round {wave.Round} has an interlude, {wave.Interlude}, which comes with M7/M8.");

        CheckEnding(name, row);
        CheckFoes(name, row);
        CheckGuests(name, row);
        CheckSupports(name, row);

        foreach (string member in row.SitsOut)
        {
            if (!Origins.Exists(member)) throw new InvalidOperationException($"{name} sits out {member}, who isn't an origin.");
            if (member is Origins.You or Origins.SoulBound) throw new InvalidOperationException($"{name} sits out {member}, and the two of you never sit a fight out.");
        }
    }

    /// <summary>Checks the ending and tuned level: sensible rounds and health share, the watched foe is in the fight, and the level is in the table.</summary>
    private static void CheckEnding(string name, EncounterDefinition row)
    {
        if (row.EndsAfterRounds < 0) throw new InvalidOperationException($"{name} ends after {row.EndsAfterRounds} rounds.");
        if (row.EndsAfterSeconds < 0) throw new InvalidOperationException($"{name} ends after {row.EndsAfterSeconds} seconds.");
        int second = 0;
        foreach (EncounterWave wave in row.Waves)
        {
            if (wave.ArrivesAtSeconds < second) throw new InvalidOperationException($"{name}'s waves arrive out of order in real time ({wave.ArrivesAtSeconds} s).");
            second = wave.ArrivesAtSeconds;
        }
        foreach (EncounterSupport support in row.Supports)
            if (support.EverySeconds < 1 || support.StartsAtSeconds < 0)
                throw new InvalidOperationException($"{name}'s support {support.Id} acts every {support.EverySeconds} s from {support.StartsAtSeconds} s.");
        if (row.EndsAtHealthShare is < 0f or >= 1f) throw new InvalidOperationException($"{name} ends at {row.EndsAtHealthShare:P0} of a foe's hit points.");
        if (row.EndsAtFoe is not null && row.EndsAtHealthShare <= 0f)
            throw new InvalidOperationException($"{name} ends on {row.EndsAtFoe}, with no EndsAtHealthShare to end at.");
        if (row.EndsAtFoe is not null && !HasFoe(row, row.EndsAtFoe))
            throw new InvalidOperationException($"{name} ends at a share of {row.EndsAtFoe}'s hit points, who isn't one of its foes.");

        if (row.ExpectedLevel is < 0 or > LevelTable.MaxLevel)
            throw new InvalidOperationException($"{name} expects the party at level {row.ExpectedLevel}, past the 1 to {LevelTable.MaxLevel} there are.");
        LevelTable.Expected(row);
    }

    /// <summary>Checks the foes: stat blocks and slots on the foes' side, no overlapping slots (big foes take two), and waves from round 2 in order with no map npcs.</summary>
    /// <remarks>Wave slots are only checked against each other. Someone may already be standing in one when the wave comes; the newcomer then takes the nearest free slot.</remarks>
    private static void CheckFoes(string name, EncounterDefinition row)
    {
        var npcs = new HashSet<string>();
        foreach (EncounterFoe foe in row.Foes)
        {
            CheckFoe(name, foe);
            if (foe.Npc is not null && !npcs.Add(foe.Npc)) throw new InvalidOperationException($"{name} has npc {foe.Npc} in it twice.");
        }
        CheckSlots(name, row.Foes);

        int round = 1;
        foreach (EncounterWave wave in row.Waves)
        {
            if (wave.Round <= round) throw new InvalidOperationException($"{name} has a wave on round {wave.Round}: waves come from round 2, in order.");
            if (wave.Foes.Count == 0) throw new InvalidOperationException($"{name} has an empty wave on round {wave.Round}.");
            foreach (EncounterFoe foe in wave.Foes)
            {
                CheckFoe(name, foe);
                if (foe.Npc is not null) throw new InvalidOperationException($"{name}'s wave on round {wave.Round} names npc {foe.Npc}: a wave's foes turn up in their slots.");
            }
            CheckSlots($"{name}'s wave on round {wave.Round}", wave.Foes);
            round = wave.Round;
        }
    }

    /// <summary>Checks one foe line: the stat block exists and the slot is one of the foes' eight.</summary>
    private static void CheckFoe(string name, EncounterFoe foe)
    {
        if (!EnemyCatalog.Exists(foe.Enemy)) throw new InvalidOperationException($"{name} has a {foe.Enemy}, which isn't in EnemyCatalog.");
        if (foe.Slot.Side != Side.Foes) throw new InvalidOperationException($"{name}'s {foe.Enemy} stands on the party's side.");
        if (!Enum.IsDefined(foe.Slot.Row) || foe.Slot.Lane < 0 || foe.Slot.Lane >= Slot.FoeLanes)
            throw new InvalidOperationException($"{name}'s {foe.Enemy} stands in a slot the foes haven't got (row {foe.Slot.Row}, lane {foe.Slot.Lane}).");
    }

    /// <summary>Checks foes standing together don't overlap, and a big foe's second slot exists.</summary>
    private static void CheckSlots(string name, IReadOnlyList<EncounterFoe> foes)
    {
        var taken = new Dictionary<Slot, string>();
        foreach (EncounterFoe foe in foes)
        {
            bool big = EnemyCatalog.Get(foe.Enemy).Big;
            if (big && foe.Slot.Lane + 1 >= Slot.FoeLanes)
                throw new InvalidOperationException($"{name}'s {foe.Enemy} is big and stands in slot {foe.Slot.Number}, the end of its row, with no slot beside it to take.");

            for (int lane = foe.Slot.Lane; lane <= foe.Slot.Lane + (big ? 1 : 0); lane++)
            {
                var slot = foe.Slot with { Lane = lane };
                if (!taken.TryAdd(slot, foe.Npc ?? foe.Enemy))
                    throw new InvalidOperationException($"{name} has {foe.Npc ?? foe.Enemy} and {taken[slot]} both in slot {slot.Number}.");
            }
        }
    }

    /// <summary>Checks the guests: each is an origin or enemy, not the hero or Soul-Bound, listed once, with a row, from round 1 on.</summary>
    private static void CheckGuests(string name, EncounterDefinition row)
    {
        var guests = new HashSet<string>();
        foreach (EncounterGuest guest in row.Guests)
        {
            if (guest is null) throw new InvalidOperationException($"{name} has a guest that's nobody.");
            if (!Origins.Exists(guest.Id) && !EnemyCatalog.Exists(guest.Id)) throw new InvalidOperationException($"{name}'s guest {guest.Id} is neither an origin nor an enemy.");
            if (guest.Id is Origins.You or Origins.SoulBound) throw new InvalidOperationException($"{name} has {guest.Id} as a guest, who's always in the party.");
            if (!guests.Add(guest.Id)) throw new InvalidOperationException($"{name} has {guest.Id} as a guest twice.");
            if (!Enum.IsDefined(guest.Row)) throw new InvalidOperationException($"{name}'s guest {guest.Id} would rather a row that isn't one.");
            if (guest.FromRound < 1) throw new InvalidOperationException($"{name}'s guest {guest.Id} joins on round {guest.FromRound}.");
            if (guest.When is not null && string.IsNullOrWhiteSpace(guest.When)) throw new InvalidOperationException($"{name}'s guest {guest.Id} comes on a blank flag.");
        }
    }

    /// <summary>Checks the supports: unique ids, a name, sensible rounds, an ability that affects someone present, and a timed ending if it shows a progress ring.</summary>
    private static void CheckSupports(string name, EncounterDefinition row)
    {
        var ids = new HashSet<string>();
        foreach (EncounterSupport support in row.Supports)
        {
            string who = $"{name}'s support {support?.Id}";
            if (support is null || string.IsNullOrWhiteSpace(support.Id)) throw new InvalidOperationException($"{name} has a support with no id.");
            if (!ids.Add(support.Id)) throw new InvalidOperationException($"{name} has two supports called {support.Id}.");
            if (string.IsNullOrWhiteSpace(support.Name)) throw new InvalidOperationException($"{who} has no name for the turn order.");
            if (string.IsNullOrWhiteSpace(support.Figure)) throw new InvalidOperationException($"{who} has nobody drawn for it.");
            if (support.FromRound < 1) throw new InvalidOperationException($"{who} acts from round {support.FromRound}.");
            if (support.UntilRound != 0 && support.UntilRound < support.FromRound)
                throw new InvalidOperationException($"{who} acts from round {support.FromRound} until round {support.UntilRound}.");
            if (support.When is not null && string.IsNullOrWhiteSpace(support.When)) throw new InvalidOperationException($"{who} comes on a blank flag.");
            if (support.Progress && row.EndsAfterRounds == 0) throw new InvalidOperationException($"{who} shows a progress ring, and the fight doesn't end after so many rounds.");
            if (support.Ability is SupportAbility ability) CheckAbility(who, row, ability);
        }
    }

    /// <summary>Checks a support's ability: banner text, a target, and damage or a condition.</summary>
    private static void CheckAbility(string who, EncounterDefinition row, SupportAbility ability)
    {
        if (string.IsNullOrWhiteSpace(ability.Text)) throw new InvalidOperationException($"{who} has no words for its banner.");
        if (!Enum.IsDefined(ability.Target) || ability.Target == SupportTarget.None)
            throw new InvalidOperationException($"{who}'s ability lands on nobody; a support that does nothing has no ability.");
        if (!Enum.IsDefined(ability.Type)) throw new InvalidOperationException($"{who} does a kind of damage that isn't a DamageType.");
        if (ability.Damage.IsNone && ability.Condition is null) throw new InvalidOperationException($"{who}'s ability does neither damage nor a condition.");
        if (ability.Condition is ConditionId condition && (!Enum.IsDefined(condition) || ability.Turns < 1))
            throw new InvalidOperationException($"{who} puts on {condition} for {ability.Turns} turns.");
        if (ability.Condition is null && ability.Turns != 0) throw new InvalidOperationException($"{who} lasts {ability.Turns} turns with no condition to last.");
        if ((ability.Target == SupportTarget.Foe) != (ability.Foe is not null))
            throw new InvalidOperationException($"{who} needs a Foe if and only if it's aimed at one foe.");
        if (ability.Foe is not null && !HasFoe(row, ability.Foe)) throw new InvalidOperationException($"{who} is aimed at {ability.Foe}, who isn't one of the fight's foes.");
    }
}
