using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters.Motion;

/// <summary>Pose of a creature drawn as one picture (a sheet frame or an imported picture) at a moment in a move.</summary>
/// <param name="Column">Sheet column: 0 standing, 5 wind-up, 6 strike, 7 cast, 8 hurt, 9 downed; -1 leaves it to the walk.</param>
/// <param name="Offset">Offset in world pixels: x toward its facing, y down.</param>
/// <param name="Scale">Scale, around its feet.</param>
/// <param name="Lean">Rotation around its feet, in radians toward its facing (negative leans back).</param>
/// <param name="Tint">Color tint, or transparent for none (premultiplied).</param>
/// <param name="Alpha">Opacity, 0 to 1.</param>
public readonly record struct CreaturePose(int Column, Vector2 Offset, Vector2 Scale, float Lean, Color Tint, float Alpha)
{
    /// <summary>Standing still.</summary>
    public static readonly CreaturePose Rest = new(-1, Vector2.Zero, Vector2.One, 0f, Color.Transparent, 1f);
}

/// <summary>
/// Fighting moves for creatures without a rig (the sea-wraith, gloomfang and Thornmother use
/// ten-column pixel sheets). Each move is made from their existing frames with squash, stretch,
/// lean, lunge, tint and tipping over. No new art.
/// </summary>
/// <remarks>
/// <para>
/// Each move is a Clip with no bones, just a length and events, so a creature's attack times its
/// hit the same way a person's does. The screen asks for "auto-claw-1" or "telegraph-bite", gets a
/// clip with a "hit" event, and the walker fires ClipEvent. Pose says what the picture does:
/// </para>
/// <list type="bullet">
/// <item><b>telegraph</b>: wind-up frame, squashed, leaning back, with a pulsing red tint, held for the wind-up.</item>
/// <item><b>an attack</b> (auto, skill, foe moves, strike): a quick coil, then a stretched lunge into the strike frame on the hit, easing back with a small overshoot.</item>
/// <item><b>hurt</b>: hurt frame, squashed and knocked back, then springs back.</item>
/// <item><b>block, dodge</b>: braced in the wind-up frame and pushed back, or a hop back.</item>
/// <item><b>knockdown, getup</b>: tips back from the hurt frame onto the downed frame ("land"), and back up.</item>
/// <item><b>die</b>: flinch, slide back and tip over onto the downed frame ("land"), hold, then fade out ("fx" death-motes).</item>
/// <item><b>idle and ready</b>: breathing, a slow swell.</item>
/// </list>
/// </remarks>
public static class CreatureMotion
{
    /// <summary>Sheet columns.</summary>
    public const int Stand = 0, WindUp = 5, Strike = 6, Cast = 7, Hurt = 8, Downed = 9;

    /// <summary>Kinds of move.</summary>
    public enum Move
    {
        /// <summary>Breathing.</summary>
        Idle,

        /// <summary>A held wind-up.</summary>
        Telegraph,

        /// <summary>A hit.</summary>
        Attack,

        /// <summary>Casting.</summary>
        Cast,

        /// <summary>A flinch.</summary>
        Hurt,

        /// <summary>Bracing against a hit.</summary>
        Block,

        /// <summary>A hop back.</summary>
        Dodge,

        /// <summary>Knocked off its feet.</summary>
        Knockdown,

        /// <summary>Getting back up.</summary>
        GetUp,

        /// <summary>Lying down.</summary>
        Down,

        /// <summary>Death.</summary>
        Die,
    }

    /// <summary>Attack timing in seconds: end of coil, hit, end of lunge, total length.</summary>
    private const float AttackCoil = 0.2f, AttackHit = 0.27f, AttackRecover = 0.4f, AttackLength = 0.62f;

    /// <summary>Death timing in seconds: lands, starts fading, total length.</summary>
    private const float DieLand = 0.42f, DieFade = 0.95f, DieLength = 1.6f;

    /// <summary>Knockdown timing in seconds: lands, total length.</summary>
    private const float KnockLand = 0.32f, KnockLength = 0.55f;

    /// <summary>Red used for the telegraph pulse.</summary>
    private static readonly Color Warning = new(255, 40, 30);

    private static readonly Dictionary<string, Clip> Made = new(StringComparer.Ordinal);

    /// <summary>
    /// The move kind for a clip name: telegraph-*, attacks (auto-*, skill-*, foe-*, strike, attack),
    /// hurt, block, dodge, knockdown, getup, downed, die, cast and channel. Anything else is breathing.
    /// </summary>
    public static Move Kind(string name)
    {
        if (name is null) return Move.Idle;
        if (name.StartsWith("telegraph", StringComparison.Ordinal) || name.StartsWith("windup", StringComparison.Ordinal)) return Move.Telegraph;
        if (name.StartsWith("auto-", StringComparison.Ordinal) || name.StartsWith("skill-", StringComparison.Ordinal) || name.StartsWith("foe-", StringComparison.Ordinal)
            || name.StartsWith("strike", StringComparison.Ordinal) || name == "attack" || name == "soul-link-strike") return Move.Attack;
        return name switch
        {
            "hurt" or "hurt-big" => Move.Hurt,
            "block" => Move.Block,
            "dodge" => Move.Dodge,
            "knockdown" => Move.Knockdown,
            "getup" or "revive" => Move.GetUp,
            "downed" => Move.Down,
            "die" => Move.Die,
            "cast" or "channel" => Move.Cast,
            _ => Move.Idle,
        };
    }

    /// <summary>The bone-less clip a creature plays for a move name, with its length and events. Cached per name.</summary>
    /// <param name="name">The clip name, same as a person's.</param>
    public static Clip ClipFor(string name)
    {
        name ??= "idle";
        if (Made.TryGetValue(name, out Clip made)) return made;
        Move kind = Kind(name);
        (float length, bool loop, ClipEvent[] events) = kind switch
        {
            Move.Telegraph => (0.8f, true, new[] { new ClipEvent(0f, ClipEvent.Telegraph, null) }),
            Move.Attack => (AttackLength, false, new[] { new ClipEvent(AttackHit, ClipEvent.Hit, null), new ClipEvent(AttackRecover, ClipEvent.Recover, null) }),
            Move.Cast => (0.6f, name == "channel", new[] { new ClipEvent(0.3f, ClipEvent.Release, null) }),
            Move.Hurt => (name == "hurt-big" ? 0.45f : 0.35f, false, Array.Empty<ClipEvent>()),
            Move.Block => (0.4f, false, new[] { new ClipEvent(0.08f, ClipEvent.Hit, null) }),
            Move.Dodge => (0.4f, false, Array.Empty<ClipEvent>()),
            Move.Knockdown => (KnockLength, false, new[] { new ClipEvent(KnockLand, ClipEvent.Land, null) }),
            Move.GetUp => (0.5f, false, Array.Empty<ClipEvent>()),
            Move.Down => (1f, true, Array.Empty<ClipEvent>()),
            Move.Die => (DieLength, false, new[] { new ClipEvent(DieLand, ClipEvent.Land, null), new ClipEvent(DieFade, ClipEvent.Fx, "death-motes") }),
            _ => (2.4f, true, Array.Empty<ClipEvent>()),
        };
        made = new Clip(name, length, loop, ClipEase.Smooth, Array.Empty<ClipTrack>(), Array.Empty<string>(), 0f, Array.Empty<float>(), Array.Empty<ClipSwap>())
        {
            Events = events,
            Blend = 0f,
        };
        Made[name] = made;
        return made;
    }

    /// <summary>The picture's pose at a time in a move.</summary>
    /// <param name="kind">The move.</param>
    /// <param name="time">Seconds into it.</param>
    /// <param name="length">Length of the move.</param>
    /// <param name="breath">Seconds into the creature's breathing cycle.</param>
    public static CreaturePose Pose(Move kind, float time, float length, float breath)
    {
        float swell = 1f + 0.018f * MathF.Sin(breath / 2.4f * MathHelper.TwoPi);
        switch (kind)
        {
            case Move.Telegraph:
            {
                float sink = Ease(MathHelper.Clamp(time / 0.15f, 0f, 1f));
                float pulse = 0.5f + 0.5f * MathF.Sin(time * MathHelper.TwoPi * 3f);
                return new CreaturePose(WindUp, new Vector2(-2f * sink, 0f), new Vector2(1f + 0.1f * sink, 1f - 0.12f * sink), -0.06f * sink,
                    Warning * ((0.05f + 0.12f * pulse) * sink), 1f);
            }
            case Move.Attack:
            {
                if (time < AttackCoil)
                {
                    float c = Ease(time / AttackCoil);
                    return new CreaturePose(WindUp, new Vector2(-3f * c, 0f), new Vector2(1f + 0.08f * c, 1f - 0.1f * c), -0.07f * c, Color.Transparent, 1f);
                }
                if (time < AttackRecover)
                {
                    // Snap out to the full lunge by the hit and hold it.
                    float u = MathHelper.Clamp((time - AttackCoil) / (AttackHit - AttackCoil), 0f, 1f);
                    float o = 1f - (1f - u) * (1f - u);
                    return new CreaturePose(Strike, new Vector2(-3f + 13f * o, 0f), new Vector2(1f + 0.2f * o, 1f - 0.12f * o), 0.08f * o, Color.Transparent, 1f);
                }
                float r = MathHelper.Clamp((time - AttackRecover) / (length - AttackRecover), 0f, 1f);
                float back = Back(r);
                return new CreaturePose(r < 0.45f ? Strike : Stand, new Vector2(10f * (1f - back), 0f),
                    new Vector2(1f + 0.2f * (1f - back), 1f - 0.12f * (1f - back)), 0.08f * (1f - back), Color.Transparent, 1f);
            }
            case Move.Cast:
            {
                float u = Ease(MathHelper.Clamp(time / 0.2f, 0f, 1f));
                return new CreaturePose(Cast, Vector2.Zero, new Vector2(1f - 0.04f * u, 1f + 0.06f * u), -0.03f * u, Color.Transparent, 1f);
            }
            case Move.Hurt:
            {
                float u = MathHelper.Clamp(time / length, 0f, 1f);
                float squash = Wobble(u);
                return new CreaturePose(u < 0.75f ? Hurt : Stand, new Vector2(-4f * (1f - Ease(u)), 0f), new Vector2(1f + 0.14f * squash, 1f - 0.16f * squash),
                    -0.08f * (1f - Ease(u)), Color.Transparent, 1f);
            }
            case Move.Block:
            {
                float u = MathHelper.Clamp(time / length, 0f, 1f);
                float push = MathF.Sin(MathF.PI * MathF.Min(1f, u * 1.6f));
                return new CreaturePose(u < 0.8f ? WindUp : Stand, new Vector2(-3f * push, 0f), new Vector2(1f + 0.06f * push, 1f - 0.08f * push), -0.04f * push, Color.Transparent, 1f);
            }
            case Move.Dodge:
            {
                float u = MathHelper.Clamp(time / length, 0f, 1f);
                float hop = MathF.Sin(MathF.PI * u);
                return new CreaturePose(u < 0.7f ? 1 : Stand, new Vector2(-9f * hop, -4f * MathF.Sin(MathF.PI * MathF.Min(1f, u * 2f))), Vector2.One, -0.05f * hop, Color.Transparent, 1f);
            }
            case Move.Knockdown:
                return Fall(time, KnockLand, 1f);
            case Move.GetUp:
            {
                float u = MathHelper.Clamp(time / length, 0f, 1f);
                if (u < 0.35f) return new CreaturePose(Downed, Vector2.Zero, new Vector2(1f, 1f - 0.08f * Ease(u / 0.35f)), 0f, Color.Transparent, 1f);
                float up = Ease((u - 0.35f) / 0.65f);
                return new CreaturePose(u < 0.7f ? Hurt : Stand, new Vector2(-3f * (1f - up), 0f), new Vector2(1f, 0.85f + 0.15f * up), -0.25f * (1f - up), Color.Transparent, 1f);
            }
            case Move.Down:
                return new CreaturePose(Downed, Vector2.Zero, Vector2.One, 0f, Color.Transparent, 1f);
            case Move.Die:
            {
                CreaturePose fall = Fall(time, DieLand, 1f);
                float fade = MathHelper.Clamp((time - DieFade) / (length - DieFade), 0f, 1f);
                return fall with { Alpha = 1f - fade * fade };
            }
            default:
                return new CreaturePose(-1, Vector2.Zero, new Vector2(1f + (swell - 1f) * 0.4f, swell), 0f, Color.Transparent, 1f);
        }
    }

    /// <summary>Tipping over backward: the hurt frame rotates and slides, then the downed frame from the landing with a small bounce.</summary>
    private static CreaturePose Fall(float time, float land, float alpha)
    {
        if (time < land)
        {
            float u = time / land;
            float over = u * u;
            return new CreaturePose(Hurt, new Vector2(-10f * Ease(u), 0f), new Vector2(1f + 0.05f * over, 1f - 0.12f * over), -0.55f * over, Color.Transparent, alpha);
        }
        float b = MathHelper.Clamp((time - land) / 0.18f, 0f, 1f);
        float bounce = MathF.Sin(MathF.PI * b) * (1f - b);
        return new CreaturePose(Downed, new Vector2(-10f, -2f * bounce), new Vector2(1f + 0.08f * (1f - b), 1f - 0.1f * (1f - b)), 0f, Color.Transparent, alpha);
    }

    /// <summary>Smoothstep.</summary>
    private static float Ease(float u) => u * u * (3f - 2f * u);

    /// <summary>Ease-out with overshoot (the clips' "back").</summary>
    private static float Back(float u)
    {
        const float s = 1.70158f;
        float w = u - 1f;
        return 1f + (s + 1f) * w * w * w + s * w * w;
    }

    /// <summary>A squash that hits at once, springs back a bit past zero and settles: 1 at the start, a small dip below 0, then 0.</summary>
    private static float Wobble(float u) => MathF.Exp(-5f * u) * MathF.Cos(u * MathF.PI * 2.2f);
}
