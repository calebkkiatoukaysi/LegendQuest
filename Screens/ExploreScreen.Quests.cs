using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;

namespace LegendQuest.Screens;

/// <summary>
/// The zone screen's part of the quests: J for the journal, and a toast whenever a side quest starts,
/// moves on a step or is finished.
/// </summary>
/// <remarks>
/// Which step each quest was on is remembered against the game (not the screen), so a conversation
/// that starts a quest and then sends you to another zone still gets its toast in the next one, and
/// loading a game or starting one remembers where it already is without a toast for each. It's
/// looked at every frame the room's running, which is only ever once whatever set the flag (a
/// conversation, a fight, a trigger) is over: a handful of set lookups.
/// </remarks>
public partial class ExploreScreen
{
    private readonly InputAction _openJournal = new(Array.Empty<Buttons>(), new[] { Keys.J }, true);

    /// <summary>Each game's quests' stages as they were last looked at, by quest id.</summary>
    private static readonly ConditionalWeakTable<SaveData, Dictionary<string, int>> QuestStages = new();

    /// <summary>J for the journal.</summary>
    /// <returns>True if it was opened.</returns>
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

    /// <summary>Puts up a toast for every quest that's started, moved on or finished since the last look.</summary>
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
