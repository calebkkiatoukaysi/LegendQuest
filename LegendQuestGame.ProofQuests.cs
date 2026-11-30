using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;
using LegendQuest.Screens;

namespace LegendQuest;

/// <summary>
/// The proof run's Quests stage, asked for by name and run on its own: each side quest played from
/// its hook to its ending, then the journal with all four of them under way.
/// </summary>
/// <remarks>
/// <para>
/// <c>--proof &lt;dir&gt; Quests</c> starts here rather than at the menus. Each quest is a fresh game
/// made the way the Arena's bouts are (LegendQuestGame.ProofArena): the party the story has by the
/// fight it borrows, at that fight's level, standing in the room the quest's hook is in, with the
/// story's flags up to then. It's played as visits, one zone at a time, each a queue of beats
/// (ExploreScreen.ProofQuests): talking to the hook, the journal over the room, the middle and its
/// fight (fought by the party's AI, like every fight in the run), and the ending. A visit that goes
/// to another zone ends there, and the next visit waits for that zone's screen.
/// </para>
/// <para>
/// The shots go in quests/. A quest whose fight is lost is played again from its start on the next
/// seed, at most ArenaTries times; one that runs past ArenaLongest frames, or waits too long for a
/// zone, is given up on with a line on the error stream, so the run never hangs.
/// </para>
/// </remarks>
public partial class LegendQuestGame
{
    /// <summary>An environment variable that, when it's set, keeps only the quests whose names have it in them ("tollroad"), to look at one again without the rest.</summary>
    private const string QuestOnly = "LQ_QUEST_ONLY";

    /// <summary>One quest played through: its name (which ExploreScreen.QuestBeats knows), where it starts, the fight whose party it borrows, the story's flags, and the zones of its visits in order.</summary>
    private sealed record QuestRun(string Name, string Zone, string Room, Vector2 Feet, string PartyAs, string[] Flags, string[] Visits);

    /// <summary>The quests to play, which one it's on, which of its visits, that visit's screen, its frame, how many times the quest's been tried, and its clock.</summary>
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

    /// <summary>Puts a quest up: every screen off, a fresh game made for it, and its first room on.</summary>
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

    /// <summary>Moves on to the next quest, with a line on the error stream about this one if there's something to say.</summary>
    private void EndQuestRun(string why)
    {
        if (why is not null) Console.Error.WriteLine($"proof: quest {_questRuns[_questRun].Name} {why}.");
        _questStarted = false;
        _questScreen = null;
    }

    /// <summary>The quests, in the order the README tells them, and the journal last.</summary>
    private static List<QuestRun> QuestRuns()
    {
        string[] chapterOne = { Act1Chapter1.GullsBeaten, Act1Chapter1.GrellGone, Act1Chapter1.DocksDone, Act1Chapter1.BoardRead };
        string[] chapterTwo = { Act1Chapter1.GullsBeaten, Act1Chapter1.GrellGone, Act1Chapter1.DocksDone, Act1Chapter1.BoardRead, Act1Chapter2.GloomfangsBeaten,
            Act1Chapter2.ThornmotherBeaten, Act1Chapter2.QuarryDone, Act1Chapter2.CampDone, Act1Chapter2.Paid };
        return new List<QuestRun>
        {
            // Maud on the pier, the mud by the posts, the harbour brat, and Maud again: you and the Soul-Bound, in Chapter 1.
            new("widow", "docks", "pier", new Vector2(480, 790), "a1-c1-01-gulls", chapterOne, new[] { "docks" }),
            // Pip in the taproom, down the stair to the whelps with Sera along, and back up to Pip.
            new("cellar", "gilded-flagon", "taproom", new Vector2(520, 740), "a1-c2-02-thornmother", chapterTwo, new[] { "gilded-flagon" }),
            // Osric and Wren in the Lantern Market, the Gulls in the docks warehouse, and Osric again.
            new("ledger", "questeria", "lantern-market", new Vector2(1760, 800), "a1-c1-01-gulls", chapterOne, new[] { "questeria", "warehouse", "questeria" }),
            // Brisk at the city gate, the charcoal-burners at the fork with Sera and Mira along, then Brisk and the carter.
            new("tollroad", "questeria", "festival-square", new Vector2(2300, 800), "a1-c3-02-raid", chapterTwo, new[] { "questeria", "road", "questeria" }),
            // The journal, with one quest done, two under way and one just heard of.
            new("journal", "questeria", "lantern-market", new Vector2(1760, 800), "a1-c1-01-gulls",
                new List<string>(chapterOne)
                {
                    Townspeople.WidowHeard, SideQuests.WidowSearched, SideQuests.WidowRing, SideQuests.WidowDone,
                    Townspeople.CellarHeard, Townspeople.LedgerHeard, SideQuests.LedgerLead, Townspeople.TollroadHeard,
                }.ToArray(), new[] { "questeria" }),
        };
    }
}
