using System;
using Microsoft.Xna.Framework;
using LegendQuest.Collisions;
using LegendQuest.World;

namespace LegendQuest.Characters;

/// <summary>
/// A non-party character standing in a room: their figure, foot box and current speech line.
/// </summary>
/// <remarks>
/// Based on LobbyNpc from The Black Box. Most stand still, glance left and right every few seconds,
/// and turn to face you when you talk to them. Wanderers stroll mostly sideways now and then
/// (RoomWalker.Stroll picks where), rest, look around and move again. Patrols walk to each end of
/// their stretch and back, resting at the ends, and turn early if blocked. The screen does the
/// walking so they collide like the player. Lines show over their head for a few seconds unless
/// they have a conversation instead. Multiple lines are said in turn, and they sometimes say one
/// on their own if the screen allows it. Creatures use this too in their own shape.
/// </remarks>
public class Npc
{
    /// <summary>About how long they look one way before turning.</summary>
    private const float GlanceSeconds = 3.2f;

    /// <summary>How long they keep facing you after you talk to them.</summary>
    private const float AttentionSeconds = 5f;

    /// <summary>How long a line stays up, plus a bit per letter, and how long it takes to fade.</summary>
    private const float LineSeconds = 2.2f;
    private const float LineSecondsPerLetter = 0.05f;
    private const float LineFadeSeconds = 0.4f;

    /// <summary>Shortest and longest quiet time between unprompted lines.</summary>
    private const float QuietestSeconds = 9f;
    private const float ChattiestSeconds = 18f;

    /// <summary>Stroll speed in art pixels per second. Slower than the player walks.</summary>
    public const float StrollSpeed = 24f;

    /// <summary>About how long they rest between strolls.</summary>
    private const float RestSeconds = 3f;

    /// <summary>Extra time to keep heading somewhere past the expected walk time before giving up. Usually something's in the way.</summary>
    private const float GiveUpSeconds = 5f;

    /// <summary>Directions they glance. Everyone faces left or right.</summary>
    private static readonly Direction[] Glances = { Direction.Left, Direction.Right };

    private readonly Random _random;
    private readonly RoomWalker _floor;
    private float _glanceClock;
    private float _lineClock;
    private float _restClock;
    private float _tryClock;
    private float _quietClock;
    private Vector2? _heading;

    /// <summary>Which end of the patrol they're walking to next.</summary>
    private bool _patrolRight;

    /// <summary>The current line, which line is next, and whether it was unprompted.</summary>
    private string _line;
    private int _nextLine;
    private bool _unprompted;

    /// <summary>Where they're strolling to, or null if standing.</summary>
    public Vector2? Heading => _heading;

    /// <summary>Whether they wander or patrol, so they never stay put long enough to path around.</summary>
    public bool Moves => Definition.Wander > 0f || Definition.Patrol is not null;

    /// <summary>Their definition from the zone.</summary>
    public MapNpc Definition { get; }

    /// <summary>Their figure, in a person's or creature's shape.</summary>
    public WalkerSprite Walker { get; }

    /// <summary>Their foot box. Nobody can walk through it.</summary>
    public BoundingRectangle Footprint => FootprintAt(Walker.Position);

    /// <summary>The line over their head, or null if they aren't saying anything.</summary>
    public string Line => _lineClock > 0f ? _line : null;

    /// <summary>Line opacity, 0 to 1, so it fades out.</summary>
    public float LineAlpha => MathHelper.Clamp(_lineClock / LineFadeSeconds, 0f, 1f);

    /// <summary>Whether the current line is unprompted.</summary>
    public bool Chattering => Line is not null && _unprompted;

    /// <summary>Set by the room's layout while a line you asked for has nowhere to show (a toast is over it), so it waits instead of running out.</summary>
    public bool LineWaiting { get; set; }

    /// <summary>Whether they've been quiet long enough to say something unprompted, have lines, and aren't already talking.</summary>
    public bool ReadyToChatter => _quietClock <= 0f && Definition.Say.Count > 0 && Line is null;

    /// <summary>Places an NPC on a room's floor from the zone data.</summary>
    /// <param name="definition">Who and where, from the zone.</param>
    /// <param name="floor">The room's walker, which picks stroll targets.</param>
    public Npc(MapNpc definition, RoomWalker floor)
    {
        Definition = definition;
        _floor = floor;
        Walker = new WalkerSprite
        {
            Shape = definition.Creature is null ? WalkerShape.Person : Creatures.Get(definition.Creature).Shape,
            Position = definition.Feet,
            Facing = definition.Facing,
        };

        // Seeded from the id so they act the same every time. Can't use string.GetHashCode since
        // .NET randomizes it every run.
        int seed = 17;
        foreach (char c in definition.Id) seed = seed * 31 + c;
        _random = new Random(seed);
        _glanceClock = GlanceSeconds * (0.5f + (float)_random.NextDouble());
        _restClock = RestSeconds * (0.5f + (float)_random.NextDouble());
        if (definition.Patrol is (float left, float right)) _patrolRight = definition.Feet.X - left < right - definition.Feet.X;
        WaitToChatter();
    }

    /// <summary>
    /// Glances around unless just spoken to, sets off on patrol or a stroll after resting, and runs the
    /// speech and quiet timers.
    /// </summary>
    public void Update(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (!LineWaiting) _lineClock = MathF.Max(0f, _lineClock - seconds);
        _quietClock = MathF.Max(0f, _quietClock - seconds);

        if (_heading is not null)
        {
            _tryClock -= seconds;
            if (_tryClock <= 0f) Arrive();
            Walker.Update(gameTime);
            return;
        }

        if (Moves)
        {
            _restClock -= seconds;
            if (_restClock <= 0f) SetOff();
        }

        _glanceClock -= seconds;
        if (_glanceClock <= 0f)
        {
            _glanceClock = GlanceSeconds * (0.6f + (float)_random.NextDouble() * 0.8f);
            Walker.Facing = Glances[_random.Next(Glances.Length)];
            if (FidgetDice.Next(FidgetOneIn) == 0) Gesture(Fidgets[FidgetDice.Next(Fidgets.Length)]);
        }

        Walker.Update(gameTime);
    }

    /// <summary>Foot box with the feet at a point. A person's matches the player's size, a creature's matches its width.</summary>
    /// <param name="feet">The point, in world pixels.</param>
    public BoundingRectangle FootprintAt(Vector2 feet)
    {
        Vector2 size = Walker.Shape.Footprint;
        return new BoundingRectangle(feet.X - size.X / 2f, feet.Y - size.Y, size.X, size.Y);
    }

    /// <summary>Stops and rests for a while after arriving or giving up. A patrol turns around next.</summary>
    public void Arrive()
    {
        if (_heading is not null && Definition.Patrol is not null) _patrolRight = !_patrolRight;
        _heading = null;
        Walker.IsWalking = false;
        _restClock = RestSeconds * (0.6f + (float)_random.NextDouble() * 0.8f);
    }

    /// <summary>Sets off: a patrol toward the end it's facing, anyone else on a stroll near where they were placed.</summary>
    private void SetOff()
    {
        Vector2 home = Definition.Feet;
        if (Definition.Patrol is (float left, float right))
        {
            _heading = new Vector2(_patrolRight ? right : left, home.Y);
        }
        else
        {
            _heading = _floor.Stroll(home, Definition.Wander, _random);
        }
        _tryClock = Vector2.Distance(Walker.Position, _heading.Value) / StrollSpeed + GiveUpSeconds;
    }

    /// <summary>Stops, turns to face the speaker, and says their next line if asked to.</summary>
    /// <param name="speaker">The speaker's feet position.</param>
    /// <param name="say">Whether to show the line over their head. False when there's a conversation instead.</param>
    public void TalkTo(Vector2 speaker, bool say)
    {
        Walker.Face(speaker);
        Walker.IsWalking = false;
        _heading = null;
        _glanceClock = AttentionSeconds;
        _restClock = AttentionSeconds;
        if (say) SayNext(false);
    }

    /// <summary>Says their next line unprompted without stopping what they're doing.</summary>
    public void Chatter() => SayNext(true);

    /// <summary>Waits longer before they can say something unprompted again.</summary>
    public void WaitToChatter() =>
        _quietClock = QuietestSeconds + (float)_random.NextDouble() * (ChattiestSeconds - QuietestSeconds);

    /// <summary>Shows their next line, looping back to the first after the last.</summary>
    /// <param name="unprompted">Whether it's unprompted.</param>
    private void SayNext(bool unprompted)
    {
        WaitToChatter();
        if (Definition.Say.Count == 0) return;

        _line = Definition.Say[_nextLine];
        _nextLine = (_nextLine + 1) % Definition.Say.Count;
        _unprompted = unprompted;
        _lineClock = LineSeconds + _line.Length * LineSecondsPerLetter + LineFadeSeconds;
        Gesture("talk");
    }

    /// <summary>One in this many glances is replaced by a small idle gesture (tools/rig/clips.py's talking()).</summary>
    private const int FidgetOneIn = 4;

    /// <summary>Separate random for fidgets so a fidget never changes where anyone strolls.</summary>
    private static readonly Random FidgetDice = new(17);

    /// <summary>Fidget clips: a stretch, a weight shift, a look up, a head scratch.</summary>
    private static readonly string[] Fidgets = { "fidget-stretch", "fidget-shrug-off", "fidget-look", "fidget-scratch" };

    /// <summary>Plays a gesture on a parts figure if it's idle: not walking, not fighting, not posed by a scene and not already moving.</summary>
    private void Gesture(string clip)
    {
        if (!Walker.PlaysClips || Walker.IsWalking || Walker.InFight || Walker.Posed || Walker.Move is not null || Walker.Opacity <= 0f) return;
        Walker.PlayMove(clip);
    }
}
