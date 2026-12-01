using System;
using System.Collections.Generic;
using LegendQuest.Combat;
using LegendQuest.Dialogue;
using LegendQuest.Save;

namespace LegendQuest.Rules;

/// <summary>
/// One class a trainer teaches: which class, the price per person, and the trial fought right
/// after buying it, if any.
/// </summary>
/// <param name="Class">The class.</param>
/// <param name="Price">Gold per person. 0 for free.</param>
/// <param name="Trial">The trial's EncounterCatalog id (an EncounterKind.Trial fight), or null for none.</param>
public sealed record TrainerClass(ClassId Class, int Price, string Trial = null);

/// <summary>
/// A class trainer (10-classes.md §4.1): who they are, what they teach, and what must be true first.
/// </summary>
public sealed class TrainerDefinition
{
    /// <summary>Id used by scripts: train &lt;id&gt;.</summary>
    public required string Id { get; init; }

    /// <summary>Name on the trainer screen.</summary>
    public required string Name { get; init; }

    /// <summary>Where they teach. Shown under their name.</summary>
    public required string Place { get; init; }

    /// <summary>The classes they teach.</summary>
    public required IReadOnlyList<TrainerClass> Classes { get; init; }

    /// <summary>Conditions that must be true before they'll teach anything.</summary>
    public IReadOnlyList<DialogueCondition> Needs { get; init; } = Array.Empty<DialogueCondition>();

    /// <summary>Needs in plain words, shown when they aren't met ("Deliver Brannock's letters"). Never a flag id.</summary>
    public string NeedText { get; init; } = string.Empty;

    /// <summary>Whether they'll teach right now.</summary>
    public bool Ready(SaveData game)
    {
        foreach (DialogueCondition need in Needs)
            if (!need.Holds(game)) return false;
        return true;
    }
}

/// <summary>
/// Every class trainer by id: the table from 10-classes.md §4.1, for the Act 1 teachers in the game
/// so far.
/// </summary>
/// <remarks>
/// <para>
/// If a teacher's place from the design isn't built yet, they teach from the nearest place that is
/// (the README's classes section has the list): Captain Hale on the Harbourside (no Watch House room
/// yet), Ranger Tamsin in the Lantern Market (no Rangers' Lodge), the Guild Battlemage from Ilsa on
/// the Sunspire steps instead of the Archmage (no Arcanum Spire, and Thessaly isn't cast yet),
/// Pedlar Mags on the road (no random encounters yet), and the companions wherever they are.
/// </para>
/// <para>
/// In the design, companion classes need their personal quest and 40 affinity. Neither is reachable
/// in Act 1 yet, so for now each one teaches once they've joined.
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
    /// <remarks>Throws on purpose, so a trainer teaching a class twice, a negative price, or a trial that isn't a Trial fight shows up at startup.</remarks>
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

    /// <summary>Every trainer, in table order.</summary>
    public static IReadOnlyList<TrainerDefinition> All => Table;

    /// <summary>Whether a trainer with this id exists.</summary>
    public static bool Exists(string id) => id is not null && ById.ContainsKey(id);

    /// <summary>Gets one trainer. The id must exist.</summary>
    public static TrainerDefinition Get(string id) => ById[id];
}
