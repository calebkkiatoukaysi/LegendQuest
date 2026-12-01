using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Characters.Motion;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Dialogue;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Tutorial;

namespace LegendQuest.Screens;

/// <summary>
/// The visuals and sounds for each fight event, played on whoever it happens to when it happens:
/// clips, floor markers, projectiles, impacts, numbers, screen shake, sounds and the log line.
/// </summary>
/// <remarks>
/// <para>
/// There's no queue of animations: each fighter's sprite plays its own clips (Story/11-combat.md §8),
/// so four people can be mid-swing at once. A move's clip starts when the engine starts it
/// (ActionStarted), and the engine times the hit to the clip's impact frame, so the hit plays on that
/// frame: hit-stop on both, white flash, squash and knockback (WalkerSprite.TakeHit), sparks at the
/// contact point, the weapon or school sound with the crit sound on top, the number, and screen shake
/// only for heavy skills, crits, kills, big hits on you, or boss slams (never auto attacks). A swing's
/// whoosh starts just before the hit, by its family's lead time (CombatSounds.SwingLeadMs). A foe's
/// telegraph holds its wind-up with a glint and a floor marker that fills until the hit.
/// </para>
/// <para>
/// Reaction clips (flinch, block, knockdown, death) have their own "hit" event, but only an action's
/// "hit" is an attack (Clip.IsAction). Hits come from engine events, not clips, so the only clip events
/// used here are landings (dust) and named effects (fx). Flinches aren't played on someone mid-move, so
/// a hit taken while swinging doesn't cut the swing short; the flash, squash and knockback still show.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Dodge sidestep distance in world pixels, and its duration there and back.</summary>
    private const float DodgeDistance = 4f;
    private const float DodgeSeconds = 0.3f;

    /// <summary>Hit-stop length for a block, on both fighters, in frames.</summary>
    private const int BlockFrames = 3;

    /// <summary>A hit on you bigger than this fraction of max HP shakes the screen.</summary>
    private const float BigHitShare = 0.2f;

    /// <summary>How long a dead foe lies there before fading out in motes, and how long the fade takes.</summary>
    private const float LieSeconds = 0.5f;
    private const float FadeOutSeconds = 0.6f;

    /// <summary>Opacity of a party member who's out for the rest of the fight, lying on the floor.</summary>
    private const float FallenOpacity = 0.6f;

    /// <summary>How long a mid-fight bark stays up, plus extra per letter.</summary>
    private const float BarkSeconds = 2.4f;
    private const float BarkSecondsPerLetter = 0.05f;

    /// <summary>Flight time of a support's arrow or stone, and chest height as a fraction of the sprite.</summary>
    private const float SupportFlightSeconds = 0.18f;
    private const float ChestShare = 0.55f;

    /// <summary>How far above the head the numbers start, in world pixels.</summary>
    private const float NumbersRise = 4f;

    /// <summary>Volume of support shots and foe buffs relative to everything else.</summary>
    private const float QuietVolume = 0.6f;

    /// <summary>The color a foe fades out in, and the smoke a vanishing fighter leaves.</summary>
    private static readonly Color Fading = new(190, 170, 220);
    private static readonly Color Smoke = new(150, 150, 160);

    /// <summary>Floor markers still filling, by the fighter whose telegraph or cast they belong to, so they can resolve or cancel.</summary>
    private readonly Dictionary<string, int> _cueMarks = new();

    /// <summary>Whether the win has been shown. Swings or arrows timed after it (hits that will never land) stay silent.</summary>
    private bool _wonCued;

    /// <summary>Hotbar slot keys on a cooldown long enough to chime when it ends, as of last frame.</summary>
    private readonly HashSet<string> _cooling = new(StringComparer.Ordinal);

    /// <summary>Shortest cooldown that chimes when it ends, in seconds. A 3 s filler would chime all fight.</summary>
    private const float ChimeLeastSeconds = 5f;

    /// <summary>Plays a soft chime when one of your longer cooldowns ends, so you know it's ready without looking.</summary>
    /// <param name="view">The HUD about to be drawn.</param>
    private void ChimeReady(HudView view)
    {
        if (view?.Slots is null) return;
        foreach (SlotView slot in view.Slots)
        {
            if (slot.Key is null) continue;
            if (slot.Cooling)
            {
                if (slot.CooldownTotal >= ChimeLeastSeconds) _cooling.Add(slot.Key);
            }
            else if (_cooling.Remove(slot.Key) && !_wonCued) Play(SoundKeys.CooldownReady, null, QuietVolume);
        }
    }

    /// <summary>Plays one engine event on whoever it happened to, and writes its log line.</summary>
    private void Cue(BattleEvent happened)
    {
        Fighter actor = FighterOf(happened.ActorId);
        Fighter target = FighterOf(happened.TargetId);
        WalkerSprite by = FighterWalker(happened.ActorId);
        WalkerSprite on = FighterWalker(happened.TargetId);
        SkillDefinition skill = SkillOf(happened.SkillId);
        NoticeForLessons(happened);
        ArenaSaw(happened);

        switch (happened.Kind)
        {
            case BattleEventKind.ActionStarted:
                CueAction(happened, actor, by, on, skill);
                break;

            case BattleEventKind.Telegraph:
                CueTelegraph(happened, actor, by);
                break;

            case BattleEventKind.CastStarted:
                CueCast(happened, actor, by, skill);
                break;

            case BattleEventKind.CastInterrupted:
                CueInterrupted(happened, by);
                break;

            case BattleEventKind.ProjectileLaunched:
                CueProjectile(happened, actor, by, on, skill);
                break;

            case BattleEventKind.Damaged:
                CueDamage(happened, actor, target, by, on, skill);
                break;

            case BattleEventKind.Absorbed:
                if (on is not null) _popups.Avoided(happened.TargetId, NumbersAt(on), "ABSORBED");
                break;

            case BattleEventKind.Missed:
            case BattleEventKind.Dodged:
            case BattleEventKind.Blocked:
                CueAvoided(happened, by, on);
                break;

            case BattleEventKind.Healed:
                CueHealed(happened, target, on);
                break;

            case BattleEventKind.AuraApplied:
                CueAura(happened, actor, target, on);
                break;

            case BattleEventKind.KnockedDown:
                if (on is null) break;
                on.PlayMove("knockdown", hold: true);
                Play(SoundKeys.Knockdown, on);
                break;

            case BattleEventKind.GotUp:
                if (by is not null && actor is { IsDown: false, IsDead: false }) by.PlayMove("getup");
                break;

            case BattleEventKind.Downed:
                CueDowned(target, on);
                break;

            case BattleEventKind.DeathSave:
                if (on is null || happened.Amount <= 0) break;
                bool made = happened.Flags.HasFlag(HitFlags.Save);
                Callout(on, $"DEATH SAVE  {happened.Amount}", made ? Palette.Gold : Palette.Ember);
                break;

            case BattleEventKind.Revived:
                if (by is not null && by != on && by.Move is { Name: "channel" }) by.StopMove();
                CueRevived(happened, target, on);
                break;

            case BattleEventKind.Died:
                CueDied(target, on);
                break;

            case BattleEventKind.FellBack:
                CueFellBack(actor, by);
                break;

            case BattleEventKind.Joined:
                CueJoined(happened, actor);
                break;

            case BattleEventKind.Vanished:
                if (by is null) break;
                _effects.Motes(ChestOf(by), new Point(20, 26), Smoke, false);
                FadeTo(by, 0f, 0.2f);
                break;

            case BattleEventKind.SupportActed:
                CueSupport(happened);
                break;

            case BattleEventKind.PhaseChanged:
                CuePhase(happened, actor, by);
                break;

            case BattleEventKind.Bark:
                CueBark(happened, actor, by);
                break;

            case BattleEventKind.SoulLinkCharged:
                CueCharge(happened, by);
                break;

            case BattleEventKind.SoulLinkStrike:
                Play(SoundKeys.SoulLink, on);
                if (on is not null) _effects.Motes(ChestOf(on) - new Vector2(0f, 24f), new Point(14, 12), Palette.Gold, true);
                if (by is not null) _effects.Glint(HeadOf(by), Palette.Gold);
                break;

            case BattleEventKind.FightWon:
                CueVictory();
                break;

            case BattleEventKind.FightLost:
                _log.Add(happened.Text ?? "THE FIGHT IS LOST.", Palette.Ember);
                Play(SoundKeys.Defeat, null);
                break;

            case BattleEventKind.Armed:
                if (by is not null) _effects.Glint(HeadOf(by) + new Vector2(0f, 8f), Palette.Gold);
                break;

            case BattleEventKind.ReactionFired:
                if (by is not null && skill is not null) Callout(by, skill.Name.ToUpperInvariant(), Palette.Gold);
                break;

            case BattleEventKind.Taunted:
                if (on is not null) Callout(on, "TAUNTED", Palette.Ember);
                if (by is not null) _effects.Shockwave(ChestOf(by), by.Position, Palette.Ember, 0.9f);
                break;

            case BattleEventKind.Denied:
                if (actor is not null && actor == _battle.Leader && !_proofAutoplay) Refuse(happened.Text ?? "Not now.");
                break;

            case BattleEventKind.Transformed:
                if (by is null) break;
                _effects.Motes(ChestOf(by), new Point(22, 30), CombatStyle.Nature, false);
                by.WeaponKind = WeaponKinds.Clip(actor?.Form?.Weapon ?? actor?.WeaponKind ?? WeaponKind.Unarmed);
                break;

            case BattleEventKind.HelpStarted:
                if (by is null) break;
                by.PlayMove("channel");
                Callout(by, "HELPING", Palette.Gold);
                break;

            case BattleEventKind.PotionDrunk:
                if (by is null) break;
                if (by.Move is not { IsAction: true }) by.PlayMove("drink-potion");
                Play(SoundKeys.Potion, by);
                break;

            case BattleEventKind.Stole:
                if (by is not null) _effects.Glint(ChestOf(by), Palette.Gold);
                break;
        }

        if (happened.Text is not null && Logged(happened.Kind)) Say(happened.Text, actor);
    }

    // Moves.

    /// <summary>A move starting: its clip on the mover, facing the target; the whoosh timed to peak on the hit; for spells, the school's cast sound and a hand glow until it's released.</summary>
    private void CueAction(BattleEvent happened, Fighter actor, WalkerSprite by, WalkerSprite on, SkillDefinition skill)
    {
        if (by is null || actor is null) return;
        if (_cueMarks.Remove(actor.Id, out int telegraphed)) AtShown(happened.ImpactMs, () => _effects.Resolve(telegraphed));
        if (on is not null && on != by) by.Face(on.Position);

        Clip clip = by.PlayMove(happened.Motion ?? "strike-one-hand", restart: true);
        if (clip is not null) _moves[actor.Id] = (clip, happened.AtMs);

        string school = SchoolOf(skill);
        bool potion = happened.SkillId == Battle.Potion.Id;
        bool weapon = !potion && (skill is null || skill.Weapon || skill.Id == SkillCatalog.FoeAttack || happened.Motion?.StartsWith("auto-", StringComparison.Ordinal) == true);
        NoteFx(by, actor, skill, weapon ? null : school, school is not null && !weapon);
        if (school is not null && !weapon)
        {
            Play(CombatSounds.Cast(school), by);
            float charge = MathF.Max(0.05f, (happened.ImpactMs - happened.AtMs) / 1000f);
            Element element = CombatEffects.ElementOf(school);
            WalkerSprite caster = by;
            _effects.ChargeIn(() => caster.BonePosition("hand_near"), element, charge);
            return;
        }

        // Heals, buffs and potions don't swing; their own cues have the sounds.
        if (!weapon && !Strikes(skill)) return;
        string family = FamilyOf(actor);
        if (family is "bow" or "crossbow") return;
        int lead = CombatSounds.SwingLeadMs(family);
        string swing = CombatSounds.Swing(family);
        WalkerSprite swinger = by;
        AtShown(happened.ImpactMs - lead, () => { if (!_wonCued) Play(swing, swinger); });
    }

    /// <summary>A foe winding up a big move: its held wind-up pose (named in the clip), a glint, the warning sound, and a floor marker filling until the hit if it targets an area.</summary>
    private void CueTelegraph(BattleEvent happened, Fighter actor, WalkerSprite by)
    {
        if (by is null || actor is null) return;
        if (happened.Motion is string coil) by.PlayMove(coil, restart: true, hold: true);
        _effects.Glint(HeadOf(by) + new Vector2(actor.Facing < 0 ? -6f : 6f, 6f));
        Play(SoundKeys.Telegraph, by);
        if (happened.Area is BattleArea area && MarkFor(area, happened.DurationMs / 1000f) is int mark) _cueMarks[actor.Id] = mark;
    }

    /// <summary>A cast with a cast time starting: the channel pose, the school's cast sound, the hand glow, and a marker for floor-targeted casts.</summary>
    private void CueCast(BattleEvent happened, Fighter actor, WalkerSprite by, SkillDefinition skill)
    {
        if (by is null || actor is null) return;
        by.PlayMove("channel", restart: true);
        string school = SchoolOf(skill) ?? "force";
        Play(CombatSounds.Cast(school), by);
        WalkerSprite caster = by;
        _effects.ChargeIn(() => caster.BonePosition("hand_near"), CombatEffects.ElementOf(school), happened.DurationMs / 1000f);
        if (happened.Area is BattleArea { Shape: not AreaKind.Room } area && skill?.Area is not (AreaShape.Single or null)
            && MarkFor(area, happened.DurationMs / 1000f) is int mark)
            _cueMarks[actor.Id] = mark;
    }

    /// <summary>A cast or wind-up interrupted: back to combat stance, its marker removed, and the word over them.</summary>
    private void CueInterrupted(BattleEvent happened, WalkerSprite by)
    {
        if (happened.ActorId is string id && _cueMarks.Remove(id, out int mark)) _effects.Cancel(mark);
        if (by is null) return;
        if (happened.SkillId != "help") Callout(by, "INTERRUPTED", Palette.Ember);
        by.StopMove();
    }

    /// <summary>The floor marker for an area attack, filling over the wind-up: a ring, line or cone in the warning color. Null for the whole room.</summary>
    private int? MarkFor(BattleArea area, float seconds)
    {
        Vector2 at = ToScreen(area.Center), to = ToScreen(area.To);
        return area.Shape switch
        {
            AreaKind.Ring => _effects.Mark(MarkerShape.Ring, at, at, area.Radius, seconds),
            AreaKind.Line => _effects.Mark(MarkerShape.Line, at, to, Vector2.Distance(at, to), seconds, width: MathF.Max(8f, area.Width)),
            AreaKind.Cone => _effects.Mark(MarkerShape.Cone, at, to, area.Radius, seconds, halfAngle: MathHelper.ToRadians(area.Width / 2f)),
            _ => null,
        };
    }

    /// <summary>A projectile: an arrow, bolt, school bolt or lightning beam, timed to land on the engine's tick. Bow shots play their sound on release.</summary>
    private void CueProjectile(BattleEvent happened, Fighter actor, WalkerSprite by, WalkerSprite on, SkillDefinition skill)
    {
        float seconds = MathF.Max(0.02f, (happened.ImpactMs - happened.AtMs) / 1000f);
        // From the painted hand when they're drawn from a look-built sheet, else the skeleton's hand.
        Vector2 from = by?.GripPosition ?? by?.BonePosition("hand_near") ?? ToScreen(happened.Position) - new Vector2(0f, 20f);
        // An area bolt (Fireball) flies to the center of the targeted area, not at one of the victims.
        bool area = AreaBolt(skill) && happened.Area is not null;
        Vector2 to = on is not null && !area ? ChestOf(on) : ToScreen(happened.Area?.To ?? happened.Position) - new Vector2(0f, 12f);
        DamageType type = happened.DamageType;
        LaunchFlash(from, to, type);

        if (type is DamageType.Piercing or DamageType.Slashing or DamageType.Bludgeoning)
        {
            _effects.Launch(CombatStyle.Arrow, from, to, seconds, null);
            string family = actor is null ? "bow" : FamilyOf(actor);
            Play(CombatSounds.Swing(family is "bow" or "crossbow" ? family : "bow"), by);
            return;
        }

        Element element = CombatEffects.ElementOf(type);
        if (area)
        {
            // It explodes as a whole: a burst the size of the area, plus the area's knockback.
            _effects.Projectile(element, from, to, seconds, 0f, bursts: false);
            AtShown(happened.ImpactMs, () =>
            {
                _effects.Burst(to, element, AreaBurstSize);
                _effects.Shaker.Kick(ShakeCause.AreaSpell, false, _camera.ToScreen(to));
            });
            return;
        }
        if (element == Element.Lightning) _effects.BeamFrom(element, from, to, MathF.Max(seconds, 0.12f));
        else _effects.Projectile(element, from, to, seconds, skill?.Id.Contains("blasting") == true ? 26f : 0f, bursts: true);
    }

    /// <summary>Burst size multiplier for an area bolt over a normal bolt (the Moves proof stage tests Fireball at this).</summary>
    private const float AreaBurstSize = 2.2f;

    /// <summary>Whether a skill's bolt explodes over an area (Fireball) instead of on its target.</summary>
    private static bool AreaBolt(SkillDefinition skill) =>
        skill?.Projectile is not null && skill.Area is AreaShape.AllFoes or AreaShape.Ring or AreaShape.Row or AreaShape.Line or AreaShape.Neighbours or AreaShape.Front;

    // Hits.

    /// <summary>
    /// Damage landing on the engine's tick (the clip's impact frame): hit-stop, flash, squash and knockback,
    /// sparks at the contact point (in the damage color for a foe's cold or fire touch) or the school burst,
    /// the sound with the crit sound on top, the number, a flinch (unless mid-move), and any screen shake.
    /// Only skill spells tint the target in the school color; auto attacks never do, or a foe with a cold
    /// touch would keep you pale all fight. Damage-over-time ticks only show a small tinted number.
    /// </summary>
    private void CueDamage(BattleEvent happened, Fighter actor, Fighter target, WalkerSprite by, WalkerSprite on, SkillDefinition skill)
    {
        if (on is null || target is null || happened.Amount <= 0 && !happened.Flags.HasFlag(HitFlags.Kill)) return;

        HitFlags flags = happened.Flags;
        bool taken = target.Side == Side.Party;
        Vector2 numbers = NumbersAt(on);
        Element element = CombatEffects.ElementOf(happened.DamageType);

        if (flags.HasFlag(HitFlags.Tick))
        {
            _popups.Tick(target.Id, numbers, happened.Amount, element == Element.Physical ? DamagePopups.TakenColour : CombatEffects.ColourOf(element));
            on.FlashTint(CombatEffects.ColourOf(element == Element.Physical ? Element.Blood : element), 8);
            if (target == _battle.Leader) Play(SoundKeys.AuraTick, on);
            return;
        }

        // Support hits have no clip, so they land with the arrow.
        if (actor is null && _supportShot.Remove(target.Id, out float lands) && lands > _shownMs)
        {
            AtShown(lands, () => Land(happened, null, target, null, on, skill, numbers, taken));
            return;
        }
        Land(happened, actor, target, by, on, skill, numbers, taken);
    }

    /// <summary>One hit landing: everything in CueDamage at once.</summary>
    private void Land(BattleEvent happened, Fighter actor, Fighter target, WalkerSprite by, WalkerSprite on, SkillDefinition skill, Vector2 numbers, bool taken)
    {
        HitFlags flags = happened.Flags;
        bool critical = flags.HasFlag(HitFlags.Crit), kill = flags.HasFlag(HitFlags.Kill), auto = flags.HasFlag(HitFlags.Auto);
        bool heavy = !auto && (flags.HasFlag(HitFlags.Big) || skill is not null && skill.Id != SkillCatalog.FoeAttack);
        // Classes whose magic has its own sound (SchoolOf: nature, blood) use it whatever the damage type.
        string own = SchoolOf(skill) is string mine && mine is "nature" or "blood" ? mine : null;
        string school = own ?? CombatSounds.SchoolOf(happened.DamageType);
        bool magic = school is not null && (skill is null || !skill.Weapon);
        bool spell = magic && !auto;
        Element element = own is not null ? CombatEffects.ElementOf(own) : school is not null ? CombatEffects.ElementOf(happened.DamageType) : Element.Physical;

        on.TakeHit(by, happened.Amount, Math.Max(1, target.MaxHp), critical, kill, heavy, spell ? CombatEffects.ColourOf(element) : null);

        Vector2 toward = by is null ? new Vector2(target.Facing < 0 ? 1f : -1f, 0f) : new Vector2(MathF.Sign(on.Position.X - by.Position.X), 0f);
        if (toward.X == 0f) toward = Vector2.UnitX;
        if (magic && skill?.Projectile is not null && !AreaBolt(skill))
        {
            // The bolt bursts where it lands (CueProjectile); an area bolt bursts in the middle and on each target here.
        }
        else if (spell)
        {
            _effects.Burst(ChestOf(on), element, heavy ? 1.4f : 1f, -toward);
        }
        else
        {
            Vector2 chest = on.BonePosition("torso");
            Vector2 tip = by?.WeaponTip ?? chest;
            float near = on.Position.X - toward.X * on.Size.X * 0.22f;
            var contact = new Vector2(near, MathHelper.Clamp(tip.Y, on.Position.Y - on.Size.Y * 0.85f, on.Position.Y - on.Size.Y * 0.25f));
            Vector2 swing = by?.SwingDirection ?? Vector2.Zero;
            if (swing.LengthSquared() < 1e-3f) swing = toward;
            _effects.Impact(by is null ? chest : contact, swing, element, critical, heavy, BlowOf(actor, happened.DamageType));
            if (heavy && by is not null) SkillArcOn(actor, skill, contact, swing, critical);
        }

        Play(magic ? CombatSounds.Impact(school) : CombatSounds.Hit(actor is null ? "bow" : FamilyOf(actor)), on);
        if (critical) Play(SoundKeys.Crit, on);

        _popups.Damage(target.Id, numbers, happened.Amount, critical, taken);

        if (kill) _effects.Shockwave(ChestOf(on), on.Position, Color.White, 0.7f);
        if (!kill && on.Move is not { IsAction: true } && !target.IsDown && !Prone(target))
            on.PlayMove(critical || heavy ? "hurt-big" : "hurt");

        if (Shake(happened, actor, target, auto, heavy, spell) is ShakeCause cause)
            _effects.Shaker.Kick(cause, critical, _camera.ToScreen(ChestOf(on)), heavy || critical || kill ? toward : Vector2.Zero);
    }

    /// <summary>What shakes the screen for a hit, or null. Never auto attacks; otherwise a kill, a boss heavy hit, a big hit on you, a heavy skill, an area spell, a spell, or a crit.</summary>
    private ShakeCause? Shake(BattleEvent happened, Fighter actor, Fighter target, bool auto, bool heavy, bool spell)
    {
        if (auto) return null;
        HitFlags flags = happened.Flags;
        if (flags.HasFlag(HitFlags.Kill)) return ShakeCause.Kill;
        if (actor is not null && _battle.IsBoss(actor) && flags.HasFlag(HitFlags.Big)) return ShakeCause.BossSlam;
        if (target == _battle.Leader && happened.Amount >= target.MaxHp * BigHitShare) return ShakeCause.PlayerBigHit;
        if (flags.HasFlag(HitFlags.Area) && spell) return ShakeCause.AreaSpell;
        if (heavy) return spell ? ShakeCause.Spell : ShakeCause.Heavy;
        if (flags.HasFlag(HitFlags.Crit)) return ShakeCause.Light;
        return null;
    }

    /// <summary>A missed attack: dodge or block on the target (unless mid-move), a sidestep or clash, the word, and its sound.</summary>
    private void CueAvoided(BattleEvent happened, WalkerSprite by, WalkerSprite on)
    {
        if (on is null) return;
        Vector2 numbers = NumbersAt(on);
        bool free = on.Move is not { IsAction: true };
        switch (happened.Kind)
        {
            case BattleEventKind.Dodged:
                if (free) on.PlayMove("dodge");
                Vector2 away = by is null ? Vector2.UnitX : on.Position - by.Position;
                if (away.LengthSquared() > 0f) away = Vector2.Normalize(away);
                on.Nudge(new Vector2(away.X, 0.4f) * DodgeDistance, DodgeSeconds);
                _popups.Avoided(happened.TargetId, numbers, "DODGE");
                Play(SoundKeys.Dodge, on);
                break;

            case BattleEventKind.Blocked:
                if (free) on.PlayMove("block");
                on.Freeze(BlockFrames, HitStopRole.Victim, 1f);
                by?.Freeze(BlockFrames, HitStopRole.Attacker);
                _effects.Impact(on.BonePosition("hand_far"), by is null ? Vector2.UnitX : new Vector2(MathF.Sign(on.Position.X - by.Position.X), 0f), Element.Physical, blow: "blunt");
                _popups.Avoided(happened.TargetId, numbers, "BLOCK");
                Play(SoundKeys.Block, on);
                break;

            default:
                bool saved = happened.Flags.HasFlag(HitFlags.Save);
                _popups.Avoided(happened.TargetId, numbers, saved ? "RESIST" : "MISS");
                if (!saved) Play(SoundKeys.Miss, on);
                break;
        }
    }

    /// <summary>Healing: green number (smaller for ticks), a glow, a green tint, and the sound.</summary>
    private void CueHealed(BattleEvent happened, Fighter target, WalkerSprite on)
    {
        if (on is null || target is null || happened.Amount <= 0) return;
        Vector2 numbers = NumbersAt(on);
        if (happened.Flags.HasFlag(HitFlags.Tick))
        {
            _popups.Tick(target.Id, numbers, happened.Amount, DamagePopups.HealColour, heal: true);
            return;
        }
        _popups.Heal(target.Id, numbers, happened.Amount);
        _effects.HealGlow(ChestOf(on));
        _effects.Pillar(on.Position, on.Size.Y, DamagePopups.HealColour, 0.9f);
        on.FlashTint(DamagePopups.HealColour, 10);
        Play(SoundKeys.Heal, on);
    }

    /// <summary>An aura applied. The HUD shows it; the sprite just gets a small glow (gold for buffs, school color for curses), and a sound if it's yours or on you.</summary>
    private void CueAura(BattleEvent happened, Fighter actor, Fighter target, WalkerSprite on)
    {
        if (on is null || target is null) return;
        Aura aura = null;
        foreach (Aura each in target.Auras)
            if (each.Id == happened.AuraId) aura = each;
        bool good = aura?.Beneficial ?? target.Side == actor?.Side;
        _effects.Motes(ChestOf(on), new Point(12, 18), good ? CombatStyle.Blessing : CombatStyle.Threat, false);
        if (good) BlessingOn(actor, on);
        else CurseOn(actor, SkillOf(happened.SkillId), on);
        if (actor == _battle.Leader || target == _battle.Leader) Play(good ? SoundKeys.Buff : SoundKeys.Debuff, on, QuietVolume);
    }

    // Downed, revived and dying.

    /// <summary>A party member downed: they fall and stay down rolling death saves, with the word, the sound, and a shake if it's you.</summary>
    private void CueDowned(Fighter target, WalkerSprite on)
    {
        if (on is null || target is null) return;
        Clip collapse = on.PlayMove("collapse", hold: true);
        Play(SoundKeys.Downed, on);
        FallsAt(on, collapse);
        Callout(on, _encounter.Nonlethal ? "KNOCKED OUT" : "DOWN!", Palette.Ember);
        if (target == _battle.Leader) _effects.Shaker.Kick(ShakeCause.Downed, false, _camera.ToScreen(on.Position));
        // The lesson is about reviving an ally, so it pulses on them. Not when it's you who's down.
        if (target.Side == Side.Party && target != _battle.Leader && !_encounter.Nonlethal) Lesson(TutorialCatalog.CombatDowned, target.Id);
    }

    /// <summary>The thud of a body hitting the floor, on the clip's land event if it has one.</summary>
    private void FallsAt(WalkerSprite on, Clip fall)
    {
        if (fall?.FirstEvent("land") is not float land) return;
        WalkerSprite body = on;
        AtShown(_shownMs + land * 1000f, () => Play(SoundKeys.BodyFall, body));
    }

    /// <summary>A fighter revived: the get-up clip, a glow and the word, and a note for after the fight if it's over.</summary>
    private void CueRevived(BattleEvent happened, Fighter target, WalkerSprite on)
    {
        if (on is null || target is null) return;
        on.PlayMove("revive");
        on.Opacity = 1f;
        _effects.HealGlow(ChestOf(on), 1.3f);
        Play(SoundKeys.Revive, on);
        Callout(on, "BACK UP", DamagePopups.HealColour);
    }

    /// <summary>A fighter dying: a foe plays its death clip, lies there a moment, then fades in motes. A party member out for the rest of the fight stays on the floor, faded.</summary>
    private void CueDied(Fighter target, WalkerSprite on)
    {
        if (on is null || target is null) return;
        Play(SoundKeys.Death, on);
        if (target.Side == Side.Party)
        {
            if (on.Move is null || on.Move.Name != "collapse") on.PlayMove("collapse", hold: true);
            FadeTo(on, FallenOpacity, FadeOutSeconds);
            Callout(on, "FALLEN", Palette.Ember);
            return;
        }

        Clip die = on.PlayMove("die", hold: true);
        FallsAt(on, die);
        float lies = (die?.Length ?? 0.8f) + LieSeconds;
        WalkerSprite gone = on;
        AtShown(_shownMs + lies * 1000f, () =>
        {
            _effects.DeathMotes(gone.Position - new Vector2(0f, gone.Size.Y * 0.2f), gone.Size * new Vector2(1f, 0.5f), Fading);
            _effects.Coins(gone.Position - new Vector2(0f, gone.Size.Y * 0.3f));
            FadeTo(gone, 0f, FadeOutSeconds);
        });
    }

    /// <summary>A beaten guest or a yielding foe leaving the fight: the word over them and a fade. Unhurt, for the story.</summary>
    private void CueFellBack(Fighter actor, WalkerSprite by)
    {
        if (by is null || actor is null) return;
        Callout(by, actor.Side == Side.Foes ? "YIELDS" : "FALLS BACK", Palette.Bone);
        if (by.Move is not { IsAction: true }) by.PlayMove("hurt-big");
        FadeTo(by, actor.Side == Side.Foes ? 0.85f : 0f, FadeOutSeconds);
    }

    /// <summary>A fighter joining mid-fight (a wave, summon, guest, or foe from smoke): their sprite fades in or walks in from the engine's position, with motes and the word.</summary>
    private void CueJoined(BattleEvent happened, Fighter actor)
    {
        if (actor is null) return;
        WalkerSprite walker = FigureForJoiner(actor);
        walker.Position = ToScreen(actor.Position);
        _before[actor.Id] = actor.Position;
        if (walker.Opacity < 1f) ArriveIn(walker);
        if (actor.Side == Side.Foes && !actor.Vanished) Callout(walker, "JOINS THE FIGHT", CombatStyle.FoeLine);
        else if (actor.Side == Side.Party) Callout(walker, "JOINS THE FIGHT", Palette.Gold);
    }

    /// <summary>A boss phase change: its name banner, a white flash and squash, the boss sound and a big shake.</summary>
    private void CuePhase(BattleEvent happened, Fighter actor, WalkerSprite by)
    {
        if (actor is null) return;
        string phase = happened.Text?.ToUpperInvariant() ?? $"PHASE {happened.Amount}";
        _banner.Show(actor.Name.ToUpperInvariant(), phase, Palette.Ember);
        Play(SoundKeys.BossPhase, by);
        if (by is null) return;
        by.FlashWhite(6, 10);
        by.Squash(-0.12f, 14);
        _effects.Burst(ChestOf(by), Element.Necrotic, 1.6f);
        _effects.Shaker.Kick(ShakeCause.BossSlam, false, _camera.ToScreen(ChestOf(by)));
    }

    /// <summary>
    /// A mid-fight bark: a line in the bark lane under the top frames (PlaceBarks), and the log. Lines with
    /// no speaker (a wave's) go under the banner. Lines wait while a banner is up so they don't overlap.
    /// </summary>
    private void CueBark(BattleEvent happened, Fighter actor, WalkerSprite by)
    {
        if (happened.Text is null) return;
        string line = TextTokens.Fill(happened.Text, _game);
        if (by is null || actor is null)
        {
            _banner.Show(string.Empty, line.ToUpperInvariant(), Palette.Torch);
            return;
        }
        _barks.RemoveAll(bark => bark.Walker == by);
        _barks.Add((by, line, -_banner.Left, BarkSeconds + line.Length * BarkSecondsPerLetter));
    }

    /// <summary>The Soul-Link charging: gold around you both, a soft chime, the word, and its tip the first time.</summary>
    private void CueCharge(BattleEvent happened, WalkerSprite by)
    {
        foreach (string duo in new[] { Origins.You, Origins.SoulBound })
            if (FighterWalker(duo) is WalkerSprite walker) _effects.Motes(ChestOf(walker), new Point(16, 22), Palette.Gold, false);
        bool full = happened.Amount >= Battle.SoulLinkCharges;
        Play(full ? SoundKeys.CooldownReady : SoundKeys.Buff, by, QuietVolume);
        if (by is not null) Callout(by, full ? "SOUL-LINK READY" : "SOUL-LINK", Palette.Gold);
        if (full) Lesson(TutorialCatalog.CombatSoulLink);
    }

    /// <summary>The fight is won: standing party members play their victory pose, plus the last hit's accent.</summary>
    private void CueVictory()
    {
        _wonCued = true;
        Play(SoundKeys.Victory, null);
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (fighter.Side != Side.Party || !fighter.Present || fighter.HasLeft || !_fighters.TryGetValue(fighter.Id, out WalkerSprite walker)) continue;
            if (walker.Move is { Name: "collapse" }) walker.PlayMove("revive");
            else walker.PlayMove("victory-" + WeaponKinds.Clip(fighter.Form?.Weapon ?? fighter.WeaponKind), hold: true);
            _effects.Pillar(walker.Position, walker.Size.Y, FlourishOf(fighter, null));
        }
    }

    // Helpers.

    /// <summary>Whether an event kind gets a log line. Not movement, threat or Focus, which would flood the log.</summary>
    private static bool Logged(BattleEventKind kind) => kind is not (BattleEventKind.Moved or BattleEventKind.ThreatTargetChanged or BattleEventKind.FocusChanged
        or BattleEventKind.AuraTicked or BattleEventKind.AuraRefreshed or BattleEventKind.Denied or BattleEventKind.FightLost);

    /// <summary>A skill by id, or null for none or an id not in the catalog (a help action, a support).</summary>
    private static SkillDefinition SkillOf(string id) => id is not null && SkillCatalog.Exists(id) ? SkillCatalog.Get(id) : null;

    /// <summary>The spell school a skill's cast and impact sound like (CombatSounds.Schools), or null for weapon hits, heals and buffs.</summary>
    /// <remarks>Normally the damage type decides, but some classes' magic has its own sound: Wildcaller thorns and Hivekeeper bees are nature, Hemomancer spells are blood.</remarks>
    private static string SchoolOf(SkillDefinition skill)
    {
        if (skill is null || skill.Weapon) return null;
        string found = null;
        if (skill.Projectile is DamageType flies) found = CombatSounds.SchoolOf(flies);
        foreach (Effect effect in skill.Effects)
        {
            if (found is not null) break;
            if (effect.Kind == EffectType.Damage && !effect.Weapon && effect.Type is DamageType type) found = CombatSounds.SchoolOf(type);
        }
        bool hurts = skill.Effects.Any(effect => effect.Kind == EffectType.Damage && !effect.Weapon);
        return skill.Class switch
        {
            ClassId.Druid or ClassId.Hivekeeper when hurts && found is null => "nature",
            ClassId.Hemomancer when hurts && found is null or "necrotic" => "blood",
            _ => found,
        };
    }

    /// <summary>Whether a non-weapon move hits someone (Shield Bash, a kick, a thrown item), so it swings. Heals, buffs and potions don't.</summary>
    private static bool Strikes(SkillDefinition skill) => skill is not null && skill.Effects.Any(effect => effect.Kind is EffectType.Damage or EffectType.Throw);

    /// <summary>The weapon sound family for a fighter: a beast's claws or teeth, a party member's held weapon, or their weapon kind.</summary>
    private static string FamilyOf(Fighter fighter)
    {
        if (fighter.Form is not null) return "claw";
        if (fighter.Enemy is EnemyDefinition enemy && enemy.Beast)
            return enemy.Attacks.Count > 0 && enemy.Attacks[0].DamageType == DamageType.Piercing ? "bite" : "claw";
        if (fighter.Member?.WornIn(EquipmentSlot.MainHand) is ItemDefinition weapon) return CombatSounds.FamilyOfWeapon(weapon.Base ?? weapon.Id);
        return CombatSounds.FamilyOfKind(WeaponKinds.Clip(fighter.WeaponKind));
    }

    /// <summary>How a weapon hit lands, for its sparks: slash, thrust or blunt.</summary>
    private static string BlowOf(Fighter actor, DamageType type) => type switch
    {
        DamageType.Piercing => "thrust",
        DamageType.Bludgeoning => "blunt",
        _ => actor?.WeaponKind is WeaponKind.Polearm or WeaponKind.Dagger ? "thrust" : "slash",
    };

    /// <summary>Whether a fighter is knocked down, so a flinch would stand them up.</summary>
    private bool Prone(Fighter fighter) => _battle.Has(fighter, ConditionId.Prone);

    /// <summary>Plays a combat sound, panned by its screen position.</summary>
    private void Play(string key, WalkerSprite where, float volume = 1f)
    {
        float pan = where is null ? 0f : MathHelper.Clamp((_camera.ToScreen(where.Position).X / LegendQuestGame.ScreenWidth - 0.5f) * 1.2f, -0.8f, 0.8f);
        _audio.PlayCombat(key, pan, volume);
    }

    /// <summary>Where a fighter's numbers and words start: a little above the head.</summary>
    private static Vector2 NumbersAt(WalkerSprite walker) => HeadOf(walker) - new Vector2(0f, NumbersRise);

    /// <summary>Shows a callout over a fighter: above their nameplate, kept off others, and waiting while the banner is up (DamagePopups.Word).</summary>
    private void Callout(WalkerSprite walker, string text, Color colour)
    {
        string id = null;
        foreach ((string each, WalkerSprite figure) in _fighters)
            if (figure == walker) id = each;
        _popups.Word(NumbersAt(walker), text, colour, id);
    }

    /// <summary>A sprite's chest position: where hits land and motes rise from.</summary>
    private static Vector2 ChestOf(WalkerSprite walker) => walker.Position - new Vector2(0f, walker.Size.Y * ChestShare);

    /// <summary>Writes a log line colored by who did it: bone for yours, soft red for foes, gold for the fight itself.</summary>
    private void Say(string line, Fighter actor) => _log.Add(line, LineColour(actor));

    /// <summary>Log line color by who did it.</summary>
    private static Color LineColour(Fighter actor) => actor is null ? Palette.Gold : actor.Side == Side.Foes ? CombatStyle.FoeLine : Palette.Bone;

    /// <summary>Combat sound names used by the cues (CombatSounds has the families and schools).</summary>
    private static class SoundKeys
    {
        public const string Crit = "crit", Block = "block", Dodge = "dodge", Miss = "miss", Heal = "heal", Buff = "buff", Debuff = "debuff";
        public const string AuraTick = "aura-tick", Telegraph = "telegraph", BossPhase = "boss-phase", Knockdown = "knockdown", Death = "death";
        public const string Downed = "downed", Revive = "revive", Potion = "potion", SoulLink = "soul-link", Press = "ui-press", Denied = "ui-denied";
        public const string CooldownReady = "cooldown-ready", Victory = "victory", Defeat = "defeat", LevelUp = "level-up", BodyFall = "body-fall";
    }
}
