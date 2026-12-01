using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace LegendQuest.Characters;

/// <summary>
/// Builds everyone's figure ahead of time so entering a room or starting a conversation never
/// stalls while a figure is made.
/// </summary>
/// <remarks>
/// Prewarm starts at load: every recipe is built in the background, MostWarming at a time, and each
/// frame (Update) finished ones get their textures on the main thread, as many as fit in
/// WarmBudgetMs, and are cached (Built). They're usually all done by the time the player gets past
/// the title and creation screens. A figure needed early is built right away, or waited for if it's
/// already in progress. The proof run builds them all at startup (Synchronous) so its screenshots
/// and timings don't depend on menu speed. It does WarmBatch at a time, finishing each batch before
/// the next, since a full-size figure is 10-20 MB and all at once used over 3 GB.
/// </remarks>
public static partial class PartCatalog
{
    /// <summary>How many recipes are built at once in the background.</summary>
    private const int MostWarming = 2;

    /// <summary>How many recipes the proof run builds at once before making them into figures.</summary>
    private const int WarmBatch = 4;

    /// <summary>Max time per frame for making finished figures' textures.</summary>
    private const double WarmBudgetMs = 3.0;

    /// <summary>Recipes still to build, and those being built now, by outfit Key.</summary>
    private static readonly Queue<Outfit> ToWarm = new();
    private static readonly Dictionary<string, (Outfit Outfit, Task<(RigComposer.Result Result, bool HasBody, float RigPx, string Base)?> Task)> Warmed = new(StringComparer.Ordinal);

    /// <summary>Starts building every recipe's figure in the background (all at once in the proof run).</summary>
    public static void Prewarm()
    {
        if (_file is null || _device is null) return;
        var outfits = new List<Outfit>();
        foreach ((string id, PartsFile.RecipeEntry recipe) in _file.Recipes)
        {
            Outfit outfit = Headed(Outfit.Of(id, recipe));
            if (!Built.ContainsKey(outfit.Key)) outfits.Add(outfit);
        }
        foreach (Outfit outfit in CrowdOutfits)
            if (!Built.ContainsKey(outfit.Key)) outfits.Add(outfit);
        if (Synchronous)
        {
            var made = new (RigComposer.Result Result, bool HasBody, float RigPx, string Base)?[WarmBatch];
            var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(WarmBatch, Environment.ProcessorCount)) };
            for (int start = 0; start < outfits.Count; start += WarmBatch)
            {
                int count = Math.Min(WarmBatch, outfits.Count - start);
                Parallel.For(0, count, options, i => made[i] = WithPixel(outfits[start + i], Composed(outfits[start + i])));
                for (int i = 0; i < count; i++)
                {
                    if (!Built.ContainsKey(outfits[start + i].Key)) Keep(outfits[start + i], made[i]);
                    made[i] = null;
                }
            }
            return;
        }
        foreach (Outfit outfit in outfits) ToWarm.Enqueue(outfit);
    }

    /// <summary>Advances the background work: finishes done figures (within WarmBudgetMs) and starts the next.</summary>
    public static void Update()
    {
        if (Warmed.Count == 0 && ToWarm.Count == 0) return;
        var clock = Stopwatch.StartNew();
        foreach (string key in Warmed.Keys.ToList())
        {
            if (clock.Elapsed.TotalMilliseconds > WarmBudgetMs) break;
            (Outfit outfit, var task) = Warmed[key];
            if (!task.IsCompleted) continue;
            Warmed.Remove(key);
            if (task.IsFaulted) throw task.Exception!.GetBaseException();
            if (!Built.ContainsKey(key)) Keep(outfit, task.Result);
        }
        while (Warmed.Count < MostWarming && ToWarm.Count > 0)
        {
            Outfit next = ToWarm.Dequeue();
            if (Built.ContainsKey(next.Key) || Warmed.ContainsKey(next.Key)) continue;
            Warmed[next.Key] = (next, Task.Run(() => WithPixel(next, Composed(next))));
        }
    }

    /// <summary>The background build for an outfit if one is running, so Build can wait for it instead of starting again.</summary>
    private static Task<(RigComposer.Result Result, bool HasBody, float RigPx, string Base)?> Warming(string key)
    {
        if (!Warmed.TryGetValue(key, out var warming)) return null;
        Warmed.Remove(key);
        return warming.Task;
    }
}
