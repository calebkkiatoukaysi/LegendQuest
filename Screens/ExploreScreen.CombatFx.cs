using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;

namespace LegendQuest.Screens;

/// <summary>
/// The flourishes a fight's clips name for themselves, played on the figure as its clip crosses them,
/// and each class's colour for them.
/// </summary>
/// <remarks>
/// <para>
/// A skill's clip carries "fx" events (tools/rig/combat_clips.py): a glow gathering in the hand, the
/// hands, the body or the weapon as the wind-up starts, a glint on the steel, a burst off the self or
/// the ground, dust, smoke, sparks, a ring, coins and an echo; and "land" when a body meets the floor.
/// They're only for show: the engine has timed every blow already, so none of this moves a number.
/// Each is drawn in the colour of what the move is made of, its school's for a spell and its class's
/// for steel (a Swordhand's is a cold steel blue, a Lightbearer's gold, a Hemomancer's crimson), so
/// two classes' strikes don't look alike.
/// </para>
/// <para>
/// A skill's blow lands with an arc in its class's colour over the steel's own sparks, a blessing
/// rises round whoever gets it as a pillar of light, a curse closes in on its target, a heal rises as
/// green light, and someone turning up arrives as their kind would: the dead claw up out of the
/// ground, others step out of a puff of smoke, and the party's own in gold.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>The figures whose clip events are wired to the flourishes (once each, for as long as the screen's up).</summary>
    private readonly HashSet<WalkerSprite> _fxWired = new();

    /// <summary>The colour each figure's move now is made of, and whether its school's glow is already gathering in its hand.</summary>
    private readonly Dictionary<WalkerSprite, (Color Colour, Element Element, bool Charged)> _fxOf = new();

    /// <summary>Each class's colour for what its skills throw about: bright, like the rest of the fight.</summary>
    private static readonly Dictionary<ClassId, Color> ClassColours = new()
    {
        [ClassId.Fighter] = new Color(110, 176, 255),
        [ClassId.Rogue] = new Color(196, 150, 255),
        [ClassId.Cleric] = new Color(255, 236, 140),
        [ClassId.Wizard] = new Color(120, 176, 255),
        [ClassId.Paladin] = new Color(255, 214, 110),
        [ClassId.Druid] = new Color(146, 222, 104),
        [ClassId.Warlock] = new Color(232, 118, 222),
        [ClassId.Bard] = new Color(255, 156, 204),
        [ClassId.Watchblade] = new Color(255, 194, 96),
        [ClassId.Netcaster] = new Color(96, 214, 210),
        [ClassId.Deckhand] = new Color(110, 186, 240),
        [ClassId.LodgeRanger] = new Color(130, 206, 118),
        [ClassId.Battlemage] = new Color(118, 196, 255),
        [ClassId.Ashwalker] = new Color(255, 146, 80),
        [ClassId.Bulwark] = new Color(232, 186, 118),
        [ClassId.EmberMender] = new Color(255, 176, 96),
        [ClassId.Lanerunner] = new Color(196, 240, 118),
        [ClassId.Wayfarer] = new Color(240, 214, 146),
        [ClassId.GildedKnight] = new Color(255, 214, 96),
        [ClassId.Hemomancer] = new Color(240, 78, 98),
        [ClassId.Hivekeeper] = new Color(255, 204, 70),
        [ClassId.Glasswright] = new Color(120, 232, 255),
        [ClassId.Lamplighter] = new Color(255, 222, 128),
        [ClassId.Crownsworn] = new Color(204, 156, 255),
        [ClassId.Hourwarden] = new Color(150, 220, 236),
    };

    /// <summary>Whether to write each flourish played on the error stream (LQ_FX_LOG=1), to check a run's clips named theirs.</summary>
    private static readonly bool FxLog = Environment.GetEnvironmentVariable("LQ_FX_LOG") == "1";

    /// <summary>A foe's colour for its own moves: the warning's orange.</summary>
    private static readonly Color FoeFlourish = new(255, 140, 76);

    /// <summary>The colour of the dead coming up out of the ground.</summary>
    private static readonly Color GraveLight = new(170, 230, 190);

    /// <summary>The colour someone's skills are drawn in: their class's, a foe's orange, or gold.</summary>
    private static Color FlourishOf(Fighter fighter, SkillDefinition skill)
    {
        if ((skill?.Class ?? fighter?.ClassId) is ClassId job && ClassColours.TryGetValue(job, out Color colour)) return colour;
        return fighter?.Side == Side.Foes ? FoeFlourish : Palette.Gold;
    }

    /// <summary>Wires a figure's clip events to the flourishes, the first time it's in a fight.</summary>
    private void WireFx(WalkerSprite walker)
    {
        if (walker is null || !_fxWired.Add(walker)) return;
        walker.ClipEvent += ev => ClipFx(walker, ev);
    }

    /// <summary>Notes what a move that's starting is made of, for the flourishes its clip names.</summary>
    /// <param name="by">The mover's figure.</param>
    /// <param name="actor">The mover.</param>
    /// <param name="skill">The skill, or null for a plain blow.</param>
    /// <param name="school">Its spell's school, or null.</param>
    /// <param name="charged">Whether its school's glow is gathering in the hand already (CueAction).</param>
    private void NoteFx(WalkerSprite by, Fighter actor, SkillDefinition skill, string school, bool charged)
    {
        WireFx(by);
        Element element = school is null ? Element.Physical : CombatEffects.ElementOf(school);
        Color colour = element == Element.Physical ? FlourishOf(actor, skill) : CombatEffects.ColourOf(element);
        _fxOf[by] = (colour, element, charged);
    }

    /// <summary>One of a figure's clip events in a fight: dust on a landing, and whatever flourish an "fx" names.</summary>
    private void ClipFx(WalkerSprite walker, ClipEvent ev)
    {
        if (!InCombat || walker.Opacity <= 0f) return;
        if (ev.Name == ClipEvent.Land)
        {
            _effects.Dust(walker.Position, MathF.Max(0.8f, walker.Size.X / 30f));
            return;
        }
        if (ev.Name != ClipEvent.Fx || ev.Arg is null) return;
        if (FxLog) Console.Error.WriteLine($"fx: {ev.Arg} at {walker.Position} ({walker.Move?.Name})");

        (Color colour, Element element, bool charged) = _fxOf.TryGetValue(walker, out var noted) ? noted : (Palette.Gold, Element.Physical, false);
        Vector2 feet = walker.Position, chest = ChestOf(walker);
        float until = UntilItGoes(walker);
        WalkerSprite w = walker;
        switch (ev.Arg)
        {
            case "glow-hand":
                if (!charged) _effects.ChargeIn(() => w.BonePosition("hand_near"), colour, until);
                break;
            case "glow-hands":
                if (!charged) _effects.ChargeIn(() => w.BonePosition("hand_near"), colour, until);
                _effects.ChargeIn(() => w.BonePosition("hand_far"), colour, until);
                break;
            case "glow-weapon":
                _effects.ChargeIn(() => w.WeaponTip, colour, until);
                break;
            case "glow-body":
                _effects.Pillar(feet, walker.Size.Y, colour);
                walker.FlashTint(colour, 14);
                break;
            case "glint":
                _effects.Glint(walker.WeaponTip, Color.Lerp(colour, Color.White, 0.5f));
                break;
            case "burst-self":
                if (element != Element.Physical) _effects.Burst(chest, element, 0.9f);
                _effects.Shockwave(chest, feet, colour, 0.8f);
                break;
            case "burst-ground":
                _effects.Wave(feet, colour, 46f, 0.5f);
                _effects.Wave(feet, Color.White, 30f, 0.35f, 0.06f);
                _effects.Dust(feet, 1.2f);
                if (element != Element.Physical) _effects.Burst(feet - new Vector2(0f, 4f), element, 0.8f);
                break;
            case "dust":
                _effects.Dust(feet);
                break;
            case "smoke":
                _effects.Smoke(chest + new Vector2(walker.Facing == Direction.Left ? -10f : 10f, 4f));
                break;
            case "spark":
                _effects.Spark(walker.WeaponTip, colour);
                break;
            case "ring":
                _effects.Shockwave(chest, feet, colour, 1.2f);
                break;
            case "coin":
                _effects.Coins(walker.BonePosition("hand_near"));
                break;
            case "echo":
                _effects.Burst(chest, Element.Psychic, 0.8f);
                break;
        }
    }

    /// <summary>How long until the move playing on a figure lets go or lands (its first release, else its first hit), at least a tenth of a second: how long a glow gathers.</summary>
    private static float UntilItGoes(WalkerSprite walker)
    {
        Clip clip = walker.Move;
        if (clip is null) return 0.3f;
        float at = clip.FirstEvent(ClipEvent.Release) ?? clip.FirstEvent(ClipEvent.Hit) ?? clip.Length * 0.5f;
        return MathF.Max(0.1f, at - walker.MoveTime);
    }

    /// <summary>A skill's blow landing with steel: its arc in its class's colour where it lands, over the steel's own sparks.</summary>
    private void SkillArcOn(Fighter actor, SkillDefinition skill, Vector2 where, Vector2 swing, bool critical)
    {
        if (skill is null || skill.Id == SkillCatalog.FoeAttack) return;
        _effects.SkillArc(where, swing, FlourishOf(actor, skill), (skill.Ultimate ? 1.35f : 1f) * (critical ? 1.15f : 1f));
    }

    /// <summary>Something leaving the hand: a flash of its colour there and a puff of it thrown after it, so a shot or a bolt has a start as well as an end.</summary>
    private void LaunchFlash(Vector2 from, Vector2 to, DamageType type)
    {
        bool steel = type is DamageType.Piercing or DamageType.Slashing or DamageType.Bludgeoning;
        Color colour = steel ? Color.White : CombatEffects.ColourOf(CombatEffects.ElementOf(type));
        _effects.Glint(from, colour);
        if (!steel) _effects.Burst(from, CombatEffects.ElementOf(type), 0.45f, to - from);
    }

    /// <summary>A blessing, a stance or a ward going on someone: a pillar of light round them in the giver's colour.</summary>
    private void BlessingOn(Fighter actor, WalkerSprite on) =>
        _effects.Pillar(on.Position, on.Size.Y, actor is { Side: Side.Party } ? FlourishOf(actor, null) : CombatStyle.Blessing, 0.9f);

    /// <summary>A curse going on someone: it closes in on them in its school's colour, or the giver's.</summary>
    private void CurseOn(Fighter actor, SkillDefinition skill, WalkerSprite on)
    {
        string school = SchoolOf(skill);
        Color colour = school is not null ? CombatEffects.ColourOf(CombatEffects.ElementOf(school)) : FlourishOf(actor, skill);
        _effects.Swirl(ChestOf(on), colour);
    }

    /// <summary>Someone turning up mid-fight, as their kind would: the dead clawing up out of the ground, a foe out of a puff of smoke, one of the party's side in gold.</summary>
    private void Arrival(WalkerSprite walker)
    {
        Fighter fighter = null;
        foreach ((string id, WalkerSprite figure) in _fighters)
            if (figure == walker) fighter = FighterOf(id);

        Vector2 feet = walker.Position;
        if (fighter?.Enemy is { Undead: true } && fighter.Side == Side.Foes)
        {
            _effects.Wave(feet, GraveLight, 40f, 0.6f);
            _effects.Dust(feet, 1.3f);
            _effects.Motes(feet - new Vector2(0f, 6f), new Point((int)walker.Size.X, 10), GraveLight, false);
            walker.PlayMove("getup");
            return;
        }
        if (fighter?.Side == Side.Foes)
        {
            _effects.Smoke(feet - new Vector2(0f, walker.Size.Y * 0.4f), MathF.Max(1f, walker.Size.X / 32f));
            _effects.Dust(feet);
            return;
        }
        _effects.Motes(feet - new Vector2(0f, walker.Size.Y / 2f), new Point((int)walker.Size.X, (int)walker.Size.Y), CombatStyle.Blessing, false);
        _effects.Pillar(feet, walker.Size.Y, Palette.Gold);
    }
}
