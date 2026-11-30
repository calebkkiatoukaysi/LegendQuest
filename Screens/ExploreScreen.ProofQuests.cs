using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue;

namespace LegendQuest.Screens;

/// <summary>
/// The proof run's side quests (LegendQuestGame.ProofQuests): each played from its hook to its
/// ending as visits to a zone, each a queue of beats, with the journal looked in on as it goes.
/// </summary>
/// <remarks>
/// The answers are picked to see the most in one go: Maud's INSIGHT, the Soul-Bound in the mud and
/// the PERSUADE on the brat, and the money turned down; steel drawn in the cellar and the Red Gulls'
/// purse sent back to the harbour; Wren talked round, the warehouse Gulls fought and the ledger
/// opened, and owned up to; Brisk's PERSUADE, and the charcoal-burners fought and let go home. A
/// check that fails goes the other way the script has, and the beats carry on either way. The fights
/// are FightStep's, like every fight in the run.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Whether this visit's beats are all done.</summary>
    internal bool QuestVisitDone { get; private set; }

    /// <summary>One frame of a side quest's visit to this zone.</summary>
    /// <param name="frame">Which drawn frame of the visit this is.</param>
    /// <param name="run">Which quest.</param>
    /// <param name="visit">Which of its visits, from 0.</param>
    /// <returns>The file the frame should be written to, or null.</returns>
    internal string QuestStep(int frame, string run, int visit)
    {
        if (_proofAim is Vector2 aim)
        {
            Vector2 screen = _camera.ToScreen(aim);
            ScreenManager.Input.ProofMouse(new Point((int)screen.X, (int)screen.Y), _proofPress);
        }
        _proofPress = false;

        if (ProofInFight) return FightStep();

        string shot = Beats(frame, () => QuestBeats(run, visit));
        if (_proofBeats is { Count: 0 }) QuestVisitDone = true;
        return shot;
    }

    /// <summary>A quest's visit's beats.</summary>
    private IEnumerable<ProofBeat> QuestBeats(string run, int visit) => (run, visit) switch
    {
        ("widow", _) => WidowBeats(),
        ("cellar", _) => CellarBeats(),
        ("ledger", 0) => Seq(
            Shot("quests/ledger-start.png"),
            TalkTo("osric"),
            Answer(1, 1),
            Read(("osric", "quests/ledger-hook.png")),
            Wait(30),
            Shot("quests/ledger-started.png"),
            TalkTo("wren"),
            Answer(1),
            Read((Rolled, "quests/ledger-wren-dice.png"), ("wren", "quests/ledger-wren.png")),
            Wait(30),
            Shot("quests/ledger-lead.png"),
            Teleport("warehouse", "start")),
        ("ledger", 1) => Seq(
            Shot("quests/ledger-warehouse.png"),
            Answer(2, 0),
            TalkTo("tally-clerk"),
            Read(("ledger-gull-1", "quests/ledger-gulls.png"), (Asked, "quests/ledger-choice.png"), ("tally-clerk", "quests/ledger-clerk.png")),
            Wait(30),
            Shot("quests/ledger-got.png"),
            Teleport("questeria", "lantern-market-west")),
        ("ledger", _) => Seq(
            Answer(1),
            TalkTo("osric"),
            Read((Asked, "quests/ledger-return-choice.png"), ("osric", "quests/ledger-return.png")),
            Wait(30),
            Shot("quests/ledger-done.png"),
            Over(() => new JournalScreen(_game), "quests/ledger-journal.png")),
        ("tollroad", 0) => Seq(
            Shot("quests/tollroad-start.png"),
            Answer(2),
            TalkTo("brisk"),
            Read((Rolled, "quests/tollroad-hook-dice.png"), ("brisk", "quests/tollroad-hook.png")),
            Wait(30),
            Shot("quests/tollroad-started.png"),
            Teleport("road", "fork-west")),
        ("tollroad", 1) => Seq(
            Wait(20),
            Shot("quests/tollroad-fork.png"),
            Answer(0, 1),
            Into("sq-tollroad-camp"),
            Read(("hob", "quests/tollroad-hob.png"), (Asked, "quests/tollroad-choice.png")),
            Stop(),
            Wait(30),
            Shot("quests/tollroad-after.png"),
            Teleport("questeria", "gate")),
        ("tollroad", _) => Seq(
            TalkTo("brisk"),
            Read(("brisk", "quests/tollroad-return.png")),
            TalkTo("carter"),
            Read(("carter", "quests/tollroad-carter.png")),
            Wait(30),
            Shot("quests/tollroad-done.png")),
        _ => JournalBeats(),
    };

    /// <summary>Maud's ring: her hook with its INSIGHT, the journal, the mud by the posts, the harbour brat, and Maud with her ring back.</summary>
    private IEnumerable<ProofBeat> WidowBeats() => Seq(
        Shot("quests/widow-start.png"),
        Answer(1),
        TalkTo("maud"),
        Read((Rolled, "quests/widow-hook-dice.png"), ("maud", "quests/widow-hook.png")),
        Wait(30),
        Shot("quests/widow-started.png"),
        Over(() => new JournalScreen(_game), "quests/widow-journal.png"),
        ShowAll(true), Wait(10), Shot("quests/widow-posts-marked.png"), ShowAll(false),
        Answer(1),
        Into("sq-widow-posts"),
        Read(("soulbound", "quests/widow-posts.png")),
        Stop(),
        Answer(0, 1),
        TalkTo("harbour-brat"),
        Read((Asked, "quests/widow-brat-choice.png"), ("harbour-brat", "quests/widow-brat.png")),
        Wait(30),
        Shot("quests/widow-ring.png"),
        Answer(1),
        TalkTo("maud"),
        Read((Asked, "quests/widow-return-choice.png"), ("maud", "quests/widow-return.png")),
        Wait(30),
        Shot("quests/widow-done.png"));

    /// <summary>The cellar: Pip's hook, the stair down, the whelps (Sera says what they are), the fight, the purse sent back to the harbour, and Pip paying.</summary>
    private IEnumerable<ProofBeat> CellarBeats() => Seq(
        Shot("quests/cellar-start.png"),
        Answer(0, 0),
        TalkTo("pip"),
        Read(("pip", "quests/cellar-hook.png")),
        Wait(30),
        Shot("quests/cellar-started.png"),
        Out("cellar-down"),
        Wait(20),
        Shot("quests/cellar.png"),
        Answer(0, 1),
        Into("sq-cellar-dark"),
        Read(("sera", "quests/cellar-sera.png"), (Asked, "quests/cellar-choice.png"), (Speakers.Narrator, "quests/cellar-grate.png")),
        Stop(),
        Wait(30),
        Shot("quests/cellar-cleared.png"),
        Out("cellar-stair-up"),
        Answer(0),
        TalkTo("pip"),
        Read(("pip", "quests/cellar-return.png")),
        Wait(30),
        Shot("quests/cellar-done.png"));

    /// <summary>The journal with Maud's ring done, the cellar and the tollroad just heard, and the ledger a step in: the story's page, then each quest's.</summary>
    private IEnumerable<ProofBeat> JournalBeats()
    {
        foreach (ProofBeat beat in Over(() => new JournalScreen(_game), "quests/journal-story.png", screen => ((JournalScreen)screen).ProofSelected = 0)) yield return beat;
        for (int row = 1; row <= 4; row++)
        {
            int pick = row;
            foreach (ProofBeat beat in Over(() => new JournalScreen(_game), $"quests/journal-{row}.png", screen => ((JournalScreen)screen).ProofSelected = pick)) yield return beat;
        }
        yield return Do(() => ScreenManager.AddScreen(new PauseMenuScreen(() => { }, journal: () => { })));
        yield return Wait(30);
        yield return Shot("quests/pause-journal.png");
        yield return Do(() =>
        {
            foreach (StateManagement.GameScreen screen in ScreenManager.GetScreens())
                if (screen is PauseMenuScreen pause) pause.ExitScreen();
        });
        yield return Wait(30);
    }
}
