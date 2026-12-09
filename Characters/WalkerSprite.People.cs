using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters.Motion;
using MotionEvent = LegendQuest.Characters.ClipEvent;

namespace LegendQuest.Characters;

/// <summary>
/// Character sprites (PeopleArt): someone with a sheet in the new art style is drawn as one of its
/// frames instead of their parts figure, picked from what the skeleton is playing.
/// </summary>
/// <remarks>
/// The skeleton still plays every clip, fires its events and samples the weapon trail, so fight
/// timing is exactly the same. Only the picture changes. Frames follow the brief: moves (stand,
/// breathe, walk A to D, run, talk) and fight (ready, wind-up, strike, special, block, hurt, down,
/// victory), or a townsperson's stand, blink, talk and step. Standing alternates stand and breathe.
/// Walking steps through A to D with footfalls on A and C. Jogging and running use the run frame on
/// each footfall between the walk's passing frames. Gestures use talk. A fighting move shows
/// wind-up until its hit lands ("hit") and strike after, or for a casting skill ("release", "fx")
/// shows wind-up then special. A fall shows down. Hit-stop, flashes, squash, knockback, turning,
/// the shadow and fading all still apply, and the frame is mirrored to face left.
/// </remarks>
public partial class WalkerSprite
{
    /// <summary>Frame indexes on a sheet, in the brief's order.</summary>
    private const int PStand = 0, PBreathe = 1, PWalkA = 2, PWalkB = 3, PWalkC = 4, PWalkD = 5, PRun = 6, PTalk = 7,
        PReady = 8, PWindUp = 9, PStrike = 10, PSpecial = 11, PBlock = 12, PHurt = 13, PDown = 14, PVictory = 15;

    /// <summary>A townsperson's four frames.</summary>
    private const int TStand = 0, TBlink = 1, TTalk = 2, TStep = 3;

    /// <summary>How long a blink shows, once per breath.</summary>
    private const float BlinkSeconds = 0.16f;

    /// <summary>For a moves-only sheet, which moves frame stands in for each fight frame.</summary>
    private static readonly int[] MovesOnly = { PStand, PStand, PRun, PTalk, PStand, PStand, PStand, PTalk };

    /// <summary>Gesture clips that count as talking.</summary>
    private static readonly string[] TalkClips =
    {
        "talk", "talk-open", "nod", "laugh", "shrug", "sigh", "fret", "fist-shake", "gasp", "address-crowd", "point", "wave",
        "show-palm", "raise-hand", "sign", "scream", "hesitate", "offer-hand", "give-item", "receive-item",
    };

    /// <summary>The sheet they're drawn with, or null to draw them normally.</summary>
    public PeopleSheet People => PeopleArt.SheetFor(Art);

    /// <summary>The sheet frame to draw now.</summary>
    public int PeopleFrame(PeopleSheet sheet)
    {
        if (sheet.Standing) return StandingFrame();
        return CurrentClip(out Clip clip, out float t) ? SheetFrame(sheet, clip, t) : SheetFrame(sheet, null, 0f);
    }

    /// <summary>The sheet frame for a clip at a time (or no clip).</summary>
    private int SheetFrame(PeopleSheet sheet, Clip clip, float t)
    {
        int frame = FightOrMoveFrame(sheet, clip, t);
        if (frame >= 8 && sheet.Frames < 16) frame = MovesOnly[frame - 8];
        return Math.Clamp(frame, 0, sheet.Frames - 1);
    }

    /// <summary>A townsperson's frame: step while walking, talk during a gesture, blink once per breath, otherwise stand.</summary>
    private int StandingFrame()
    {
        if (IsWalking) return (int)(_clock / (StepTime * 2f)) % 2 == 0 ? TStep : TStand;
        if (CurrentClip(out Clip clip, out _) && IsTalk(Bare(clip.Name))) return TTalk;
        return _breath < BlinkSeconds ? TBlink : TStand;
    }

    private bool CurrentClip(out Clip clip, out float time)
    {
        if (PlaysClips && _player?.Clip is Clip playing)
        {
            clip = playing;
            time = _player.Time;
            return true;
        }
        if (_move is not null)
        {
            clip = _move;
            time = _moveTime;
            return true;
        }
        clip = null;
        time = 0f;
        return false;
    }

    private static string Bare(string name)
    {
        int at = name?.IndexOf('@') ?? -1;
        return at < 0 ? name ?? string.Empty : name[..at];
    }

    private static bool IsTalk(string name) => Array.IndexOf(TalkClips, name) >= 0;

    private int FightOrMoveFrame(PeopleSheet sheet, Clip clip, float t)
    {
        switch (_pose)
        {
            case WalkerPose.WindUp: return PWindUp;
            case WalkerPose.Strike: return PStrike;
            case WalkerPose.Cast: return PSpecial;
            case WalkerPose.Hurt: return PHurt;
            case WalkerPose.Downed: return PDown;
        }
        if (clip is null) return IsWalking ? PWalkA + Math.Max(0, _frame - 1) % WalkFrames : Idle();
        return ClipFrame(clip, t, sheet.Set, WeaponKind) ?? Idle();
    }

    /// <summary>
    /// The frame a clip shows at a time, or null for the idle frames. The set is the fight set a
    /// look-built hero sheet was made with (null on a class sheet) and the weapon is WeaponKind.
    /// </summary>
    internal static int? ClipFrame(Clip clip, float t, string set, string weapon)
    {
        string name = Bare(clip.Name);
        float length = MathF.Max(clip.Length, 1e-3f);

        if (name is "walk" or "march-in-place") return Stride(clip, t, false);
        if (name is "jog" or "run") return Stride(clip, t, true);
        if (name.StartsWith("ready", StringComparison.Ordinal) || name == "dodge") return PReady;
        if (name == "block") return PBlock;
        if (name.StartsWith("hurt", StringComparison.Ordinal) || name is "stagger" or "grabbed" or "tackled" or "frozen" or "touch-burn") return PHurt;
        if (name is "die" or "collapse" or "fall" or "knockdown") return t < length * 0.3f ? PHurt : PDown;
        if (name is "downed" or "slump" or "fall-kneel") return PDown;
        if (name is "getup" or "revive" or "stand" or "sit-up" or "wake-gasp") return t < length * 0.5f ? PDown : PStand;
        if (name.StartsWith("victory", StringComparison.Ordinal) || name is "cheer" or "clap" or "dance" or "crown-self") return PVictory;
        if (IsTalk(name)) return PTalk;
        if (set == "fight-bow" && weapon == "bow" && BowFrame(clip, name, t, length) is int bow) return bow;
        if (weapon == "crossbow" && name.StartsWith("auto-crossbow-", StringComparison.Ordinal)
            && clip.FirstEvent(MotionEvent.Release) is float shot)
            return AfterRecovery(clip, t, length) ? PReady : t < shot ? PWindUp : PStrike;
        if (name.StartsWith("windup", StringComparison.Ordinal) || name.StartsWith("telegraph", StringComparison.Ordinal)) return PWindUp;
        if (name is "cast" or "channel" or "chant" or "heal" or "drain" or "mend") return PSpecial;
        if (clip.IsAction || name is "throw-combat" or "pommel-strike" or "tackle")
            return ActionFrame(clip, name, t, length, set == "fight-bow");
        return null;
    }

    /// <summary>Plays the painted poses around the rig's authored hit, release and recovery cues.</summary>
    private static int ActionFrame(Clip clip, string name, float t, float length, bool bowSet)
    {
        float? hit = clip.FirstEvent(MotionEvent.Hit);
        float? release = clip.FirstEvent(MotionEvent.Release);
        bool guard = name.Contains("shield-wall", StringComparison.Ordinal)
            || name.EndsWith("raise-shield", StringComparison.Ordinal)
            || name is "skill-bulwark-hold" or "skill-watchblade-hold-the-line";
        bool gathersMagic = false;
        float? effect = null;
        foreach (MotionEvent cue in clip.Events)
        {
            if (cue.Name != MotionEvent.Fx) continue;
            if (cue.Arg is "glow-hands" or "glow-hand") gathersMagic = true;
            if (cue.Time > 0f && effect is null) effect = cue.Time;
        }

        float impact = release ?? hit ?? effect ?? length * 0.4f;
        if (AfterRecovery(clip, t, length)) return PReady;

        if (guard) return bowSet ? PReady : t < impact ? PWindUp : PBlock;
        bool cast = gathersMagic || (release.HasValue && !hit.HasValue
            && (name.StartsWith("skill-", StringComparison.Ordinal) || name.StartsWith("foe-", StringComparison.Ordinal)));
        if (cast)
        {
            // On a bow strip "special" is an overhead shot. Keep the bow down
            // when the action is a spell, a shout or a command to the hawk.
            if (bowSet) return t < impact ? PReady : PTalk;
            return t < impact ? PWindUp : PSpecial;
        }

        float previousHit = float.NegativeInfinity;
        foreach (MotionEvent cue in clip.Events)
        {
            if (cue.Name != MotionEvent.Hit) continue;
            if (t < cue.Time)
            {
                // Between hits, hold impact briefly and then wind up for the next blow.
                float betweenHits = cue.Time - previousHit;
                return t - previousHit < MathF.Min(0.12f, betweenHits * 0.5f) ? PStrike : PWindUp;
            }
            previousHit = cue.Time;
        }
        return t < impact && float.IsNegativeInfinity(previousHit) ? PWindUp : PStrike;
    }

    private static bool AfterRecovery(Clip clip, float t, float length) =>
        !clip.Loop && clip.FirstEvent("recover") is float recover && recover < length
        && t >= recover + (length - recover) * 0.4f;

    /// <summary>
    /// A bow move on the bow set: draw, then full draw until the arrow leaves, then loose. A volley
    /// aims high instead of full draw. Null if the clip has no release, so the usual frames are used.
    /// The bow set's slots: 9 draw, 10 loose, 11 volley, 12 full draw.
    /// </summary>
    private static int? BowFrame(Clip clip, string name, float t, float length)
    {
        const int Draw = PWindUp, Loose = PStrike, Volley = PSpecial, FullDraw = PBlock;
        if (name == "loose-bow") return Loose;
        if (name is "draw-bow" || name.StartsWith("telegraph", StringComparison.Ordinal)) return t < length * 0.6f ? Draw : FullDraw;
        bool high = name == "skill-lodge-ranger-rain-of-arrows";
        if (!high && name != "skill-lodge-ranger-volley" && !name.StartsWith("auto-bow-", StringComparison.Ordinal))
            return null;
        if (AfterRecovery(clip, t, length)) return PReady;

        float previous = 0f;
        foreach (MotionEvent cue in clip.Events)
        {
            if (cue.Name != MotionEvent.Release) continue;
            if (t < cue.Time)
            {
                // Leave each arrow visible briefly, then nock and draw the next.
                float gap = cue.Time - previous;
                if (previous > 0f && t - previous < gap * 0.25f) return Loose;
                if (t - previous < gap * 0.6f) return Draw;
                return high ? Volley : FullDraw;
            }
            previous = cue.Time;
        }
        return previous == 0f ? null : high ? Volley : Loose;
    }

    /// <summary>Standing: stand and breathe in turn, slowly. In a fight with no clip saying otherwise, the ready stance.</summary>
    private int Idle() => InFight ? PReady : _breath < BreathSeconds / 2f ? PStand : PBreathe;

    /// <summary>The walk frame for how far through its cycle the clip is: contact on each footfall (A, then C), passing in between. When running, the run frame on each footfall instead.</summary>
    private static int Stride(Clip clip, float t, bool running)
    {
        float length = MathF.Max(clip.Length, 1e-3f);
        float p = (t % length + length) % length / length;
        float s0 = 0f, s1 = 0.5f;
        if (clip.Steps.Count >= 2)
        {
            s0 = clip.Steps[0] / length;
            s1 = clip.Steps[1] / length;
        }
        float u = ((p - s0) % 1f + 1f) % 1f, half = ((s1 - s0) % 1f + 1f) % 1f;
        if (half <= 0f) half = 0.5f;
        int quarter = u < half ? (u < half / 2f ? 0 : 1) : (u - half < (1f - half) / 2f ? 2 : 3);
        return quarter switch
        {
            0 => running ? PRun : PWalkA,
            1 => PWalkB,
            2 => running ? PRun : PWalkC,
            _ => PWalkD,
        };
    }

    /// <summary>Where they were last drawn from a sheet: the sheet, frame, feet, facing and scale. Null sheet if not.</summary>
    private PeopleSheet _drawnSheet;
    private int _drawnFrame;
    private Vector2 _drawnFeet, _drawnScale;
    private bool _drawnLeft;

    /// <summary>Where the hand holds the weapon now, in world pixels, or null if they aren't drawn from a look-built sheet or hold nothing on this frame.</summary>
    public Vector2? GripPosition =>
        _drawnSheet is not null && ReferenceEquals(_drawnSheet, People) ? GripInWorld(_drawnSheet, _drawnFrame, _drawnFeet, _drawnLeft, _drawnScale) : null;

    /// <summary>A frame's grip point in world pixels: scaled from the sheet's feet, and mirrored about the feet facing left. Null if nothing's in hand.</summary>
    internal static Vector2? GripInWorld(PeopleSheet sheet, int frame, Vector2 feet, bool left, Vector2 scale)
    {
        if (sheet?.Grips is not { } grips || frame < 0 || frame >= grips.Length || grips[frame] is not GripPoint g) return null;
        Vector2 offset = (g.At.ToVector2() + new Vector2(0.5f) - sheet.Feet) * scale;
        if (left) offset.X = -offset.X;
        return feet + offset;
    }

    /// <summary>How long the weapon takes to turn from one frame's angle to the next.</summary>
    private const float SwingSeconds = 0.08f;

    /// <summary>The weapon's turn: the frame it's turning to (-1 for none), the angles, when it started, and whether it swings forward.</summary>
    private int _swingFrame = -1;
    private float _swingFrom, _swingTo, _swingStart;
    private bool _swingForward;

    /// <summary>
    /// The weapon's angle now. A new frame starts a turn from wherever it was, forward from wind-up to
    /// strike or special, the short way otherwise. With nothing in hand before, it snaps.
    /// </summary>
    private float WeaponAngle(int frame, float target)
    {
        if (frame != _swingFrame)
        {
            float now = _swingFrame >= 0 ? SwingNow() : target;
            _swingForward = _swingFrame == PWindUp && frame is PStrike or PSpecial;
            (_swingFrom, _swingTo, _swingStart, _swingFrame) = (now, target, _clock, frame);
        }
        return SwingNow();
    }

    private float SwingNow() => HeroGear.Turn(_swingFrom, _swingTo, _swingForward, (_clock - _swingStart) / SwingSeconds);

    /// <summary>Draws the main weapon on the painted hand at its turning angle, and feeds the trail during a swing.</summary>
    private void DrawWeapon(SpriteBatch spriteBatch, PeopleSheet sheet, int frame, Vector2 feet, bool left, Vector2 scale, Color colour, Color overlay, float layerDepth)
    {
        WeaponLayer weapon = sheet.Weapon;
        float angle = WeaponAngle(frame, sheet.Grips[frame].Value.Degrees);
        int cell = HeroGear.Nearest(angle, weapon.Grips.Length);
        Point grip = weapon.Grips[cell];
        var source = new Rectangle(cell * weapon.Cell.X, 0, weapon.Cell.X, weapon.Cell.Y);
        Vector2 at = GripInWorld(sheet, frame, feet, left, scale).Value;
        Vector2 origin = grip.ToVector2() + new Vector2(0.5f);
        if (left) origin.X = weapon.Cell.X - origin.X;
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(weapon.Texture, at, source, colour, 0f, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep / 4f));
        if (overlay.A > 0 && Silhouettes.Of(weapon.Texture) is Texture2D white)
            spriteBatch.Draw(white, at, source, overlay, 0f, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep * 0.75f));

        // The trail follows the swing, from part way up the blade to the tip.
        if (CurrentClip(out Clip clip, out float t) && clip.Trailing(t))
        {
            float radians = MathHelper.ToRadians(angle);
            var along = new Vector2(MathF.Cos(radians) * (left ? -1f : 1f), MathF.Sin(radians)) * scale * weapon.Length;
            _trail.Add(at + along * 0.35f, at + along, at, left ? -radians : radians, scale * PeopleArt.Density, 0f);
        }
    }

    /// <summary>Draws the sheet frame at the feet: one texel per art pixel, mirrored facing left, narrowing during a turn, squashed by hits, with the flash in its own shape.</summary>
    private void DrawPeople(SpriteBatch spriteBatch, PeopleSheet sheet, Vector2 feet, Color colour, Color overlay, float layerDepth)
    {
        int frame = PeopleFrame(sheet);
        var source = new Rectangle(frame * sheet.Frame.X, 0, sheet.Frame.X, sheet.Frame.Y);
        float turn = _turnClock / TurnSeconds;
        bool left = (turn < 0.5f ? _turnedFrom : Facing) == Direction.Left;
        Vector2 origin = sheet.Feet;
        if (left) origin.X = sheet.Frame.X - origin.X;
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 scale = new Vector2(PeopleArt.TexelSize) * SquashNow;
        // Painted sheets hold one ready pose. Let it breathe on the class clip's
        // clock, anchored at the boots. Share the scale with weapons and flashes.
        if (frame == PReady && CurrentClip(out Clip ready, out float elapsed)
            && Bare(ready.Name).StartsWith("ready", StringComparison.Ordinal) && ready.Length > 0f)
        {
            float cycle = 0.5f - 0.5f * MathF.Cos(MathHelper.TwoPi * elapsed / ready.Length);
            scale.Y *= 1f + 0.025f * cycle;
        }
        if (turn < 1f) scale.X *= MathF.Max(0.2f, MathF.Abs(MathF.Cos(turn * MathF.PI)));
        // With a weapon to draw, the body comes from the sheet without it.
        bool drawsWeapon = sheet.Bare is not null;
        Texture2D body = drawsWeapon ? sheet.Bare : sheet.Texture;
        spriteBatch.Draw(body, feet, source, colour, 0f, origin, scale, flip, layerDepth);
        (_drawnSheet, _drawnFrame, _drawnFeet, _drawnScale, _drawnLeft) = (sheet, frame, feet, scale, left);
        if (overlay.A > 0 && Silhouettes.Of(body) is Texture2D white)
            spriteBatch.Draw(white, feet, source, overlay, 0f, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep / 2f));
        if (drawsWeapon && sheet.Holds(frame)) DrawWeapon(spriteBatch, sheet, frame, feet, left, scale, colour, overlay, layerDepth);
        else _swingFrame = -1;
    }
}
