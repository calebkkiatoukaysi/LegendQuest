using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Dialogue;

/// <summary>
/// A parsed stage cue: its words interpreted once, so whatever plays it and the startup check read
/// it the same way.
/// </summary>
/// <remarks>
/// The forms are from build plan section 5.3, as the script writes them:
/// <code>
/// place x [xN] at spawn | beside y | on y | before y | over y | in-crowd [facing left|right]
/// walk x to spawn-or-y            face x y | left | right       travel-actor x map [spawn]
/// anim x clip [partner]            hold x socket item             drop x socket
/// light x-or-item [socket-or-item] state                          sigil you|soulbound|both state [1 frame]
/// show thing [at spawn]            hide thing                     swap x look
/// echo x [clip]                    reflection x delay s           trail x colour
/// backdrop id|off                  tint id|off                    camera spawn-or-y
/// fade in|out s                    shake 0-3                      slow factor
/// sfx id                           music track|none               wait s           board on|off
/// </code>
/// Sounds and songs are Sfx and Track members named by the cue word without hyphens (wall-break is
/// WallBreak), a tint is one of Tints, and a light state is one of the glows below. Cues only face
/// left or right. People and places stay as words. Whether they're on a map is up to whatever plays
/// the cue, or the startup check that knows the script's map.
/// </remarks>
public sealed class StageDirection
{
    /// <summary>Verbs that wait for everything before them to finish, and that everything after waits for (build plan section 5.2).</summary>
    public static readonly IReadOnlySet<string> Barriers = new HashSet<string> { "fade", "wait", "backdrop", "camera", "travel-actor", "slow" };

    /// <summary>Sockets something can be held in: a person's (03-art-overhaul.md section 3.4) and a prop's.</summary>
    public static readonly IReadOnlySet<string> Sockets = new HashSet<string>
    {
        "hand_front", "hand_back", "arm_back", "back", "belt_front", "belt_back", "pouch", "neck", "head", "shoulder", "float",
        "top", "seat", "arm",
    };

    /// <summary>Who a sigil cue can target: you, the Soul-Bound, or both.</summary>
    public static readonly IReadOnlySet<string> SigilBearers = new HashSet<string> { "you", "soulbound", Both };

    /// <summary>The id for everyone in the party.</summary>
    public const string Party = "party";

    /// <summary>The id for you and the Soul-Bound together.</summary>
    public const string Both = "both";

    /// <summary>The word that removes a backdrop or turns a light off.</summary>
    public const string Off = "off";

    /// <summary>The word a music cue uses to stop the music.</summary>
    public const string Silence = "none";

    /// <summary>Max shake strength.</summary>
    public const float MostShake = 3f;

    /// <summary>The glow each light cue state gives, or none for off. Legacy draws the glow around the person since the item isn't drawn.</summary>
    private static readonly Dictionary<string, Color?> Glows = new()
    {
        ["on"] = new Color(255, 214, 140),
        [Off] = null,
        ["gold"] = new Color(240, 200, 104),
        ["violet"] = new Color(178, 142, 255),
        ["violet-flare"] = new Color(206, 160, 255),
        ["gold-violet"] = new Color(222, 172, 214),
        ["red-black"] = new Color(150, 36, 40),
        ["green"] = new Color(140, 220, 140),
        ["pale"] = new Color(220, 228, 255),
    };

    /// <summary>An id as cues write it: lowercase, numbers and hyphens.</summary>
    private static readonly Regex Id = new("^[a-z0-9][a-z0-9_-]*$");

    /// <summary>How many copies a place cue makes: x and a number, from ×4.</summary>
    private static readonly Regex Copies = new("^x([0-9]+)$");

    private StageDirection(StageCue cue) => Cue = cue;

    /// <summary>The cue it was parsed from.</summary>
    public StageCue Cue { get; }

    /// <summary>The verb.</summary>
    public string Verb => Cue.Verb;

    /// <summary>Whether it's a barrier: everything before it finishes, then it runs, then what comes after.</summary>
    public bool IsBarrier => Barriers.Contains(Cue.Verb);

    /// <summary>The actor it's on (build plan section 5.4), or for light, swap, show and hide maybe a thing instead. Null for verbs that aren't on anyone.</summary>
    public string Actor { get; private set; }

    /// <summary>Where a place cue puts them.</summary>
    public CueSpot Spot { get; private set; }

    /// <summary>The target as written (a spawn name or someone's id): where a walk or camera goes, who a face turns to, or the spawn a show uses.</summary>
    public string Target { get; private set; }

    /// <summary>Which way a place or face cue turns them, or null to leave it (or face Target).</summary>
    public CueFacing? Facing { get; private set; }

    /// <summary>How many copies a place cue makes, or 0 for just one.</summary>
    public int Count { get; private set; }

    /// <summary>The clip an anim or echo plays, or null.</summary>
    public string Clip { get; private set; }

    /// <summary>Who or what an anim is aimed at, or null.</summary>
    public string Partner { get; private set; }

    /// <summary>The socket a hold fills or a drop empties, or the socket or item a light targets (null if none).</summary>
    public string Socket { get; private set; }

    /// <summary>The item a hold puts in the socket.</summary>
    public string Item { get; private set; }

    /// <summary>A light's glow, or null for off.</summary>
    public Color? Glow { get; private set; }

    /// <summary>What a sigil cue does to the sigil.</summary>
    public SigilState Sigil { get; private set; }

    /// <summary>Whether a sigil cue is just a one-frame flash.</summary>
    public bool OneFrame { get; private set; }

    /// <summary>The cue's number: seconds for a fade or wait, shake strength, slow factor, or reflection delay.</summary>
    public float Number { get; private set; }

    /// <summary>Whether a fade is in from black instead of out to black.</summary>
    public bool FadesIn { get; private set; }

    /// <summary>The sound an sfx cue plays.</summary>
    public Sfx Sound { get; private set; }

    /// <summary>The song a music cue plays, or null to stop the music.</summary>
    public Track? Song { get; private set; }

    /// <summary>A tint cue's color, or null to go back to the map's own.</summary>
    public Color? Tint { get; private set; }

    /// <summary>The map a travel-actor goes to.</summary>
    public string Map { get; private set; }

    /// <summary>The spawn a travel-actor arrives at. Defaults to start.</summary>
    public string Spawn { get; private set; }

    /// <summary>The look a swap changes them to.</summary>
    public string Look { get; private set; }

    /// <summary>Parses a cue.</summary>
    /// <param name="cue">The cue.</param>
    /// <param name="direction">The result, if it's valid.</param>
    /// <param name="problem">What's wrong with its words, if it isn't.</param>
    /// <returns>Whether it's valid.</returns>
    public static bool TryRead(StageCue cue, out StageDirection direction, out string problem)
    {
        direction = null;
        problem = cue.Problem();
        if (problem is not null) return false;

        var read = new StageDirection(cue);
        problem = read.Fill(cue.Args);
        if (problem is not null) return false;

        direction = read;
        return true;
    }

    /// <summary>Parses its words, by verb.</summary>
    /// <returns>What's wrong with them, or null.</returns>
    private string Fill(IReadOnlyList<string> args)
    {
        switch (Verb)
        {
            case "place":
                return Place(args);

            case "walk":
                if (args.Count != 3 || args[1] != "to") return "isn't walk, who, to, then a spawn or someone";
                Actor = args[0];
                Target = args[2];
                return Ids(Actor, Target);

            case "face":
                if (args.Count != 2) return "isn't face, who, then someone, left or right";
                Actor = args[0];
                if (ReadFacing(args[1]) is CueFacing way) Facing = way;
                else Target = args[1];
                return Ids(Actor, Target);

            case "travel-actor":
                if (args.Count is < 2 or > 3) return "isn't travel-actor, who, a map, and a spawn there if not its start";
                Actor = args[0];
                Map = args[1];
                Spawn = args.Count == 3 ? args[2] : ZoneLoader.StartSpawn;
                return Ids(Actor, Map, Spawn);

            case "anim":
                if (args.Count is < 2 or > 3) return "isn't anim, who, a clip, and who or what it's at if anyone";
                Actor = args[0];
                Clip = args[1];
                Partner = args.Count == 3 ? args[2] : null;
                return Ids(Actor, Clip, Partner);

            case "hold":
                if (args.Count != 3) return "isn't hold, who, a socket, then the item";
                Actor = args[0];
                Socket = args[1];
                Item = args[2];
                return Sockets.Contains(Socket) ? Ids(Actor, Item) : $"holds it in {Socket}, which isn't a socket";

            case "drop":
                if (args.Count != 2) return "isn't drop, who, then a socket";
                Actor = args[0];
                Socket = args[1];
                return Sockets.Contains(Socket) ? Ids(Actor) : $"empties {Socket}, which isn't a socket";

            case "light":
                if (args.Count is < 2 or > 3) return "isn't light, who or what, the socket or item if it's someone's, then a state";
                if (!Glows.TryGetValue(args[^1], out Color? glow)) return $"lights it {args[^1]}, which isn't a light's state ({string.Join(", ", Glows.Keys)})";
                Actor = args[0];
                Socket = args.Count == 3 ? args[1] : null;
                Glow = glow;
                return Ids(Actor, Socket);

            case "sigil":
                if (args.Count is not (2 or 4) || args.Count == 4 && (args[2] != "1" || args[3] != "frame"))
                    return "isn't sigil, you, soulbound or both, a state, and 1 frame if it's only a flash";
                if (!SigilBearers.Contains(args[0])) return $"is on {args[0]}, and a sigil's only on you, soulbound or both";
                if (!TryEnum(args[1], out SigilState state)) return $"sets the sigil {args[1]}, which isn't one of its states";
                Actor = args[0];
                Sigil = state;
                OneFrame = args.Count == 4;
                return null;

            case "show":
                if (args.Count != 1 && (args.Count != 3 || args[1] != "at")) return "isn't show, what, and at a spawn if it's to go somewhere";
                Actor = args[0];
                Target = args.Count == 3 ? args[2] : null;
                return Ids(Actor, Target);

            case "hide":
                if (args.Count != 1) return "isn't hide, then what";
                Actor = args[0];
                return Ids(Actor);

            case "swap":
                if (args.Count != 2) return "isn't swap, who, then the look";
                Actor = args[0];
                Look = args[1];
                return Ids(Actor, Look);

            case "echo":
                if (args.Count is < 1 or > 2) return "isn't echo, who, and a clip if they're doing something";
                Actor = args[0];
                Clip = args.Count == 2 ? args[1] : null;
                return Ids(Actor, Clip);

            case "reflection":
                if (args.Count != 3 || args[1] != "delay" || !TryNumber(args[2], out float delay))
                    return "isn't reflection, who, delay, then seconds";
                Actor = args[0];
                Number = delay;
                return Ids(Actor);

            case "trail":
                if (args.Count != 2) return "isn't trail, who, then a colour";
                Actor = args[0];
                return Ids(Actor, args[1]);

            case "backdrop":
                return args.Count == 1 ? Ids(args[0]) : "isn't backdrop, then a backdrop's id or off";

            case "tint":
                if (args.Count != 1) return "isn't tint, then a tint's id or off";
                if (args[0] == Tints.Off) return null;
                if (!Tints.Exists(args[0])) return $"tints it {args[0]}, which isn't one of Tints";
                Tint = Tints.Get(args[0]);
                return null;

            case "camera":
                if (args.Count != 1) return "isn't camera, then a spawn or someone";
                Target = args[0];
                return Ids(Target);

            case "fade":
                if (args.Count != 2 || args[0] is not ("in" or "out") || !TryNumber(args[1], out float fade))
                    return "isn't fade, in or out, then seconds";
                FadesIn = args[0] == "in";
                Number = fade;
                return null;

            case "shake":
                if (args.Count != 1 || !TryNumber(args[0], out float shake) || shake <= 0f || shake > MostShake)
                    return $"isn't shake, then how hard, more than 0 and up to {MostShake}";
                Number = shake;
                return null;

            case "slow":
                if (args.Count != 1 || !TryNumber(args[0], out float slow) || slow <= 0f)
                    return "isn't slow, then how slow, more than 0 (1 puts it back)";
                Number = slow;
                return null;

            case "sfx":
                if (args.Count != 1) return "isn't sfx, then the sound";
                if (!TryEnum(args[0], out Sfx sound)) return $"plays {args[0]}, which isn't one of Sfx";
                Sound = sound;
                return null;

            case "music":
                if (args.Count != 1) return "isn't music, then a song or none";
                if (args[0] == Silence) return null;
                if (!TryEnum(args[0], out Track song)) return $"plays {args[0]}, which isn't one of Track";
                Song = song;
                return null;

            case "wait":
                if (args.Count != 1 || !TryNumber(args[0], out float wait)) return "isn't wait, then seconds";
                Number = wait;
                return null;

            case "board":
                return args.Count == 1 && (args[0] is "on" or Off) ? null : "isn't board, then on or off";

            default:
                return $"says {Verb}, which isn't a cue's verb";
        }
    }

    /// <summary>A place cue: who, how many copies, where, and which way they face.</summary>
    /// <returns>What's wrong with it, or null.</returns>
    private string Place(IReadOnlyList<string> args)
    {
        const string Form = "isn't place, who, xN for copies, then at a spawn, beside someone, on, before or over something, or in-crowd, then facing left or right if it says";
        int at = 1;
        Actor = args[0];
        if (args.Count > at && Copies.Match(args[at]) is { Success: true } copies)
        {
            Count = int.Parse(copies.Groups[1].Value, CultureInfo.InvariantCulture);
            if (Count < 2) return "makes fewer than two copies; one is placed without an xN";
            at++;
        }

        if (args.Count > at && args[at] == "in-crowd")
        {
            Spot = CueSpot.Crowd;
            at++;
        }
        else if (args.Count > at + 1 && ReadSpot(args[at]) is CueSpotKind kind)
        {
            Spot = new CueSpot(kind, args[at + 1]);
            at += 2;
        }
        else
        {
            return Form;
        }

        if (args.Count == at) return Ids(Actor, Spot.Name);
        if (args.Count != at + 2 || args[at] != "facing" || ReadFacing(args[at + 1]) is not CueFacing way) return Form;
        Facing = way;
        return Ids(Actor, Spot.Name);
    }

    /// <summary>The spot kind for the word before a place cue's spot, or null if it isn't one.</summary>
    private static CueSpotKind? ReadSpot(string word) => word switch
    {
        "at" => CueSpotKind.Spawn,
        "beside" => CueSpotKind.Beside,
        "on" => CueSpotKind.On,
        "before" => CueSpotKind.Before,
        "over" => CueSpotKind.Over,
        _ => null,
    };

    /// <summary>Left or right, or null for any other word.</summary>
    private static CueFacing? ReadFacing(string word) => word switch
    {
        "left" => CueFacing.Left,
        "right" => CueFacing.Right,
        _ => null,
    };

    /// <summary>What's wrong with words that should be ids (nulls are skipped), or null.</summary>
    private static string Ids(params string[] words)
    {
        foreach (string word in words)
            if (word is not null && !Id.IsMatch(word)) return $"has {word} where an id goes";
        return null;
    }

    /// <summary>A number as cues write it (0.6 or 2). No sign, so never negative.</summary>
    private static bool TryNumber(string word, out float number) =>
        float.TryParse(word, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number);

    /// <summary>An enum member from a cue word: wall-break is WallBreak. Names only, numbers don't count.</summary>
    private static bool TryEnum<T>(string word, out T value) where T : struct, Enum
    {
        value = default;
        if (!Id.IsMatch(word) || char.IsDigit(word[0])) return false;

        string name = string.Concat(Array.ConvertAll(word.Split('-'), part => part.Length == 0 ? part : char.ToUpperInvariant(part[0]) + part[1..]));
        return Enum.TryParse(name, out value) && Enum.IsDefined(value);
    }
}
