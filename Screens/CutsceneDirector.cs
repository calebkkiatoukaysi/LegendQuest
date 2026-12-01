using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Audio;
using LegendQuest.Dialogue;
using LegendQuest.Save;
using LegendQuest.Story;

namespace LegendQuest.Screens;

/// <summary>
/// Plays a line's stage cues before the line shows (build plan §5): placing and walking actors, clips,
/// the camera, fades and sounds.
/// </summary>
/// <remarks>
/// <para>
/// Timing follows §5.2. Each actor has their own queue: a cue waits for that actor's previous cue to
/// finish (only walks and clips take time), and cues on different actors run together, so "anim
/// soulbound strike" and "anim crane die" play at once. Cues on nobody (sound, tint, shake) run right
/// away. Fade, wait, backdrop, camera, travel-actor and slow are barriers: they wait for everything
/// before them, and everything after waits for them. The line shows when nothing is left. Skip jumps
/// every remaining cue to its end, without sounds. A cue's {if …} is checked when the line comes up,
/// and cues whose conditions fail are skipped.
/// </para>
/// <para>
/// This class owns the clock and ordering; the world is left to an ICutsceneStage, so nothing here
/// knows about tiles. Fades, sounds and music are handled here (the dialogue screen draws the fade
/// over the painting and under the panel), and so is slow, which slows both this clock and the stage's.
/// Hold and drop go in the save's sockets. With no stage (creation screen scripts, which aren't on a
/// map) world cues quietly do nothing, but fades, waits, sounds and backdrops still play. A cue that
/// can't play (bad syntax, or it names someone or somewhere not present) is logged and skipped; the
/// startup check means that only happens for someone the flags removed from the map.
/// </para>
/// </remarks>
public sealed class CutsceneDirector
{
    /// <summary>Tint fade time in seconds (03b-world-art.md §5).</summary>
    private const float TintSeconds = 0.6f;

    private readonly ICutsceneStage _stage;
    private readonly SaveData _game;
    private readonly AudioManager _audio;
    private readonly string _script;

    /// <summary>Cues not started yet, in order.</summary>
    private readonly Queue<StageDirection> _pending = new();

    /// <summary>Cues waiting for an actor's previous cue to finish, in order, with the actors they're on.</summary>
    private readonly List<(StageDirection Cue, IReadOnlyList<string> Keys)> _waiting = new();

    /// <summary>Actors holding a clip pose, and time left before their next cue can run.</summary>
    private readonly Dictionary<string, float> _posing = new();

    /// <summary>Actors still walking to where a walk sent them, and who to face on arrival, if anyone.</summary>
    private readonly HashSet<string> _walking = new();
    private readonly Dictionary<string, string> _faceAfter = new();

    /// <summary>The current barrier, if any, and how long it's been running.</summary>
    private StageDirection _barrier;
    private float _barrierClock;

    /// <summary>Fade start and end: 0 is clear, 1 is black.</summary>
    private float _fadeFrom;
    private float _fadeTo;

    /// <summary>Scene clock speed: 1, or whatever a slow cue sets.</summary>
    private float _speed = 1f;

    /// <summary>Whether it's jumping everything to its end for a skip (no sounds).</summary>
    private bool _skipping;

    /// <summary>Which line the cues belong to, for the log.</summary>
    private string _where;

    /// <summary>Sets up a conversation's cues.</summary>
    /// <param name="stage">Where they play, or null for a conversation not over a map.</param>
    /// <param name="game">The game, for cue conditions and sockets.</param>
    /// <param name="audio">Where sounds and music go.</param>
    /// <param name="script">The script id, for the log.</param>
    public CutsceneDirector(ICutsceneStage stage, SaveData game, AudioManager audio, string script)
    {
        _stage = stage;
        _game = game;
        _audio = audio;
        _script = script;
    }

    /// <summary>Raised on a backdrop cue: the line's painting goes up behind the scene now instead of when the line shows.</summary>
    /// <remarks>The script compiler already put the backdrop's painting on the line (Painting), if it exists, so that's what shows.</remarks>
    public event Action Backdrop;

    /// <summary>How faded to black the screen is from fade cues, 0 to 1.</summary>
    public float Blackout { get; private set; }

    /// <summary>Whether any cue is still pending or running. The line waits until this is false.</summary>
    public bool Playing => _pending.Count > 0 || _waiting.Count > 0 || _barrier is not null || _posing.Count > 0 || _walking.Count > 0;

    /// <summary>Starts a line's cues (or the closing cues), after releasing the last line's poses.</summary>
    /// <param name="cues">The cues, in order.</param>
    /// <param name="where">Which line they're for, for the log: its id or its position in the script.</param>
    public void Play(IReadOnlyList<StageCue> cues, string where)
    {
        _where = where;
        _stage?.EndGestures();
        foreach (StageCue cue in cues)
        {
            if (!StageDirection.TryRead(cue, out StageDirection direction, out string problem)) Log(cue, problem);
            else if (cue.Conditions.All(condition => condition.Holds(_game))) _pending.Enqueue(direction);
        }
        Pump();
    }

    /// <summary>Advances the clock: the stage, the fade, poses, walking, then starts whatever can start.</summary>
    /// <param name="seconds">Frame length.</param>
    public void Update(float seconds)
    {
        float time = seconds * _speed;
        _stage?.Advance(time);

        foreach (string key in _posing.Keys.ToList())
        {
            _posing[key] -= time;
            if (_posing[key] <= 0f) _posing.Remove(key);
        }
        foreach (string key in _walking.ToList())
            if (!_stage.IsWalking(key)) Arrived(key);

        if (_barrier is not null)
        {
            _barrierClock += time;
            if (_barrier.Verb == "fade")
                Blackout = MathHelper.Lerp(_fadeFrom, _fadeTo, _barrier.Number <= 0f ? 1f : MathHelper.Clamp(_barrierClock / _barrier.Number, 0f, 1f));
        }
        Pump();
    }

    /// <summary>Jumps every pending or running cue to its end: actors at their targets, fade done, camera there. Pending sounds don't play.</summary>
    public void Skip()
    {
        if (!Playing) return;
        _skipping = true;
        Settle();
        Pump();
        _skipping = false;
    }

    /// <summary>The conversation is over: the stage releases what the scene added, and time goes back to normal speed.</summary>
    public void End()
    {
        _stage?.Wrap();
        _speed = 1f;
    }

    /// <summary>Starts whatever can start: waiting cues whose actors are free, then the next cues in order, up to a barrier that must wait or is running.</summary>
    private void Pump()
    {
        while (true)
        {
            if (StartWaiting()) continue;

            if (_barrier is not null)
            {
                if (!_skipping && !BarrierDone()) return;
                if (_barrier.Verb == "fade") Blackout = _fadeTo;
                _barrier = null;
            }

            if (_pending.Count == 0) return;

            StageDirection next = _pending.Peek();
            if (next.IsBarrier)
            {
                if (Busy()) return;
                _pending.Dequeue();
                _barrier = next;
                _barrierClock = 0f;
                Start(next, Keys(next));
                continue;
            }

            _pending.Dequeue();
            IReadOnlyList<string> keys = Keys(next);
            if (keys.Any(key => Busy(key) || _waiting.Exists(waiting => waiting.Keys.Contains(key)))) _waiting.Add((next, keys));
            else Start(next, keys);
        }
    }

    /// <summary>Starts the first waiting cue whose actors are free and that no earlier waiting cue blocks.</summary>
    /// <returns>True if one started.</returns>
    private bool StartWaiting()
    {
        for (int i = 0; i < _waiting.Count; i++)
        {
            (StageDirection cue, IReadOnlyList<string> keys) = _waiting[i];
            if (keys.Any(Busy) || _waiting.Take(i).Any(earlier => earlier.Keys.Intersect(keys).Any())) continue;

            _waiting.RemoveAt(i);
            Start(cue, keys);
            return true;
        }
        return false;
    }

    /// <summary>Whether the current barrier is done: fades and waits when their time is up, the camera when it arrives, the rest immediately.</summary>
    private bool BarrierDone() => _barrier.Verb switch
    {
        "fade" or "wait" => _barrierClock >= _barrier.Number,
        "camera" => _stage is null || !_stage.CameraMoving,
        _ => true,
    };

    /// <summary>Whether any actor is busy with a cue, or a cue is waiting on them.</summary>
    private bool Busy() => _waiting.Count > 0 || _posing.Count > 0 || _walking.Count > 0;

    /// <summary>Whether an actor is busy with a cue: walking or holding a pose.</summary>
    private bool Busy(string key) => _posing.ContainsKey(key) || _walking.Contains(key);

    /// <summary>The actors a cue is on, one key each, for their queues. Empty for a cue on nobody or with no stage. A light on an item is on whoever is holding it.</summary>
    private IReadOnlyList<string> Keys(StageDirection cue)
    {
        if (_stage is null || cue.Actor is null || cue.Verb == "sigil") return Array.Empty<string>();

        IReadOnlyList<string> keys = _stage.Actors(cue.Actor);
        if (keys.Count == 0 && cue.Verb == "light" && Holder(cue.Actor) is string holder) return new[] { holder };
        return keys;
    }

    /// <summary>Runs a cue. During a skip, whatever it starts jumps to its end right away.</summary>
    private void Start(StageDirection cue, IReadOnlyList<string> keys)
    {
        switch (cue.Verb)
        {
            case "fade":
                _fadeFrom = cue.FadesIn ? 1f : Blackout;
                _fadeTo = cue.FadesIn ? 0f : 1f;
                Blackout = _fadeFrom;
                break;

            case "slow":
                _speed = cue.Number;
                break;

            case "backdrop":
                Backdrop?.Invoke();
                break;

            case "sfx":
                if (!_skipping) _audio.Play(cue.Sound);
                break;

            case "music":
                if (cue.Song is Track song) _audio.PlaySong(song);
                else _audio.StopSong();
                break;

            case "wait":
            case "board":
            case "reflection":
            case "trail":
                // A wait is just the clock; the board is already on the line (DialogueNode.Board); Legacy draws no reflection or trail.
                break;

            case "hold":
            case "drop":
                Hold(cue, keys);
                break;

            default:
                if (_stage is not null) OnStage(cue, keys);
                break;
        }

        if (_skipping) Settle();
    }

    /// <summary>Runs a cue that acts on the stage.</summary>
    private void OnStage(StageDirection cue, IReadOnlyList<string> keys)
    {
        switch (cue.Verb)
        {
            case "place":
                if (!_stage.Place(cue.Actor, cue.Spot, cue.Facing, cue.Count))
                    Log(cue.Cue, $"puts {cue.Actor} where they can't go: they aren't here and can't be brought on, or {cue.Spot.Name ?? "the crowd"} isn't here");
                break;

            case "walk":
                Walk(cue, keys);
                break;

            case "face":
                if (keys.Count == 0) Missing(cue, cue.Actor);
                else if (cue.Facing is CueFacing way) _stage.Face(cue.Actor, way);
                else if (_stage.Actors(cue.Target).Count > 0) _stage.FaceToward(cue.Actor, cue.Target);
                else Missing(cue, cue.Target);
                break;

            case "travel-actor":
                if (keys.Count == 0) Missing(cue, cue.Actor);
                else _stage.TravelActor(cue.Actor, cue.Map, cue.Spawn);
                break;

            case "anim":
                if (keys.Count == 0)
                {
                    Missing(cue, cue.Actor);
                    break;
                }
                Pose(keys, _stage.Animate(cue.Actor, cue.Clip, cue.Partner));
                break;

            case "light":
                // On an actor, or on an item (which Legacy doesn't draw): whoever holds it glows, or nobody if nobody does.
                foreach (string key in keys) _stage.Glow(key, cue.Glow);
                if (keys.Count == 0 && !KeyItems.Exists(cue.Actor)) Missing(cue, cue.Actor);
                break;

            case "sigil":
                _stage.Sigil(cue.Sigil, cue.OneFrame);
                break;

            case "show":
                Vector2? at = null;
                if (cue.Target is not null)
                {
                    if (!_stage.TryGetSpawn(cue.Target, out Vector2 spawn))
                    {
                        Missing(cue, cue.Target);
                        break;
                    }
                    at = spawn;
                }
                if (!_stage.Show(cue.Actor, at)) Missing(cue, cue.Actor);
                break;

            case "hide":
                if (!_stage.Hide(cue.Actor)) Missing(cue, cue.Actor);
                break;

            case "swap":
                // Alternate item images (Brannock's shield with more names) aren't drawn in Legacy.
                if (KeyItems.Exists(cue.Actor) || Holder(cue.Actor) is not null) break;
                if (keys.Count == 0) Missing(cue, cue.Actor);
                else if (!_stage.Swap(cue.Actor, cue.Look)) Missing(cue, cue.Look);
                break;

            case "echo":
                if (keys.Count == 0 && !_stage.Place(cue.Actor, CueSpot.Crowd, null, 0))
                {
                    Missing(cue, cue.Actor);
                    break;
                }
                _stage.Echo(cue.Actor);
                if (cue.Clip is not null) Pose(_stage.Actors(cue.Actor), _stage.Animate(cue.Actor, cue.Clip, null));
                break;

            case "tint":
                _stage.Tint(cue.Tint, _skipping ? 0f : TintSeconds);
                break;

            case "camera":
                if (Where(cue.Target) is Vector2 look) _stage.Camera(look);
                else Missing(cue, cue.Target);
                break;

            case "shake":
                _stage.Shake(cue.Number);
                break;
        }
    }

    /// <summary>Starts an actor walking: to a spawn, or next to someone and then facing them.</summary>
    private void Walk(StageDirection cue, IReadOnlyList<string> keys)
    {
        if (keys.Count == 0)
        {
            Missing(cue, cue.Actor);
            return;
        }

        bool toSomeone = !_stage.TryGetSpawn(cue.Target, out Vector2 to);
        if (toSomeone && (_stage.Actors(cue.Target).Count == 0 || !_stage.TryGetSpot(new CueSpot(CueSpotKind.Beside, cue.Target), out to)))
        {
            Missing(cue, cue.Target);
            return;
        }

        _stage.Walk(cue.Actor, to);
        foreach (string key in keys)
        {
            _walking.Add(key);
            if (toSomeone) _faceAfter[key] = cue.Target;
        }
    }

    /// <summary>Keeps the actors a clip is on busy for its duration.</summary>
    private void Pose(IReadOnlyList<string> keys, float seconds)
    {
        if (seconds <= 0f || _skipping) return;
        foreach (string key in keys) _posing[key] = seconds;
    }

    /// <summary>Puts an item in a socket, or empties one, for every actor the cue is on. It's stored in the save so it shows however they're drawn. Legacy draws nothing for it.</summary>
    private void Hold(StageDirection cue, IReadOnlyList<string> keys)
    {
        if (_stage is null) return;
        if (keys.Count == 0)
        {
            Missing(cue, cue.Actor);
            return;
        }

        foreach (string key in keys)
        {
            if (!_game.Sockets.TryGetValue(key, out Dictionary<string, string> held)) _game.Sockets[key] = held = new Dictionary<string, string>();
            if (cue.Verb == "hold") held[cue.Socket] = cue.Item;
            else held.Remove(cue.Socket);
            if (held.Count == 0) _game.Sockets.Remove(key);
        }
    }

    /// <summary>The actor on stage holding an item in a socket, or null.</summary>
    private string Holder(string item)
    {
        foreach ((string key, Dictionary<string, string> held) in _game.Sockets)
            if (held.ContainsValue(item) && _stage.Actors(key).Count > 0) return key;
        return null;
    }

    /// <summary>Where a camera cue looks: a spawn, or the named actor.</summary>
    private Vector2? Where(string target)
    {
        if (_stage.TryGetSpawn(target, out Vector2 spawn)) return spawn;
        if (_stage.Actors(target).Count > 0 && _stage.TryGetSpot(new CueSpot(CueSpotKind.On, target), out Vector2 at)) return at;
        return null;
    }

    /// <summary>An actor reached where a walk sent them: they turn to face whoever they walked up to.</summary>
    private void Arrived(string key)
    {
        _walking.Remove(key);
        if (_faceAfter.Remove(key, out string other) && _stage.Actors(other).Count > 0) _stage.FaceToward(key, other);
    }

    /// <summary>Jumps everything running to its end: stage walking and camera, and poses.</summary>
    private void Settle()
    {
        _stage?.Finish();
        foreach (string key in _walking.ToList()) Arrived(key);
        _posing.Clear();
    }

    /// <summary>Logs a cue that can't play because someone or something it names isn't here.</summary>
    private void Missing(StageDirection cue, string id) => Log(cue.Cue, $"names {id}, who or which isn't here");

    /// <summary>Logs a cue that can't play, worded the same as the startup check.</summary>
    private void Log(StageCue cue, string problem) =>
        Console.Error.WriteLine($"Dialogue {_script}: {_where} has a cue, {cue.Verb} {string.Join(' ', cue.Args)}, that {problem}.");
}
