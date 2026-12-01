using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components.Realtime;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;

namespace LegendQuest.Screens;

/// <summary>
/// Combat mouse and keyboard input (Story/11-combat.md §2.3, §7.1): targeting, moving, the hotbar,
/// the Soul-Link, the log and pausing.
/// </summary>
/// <remarks>
/// <para>
/// Every action is a BattleCommand for the leader, so the engine owns position and state. Clicking a
/// foe targets it, turns on auto attack and walks you into range. Clicking an ally targets them for
/// heals and buffs. Clicking the floor walks there; WASD and the arrows walk while held. Keys 1-6 or
/// clicking a slot use the hotbar: 1 toggles auto attack, 2-5 use skills on your target (out of range
/// walks you in first), 6 drinks the best healing potion. 7 or the sigil is the Soul-Link Strike. Tab
/// cycles foes nearest first, T assists, Escape clears the target or opens the pause menu, L shows the
/// log (scroll with the wheel), and Alt shows everyone's numbers.
/// </para>
/// <para>
/// The HUD is checked first (slots, sigil, party rows, auras), then the log, then fighters in the room
/// (the front one if they overlap), then the floor. The HUD draws cards for slots and auras; the screen
/// draws the fighter card. While the proof run's AI is playing, hovering works but clicks do nothing.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>How long the "can't do that" line stays up.</summary>
    private const float RefusalSeconds = 1.8f;

    /// <summary>How far ahead keyboard movement aims each frame, in world pixels. Enough to keep moving until the next frame.</summary>
    private const float KeyStep = 14f;

    /// <summary>Hotbar keys 1 to 7.</summary>
    private static readonly Keys[] BarKeys = { Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7 };

    private readonly InputAction _toggleLog = new(Array.Empty<Buttons>(), new[] { Keys.L }, true);
    private readonly InputAction _nextFoe = new(new[] { Buttons.RightShoulder }, new[] { Keys.Tab }, true);
    private readonly InputAction _assist = new(Array.Empty<Buttons>(), new[] { Keys.T }, true);
    private readonly InputAction _dismiss = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space }, true);

    /// <summary>What the mouse is over: a HUD part, a fighter, the floor (a point), or nothing.</summary>
    private CombatHud.Spot _hoverHud = CombatHud.Spot.Nothing;
    private Fighter _hoverFighter;
    private Vector2? _hoverFloor;

    /// <summary>Last frame's keyboard movement direction, to stop you when the keys are released.</summary>
    private Vector2 _held;

    /// <summary>Why the last action failed, and how long the message stays up.</summary>
    private string _refusal;
    private float _refusalClock;

    /// <summary>The leader when you're controlling them; null while the proof run's AI is playing.</summary>
    private Fighter Driven => _proofAutoplay || _battle.LeaderAutoplay ? null : _battle.Leader;

    /// <summary>Works out what the mouse is over and handles keys and clicks. Returns true if a fight is on, so nothing else should handle the input.</summary>
    private bool HandleCombatInput(GameTime gameTime, InputState input)
    {
        if (!InCombat) return false;

        _mouse = input.MousePosition;
        bool click = input.IsNewLeftClick;
        _refusalClock = MathF.Max(0f, _refusalClock - (float)gameTime.ElapsedGameTime.TotalSeconds);

        if (HandleTutorialInput(input)) return true;

        if (_result.Showing)
        {
            if (_result.Ready && (click || _dismiss.Occurred(input))) DismissResult();
            return true;
        }

        if (_toggleLog.Occurred(input)) _log.Shown = !_log.Shown;
        if (click && !_log.Shown && _log.Bounds.Contains(_mouse))
        {
            // Clicking the closed log's tab opens it instead of walking to the floor behind it.
            _log.Shown = true;
            click = false;
        }
        if (input.WheelTurn != 0 && _log.Shown && _log.Bounds.Contains(_mouse)) _log.Scroll(input.WheelTurn);

        Fighter leader = Driven;
        if (_pause.Occurred(input))
        {
            if (leader?.Target is not null)
            {
                _battle.Command(BattleCommand.Target(leader.Id, null));
                _battle.Command(BattleCommand.Stop(leader.Id));
            }
            else OpenCombatPause();
            return true;
        }

        FindHover();
        _cursor.Shape = CursorFor(leader);
        if (leader is null || _fightEnded || _battle.Outcome != FightOutcome.Ongoing) return true;

        for (int i = 0; i < BarKeys.Length; i++)
            if (input.IsNewKeyPress(BarKeys[i])) UseSlot(leader, i);

        if (_nextFoe.Occurred(input)) NextFoe(leader);
        if (_assist.Occurred(input)) Assist(leader);

        Vector2 push = ReadMovement(input);
        if (push.LengthSquared() >= MinimumPush)
        {
            push.Normalize();
            _battle.Command(BattleCommand.MoveTo(leader.Id, ToEngine(ToScreen(leader.Position) + push * KeyStep)));
            _held = push;
            Learn(TutorialCatalog.CombatMove);
        }
        else if (_held != Vector2.Zero)
        {
            _held = Vector2.Zero;
            _battle.Command(BattleCommand.MoveTo(leader.Id, leader.Position));
        }

        if (click) Click(leader);
        return true;
    }

    /// <summary>Works out what the mouse is over: the HUD first, then the log, then fighters, then the floor.</summary>
    private void FindHover()
    {
        _hoverHud = CombatHud.Spot.Nothing;
        _hoverFighter = null;
        _hoverFloor = null;
        if (!new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight).Contains(_mouse) || PointingAtTutorial() || _hudView is null) return;

        _hoverHud = _hud.At(_mouse, _hudView);
        if (_hoverHud.On != CombatHud.Part.None) return;
        if (_log.Bounds.Contains(_mouse)) return;
        foreach (Rectangle covered in _hud.Covered(_hudView))
            if (covered.Contains(_mouse)) return;

        Vector2 world = _camera.ToWorld(_mouse.ToVector2());
        _hoverFighter = FighterAt(world);
        if (_hoverFighter is null && _room.OnFloor(world)) _hoverFloor = world;
    }

    /// <summary>The fighter under the mouse (the front one if they overlap), or null. Dead, gone or hidden fighters can't be pointed at.</summary>
    private Fighter FighterAt(Vector2 world)
    {
        Fighter found = null;
        WalkerSprite front = null;
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (!fighter.Present || fighter.IsDead || fighter.HasLeft || fighter.Vanished || !_fighters.TryGetValue(fighter.Id, out WalkerSprite walker) || walker.Opacity <= 0f) continue;
            if (!Contains(walker.Figure, world) || front is not null && walker.Position.Y <= front.Position.Y) continue;
            found = fighter;
            front = walker;
        }
        return found;
    }

    /// <summary>Cursor for what a click would do: the hand on a fighter, the boot on the floor.</summary>
    private CursorShape CursorFor(Fighter leader)
    {
        if (leader is null || _hoverHud.On != CombatHud.Part.None) return CursorShape.Default;
        if (_hoverFighter is not null) return _hoverFighter == leader ? CursorShape.Default : CursorShape.Use;
        return _hoverFloor is not null ? CursorShape.Move : CursorShape.Default;
    }

    /// <summary>Handles a click: a slot, the sigil, a party row (target), a fighter (target, and walk into range of a foe), or the floor (walk).</summary>
    private void Click(Fighter leader)
    {
        switch (_hoverHud.On)
        {
            case CombatHud.Part.Slot:
                UseSlot(leader, _hoverHud.Index);
                return;
            case CombatHud.Part.Sigil:
                UseSlot(leader, Battle.SoulLinkKey - 1);
                return;
            case CombatHud.Part.PartyRow:
                if (_hoverHud.Index < _hudView.Party.Count) TargetOf(leader, FighterOf(_hudView.Party[_hoverHud.Index].Id));
                return;
            case CombatHud.Part.Aura:
                return;
        }

        if (_hoverFighter is Fighter fighter)
        {
            if (fighter != leader) TargetOf(leader, fighter);
            return;
        }
        if (_hoverFloor is Vector2 floor) _battle.Command(BattleCommand.MoveTo(leader.Id, ToEngine(floor)));
    }

    /// <summary>Targets a fighter. A foe turns on auto attack and walks you into range; an ally is targeted for heals and buffs.</summary>
    private void TargetOf(Fighter leader, Fighter fighter)
    {
        if (fighter is null || fighter.IsDead || fighter.HasLeft) return;
        _battle.Command(BattleCommand.Target(leader.Id, fighter.Id));
        if (fighter.Side == Side.Foes)
        {
            _battle.Command(BattleCommand.AutoAttack(leader.Id, true));
            Learn(TutorialCatalog.CombatTarget);
        }
        else if (fighter.IsDown)
        {
            _battle.Command(BattleCommand.Help(leader.Id, fighter.Id));
            Learn(TutorialCatalog.CombatDowned);
        }
    }

    /// <summary>Uses a hotbar slot (0 for key 1): toggle auto attack, a skill on your target, the potion, or the Soul-Link. Shows why if it can't be used.</summary>
    /// <param name="leader">You.</param>
    /// <param name="index">The slot, 0 to 6.</param>
    private void UseSlot(Fighter leader, int index)
    {
        int key = index + 1;
        Combat.Realtime.BarSlot slot = _battle.Bar(leader).FirstOrDefault(each => each.Key == key);
        if (index < Hotbar.SlotCount) _hud.Hotbar.Press(index);
        if (slot is null)
        {
            Refuse("Nothing there.");
            return;
        }

        if (key == 1)
        {
            bool on = !leader.AutoAttackOn;
            if (on && (leader.Target is null || leader.Target.Side != Side.Foes) && NearestFoe(leader) is Fighter nearest)
                _battle.Command(BattleCommand.Target(leader.Id, nearest.Id));
            _battle.Command(BattleCommand.AutoAttack(leader.Id, on));
            Play(SoundKeys.Press, null);
            if (on) Learn(TutorialCatalog.CombatAttack);
            return;
        }

        if (!slot.Unlocked || !slot.Usable)
        {
            Refuse(slot.WhyNot ?? "Not now.");
            return;
        }

        Play(SoundKeys.Press, null);
        if (key == Battle.PotionKey)
        {
            _battle.Command(BattleCommand.Potion(leader.Id));
            Learn(TutorialCatalog.CombatPotion);
            return;
        }
        if (key == Battle.SoulLinkKey)
        {
            _battle.Command(BattleCommand.SoulLink(leader.Id, leader.Target?.Side == Side.Foes ? leader.Target.Id : null));
            Learn(TutorialCatalog.CombatSoulLink);
            return;
        }

        SkillDefinition skill = slot.Skill;
        Fighter aimed = leader.Target;
        bool fits = aimed is not null && (skill.Target == SkillTarget.Foe ? aimed.Side == Side.Foes : skill.Target == SkillTarget.Ally && aimed.Side == Side.Party);
        _battle.Command(BattleCommand.Use(leader.Id, skill.Id, fits ? aimed.Id : null));
        Learn(TutorialCatalog.CombatAbility);
    }

    /// <summary>How long after a Tab the next one keeps the same order instead of re-sorting by distance, in fight ms.</summary>
    private const float TabCycleMs = 3000f;

    /// <summary>The current Tab order of foe ids, and when Tab was last pressed.</summary>
    private readonly List<string> _tabCycle = new();
    private float _tabAtMs = float.MinValue;

    /// <summary>
    /// Tab: next foe, nearest first, wrapping back to the nearest after the furthest. The order is fixed
    /// at the first press and kept while presses come within TabCycleMs, so walking toward your pick
    /// doesn't make the next press go back. New foes go on the end.
    /// </summary>
    private void NextFoe(Fighter leader)
    {
        List<Fighter> standing = _battle.Fighters
            .Where(each => each.Side == Side.Foes && each.IsStanding && !each.Vanished)
            .OrderBy(each => System.Numerics.Vector2.Distance(each.Position, leader.Position))
            .ToList();
        if (standing.Count == 0) return;
        if (_shownMs - _tabAtMs > TabCycleMs) _tabCycle.Clear();
        _tabAtMs = _shownMs;
        _tabCycle.RemoveAll(id => standing.All(each => each.Id != id));
        foreach (Fighter foe in standing)
            if (!_tabCycle.Contains(foe.Id)) _tabCycle.Add(foe.Id);
        int at = leader.Target is null ? -1 : _tabCycle.IndexOf(leader.Target.Id);
        string next = _tabCycle[(at + 1) % _tabCycle.Count];
        TargetOf(leader, standing.First(each => each.Id == next));
    }

    /// <summary>T: target your target's target (an ally's foe or a foe's victim). Does nothing for a foe that's targeting you.</summary>
    private void Assist(Fighter leader)
    {
        if (leader.Target?.Target is Fighter theirs && theirs != leader) TargetOf(leader, theirs);
        else Refuse(leader.Target?.Target == leader ? "It's after you." : "Your target isn't aiming at anyone.");
    }

    /// <summary>The nearest living foe, or null.</summary>
    private Fighter NearestFoe(Fighter leader) => _battle.Fighters
        .Where(each => each.Side == Side.Foes && each.IsStanding && !each.Vanished)
        .OrderBy(each => System.Numerics.Vector2.Distance(each.Position, leader.Position))
        .FirstOrDefault();

    /// <summary>Shows why an action failed, over the hotbar, with the error sound.</summary>
    /// <param name="reason">A short reason.</param>
    private void Refuse(string reason)
    {
        _refusal = reason;
        _refusalClock = RefusalSeconds;
        Play(SoundKeys.Denied, null);
    }
}
