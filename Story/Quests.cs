using System;
using System.Collections.Generic;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;

namespace LegendQuest.Story;

/// <summary>Where a quest is for a game: not heard of, under way on one of its steps, or finished.</summary>
public enum QuestState
{
    /// <summary>Nobody's told you about it yet.</summary>
    Unknown,

    /// <summary>You've heard the hook and it isn't finished.</summary>
    Active,

    /// <summary>It's finished.</summary>
    Done,
}

/// <summary>A quest as it stands in a game: its state, the step it's on (from 0), and what to do next.</summary>
/// <param name="State">Not heard of, under way, or done.</param>
/// <param name="Step">Which step it's on, from 0, while it's under way; -1 before it starts; the step count once it's done.</param>
/// <param name="Objective">What to do next, or how it ended once it's done.</param>
public readonly record struct QuestProgress(QuestState State, int Step, string Objective);

/// <summary>
/// The side quests, for the journal: the four the townsfolk have hooks for (SideQuests has their
/// scripts) and the main story's chapter and objective, all worked out from the game's flags.
/// </summary>
/// <remarks>
/// Nothing here is saved on its own: a quest's step is the last of its steps whose flag is set, so
/// the journal is always what the story's flags say, in a loaded game as much as a played one.
/// Throws at startup if a quest's malformed.
/// </remarks>
public static class Quests
{
    /// <summary>The main story's chapters, each from the flag that starts it, latest last.</summary>
    private static readonly (string Flag, string Title)[] Chapters =
    {
        (Prologue.Done, "Act 1, Chapter 1: Saltwind Welcome"),
        (Act1Chapter1.BoardRead, "Act 1, Chapter 2: The Rot in the Mirewood"),
        (Act1Chapter2.Paid, "Act 1, Chapter 3: Ashes at Thornbridge"),
        (Act1Chapter4.MessengerMet, "Act 1, Chapter 4: The Sunheart"),
    };

    private static readonly Quest[] Table =
    {
        new()
        {
            Id = "sq-widow", Title = "The Bellringer's Widow", Giver = "Maud Tolley", Where = "Saltwind Docks, the pier",
            Summary = "Maud's wedding ring slipped off her finger into the shallows by the jetty posts.",
            Steps = new QuestStep[]
            {
                new(Townspeople.WidowHeard, "Search the shallows by the jetty posts on the pier"),
                new(SideQuests.WidowSearched, "Find the harbour brat who's been digging in the mud by the posts"),
                new(SideQuests.WidowRing, "Take the ring back to Maud on the pier"),
            },
            Done = SideQuests.WidowDone, Reward = "Edric's medal, 150 XP, and gold if you'll take it",
            Outcomes = new QuestOutcome[]
            {
                new(SideQuests.WidowRefused, "Maud has her ring back. You wouldn't take her money."),
                new(SideQuests.WidowDone, "Maud has her ring back, and Edric's medal is yours."),
            },
        },
        new()
        {
            Id = "sq-cellar", Title = "Rats in the Flagon", Giver = "Pip the Potboy", Where = "The Gilded Flagon, the cellar",
            Summary = "Pip says the rats in the Flagon's cellar are as big as cats, with eyes black as ink.",
            Steps = new QuestStep[]
            {
                new(Townspeople.CellarHeard, "Go down into the Gilded Flagon's cellar, by the stair behind the bar"),
                new(SideQuests.CellarCleared, "Tell Pip the cellar's clear"),
            },
            Done = SideQuests.CellarDone, Reward = "25 gold, two healing potions, 150 XP",
            Outcomes = new QuestOutcome[]
            {
                new(SideQuests.CellarCoinsBack, "The whelps are gone, the grate's barred, and the Red Gulls' purse is going back to the harbour."),
                new(SideQuests.CellarDone, "The whelps are gone, the grate's barred, and the Red Gulls' purse is yours."),
            },
        },
        new()
        {
            Id = "sq-ledger", Title = "The Missing Ledger", Giver = "Osric Penhallow", Where = "The Lantern Market, and the docks",
            Summary = "Osric's green ledger with brass corners was stolen by a boy in a red scarf.",
            Steps = new QuestStep[]
            {
                new(Townspeople.LedgerHeard, "Ask Wren in the Lantern Market about a boy in a red scarf"),
                new(SideQuests.LedgerLead, "Find the ledger in the warehouse on the docks, the one the Red Gulls never touch"),
                new(SideQuests.LedgerGot, "Take the ledger back to Osric in the Lantern Market"),
            },
            Done = SideQuests.LedgerDone, Reward = "A Cloak of Protection, 30 gold, 150 XP",
            Outcomes = new QuestOutcome[]
            {
                new(SideQuests.LedgerRead, "Osric has his ledger back. You read it first, and know who's late paying."),
                new(SideQuests.LedgerDone, "Osric has his ledger back, unopened."),
            },
        },
        new()
        {
            Id = "sq-tollroad", Title = "The Tollroad Bandits", Giver = "Sergeant Brisk", Where = "The old road, at the fork",
            Summary = "Highwaymen on the Mirewood road stop the wagons, charge a toll, and take the wagon.",
            Steps = new QuestStep[]
            {
                new(Townspeople.TollroadHeard, "Find the highwaymen's camp on the old road, at the fork past the farmland"),
                new(SideQuests.TollroadSettled, "Tell Sergeant Brisk at the city gate the road's clear"),
            },
            Done = SideQuests.TollroadDone, Reward = "40 gold, an Iron Helm from the Watch, 150 XP",
            Outcomes = new QuestOutcome[]
            {
                new(SideQuests.TollroadSpared, "Hob and his charcoal-burners went home, and the carter's cargo came back."),
                new(SideQuests.TollroadDone, "Hob and his charcoal-burners are in the Watch's cells, and the carter's cargo came back."),
            },
        },
    };

    private static readonly Dictionary<string, Quest> ById = new();

    /// <summary>Indexes the table and checks it.</summary>
    /// <remarks>Throws on purpose: a quest with no steps or a flag missing would only show up when the journal's opened.</remarks>
    static Quests()
    {
        foreach (Quest quest in Table)
        {
            if (quest.Steps.Count == 0) throw new InvalidOperationException($"Quest {quest.Id} has no steps.");
            foreach (QuestStep step in quest.Steps)
                if (string.IsNullOrWhiteSpace(step.Flag) || string.IsNullOrWhiteSpace(step.Objective))
                    throw new InvalidOperationException($"Quest {quest.Id} has a step with no flag or nothing to do.");
            if (string.IsNullOrWhiteSpace(quest.Done)) throw new InvalidOperationException($"Quest {quest.Id} has no flag to finish it.");
            if (!ById.TryAdd(quest.Id, quest)) throw new InvalidOperationException($"Two quests are called {quest.Id}.");
        }
    }

    /// <summary>Every side quest, in the journal's order.</summary>
    public static IReadOnlyList<Quest> All => Table;

    /// <summary>One quest by id, or null.</summary>
    public static Quest Get(string id) => ById.GetValueOrDefault(id ?? string.Empty);

    /// <summary>Where a quest is with these flags set.</summary>
    /// <param name="quest">The quest.</param>
    /// <param name="flags">The game's flags.</param>
    public static QuestProgress Progress(Quest quest, ISet<string> flags)
    {
        if (flags.Contains(quest.Done))
        {
            string ending = quest.Reward;
            foreach (QuestOutcome outcome in quest.Outcomes)
            {
                if (!flags.Contains(outcome.Flag)) continue;
                ending = outcome.Text;
                break;
            }
            return new QuestProgress(QuestState.Done, quest.Steps.Count, ending);
        }

        int step = -1;
        for (int i = 0; i < quest.Steps.Count; i++)
            if (flags.Contains(quest.Steps[i].Flag)) step = i;
        return step < 0 ? new QuestProgress(QuestState.Unknown, -1, null) : new QuestProgress(QuestState.Active, step, quest.Steps[step].Objective);
    }

    /// <summary>The main story's chapter, by the latest chapter flag that's set, or the Prologue before any.</summary>
    /// <param name="flags">The game's flags.</param>
    public static string Chapter(ISet<string> flags)
    {
        string chapter = "The Prologue";
        foreach ((string flag, string title) in Chapters)
            if (flags.Contains(flag)) chapter = title;
        return chapter;
    }

    /// <summary>What the main story wants of you next: the game's objective, or a nudge when there isn't one.</summary>
    /// <param name="game">The game.</param>
    public static string MainObjective(SaveData game) =>
        string.IsNullOrWhiteSpace(game.Objective) ? "Follow the story; talk to whoever has a red or gold \"!\"" : game.Objective;

    /// <summary>A quest's place in the journal as one number, for noticing a change: -1 not heard of, the step while it's under way, and past the last step once it's done.</summary>
    public static int Stage(Quest quest, ISet<string> flags)
    {
        QuestProgress progress = Progress(quest, flags);
        return progress.State == QuestState.Unknown ? -1 : progress.Step;
    }
}
