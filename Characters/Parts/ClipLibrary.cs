using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>How a clip interpolates from one key to the next.</summary>
/// <remarks>
/// A clip has a default ("ease"), and a key can set its own as a third item ([t, v, "back"]) for
/// the stretch to the next key. The math matches tools/rig/clips.py to four decimal places: with
/// u from 0 to 1 through the stretch, the value is v0 + (v1 - v0) * f(u).
/// </remarks>
public enum ClipEase
{
    /// <summary>A cubic through the keys that never overshoots. Stops at a key where the channel turns back or holds, passes through otherwise. Slopes are computed over the whole track.</summary>
    Smooth,

    /// <summary>Sine ease in and out, stopping at every key.</summary>
    Sine,

    /// <summary>Linear: f = u.</summary>
    Linear,

    /// <summary>Ease in, speeding up: f = u².</summary>
    In,

    /// <summary>Ease out, slowing down: f = 1 - (1 - u)².</summary>
    Out,

    /// <summary>Ease out with overshoot (the standard 1.70158). Used for follow-through after a hit.</summary>
    Back,

    /// <summary>Stepped: holds the key's value until the next key.</summary>
    Hold,
}

/// <summary>
/// Something that happens at a time in a clip: a hit landing ("hit"), a shot fired ("release"), a
/// footstep ("step"), the body hitting the floor ("land"), etc., with an optional argument (the
/// bone a shot leaves from, an effect id).
/// </summary>
/// <param name="Time">Seconds into the clip.</param>
/// <param name="Name">Event name.</param>
/// <param name="Arg">Argument, or null.</param>
public readonly record struct ClipEvent(float Time, string Name, string Arg)
{
    /// <summary>The frame a hit lands. A flurry has several.</summary>
    public const string Hit = "hit";

    /// <summary>A projectile, beam or thrown thing leaves (Arg is the bone, hand_near if none).</summary>
    public const string Release = "release";

    /// <summary>A held warning pose starts.</summary>
    public const string Telegraph = "telegraph";

    /// <summary>Earliest point the next action can cut the clip.</summary>
    public const string Recover = "recover";

    /// <summary>The body hits the floor.</summary>
    public const string Land = "land";

    /// <summary>A foot lands.</summary>
    public const string Step = "step";

    /// <summary>A visual-only effect. Arg is its id.</summary>
    public const string Fx = "fx";
}

/// <summary>A window where the weapon leaves a trail: the fastest frames of a swing.</summary>
/// <param name="Start">Start, in seconds into the clip.</param>
/// <param name="End">End, in seconds.</param>
/// <param name="What">What trails: "weapon".</param>
public readonly record struct ClipTrail(float Start, float End, string What);

/// <summary>
/// One animation clip (from tools/rig/clips.py): length, looping, each bone's keys and easing,
/// bones drawn in front of the chest, and for moving clips the foot speed and step times. Fighting
/// moves also have Events (hit timing etc.), Blend time and weapon Trails.
/// </summary>
/// <param name="Name">Clip name.</param>
/// <param name="Length">Length, in seconds.</param>
/// <param name="Loop">Whether it loops. A non-looping clip holds its last pose.</param>
/// <param name="Ease">Default easing for keys that don't set their own.</param>
/// <param name="Tracks">The keys for each bone's channels.</param>
/// <param name="Front">Bones drawn in front of the chest. Empty for none.</param>
/// <param name="Speed">How fast planted feet move back, in clip units per second. 0 for clips that don't move.</param>
/// <param name="Steps">Footstep times in seconds. Empty for none.</param>
/// <param name="Swaps">Piece swaps and when they start: a bone's piece replaced by its "bone.part" variant (RigComposer). Empty for none.</param>
public sealed record Clip(string Name, float Length, bool Loop, ClipEase Ease, IReadOnlyList<ClipTrack> Tracks, IReadOnlyList<string> Front,
    float Speed, IReadOnlyList<float> Steps, IReadOnlyList<ClipSwap> Swaps)
{
    /// <summary>Default blend-in time, in seconds.</summary>
    public const float DefaultBlend = 0.12f;

    /// <summary>All events in time order (including steps). Empty for none.</summary>
    public IReadOnlyList<ClipEvent> Events { get; init; } = Array.Empty<ClipEvent>();

    /// <summary>Blend-in time in seconds. 0.12 by default; strikes and flinches use 0.03 to 0.05 so they snap.</summary>
    public float Blend { get; init; } = DefaultBlend;

    /// <summary>When the weapon leaves a trail. Empty for never.</summary>
    public IReadOnlyList<ClipTrail> Trails { get; init; } = Array.Empty<ClipTrail>();

    /// <summary>Time windows where bones are drawn just before the head, keeping their order.</summary>
    public IReadOnlyList<ClipBehind> Behind { get; init; } = Array.Empty<ClipBehind>();

    /// <summary>Layers drawn just before the head, such as a cloak swept forward.</summary>
    public IReadOnlyList<string> BeforeHead { get; init; } = Array.Empty<string>();

    /// <summary>Whether a bone goes behind the head at this clip time.</summary>
    public bool BehindHead(string bone, float time)
    {
        if (Loop && Length > 0f) time %= Length;
        foreach (ClipBehind window in Behind)
            if (time >= window.Start && time < window.End && window.Bones.Contains(bone)) return true;
        return false;
    }

    /// <summary>
    /// Whether it's the figure's own action (auto attack, skill, foe move, telegraph, strike), so its
    /// "hit" events are its own hits landing. Reactions (hurt, block, knockdown, die) also use "hit"
    /// for the frame they get struck, which isn't their own hit.
    /// </summary>
    public bool IsAction => Starts("auto-") || Starts("skill-") || Starts("foe-") || Starts("telegraph") || Starts("strike") || Starts("soul-link-strike");

    private bool Starts(string prefix) => Name.StartsWith(prefix, StringComparison.Ordinal);

    /// <summary>Time of the first event with a name ("hit", "release"), or null if none.</summary>
    public float? FirstEvent(string name)
    {
        for (int i = 0; i < Events.Count; i++)
            if (Events[i].Name == name) return Events[i].Time;
        return null;
    }

    /// <summary>Whether the weapon is trailing at a time (inside one of the Trails).</summary>
    public bool Trailing(float time)
    {
        for (int i = 0; i < Trails.Count; i++)
            if (time >= Trails[i].Start && time <= Trails[i].End) return true;
        return false;
    }

    /// <summary>
    /// Calls <paramref name="each"/> for every event after <paramref name="from"/> up to and including
    /// <paramref name="to"/>, in order. For a looping clip, going from later to earlier means it
    /// wrapped, and events on both sides of the wrap count.
    /// </summary>
    /// <param name="from">Previous time in seconds (negative to include an event at 0).</param>
    /// <param name="to">Current time.</param>
    /// <param name="each">Callback for each event.</param>
    public void Crossed(float from, float to, Action<ClipEvent> each)
    {
        if (Events.Count == 0 || from == to) return;
        bool wrapped = Loop && to < from;
        for (int i = 0; i < Events.Count; i++)
        {
            float t = Events[i].Time;
            if (wrapped ? t > from || t <= to : t > from && t <= to) each(Events[i]);
        }
    }

    /// <summary>The swapped picture for a bone's piece at a time (its last swap by then), or null for its own.</summary>
    public string PartOf(string bone, float time)
    {
        string part = null;
        for (int i = 0; i < Swaps.Count; i++)
            if (Swaps[i].Bone == bone && Swaps[i].Time <= time) part = Swaps[i].Part;
        return part;
    }

    /// <summary>Every bone's pose at a time, clamped to the ends. Bones the clip doesn't move stay at rest.</summary>
    /// <param name="time">Seconds into the clip.</param>
    /// <param name="into">Filled with each bone's pose, by skeleton index.</param>
    public void Sample(float time, BonePose[] into)
    {
        Array.Fill(into, BonePose.Rest);
        foreach (ClipTrack track in Tracks)
        {
            float v = track.At(time, Ease);
            BonePose p = into[track.Bone];
            into[track.Bone] = track.Channel switch
            {
                ClipChannel.Rot => p with { Rot = v },
                ClipChannel.X => p with { X = v },
                ClipChannel.Y => p with { Y = v },
                ClipChannel.Sx => p with { Sx = v },
                _ => p with { Sy = v },
            };
        }
    }
}

/// <summary>What a clip track moves: rotation, x or y offset, or scale.</summary>
public enum ClipChannel
{
    /// <summary>Rotation, in degrees clockwise.</summary>
    Rot,

    /// <summary>X offset, in clip units.</summary>
    X,

    /// <summary>Y offset (down), in clip units.</summary>
    Y,

    /// <summary>Horizontal scale of its piece, and how much further across its children's joints are.</summary>
    Sx,

    /// <summary>Vertical scale of its piece, and how much further down its children's joints are.</summary>
    Sy,
}

/// <summary>One bone's keys for one channel of a clip, plus each key's slope for smooth easing.</summary>
/// <param name="Bone">Bone index in the skeleton.</param>
/// <param name="Channel">What it moves.</param>
/// <param name="Times">Key times in seconds, in order.</param>
/// <param name="Values">Key values.</param>
/// <param name="Slopes">Key slopes per second, for ClipEase.Smooth (computed by Slope).</param>
public sealed record ClipTrack(int Bone, ClipChannel Channel, float[] Times, float[] Values, float[] Slopes)
{
    /// <summary>Overshoot constant for ClipEase.Back. Goes about 10% past the key.</summary>
    public const double BackOvershoot = 1.70158;

    /// <summary>Per-key ease for the stretch to the next key. Null entries (or a null array) use the clip's.</summary>
    public ClipEase?[] Eases { get; init; }

    /// <summary>
    /// Key times and values from clips.json at double precision, with slopes computed from them, or
    /// null to use Times, Values and Slopes. A fast swing turns 100 degrees in a few hundredths of a
    /// second, so rounding a key time to float can throw off the 4-decimal match with tools/rig/clips.py.
    /// </summary>
    public double[] ExactTimes { get; init; }

    /// <inheritdoc cref="ExactTimes"/>
    public double[] ExactValues { get; init; }

    /// <inheritdoc cref="ExactTimes"/>
    public double[] ExactSlopes { get; init; }

    /// <summary>The value at a time: held before the first key and after the last, eased in between by each key's ease or the clip's.</summary>
    /// <param name="time">Seconds into the clip.</param>
    /// <param name="ease">The clip's ease, for keys without their own.</param>
    public float At(float time, ClipEase ease)
    {
        if (ExactTimes is not null) return At(time, ease, ExactTimes, ExactValues, ExactSlopes);
        int n = Times.Length;
        var times = new double[n];
        var values = new double[n];
        var slopes = new double[n];
        for (int i = 0; i < n; i++)
        {
            times[i] = Times[i];
            values[i] = Values[i];
            slopes[i] = Slopes[i];
        }
        return At(time, ease, times, values, slopes);
    }

    private float At(float time, ClipEase ease, double[] times, double[] values, double[] slopes)
    {
        if (time <= times[0]) return (float)values[0];
        int last = times.Length - 1;
        if (time >= times[last]) return (float)values[last];
        int k = 1;
        while (times[k] < time) k++;
        double h = Math.Max(1e-6, times[k] - times[k - 1]);
        double u = (time - times[k - 1]) / h;
        double v0 = values[k - 1], v1 = values[k];
        switch (Eases?[k - 1] ?? ease)
        {
            case ClipEase.Linear:
                return (float)(v0 + (v1 - v0) * u);
            case ClipEase.Sine:
                return (float)(v0 + (v1 - v0) * (0.5 - 0.5 * Math.Cos(Math.PI * u)));
            case ClipEase.In:
                return (float)(v0 + (v1 - v0) * u * u);
            case ClipEase.Out:
                return (float)(v0 + (v1 - v0) * (1.0 - (1.0 - u) * (1.0 - u)));
            case ClipEase.Back:
            {
                double w = u - 1.0;
                return (float)(v0 + (v1 - v0) * (1.0 + (BackOvershoot + 1.0) * w * w * w + BackOvershoot * w * w));
            }
            case ClipEase.Hold:
                return (float)v0;
            default:
                double u2 = u * u, u3 = u2 * u;
                return (float)((2.0 * u3 - 3.0 * u2 + 1.0) * v0 + (u3 - 2.0 * u2 + u) * h * slopes[k - 1]
                    + (-2.0 * u3 + 3.0 * u2) * v1 + (u3 - u2) * h * slopes[k]);
        }
    }

    /// <summary>Slope, at double precision.</summary>
    public static double[] Slope(double[] times, double[] values, bool loop)
    {
        int n = times.Length;
        var m = new double[n];
        if (n < 3) return m;
        double H(int i) => Math.Max(1e-6, times[i + 1] - times[i]);
        double D(int i) => (values[i + 1] - values[i]) / H(i);
        static double Blend(double d0, double d1, double h0, double h1) =>
            d0 * d1 <= 0.0 ? 0.0 : 3.0 * (h0 + h1) / ((2.0 * h1 + h0) / d0 + (h1 + 2.0 * h0) / d1);
        for (int i = 1; i < n - 1; i++) m[i] = Blend(D(i - 1), D(i), H(i - 1), H(i));
        if (loop) m[0] = m[n - 1] = Blend(D(n - 2), D(0), H(n - 2), H(0));
        return m;
    }

    /// <summary>An ease by its clips.json name, or null if unknown (the clip's default is used).</summary>
    /// <param name="name">"smooth", "sine", "linear", "in", "out", "back" or "hold".</param>
    public static ClipEase? EaseNamed(string name) => name switch
    {
        "smooth" => ClipEase.Smooth,
        "sine" => ClipEase.Sine,
        "linear" => ClipEase.Linear,
        "in" => ClipEase.In,
        "out" => ClipEase.Out,
        "back" => ClipEase.Back,
        "hold" => ClipEase.Hold,
        _ => null,
    };
}

/// <summary>
/// Every animation clip, loaded from Content/Characters/Parts/clips.json (written by
/// tools/rig/clips.py, copied by tools/import_parts.py). Looks clips up by name or alias, and maps
/// each fighting move to a clip per weapon kind.
/// </summary>
public static class ClipLibrary
{
    private static readonly Dictionary<string, Clip> Clips = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Dictionary<string, string>> Combat = new(StringComparer.Ordinal);

    /// <summary>Reads the clips for a skeleton, dropping bones it doesn't have (like a hair bone). Loads nothing if the file is missing.</summary>
    /// <param name="path">Path to clips.json.</param>
    /// <param name="skeleton">The skeleton they play on.</param>
    public static void Load(string path, Skeleton skeleton)
    {
        Clips.Clear();
        Aliases.Clear();
        Combat.Clear();
        if (!File.Exists(path) || skeleton is null) return;

        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement rig = doc.RootElement.GetProperty("rigs").GetProperty("humanoid");
        foreach (JsonProperty clip in rig.GetProperty("clips").EnumerateObject())
            Clips[clip.Name] = Read(clip.Name, clip.Value, skeleton);
        if (rig.TryGetProperty("aliases", out JsonElement aliases))
            foreach (JsonProperty alias in aliases.EnumerateObject())
                Aliases[alias.Name] = alias.Value.GetString();
        if (rig.TryGetProperty("combat", out JsonElement combat))
        {
            foreach (JsonProperty move in combat.EnumerateObject())
            {
                var byClass = new Dictionary<string, string>(StringComparer.Ordinal);
                if (move.Value.ValueKind == JsonValueKind.String) byClass[""] = move.Value.GetString();
                else if (move.Value.ValueKind == JsonValueKind.Object)
                    foreach (JsonProperty kind in move.Value.EnumerateObject())
                        if (kind.Value.ValueKind == JsonValueKind.String) byClass[kind.Name] = kind.Value.GetString();
                Combat[move.Name] = byClass;
            }
        }
    }

    /// <summary>Every clip's main name (not aliases), in no order.</summary>
    public static IEnumerable<string> Names => Clips.Keys;

    /// <summary>Gets a clip by name or alias.</summary>
    public static bool TryGet(string name, out Clip clip)
    {
        clip = null;
        if (name is null) return false;
        return Clips.TryGetValue(name, out clip) || Aliases.TryGetValue(name, out string real) && Clips.TryGetValue(real, out clip);
    }

    /// <summary>Gets a clip by name or alias, preferring the version made for a base's proportions ("jog@base-female") if there is one.</summary>
    /// <param name="name">Clip name or alias.</param>
    /// <param name="onBase">The figure's base, or null.</param>
    /// <param name="clip">The clip.</param>
    public static bool TryGet(string name, string onBase, out Clip clip)
    {
        if (!TryGet(name, out clip)) return false;
        if (onBase is not null && Clips.TryGetValue(clip.Name + "@" + onBase, out Clip own)) clip = own;
        return true;
    }

    /// <summary>A clip by name, or null.</summary>
    public static Clip Get(string name) => TryGet(name, out Clip clip) ? clip : null;

    /// <summary>A clip by name, the base's own version if there is one, or null.</summary>
    public static Clip Get(string name, string onBase) => TryGet(name, onBase, out Clip clip) ? clip : null;

    /// <summary>
    /// The clip a fighting move (windup, strike, cast, ...) uses for a weapon kind (one-hand, two-hand,
    /// polearm, dagger, unarmed, hook, staff, bow, crossbow), or its only clip, or null.
    /// </summary>
    public static Clip ForMove(string move, string weapon)
    {
        if (!Combat.TryGetValue(move, out Dictionary<string, string> byClass)) return null;
        if (weapon is not null && byClass.TryGetValue(weapon, out string clip) || byClass.TryGetValue("", out clip)) return Get(clip);
        return byClass.Count > 0 ? Get(byClass.Values.First()) : null;
    }

    /// <summary>Auto attack clip name for the nth hit of a combo: auto-one-hand-1, -2, -3, then repeats.</summary>
    /// <param name="weapon">Weapon kind (WalkerSprite.WeaponKind), or null for unarmed.</param>
    /// <param name="swing">Which hit of the combo, from 0.</param>
    public static string AutoName(string weapon, int swing) => $"auto-{weapon ?? "unarmed"}-{(swing % 3 + 3) % 3 + 1}";

    private static Clip Read(string name, JsonElement json, Skeleton skeleton)
    {
        var tracks = new List<ClipTrack>();
        bool loop = json.TryGetProperty("loop", out JsonElement lp) && lp.ValueKind == JsonValueKind.True;
        if (json.TryGetProperty("bones", out JsonElement bones))
        {
            foreach (JsonProperty bone in bones.EnumerateObject())
            {
                int index = skeleton.IndexOf(bone.Name);
                if (index < 0) continue;
                foreach (JsonProperty channel in bone.Value.EnumerateObject())
                {
                    ClipChannel? which = channel.Name switch
                    {
                        "rot" => ClipChannel.Rot,
                        "x" => ClipChannel.X,
                        "y" => ClipChannel.Y,
                        "sx" => ClipChannel.Sx,
                        "sy" => ClipChannel.Sy,
                        _ => null,
                    };
                    if (which is null) continue;
                    var keys = channel.Value.EnumerateArray().Select(k => (T: k[0].GetDouble(), V: k[1].GetDouble(),
                        E: k.GetArrayLength() >= 3 && k[2].ValueKind == JsonValueKind.String ? ClipTrack.EaseNamed(k[2].GetString()) : null)).ToArray();
                    if (keys.Length == 0) continue;
                    double[] exactTimes = keys.Select(k => k.T).ToArray(), exactValues = keys.Select(k => k.V).ToArray();
                    double[] exactSlopes = ClipTrack.Slope(exactTimes, exactValues, loop);
                    float[] times = Array.ConvertAll(exactTimes, t => (float)t), values = Array.ConvertAll(exactValues, v => (float)v);
                    ClipEase?[] eases = keys.Any(k => k.E is not null) ? keys.Select(k => k.E).ToArray() : null;
                    tracks.Add(new ClipTrack(index, which.Value, times, values, Array.ConvertAll(exactSlopes, m => (float)m))
                    {
                        Eases = eases, ExactTimes = exactTimes, ExactValues = exactValues, ExactSlopes = exactSlopes,
                    });
                }
            }
        }
        float length = json.TryGetProperty("length", out JsonElement l) ? l.GetSingle() : 1f;
        ClipEase ease = json.TryGetProperty("ease", out JsonElement e) && e.ValueKind == JsonValueKind.String
            ? ClipTrack.EaseNamed(e.GetString()) ?? ClipEase.Smooth
            : ClipEase.Smooth;
        string[] front = json.TryGetProperty("front", out JsonElement f) && f.ValueKind == JsonValueKind.Array ? f.EnumerateArray().Select(b => b.GetString()).ToArray() : Array.Empty<string>();
        float speed = json.TryGetProperty("speed", out JsonElement sp) && sp.ValueKind == JsonValueKind.Number ? sp.GetSingle() : 0f;

        // Events: [t, name] or [t, name, arg]. Steps are the "step" events.
        var events = new List<ClipEvent>();
        if (json.TryGetProperty("events", out JsonElement evs) && evs.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement ev in evs.EnumerateArray())
            {
                if (ev.ValueKind != JsonValueKind.Array || ev.GetArrayLength() < 2 || ev[0].ValueKind != JsonValueKind.Number || ev[1].ValueKind != JsonValueKind.String) continue;
                string arg = ev.GetArrayLength() < 3 ? null : ev[2].ValueKind switch
                {
                    JsonValueKind.String => ev[2].GetString(),
                    JsonValueKind.Number => ev[2].GetRawText(),
                    _ => null,
                };
                events.Add(new ClipEvent(ev[0].GetSingle(), ev[1].GetString(), arg));
            }
        }
        events.Sort((a, b) => a.Time.CompareTo(b.Time));
        var steps = new List<float>();
        foreach (ClipEvent ev in events)
            if (ev.Name == ClipEvent.Step) steps.Add(ev.Time);

        var swaps = new List<ClipSwap>();
        if (json.TryGetProperty("swaps", out JsonElement sw) && sw.ValueKind == JsonValueKind.Array)
            foreach (JsonElement s in sw.EnumerateArray())
                if (s.GetArrayLength() >= 3) swaps.Add(new ClipSwap(s[0].GetSingle(), s[1].GetString(), s[2].GetString()));

        float blend = json.TryGetProperty("blend", out JsonElement bl) && bl.ValueKind == JsonValueKind.Number ? MathF.Max(0f, bl.GetSingle()) : Clip.DefaultBlend;
        var trails = new List<ClipTrail>();
        if (json.TryGetProperty("trail", out JsonElement tr) && tr.ValueKind == JsonValueKind.Array)
            foreach (JsonElement t in tr.EnumerateArray())
                if (t.ValueKind == JsonValueKind.Array && t.GetArrayLength() >= 2 && t[0].ValueKind == JsonValueKind.Number && t[1].ValueKind == JsonValueKind.Number)
                    trails.Add(new ClipTrail(t[0].GetSingle(), t[1].GetSingle(), t.GetArrayLength() >= 3 && t[2].ValueKind == JsonValueKind.String ? t[2].GetString() : "weapon"));

        var behind = new List<ClipBehind>();
        if (json.TryGetProperty("behind", out JsonElement bh))
            foreach (JsonElement window in bh.EnumerateArray())
            {
                float start = window[0].GetSingle(), end = window[1].GetSingle();
                string[] windowBones = window[2].EnumerateArray().Select(b => b.GetString()).ToArray();
                if (!float.IsFinite(start) || !float.IsFinite(end) || start < 0f || end <= start || end > length || windowBones.Any(b => skeleton.IndexOf(b) < 0))
                    throw new InvalidOperationException($"Clip {name} has an invalid behind window.");
                behind.Add(new ClipBehind(start, end, windowBones));
            }
        string[] beforeHead = json.TryGetProperty("layer", out JsonElement layer)
            ? layer.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String && p.Value.GetString() == "before-head").Select(p => p.Name).ToArray()
            : Array.Empty<string>();
        return new Clip(name, MathF.Max(0.01f, length), loop, ease, tracks, front, speed, steps, swaps)
            { Events = events, Blend = blend, Trails = trails, Behind = behind, BeforeHead = beforeHead };
    }
}

/// <summary>A clip swapping a bone's piece for another picture from a time on.</summary>
/// <param name="Time">Start time, in seconds into the clip.</param>
/// <param name="Bone">The bone whose piece it is.</param>
/// <param name="Part">The other picture: the piece "bone.part".</param>
public readonly record struct ClipSwap(float Time, string Bone, string Part);

/// <summary>A time window that draws its bones before the head.</summary>
public sealed record ClipBehind(float Start, float End, IReadOnlyList<string> Bones);

/// <summary>
/// Plays a clip on a figure: time, speed, and the pose it's blending from, so switching clips
/// (walk to idle, wind-up to strike) eases over the new clip's Blend instead of snapping.
/// </summary>
public sealed class ClipPlayer
{
    /// <summary>Default blend time for a clip change, in seconds.</summary>
    public const float Blend = Clip.DefaultBlend;

    private readonly BonePose[] _from, _sampled;
    private float _time, _speed = 1f, _blend = 1f, _blendLength = Blend;

    /// <summary>How long the clip has been playing, in seconds on the figure's clock. The blend is measured by this.</summary>
    private float _since;

    /// <summary>Creates a player for a skeleton, at rest.</summary>
    public ClipPlayer(Skeleton skeleton)
    {
        Pose = new BonePose[skeleton.Count];
        _from = new BonePose[skeleton.Count];
        _sampled = new BonePose[skeleton.Count];
        Array.Fill(Pose, BonePose.Rest);
    }

    /// <summary>The current clip, or null for the rest pose.</summary>
    public Clip Clip { get; private set; }

    /// <summary>Every bone's current pose.</summary>
    public BonePose[] Pose { get; }

    /// <summary>Whether a non-looping clip has reached its end (it holds the last pose).</summary>
    public bool Finished => Clip is { Loop: false } && _time >= Clip.Length;

    /// <summary>Seconds into the clip.</summary>
    public float Time => _time;

    /// <summary>Blend progress from 0 to 1, smoothed. 1 once only the clip is showing.</summary>
    public float Blended => _blend * _blend * (3f - 2f * _blend);

    /// <summary>
    /// Plays a clip from the start, blending from the current pose over the clip's Blend. If the clip
    /// is already playing only its speed changes, unless restart is set.
    /// </summary>
    /// <param name="clip">The clip.</param>
    /// <param name="speed">Playback speed.</param>
    /// <param name="restart">Whether to restart it if it's already playing (a second hit of the same swing, a second flinch).</param>
    /// <returns>Whether it started from the beginning.</returns>
    public bool Play(Clip clip, float speed = 1f, bool restart = false)
    {
        _speed = speed;
        if (clip == Clip && !restart) return false;
        Array.Copy(Pose, _from, Pose.Length);
        Clip = clip;
        _time = 0f;
        _since = 0f;
        _blendLength = clip?.Blend ?? Blend;
        _blend = _blendLength <= 0f ? 1f : 0f;
        Refresh();
        return true;
    }

    /// <summary>Advances the clip.</summary>
    /// <param name="seconds">Time since the last update. 0 during hit-stop.</param>
    public void Update(float seconds)
    {
        if (Clip is null) return;
        _time += seconds * _speed;
        if (Clip.Loop) _time %= Clip.Length;
        else _time = MathF.Min(_time, Clip.Length);
        if (_blendLength > 0f) _blend = MathF.Min(1f, _blend + seconds / _blendLength);
        _since += seconds;
        Refresh();
    }

    /// <summary>The pose at another time in the current clip, with the blend as of then. Used to sample a swing between frames (trail points).</summary>
    /// <param name="time">Seconds into the clip, near Time.</param>
    /// <param name="into">Filled with each bone's pose.</param>
    public void PoseAt(float time, BonePose[] into)
    {
        if (Clip is null)
        {
            Array.Fill(into, BonePose.Rest);
            return;
        }
        Clip.Sample(time, into);
        if (_blendLength <= 0f || _speed <= 0f) return;
        float b = MathHelper.Clamp(_blend - (_time - time) / _speed / _blendLength, 0f, 1f);
        float t = b * b * (3f - 2f * b);
        if (t >= 1f) return;
        for (int i = 0; i < into.Length; i++) into[i] = BonePose.Lerp(_from[i], into[i], t);
    }

    /// <summary>Raw blend progress (0 to 1) at an earlier time in the clip. Unlike PoseAt's, it stays right long after the blend ends.</summary>
    /// <param name="time">Seconds into the clip, at or before Time.</param>
    private float BlendAt(float time) =>
        Clip is null || _blendLength <= 0f || _speed <= 0f ? 1f : MathHelper.Clamp((_since - (_time - time) / _speed) / _blendLength, 0f, 1f);

    /// <summary>Whether the blend from the previous pose was done by an earlier time in the clip.</summary>
    /// <param name="time">Seconds into the clip, at or before Time.</param>
    public bool SettledAt(float time) => BlendAt(time) >= 1f;

    /// <summary>The pose at an earlier time in the clip with the blend as of then. Used for stepped drawing (the pixel look's 12 poses per second).</summary>
    /// <param name="time">Seconds into the clip, at or before Time.</param>
    /// <param name="into">Filled with each bone's pose.</param>
    public void PoseStepped(float time, BonePose[] into)
    {
        if (Clip is null)
        {
            Array.Fill(into, BonePose.Rest);
            return;
        }
        Clip.Sample(time, into);
        float b = BlendAt(time), t = b * b * (3f - 2f * b);
        if (t >= 1f) return;
        for (int i = 0; i < into.Length; i++) into[i] = BonePose.Lerp(_from[i], into[i], t);
    }

    private void Refresh()
    {
        if (Clip is null)
        {
            Array.Fill(Pose, BonePose.Rest);
            return;
        }
        Clip.Sample(_time, _sampled);
        float t = Blended;
        for (int i = 0; i < Pose.Length; i++) Pose[i] = t >= 1f ? _sampled[i] : BonePose.Lerp(_from[i], _sampled[i], t);
    }
}
