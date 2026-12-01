using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components.Realtime;
using LegendQuest.Tutorial;

namespace LegendQuest.Screens;

/// <summary>
/// Combat tutorial lessons (Story/11-combat.md §7.2), shown one at a time when they're relevant:
/// targeting, auto attack, first skill, cooldowns and the GCD, Focus and how your class gains it,
/// potions, telegraphs, the Soul-Link, plus allies, going down, moving and winning. Each one pauses
/// the fight while its card is up and puts a gold pulse on what it's about.
/// </summary>
/// <remarks>
/// <para>
/// The tutorial fight at sea teaches them in that order, each after the previous one is done: pick a
/// target, then swing, then a skill after your first hit, cooldowns right after the skill, Focus a bit
/// later (or when a skill costs too much), the potion when you're first hurt, telegraphs on a foe's
/// first wind-up, and the Soul-Link when the sigil first fills. Other fights show the same tips the
/// first time they come up, once per game. A card that pauses the fight (TutorialTip.HoldsFight)
/// still lets input through, so doing what it says (clicking a foe, pressing 2) closes it, as does GOT IT.
/// </para>
/// <para>
/// Tips are silenced in the proof run, but in the tutorial fight it shows the first three lessons
/// itself (ProofLessons), screenshots them and follows them like a player (ExploreScreen.ProofFights).
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Delay after your first skill before the cooldowns lesson (so the sweep is on the bar), then the delay before Focus if no skill is too expensive by then. Fight ms.</summary>
    private const int CooldownLessonAfterMs = 400, FocusLessonAfterMs = 2500;

    /// <summary>HP fraction that triggers the potion lesson, and how long after Focus it comes anyway.</summary>
    private const float PotionLessonHurt = 0.6f;
    private const int PotionLessonAfterMs = 8000;

    /// <summary>Delay after targeting before the skill lesson if no swing has landed, and how long into a fight the movement tip waits. In ms.</summary>
    private const int SkillLessonAfterMs = 3000, MoveLessonAfterMs = 12000;

    /// <summary>Lessons the proof run shows itself in the tutorial fight, in order.</summary>
    private static readonly string[] ProofLessons = { TutorialCatalog.CombatTarget, TutorialCatalog.CombatAttack, TutorialCatalog.CombatAbility };

    /// <summary>The gold lesson pulse: edge width, glow spread and pulse speed.</summary>
    private const int PulseEdge = 3, PulseSpread = 10;
    private const float PulseRate = 1.6f;

    /// <summary>Lessons done in this fight.</summary>
    private readonly HashSet<string> _learned = new();

    /// <summary>The last lesson queued (the next waits until it has shown and closed), and the fight time it was queued.</summary>
    private string _lessonAsked;
    private float _lessonAskedMs;

    /// <summary>What the lessons wait for: when you first targeted a foe, whether a swing has landed, when your first skill went off (-1 before), and who the current lesson is about (a foe winding up, an ally down).</summary>
    private float _targetedMs = -1f;
    private bool _swingLanded;
    private float _skillMs = -1f;
    private string _lessonAbout;

    /// <summary>Whether the last queued lesson is still waiting or showing.</summary>
    private bool LessonWaiting => _lessonAsked is string id && (!_tutorials.Seen(id) || _tutorials.Current?.Id == id);

    /// <summary>Whether the proof run is showing the tutorial fight's first lessons itself.</summary>
    private bool ProofLessonsOn => ProofSeed is not null && _encounter is { Tutorial: true };

    /// <summary>Whether the current lesson pauses the fight.</summary>
    private bool LessonHolds => _tutorials.Current is { HoldsFight: true };

    /// <summary>Resets lessons for a new fight, sets your class's Focus text, and queues the fight tip and the allies tip if there are allies.</summary>
    private void BeginLessons()
    {
        _learned.Clear();
        _lessonAsked = null;
        _lessonAbout = null;
        _targetedMs = -1f;
        _swingLanded = false;
        _skillMs = -1f;
        if (_battle.Leader is Fighter leader) _tutorials.Filling[TutorialCatalog.FocusSlot] = FocusWay(leader.FocusModel);
        Lesson(TutorialCatalog.CombatStart);
        if (_encounter.Guests.Count > 0 || _encounter.Supports.Count > 0) Lesson(TutorialCatalog.CombatAllies);
    }

    /// <summary>One sentence on how a class gains Focus, for the lesson (10-classes.md §1.2).</summary>
    private static string FocusWay(FocusModel model) => model switch
    {
        FocusModel.Momentum => "Yours fills as your blows land, and more on a critical.",
        FocusModel.Opportunist => "Yours fills as you hit, crit and dodge.",
        FocusModel.Bulwark => "Yours fills as you're hit and as you block.",
        FocusModel.Wellspring => "Yours fills by itself, steadily.",
        FocusModel.Devotion => "Yours fills slowly, and with every heal you land.",
        FocusModel.Wild => "Yours fills slowly, and as your spells tick.",
        FocusModel.Pact => "Yours fills as you hit, fastest on a foe you've cursed.",
        FocusModel.Tempo => "Yours starts nearly full and fills as you hit.",
        FocusModel.Blood => "Yours fills by itself; some skills cost blood as well.",
        _ => "Each class fills it its own way.",
    };

    /// <summary>Queues a lesson if it hasn't been seen or done. In the proof run's tutorial fight the first lessons go through the run's own path, since tips are silenced there.</summary>
    /// <param name="tipId">Tip id in TutorialCatalog.</param>
    /// <param name="about">Who the pulse is on (a foe winding up, an ally who's down), or null.</param>
    /// <returns>True if it was queued.</returns>
    private bool Lesson(string tipId, string about = null)
    {
        if (_learned.Contains(tipId) || _tutorials.Seen(tipId)) return false;
        if (ProofLessonsOn && ProofLessons.Contains(tipId)) _tutorials.ProofShow(tipId);
        else if (!ShowTutorial(tipId)) return false;
        _lessonAsked = tipId;
        _lessonAskedMs = _shownMs;
        _lessonAbout = about;
        return true;
    }

    /// <summary>Marks a lesson done: closes its tip if showing, and stops it from ever showing.</summary>
    private void Learn(string tipId)
    {
        if (!_learned.Add(tipId)) return;
        TutorialDone(tipId);
    }

    /// <summary>Queues the next lesson for where the fight is, once the last one is done, in tutorial order.</summary>
    private void GuideFight()
    {
        if (!(TutorialsOn || ProofLessonsOn) || LessonWaiting || _battle.Leader is not Fighter leader || leader.IsOut) return;

        if (leader.Target is not { Side: Side.Foes })
        {
            Lesson(TutorialCatalog.CombatTarget);
            return;
        }
        if (_targetedMs < 0f) _targetedMs = _shownMs;
        Learn(TutorialCatalog.CombatTarget);
        if (Lesson(TutorialCatalog.CombatAttack)) return;

        if ((_swingLanded || _shownMs - _targetedMs >= SkillLessonAfterMs) && Lesson(TutorialCatalog.CombatAbility)) return;
        if (_skillMs >= 0f && _shownMs - _skillMs >= CooldownLessonAfterMs && Lesson(TutorialCatalog.CombatCooldown)) return;

        bool afterCooldowns = _tutorials.Seen(TutorialCatalog.CombatCooldown) && _shownMs - _lessonAskedMs >= FocusLessonAfterMs;
        bool tooDear = _battle.Bar(leader).Any(slot => slot.Unlocked && slot.Skill is not null && !slot.Affordable);
        if ((afterCooldowns || tooDear && _tutorials.Seen(TutorialCatalog.CombatAbility)) && Lesson(TutorialCatalog.CombatFocus)) return;

        bool hurt = leader.Hp < leader.MaxHp * PotionLessonHurt;
        bool afterFocus = _tutorials.Seen(TutorialCatalog.CombatFocus) && _shownMs - _lessonAskedMs >= PotionLessonAfterMs;
        if ((hurt || afterFocus) && Lesson(TutorialCatalog.CombatPotion)) return;

        if (_battle.NowMs >= MoveLessonAfterMs && _tutorials.Seen(TutorialCatalog.CombatPotion)) Lesson(TutorialCatalog.CombatMove);
    }

    /// <summary>Watches engine events for lesson triggers: your first hit and first skill, a foe's first wind-up, your first potion.</summary>
    private void NoticeForLessons(BattleEvent happened)
    {
        Fighter actor = FighterOf(happened.ActorId);
        bool yours = actor is not null && actor == _battle.Leader;
        switch (happened.Kind)
        {
            case BattleEventKind.Damaged or BattleEventKind.Hit when yours:
                _swingLanded = true;
                break;
            case BattleEventKind.ActionStarted when yours && _skillMs < 0f && SkillOf(happened.SkillId) is { Kind: not SkillKind.Auto }:
                _skillMs = happened.AtMs;
                break;
            case BattleEventKind.Telegraph when actor?.Side == Side.Foes && !LessonWaiting:
                Lesson(TutorialCatalog.CombatTelegraph, actor.Id);
                break;
            case BattleEventKind.PotionDrunk when yours:
                Learn(TutorialCatalog.CombatPotion);
                break;
        }
    }

    /// <summary>Draws the gold pulse around what the current lesson is about (a foe, hotbar slots, cooldown sweeps, the Focus bar, the potion, the sigil, a downed ally). Goes in a point-sampled batch over the HUD art.</summary>
    /// <param name="spriteBatch">Screen-space batch.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawLessonPulse(SpriteBatch spriteBatch, float alpha)
    {
        if (_tutorials.Current is not { HoldsFight: true } tip || !_tutorialPanel.Showing || _battle?.Leader is not Fighter leader) return;
        Rectangle[] slots = Hotbar.Slots();
        var marks = new List<Rectangle>();
        switch (tip.Id)
        {
            case TutorialCatalog.CombatTarget:
                if (NearestFoe(leader) is Fighter foe && FigureOnScreen(foe.Id) is Rectangle figure) marks.Add(figure);
                break;
            case TutorialCatalog.CombatAttack:
                marks.Add(slots[0]);
                marks.Add(Hotbar.SwingArea);
                break;
            case TutorialCatalog.CombatAbility:
                marks.Add(slots[1]);
                break;
            case TutorialCatalog.CombatCooldown:
                for (int i = 1; i <= 4; i++) marks.Add(slots[i]);
                break;
            case TutorialCatalog.CombatFocus:
                marks.Add(_hud.Player.FocusArea(_hud.Kit));
                break;
            case TutorialCatalog.CombatPotion:
                marks.Add(slots[Battle.PotionKey - 1]);
                break;
            case TutorialCatalog.CombatSoulLink:
                marks.Add(slots[Hotbar.SigilIndex]);
                break;
            case TutorialCatalog.CombatTelegraph or TutorialCatalog.CombatDowned:
                if (FigureOnScreen(_lessonAbout) is Rectangle about) marks.Add(about);
                break;
        }

        HudKit kit = _hud.Kit;
        float pulse = kit.Pulse(PulseRate, 0.35f) * alpha;
        foreach (Rectangle mark in marks)
        {
            Rectangle glow = mark;
            glow.Inflate(PulseSpread * 2, PulseSpread * 2);
            spriteBatch.Draw(kit.Glow, glow, Palette.Gold * (0.45f * pulse));
            Rectangle edge = mark;
            edge.Inflate(PulseEdge + 2, PulseEdge + 2);
            kit.Edge(spriteBatch, edge, PulseEdge, Palette.Gold * pulse);
        }
    }

    /// <summary>A fighter's sprite rectangle on screen, or null if not drawn.</summary>
    private Rectangle? FigureOnScreen(string id)
    {
        if (FighterWalker(id) is not WalkerSprite walker) return null;
        Vector2 top = _camera.ToScreen(walker.Position - new Vector2(walker.Size.X / 2f, walker.Size.Y));
        Vector2 bottom = _camera.ToScreen(walker.Position + new Vector2(walker.Size.X / 2f, 0f));
        return new Rectangle((int)top.X, (int)top.Y, (int)(bottom.X - top.X), (int)(bottom.Y - top.Y));
    }
}
