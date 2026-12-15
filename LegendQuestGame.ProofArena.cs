using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Items;
using LegendQuest.Save;
using LegendQuest.Screens;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest;

/// <summary>
/// Fight stages of the proof run, each run alone when asked for by name: Arena (story fights from
/// the gulls to the sappers, plus field fights and two indoors), Boss (the Thornmother's three phases) and Classes
/// (seven classes as you in the Thornbridge raid, each using its skills).
/// </summary>
/// <remarks>
/// <para>
/// <c>--proof &lt;dir&gt; Arena</c> (or Boss, or Classes) starts at that stage instead of the menus.
/// Each bout is a fresh game set up the way the story has it at that fight: you, the Soul-Bound and
/// the companions who've joined by then, at LevelTable's level and the class rank earlier fights
/// give (ClassRanks.ExpectedRank, like the simulator), in the fight's room, where the story leaves
/// you, with the story flags up to then. The save is made as the fight starts, so the room starts
/// it on load like a mid-fight save. A field bout instead walks toward an aggressive enemy until it
/// attacks, or clicks a sleeping construct. Party AI fights for everyone (ExploreScreen.ProofArena
/// lists what each bout captures).
/// </para>
/// <para>
/// Pictures go in arena/, boss/, classes/, field/ and indoors/, frame sequences in seq/. A lost bout is
/// refought on the next seed, up to ArenaTries times, with a line on stderr each time. One that
/// runs past ArenaLongest frames is skipped with a line, so the run never hangs.
/// </para>
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>Env variable that, when set, keeps only bouts whose picture paths contain it ("field/", "sappers"), to rerun a few by themselves.</summary>
    private const string ArenaOnly = "LQ_ARENA_ONLY";

    /// <summary>Max tries per bout, and the longest a bout can run in drawn frames (three minutes).</summary>
    private const int ArenaTries = 3, ArenaLongest = 10800;

    /// <summary>One bout: the fight, the room and your position in it (canvas pixels, like the zone files), the fight whose party it borrows, what it captures, and optionally you as another class at a rank.</summary>
    private sealed record ArenaBout(string Fight, string Zone, string Room, Vector2 Feet, string PartyAs, ArenaPlan Plan, string[] Flags,
        ClassId? YouAs = null, int Rank = 0);

    /// <summary>The current stage's bouts, the current bout, its screen, how many tries so far, and its timer.</summary>
    private List<ArenaBout> _bouts;
    private int _bout = -1;
    private ExploreScreen _arenaScreen;
    private int _arenaTries;
    private int _arenaFrames;

    /// <summary>Starts the run at Arena, Boss or Classes when that part is asked for.</summary>
    private void BeginArenaProof()
    {
        if (ProofLast is ProofStage.Arena or ProofStage.Boss or ProofStage.Classes or ProofStage.Advanced or ProofStage.Trainers) _proofStage = ProofLast;
    }

    /// <summary>One frame of a fight stage: starts the next bout when the last is done, refights a lost one, and steps the current bout.</summary>
    private string ProofArena()
    {
        _bouts ??= Bouts(_proofStage).Where(each => Environment.GetEnvironmentVariable(ArenaOnly) is not string only || each.Plan.Prefix.Contains(only)).ToList();

        if (Find<GameOverScreen>() is not null)
        {
            Console.Error.WriteLine($"proof: {_bouts[_bout].Plan.Prefix} ({_bouts[_bout].Fight}) was lost on seed {ExploreScreen.ProofSeed}.");
            if (++_arenaTries < ArenaTries) StartBout();
            else
            {
                ClearScreens();
                NextBout($"lost {ArenaTries} times; going on without it");
            }
            return null;
        }

        if (_arenaScreen is null)
        {
            if (++_bout >= _bouts.Count)
            {
                ClearScreens();
                _proofStage = ProofStage.Done;
                return null;
            }
            _arenaTries = 0;
            StartBout();
            return null;
        }

        if (!_arenaScreen.IsActive && _arenaFrames == 0) return null;
        string shot = _arenaScreen.ArenaStep(_bouts[_bout].Plan);
        if (_arenaScreen.ArenaDone) NextBout(null);
        else if (++_arenaFrames > ArenaLongest) NextBout($"ran past {ArenaLongest} frames; going on without the rest of it");
        return shot;
    }

    /// <summary>Moves to the next bout, logging a line to stderr about this one if needed.</summary>
    private void NextBout(string why)
    {
        if (why is not null) Console.Error.WriteLine($"proof: {_bouts[_bout].Plan.Prefix} ({_bouts[_bout].Fight}) {why}.");
        _arenaScreen = null;
    }

    /// <summary>Removes every screen.</summary>
    private void ClearScreens()
    {
        foreach (GameScreen screen in _screenManager.GetScreens()) _screenManager.RemoveScreen(screen);
    }

    /// <summary>Starts the bout: removes every screen, makes a fresh game for it, and opens its room on the bout's seed.</summary>
    private void StartBout()
    {
        ClearScreens();
        ArenaBout bout = _bouts[_bout];
        ExploreScreen.ProofSeed = ProofCombatSeed + _arenaTries;
        _arenaScreen = new ExploreScreen(ArenaGame(bout));
        _arenaFrames = 0;
        _screenManager.AddScreen(_arenaScreen);
    }

    /// <summary>A fresh game for a bout: the story's party at that point at its level and rank, in the bout's room with the story flags, two potions in the bag, and the fight started if the save starts it.</summary>
    private static SaveData ArenaGame(ArenaBout bout)
    {
        List<PartyMember> party = BattleSimulator.Party(EncounterCatalog.Get(bout.PartyAs ?? bout.Fight), bout.YouAs);
        PartyMember you = party.First(each => each.Id == Origins.You);
        PartyMember soulBound = party.First(each => each.Id == Origins.SoulBound);
        you.Name = "Caleb";
        you.Look = new CharacterLook
        {
            Skin = 2, Face = 2, Eyes = 2, Hair = 2, HairColour = 3, Shirt = 1, Vest = 3, Legs = 1, LegsColour = 5, Cloak = 2, Portrait = "face-m03",
            BaseTint = 12, TrimTint = 5, HairPart = "hair-17", Extras = new Dictionary<string, string> { ["beard"] = "beard-01" },
        };
        soulBound.Name = "Linnet";
        soulBound.Look = new CharacterLook
        {
            Ancestry = Ancestry.Sylvan, Skin = 1, Face = 2, Eyes = 4, Hair = 4, HairColour = 4, Shirt = 2, Vest = 1, LegsColour = 2, Cloak = 3, Portrait = "face-f05",
            HairTint = 12, EyeTint = 8, BaseTint = 7, TrimTint = 17,
        };
        if (bout.Rank > 0) you.ClassPoints[you.Class] = ClassRanks.PointsFor(bout.Rank);

        var game = new SaveData
        {
            ZoneId = bout.Zone, RoomId = bout.Room, Party = party,
            Fight = bout.Plan.Start == ArenaStart.Saved ? bout.Fight : null,
        };
        game.LeaderMember.Feet = ZoneCatalog.Get(bout.Zone).Room(bout.Room).Place(bout.Feet);
        game.LeaderMember.Facing = Direction.Right;
        game.Visited.Add(bout.Zone + "/" + bout.Room);
        game.Flags.UnionWith(new[] { Prologue.Done, ExploreScreen.Arrived });
        game.Flags.UnionWith(bout.Flags);
        game.Bag.Add(ItemCatalog.HealingPotion, SaveData.StartingPotions);
        return game;
    }

    /// <summary>A stage's bouts, in order.</summary>
    private static List<ArenaBout> Bouts(ProofStage stage) => stage switch
    {
        ProofStage.Arena => new List<ArenaBout>
        {
            // Story fights, each in its own room with the party the story has by then. The gulls' melee is
            // captured from Grell's first Hook Pull to see how a crowd surrounds its targets, plus the raid's Hex.
            new("a1-c1-01-gulls", "docks", "harbourside", new Vector2(700, 770), null, new ArenaPlan { Prefix = "arena/gulls", FilmMove = "foe-hook-pull" }, Array.Empty<string>()),
            new("a1-c2-01-gloomfangs", "mirewood", "edge", new Vector2(1400, 760), null, new ArenaPlan { Prefix = "arena/gloomfangs" },
                new[] { Act1Chapter1.GullsBeaten }),
            new("a1-c3-02-raid", "thornbridge", "river-edge", new Vector2(620, 740), null,
                new ArenaPlan { Prefix = "arena/raid", FilmFoeSkills = new[] { "foe-hex" } },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.ThornmotherBeaten, Act1Chapter3.SuppliesDone }),
            // Kael's duel on his shelf, capturing his Smoke Bomb (from his second phase) and Cunning Disengage.
            new("a1-c4-02-kael", "old-crown-vault", "strongroom", new Vector2(2200, 740), null,
                new ArenaPlan { Prefix = "arena/kael", FilmFoeSkills = new[] { "foe-smoke-bomb", "foe-cunning-disengage" } },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.ThornmotherBeaten, Act1Chapter3.RaidBeaten }),
            new("a1-c4-02-sappers", "old-crown-vault", "strongroom", new Vector2(2200, 740), null, new ArenaPlan { Prefix = "arena/sappers" },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.ThornmotherBeaten, Act1Chapter3.RaidBeaten, Act1Chapter4.KaelTruce }),

            // Field fights: the Mirewood pack attacking the party on the path, back a minute after it's beaten,
            // and a sleeping construct in the vault that gets clicked.
            new("rnd-mirewood-gloomfangs", "mirewood", "deep", new Vector2(520, 770), "a1-c2-02-thornmother",
                new ArenaPlan { Prefix = "field/wolves", Start = ArenaStart.Walk, WaitForRespawn = true },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.EdgeDone }),
            new("rnd-vault-construct-1", "old-crown-vault", "entrance", new Vector2(1500, 730), "a1-c4-02-sappers",
                new ArenaPlan { Prefix = "field/construct", Start = ArenaStart.Click, ClickAt = "construct-1", SheetShot = true },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter3.RaidBeaten }),

            // Indoor fights, where people are drawn 1.5 times bigger (people = 1.5) on a smaller floor:
            // the whelps in the Flagon's cellar, and the warehouse Gulls with their second wave.
            new(SideQuests.WhelpsFight, "gilded-flagon", "cellar", new Vector2(300, 740), null, new ArenaPlan { Prefix = "indoors/cellar" },
                new[] { Townspeople.CellarHeard }),
            new(SideQuests.GullsFight, "warehouse", "inside", new Vector2(300, 770), null, new ArenaPlan { Prefix = "indoors/warehouse" },
                new[] { SideQuests.LedgerLead }),
        },

        // The Thornmother in her den with the Lodge's wardens on the edge (Tamsin was told), through all
        // three phases, capturing her Thorn Burst from its first telegraph.
        ProofStage.Boss => new List<ArenaBout>
        {
            new("a1-c2-02-thornmother", "mirewood-quarry", "floor", new Vector2(1700, 760), null,
                new ArenaPlan { Prefix = "boss/thornmother", FilmMove = "foe-thorn-burst" },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.LetterRead, EncounterCatalog.LodgeTold }),
        },

        // Seven classes as you in the Thornbridge raid (Act 1's longest fight, with the most targets and
        // Mira and the Watch with you), at rank 5 so the ultimate is on the bar. Each uses its four skills
        // as soon as they're ready. Captures the first two classes' ultimates and the skills with their own
        // moves (a guard, a breath, a shield rap), and reruns with nobody next to the leader if the first
        // run had someone there.
        ProofStage.Classes => new[] { ClassId.Fighter, ClassId.Wizard, ClassId.Cleric, ClassId.Paladin, ClassId.Hemomancer, ClassId.LodgeRanger, ClassId.Warlock }
            // LQ_CLASSES_ONLY=Fighter,Warlock runs only those (by ClassId name), to check a change quickly.
            .Where(cls => System.Environment.GetEnvironmentVariable("LQ_CLASSES_ONLY") is not string only
                || only.Split(',').Contains(cls.ToString(), System.StringComparer.OrdinalIgnoreCase))
            .Select((cls, i) => new ArenaBout("a1-c3-02-raid", "thornbridge", "river-edge", new Vector2(620, 740), null,
                new ArenaPlan
                {
                    Prefix = "classes/" + Rules.ClassCatalog.Get(cls).Code, PressSkills = true, FilmUltimate = i < 2 || cls == ClassId.Paladin,
                    FilmSkills = cls switch
                    {
                        ClassId.Fighter => new[] { "fighter-riposte", "fighter-second-wind" },
                        ClassId.Paladin => new[] { "paladin-raise-shield", "paladin-unbroken-oath" },
                        ClassId.Warlock => new[] { "warlock-armour-of-shadows", "warlock-hex" },
                        _ => Array.Empty<string>(),
                    },
                },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.ThornmotherBeaten, Act1Chapter3.SuppliesDone }, cls, 5))
            .ToList(),

        // The ten Act 1 advanced classes (10-classes.md section 3.1) in the same raid at rank 5, each using
        // its skills, with its ultimate captured.
        ProofStage.Advanced => new[]
            {
                ClassId.Watchblade, ClassId.Netcaster, ClassId.Deckhand, ClassId.LodgeRanger, ClassId.Battlemage,
                ClassId.Ashwalker, ClassId.Bulwark, ClassId.EmberMender, ClassId.Lanerunner, ClassId.Wayfarer,
            }
            .Select(cls => new ArenaBout("a1-c3-02-raid", "thornbridge", "river-edge", new Vector2(620, 740), null,
                new ArenaPlan
                {
                    Prefix = "advanced/" + Rules.ClassCatalog.Get(cls).Code, PressSkills = true,
                    FilmSkills = new[] { SkillCatalog.Kit(cls).Ultimate.Id },
                },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter2.GloomfangsBeaten, Act1Chapter2.ThornmotherBeaten, Act1Chapter3.SuppliesDone }, cls, 5))
            .ToList(),

        // The trainers: Hale on the Harbourside (learn Watchblade and fight its trial alone) and Tamsin in
        // the Lantern Market (learn Lodge Ranger). Each is switched to on the Classes page.
        ProofStage.Trainers => new List<ArenaBout>
        {
            new("trial-watch", "docks", "harbourside", new Vector2(900, 760), "a1-c4-02-sappers",
                new ArenaPlan { Prefix = "trainers/hale", Start = ArenaStart.Trainer, Trainer = "hale", FilmSkills = new[] { "watchblade-hold-the-line" } },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter1.GrellGone, Act1Chapter1.DocksDone, Act1Chapter3.ChapterDone }),
            new("a1-c4-02-sappers", "questeria", "lantern-market", new Vector2(600, 780), null,
                new ArenaPlan { Prefix = "trainers/tamsin", Start = ArenaStart.Trainer, Trainer = "tamsin" },
                new[] { Act1Chapter1.GullsBeaten, Act1Chapter1.DocksDone, Act1Chapter3.ChapterDone }),
        },

        _ => new List<ArenaBout>(),
    };
}
