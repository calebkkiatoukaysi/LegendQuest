using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;

namespace LegendQuest.Screens;

/// <summary>
/// The fight loop: steps the engine in fixed 20 ms ticks, plays events on the frame they happen, and
/// moves every sprite to where the engine has them, walking and turning as they go.
/// </summary>
/// <remarks>
/// <para>
/// The room keeps running during a fight (Story/11-combat.md §2): the camera follows you, you move
/// with keys or mouse, torches flicker and toasts come and go. Only exits, doors, triggers and scenes
/// wait until it's over. The engine owns positions. The screen keeps its own "shown" clock and steps
/// the engine until it's one tick ahead, so sprites are interpolated between the last two ticks and
/// events play when the shown clock reaches their tick. Damage is stamped with the tick of the clip's
/// impact, so the number, flash and sparks show on the frame the weapon lands. The shown clock runs at
/// FightClock against real time, so a fight plays out a bit slower than the engine's numbers. In the
/// proof run it advances exactly one 1/60 s frame at that speed per drawn frame (lockstep), so captured
/// frames are evenly spaced.
/// </para>
/// <para>
/// Each sprite plays its own clips (ExploreScreen.CombatCues), so any number can swing at once. Hit-stop
/// freezes a sprite's clip for a few frames while the engine continues; after that the clip plays a bit
/// faster until it catches up, so the next combo hit still lands on time. Blocking tips, lessons, the
/// pause menu and the end panel all pause the fight.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>
    /// Fight seconds per real second. Under 1 so fights read calmer: swings, cooldowns, hit-stop,
    /// numbers and the end hold all take a quarter longer. Skill data and balance don't change, since
    /// the engine and the simulator count fight time.
    /// </summary>
    private const float FightClock = 0.8f;

    /// <summary>Delay after a win or loss before the end panel shows, so the last hit and victory poses are seen. In fight time, so 2 s at the fight clock.</summary>
    private const float EndHoldSeconds = 1.6f;

    /// <summary>How long the end panel waits before closing itself in the proof run, in fight time. Only kicks in if the run hasn't closed it after its screenshot (ExploreScreen.ProofFights), so they never race.</summary>
    private const float AutoContinueSeconds = 30f;

    /// <summary>1/60 s: the proof run's lockstep frame.</summary>
    private const float ProofFrameSeconds = 1f / 60f;

    /// <summary>How far a clip can lag the engine before it's sped up (in seconds), how much faster per second behind, and the max speed.</summary>
    private const float ClipSlack = 0.02f;
    private const float CatchUpRate = 6f;
    private const float FastestCatchUp = 2.5f;

    /// <summary>Movement per tick that counts as walking, in world pixels.</summary>
    private const float WalkingStep = 0.05f;

    /// <summary>Standing fighters closer than this across and along the floor (world pixels) are drawn eased apart (Spread), by up to SpreadMost each, at SpreadRate per second.</summary>
    private const float SpreadWidth = 20f, SpreadDepth = 12f, SpreadMost = 9f, SpreadRate = 4f;

    /// <summary>Horizontal draw offset per fighter, so crowds don't pile up.</summary>
    private readonly Dictionary<string, float> _spread = new();

    /// <summary>Engine events not shown yet, in order.</summary>
    private readonly Queue<BattleEvent> _waiting = new();

    /// <summary>Each fighter's position one tick before the engine's last, for interpolating.</summary>
    private readonly Dictionary<string, System.Numerics.Vector2> _before = new();

    /// <summary>Actions the cues scheduled for a shown fight time: a swing's whoosh just before the hit, a marker resolving, a death fade.</summary>
    private readonly List<(float AtMs, Action Do)> _timed = new();

    /// <summary>The clip each fighter's move started on, and when, to keep it in sync with the engine.</summary>
    private readonly Dictionary<string, (Clip Clip, int StartMs)> _moves = new();

    /// <summary>Sprites sliding between two points: out of the fight's way, or back.</summary>
    private readonly Dictionary<WalkerSprite, (Vector2 From, Vector2 To, float Clock, float Seconds)> _glides = new();

    /// <summary>Sprites fading in or out: target opacity and change per second.</summary>
    private readonly Dictionary<WalkerSprite, (float To, float Rate)> _fades = new();

    /// <summary>Barks over heads mid-fight: speaker, text, time shown and duration.</summary>
    private readonly List<(WalkerSprite Walker, string Text, float Clock, float Length)> _barks = new();

    /// <summary>Shown fight time in ms. The engine is always one tick ahead.</summary>
    private float _shownMs;

    /// <summary>Time since the fight ended, for when the panel shows.</summary>
    private float _endClock;

    /// <summary>Whether the proof run has the party AI driving the leader, and fight seconds per real second (FightClock unless the proof run speeds it up).</summary>
    private bool _proofAutoplay;
    private float _combatSpeed = FightClock;

    /// <summary>The proof run's frame count, set once per drawn frame (LegendQuestGame.Proof), and the last one the fight advanced for.</summary>
    internal static int ProofFrame { get; set; }
    private int _proofFrameSeen = -1;

    /// <summary>How long the end panel has been up during the proof run.</summary>
    private float _autoContinue;

    /// <summary>Starts the clock for a new fight.</summary>
    private void BeginLoop()
    {
        _waiting.Clear();
        _before.Clear();
        _timed.Clear();
        _moves.Clear();
        _cueMarks.Clear();
        _spread.Clear();
        _shownMs = 0f;
        _endClock = 0f;
        _autoContinue = 0f;
        _proofFrameSeen = ProofFrame;
        _held = Vector2.Zero;
        foreach (Fighter fighter in _battle.Fighters) _before[fighter.Id] = fighter.Position;
    }

    /// <summary>Clears the loop's state once the fight is packed away.</summary>
    private void EndLoop()
    {
        _waiting.Clear();
        _before.Clear();
        _timed.Clear();
        _moves.Clear();
        _cueMarks.Clear();
        _proofAutoplay = false;
        _combatSpeed = FightClock;
    }

    /// <summary>Slides a sprite to a point, walking.</summary>
    /// <param name="walker">The sprite.</param>
    /// <param name="to">Target, in world pixels.</param>
    /// <param name="seconds">Duration.</param>
    private void Glide(WalkerSprite walker, Vector2 to, float seconds)
    {
        _glides[walker] = (walker.Position, to, 0f, MathF.Max(seconds, float.Epsilon));
        walker.IsWalking = true;
        walker.Face(to);
    }

    /// <summary>Fades a sprite in or out.</summary>
    /// <param name="walker">The sprite.</param>
    /// <param name="opacity">Target opacity, 0 to 1.</param>
    /// <param name="seconds">Duration of a full fade.</param>
    private void FadeTo(WalkerSprite walker, float opacity, float seconds) => _fades[walker] = (opacity, 1f / MathF.Max(seconds, float.Epsilon));

    /// <summary>This frame's fight time: real frame time at fight speed, or in the proof run 1/60 s per frame drawn since the last update (0 if none was drawn).</summary>
    private float FightSeconds(GameTime gameTime)
    {
        if (ProofSeed is null) return (float)gameTime.ElapsedGameTime.TotalSeconds * _combatSpeed;
        if (ProofFrame == _proofFrameSeen) return 0f;
        int frames = Math.Clamp(ProofFrame - _proofFrameSeen, 0, 4);
        _proofFrameSeen = ProofFrame;
        return frames * ProofFrameSeconds * _combatSpeed;
    }

    /// <summary>Updates the fight if there is one: the engine, its events, sprites, particles, screen parts and camera.</summary>
    /// <remarks>Replaces the room's update during a fight, so nobody wanders, no trigger fires and no scene plays. Torches, toasts and ambient life still run.</remarks>
    /// <param name="gameTime">Frame time.</param>
    /// <returns>True if a fight is on, so the room's update should stop here.</returns>
    private bool UpdateCombat(GameTime gameTime)
    {
        if (!InCombat) return false;

        float seconds = FightSeconds(gameTime);
        var time = new GameTime(gameTime.TotalGameTime, TimeSpan.FromSeconds(seconds));
        bool held = _tutorials.Current is { Blocking: true } || LessonHolds || _result.Showing;

        ApplyFightSettings();
        if (!held) StepFight(seconds);
        Spread(seconds);
        PlaceFighters();

        foreach (WalkerSprite walker in _walkers) walker.Update(seconds);
        foreach (Npc npc in _npcs) npc.Walker.Update(seconds);
        foreach (WalkerSprite walker in _spawned) walker.Update(seconds);
        foreach (TorchSprite torch in _torches) torch.Update(gameTime);
        UpdateMotion(seconds);

        _toast.Update(gameTime);
        _effects.Update(seconds);
        _popups.Holding = _banner.Left > 0f;
        _popups.Update(seconds);
        _banner.Update(time);
        _log.Update(time);
        _sigil.Update(time);
        // The end panel is a popup, so it eases in on real time like the menus, not the fight clock.
        _result.Update(gameTime);
        _hudView = BuildHudView();
        ChimeReady(_hudView);
        _hud.Update(time, _hudView);
        _camera.Follow(Leader.Position, gameTime);

        if (_result.Showing)
        {
            _autoContinue += seconds;
            if (_proofAutoplay && _result.Ready && _autoContinue >= AutoContinueSeconds) DismissResult();
            return true;
        }
        if (held) return true;

        if ((_battle.Outcome != FightOutcome.Ongoing || _handedWin) && _waiting.Count == 0 && !_fightEnded)
        {
            _endClock += seconds;
            if (_endClock >= EndHoldSeconds) EndOfFight();
        }
        GuideFight();
        return true;
    }

    /// <summary>Advances the shown clock, steps the engine until it's a tick ahead, and plays everything up to the shown time.</summary>
    /// <param name="seconds">Frame length at fight speed.</param>
    private void StepFight(float seconds)
    {
        _shownMs += seconds * 1000f;
        while (_battle.Outcome == FightOutcome.Ongoing && !_handedWin && _battle.NowMs <= _shownMs)
        {
            foreach (Fighter fighter in _battle.Fighters) _before[fighter.Id] = fighter.Position;
            foreach (BattleEvent happened in _battle.Step()) _waiting.Enqueue(happened);
        }
        if (_battle.Outcome != FightOutcome.Ongoing)
            foreach (BattleEvent happened in _battle.Step()) _waiting.Enqueue(happened);

        while (_waiting.Count > 0 && (_waiting.Peek().AtMs <= _shownMs || _battle.Outcome != FightOutcome.Ongoing && _waiting.Peek().AtMs <= _battle.NowMs))
            Cue(_waiting.Dequeue());

        for (int i = 0; i < _timed.Count; i++)
        {
            if (_timed[i].AtMs > _shownMs) continue;
            Action due = _timed[i].Do;
            _timed.RemoveAt(i--);
            due();
        }
    }

    /// <summary>Runs an action when the shown fight clock reaches a time (right away if it already has).</summary>
    /// <param name="atMs">Fight time in ms.</param>
    /// <param name="what">The action.</param>
    private void AtShown(float atMs, Action what)
    {
        if (atMs <= _shownMs) what();
        else _timed.Add((atMs, what));
    }

    /// <summary>How far the shown clock is between the engine's last two ticks, 0 to 1.</summary>
    private float Between => _battle.Outcome != FightOutcome.Ongoing ? 1f : MathHelper.Clamp((_shownMs - (_battle.NowMs - Battle.TickMs)) / Battle.TickMs, 0f, 1f);

    /// <summary>
    /// Moves every fighter's sprite to its interpolated engine position, facing the engine's direction and
    /// walking while moving. Keeps each move in sync with the engine once hit-stop releases it.
    /// </summary>
    /// <remarks>
    /// Fighters crowding one foe can be a few pixels apart in the engine, which looks like one pile.
    /// Those nearly on the same spot are drawn spread apart a few pixels (Spread); only the drawing moves.
    /// </remarks>
    private void PlaceFighters()
    {
        float between = Between;
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (!fighter.Present || !_fighters.TryGetValue(fighter.Id, out WalkerSprite walker) || _glides.ContainsKey(walker)) continue;

            System.Numerics.Vector2 now = fighter.Position;
            System.Numerics.Vector2 was = _before.TryGetValue(fighter.Id, out System.Numerics.Vector2 before) ? before : now;
            walker.Position = ToScreen(System.Numerics.Vector2.Lerp(was, now, between)) + new Vector2(_spread.GetValueOrDefault(fighter.Id), 0f);
            bool standing = !fighter.IsDown && !fighter.IsDead;
            walker.IsWalking = standing && System.Numerics.Vector2.Distance(was, now) > WalkingStep;
            if (standing) walker.Facing = fighter.Facing < 0 ? Direction.Left : Direction.Right;
            walker.WeaponKind = WeaponKinds.Clip(fighter.Form?.Weapon ?? fighter.WeaponKind);
            KeepInStep(fighter.Id, walker);
        }
    }

    /// <summary>
    /// Eases each standing fighter's draw offset toward one that clears anyone nearly on their spot: half
    /// the overlap each way, the earlier one to the left if on the exact same spot, at most SpreadMost.
    /// </summary>
    /// <param name="seconds">Frame length at fight speed.</param>
    private void Spread(float seconds)
    {
        IReadOnlyList<Fighter> all = _battle.Fighters;
        var want = new Dictionary<string, float>();
        for (int i = 0; i < all.Count; i++)
        {
            Fighter a = all[i];
            if (!a.Present || !a.IsStanding) continue;
            for (int j = i + 1; j < all.Count; j++)
            {
                Fighter b = all[j];
                if (!b.Present || !b.IsStanding) continue;
                float across = b.Position.X - a.Position.X, down = b.Position.Y - a.Position.Y;
                if (MathF.Abs(down) >= SpreadDepth || MathF.Abs(across) >= SpreadWidth) continue;
                float push = (SpreadWidth - MathF.Abs(across)) / 2f * (across >= 0f ? 1f : -1f);
                want[a.Id] = want.GetValueOrDefault(a.Id) - push;
                want[b.Id] = want.GetValueOrDefault(b.Id) + push;
            }
        }

        float ease = 1f - MathF.Exp(-SpreadRate * seconds);
        foreach (Fighter fighter in all)
        {
            float to = Math.Clamp(want.GetValueOrDefault(fighter.Id), -SpreadMost, SpreadMost);
            float now = _spread.GetValueOrDefault(fighter.Id);
            _spread[fighter.Id] = now + (to - now) * ease;
        }
    }

    /// <summary>Plays a sprite's move a bit faster while it lags behind the engine, once nothing is freezing it.</summary>
    private void KeepInStep(string id, WalkerSprite walker)
    {
        if (!_moves.TryGetValue(id, out (Clip Clip, int StartMs) move) || walker.Move != move.Clip)
        {
            if (walker.Move is not null && walker.MoveSpeed != 1f) walker.MoveSpeed = 1f;
            return;
        }
        if (walker.Frozen) return;

        float behind = (_shownMs - move.StartMs) / 1000f - walker.MoveTime;
        walker.MoveSpeed = behind > ClipSlack ? MathF.Min(FastestCatchUp, 1f + behind * CatchUpRate) : 1f;
    }

    /// <summary>Updates slides, fades and bark timers.</summary>
    /// <param name="seconds">Frame length at fight speed.</param>
    private void UpdateMotion(float seconds)
    {
        foreach (WalkerSprite walker in new List<WalkerSprite>(_glides.Keys))
        {
            (Vector2 from, Vector2 to, float clock, float length) = _glides[walker];
            clock = MathF.Min(length, clock + seconds);
            walker.Position = Vector2.Lerp(from, to, clock / length);
            if (clock < length)
            {
                _glides[walker] = (from, to, clock, length);
                continue;
            }
            _glides.Remove(walker);
            walker.IsWalking = false;
            if (_restFacing.Remove(walker, out Direction facing)) walker.Facing = facing;
        }

        foreach (WalkerSprite walker in new List<WalkerSprite>(_fades.Keys))
        {
            (float to, float rate) = _fades[walker];
            float step = rate * seconds;
            walker.Opacity = walker.Opacity < to ? MathF.Min(to, walker.Opacity + step) : MathF.Max(to, walker.Opacity - step);
            if (walker.Opacity == to) _fades.Remove(walker);
        }

        for (int i = _barks.Count - 1; i >= 0; i--)
        {
            (WalkerSprite walker, string text, float clock, float length) = _barks[i];
            clock += seconds;
            if (clock >= length) _barks.RemoveAt(i);
            else _barks[i] = (walker, text, clock, length);
        }
    }
}
