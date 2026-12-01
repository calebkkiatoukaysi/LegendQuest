using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Characters.Motion;
using LegendQuest.Collisions;

namespace LegendQuest.Characters;

/// <summary>
/// Someone walking around a map. Cuts frames from their sheet, animates while they move, plays the
/// fighting poses, and draws a shadow under them.
/// </summary>
/// <remarks>
/// Based on WalkerSprite from The Black Box, with the new sheet layout. A sheet is ten columns
/// (standing, four walk frames, then wind-up, strike, cast, hurt and downed) and four rows, one per
/// direction. Columns 1 and 3 are footfalls, so Stepped fires then and footsteps match the
/// animation. Frame size and feet position come from Shape: 32x48 for a person (same as The Black
/// Box, so its sheets still cut the same), or a creature's own bigger frame. In a fight, Play sets
/// poses, Nudge moves the figure out and back for a lunge or recoil, Flash flashes it red when hit,
/// and Opacity fades it. Townsfolk sheets only have the first five columns, so they just stand for
/// poses and the nudge and flash do the work. In the side-on rooms everyone only faces left or
/// right (SideOnly). The sheets keep all four rows, but up and down are never used.
/// <para>
/// Someone with an imported picture (Art, from ImportedArt) is drawn with it instead of a sheet
/// frame, mirrored to face left, and animated with transforms where a sheet has frames: a slow
/// breath, a bob and lean when walking, leaning forward to strike, back to wind up, cast or get
/// hit, and lying down when Downed. Play, Nudge, Flash and Opacity work the same, so fights and
/// scenes don't need to know which kind it is. The click box, shadow and height come from the
/// picture (Figure, ShadowSize and Size).
/// </para>
/// <para>
/// The real-time fight uses moves instead (PlayMove): any clip by name ("auto-two-hand-2",
/// "skill-arcanist-fire-bolt", "hurt", "die"), restarted if it's already playing, firing ClipEvent
/// as playback crosses each event ("hit", "release", "land") so the screen lands the hit on the
/// clip's frame. Afterwards it goes back to "ready" in a fight (InFight) or "idle" outside one. A
/// creature drawn from a sheet plays the same names as squash, stretch, lunge, tint and tip-over on
/// its frames (Motion.CreatureMotion). On top of the clip, each hit is staged on the figure
/// (Characters/Motion): a hit-stop that freezes just this figure for a few frames with the victim
/// shaking (Freeze), a white flash in its own shape (FlashWhite, FlashTint), a squash (Squash), a
/// knockback (Knockback), a smear and fading trail on the weapon during a clip's trail windows
/// (DrawTrail), and a skirt and cape that swing on springs. Hair is painted into the head piece, so
/// it moves with the head and has no spring.
/// </para>
/// </remarks>
public partial class WalkerSprite
{
    /// <summary>Number of walk frames after the standing one.</summary>
    private const int WalkFrames = 4;

    /// <summary>Number of fighting poses after the walk: wind-up, strike, cast, hurt and downed.</summary>
    private const int Poses = 5;

    /// <summary>Number of sheet rows, one per facing.</summary>
    private const int Rows = 4;

    /// <summary>Seconds per walk frame. Four frames is one full step cycle.</summary>
    private const float StepTime = 0.14f;

    /// <summary>Shadow darkness under the feet.</summary>
    private static readonly Color ShadowColor = new Color(0, 0, 0) * 0.5f;


    /// <summary>An imported picture's breathing: how much taller it gets at the top of a breath, and breath length in seconds.</summary>
    private const float Breath = 0.012f;
    private const float BreathSeconds = 3.4f;

    /// <summary>
    /// A parts figure plays clips (ClipLibrary) on its skeleton: idle breathes, moving jogs (party
    /// pace) or walks when slower (a stroll), each fighting pose plays its move for the weapon held, and
    /// cutscenes can play any clip by name (PlayClip). In a fight, idle is the ready stance.
    /// </summary>
    private const string IdleClip = "idle", ReadyClip = "ready", JogClip = "jog", StrollClip = "walk";

    /// <summary>
    /// Speed decides how a parts figure moves: at JogFrom world pixels per second or more they jog,
    /// under StrollUnder they walk, and in between they keep doing whatever they were. Moving clips are
    /// sped up or slowed to match the actual speed against the pace their feet were made for, so the
    /// feet don't slide, clamped to MinPace and MaxPace. When walking in place (InPlace or slower, like
    /// the character screen) the clip plays at normal speed. Speed is eased over SpeedSettle seconds,
    /// and a jump bigger than MaxGroundSpeed (a door, a cut) doesn't count as walking.
    /// </summary>
    private const float JogFrom = 40f, StrollUnder = 34f, InPlace = 3f, MinPace = 0.6f, MaxPace = 1.7f;
    private const float SpeedSettle = 0.1f, MaxGroundSpeed = 300f;

    /// <summary>Depth offset per piece so a figure's pieces stay in order between two people at the same depth.</summary>
    private const float PieceStep = 1e-6f;

    /// <summary>Near hand glow while casting: its color, and its size relative to the figure's height.</summary>
    private static readonly Color CastGlow = new(255, 226, 150);
    private const float CastGlowSize = 0.28f;

    /// <summary>Breath offset between each new walker and the last, as a share of a breath, so a crowd doesn't breathe in sync.</summary>
    private const float BreathSpacing = 0.618034f;

    /// <summary>An imported picture walking: bob height between footfalls in world pixels, and forward lean and side sway in radians.</summary>
    private const float WalkBob = 1.25f;
    private const float WalkLean = 0.035f;
    private const float WalkSway = 0.018f;

    /// <summary>How far an imported picture leans for each fighting pose, in radians toward its facing (negative is back), and how much taller it stands to cast.</summary>
    private const float WindUpLean = -0.07f;
    private const float StrikeLean = 0.16f;
    private const float CastLean = -0.04f;
    private const float HurtLean = -0.13f;
    private const float CastStretch = 0.03f;

    /// <summary>How fast an imported picture eases into a pose, and down to lying or back up, as a rate per second.</summary>
    private const float PoseRate = 22f;
    private const float FallRate = 8f;

    /// <summary>A lying picture: how much of its height is its back's thickness (it's lifted by this so it doesn't sink into the floor), and how wide its shadow spreads relative to its height.</summary>
    private const float LyingRest = 0.12f;
    private const float LyingShadow = 0.9f;

    /// <summary>
    /// Springs on hanging things (research feel.md §9): the skirt is fast and well damped (3 Hz, 0.55),
    /// the cape slower and swingier (2 Hz, 0.4). Also how far each trails per world pixel per second of
    /// hip speed, in degrees, and the max swing for either, in degrees.
    /// </summary>
    private const float SkirtHertz = 3f, SkirtDamping = 0.55f, CapeHertz = 2f, CapeDamping = 0.4f;
    private const float SkirtDrag = 0.12f, CapeDrag = 0.18f, MostSwing = 30f;

    /// <summary>Weapon smear: how much longer the weapon is drawn along its blade at the fastest point of a trail window, and the rotation speed (degrees per second) that counts as fastest.</summary>
    private const float SmearMost = 0.45f, SmearFull = 1400f;

    /// <summary>Walkers made so far, for picking the next one's breath offset.</summary>
    private static int _made;

    private Texture2D _shadow;
    private float _clock;
    private int _frame;
    private Direction _facing = SideOnly ? Direction.Right : Direction.Down;

    /// <summary>The current pose, and how much longer it's held, in seconds. A held pose has no end.</summary>
    private WalkerPose _pose;
    private float _poseLeft;
    private bool _poseHeld;

    /// <summary>The current nudge: max offset, elapsed time, and total time out and back. Starts finished so nothing moves.</summary>
    private Vector2 _nudge;
    private float _nudgeClock = 1f;
    private float _nudgeLength = 1f;


    /// <summary>An imported picture's lean (radians toward its facing) and stretch for its pose, and how far it's lying down (0 standing, 1 flat), each eased toward the pose's.</summary>
    private float _lean;
    private float _stretch;
    private float _lying;

    /// <summary>A parts figure's cast glow, eased toward the pose's.</summary>
    private float _glow;

    /// <summary>A parts figure's clip player, the cutscene clip (held until another pose or Release), and its solved skeleton.</summary>
    private ClipPlayer _player;
    private Clip _gesture;
    private float[] _turns;
    private Linear2[] _linear;

    /// <summary>The move the fight requested (PlayMove), whether to restart it next update, whether it holds its last pose, and its speed.</summary>
    private Clip _move;
    private bool _moveRestart, _moveHold;
    private float _moveSpeed = 1f;

    /// <summary>For a figure without clips: time into its move and the CreatureMotion move kind.</summary>
    private float _moveTime;
    private CreatureMotion.Move _moveKind;

    /// <summary>This figure's own hit-stop.</summary>
    private HitStop _hitStop;

    /// <summary>White flash: full-strength time, fade time, and elapsed time. Plus the element tint over it: color, length and clock.</summary>
    private float _whiteHold, _whiteFade, _whiteClock = 1f;
    private Color _tintColour;
    private float _tintLength = 1f, _tintClock = 1f;

    /// <summary>Squash: amount (shorter and wider at peak), length, and progress.</summary>
    private float _squashAmount, _squashLength = 1f, _squashClock = 1f;

    /// <summary>Knockback: distance, duration, progress, and whether it comes back or stays (for a death).</summary>
    private Vector2 _knock;
    private float _knockLength = 1f, _knockClock = 1f;
    private bool _knockStays;

    /// <summary>How long a fall's knockback takes to come back under the feet while getting up, in seconds.</summary>
    private const float GetUpSeconds = 0.4f;

    /// <summary>Skirt and cape springs, their current swing off the body (degrees), and the hips' last position along the facing, for measuring speed.</summary>
    private readonly Spring _skirt = new(SkirtHertz, SkirtDamping), _cape = new(CapeHertz, CapeDamping);
    private float _skirtSwing, _capeSwing, _lastHips;
    private bool _hipsKnown;

    /// <summary>The weapon trail and ghosts, buffers for solving the skeleton between frames, and the current smear amount.</summary>
    private readonly WeaponTrail _trail = new();
    private BonePose[] _subPose;
    private float[] _subTurns;
    private Vector2[] _subAt;
    private Linear2[] _subLinear;
    private float _smear;

    /// <summary>Where and how the figure was last placed on the map, for finding bones on it: feet, facing and squash.</summary>
    private Vector2 _placedFeet;
    private float _placedSign = 1f;
    private Linear2 _placedSquash = Linear2.Identity;

    /// <summary>Eased ground speed in world pixels per second, last position, and whether they last moved at a stroll.</summary>
    private float _groundSpeed;
    private Vector2 _lastPosition;
    private bool _measured, _strolling;

    /// <summary>Whether the current clip has footstep times (Stepped fires from those instead of the sheet frames).</summary>
    private bool _clipSteps;
    private Vector2[] _joints, _at;
    private readonly List<ImportedFigure.Piece> _order = new();

    /// <summary>How far through a breath an imported picture is, in seconds.</summary>
    private float _breath = _made++ * BreathSpacing % 1f * BreathSeconds;

    /// <summary>The pixel look's sprite frame and what it last drew: the figure, clip and step, the beat, and the squash, swings and smear at the time.</summary>
    private PixelPoser _poser;
    private PixelFrame _sprite;
    private PixelFrames.Key _frameKey;
    private ImportedFigure _posedBody;
    private Clip _posedClip;
    private float _posedTime, _posedClock, _posedSkirt, _posedCape, _posedSmear;
    private int _posedBeat;
    private Vector2 _posedSquash = Vector2.One;
    private BonePose[] _stepPose;
    private Vector2[] _stepJoints;
    private float[] _stepTurns;
    private Vector2[] _stepAt;
    private Linear2[] _stepLinear;

    /// <summary>The sheet to cut frames from.</summary>
    public Texture2D Sheet { get; set; }

    /// <summary>The imported picture used for portraits, and drawn instead of the sheet if it has a body. Null to use the sheet.</summary>
    public ImportedFigure Art { get; set; }

    /// <summary>Whether they're drawn from their picture instead of the sheet: they have one with a body. A parts figure built before its armor exists only has a face.</summary>
    public bool DrawsArt => Body is not null;

    /// <summary>The picture they're drawn as, or null if drawn from the sheet.</summary>
    private ImportedFigure Body => Art is { HasBody: true } ? Art : null;

    /// <summary>Sheet frame shape: size, feet, figure, shadow and footprint. A person's unless set.</summary>
    public WalkerShape Shape { get; init; } = WalkerShape.Person;

    /// <summary>Feet position, in world pixels.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Whether everyone only faces left or right, like in the side-on rooms. Setting Up or Down does nothing, and Face only looks at x.</summary>
    /// <remarks>On for every walker since all walking happens in rooms. The sheets keep their up and down rows in case that changes.</remarks>
    public static bool SideOnly { get; set; } = true;

    /// <summary>Whether hits flash white (FlashWhite, FlashTint). The hit flash option. On by default.</summary>
    public static bool Flashes { get; set; } = true;

    /// <summary>Facing direction. With SideOnly on, Up and Down are ignored and they keep their current facing.</summary>
    public Direction Facing
    {
        get => _facing;
        set
        {
            if (SideOnly && value is Direction.Up or Direction.Down) return;
            // Turning from one side to the other shows a turn in the pixel look (DrawPosed).
            if (value != _facing && value is Direction.Left or Direction.Right && _facing is Direction.Left or Direction.Right)
            {
                // Turned back before the turn showed, so no turn at all.
                Direction shown = _turnClock < TurnSeconds / 2f ? _turnedFrom : _facing;
                _turnedFrom = shown;
                _turnClock = value == shown ? TurnSeconds : 0f;
            }
            _facing = value;
        }
    }

    /// <summary>Whether they're walking. Standing still uses the first column.</summary>
    public bool IsWalking { get; set; }

    /// <summary>Opacity, 0 to 1. Fights fade in arrivals and fade out the dead.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>The current fighting pose, or None.</summary>
    public WalkerPose Pose => _pose;

    /// <summary>Whether their sheet has the fighting poses (all ten columns, not just the townsfolk's five).</summary>
    public bool HasPoses => Sheet is not null && Sheet.Width >= (1 + WalkFrames + Poses) * Shape.Frame.X * SheetTexels;

    /// <summary>
    /// Sheet texels per shape art pixel: 1 for the old sheets, 2 for creatures cut at the kit's finer
    /// pixel (tools/pixel/cut_creature.py). Worked out from the sheet height, which is always four rows.
    /// </summary>
    private int SheetTexels => Sheet is null ? 1 : Math.Max(1, Sheet.Height / (Rows * Shape.Frame.Y));

    /// <summary>Fires when a foot hits the ground.</summary>
    public event Action Stepped;

    /// <summary>
    /// Fires as playback crosses each event of the current clip ("hit", "release", "land", "telegraph",
    /// "recover", "fx", "step"), once per loop. Never fires during hit-stop since the clip is paused.
    /// </summary>
    public event Action<ClipEvent> ClipEvent;

    /// <summary>
    /// Weapon kind (one-hand, two-hand, polearm, dagger, unarmed, hook, staff, bow, crossbow), as the
    /// engine works it out from what's in their hand. Null to guess from the figure (one-hand if it
    /// holds anything, otherwise unarmed).
    /// </summary>
    public string WeaponKind { get; set; }

    /// <summary>Weapon kind: WeaponKind, or the guess from the figure.</summary>
    public string Weapon => WeaponKind ?? (Body is ImportedFigure body && HoldsWeapon(body) ? "one-hand" : "unarmed");

    /// <summary>Whether they're in a fight. Standing uses the ready stance ("ready" clip) instead of the town idle.</summary>
    public bool InFight { get; set; }

    /// <summary>The equipped class's base animation style. Weapon grips still pick its stance.</summary>
    public string ReadyStyle { get; set; }

    /// <summary>The fight move that's playing, or null.</summary>
    public Clip Move => _move;

    /// <summary>Time into the current move, in clip seconds.</summary>
    public float MoveTime => PlaysClips ? (_player?.Clip == _move ? _player.Time : 0f) : _moveTime;

    /// <summary>Speed of the current move. The fight speeds it up briefly when a hit-stop has left it behind the hit it's timed to.</summary>
    public float MoveSpeed
    {
        get => _moveSpeed;
        set => _moveSpeed = MathF.Max(0.05f, value);
    }

    /// <summary>Whether they're frozen in a hit-stop right now.</summary>
    public bool Frozen => _hitStop.Active;

    /// <summary>Direction the weapon tip was last moving, in world pixels per sample, or zero if not trailing. Used to aim sparks along the swing.</summary>
    public Vector2 SwingDirection
    {
        get
        {
            IReadOnlyList<WeaponTrail.Sample> all = _trail.All;
            return all.Count < 2 ? Vector2.Zero : all[^1].Tip - all[^2].Tip;
        }
    }

    /// <summary>Figure size: width, and height up from the feet, in world pixels. From the imported picture or the shape.</summary>
    public Vector2 Size => Body?.Size ?? Shape.Figure;

    /// <summary>Shadow width and depth in world pixels, from the imported picture or the shape.</summary>
    public Vector2 ShadowSize => Body?.Shadow ?? Shape.Shadow;

    /// <summary>Box around the figure from feet to head, for mouse hover. For an imported picture it's the picture's box, which can be off-center from the feet.</summary>
    public BoundingRectangle Figure
    {
        get
        {
            Vector2 size = Size;
            float left = Position.X - size.X / 2f;
            if (Body is not null)
            {
                float behind = Body.Feet.X * ImportedFigure.Texel;
                left = Facing == Direction.Left ? Position.X + behind - size.X : Position.X - behind;
            }
            return new BoundingRectangle(left, Position.Y - size.Y, size.X, size.Y);
        }
    }

    /// <summary>Whether a sheet is big enough for every frame a walker cuts at a shape's size: the standing and walk columns in all four rows.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="shape">The intended frame shape.</param>
    public static bool Fits(Texture2D sheet, WalkerShape shape) =>
        sheet.Width >= (1 + WalkFrames) * shape.Frame.X && sheet.Height >= Rows * shape.Frame.Y;

    /// <summary>Loads the shadow. It's the glow texture squashed flat, same trick as The Black Box.</summary>
    /// <param name="content">The content manager to load with.</param>
    public void LoadContent(ContentManager content) => _shadow = content.Load<Texture2D>("glow");

    /// <summary>Plays a fighting pose.</summary>
    /// <param name="pose">The pose. None goes straight back to standing or walking.</param>
    /// <param name="seconds">How long to hold it, or 0 to hold until another pose or Release (someone Downed stays down).</param>
    public void Play(WalkerPose pose, float seconds = 0f)
    {
        _gesture = null;
        _move = null;
        _pose = pose;
        _poseHeld = seconds <= 0f;
        _poseLeft = seconds;
    }

    /// <summary>Clears any pose or move, back to standing or walking, and clears a death knockback that stayed out.</summary>
    public void Release()
    {
        Play(WalkerPose.None);
        _knockStays = false;
        _knockClock = _knockLength;
    }

    /// <summary>Brings a knockback that stayed out (a fall) back under the feet over a moment, for getting up.</summary>
    private void RecoverKnock()
    {
        if (!_knockStays) return;
        _knockStays = false;
        // The curve is out and held for the first fifth, then eases back.
        _knockLength = GetUpSeconds / 0.8f;
        _knockClock = _knockLength * 0.2f;
    }

    /// <summary>Whether a pose or clip played outside a fight is holding them (Play, PlayClip): sitting, kneeling, or acting out a cue.</summary>
    public bool Posed => _gesture is not null || _pose != WalkerPose.None;

    /// <summary>How long turning takes in the pixel look: the figure narrows to a sliver facing the old way and widens facing the new way.</summary>
    private const float TurnSeconds = 0.14f;

    /// <summary>Turn progress and the facing before it.</summary>
    private float _turnClock = TurnSeconds;
    private Direction _turnedFrom = Direction.Right;

    /// <summary>Whether they're a parts figure that plays clips.</summary>
    public bool PlaysClips => Body is { Joints: not null } && Skeleton.Current is not null;

    /// <summary>Plays a clip by name (ClipLibrary) until another pose or Release. A non-looping clip holds its last pose.</summary>
    /// <param name="name">Clip name or alias.</param>
    /// <returns>Its length in seconds, or 0 if they don't play clips or the clip doesn't exist.</returns>
    public float PlayClip(string name)
    {
        if (!PlaysClips || !ClipLibrary.TryGet(name, Body.Base, out Clip clip)) return 0f;
        _pose = WalkerPose.None;
        _move = null;
        _gesture = clip;
        return clip.Length;
    }

    /// <summary>
    /// Plays a fight move by clip name: an auto attack ("auto-polearm-2", ClipLibrary.AutoName), a
    /// skill ("skill-warden-shield-bash"), a reaction ("hurt", "block", "knockdown", "die"), or a held
    /// telegraph. It blends in over the clip's Blend and fires ClipEvent for each event. When a
    /// non-looping clip ends they go back to standing (ready stance in a fight) unless hold is set (a
    /// death, or a knockdown until the get-up). Creatures drawn from sheets play the same names as
    /// procedural motion with the same events. A missing clip falls back to the closest one (an auto
    /// attack to the weapon's strike) so the fight never stalls.
    /// </summary>
    /// <param name="name">Clip name.</param>
    /// <param name="restart">Whether to restart it if it's already playing (a second hit of the same swing).</param>
    /// <param name="speed">Playback speed (haste).</param>
    /// <param name="hold">Whether to hold the last pose when it ends, until the next move or Release.</param>
    /// <returns>The clip (its length and event times divided by speed give the timing), or null for a figure with no clips and no sheet.</returns>
    public Clip PlayMove(string name, bool restart = true, float speed = 1f, bool hold = false)
    {
        Clip clip = PlaysClips ? ClipLibrary.Get(name, Body.Base) ?? Fallback(name) : Sheet is not null || Body is not null ? CreatureMotion.ClipFor(name) : null;
        if (name is "getup" or "revive" or "stand") RecoverKnock();
        if (clip is null) return null;
        _gesture = null;
        _pose = WalkerPose.None;
        if (clip != _move || restart)
        {
            _moveRestart = true;
            _moveTime = 0f;
            _moveKind = CreatureMotion.Kind(name);
        }
        _move = clip;
        _moveHold = hold;
        _moveSpeed = MathF.Max(0.05f, speed);
        return clip;
    }

    /// <summary>Stops the current move, back to standing (or the ready stance).</summary>
    public void StopMove() => _move = null;

    /// <summary>Fallback clip for a missing move: auto attacks and skills use the weapon's strike, telegraphs its wind-up, knockdown a fall, get-up standing, victory the one-handed one.</summary>
    private Clip Fallback(string name)
    {
        string weapon = Weapon;
        Clip Strike() => ClipLibrary.ForMove("strike", weapon) ?? ClipLibrary.Get("strike-one-hand");
        if (name.StartsWith("auto-", StringComparison.Ordinal) || name.StartsWith("skill-", StringComparison.Ordinal) || name.StartsWith("foe-", StringComparison.Ordinal))
            return Strike();
        if (name.StartsWith("telegraph", StringComparison.Ordinal)) return ClipLibrary.ForMove("windup", weapon);
        if (name.StartsWith("victory", StringComparison.Ordinal)) return ClipLibrary.Get("victory-one-hand");
        return name switch
        {
            "knockdown" => ClipLibrary.Get("fall") ?? ClipLibrary.Get("downed"),
            "getup" => ClipLibrary.Get("stand") ?? ClipLibrary.Get("revive"),
            "ready" => ClipLibrary.Get(IdleClip, Body.Base),
            _ => null,
        };
    }

    /// <summary>Moves the figure out and back with easing: a lunge, a recoil from a hit, or a sidestep from a miss.</summary>
    /// <param name="by">Max offset, in world pixels.</param>
    /// <param name="seconds">Total time out and back.</param>
    public void Nudge(Vector2 by, float seconds)
    {
        _nudge = by;
        _nudgeClock = 0f;
        _nudgeLength = MathF.Max(seconds, float.Epsilon);
    }

    /// <summary>
    /// Hit-stop on this figure only: its clip, nudges, squash, knockback and springs pause for some
    /// frames while the world continues. The victim shakes a pixel or two horizontally (vertically if
    /// airborne), tapering off. The attacker creeps forward.
    /// </summary>
    /// <param name="frames">Frames at 60 per second (Feel.HitStopFrames).</param>
    /// <param name="role">Which side of the hit it's on.</param>
    /// <param name="shake">Starting shake distance for the victim, in world pixels.</param>
    /// <param name="airborne">Whether it's in the air, so it shakes vertically.</param>
    public void Freeze(int frames, HitStopRole role, float shake = 1.5f, bool airborne = false) =>
        _hitStop.Start(frames, role, shake, airborne ? Vector2.UnitY : Vector2.UnitX);

    /// <summary>Flashes the figure white in its own shape: full strength for some frames, then fading. Does nothing if flashes are off in the options.</summary>
    /// <param name="frames">Frames at full strength (Feel.FlashFrames, CriticalFlashFrames).</param>
    /// <param name="fadeFrames">Frames to fade out over.</param>
    public void FlashWhite(int frames = Feel.FlashFrames, int fadeFrames = Feel.FlashFadeFrames)
    {
        if (!Flashes) return;
        _whiteHold = Feel.Seconds(frames);
        _whiteFade = Feel.Seconds(Math.Max(0, fadeFrames));
        _whiteClock = 0f;
        Prepare();
    }

    /// <summary>Tints the figure a color (an element's, a heal's green) that fades over some frames. Used after a spell's white flash.</summary>
    /// <param name="colour">The color.</param>
    /// <param name="frames">Frames to fade over.</param>
    public void FlashTint(Color colour, int frames = Feel.ElementTintFrames)
    {
        if (!Flashes) return;
        _tintColour = colour;
        _tintLength = Feel.Seconds(Math.Max(1, frames));
        _tintClock = 0f;
        Prepare();
    }

    /// <summary>Squashes the figure around its feet, keeping volume: shorter and wider at once, springing back over some frames. A negative amount stretches it taller.</summary>
    /// <param name="amount">How much shorter at first (0.15 is 85% height).</param>
    /// <param name="frames">Frames to spring back.</param>
    public void Squash(float amount, int frames = Feel.SquashFrames)
    {
        _squashAmount = MathHelper.Clamp(amount, -0.5f, 0.5f);
        _squashLength = Feel.Seconds(Math.Max(1, frames));
        _squashClock = 0f;
    }

    /// <summary>Knocks the figure along the floor: out fast then back (a hit), or out and staying (a kill pop, a death slide).</summary>
    /// <param name="by">Distance in world pixels (Feel.Knock).</param>
    /// <param name="seconds">Total time.</param>
    /// <param name="stays">Whether it stays out instead of coming back.</param>
    public void Knockback(Vector2 by, float seconds = Feel.KnockSeconds, bool stays = false)
    {
        _knock = by;
        _knockLength = MathF.Max(seconds, float.Epsilon);
        _knockClock = 0f;
        _knockStays = stays;
    }

    /// <summary>
    /// Takes a hit as the feel spec describes: both fighters freeze (Feel.HitStopFrames) with this one
    /// shaking, a white flash for 2 frames (4 on a crit) then the element tint for spells, a squash,
    /// and a knockback away from the attacker. The screen plays the flinch clip.
    /// </summary>
    /// <param name="attacker">The attacker, also frozen (creeping), or null for a hit from no one (a trap, a tick).</param>
    /// <param name="damage">Damage dealt.</param>
    /// <param name="most">This fighter's max HP.</param>
    /// <param name="critical">Whether it was a crit.</param>
    /// <param name="kill">Whether it killed or downed.</param>
    /// <param name="heavy">Whether it was a heavy skill instead of an auto attack.</param>
    /// <param name="element">Spell color for the tint after the white flash, or null for a weapon.</param>
    /// <returns>Hit-stop length in frames.</returns>
    public int TakeHit(WalkerSprite attacker, int damage, int most, bool critical, bool kill, bool heavy, Color? element = null)
    {
        int frames = Feel.HitStopFrames(damage, most, critical, kill);
        Freeze(frames, HitStopRole.Victim, heavy || critical ? 2f : 1.25f);
        attacker?.Freeze(frames, HitStopRole.Attacker);
        FlashWhite(critical || kill ? Feel.CriticalFlashFrames : Feel.FlashFrames);
        if (element is Color tint) FlashTint(tint);
        Squash(heavy || critical || kill ? Feel.HeavySquash : Feel.LightSquash);
        float away = attacker is null ? (Facing == Direction.Left ? 1f : -1f) : MathF.Sign(Position.X - attacker.Position.X);
        if (away == 0f) away = Facing == Direction.Left ? 1f : -1f;
        Knockback(new Vector2(away * Feel.Knock(heavy, critical, kill), 0f), kill ? 0.3f : Feel.KnockSeconds, kill);
        return frames;
    }

    /// <summary>Builds the white copies of the figure's pictures now so the first flash doesn't have to wait.</summary>
    private void Prepare()
    {
        if (Body is ImportedFigure body)
        {
            foreach (ImportedFigure.Piece piece in body.Rig) Silhouettes.Of(piece.Picture);
            if (body.Rig.Count == 0) Silhouettes.Of(body.Picture);
        }
        else Silhouettes.Of(Sheet);
    }

    /// <summary>
    /// Runs the walk cycle or idle, ticks the pose, nudge and flash timers, and eases an imported
    /// picture toward its pose. A hit-stop pauses everything on the figure except the flash and walk.
    /// </summary>
    /// <param name="gameTime">Frame timing.</param>
    public void Update(GameTime gameTime) => Update((float)gameTime.ElapsedGameTime.TotalSeconds);

    /// <summary>Runs the walk cycle or idle, ticks the pose, nudge and flash timers, and eases an imported picture toward its pose.</summary>
    /// <param name="seconds">Seconds since the last update.</param>
    public void Update(float seconds)
    {
        // The figure's own clock: frozen (or creeping) during hit-stop.
        float own = _hitStop.Scale(seconds);
        _nudgeClock = MathF.Min(_nudgeLength, _nudgeClock + own);
        _whiteClock = MathF.Min(_whiteHold + _whiteFade + 1f, _whiteClock + seconds);
        _tintClock = MathF.Min(_tintLength, _tintClock + seconds);
        _squashClock = MathF.Min(_squashLength, _squashClock + own);
        _turnClock = MathF.Min(TurnSeconds, _turnClock + seconds);
        _knockClock = MathF.Min(_knockLength, _knockClock + own);
        if (_pose != WalkerPose.None && !_poseHeld)
        {
            _poseLeft -= own;
            if (_poseLeft <= 0f) _pose = WalkerPose.None;
        }
        Measure(seconds);
        Settle(own);
        Animate(own);
        Swing(own);
        _trail.Update(own);
        _posedClock += seconds;

        if (!IsWalking)
        {
            _clock = 0f;
            _frame = 0;
            return;
        }

        _clock += seconds;
        int frame = 1 + (int)(_clock / StepTime) % WalkFrames;

        // The first step happens right away so even a quick tap makes a footstep. A parts figure
        // steps when its clip's feet land instead (Animate).
        if (frame != _frame && (frame == 1 || frame == 3) && !_clipSteps) Stepped?.Invoke();
        _frame = frame;
    }

    /// <summary>Eases the ground speed toward how far they've moved since the last update.</summary>
    /// <param name="seconds">Time since the last update.</param>
    private void Measure(float seconds)
    {
        if (seconds <= 0f) return;
        if (_measured)
        {
            float moved = Vector2.Distance(Position, _lastPosition) / seconds;
            if (moved > MaxGroundSpeed) moved = _groundSpeed;
            _groundSpeed += (moved - _groundSpeed) * (1f - MathF.Exp(-seconds / SpeedSettle));
        }
        _lastPosition = Position;
        _measured = true;
    }

    /// <summary>Turns to face a point: the closest of the four directions, or with SideOnly on, left or right depending on which side it's on.</summary>
    /// <param name="target">The point, in world pixels. With SideOnly on, they don't turn if it's straight above or below.</param>
    public void Face(Vector2 target)
    {
        Vector2 to = target - Position;
        if (SideOnly)
        {
            if (to.X != 0f) Facing = to.X < 0f ? Direction.Left : Direction.Right;
            return;
        }
        if (to == Vector2.Zero) return;

        Facing = MathF.Abs(to.X) > MathF.Abs(to.Y)
            ? to.X < 0f ? Direction.Left : Direction.Right
            : to.Y < 0f ? Direction.Up : Direction.Down;
    }

    /// <summary>Draw offset from the position: nudge, knockback and hit-stop shake, in world pixels.</summary>
    private Vector2 Displacement
    {
        get
        {
            Vector2 knock = Vector2.Zero;
            if (_knockClock < _knockLength || _knockStays)
            {
                float u = MathHelper.Clamp(_knockClock / _knockLength, 0f, 1f);
                // Out with an ease-out in the first fifth, then smoothly back (unless it stays).
                float o = u < 0.2f ? 1f - (1f - u / 0.2f) * (1f - u / 0.2f) : _knockStays ? 1f : 1f - SmoothStep((u - 0.2f) / 0.8f);
                knock = _knock * o;
            }
            return _nudge * MathF.Sin(MathHelper.Pi * _nudgeClock / _nudgeLength) + knock + _hitStop.Offset;
        }
    }

    /// <summary>Current squash around the feet: x and y scale.</summary>
    private Vector2 SquashNow
    {
        get
        {
            if (_squashClock >= _squashLength || _squashAmount == 0f) return Vector2.One;
            float u = _squashClock / _squashLength;
            // Springing back: overshoots a bit, then settles.
            float s = _squashAmount * MathF.Exp(-3.5f * u) * MathF.Cos(u * MathF.PI * 1.5f);
            float tall = 1f - s;
            return new Vector2(1f / MathF.Max(0.2f, tall), tall);
        }
    }

    /// <summary>Current flash strength over the figure: the white plus the tint color at its strength (premultiplied, combined).</summary>
    private Color Overlay
    {
        get
        {
            float white = 0f;
            if (_whiteClock < _whiteHold) white = 1f;
            else if (_whiteFade > 0f && _whiteClock < _whiteHold + _whiteFade) white = 1f - (_whiteClock - _whiteHold) / _whiteFade;
            float tint = _tintClock < _tintLength ? 0.7f * (1f - _tintClock / _tintLength) : 0f;
            if (white <= 0f && tint <= 0f) return Color.Transparent;
            white *= 0.65f;
            Vector4 c = Vector4.One * white + _tintColour.ToVector4() * tint * (1f - white);
            return new Color(Vector4.Min(c, Vector4.One));
        }
    }

    /// <summary>Draws the shadow and sprite at Position with the current nudge, flash and fade: a sheet frame or the imported picture.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with, in world space. Point-sampled.</param>
    /// <param name="layerDepth">Sort depth. The map works this out from the feet's y position.</param>
    /// <param name="pixel">One screen pixel in world pixels. The feet snap to it so the sprite doesn't crawl.</param>
    /// <param name="tint">Color to multiply the sprite by (the map's tint). Not applied to the shadow, which stays black.</param>
    public void Draw(SpriteBatch spriteBatch, float layerDepth, float pixel, Color tint)
    {
        if (Sheet is null && Body is null || Opacity <= 0f) return;

        // A figure without clips is posed by its move, if it has one.
        CreaturePose posed = PlaysClips ? CreaturePose.Rest : CreaturePoseNow();
        float sign = Facing == Direction.Left ? -1f : 1f;

        // Between screen pixels, art pixels would alternate between two and four screen pixels wide.
        Vector2 at = Position + Displacement + new Vector2(posed.Offset.X * sign, posed.Offset.Y);
        // In the pixel look everyone stands on a whole art pixel.
        float art = ImportedFigure.Texel * ArtSettings.ArtScale;
        if (ArtSettings.Pixel) pixel = MathF.Max(pixel, art);
        var feet = new Vector2(MathF.Round(at.X / pixel) * pixel, MathF.Round(at.Y / pixel) * pixel);

        // A lying picture spreads its shadow back along the floor.
        float fall = _lying * _lying * (3f - 2f * _lying);
        Vector2 size = ShadowSize;
        float back = 0f;
        if (Body is not null)
        {
            size.X = MathHelper.Lerp(size.X, Size.Y * LyingShadow, fall);
            back = fall * Size.Y / 2f * (Facing == Direction.Left ? 1f : -1f);
        }
        var shadow = new Rectangle(
            (int)MathF.Round(feet.X + back - size.X / 2f),
            (int)MathF.Round(feet.Y - size.Y / 2f),
            (int)size.X,
            (int)size.Y);
        float opacity = Opacity * posed.Alpha;
        if (ArtSettings.Pixel)
        {
            int wide = Math.Max(2, (int)MathF.Round(size.X / art)), deep = Math.Max(1, (int)MathF.Round(size.Y / art));
            var corner = new Vector2(MathF.Round((feet.X + back) / art - wide / 2f) * art, MathF.Round(feet.Y / art - deep / 2f) * art);
            spriteBatch.Draw(PixelShadow.Of(spriteBatch.GraphicsDevice, wide, deep), corner, null, PixelShadow.Colour * opacity, 0f, Vector2.Zero, art,
                SpriteEffects.None, MathF.Min(1f, layerDepth + 0.0001f));
        }
        else spriteBatch.Draw(_shadow, shadow, null, ShadowColor * opacity, 0f, Vector2.Zero, SpriteEffects.None, MathF.Min(1f, layerDepth + 0.0001f));

        Color colour = tint * opacity;
        Color overlay = Overlay;
        if (posed.Tint.A > 0) overlay = new Color(Vector4.Min(overlay.ToVector4() + posed.Tint.ToVector4(), Vector4.One));
        overlay *= opacity;
        if (People is PeopleSheet people)
        {
            DrawPeople(spriteBatch, people, feet, colour, overlay, layerDepth);
            return;
        }
        if (Body is not null)
        {
            DrawArt(spriteBatch, feet, pixel, colour, overlay, layerDepth, fall, posed);
            return;
        }

        int texels = SheetTexels;
        var frame = new Point(Shape.Frame.X * texels, Shape.Frame.Y * texels);
        int column = posed.Column >= 0 && HasPoses ? posed.Column : _pose != WalkerPose.None && HasPoses ? WalkFrames + (int)_pose : _frame;
        var source = new Rectangle(column * frame.X, (int)Facing * frame.Y, frame.X, frame.Y);
        Vector2 squash = SquashNow * posed.Scale / texels;
        Vector2 origin = Shape.Feet * texels;
        float lean = posed.Lean * sign;
        spriteBatch.Draw(Sheet, feet, source, colour, lean, origin, squash, SpriteEffects.None, layerDepth);
        if (overlay.A > 0 && Silhouettes.Of(Sheet) is Texture2D white)
            spriteBatch.Draw(white, feet, source, overlay, lean, origin, squash, SpriteEffects.None, MathF.Max(0f, layerDepth - PieceStep / 2f));
    }

    /// <summary>Pose for a figure without clips from its current move (CreatureMotion), or breathing if it has none.</summary>
    private CreaturePose CreaturePoseNow()
    {
        if (_move is not null) return CreatureMotion.Pose(_moveKind, _moveTime, _move.Length, _breath);
        if (_pose == WalkerPose.None && !IsWalking) return CreatureMotion.Pose(CreatureMotion.Move.Idle, 0f, 1f, _breath);
        return CreaturePose.Rest;
    }

    /// <summary>Draws the imported picture at the feet: mirrored facing left, breathing, bobbing and leaning when walking, leaning into its pose, and lying back as it falls.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with, in world space. Point-sampled.</param>
    /// <param name="feet">Feet position, snapped to screen pixels.</param>
    /// <param name="pixel">One screen pixel in world pixels, for snapping the bob and lift.</param>
    /// <param name="colour">Tint, flash and fade combined.</param>
    /// <param name="overlay">White flash and tint, premultiplied, faded with the figure.</param>
    /// <param name="layerDepth">Sort depth.</param>
    /// <param name="fall">How far it's lying down, eased: 0 standing, 1 flat.</param>
    /// <param name="posed">A move's pose, for a picture without clips.</param>
    private void DrawArt(SpriteBatch spriteBatch, Vector2 feet, float pixel, Color colour, Color overlay, float layerDepth, float fall, CreaturePose posed)
    {
        bool left = Facing == Direction.Left;
        float stride = _clock / (StepTime * WalkFrames) * MathHelper.TwoPi;
        float bob = IsWalking ? WalkBob * MathF.Abs(MathF.Sin(stride)) : 0f;
        float lean = _lean + posed.Lean + (IsWalking ? WalkLean + WalkSway * MathF.Sin(stride) : 0f);
        float stretch = MathHelper.Lerp(1f + _stretch + Breath * MathF.Sin(_breath / BreathSeconds * MathHelper.TwoPi), 1f, fall);
        float rotation = (left ? -1f : 1f) * MathHelper.Lerp(lean, -MathHelper.PiOver2, fall);
        ImportedFigure body = Body;
        float rest = fall * MathF.Min(body.Feet.X, body.Picture.Height * LyingRest) * ImportedFigure.Texel;

        if (PlaysClips && body.Rig.Count > 0)
        {
            DrawRigged(spriteBatch, body, feet, new Vector2(ImportedFigure.Texel), colour, overlay, layerDepth);
            return;
        }
        var at = new Vector2(feet.X, feet.Y - MathF.Round((bob + rest) / pixel) * pixel);
        Vector2 scale = new Vector2(ImportedFigure.Texel, ImportedFigure.Texel * stretch) * SquashNow * posed.Scale;
        var origin = new Vector2(left ? body.Picture.Width - body.Feet.X : body.Feet.X, body.Feet.Y);
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(body.Picture, at, null, colour, rotation, origin, scale, flip, layerDepth);
        if (overlay.A > 0 && Silhouettes.Of(body.Picture) is Texture2D white)
            spriteBatch.Draw(white, at, null, overlay, rotation, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep / 2f));
    }

    /// <summary>
    /// Draws a parts figure piece by piece in its current clip pose. Solves the skeleton
    /// (Skeleton.Solve), draws each piece rotated and scaled with its bone around its joint, mirrored
    /// facing left, back to front, with the clip's front pieces after the head. The whole figure is
    /// squashed around the feet, the skirt and cape swing on their springs, the weapon smears with
    /// ghosts during a trail window, and each piece gets the flash in its own shape. Then the cast
    /// glow in the near hand.
    /// </summary>
    private void DrawRigged(SpriteBatch spriteBatch, ImportedFigure body, Vector2 at, Vector2 scale, Color colour, Color overlay, float layerDepth)
    {
        Skeleton skeleton = Skeleton.Current;
        if (_player is null || _joints is null || _joints.Length != skeleton.Count) Animate(0f);
        bool left = Facing == Direction.Left;
        float sign = left ? -1f : 1f;
        FillJoints(body, skeleton);
        skeleton.Solve(_player.Pose, _joints, body.RigPx, _turns, _at, _linear);
        Vector2 squash = SquashNow;
        Linear2 global = Linear2.Stretch(squash.X, squash.Y);
        bool squashed = squash != Vector2.One;
        _placedFeet = at;
        _placedSign = sign;
        _placedSquash = global;
        Vector2 Place(Vector2 onPicture) => at + global.Apply(onPicture - body.Feet) * new Vector2(sign, 1f) * scale;

        if (ArtSettings.Pixel && body.Pixel is not null)
        {
            DrawPosed(spriteBatch, body, skeleton, at, colour, overlay, layerDepth);
            DrawGlow(spriteBatch, body, skeleton, Place, layerDepth);
            return;
        }

        Order(body, _player.Time);
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        for (int k = 0; k < _order.Count; k++)
        {
            ImportedFigure.Piece piece = _order[k];
            int i = skeleton.IndexOf(piece.Bone);
            if (i < 0) continue;
            bool plain = !Swung(piece, i, _at, _linear, out Vector2 where, out Vector2 about, out Linear2 linear) && !squashed && !ScaledAbove(skeleton, i);
            Vector2 origin = about - piece.Offset;

            float turn;
            Vector2 stretch;
            if (plain)
            {
                BonePose own = _player.Pose[i];
                turn = _turns[i];
                stretch = new Vector2(own.Sx, own.Sy);
            }
            else (global * linear).Decompose(out turn, out stretch);

            if (left) origin.X = piece.Picture.Width - origin.X;
            float depth = MathF.Min(1f, layerDepth + (_order.Count - 1 - k) * PieceStep);
            Vector2 placed = Place(where);
            spriteBatch.Draw(piece.Picture, placed, null, colour, sign * turn, origin, scale * stretch, flip, depth);
            if (overlay.A > 0 && Silhouettes.Of(piece.Picture) is Texture2D white)
                spriteBatch.Draw(white, placed, null, overlay, sign * turn, origin, scale * stretch, flip, MathF.Max(0f, depth - PieceStep / 2f));

            // The weapon's ghosts, older and fainter, just behind it.
            if (piece.Key == RigComposer.Weapon && _trail.Live)
            {
                IReadOnlyList<WeaponTrail.Sample> all = _trail.All;
                int drawn = 0;
                for (int g = all.Count - 2; g >= 0 && drawn < WeaponTrail.Ghosts; g -= 2, drawn++)
                {
                    WeaponTrail.Sample ghost = all[g];
                    float strength = WeaponTrail.GhostAt(drawn) * (1f - ghost.Age / WeaponTrail.Life);
                    if (strength <= 0.01f) continue;
                    spriteBatch.Draw(piece.Picture, ghost.At, null, colour * strength, ghost.Turn, origin, ghost.Scale, flip, MathF.Min(1f, depth + PieceStep / 2f));
                }
            }
        }

        DrawGlow(spriteBatch, body, skeleton, Place, layerDepth);
    }

    /// <summary>
    /// Puts the pieces in draw order for a clip time into _order: back to front, with the clip's
    /// front pieces moved to just after the head and its behind-head pieces to just before it.
    /// </summary>
    /// <param name="body">The figure.</param>
    /// <param name="time">Seconds into the current clip.</param>
    private void Order(ImportedFigure body, float time)
    {
        _order.Clear();
        IReadOnlyList<string> front = _player.Clip?.Front ?? Array.Empty<string>();
        bool Behind(ImportedFigure.Piece p) => p.Key == RigComposer.Weapon || _player.Clip?.BehindHead(p.Bone, time) == true ||
            (_player.Clip is Clip c && Contains(c.BeforeHead, p.Key));
        int afterHead = -1;
        // When running, the near foot uses its side-on picture (the clip swaps it). Otherwise its own.
        bool sideFoot = _player.Clip?.PartOf("foot_near", time) == "side" && HasPiece(body, RigComposer.SideFoot);
        foreach (ImportedFigure.Piece piece in body.Rig)
        {
            if (piece.Key == (sideFoot ? "foot_near" : RigComposer.SideFoot) || !Counts(piece)) continue;
            if (Behind(piece) || (front.Count > 0 && Contains(front, piece.Bone))) continue;
            _order.Add(piece);
            if (piece.Key == "head") afterHead = _order.Count;
        }
        if (front.Count > 0)
        {
            int at0 = afterHead < 0 ? _order.Count : afterHead;
            foreach (ImportedFigure.Piece piece in body.Rig)
                if (piece.Key != (sideFoot ? "foot_near" : RigComposer.SideFoot) && Counts(piece) && !Behind(piece) && Contains(front, piece.Bone)) _order.Insert(at0++, piece);
        }
        int beforeHead = _order.FindIndex(p => p.Key == "head");
        if (beforeHead < 0) beforeHead = _order.Count;
        foreach (ImportedFigure.Piece piece in body.Rig)
            if (piece.Key != (sideFoot ? "foot_near" : RigComposer.SideFoot) && Counts(piece) && Behind(piece)) _order.Insert(beforeHead++, piece);
    }

    /// <summary>Whether a piece belongs in the current look. Pixel-kit-only pieces (a cape or weapon that was never painted) don't count in the painted look.</summary>
    private static bool Counts(ImportedFigure.Piece piece) => !piece.PixelOnly || ArtSettings.Pixel;

    /// <summary>
    /// Where a piece is drawn in a pose and its rotation and scale: its bone's, with the skirt and cape
    /// swung by their springs (the cape around the top of its own picture) and the weapon smeared
    /// along its blade.
    /// </summary>
    /// <param name="piece">The piece.</param>
    /// <param name="bone">Its bone's index in the skeleton.</param>
    /// <param name="at">Each bone's joint position in the pose, on the picture.</param>
    /// <param name="whole">Each bone's rotation and scale in the pose.</param>
    /// <param name="where">Where the pivot is drawn, on the picture.</param>
    /// <param name="about">The pivot, on the picture at rest.</param>
    /// <param name="linear">Rotation and scale.</param>
    /// <returns>Whether a spring or the smear changed it from its bone's own.</returns>
    private bool Swung(ImportedFigure.Piece piece, int bone, Vector2[] at, Linear2[] whole, out Vector2 where, out Vector2 about, out Linear2 linear)
    {
        where = at[bone];
        about = piece.Pivot;
        linear = whole[bone];
        if (piece.Key == "skirt" && _skirtSwing != 0f)
        {
            linear *= Linear2.Turn(MathHelper.ToRadians(_skirtSwing));
            return true;
        }
        if (piece.Key == RigComposer.Cape && _capeSwing != 0f)
        {
            // The cape hangs from the middle of the top of its picture and swings around there.
            about = piece.Offset + new Vector2(piece.Picture.Width / 2f, 0f);
            where = at[bone] + whole[bone].Apply(about - piece.Pivot);
            linear *= Linear2.Turn(MathHelper.ToRadians(_capeSwing));
            return true;
        }
        if (piece.Key == RigComposer.Weapon && _smear > 0f)
        {
            Vector2 axis = WeaponShape.Of(piece.Picture, piece.Pivot - piece.Offset).Axis;
            float s = _smear;
            linear *= new Linear2(1f + s * axis.X * axis.X, s * axis.X * axis.Y, s * axis.X * axis.Y, 1f + s * axis.Y * axis.Y);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Draws the pixel look figure: one sprite frame of the pose (PixelPoser), one texel per art
    /// pixel. The pose is the clip's at the last 1/12 second step, so it steps like hand-drawn frames
    /// while the position still moves every frame. A steady pose is a cached frame shared by everyone
    /// with the figure (PixelFrames). While blending from the last clip, squashed or smearing, it's
    /// drawn on the walker's own texture, again only when the step or (on a beat) one of those
    /// changes. What the fight reads (clip time, events, bone positions) is unaffected.
    /// </summary>
    private void DrawPosed(SpriteBatch spriteBatch, ImportedFigure body, Skeleton skeleton, Vector2 at, Color colour, Color overlay, float layerDepth)
    {
        Clip clip = _player.Clip;
        bool held = clip is null || _player.Finished;
        int step = clip is null ? 0 : held ? PixelFrames.Held : (int)MathF.Floor(_player.Time * ArtSettings.PoseRate + 1e-3f);
        float time = clip is null ? 0f : held ? _player.Time : step / ArtSettings.PoseRate;
        int beat = (int)(_posedClock * ArtSettings.PoseRate);
        Vector2 squash = SquashNow;

        if (squash == Vector2.One && _smear == 0f && _player.SettledAt(time))
        {
            // Steady pose: the clip's own frame, cached for everyone with this figure.
            var key = new PixelFrames.Key(body.Pixel, clip, step, (int)MathF.Round(_skirtSwing / PixelFrames.SwingStep), (int)MathF.Round(_capeSwing / PixelFrames.SwingStep));
            if (_sprite is null || key != _frameKey)
            {
                if (!PixelFrames.TryGet(key, out PixelFrame kept))
                {
                    float skirt = _skirtSwing, cape = _capeSwing;
                    _skirtSwing = key.Skirt * PixelFrames.SwingStep;
                    _capeSwing = key.Cape * PixelFrames.SwingStep;
                    LayPose(body, skeleton, time, squash);
                    _skirtSwing = skirt;
                    _capeSwing = cape;
                    kept = _poser.Bake(spriteBatch.GraphicsDevice);
                    if (kept is not null) PixelFrames.Add(key, kept);
                }
                _sprite = kept;
                _frameKey = key;
            }
            _posedBody = null;
        }
        else
        {
            bool moved = squash != _posedSquash || MathF.Abs(_skirtSwing - _posedSkirt) > 0.5f || MathF.Abs(_capeSwing - _posedCape) > 0.5f || _smear != _posedSmear;
            if (_sprite is null || body != _posedBody || clip != _posedClip || time != _posedTime || moved && beat != _posedBeat)
            {
                _posedBody = body;
                _posedClip = clip;
                _posedTime = time;
                _posedBeat = beat;
                _posedSquash = squash;
                _posedSkirt = _skirtSwing;
                _posedCape = _capeSwing;
                _posedSmear = _smear;
                LayPose(body, skeleton, time, squash);
                _sprite = _poser.End(spriteBatch.GraphicsDevice);
            }
            _frameKey = default;
        }
        if (_sprite is null) return;
        _sprite.Used = PixelFrames.Now;

        // Mid-turn: the old facing while it narrows, the new one as it widens.
        float turn = _turnClock / TurnSeconds;
        bool left = (turn < 0.5f ? _turnedFrom : Facing) == Direction.Left;
        Vector2 origin = _sprite.Feet;
        if (left) origin.X = _sprite.Source.Width - origin.X;
        SpriteEffects flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        var scale = new Vector2(ImportedFigure.Texel * ArtSettings.ArtScale);
        if (turn < 1f) scale.X *= MathF.Max(0.2f, MathF.Abs(MathF.Cos(turn * MathF.PI)));
        spriteBatch.Draw(_sprite.Texture, at, _sprite.Source, colour, 0f, origin, scale, flip, layerDepth);
        if (overlay.A > 0) spriteBatch.Draw(_sprite.Texture, at, _sprite.Flash, overlay, 0f, origin, scale, flip, MathF.Max(0f, layerDepth - PieceStep / 2f));
    }

    /// <summary>Adds the figure's pieces to the poser in the clip's pose at a time, squashed, ready to finish as a frame.</summary>
    private void LayPose(ImportedFigure body, Skeleton skeleton, float time, Vector2 squash)
    {
        _poser ??= new PixelPoser();
        _stepPose ??= new BonePose[skeleton.Count];
        _stepTurns ??= new float[skeleton.Count];
        _stepAt ??= new Vector2[skeleton.Count];
        _stepLinear ??= new Linear2[skeleton.Count];
        _player.PoseStepped(time, _stepPose);
        // A pixel kit figure is posed around its build's own joints on the art-pixel grid, not the
        // painting's, so at rest every piece lands exactly where it was drawn.
        PixelRig rig = body.Pixel;
        Vector2[] joints = _joints;
        if (rig.Joints is not null)
        {
            joints = _stepJoints ??= new Vector2[skeleton.Count];
            for (int i = 0; i < skeleton.Count; i++)
                joints[i] = body.Feet + (rig.Joints.TryGetValue(skeleton.Names[i], out Vector2 joint) ? joint * ArtSettings.ArtScale : Vector2.Zero);
        }
        skeleton.Solve(_stepPose, joints, body.RigPx, _stepTurns, _stepAt, _stepLinear);
        Order(body, time);

        Linear2 global = Linear2.Stretch(squash.X, squash.Y);
        _poser.Begin(rig);
        foreach (ImportedFigure.Piece piece in _order)
        {
            int i = skeleton.IndexOf(piece.Bone);
            if (i < 0) continue;
            Swung(piece, i, _stepAt, _stepLinear, out Vector2 where, out Vector2 about, out Linear2 linear);
            if (rig.Joints is not null)
            {
                about = joints[i];
                where = _stepAt[i];
                if (piece.Key == RigComposer.Cape && _capeSwing != 0f && rig.CapeHang is Vector2 hang)
                {
                    about = body.Feet + hang * ArtSettings.ArtScale;
                    where = _stepAt[i] + _stepLinear[i].Apply(about - joints[i]);
                }
            }
            _poser.Add(piece.Key, global * linear, (about - body.Feet) / ArtSettings.ArtScale, global.Apply(where - body.Feet) / ArtSettings.ArtScale);
        }
    }

    /// <summary>The cast glow in the near hand, if there is one.</summary>
    private void DrawGlow(SpriteBatch spriteBatch, ImportedFigure body, Skeleton skeleton, Func<Vector2, Vector2> place, float layerDepth)
    {
        if (_glow <= 0.01f) return;
        int hand = skeleton.IndexOf("hand_near");
        if (hand < 0) return;
        float size = body.Size.Y * CastGlowSize * (0.85f + 0.15f * MathF.Sin(_breath * 9f));
        spriteBatch.Draw(_shadow, place(_at[hand]), null, CastGlow * (_glow * 0.75f * Opacity), 0f, new Vector2(_shadow.Width, _shadow.Height) / 2f,
            size / _shadow.Width, SpriteEffects.None, MathF.Max(0f, layerDepth - PieceStep));
    }

    /// <summary>Draws the weapon trail, if there is one. Call between Begin and End of a ribbon batch with the camera matrix, after the room's batch.</summary>
    /// <param name="batch">The ribbon batch.</param>
    public void DrawTrail(RibbonBatch batch)
    {
        if (_trail.Live && Opacity > 0f) _trail.Draw(batch, Opacity);
    }

    /// <summary>
    /// Where a bone's joint was last drawn, in world pixels (hand_near for a projectile, head for a
    /// damage number). For a figure without clips, or a missing bone, a point up its middle at about
    /// that bone's height.
    /// </summary>
    /// <param name="bone">Bone name.</param>
    public Vector2 BonePosition(string bone)
    {
        Skeleton skeleton = Skeleton.Current;
        int i = skeleton?.IndexOf(bone) ?? -1;
        if (!PlaysClips || i < 0 || _at is null || Body is not ImportedFigure body)
        {
            float share = bone switch
            {
                "head" => 0.85f,
                "hand_near" or "hand_far" => 0.5f,
                "root" or "foot_near" or "foot_far" => 0f,
                _ => 0.55f,
            };
            return Position + Displacement - new Vector2(0f, Size.Y * share);
        }
        return _placedFeet + _placedSquash.Apply(_at[i] - body.Feet) * new Vector2(_placedSign, 1f) * ImportedFigure.Texel;
    }

    /// <summary>Where the weapon tip was last drawn, in world pixels. The near hand if they hold nothing.</summary>
    public Vector2 WeaponTip
    {
        get
        {
            if (!PlaysClips || Body is not ImportedFigure body || _at is null) return BonePosition("hand_near");
            foreach (ImportedFigure.Piece piece in body.Rig)
            {
                if (piece.Key != RigComposer.Weapon || !Counts(piece)) continue;
                int i = Skeleton.Current.IndexOf(piece.Bone);
                WeaponShape shape = WeaponShape.Of(piece.Picture, piece.Pivot - piece.Offset);
                Vector2 onPicture = _at[i] + _linear[i].Apply(shape.Tip + piece.Offset - piece.Pivot);
                return _placedFeet + _placedSquash.Apply(onPicture - body.Feet) * new Vector2(_placedSign, 1f) * ImportedFigure.Texel;
            }
            return BonePosition("hand_near");
        }
    }

    /// <summary>Whether any parent of a bone is scaled, so its piece has to use the full transform instead of its own rotation and scale.</summary>
    private bool ScaledAbove(Skeleton skeleton, int bone)
    {
        for (int p = skeleton.Parents[bone]; p >= 0; p = skeleton.Parents[p])
            if (_player.Pose[p].Sx != 1f || _player.Pose[p].Sy != 1f) return true;
        return false;
    }

    private void FillJoints(ImportedFigure body, Skeleton skeleton)
    {
        for (int i = 0; i < skeleton.Count; i++) _joints[i] = body.Joints.TryGetValue(skeleton.Names[i], out Vector2 joint) ? joint : body.Feet;
    }

    private static bool HasPiece(ImportedFigure body, string key)
    {
        foreach (ImportedFigure.Piece piece in body.Rig)
            if (piece.Key == key && Counts(piece)) return true;
        return false;
    }

    private static bool Contains(IReadOnlyList<string> names, string name)
    {
        for (int i = 0; i < names.Count; i++)
            if (names[i] == name) return true;
        return false;
    }

    /// <summary>
    /// For a parts figure, picks the clip for what they're doing and advances it: a held cutscene
    /// clip, else the fight move, else the fighting pose's move for the weapon held, else jog or
    /// stroll at their current pace, else idle (ready stance in a fight). Fires Stepped on footfalls
    /// and ClipEvent for each event, and samples the weapon trail during trail windows. A figure
    /// without clips just runs its move timer and fires its events.
    /// </summary>
    /// <param name="seconds">Time since the last update, on the figure's own clock.</param>
    private void Animate(float seconds)
    {
        if (!PlaysClips)
        {
            AnimateMove(seconds);
            return;
        }
        Skeleton skeleton = Skeleton.Current;
        if (_player is null || _joints is null || _joints.Length != skeleton.Count)
        {
            _player = new ClipPlayer(skeleton);
            _turns = new float[skeleton.Count];
            _linear = new Linear2[skeleton.Count];
            _joints = new Vector2[skeleton.Count];
            _at = new Vector2[skeleton.Count];
            _subPose = new BonePose[skeleton.Count];
            _subTurns = new float[skeleton.Count];
            _subAt = new Vector2[skeleton.Count];
            _subLinear = new Linear2[skeleton.Count];
        }
        ImportedFigure body = Body;

        // A finished move is cleared unless it holds.
        if (_move is { Loop: false } && !_moveHold && !_moveRestart && _player.Clip == _move && _player.Finished) _move = null;

        Clip clip = _gesture ?? _move ?? (_pose != WalkerPose.None ? PoseClip(_pose) : null);
        if (clip is null && IsWalking)
        {
            if (_groundSpeed >= JogFrom) _strolling = false;
            else if (_groundSpeed > InPlace && _groundSpeed < StrollUnder) _strolling = true;
            clip = ClipLibrary.Get(_strolling ? StrollClip : JogClip, body.Base);
        }
        clip ??= (InFight ?
            (ReadyStyle is not null ? ClipLibrary.Get($"ready-{ReadyStyle}-{WeaponKind}", body.Base) : null)
            ?? ClipLibrary.Get($"ready-{WeaponKind}", body.Base)
            ?? ClipLibrary.Get(ReadyClip, body.Base) : null) ?? ClipLibrary.Get(IdleClip, body.Base);

        // A moving clip plays at their actual pace so the feet stay planted.
        float pace = 1f;
        if (clip is { Speed: > 0f } && _groundSpeed > InPlace && body.RigPx > 0f)
            pace = Math.Clamp(_groundSpeed / (clip.Speed * body.RigPx * ImportedFigure.Texel), MinPace, MaxPace);
        if (clip == _move) pace = _moveSpeed;

        bool restart = clip == _move && _moveRestart;
        _moveRestart = false;
        float from = _player.Time;
        if (_player.Play(clip, pace, restart)) from = -1e-4f;
        _player.Update(seconds);
        float now = _player.Time;

        // Fire each event crossed since the last update, and sample the trail during a trail window.
        if (clip is not null && (seconds > 0f || from < 0f))
        {
            if (ClipEvent is not null) clip.Crossed(from, now, ev => ClipEvent?.Invoke(ev));
            SampleTrail(body, skeleton, clip, from, now, seconds);
        }

        // Each footstep since the last update.
        _clipSteps = clip is not null && clip.Steps.Count > 0;
        if (!_clipSteps || seconds <= 0f) return;
        foreach (float step in clip.Steps)
            if (now >= from ? step > from && step <= now : step > from || step <= now)
                Stepped?.Invoke();
    }

    /// <summary>For a figure without clips: runs its move timer, fires the move's events, and clears a finished move (unless it holds).</summary>
    private void AnimateMove(float seconds)
    {
        if (_move is null) return;
        float from = _moveRestart ? -1e-4f : _moveTime;
        _moveRestart = false;
        float to = _moveTime + seconds * _moveSpeed;
        if (_move.Loop) to %= _move.Length;
        else to = MathF.Min(to, _move.Length);
        _moveTime = to;
        Clip move = _move;
        if (ClipEvent is not null && (seconds > 0f || from < 0f)) move.Crossed(from, to, ev => ClipEvent?.Invoke(ev));
        if (!move.Loop && !_moveHold && _move == move && _moveTime >= move.Length) _move = null;
    }

    /// <summary>
    /// During a trail window, samples the weapon a few times between the last update and this one
    /// (solving the clip pose and skeleton at each) and adds them to the trail, with their age in the
    /// frame. Also sets the smear amount from how fast the near hand is rotating.
    /// </summary>
    private void SampleTrail(ImportedFigure body, Skeleton skeleton, Clip clip, float from, float now, float seconds)
    {
        _smear = 0f;
        if (clip.Trails.Count == 0 || now < from) return;
        // Drawn from a sheet with its own weapon: DrawWeapon feeds the trail instead.
        if (People?.Bare is not null) return;
        ImportedFigure.Piece weapon = null;
        foreach (ImportedFigure.Piece piece in body.Rig)
            if (piece.Key == RigComposer.Weapon && Counts(piece)) weapon = piece;
        int hand = weapon is null ? -1 : skeleton.IndexOf(weapon.Bone);
        if (hand < 0) return;

        FillJoints(body, skeleton);
        Vector2 origin = weapon.Pivot - weapon.Offset;
        WeaponShape shape = WeaponShape.Of(weapon.Picture, origin);
        float sign = Facing == Direction.Left ? -1f : 1f;
        Vector2 feet = Position + Displacement;
        Vector2 squash = SquashNow;
        Linear2 global = Linear2.Stretch(squash.X, squash.Y);
        var mirror = new Vector2(sign, 1f);
        Vector2 Place(Vector2 onPicture) => feet + global.Apply(onPicture - body.Feet) * mirror * ImportedFigure.Texel;

        float start = MathF.Max(0f, from);
        float lastTurn = float.NaN;
        for (int j = 1; j <= WeaponTrail.Samples; j++)
        {
            float t = start + (now - start) * j / WeaponTrail.Samples;
            if (!clip.Trailing(t)) continue;
            _player.PoseAt(t, _subPose);
            skeleton.Solve(_subPose, _joints, body.RigPx, _subTurns, _subAt, _subLinear);
            Linear2 linear = _subLinear[hand];
            Vector2 bladeBase = Place(_subAt[hand] + linear.Apply(shape.Base + weapon.Offset - weapon.Pivot));
            Vector2 tip = Place(_subAt[hand] + linear.Apply(shape.Tip + weapon.Offset - weapon.Pivot));
            (global * linear).Decompose(out float turn, out Vector2 stretch);
            float age = seconds * (WeaponTrail.Samples - j) / WeaponTrail.Samples;
            _trail.Add(bladeBase, tip, Place(_subAt[hand]), sign * turn, stretch * ImportedFigure.Texel, age);
            if (!float.IsNaN(lastTurn) && seconds > 0f)
            {
                float rate = MathF.Abs(MathHelper.ToDegrees(_subTurns[hand] - lastTurn)) * WeaponTrail.Samples / seconds;
                _smear = MathF.Max(_smear, SmearMost * MathHelper.Clamp(rate / SmearFull, 0f, 1f));
            }
            lastTurn = _subTurns[hand];
        }
    }

    /// <summary>
    /// Updates the springs on hanging things: the skirt follows the clip's angle and the cape the
    /// torso's, both dragged back by the hips' horizontal speed, and each piece swings by how far its
    /// spring lags. Nothing moves while frozen.
    /// </summary>
    /// <param name="seconds">Time since the last update, on the figure's own clock.</param>
    private void Swing(float seconds)
    {
        if (!PlaysClips || _player is null || Body is not ImportedFigure body) return;
        bool skirt = HasPiece(body, "skirt"), cape = HasPiece(body, RigComposer.Cape);
        if (!skirt && !cape) return;
        Skeleton skeleton = Skeleton.Current;
        FillJoints(body, skeleton);
        skeleton.Solve(_player.Pose, _joints, body.RigPx, _turns, _at, _linear);

        float sign = Facing == Direction.Left ? -1f : 1f;
        int hipsBone = skeleton.IndexOf("hips");
        float hips = sign * (Position.X + Displacement.X) + (hipsBone >= 0 ? _at[hipsBone].X * ImportedFigure.Texel : 0f);
        float speed = _hipsKnown && seconds > 0f ? (hips - _lastHips) / seconds : 0f;
        if (seconds > 0f || !_hipsKnown)
        {
            _lastHips = hips;
            _hipsKnown = true;
        }
        speed = MathHelper.Clamp(speed, -200f, 200f);

        int skirtBone = skeleton.IndexOf("skirt"), torso = skeleton.IndexOf("torso");
        if (skirt && skirtBone >= 0)
        {
            float clip = MathHelper.ToDegrees(_turns[skirtBone]);
            _skirtSwing = MathHelper.Clamp(_skirt.Update(seconds, clip + SkirtDrag * speed) - clip, -MostSwing, MostSwing);
        }
        if (cape && torso >= 0)
        {
            float body2 = MathHelper.ToDegrees(_turns[torso]);
            _capeSwing = MathHelper.Clamp(_cape.Update(seconds, body2 + CapeDrag * speed) - body2, -MostSwing, MostSwing);
        }
    }

    /// <summary>The clip for a fighting pose: wind-up and strike for the weapon held (WeaponKind, or one-handed if holding something, otherwise unarmed), cast, flinch, or lying down.</summary>
    private Clip PoseClip(WalkerPose pose)
    {
        string weapon = Weapon;
        return pose switch
        {
            WalkerPose.WindUp => ClipLibrary.ForMove("windup", weapon),
            WalkerPose.Strike => ClipLibrary.ForMove("strike", weapon),
            WalkerPose.Cast => ClipLibrary.ForMove("cast", null) ?? ClipLibrary.Get("cast"),
            WalkerPose.Hurt => ClipLibrary.Get("hurt"),
            WalkerPose.Downed => ClipLibrary.Get("downed"),
            _ => null,
        };
    }

    private static bool HoldsWeapon(ImportedFigure body)
    {
        foreach (ImportedFigure.Piece piece in body.Rig)
            if (piece.Key == RigComposer.Weapon && Counts(piece)) return true;
        return false;
    }

    /// <summary>Breathes, and eases an imported picture's lean and stretch toward its pose, and down to lying when Downed or back up when not.</summary>
    /// <param name="seconds">Time since the last update.</param>
    private void Settle(float seconds)
    {
        _breath = (_breath + seconds) % BreathSeconds;
        float toward = 1f - MathF.Exp(-PoseRate * seconds);
        _lean += (LeanOf(_pose) - _lean) * toward;
        _glow += ((_pose == WalkerPose.Cast ? 1f : 0f) - _glow) * toward;
        _stretch += ((_pose == WalkerPose.Cast ? CastStretch : 0f) - _stretch) * toward;
        _lying += ((_pose == WalkerPose.Downed ? 1f : 0f) - _lying) * (1f - MathF.Exp(-FallRate * seconds));
    }

    /// <summary>An imported picture's lean for a pose, in radians toward its facing.</summary>
    private static float LeanOf(WalkerPose pose) => pose switch
    {
        WalkerPose.WindUp => WindUpLean,
        WalkerPose.Strike => StrikeLean,
        WalkerPose.Cast => CastLean,
        WalkerPose.Hurt => HurtLean,
        _ => 0f,
    };

    private static float SmoothStep(float u)
    {
        u = MathHelper.Clamp(u, 0f, 1f);
        return u * u * (3f - 2f * u);
    }
}
