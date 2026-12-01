using System;
using System.Collections.Generic;

namespace LegendQuest.Story;

/// <summary>
/// Every story meter: bond with the Soul-Bound, their drift, each companion's approval, fame, the
/// eclipse stage, and the current act.
/// </summary>
/// <remarks>
/// Values come from the story docs. Kept as a table like the class catalog so a typo in a script
/// shows up at startup. Hidden meters (Kael's and Valencia's loyalty to the Soul-Bound) have no
/// companion, so changing them never shows a toast.
/// </remarks>
public static class Meters
{
    /// <summary>Closeness to the Soul-Bound.</summary>
    public const string Bond = "bond";

    /// <summary>The Soul-Bound's quiet drift toward power.</summary>
    public const string Ambition = "ambition";

    /// <summary>Fame. People mention it.</summary>
    public const string Fame = "fame";

    /// <summary>How far the Long Eclipse has gone, 0 to 5.</summary>
    public const string EclipseStage = "eclipse-stage";

    /// <summary>Current act, 1 to 3, set by each act's opening card. 0 is a new game before the first one.</summary>
    /// <remarks>A meter instead of a flag per act, so a line can check act:2 and the save carries it for free.</remarks>
    public const string Act = "act";

    /// <summary>Max fame. It's not a real cap, it just has to stop somewhere.</summary>
    private const int MostFame = 999;

    private static readonly MeterDefinition[] Table =
    {
        new(Bond, 50, 0, 100, null),
        new(Ambition, 10, 0, 100, null),
        new("affinity-sera", 20, 0, 100, "sera"),
        new("affinity-kael", 20, 0, 100, "kael"),
        new("affinity-mira", 20, 0, 100, "mira"),
        new("affinity-brannock", 20, 0, 100, "brannock"),
        new("affinity-elara", 20, 0, 100, "elara"),
        new("affinity-valencia", 10, 0, 100, "valencia"),
        new("affinity-kael-sb", 40, 0, 100, null),
        new("affinity-valencia-sb", 0, 0, 100, null),
        new(Fame, 0, 0, MostFame, null),
        new(EclipseStage, 0, 0, 5, null),
        new(Act, 0, 0, 3, null),
    };

    private static readonly Dictionary<string, MeterDefinition> ById = new();

    /// <summary>Builds the lookup.</summary>
    /// <remarks>Throws on purpose so a bad row shows up at startup.</remarks>
    static Meters()
    {
        foreach (MeterDefinition meter in Table)
        {
            if (meter.Start < meter.Min || meter.Start > meter.Max)
                throw new InvalidOperationException($"Meter {meter.Id} starts at {meter.Start}, outside {meter.Min} to {meter.Max}.");
            if (!ById.TryAdd(meter.Id, meter)) throw new InvalidOperationException($"Two meters are called {meter.Id}.");
        }
    }

    /// <summary>Whether a meter with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>Gets a meter by id. The id must exist.</summary>
    public static MeterDefinition Get(string id) => ById[id];

    /// <summary>Whether this origin id has an approval meter. True for every companion, including Valencia before Origins has her.</summary>
    public static bool IsCompanion(string id) => id is not null && Array.Exists(Table, meter => meter.Companion == id);
}
