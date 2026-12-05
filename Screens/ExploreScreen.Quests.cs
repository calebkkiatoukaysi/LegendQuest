using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;

namespace LegendQuest.Screens;

/// <summary>
/// Quest handling on the zone screen: J opens the journal, and a toast shows when a side quest starts,
/// advances or finishes.
/// </summary>
/// <remarks>
/// The last seen quest stages are stored per game, not per screen, so a quest started in a conversation
/// that moves you to another zone still gets its toast there. Loading or starting a game records the
/// current stages without toasts. Checked every frame the room is running, which is cheap.
/// </remarks>
public partial class ExploreScreen
{
    private readonly InputAction _openJournal = new(Array.Empty<Buttons>(), new[] { Keys.J }, true);

    /// <summary>Quest stages at the last check, by quest id, per game.</summary>
    private static readonly ConditionalWeakTable<SaveData, Dictionary<string, int>> QuestStages = new();

    /// <summary>J opens the journal. Returns true if it opened.</summary>
    private bool HandleJournalInput(InputState input)
    {
        if (!_openJournal.Occurred(input)) return false;
        OpenJournal();
        return true;
    }

    /// <summary>Opens the journal over the room.</summary>
    private void OpenJournal()
    {
        Halt();
        ScreenManager.AddScreen(new JournalScreen(_game));
    }

    /// <summary>Whether the gate scene's flag was set at the last check. Null before the first check.</summary>
    private bool? _actEnded;

    /// <summary>Opens the end of act screen the moment the east gate scene sets its flag. A loaded game that already has it doesn't.</summary>
    private bool WatchActEnd()
    {
        bool now = _game.Flags.Contains(Act1Chapter4.GateDone);
        bool opened = _actEnded == false && now;
        _actEnded = now;
        if (!opened) return false;

        Halt();
        ScreenManager.AddScreen(new EndOfActScreen(_game));
        return true;
    }

    /// <summary>Shows a toast for each quest that started, advanced or finished since the last check.</summary>
    private void WatchQuests()
    {
        if (!QuestStages.TryGetValue(_game, out Dictionary<string, int> stages))
        {
            stages = new Dictionary<string, int>();
            foreach (Quest quest in Quests.All) stages[quest.Id] = Quests.Stage(quest, _game.Flags);
            QuestStages.Add(_game, stages);
            return;
        }

        foreach (Quest quest in Quests.All)
        {
            int now = Quests.Stage(quest, _game.Flags);
            int was = stages[quest.Id];
            if (now == was) continue;
            stages[quest.Id] = now;
            if (now < was) continue;

            string what = now >= quest.Steps.Count ? "Quest complete" : was < 0 ? "New quest" : "Quest updated";
            _toast.Show(what + "  ·  " + quest.Title + (now < quest.Steps.Count ? "  ·  " + quest.Steps[now].Objective : string.Empty));
        }
    }
}
