using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The proof run's side quests (LegendQuestGame.ProofQuests). Each is played from hook to ending as
/// zone visits, each a queue of beats, checking the journal along the way.
/// </summary>
/// <remarks>
/// Choices are picked to show the most in one run: Maud's INSIGHT, the Soul-Bound in the mud, PERSUADE
/// on the brat, and turning down the money; fighting in the cellar and sending the Red Gulls' purse back
/// to the harbour; talking Wren round, fighting the warehouse Gulls, opening the ledger and owning up;
/// Brisk's PERSUADE, and fighting the charcoal-burners then letting them go. A failed check takes the
/// script's other branch and the beats continue either way. Fights use FightStep like every fight in the run.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Whether all of this visit's beats are done.</summary>
    internal bool QuestVisitDone { get; private set; }

    /// <summary>Runs one frame of a side quest's visit to this zone.</summary>
    /// <param name="frame">Frame number within the visit.</param>
    /// <param name="run">The quest.</param>
    /// <param name="visit">Visit index, from 0.</param>
    /// <returns>The file to write this frame to, or null.</returns>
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

    /// <summary>The beats for a quest visit.</summary>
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
        ("gate", _) => Seq(
            Shot("quests/gate-start.png"),
            Walk(900),
            Read((Speakers.Narrator, "quests/gate-scene.png"), ("kael", "quests/gate-stakes.png"), ("sera", "quests/gate-crystal.png"), (Asked, "quests/gate-choice.png"),
                (Speakers.Chapter, "quests/gate-card.png")),
            WaitFor(() => ProofEndOfAct() is not null),
            Wait(60),
            Shot("quests/gate-end.png"),
            Do(() => ProofEndOfAct().ExitScreen()),
            Wait(60),
            Shot("quests/gate-after.png"),
            Over(() => new JournalScreen(_game), "quests/gate-journal.png")),
        _ => JournalBeats(),
    };

    /// <summary>The end of act screen open over this screen, or null.</summary>
    private EndOfActScreen ProofEndOfAct()
    {
        foreach (GameScreen screen in ScreenManager.GetScreens())
            if (screen is EndOfActScreen end && !end.IsExiting) return end;
        return null;
    }

    /// <summary>Maud's ring: her hook with the INSIGHT check, the journal, the mud by the posts, the harbour brat, and returning the ring.</summary>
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

    /// <summary>The cellar: Pip's hook, the stairs down, the whelps (Sera says what they are), the fight, sending the purse back to the harbour, and Pip paying.</summary>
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

    /// <summary>The journal with Maud's ring done, the cellar and tollroad just started, and the ledger one step in: the story page, then each quest's page.</summary>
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
