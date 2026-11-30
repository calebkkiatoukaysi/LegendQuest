using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters.Motion;

namespace LegendQuest.Characters;

/// <summary>
/// The people's own sprites (PeopleArt): someone with a sheet in the new art direction is drawn as one
/// of its frames instead of their figure from parts, picked from what the skeleton's playing.
/// </summary>
/// <remarks>
/// The skeleton still plays every clip, fires its events and samples the weapon's ribbon, so a fight's
/// timing is exactly what it was; only the picture changes. The frames are the brief's: moves (stand,
/// breathe, walk A to D, run, talk) and fight (ready, wind-up, strike, special, block, hurt, down,
/// victory), or a townsperson's stand, blink, talk and step. Standing breathes between stand and
/// breathe; walking steps through A to D with the clip's footfalls on A and C; jogging and running
/// put the run frame on each footfall between the walk's passing frames; a gesture talks; a fighting
/// move winds up until its blow lands ("hit") and strikes after, or for a skill that casts ("release",
/// "fx") gathers and then shows the special; a fall goes down. Hit-stops, flashes, squashes, knocks,
/// turning round, the shadow and fading all still apply; the frame is mirrored to face left.
/// </remarks>
public partial class WalkerSprite
{
    /// <summary>The frames on a sheet, as the brief orders them.</summary>
    private const int PStand = 0, PBreathe = 1, PWalkA = 2, PWalkB = 3, PWalkC = 4, PWalkD = 5, PRun = 6, PTalk = 7,
        PReady = 8, PWindUp = 9, PStrike = 10, PSpecial = 11, PBlock = 12, PHurt = 13, PDown = 14, PVictory = 15;

    /// <summary>A townsperson's four.</summary>
    private const int TStand = 0, TBlink = 1, TTalk = 2, TStep = 3;

    /// <summary>How long a blink shows, once a breath.</summary>
    private const float BlinkSeconds = 0.16f;

    /// <summary>For a sheet of moves only, the moves frame each fight frame shows.</summary>
    private static readonly int[] MovesOnly = { PStand, PStand, PRun, PTalk, PStand, PStand, PStand, PTalk };

    /// <summary>The gestures that are talking.</summary>
    private static readonly string[] TalkClips =
    {
        "talk", "talk-open", "nod", "laugh", "shrug", "sigh", "fret", "fist-shake", "gasp", "address-crowd", "point", "wave",
        "show-palm", "raise-hand", "sign", "scream", "hesitate", "offer-hand", "give-item", "receive-item",
    };

    /// <summary>The sheet they're drawn as, or null to draw them as they are.</summary>
    public PeopleSheet People => PeopleArt.SheetFor(Art);

    /// <summary>The frame of their sheet to draw now.</summary>
    public int PeopleFrame(PeopleSheet sheet)
    {
        if (sheet.Standing) return StandingFrame();
        int frame = FightOrMoveFrame();
        if (frame >= 8 && sheet.Frames < 16) frame = MovesOnly[frame - 8];
        return Math.Clamp(frame, 0, sheet.Frames - 1);
    }

    /// <summary>A townsperson: a step while they walk, the talk pose through a gesture, a blink once a breath, else standing.</summary>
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

    private int FightOrMoveFrame()
    {
        switch (_pose)
        {
            case WalkerPose.WindUp: return PWindUp;
            case WalkerPose.Strike: return PStrike;
            case WalkerPose.Cast: return PSpecial;
            case WalkerPose.Hurt: return PHurt;
            case WalkerPose.Downed: return PDown;
        }
        if (!CurrentClip(out Clip clip, out float t))
            return IsWalking ? PWalkA + Math.Max(0, _frame - 1) % WalkFrames : Idle();
        string name = Bare(clip.Name);
        float length = MathF.Max(clip.Length, 1e-3f);

        if (name is "walk" or "march-in-place") return Stride(clip, t, false);
        if (name is "jog" or "run") return Stride(clip, t, true);
        if (name.StartsWith("ready", StringComparison.Ordinal) || name == "dodge") return PReady;
        if (name == "block" || name.Contains("shield-wall", StringComparison.Ordinal) || name.Contains("raise-shield", StringComparison.Ordinal)) return PBlock;
        if (name.StartsWith("hurt", StringComparison.Ordinal) || name is "stagger" or "grabbed" or "tackled" or "frozen" or "touch-burn") return PHurt;
        if (name is "die" or "collapse" or "fall" or "knockdown") return t < length * 0.3f ? PHurt : PDown;
        if (name is "downed" or "slump" or "fall-kneel") return PDown;
        if (name is "getup" or "revive" or "stand" or "sit-up" or "wake-gasp") return t < length * 0.5f ? PDown : PStand;
        if (name.StartsWith("victory", StringComparison.Ordinal) || name is "cheer" or "clap" or "dance" or "crown-self") return PVictory;
        if (IsTalk(name)) return PTalk;
        if (name.StartsWith("windup", StringComparison.Ordinal) || name.StartsWith("telegraph", StringComparison.Ordinal)) return PWindUp;
        if (name is "cast" or "channel" or "chant" or "heal" or "drain" or "mend") return PSpecial;
        if (clip.IsAction || name is "throw-combat" or "pommel-strike" or "tackle")
        {
            float? hit = clip.FirstEvent(global::LegendQuest.Characters.ClipEvent.Hit);
            float? cast = clip.FirstEvent(global::LegendQuest.Characters.ClipEvent.Release) ?? clip.FirstEvent(global::LegendQuest.Characters.ClipEvent.Fx);
            bool skill = name.StartsWith("skill-", StringComparison.Ordinal) || name.StartsWith("foe-", StringComparison.Ordinal);
            if (skill && cast is float c) return t < c * 0.6f ? PWindUp : PSpecial;
            return t < (hit ?? length * 0.4f) ? PWindUp : PStrike;
        }
        return Idle();
    }

    /// <summary>Standing: the stand and the breath in turn, slowly; in a fight with no clip saying otherwise, the ready stance.</summary>
    private int Idle() => InFight ? PReady : _breath < BreathSeconds / 2f ? PStand : PBreathe;

    /// <summary>The walk's frame for how far through its cycle the clip is: contact on each footfall (A, then C), passing between; running, the run frame on each footfall instead.</summary>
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

    /// <summary>Draws the sheet's frame at the feet: an art pixel to a texel, mirrored facing left, narrowing through a turn, squashed by a hit, the flash in its own shape.</summary>
    private void DrawPeople(SpriteBatch spriteBatch, PeopleSheet sheet, Vector2 feet, Color colour, Color overlay, float layerDepth)
    {
        int frame = PeopleFrame(sheet);
        var source = new Rectangle(frame * sheet.Frame.X, 0, sheet.Frame.X, sheet.Frame.Y);
        float turn = _turnClock / TurnSeconds;
        bool left = (turn < 0.5f ? _turnedFrom : Facing) == Direction.Left;
        Vector2 origin = sheet.Feet;
        if (left) origin.X = sheet.Frame.X - origin.X;
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 scale = new Vector2(ImportedFigure.Texel * ArtSettings.ArtScale) * SquashNow;
        if (turn < 1f) scale.X *= MathF.Max(0.2f, MathF.Abs(MathF.Cos(turn * MathF.PI)));
        spriteBatch.Draw(sheet.Texture, feet, source, colour, 0f, origin, scale, flip, layerDepth);
        if (overlay.A > 0 && Silhouettes.Of(sheet.Texture) is Texture2D white)
            spriteBatch.Draw(white, feet, source, overlay, 0f, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep / 2f));
    }
}
