using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// When each hit lands: the hit and release event times and length of every clip, read once from
/// Content/Characters/Parts/clips.json.
/// </summary>
/// <remarks>
/// The timing source of truth (contract §2.4). If a clip exists, the engine uses its times, so
/// retiming a clip retimes the fight in both the game and the simulator (both read the same file
/// from the build's Content folder). It's a plain JSON read with no MonoGame types, so the simulator
/// needs no window. Clips are looked up by name in every rig, then by alias. If a clip or event is
/// missing, Fallback's times are used and Missing lists it for --validate.
/// </remarks>
public static class MotionTimings
{
    /// <summary>Auto attack hit time when the clip has no hit event: 0.30 s.</summary>
    public const int AutoFallbackMs = 300;

    /// <summary>Melee skill hit time with no clip: 0.45 s.</summary>
    public const int MeleeFallbackMs = 450;

    /// <summary>Cast or shot release time with no clip: 0.40 s.</summary>
    public const int ReleaseFallbackMs = 400;

    /// <summary>Ultimate hit time with no clip: 0.70 s.</summary>
    public const int UltimateFallbackMs = 700;

    /// <summary>How long a fallback clip runs after its last hit, to leave room for recovery.</summary>
    private const int FallbackRecoveryMs = 250;

    private static readonly object Gate = new();
    private static Dictionary<string, MotionTiming> _clips;
    private static Dictionary<string, string> _aliases;
    private static string _loadedFrom;

    /// <summary>Where clips.json was read from, or null if not found (then every timing is a fallback).</summary>
    public static string LoadedFrom
    {
        get
        {
            Ensure();
            return _loadedFrom;
        }
    }

    /// <summary>Reads clips.json from a path, replacing anything read before. Ensure does this from the build's Content folder on first use.</summary>
    /// <param name="path">Path to clips.json.</param>
    public static void Load(string path)
    {
        var clips = new Dictionary<string, MotionTiming>(StringComparer.Ordinal);
        var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(path))
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty("rigs", out JsonElement rigs) && rigs.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty rig in rigs.EnumerateObject())
                {
                    if (rig.Value.TryGetProperty("clips", out JsonElement table) && table.ValueKind == JsonValueKind.Object)
                        foreach (JsonProperty clip in table.EnumerateObject())
                            clips.TryAdd(clip.Name, Read(clip.Value));
                    if (rig.Value.TryGetProperty("aliases", out JsonElement names) && names.ValueKind == JsonValueKind.Object)
                        foreach (JsonProperty alias in names.EnumerateObject())
                            if (alias.Value.ValueKind == JsonValueKind.String) aliases.TryAdd(alias.Name, alias.Value.GetString());
                }
            }
        }

        lock (Gate)
        {
            _clips = clips;
            _aliases = aliases;
            _loadedFrom = File.Exists(path) ? path : null;
        }
    }

    /// <summary>True if a clip with this name exists, directly or as an alias.</summary>
    public static bool Exists(string clip) => Find(clip) is not null;

    /// <summary>A clip's timing, or a fallback for the given kind if the clip doesn't exist or has no hit.</summary>
    /// <param name="clip">The clip name.</param>
    /// <param name="kind">The kind of move, for the fallback times.</param>
    public static MotionTiming Of(string clip, MotionKind kind)
    {
        MotionTiming found = Find(clip);
        if (found is not null && (found.HitsMs.Count > 0 || found.ReleasesMs.Count > 0 || kind == MotionKind.Reaction)) return found;
        return Fallback(clip, kind, found?.LengthMs ?? 0);
    }

    /// <summary>Fallback timing for a kind of move: one hit at the contract's time, plus a little recovery.</summary>
    /// <param name="clip">The clip name, stored on the timing.</param>
    /// <param name="kind">The kind of move.</param>
    /// <param name="length">The clip's real length if it exists without events, or 0.</param>
    public static MotionTiming Fallback(string clip, MotionKind kind, int length = 0)
    {
        int at = kind switch
        {
            MotionKind.Auto => AutoFallbackMs,
            MotionKind.Melee => MeleeFallbackMs,
            MotionKind.Release => ReleaseFallbackMs,
            MotionKind.Ultimate => UltimateFallbackMs,
            _ => 0,
        };
        var none = Array.Empty<int>();
        bool releases = kind == MotionKind.Release;
        return new MotionTiming(clip, Math.Max(length, at + FallbackRecoveryMs), releases ? none : new[] { at }, releases ? new[] { at } : none, 0, false);
    }

    /// <summary>Every name in a list that clips.json doesn't have, for --validate warnings.</summary>
    /// <param name="names">The names to look up.</param>
    public static IReadOnlyList<string> Missing(IEnumerable<string> names)
    {
        var missing = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in names)
            if (name is not null && seen.Add(name) && !Exists(name)) missing.Add(name);
        return missing;
    }

    /// <summary>Reads clips.json from the build's Content folder the first time a timing is needed.</summary>
    private static void Ensure()
    {
        if (_clips is not null) return;
        lock (Gate)
        {
            if (_clips is not null) return;
        }
        Load(Path.Combine(AppContext.BaseDirectory, "Content", "Characters", "Parts", "clips.json"));
    }

    /// <summary>A clip by name, following one alias, or null.</summary>
    private static MotionTiming Find(string clip)
    {
        if (string.IsNullOrEmpty(clip)) return null;
        Ensure();
        if (_clips.TryGetValue(clip, out MotionTiming timing)) return timing;
        if (_aliases.TryGetValue(clip, out string target) && _clips.TryGetValue(target, out timing)) return timing with { Name = clip };
        return null;
    }

    /// <summary>Reads one clip's length and events from its JSON.</summary>
    private static MotionTiming Read(JsonElement clip)
    {
        double length = clip.TryGetProperty("length", out JsonElement l) && l.ValueKind == JsonValueKind.Number ? l.GetDouble() : 0.0;
        var hits = new List<int>();
        var releases = new List<int>();
        int recover = 0;
        if (clip.TryGetProperty("events", out JsonElement events) && events.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement e in events.EnumerateArray())
            {
                if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() < 2) continue;
                if (e[0].ValueKind != JsonValueKind.Number || e[1].ValueKind != JsonValueKind.String) continue;
                int ms = (int)Math.Round(e[0].GetDouble() * 1000.0);
                switch (e[1].GetString())
                {
                    case "hit": hits.Add(ms); break;
                    case "release": releases.Add(ms); break;
                    case "recover": recover = ms; break;
                }
            }
        }
        hits.Sort();
        releases.Sort();
        return new MotionTiming(null, (int)Math.Round(length * 1000.0), hits, releases, recover, true);
    }
}

/// <summary>A clip's timing: length and hit times, in ms from its start.</summary>
/// <param name="Name">The clip name.</param>
/// <param name="LengthMs">How long it plays.</param>
/// <param name="HitsMs">When each hit lands, in order.</param>
/// <param name="ReleasesMs">When each thrown, shot or cast thing leaves the hand, in order.</param>
/// <param name="RecoverMs">Earliest time the next action can cut it off, or 0 for "after its last hit".</param>
/// <param name="FromFile">True if it came from clips.json instead of a fallback.</param>
public sealed record MotionTiming(string Name, int LengthMs, IReadOnlyList<int> HitsMs, IReadOnlyList<int> ReleasesMs, int RecoverMs, bool FromFile)
{
    /// <summary>Every hit and release time together, in order.</summary>
    public IReadOnlyList<int> Moments
    {
        get
        {
            var all = new List<int>(HitsMs);
            all.AddRange(ReleasesMs);
            all.Sort();
            return all;
        }
    }
}

/// <summary>The kind of move a clip is, for its fallback timing.</summary>
public enum MotionKind
{
    /// <summary>An auto attack swing.</summary>
    Auto,

    /// <summary>A melee skill.</summary>
    Melee,

    /// <summary>A cast, shot or throw: something leaves the hand.</summary>
    Release,

    /// <summary>An ultimate.</summary>
    Ultimate,

    /// <summary>A reaction (a block, a flinch). No hit.</summary>
    Reaction,
}
