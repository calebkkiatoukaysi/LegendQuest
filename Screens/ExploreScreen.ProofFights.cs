using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Combat.Realtime;
using LegendQuest.Items;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;

namespace LegendQuest.Screens;

/// <summary>
/// Fights in the proof run, plus the menus it opens over the room. Whenever a fight is on, in any part
/// of the run, this plays it. A visit can also open the inventory, a shop, help or a tip for a screenshot.
/// </summary>
/// <remarks>
/// <para>
/// A fight's length isn't known ahead of time, so the run's schedule can't plan around it. While one is
/// on it takes over the run: the party AI drives everyone including the leader, in real time on the
/// lockstep clock, and the run screenshots the fight at a busy moment (the first moment a few seconds in
/// with several fighters mid-move and numbers showing, or at most half a minute in) and the end panel.
/// For a few fights it also records every second frame for three seconds into rt/, to check each hit's
/// number and flash show on the frame it lands.
/// </para>
/// <para>
/// The tutorial fight at sea starts like a player would: the fake mouse moves over the nearest wraith
/// and clicks it, a screenshot shows the target (ring, frame, card), then the AI takes over. Fights are
/// seeded in the proof run so every run is the same. A lost fight goes to the game-over screen as usual,
/// and the run (LegendQuestGame.Proof.cs) loads the save from before it and tries again.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Earliest frame a fight screenshot can be taken, and the latest it waits for a busy moment: 4 s and 30 s of fight time.</summary>
    private static readonly int ProofShotFrom = ProofFightFrames(4f);
    private static readonly int ProofShotLatest = ProofFightFrames(30f);

    /// <summary>How busy a moment must be for the fight screenshot: fighters mid-move plus floating numbers (ProofBusy).</summary>
    private const int ProofShotBusy = 5;

    /// <summary>Frames the end panel is ready (faded in) before its screenshot, and frames after that before it's closed.</summary>
    private const int ProofFightEnding = 6;
    private const int ProofFightDismiss = 12;

    /// <summary>Tutorial opening timings in frames: a lesson card's time before its screenshot, how long the mouse hovers the wraith before clicking, how long before GOT IT is pressed, and when the log screenshot is taken.</summary>
    private const int ProofLessonShot = 30;
    private const int ProofAimFrames = 20;
    private const int ProofLessonGiveUp = 90;
    private const int ProofLogShot = 420;

    /// <summary>Frames the current lesson has been showing.</summary>
    private int _proofLessonFrames;

    /// <summary>Fights that get a frame recording, the recording length, and how often a frame is saved.</summary>
    private static readonly string[] ProofFilmed = { "a1-c1-01-gulls", "a1-c2-02-thornmother" };
    private const int ProofFilmFrames = 180;
    private const int ProofFilmEvery = 2;

    /// <summary>Frames a menu opened for a screenshot gets to slide in.</summary>
    private const int ProofScreenSettles = 30;

    /// <summary>Current fight's encounter id, frames since it started, frames the end panel has been up, the frame of the tutorial click, and the recording position (-1 before it starts).</summary>
    private string _proofFight;
    private int _proofFightClock;
    private int _proofEndingClock;
    private int _proofClickedAt;
    private int _proofFilm;

    /// <summary>Whether the fight screenshot has been taken.</summary>
    private bool _proofShot;

    /// <summary>One frame of a fight in the proof run.</summary>
    /// <returns>The screenshot to take this frame, or null.</returns>
    private string FightStep()
    {
        if (_encounter.Id != _proofFight)
        {
            _proofFight = _encounter.Id;
            _proofFightClock = 0;
            _proofEndingClock = 0;
            _proofClickedAt = -1;
            _proofFilm = -1;
            _proofShot = false;
            ProofAutoplay(!_encounter.Tutorial, 1f);
        }
        _proofFightClock++;

        if (ProofFightOver)
        {
            ProofLetGo();
            if (!_proofShot)
            {
                _proofShot = true;
                ProofNote($"{_proofFight} was over before it got busy, so its shot is of its end.");
                return $"fight-{_proofFight}.png";
            }

            // The end panel: screenshot once it's faded in, then close it.
            if (!_result.Ready) return null;
            _proofEndingClock++;
            string ending = FightWon ? "won" : "lost";
            if (_proofEndingClock == ProofFightEnding) return $"fight-{_proofFight}-{ending}.png";
            if (_proofEndingClock >= ProofFightEnding + ProofFightDismiss) ProofContinue();
            return null;
        }

        if (_encounter.Tutorial && TutorialOpening() is string opening) return opening;

        if (_proofFilm >= 0 && _proofFilm < ProofFilmFrames)
        {
            int frame = _proofFilm++;
            return frame % ProofFilmEvery == 0 ? $"rt/{_proofFight}-{frame / ProofFilmEvery:000}.png" : null;
        }

        if (!_proofShot && _proofFightClock >= ProofShotFrom && (ProofBusy() >= ProofShotBusy || _proofFightClock >= ProofShotLatest))
        {
            _proofShot = true;
            if (Array.IndexOf(ProofFilmed, _proofFight) >= 0) _proofFilm = 0;
            return $"fight-{_proofFight}.png";
        }
        return null;
    }

    /// <summary>
    /// The tutorial opening, played like a player would: each of the first three lessons gets a screenshot
    /// and is then done as it says (mouse over the nearest wraith and click, GOT IT, 2 for the first
    /// skill), then a screenshot of the targeted wraith, then the AI takes over. The log screenshot comes later.
    /// </summary>
    /// <returns>A screenshot to take this frame, or null.</returns>
    private string TutorialOpening()
    {
        if (_proofClickedAt < 0)
        {
            if (_tutorials.Current is { HoldsFight: true } lesson && _tutorialPanel.Showing) return ProofLesson(lesson.Id);
            _proofLessonFrames = 0;
            if (!_tutorials.Seen(TutorialCatalog.CombatAbility) || _tutorials.Current is not null) return null;

            // All three lessons done; the AI plays from here.
            _proofClickedAt = _proofFightClock;
            ProofLetGo();
            ProofAutoplay(true, 1f);
            return null;
        }

        int since = _proofFightClock - _proofClickedAt;
        if (since == ProofLogShot) ProofShowLog(true);
        if (since == ProofLogShot + 2) return "combat-log.png";
        if (since == ProofLogShot + 3) ProofShowLog(false);
        return null;
    }

    /// <summary>One frame of a lesson card in the proof run's tutorial fight: screenshot once it's in, then do what it says like a player would, or press GOT IT if that doesn't close it.</summary>
    /// <param name="id">The lesson's tip id.</param>
    /// <returns>A screenshot to take this frame, or null.</returns>
    private string ProofLesson(string id)
    {
        int frame = ++_proofLessonFrames;
        if (frame == 1 && id != TutorialCatalog.CombatTarget) ProofLetGo();
        if (frame == ProofLessonShot) return $"lesson-{id[(id.IndexOf('-') + 1)..]}.png";
        if (id == TutorialCatalog.CombatAttack && frame == ProofLessonShot + 1)
        {
            if (!ProofTargeted) ProofNote($"{_proofFight}: the click on the nearest wraith didn't target it.");
            return "combat-target.png";
        }

        if (id == TutorialCatalog.CombatTarget && frame >= ProofLessonShot && ProofNearestFoe() is string foe)
        {
            ProofAimAtFighter(foe);
            if (frame == ProofLessonShot + ProofAimFrames) ProofClick();
        }
        if (id == TutorialCatalog.CombatAttack && frame == ProofLessonShot + ProofAimFrames) _tutorials.Dismiss();
        if (id == TutorialCatalog.CombatAbility && frame == ProofLessonShot + ProofAimFrames) UseSlot(_battle.Leader, 1);
        if (frame == ProofLessonShot + ProofLessonGiveUp)
        {
            ProofNote($"{_proofFight}: lesson {id} was still up after it was done; put away.");
            _tutorials.Dismiss();
        }
        return null;
    }

    /// <summary>Writes a note about fight screenshots to stderr, for one that was taken late or skipped instead of waiting forever.</summary>
    private static void ProofNote(string text) => Console.Error.WriteLine("proof: " + text);

    /// <summary>Opens a menu over the room for a while, screenshots it, and closes it.</summary>
    /// <param name="open">Creates the screen.</param>
    /// <param name="shot">The screenshot name.</param>
    /// <param name="also">Anything to do to it before the screenshot, or null.</param>
    private IEnumerable<ProofBeat> Over(Func<GameScreen> open, string shot, Action<GameScreen> also = null)
    {
        GameScreen screen = null;
        yield return Do(() =>
        {
            screen = open();
            ScreenManager.AddScreen(screen);
        });
        yield return Wait(ProofScreenSettles);
        if (also is not null)
        {
            yield return Do(() => also(screen));
            yield return Wait(ProofScreenSettles);
        }
        yield return Shot(shot);
        yield return Do(() => screen.ExitScreen());
        yield return Wait(ProofScreenSettles);
    }

    /// <summary>Menus a player opens over the room, each checked once in the Flagon: the bag, the character sheet, the forge shop, the first two help pages, and a tip.</summary>
    private IEnumerable<ProofBeat> LookIns()
    {
        foreach (ProofBeat beat in Over(() => new InventoryScreen(_game, InventoryPage.Bag), "inventory.png")) yield return beat;
        foreach (ProofBeat beat in Over(() => new InventoryScreen(_game, InventoryPage.Character), "character-sheet.png")) yield return beat;
        foreach (ProofBeat beat in Over(() => new ShopScreen(ShopCatalog.Get(ProofShop), _game), "shop.png")) yield return beat;
        foreach (ProofBeat beat in Over(() => new HelpScreen(), "help.png")) yield return beat;
        foreach (ProofBeat beat in Over(() => new HelpScreen(), "help-combat.png", screen => ((HelpScreen)screen).ProofPage(ProofHelpCombatPage))) yield return beat;
        yield return Do(() => ProofTip(ProofTipShown));
        yield return Wait(ProofScreenSettles);
        yield return Shot("tutorial-tip.png");
        yield return Do(() => _tutorials.Dismiss());
    }

    /// <summary>The shop the run checks: the forge, for its weapons and armor.</summary>
    private const string ProofShop = "forge";

    /// <summary>The help page about combat, counted from the first.</summary>
    private const int ProofHelpCombatPage = 5;

    /// <summary>The tip the run shows for its screenshot: the one about party conversations.</summary>
    private const string ProofTipShown = "explore-companion";
}
