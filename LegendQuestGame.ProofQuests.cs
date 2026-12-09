using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;
using LegendQuest.Screens;

namespace LegendQuest;

/// <summary>
/// Quests stage of the proof run, only run when asked for by name. Plays each side quest from hook
/// to ending, then shows the journal with all four in progress.
/// </summary>
/// <remarks>
/// <para>
/// <c>--proof &lt;dir&gt; Quests</c> starts here instead of the menus. Each quest is a fresh game set up
/// like the Arena's bouts (LegendQuestGame.ProofArena): the story's party for the fight it borrows,
/// at that fight's level, in the hook's room, with the story flags up to that point. It plays as
/// visits, one zone at a time, each a queue of beats (ExploreScreen.ProofQuests): the hook, the
/// journal, the middle and its fight (played by the party AI), and the ending. A visit that moves
/// to another zone ends there, and the next visit waits for that zone's screen.
/// </para>
/// <para>
/// Pictures go in quests/. A quest whose fight is lost is replayed on the next seed, up to
/// ArenaTries times. One that runs past ArenaLongest frames or waits too long for a zone is
/// skipped with a line on stderr, so the run never hangs.
/// </para>
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>Env variable that, when set, keeps only quests whose names contain it ("tollroad"), to rerun one by itself.</summary>
    private const string QuestOnly = "LQ_QUEST_ONLY";

    /// <summary>One quest run: its name (known to ExploreScreen.QuestBeats), start position, the fight whose party it borrows, story flags, and the zones it visits in order.</summary>
    private sealed record QuestRun(string Name, string Zone, string Room, Vector2 Feet, string PartyAs, string[] Flags, string[] Visits);

    /// <summary>The quests to play, the current quest and visit, that visit's screen and frame, tries so far, and its timer.</summary>
    private List<QuestRun> _questRuns;
    private int _questRun = -1;
    private int _questVisit;
    private ExploreScreen _questScreen;
    private int _questVisitFrame;
    private int _questTries;
    private int _questFrames;
    private bool _questStarted;

    /// <summary>One frame of the Quests stage.</summary>
    private string ProofQuests()
    {
        _questRuns ??= QuestRuns().FindAll(run => Environment.GetEnvironmentVariable(QuestOnly) is not string only || run.Name.Contains(only));

        if (Find<GameOverScreen>() is not null)
        {
            Console.Error.WriteLine($"proof: quest {_questRuns[_questRun].Name} lost its fight on seed {ExploreScreen.ProofSeed}.");
            if (++_questTries < ArenaTries) StartQuestRun();
            else EndQuestRun($"lost {ArenaTries} times; going on without it");
            return null;
        }

        if (!_questStarted)
        {
            if (++_questRun >= _questRuns.Count)
            {
                ClearScreens();
                _proofStage = ProofStage.Done;
                return null;
            }
            _questTries = 0;
            StartQuestRun();
            return null;
        }

        QuestRun run = _questRuns[_questRun];
        if (++_questFrames > ArenaLongest)
        {
            EndQuestRun($"ran past {ArenaLongest} frames, on visit {_questVisit + 1} of {run.Visits.Length}");
            return null;
        }

        if (_questScreen is null || _questScreen.IsExiting)
        {
            _questScreen = Find<ExploreScreen>(screen => screen.ZoneId == run.Visits[_questVisit]);
            _questVisitFrame = 0;
            if (_questScreen is null) return null;
        }

        if (!_questScreen.IsActive && _questVisitFrame == 0) return null;
        string shot = _questScreen.QuestStep(++_questVisitFrame, run.Name, _questVisit);
        if (_questScreen.QuestVisitDone)
        {
            _questScreen = null;
            if (++_questVisit >= run.Visits.Length) EndQuestRun(null);
        }
        return shot;
    }

    /// <summary>Starts a quest: removes every screen, makes a fresh game for it, and opens its first room.</summary>
    private void StartQuestRun()
    {
        ClearScreens();
        QuestRun run = _questRuns[_questRun];
        ExploreScreen.ProofSeed = ProofCombatSeed + _questTries;
        var bout = new ArenaBout(run.PartyAs, run.Zone, run.Room, run.Feet, null, new ArenaPlan { Prefix = "quests/" + run.Name, Start = ArenaStart.Walk }, run.Flags);
        SaveData game = ArenaGame(bout);
        game.Gold = 20;
        game.Items.Add("tomas-hook");
        _screenManager.AddScreen(new ExploreScreen(game));
        _questStarted = true;
        _questVisit = 0;
        _questScreen = null;
        _questFrames = 0;
    }

    /// <summary>Moves to the next quest, logging a line to stderr about this one if needed.</summary>
    private void EndQuestRun(string why)
    {
        if (why is not null) Console.Error.WriteLine($"proof: quest {_questRuns[_questRun].Name} {why}.");
        _questStarted = false;
        _questScreen = null;
    }

    /// <summary>The quests in README order, with the journal last.</summary>
    private static List<QuestRun> QuestRuns()
    {
        string[] chapterOne = { Act1Chapter1.GullsBeaten, Act1Chapter1.GrellGone, Act1Chapter1.DocksDone, Act1Chapter1.BoardRead };
        string[] chapterTwo = { Act1Chapter1.GullsBeaten, Act1Chapter1.GrellGone, Act1Chapter1.DocksDone, Act1Chapter1.BoardRead, Act1Chapter2.GloomfangsBeaten,
            Act1Chapter2.ThornmotherBeaten, Act1Chapter2.QuarryDone, Act1Chapter2.CampDone, Act1Chapter2.Paid };
        return new List<QuestRun>
        {
            // Maud on the pier, the mud by the posts, the harbor kid, then Maud again. You and the Soul-Bound in Chapter 1.
            new("widow", "docks", "pier", new Vector2(480, 790), "a1-c1-01-gulls", chapterOne, new[] { "docks" }),
            // Pip in the taproom, down the stairs to the whelps with Sera, and back up to Pip.
            new("cellar", "gilded-flagon", "taproom", new Vector2(520, 740), "a1-c2-02-thornmother", chapterTwo, new[] { "gilded-flagon" }),
            // Osric and Wren in the Lantern Market, the Gulls in the docks warehouse, then Osric again.
            new("ledger", "questeria", "lantern-market", new Vector2(1760, 800), "a1-c1-01-gulls", chapterOne, new[] { "questeria", "warehouse", "questeria" }),
            // Brisk at the city gate, the charcoal-burners at the fork with Sera and Mira, then Brisk and the carter.
            new("tollroad", "questeria", "festival-square", new Vector2(2300, 800), "a1-c3-02-raid", chapterTwo, new[] { "questeria", "road", "questeria" }),
            // The end of what's built: walk to the east gate after Chapter 4, play the caravan scene and see the end of act screen.
            // The scene reads what the player did, so this run has a player's choices too: the long run's (the crystal purified,
            // the crowd at Thornbridge, the Soul-Bound backed at court and left to answer Brannock), plus the warning about crowns
            // on the boat, which opens the scene's third answer.
            new("gate", "questeria", "thornbridge-gate", new Vector2(500, 760), "a1-c4-02-sappers",
                new List<string>(chapterTwo)
                {
                    Act1Chapter3.ChapterDone, Act1Chapter4.MessengerMet, Act1Chapter4.AudienceDone, Act1Chapter4.ChapterDone,
                    Act1Chapter2.CrystalPurified, Act1Chapter3.CrowdLoved, Act1Chapter4.BackedSbCourt, Act1Chapter4.BrannockWary, Prologue.SbWarned,
                }.ToArray(),
                new[] { "questeria" }),
            // The journal with one quest done, two in progress and one just started.
            new("journal", "questeria", "lantern-market", new Vector2(1760, 800), "a1-c1-01-gulls",
                new List<string>(chapterOne)
                {
                    Townspeople.WidowHeard, SideQuests.WidowSearched, SideQuests.WidowRing, SideQuests.WidowDone,
                    Townspeople.CellarHeard, Townspeople.LedgerHeard, SideQuests.LedgerLead, Townspeople.TollroadHeard,
                }.ToArray(), new[] { "questeria" }),
        };
    }
}
