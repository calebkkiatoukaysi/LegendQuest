using System;
using System.Collections.Generic;
using LegendQuest.Combat;
using LegendQuest.Dialogue;
using LegendQuest.Save;

namespace LegendQuest.Rules;

/// <summary>
/// One class a trainer teaches: which, what it costs each person who learns it, and the trial fought
/// straight after it's bought, if it has one.
/// </summary>
/// <param name="Class">The class.</param>
/// <param name="Price">The gold it costs, per person. 0 for free.</param>
/// <param name="Trial">The trial's encounter id in EncounterCatalog (an EncounterKind.Trial fight), or null for none.</param>
public sealed record TrainerClass(ClassId Class, int Price, string Trial = null);

/// <summary>
/// Someone who teaches classes (10-classes.md §4.1): who they are, what they teach, and what has to be
/// true before they will.
/// </summary>
public sealed class TrainerDefinition
{
    /// <summary>What the scripts call them: train &lt;id&gt;.</summary>
    public required string Id { get; init; }

    /// <summary>Their name on the trainer screen.</summary>
    public required string Name { get; init; }

    /// <summary>Where they teach, on the screen under their name.</summary>
    public required string Place { get; init; }

    /// <summary>What they teach.</summary>
    public required IReadOnlyList<TrainerClass> Classes { get; init; }

    /// <summary>What has to hold before they'll teach any of it.</summary>
    public IReadOnlyList<DialogueCondition> Needs { get; init; } = Array.Empty<DialogueCondition>();

    /// <summary>The Needs in plain words, for the screen when they don't hold ("Deliver Brannock's letters"), never a flag id.</summary>
    public string NeedText { get; init; } = string.Empty;

    /// <summary>Whether they'll teach now.</summary>
    /// <param name="game">The game.</param>
    public bool Ready(SaveData game)
    {
        foreach (DialogueCondition need in Needs)
            if (!need.Holds(game)) return false;
        return true;
    }
}

/// <summary>
/// Every class trainer, by id: 10-classes.md §4.1's table, for the Act 1 teachers who are in the game
/// so far.
/// </summary>
/// <remarks>
/// <para>
/// Where a teacher's place from the design isn't built yet, they teach from the nearest place that is
/// (the README's classes section has the list): Captain Hale on the Harbourside (there's no Watch House
/// room yet), Ranger Tamsin in the Lantern Market (no Rangers' Lodge), the Guild Battlemage from Ilsa
/// on the Sunspire steps for the Archmage (no Arcanum Spire, and Thessaly isn't cast yet), Pedlar Mags
/// standing on the road (random encounters aren't in yet), and the companions wherever they are.
/// </para>
/// <para>
/// The companions' classes wait on their personal quests and an affinity of 40 in the design. Neither
/// the quests nor that much affinity are reachable in Act 1 as built, so until they are, each teaches
/// once they've joined.
/// The Ashwalker (Brenna, at Ashfall in Chapter 7) isn't taught anywhere yet.
/// </para>
/// </remarks>
public static class TrainerCatalog
{
    private static readonly TrainerDefinition[] Table =
    {
        new()
        {
            Id = "hale", Name = "Captain Hale", Place = "The Questeria Watch",
            Classes = new[] { new TrainerClass(ClassId.Watchblade, 150, "trial-watch") },
            Needs = new[] { DialogueCondition.Is("a1-c3") }, NeedText = "Hale's busy until Thornbridge is safe.",
        },
        new()
        {
            Id = "tomas", Name = "Old Tomas", Place = "Saltwind Docks",
            Classes = new[] { new TrainerClass(ClassId.Netcaster, 100) },
            Needs = new[] { DialogueCondition.Is("a1-c1-01") }, NeedText = "Help Tomas with the Red Gulls first.",
        },
        new()
        {
            Id = "odelle", Name = "Captain Odelle Marsh", Place = "The Gull's Wager, at the Harbourside",
            Classes = new[] { new TrainerClass(ClassId.Deckhand, 120) },
            Needs = new[] { DialogueCondition.Is("a1-c1-01"), DialogueCondition.Not("act2-done") }, NeedText = "Odelle's crew are still unloading.",
        },
        new()
        {
            Id = "tamsin", Name = "Ranger Tamsin", Place = "The Lodge's stall, the Lantern Market",
            Classes = new[] { new TrainerClass(ClassId.LodgeRanger, 150) },
            Needs = new[] { DialogueCondition.Is("a1-c3") }, NeedText = "The Lodge teaches after Thornbridge is safe.",
        },
        new()
        {
            Id = "thessaly", Name = "Ilsa Fenwright, for the Guild", Place = "The Sunspire steps",
            Classes = new[] { new TrainerClass(ClassId.Battlemage, 300) },
            Needs = new[] { DialogueCondition.Is("a1-c4-02") }, NeedText = "The Guild hasn't heard of you yet.",
        },
        new()
        {
            Id = "brannock", Name = "Brannock", Place = "Wherever the party is",
            Classes = new[] { new TrainerClass(ClassId.Bulwark, 0) },
            Needs = new[] { DialogueCondition.Is("brannock-recruited") }, NeedText = "Brannock hasn't joined you.",
        },
        new()
        {
            Id = "mira", Name = "Mira", Place = "Wherever the party is",
            Classes = new[] { new TrainerClass(ClassId.EmberMender, 0) },
            Needs = new[] { DialogueCondition.Is("mira-recruited") }, NeedText = "Mira hasn't joined you.",
        },
        new()
        {
            Id = "kael", Name = "Kael", Place = "Wherever the party is",
            Classes = new[] { new TrainerClass(ClassId.Lanerunner, 0) },
            Needs = new[] { DialogueCondition.Is("kael-recruited") }, NeedText = "Kael hasn't joined you.",
        },
        new()
        {
            Id = "mags", Name = "Pedlar Mags", Place = "The Mirewood road",
            Classes = new[] { new TrainerClass(ClassId.Wayfarer, 400) },
        },
    };

    private static readonly Dictionary<string, TrainerDefinition> ById = new(StringComparer.Ordinal);

    /// <summary>Indexes the table and checks every row.</summary>
    /// <remarks>Throws on purpose, so a trainer who teaches a class twice, charges less than nothing, or sends you to a trial that isn't one shows up when the game starts.</remarks>
    static TrainerCatalog()
    {
        foreach (TrainerDefinition row in Table)
        {
            if (row.Classes.Count == 0) throw new InvalidOperationException($"Trainer {row.Id} teaches nothing.");
            var seen = new HashSet<ClassId>();
            foreach (TrainerClass taught in row.Classes)
            {
                if (!seen.Add(taught.Class)) throw new InvalidOperationException($"Trainer {row.Id} teaches {taught.Class} twice.");
                if (taught.Price < 0) throw new InvalidOperationException($"Trainer {row.Id} pays you to learn {taught.Class}.");
                if (taught.Trial is string trial && (!EncounterCatalog.Exists(trial) || EncounterCatalog.Get(trial).Kind != EncounterKind.Trial))
                    throw new InvalidOperationException($"Trainer {row.Id}'s trial for {taught.Class}, {trial}, isn't a trial in EncounterCatalog.");
            }
            foreach (DialogueCondition need in row.Needs)
                if (need.Problem() is string problem) throw new InvalidOperationException($"Trainer {row.Id} needs something that {problem}.");
            if (row.Needs.Count > 0 && string.IsNullOrWhiteSpace(row.NeedText)) throw new InvalidOperationException($"Trainer {row.Id} has needs and no words for them.");
            if (!ById.TryAdd(row.Id, row)) throw new InvalidOperationException($"Two trainers are called {row.Id}.");
        }
    }

    /// <summary>Every trainer, in the table's order.</summary>
    public static IReadOnlyList<TrainerDefinition> All => Table;

    /// <summary>Whether there's a trainer with this id.</summary>
    /// <param name="id">Which.</param>
    public static bool Exists(string id) => id is not null && ById.ContainsKey(id);

    /// <summary>One trainer.</summary>
    /// <param name="id">Which. It has to exist.</param>
    public static TrainerDefinition Get(string id) => ById[id];
}
