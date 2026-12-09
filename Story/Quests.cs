using System;
using System.Collections.Generic;
using LegendQuest.Dialogue;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;

namespace LegendQuest.Story;

/// <summary>Where a quest stands: unknown, active, or done.</summary>
public enum QuestState
{
    /// <summary>You haven't heard about it yet.</summary>
    Unknown,

    /// <summary>You've heard the hook and it isn't finished.</summary>
    Active,

    /// <summary>Finished.</summary>
    Done,
}

/// <summary>A quest's current progress: its state, its step (from 0), and what to do next.</summary>
/// <param name="State">Unknown, active, or done.</param>
/// <param name="Step">Current step from 0 while active, -1 before it starts, the step count once done.</param>
/// <param name="Objective">What to do next, or how it ended once done.</param>
public readonly record struct QuestProgress(QuestState State, int Step, string Objective);

/// <summary>
/// Quests for the journal: the four side quests the townsfolk give (scripts in SideQuests) and the
/// main story's chapter, the story so far and the objective, all worked out from the game's flags.
/// </summary>
/// <remarks>
/// Nothing here is saved separately. A quest's step is the last step whose flag is set, so the
/// journal always matches the flags, whether the game was loaded or played. Throws at startup if
/// a quest is malformed.
/// </remarks>
public static class Quests
{
    private const string ChapterFour = "Act 1, Chapter 4: The Sunheart";

    /// <summary>The story so far before the ship lands. True whatever you chose, like the rest; {sb} is the Soul-Bound's name.</summary>
    private const string PrologueSoFar =
        "You and {sb} grew up in Kettle Cove and swore at sixteen never to leave the other behind. "
        + "The Gull's Wager is a night out from Fable, where the king is said to pay in gold and thanks.";

    private const string ChapterFourSoFar =
        "At Thornbridge the Watch watched from the wall while you and Mira Ashgrove fought off a Hollowed raid on the refugee camp. "
        + "Now the palace has come looking for you.";

    /// <summary>Main story chapters, latest last: the flag that starts each, its title, and the story so far as it starts.</summary>
    /// <remarks>Chapter 4 starts at its card, which the royal messenger shows, or Princess Elara if you went straight to her booth. So it's here under both their flags.</remarks>
    private static readonly (string Flag, string Title, string SoFar)[] Chapters =
    {
        (Prologue.Done, "Act 1, Chapter 1: Saltwind Welcome",
            "You and {sb} beat three sea-wraiths off the Gull's Wager and came into Questeria at dawn. "
            + "Fable's capital has work for two sellswords with a name to make."),
        (Act1Chapter1.BoardRead, "Act 1, Chapter 2: The Rot in the Mirewood",
            "You ran the Red Gulls off old Tomas's catch on Saltwind Docks, and Captain Hale, with half his Watch sent east, pointed you at the quest board. "
            + "The Rangers' Lodge is paying triple to learn what's wrong in the Mirewood."),
        (Act1Chapter2.Paid, "Act 1, Chapter 3: Ashes at Thornbridge",
            "With Sera Vantis you dealt with the black crystal rotting the Mirewood, and took a letter off a dead Doomward courier that says an army is coming. "
            + "Fennick says the palace won't see you until you've made a name."),
        (Act1Chapter4.MessengerMet, ChapterFour, ChapterFourSoFar),
        (Act1Chapter4.SummonsDone, ChapterFour, ChapterFourSoFar),
        (Act1Chapter4.GateDone, ChapterFour,
            "You brought the Sunheart back, and King Leon has read the courier's letter. He'll call his banners when he has Commander Aldric's report from Greywatch, "
            + "and the caravan you're to escort there is loading at the east gate."),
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
            Done = SideQuests.WidowDone, Reward = "Edric's amulet (an Amulet of Vigour), 150 XP, and gold if you'll take it",
            Outcomes = new QuestOutcome[]
            {
                new(SideQuests.WidowRefused, "Maud has her ring back, and gave you Edric's amulet. You wouldn't take her money."),
                new(SideQuests.WidowDone, "Maud has her ring back, and Edric's amulet is yours."),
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

    /// <summary>Builds the lookup and checks it.</summary>
    /// <remarks>Throws on purpose. A quest with no steps or a missing flag would otherwise only show up when the journal opens.</remarks>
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

    /// <summary>A quest's progress with these flags set.</summary>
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

    /// <summary>The main story's chapter, from the latest chapter flag set, or the Prologue if none.</summary>
    public static string Chapter(ISet<string> flags)
    {
        string chapter = "The Prologue";
        foreach ((string flag, string title, _) in Chapters)
            if (flags.Contains(flag)) chapter = title;
        return chapter;
    }

    /// <summary>The story so far, for the journal's story page: a sentence or two for the chapter Chapter gives, with the names filled in.</summary>
    public static string SoFar(SaveData game)
    {
        string soFar = PrologueSoFar;
        foreach ((string flag, _, string text) in Chapters)
            if (game.Flags.Contains(flag)) soFar = text;
        return TextTokens.Fill(soFar, game);
    }

    /// <summary>The main story's next objective, or a hint if there isn't one.</summary>
    public static string MainObjective(SaveData game) =>
        string.IsNullOrWhiteSpace(game.Objective) ? "Follow the story; talk to whoever has a red or gold \"!\"" : game.Objective;

    /// <summary>A quest's progress as one number, for spotting changes: -1 unknown, the step while active, past the last step when done.</summary>
    public static int Stage(Quest quest, ISet<string> flags)
    {
        QuestProgress progress = Progress(quest, flags);
        return progress.State == QuestState.Unknown ? -1 : progress.Step;
    }
}
