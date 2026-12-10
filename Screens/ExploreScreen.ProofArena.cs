using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;

namespace LegendQuest.Screens;

/// <summary>
/// What one bout of the proof run's Arena, Boss and Classes stages records (LegendQuestGame.ProofArena):
/// where its screenshots go and which fight moments it waits for.
/// </summary>
internal sealed class ArenaPlan
{
    /// <summary>Path prefix for every screenshot, folder included: "arena/gulls".</summary>
    public required string Prefix { get; init; }

    /// <summary>Whether the bout presses the leader's skills 2 to 5, each once as soon as it's usable, with a screenshot of each.</summary>
    public bool PressSkills { get; init; }

    /// <summary>Whether it records the leader's ultimate, every second frame from when it starts, into seq/.</summary>
    public bool FilmUltimate { get; init; }

    /// <summary>A foe move to record from its telegraph, every second frame, into seq/, or null.</summary>
    public string FilmMove { get; init; }

    /// <summary>Leader skills to record the first time each starts, and again ("-clear") the next time it starts with nobody covering the leader if someone was. Every second frame for 1.5 s, into seq/.</summary>
    public string[] FilmSkills { get; init; } = Array.Empty<string>();

    /// <summary>Foe moves to record the first time a foe starts each, every second frame for 1.5 s, into seq/. For moves with no telegraph for FilmMove to start from.</summary>
    public string[] FilmFoeSkills { get; init; } = Array.Empty<string>();

    /// <summary>What the bout does before the fight: nothing (the save starts it), walk at an aggressive field, or click a field foe.</summary>
    public ArenaStart Start { get; init; }

    /// <summary>The field foe to point at and click, by NPC id, for ArenaStart.Click.</summary>
    public string ClickAt { get; init; }

    /// <summary>Whether it waits after the fight for the field to respawn, with a screenshot.</summary>
    public bool WaitForRespawn { get; init; }

    /// <summary>Whether it opens the character sheet before the fight, for a screenshot of the class kit, rank and class points.</summary>
    public bool SheetShot { get; init; }

    /// <summary>For ArenaStart.Trainer: the trainer whose screen it opens and learns from, by TrainerCatalog id.</summary>
    public string Trainer { get; init; }
}

/// <summary>How a bout's fight starts.</summary>
internal enum ArenaStart
{
    /// <summary>The save is made mid-fight, so the room starts it on load (ResumeSavedFight).</summary>
    Saved,

    /// <summary>The party walks east at an aggressive field until it attacks.</summary>
    Walk,

    /// <summary>The fake mouse moves over a field foe and clicks it.</summary>
    Click,

    /// <summary>Opens a trainer's screen and learns their class. Fights its trial if it has one, then switches to it on the Classes page.</summary>
    Trainer,
}

/// <summary>
/// The fight part of the proof run's Arena, Boss and Classes stages: plays one bout in this room and
/// takes screenshots that show off the system (a busy moment with skills and numbers, hotbar cooldowns,
/// a telegraph marker filling, a boss phase change, a downed ally revived, the end panel), plus frame
/// recordings of a foe's big move and an ultimate.
/// </summary>
/// <remarks>
/// The party AI drives everyone including the leader (Battle.LeaderAutoplay) on the lockstep clock, so
/// each screenshot lands on the right frame. A screenshot is scheduled a set time after its event (a
/// telegraph marker part-filled, a phase banner up), once per bout. Class bouts press skills through
/// the same code as keys 2-5 (UseSlot), each as soon as it can fire. Nothing here changes the fight;
/// it only watches and presses what a player could.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Frames the room settles before a field bout starts walking or pointing.</summary>
    private const int ArenaSettle = 60;

    /// <summary>Frames for the character sheet screenshot, including opening and closing it.</summary>
    private const int ArenaSheetFrames = 70;

    /// <summary>How far the party walks back from a beaten field, out of its respawn range, in art pixels, and the frames that takes at walking speed.</summary>
    private const float ArenaStepBackDistance = 140f;
    private const int ArenaStepBack = (int)(ArenaStepBackDistance / WalkSpeed * 60f);

    /// <summary>Frames the party rests after that, before the kneeling screenshot.</summary>
    private const int ArenaRestFrames = 240;

    /// <summary>Frames the fake mouse hovers a field foe before the screenshot and click.</summary>
    private const int ArenaHover = 30;

    /// <summary>Earliest and latest fight time for the busy screenshot, in fight ms, and how busy it has to be.</summary>
    private const int ArenaBusyFrom = 4000, ArenaBusyLatest = 25000, ArenaBusyCount = 5;

    /// <summary>Frame recording length (3.6 s of fight time), and how often it saves a frame.</summary>
    private static readonly int ArenaFilmFrames = ProofFightFrames(3.6f);
    private const int ArenaFilmEvery = 2;

    /// <summary>Recording length for one skill or foe move, in frames: 1.5 s of fight time. Longer than any skill clip; the longest is My Father's Sword at 1.383 s.</summary>
    private static readonly int ArenaSkillFilmFrames = ProofFightFrames(1.5f);

    /// <summary>How close another fighter can be to the leader, across and in front (room px), for a leader skill to be recorded. Any closer and they'd be drawn over the move.</summary>
    private const float ArenaFilmClearAcross = 36f, ArenaFilmClearInFront = 60f;

    /// <summary>Delay after a pressed skill fires before its screenshot, in fight ms: about when the clip lands its hit.</summary>
    private const float ArenaSkillShotMs = 420f;

    /// <summary>Max time a bout keeps pressing a skill that won't fire before giving up, in fight ms.</summary>
    private const int ArenaPressPatience = 15000;

    /// <summary>The bout being recorded, or null when the stage isn't an Arena one.</summary>
    private ArenaPlan _arena;

    /// <summary>The bout's clock in drawn frames, and its clock value when the fight started.</summary>
    private int _arenaClock;

    /// <summary>Moments that have had their screenshot.</summary>
    private readonly HashSet<string> _arenaTaken = new();

    /// <summary>Screenshots waiting for their moment: shown fight time, and the screenshot.</summary>
    private readonly List<(float AtMs, string Shot)> _arenaDue = new();

    /// <summary>The frame recording in progress (name, current frame, length), or null.</summary>
    private (string Name, int Frame, int Length)? _arenaFilm;

    /// <summary>Whether this bout's fight has started, and the panel timer once it's up.</summary>
    private bool _arenaFought;
    private int _arenaEnding;

    /// <summary>Skill slots still to press (2 to 5), the one pressed and waiting to fire, and since when.</summary>
    private readonly List<int> _arenaPresses = new();
    private int _arenaPressed;
    private string _arenaPressedSkill;
    private float _arenaPressedAt;

    /// <summary>Boss phase changes so far in this bout.</summary>
    private int _arenaPhases;

    /// <summary>Whether the bout is done: its panel screenshot taken (and for a field, the room respawned).</summary>
    internal bool ArenaDone { get; private set; }

    /// <summary>One frame of a bout: the setup before the fight, the fight's moments, and after.</summary>
    /// <param name="plan">The bout.</param>
    /// <returns>The screenshot to take this frame, as a path in the run's folder, or null.</returns>
    internal string ArenaStep(ArenaPlan plan)
    {
        if (_arena != plan)
        {
            _arena = plan;
            _arenaClock = 0;
            _arenaTaken.Clear();
            _arenaDue.Clear();
            _arenaFilm = null;
            _arenaFought = false;
            _arenaEnding = 0;
            _arenaPhases = 0;
            _arenaPresses.Clear();
            if (plan.PressSkills) _arenaPresses.AddRange(new[] { 2, 3, 4, 5 });
            _arenaPressed = 0;
            ArenaDone = false;
            ProofFieldAggro = plan.Start == ArenaStart.Walk;
        }
        _arenaClock++;

        // Fake mouse, same as the story visits: a click is the button down for one frame.
        if (_proofAim is Vector2 aim)
        {
            Vector2 screen = _camera.ToScreen(aim);
            ScreenManager.Input.ProofMouse(new Point((int)screen.X, (int)screen.Y), _proofPress);
        }
        _proofPress = false;

        if (InCombat) return ArenaFightStep(plan);
        if (!_arenaFought) return ArenaBefore(plan);
        return ArenaAfter(plan);
    }

    /// <summary>Before the fight: a field bout walks at its foes or points at one and clicks; a saved bout waits for the room to start it.</summary>
    private string ArenaBefore(ArenaPlan plan)
    {
        if (plan.Start == ArenaStart.Saved || _arenaClock < ArenaSettle) return null;
        if (_arenaClock == ArenaSettle) return plan.Prefix + "-before.png";
        if (plan.Start == ArenaStart.Trainer) return ArenaTrainer(plan, _arenaClock - ArenaSettle);

        // The character sheet, opened like C does, then closed.
        int sheet = plan.SheetShot ? ArenaSheetFrames : 0;
        if (plan.SheetShot && _arenaClock == ArenaSettle + 1) ScreenManager.AddScreen(new InventoryScreen(_game, InventoryPage.Character));
        if (plan.SheetShot && _arenaClock == ArenaSettle + ProofScreenSettles) return plan.Prefix + "-sheet.png";
        if (plan.SheetShot && _arenaClock == ArenaSettle + ProofScreenSettles + 1)
            foreach (StateManagement.GameScreen screen in ScreenManager.GetScreens())
                if (screen is InventoryScreen) screen.ExitScreen();
        if (_arenaClock < ArenaSettle + sheet) return null;

        if (plan.Start == ArenaStart.Walk)
        {
            _proofMove = new Vector2(1f, 0f);
            return null;
        }

        Npc foe = _npcs.Find(npc => npc.Definition.Id == plan.ClickAt);
        if (foe is null) return null;
        ProofAimAt(foe.Walker.Position - new Vector2(0f, foe.Walker.Size.Y / 2f));
        if (_arenaClock == ArenaSettle + sheet + ArenaHover) return plan.Prefix + "-pointing.png";
        if (_arenaClock == ArenaSettle + sheet + ArenaHover + 1) ProofClick();
        return null;
    }

    /// <summary>After a field fight's panel closes: the party steps back from the field, a screenshot of the cleared room, the party resting (R) with its effect on HP, then one of the respawned field.</summary>
    private string ArenaAfter(ArenaPlan plan)
    {
        if (plan.Start == ArenaStart.Trainer)
        {
            if (_arenaTaken.Add("after-trial")) _arenaClock = 0;
            return ArenaAfterTrial(plan, _arenaClock);
        }
        if (!plan.WaitForRespawn)
        {
            ArenaDone = true;
            return null;
        }

        if (_arenaTaken.Add("cleared"))
        {
            _arenaClock = 0;
            return null;
        }
        _proofMove = _arenaClock < ArenaStepBack ? new Vector2(-1f, 0f) : null;
        if (_arenaClock == ArenaStepBack + 10) return plan.Prefix + "-cleared.png";
        if (_arenaClock == ArenaStepBack + 12)
        {
            // The pack rarely does much damage, so drop the party to half HP first to show resting bring them back.
            foreach (PartyMember member in _game.Party) member.Hp = Math.Max(1, member.MaxHp / 2);
            ProofNote($"{plan.Prefix}: before resting, " + string.Join(", ", _game.Party.Select(member => $"{member.Name} {member.Hp}/{member.MaxHp}")));
            StartResting();
        }
        if (_arenaClock == ArenaStepBack + 12 + ArenaRestFrames)
        {
            ProofNote($"{plan.Prefix}: after {ArenaRestFrames / 60} s resting ({(_resting ? "still kneeling" : "up again")}), " + string.Join(", ", _game.Party.Select(member => $"{member.Name} {member.Hp}/{member.MaxHp}")));
            return plan.Prefix + "-resting.png";
        }
        if (_arenaClock > ArenaStepBack + 10 && _fieldCleared.Count == 0 && _arenaTaken.Add("respawned"))
        {
            ProofNote($"{plan.Prefix}: the field filled again after {_arenaClock / 60f:F0} s of frames.");
            _arenaClock = 0;
            return null;
        }
        if (_arenaTaken.Contains("respawned") && _arenaClock == 20)
        {
            ArenaDone = true;
            return plan.Prefix + "-respawned.png";
        }
        return null;
    }

    /// <summary>One frame of the fight: AI on, frame recordings, due screenshots, the busy screenshot, skill presses, and the end panel screenshot.</summary>
    private string ArenaFightStep(ArenaPlan plan)
    {
        if (!_arenaFought)
        {
            _arenaFought = true;
            _proofMove = null;
            ProofLetGo();
            ProofAutoplay(true, 1f);
            _arenaDue.Add((700f, plan.Prefix + "-start.png"));
        }

        if (ProofFightOver)
        {
            if (!_result.Ready) return null;
            _arenaEnding++;
            if (_arenaEnding == ProofFightEnding) return $"{plan.Prefix}-{(FightWon ? "won" : "lost")}.png";
            if (_arenaEnding < ProofFightEnding + ProofFightDismiss) return null;
            if (plan.WaitForRespawn || plan.Start == ArenaStart.Trainer) ProofContinue();
            else ArenaDone = true;
            return null;
        }

        string shot = null;
        for (int i = 0; i < _arenaDue.Count; i++)
        {
            if (_arenaDue[i].AtMs > _shownMs) continue;
            shot = _arenaDue[i].Shot;
            _arenaDue.RemoveAt(i);
            break;
        }

        if (_arenaFilm is (string name, int frame, int length))
        {
            _arenaFilm = frame + 1 >= length ? null : (name, frame + 1, length);
            if (shot is null && frame % ArenaFilmEvery == 0) shot = $"seq/{name}-{frame / ArenaFilmEvery:000}.png";
        }

        if (shot is null && !_arenaTaken.Contains("fight") && _shownMs >= ArenaBusyFrom && (ProofBusy() >= ArenaBusyCount || _shownMs >= ArenaBusyLatest))
        {
            _arenaTaken.Add("fight");
            shot = plan.Prefix + "-fight.png";
        }

        ArenaPress();
        return shot;
    }

    /// <summary>Presses one of the leader's remaining skills like keys 2-5: the first usable one, with a foe targeted. Gives up on a pressed skill that doesn't fire after a while.</summary>
    private void ArenaPress()
    {
        if (_arenaPresses.Count == 0 && _arenaPressed == 0 || _battle.Leader is not Fighter leader || !leader.IsStanding) return;
        if (_arenaPressed != 0)
        {
            if (_shownMs - _arenaPressedAt < ArenaPressPatience) return;
            ProofNote($"{_arena.Prefix}: slot {_arenaPressed} was pressed and never went off.");
            _arenaPressed = 0;
        }
        if (_arenaPresses.Count == 0 || leader.Target is not { Side: Side.Foes }) return;

        IReadOnlyList<BarSlot> bar = _battle.Bar(leader);
        foreach (int key in _arenaPresses)
        {
            BarSlot slot = bar.FirstOrDefault(each => each.Key == key);
            if (slot is null || !slot.Unlocked)
            {
                ProofNote($"{_arena.Prefix}: slot {key} is empty or locked.");
                _arenaPresses.Remove(key);
                return;
            }
            if (!slot.Usable || slot.GcdLeftMs > 0) continue;

            _arenaPresses.Remove(key);
            _arenaPressed = key;
            _arenaPressedSkill = slot.Skill.Id;
            _arenaPressedAt = _shownMs;
            UseSlot(leader, key - 1);
            return;
        }
    }

    /// <summary>Watches for the events the bout's screenshots are of, and schedules each for its best moment.</summary>
    /// <param name="happened">The engine event, as it's shown.</param>
    private void ArenaSaw(BattleEvent happened)
    {
        if (_arena is null) return;
        string prefix = _arena.Prefix;
        Fighter actor = FighterOf(happened.ActorId);
        bool leader = actor is not null && actor == _battle.Leader;
        SkillDefinition skill = happened.SkillId is null ? null : SkillOf(happened.SkillId);

        switch (happened.Kind)
        {
            case BattleEventKind.Telegraph:
                if (happened.Area is not null) Due("telegraph", happened.AtMs + happened.DurationMs * 0.6f, prefix + "-telegraph.png");
                if (_arena.FilmMove is string move && happened.SkillId == move && _arenaFilm is null && _arenaTaken.Add("film-" + move))
                    _arenaFilm = (Short(prefix) + "-" + move.Replace("foe-", ""), 0, ArenaFilmFrames);
                break;

            case BattleEventKind.PhaseChanged:
                _arenaPhases++;
                Due("phase-" + _arenaPhases, happened.AtMs + 600f, $"{prefix}-phase-{_arenaPhases + 1}.png");
                break;

            case BattleEventKind.Downed when actor?.Side == Side.Party || FighterOf(happened.TargetId)?.Side == Side.Party:
                Due("downed", happened.AtMs + 500f, prefix + "-downed.png");
                break;

            case BattleEventKind.HelpStarted:
                Due("help", happened.AtMs + 900f, prefix + "-help.png");
                break;

            case BattleEventKind.SoulLinkStrike:
                Due("soul-link", happened.AtMs + 250f, prefix + "-soul-link.png");
                break;

            case BattleEventKind.SkillUsed when leader && _arenaPressed != 0 && happened.SkillId == _arenaPressedSkill:
                // Screenshot a moment later, when the clip reaches its hit (or the cast is under way).
                Due("skill-" + _arenaPressed, happened.AtMs + ArenaSkillShotMs, $"{prefix}-skill-{_arenaPressed}.png");
                _arenaPressed = 0;
                break;

            case BattleEventKind.ActionStarted when leader && skill is not null && skill.Kind != SkillKind.Auto:
                Due("cooldowns", happened.AtMs + 350f, prefix + "-cooldowns.png");
                if (skill.Ultimate && _arena.FilmUltimate && _arenaFilm is null && _arenaTaken.Add("film-ultimate"))
                    _arenaFilm = (Short(prefix) + "-ultimate-" + skill.Id, 0, ArenaFilmFrames);
                else if (_arena.FilmSkills.Contains(skill.Id) && _arenaFilm is null)
                {
                    // The first use is always recorded. If someone covered the leader, the next use with nobody
                    // in the way is recorded too, as "-clear".
                    string over = CoveredBy(actor);
                    if (_arenaTaken.Add("film-" + skill.Id))
                    {
                        _arenaFilm = (Short(prefix) + "-skill-" + skill.Id, 0, ArenaSkillFilmFrames);
                        if (over is null) _arenaTaken.Add("film-clear-" + skill.Id);
                        else ProofNote($"{prefix}: {skill.Id} filmed with {over} stood over the leader; its next clear go will be filmed too.");
                    }
                    else if (over is null && _arenaTaken.Add("film-clear-" + skill.Id))
                        _arenaFilm = (Short(prefix) + "-skill-" + skill.Id + "-clear", 0, ArenaSkillFilmFrames);
                }
                break;

            case BattleEventKind.ActionStarted when actor?.Side == Side.Foes && skill is not null && _arena.FilmFoeSkills.Contains(skill.Id):
                if (_arenaFilm is null && _arenaTaken.Add("film-" + skill.Id))
                    _arenaFilm = (Short(prefix) + "-" + skill.Id.Replace("foe-", ""), 0, ArenaSkillFilmFrames);
                break;
        }
    }

    /// <summary>Who stands where they'd be drawn over this fighter (level or in front, and close across), or null. A leader skill waits for a use without them to be recorded.</summary>
    private string CoveredBy(Fighter fighter)
    {
        if (FighterWalker(fighter.Id) is not WalkerSprite own) return null;
        foreach ((string id, WalkerSprite other) in _fighters)
        {
            if (id == fighter.Id) continue;
            Vector2 gap = other.Position - own.Position;
            if (MathF.Abs(gap.X) < ArenaFilmClearAcross && gap.Y > -4f && gap.Y < ArenaFilmClearInFront)
                return $"{id} ({gap.X:0} across, {gap.Y:0} in front)";
        }
        return null;
    }

    /// <summary>Schedules a screenshot for a fight moment, once per bout.</summary>
    private void Due(string moment, float atMs, string shot)
    {
        if (_arenaTaken.Add(moment)) _arenaDue.Add((atMs, shot));
    }

    /// <summary>The last part of a prefix, for a recording name: "boss/thornmother" gives "thornmother".</summary>
    private static string Short(string prefix) => prefix[(prefix.LastIndexOf('/') + 1)..];
}

/// <summary>The proof run's Trainers stage: a trainer's screen, learning a class, its trial if it has one, and switching to it on the Classes page.</summary>
public partial class ExploreScreen
{
    /// <summary>The class learned in the Trainers bout, to switch to on the Classes page.</summary>
    private ClassId? _arenaLearned;

    /// <summary>Before any trial: the trainer's screen, learning the class there, and (if there's no trial) the Classes page.</summary>
    /// <param name="plan">The bout.</param>
    /// <param name="at">Frames since the room settled.</param>
    private string ArenaTrainer(ArenaPlan plan, int at)
    {
        int settle = ProofScreenSettles;
        if (at == 1)
        {
            _game.Gold = Math.Max(_game.Gold, 600);
            OpenClasses(Rules.TrainerCatalog.Get(plan.Trainer));
        }
        if (at == settle) return plan.Prefix + "-trainer.png";
        if (at == settle + 1 && Top<ClassTrainerScreen>() is ClassTrainerScreen screen)
        {
            _arenaLearned = screen.Picked;
            screen.ProofAct();
        }
        if (at == settle * 2) return InCombat ? null : plan.Prefix + "-learned.png";
        if (at == settle * 2 + 1) Top<ClassTrainerScreen>()?.ExitScreen();
        return at > settle * 2 + 1 ? ArenaClassesPage(plan, at - settle * 2 - 1) : null;
    }

    /// <summary>After the trial: the follow-up line, then the Classes page.</summary>
    private string ArenaAfterTrial(ArenaPlan plan, int at)
    {
        if (at == 40) return plan.Prefix + "-after.png";
        if (at == 41)
        {
            foreach (StateManagement.GameScreen screen in ScreenManager.GetScreens())
                if (screen is DialogueScreen) screen.ExitScreen();
            _talking = false;
        }
        return at > 41 ? ArenaClassesPage(plan, at - 41) : null;
    }

    /// <summary>The Classes page (K) on the learned class, switching to it, and the room after with the class weapon in hand.</summary>
    private string ArenaClassesPage(ArenaPlan plan, int at)
    {
        int settle = ProofScreenSettles;
        if (at == 10) OpenClasses(null);
        if (at == 10 + settle && Top<ClassTrainerScreen>() is ClassTrainerScreen page && _arenaLearned is ClassId learned)
        {
            page.ProofPick(learned);
            return plan.Prefix + "-classes.png";
        }
        if (at == 11 + settle) Top<ClassTrainerScreen>()?.ProofAct();
        if (at == 10 + settle * 2) return plan.Prefix + "-switched.png";
        if (at == 11 + settle * 2) Top<ClassTrainerScreen>()?.ExitScreen();
        if (at == 40 + settle * 2)
        {
            ProofNote($"{plan.Prefix}: {LeaderMember().Name} is a {Rules.ClassCatalog.Get(LeaderMember().Class).Name} at rank {LeaderMember().Rank}, holding {LeaderMember().WornIn(EquipmentSlot.MainHand)?.Name ?? "nothing"}.");
            ArenaDone = true;
            return plan.Prefix + "-room.png";
        }
        return null;
    }

    private PartyMember LeaderMember() => _game.LeaderMember;

    /// <summary>The topmost open screen of a type, or null.</summary>
    private T Top<T>() where T : StateManagement.GameScreen
    {
        T found = null;
        foreach (StateManagement.GameScreen screen in ScreenManager.GetScreens())
            if (screen is T each && !each.IsExiting) found = each;
        return found;
    }
}
