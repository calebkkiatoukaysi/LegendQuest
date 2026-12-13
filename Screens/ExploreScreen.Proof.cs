using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Dialogue;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The zone screen's part of the proof run: the voyage, arriving at the harbour and the Red Gulls,
/// Questeria and the innkeeper's job, the road, fast travel both ways, the barrow, then quitting through
/// the pause menu. Act 1's later chapters are in ExploreScreen.ProofChapters, and the beat helpers in
/// ExploreScreen.ProofBeats.
/// </summary>
/// <remarks>
/// Each zone visit is its own stage, and each is a queue of beats. Movement goes through the same code
/// as the keyboard (ReadMovement), using and talking through the same code as E, Alt through the same
/// flag, and the mouse is a fake one in InputState that the screen reads like the real one. So the
/// screenshots really test the floor, paths, triggers, doors, exits, room changes and rules. I only
/// teleport between scenes to keep the run short, like the lobby's schedule in The Black Box. Act 1's
/// title card after landing is screenshotted on its own clock.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Frames a zone gets to fade in before the first beat.</summary>
    private const int Settled = 50;

    /// <summary>How often the proof run presses through a conversation, and how long a line is held for its screenshot, in frames.</summary>
    private const int ProofReadEvery = 6;
    private const int ProofHoldFrames = 20;

    /// <summary>Choices left to make in this visit's conversations, the press timer, screenshots taken, the screenshot a line is held for, and how long it's been held.</summary>
    private readonly Queue<int> _proofChoices = new();
    private readonly HashSet<string> _proofShots = new();
    private int _proofTalkClock;
    private string _proofHolding;
    private int _proofHoldClock;

    /// <summary>A direction to walk instead of reading the keyboard, while the proof run is driving.</summary>
    private Vector2? _proofMove;

    /// <summary>A room point the fake mouse stays over regardless of the camera, and whether its button is down this frame.</summary>
    private Vector2? _proofAim;
    private bool _proofPress;

    /// <summary>Sets up this frame and returns a file name if this frame should be saved.</summary>
    /// <param name="frame">Drawn frame number, counted from the zone's first.</param>
    /// <param name="stage">The run stage, which says which visit to this zone it is.</param>
    /// <returns>The file to write the frame to, or null.</returns>
    internal string ProofStep(int frame, ProofStage stage)
    {
        // A click is the button down for one frame and up the next.
        if (_proofAim is Vector2 aim)
        {
            Vector2 screen = _camera.ToScreen(aim);
            ScreenManager.Input.ProofMouse(new Point((int)screen.X, (int)screen.Y), _proofPress);
        }
        _proofPress = false;

        // A fight takes over the run while it's on, whatever the stage.
        if (ProofInFight) return FightStep();

        return stage switch
        {
            ProofStage.Voyage => Beats(frame, VoyageBeats),
            ProofStage.Docks => Beats(frame, DocksBeats),
            ProofStage.Questeria => Beats(frame, QuesteriaBeats),
            ProofStage.Flagon => Beats(frame, FlagonBeats),
            ProofStage.QuesteriaOut => Beats(frame, () => Seq(Shot("questeria-outside.png"), Out("road"))),
            ProofStage.Road => Beats(frame, RoadBeats),
            ProofStage.QuesteriaAgain => Beats(frame, () => Seq(Shot("questeria-arrived.png"), TravelFrom("crystal", "road"))),
            ProofStage.Barrow => Beats(frame, BarrowBeats),
            _ => ChapterStep(frame, stage),
        };
    }

    /// <summary>The deck at night with the red "!" at the bow: walk up to it, then read through the Prologue voyage (answering MAYBE THIS ONE'S DIFFERENT, then I'LL BE RIGHT THERE), the sea-wraiths, the fight, and Questeria at dawn, until the voyage ends at the harbour.</summary>
    private IEnumerable<ProofBeat> VoyageBeats() => Seq(
        Shot("voyage.png"),
        // The party held in each combat pose, to check the parts' motion on the deck.
        Do(() => ProofPose(WalkerPose.WindUp)), Wait(ProofPoseFrames), Shot("rig-windup.png"),
        Do(() => ProofPose(WalkerPose.Strike)), Wait(ProofPoseFrames), Shot("rig-strike.png"),
        Do(() => ProofPose(WalkerPose.Cast)), Wait(ProofPoseFrames), Shot("rig-cast.png"),
        Do(() => ProofPose(WalkerPose.Hurt)), Wait(ProofPoseFrames), Shot("rig-hurt.png"),
        Do(() => ProofPose(WalkerPose.None)), Wait(ProofPoseFrames),
        Over(() => new InventoryScreen(_game, InventoryPage.Bag), "voyage-inventory.png"),
        Answer(1, 0),
        Walk(-ProofToTheBow),
        ReadUntil(() => false, (Asked, "voyage-choice.png"), ("lookout", "voyage-wraiths.png"), ("odelle", "voyage-dawn.png")));

    /// <summary>Frames a held pose settles before its screenshot.</summary>
    private const int ProofPoseFrames = 24;

    /// <summary>Puts the whole party in a pose and holds it. None releases it.</summary>
    private void ProofPose(WalkerPose pose)
    {
        foreach (WalkerSprite walker in _walkers)
        {
            if (pose == WalkerPose.None) walker.Release();
            else walker.Play(pose);
        }
    }

    /// <summary>Max walk distance along the deck to the bow's "!", in art pixels. The walk stops when the voyage starts.</summary>
    private const float ProofToTheBow = 160f;

    /// <summary>
    /// The harbour: landing on the quay and Act 1's card (on the card's own clock), then the red "!" over
    /// the Red Gulls, a rest (R) to heal from the sea-wraith fight like a player would, a walk east into
    /// them (talked down on the dice, Grell let off), the fight, Captain Hale, then on through the fish
    /// market and up into the city.
    /// </summary>
    private IEnumerable<ProofBeat> DocksBeats()
    {
        // The card screenshot is only a real beat while the card is up after landing. Loading the autosave
        // after a lost fight has no card, so it's a no-op beat instead and the beat count stays the same
        // (ProofResumeAt counts beats to resume).
        var beats = new List<object>();
        if (_arriving == Arriving.None)
        {
            for (int i = 0; i < ProofArrivalShots; i++) beats.Add(Do(() => { }));
        }
        else
        {
            beats.Add(ArrivalShot(Arriving.Card, 1.7f, "arrival-card.png"));
        }

        return Seq(
            Seq(beats.ToArray()),
            WaitFor(() => _arriving == Arriving.None),
            Answer(1, 0),
            Wait(30),
            Shot("docks-event.png"),
            Do(() => { if (AnyoneHurt()) StartResting(); }),
            WaitFor(() => !_resting),
            Walk(ProofIntoTheGulls),
            ReadUntil(() => _game.Flags.Contains(Act1Chapter1.DocksDone), (Thrown, "docks-throw.png"), (Rolled, "docks-check.png"), ("red-gull", "docks-gulls.png"), ("hale", "docks-hale.png")),
            Wait(40),
            Shot("docks.png"),
            Out("city"));
    }

    /// <summary>Number of landing screenshots the docks visit takes.</summary>
    private const int ProofArrivalShots = 1;

    /// <summary>Max walk distance east into the Red Gulls, in art pixels. The conversation stops it once you're in their trigger.</summary>
    private const float ProofIntoTheGulls = 120f;

    /// <summary>A landing screenshot once its part has run long enough, or right away if it's already past that part.</summary>
    /// <param name="part">The part of the arrival.</param>
    /// <param name="seconds">Time into that part, on its own clock.</param>
    /// <param name="shot">The screenshot.</param>
    private ProofBeat ArrivalShot(Arriving part, float seconds, string shot)
    {
        bool past() => _arriving == Arriving.None || _arriving > part || _arriving == part && _arrivalClock >= seconds;
        return () => past() ? new ProofTick(true, shot) : new ProofTick(false);
    }

    /// <summary>
    /// Questeria, room by room. The gate plaza: the Soul-Bound in the street and the label at the east end.
    /// The festival square: townsfolk a few seconds apart, the path around the fountain and clicking to walk
    /// it, the elder, an unreachable point above the floor, Tab and a card, the mouse on the city gate, Alt
    /// held, the stairs up to the Sunspire Steps and back, and the waypoint crystal. The Lantern Market: the
    /// camera following, Fennick and the quest board, walking alone, the Flagon's badge with its "!", the
    /// zone map and a jump back to the square, then in through the Gilded Flagon's door.
    /// </summary>
    private IEnumerable<ProofBeat> QuesteriaBeats() => Seq(
        Shot("questeria.png"),
        Walk(ProofIntoTheSoulBound),
        Read(("soulbound", "questeria-soulbound.png")),
        GoToSpawn("gate-plaza-east"),
        Wait(20),
        Shot("questeria-edge-label.png"),
        Out("gate-plaza-east"),

        // The square, then the same view a few seconds later: the wanderers have moved.
        GoToSpawn("start"),
        Wait(30),
        Shot("questeria-plaza.png"),
        Wait(210),
        Shot("questeria-plaza-later.png"),

        // West of the fountain with the mouse just in front of it, clear of the wanderers: the path bends round
        // the fountain's end. The far end is behind a planter in the painting, so the walk's end would be hidden.
        // Click and walk it to the end.
        Do(() => ProofPlace(Fountain() - new Vector2(FountainRadii().X + ProofRoundTheFountain, 0f), Direction.Right)),
        Do(() => ProofAimAt(ClearOfPeople(Fountain() + new Vector2(0f, FountainRadii().Y + ProofInFrontOfTheFountain)))),
        Wait(25),
        WaitFor(() => _preview is not null),
        Shot("questeria-path.png"),
        Do(ProofClick),
        Wait(44),
        Shot("questeria-click-walk.png"),
        WalkedThere(),
        Wait(ProofStopFrames),
        Shot("questeria-path-end.png"),

        // A few steps from the carter, mouse on them, click: you walk up and they talk.
        Do(ProofLetGo),
        Do(() => ProofPlace(ProofNpc("carter").Walker.Position + ProofOffTheElder, Direction.Right)),
        Hover("carter"),
        Wait(24),
        Shot("questeria-hover-npc.png"),
        Do(ProofClick),
        WalkedThere(),
        Wait(ProofBarkFrames),
        Shot("questeria-talk.png"),

        // Mouse up over the painting where there's no door: no path.
        Do(() => ProofAimAt(NoWayFrom(Leader.Position))),
        Wait(15),
        Shot("questeria-no-way.png"),

        // Tab to the Soul-Bound; the camera eases over. Then clicking your card switches back.
        Do(ProofLetGo),
        Do(() => SelectLeader((_game.Leader + 1) % _walkers.Count)),
        Wait(24),
        Shot("questeria-switch.png"),
        ClickCard(0),
        Wait(22),
        Shot("questeria-card.png"),

        // Near the city gate with the mouse on it: outline, plaque and door cursor. Then Alt.
        Do(() => ProofPlace(FindDoor("road").Foot + ProofOffTheGate, Direction.Right)),
        Hover("road"),
        Wait(20),
        Shot("questeria-door-hover.png"),
        Do(ProofLetGo),
        ShowAll(true),
        Wait(20),
        Shot("questeria-alt.png"),
        ShowAll(false),

        // The stairs up: chevrons and label under the mouse, then a click walks up, and back down.
        Do(() => ProofPlace(new Vector2(FindExit("festival-square-up").X + ProofOffTheStair, Leader.Position.Y), Direction.Left)),
        Hover("festival-square-up"),
        Wait(20),
        Shot("questeria-stairs.png"),
        Do(ProofClick),
        WaitRoom("sunspire-steps"),
        Do(ProofLetGo),
        Wait(20),
        Out("sunspire-steps-down"),
        WaitRoom("festival-square"),

        // Next to the waypoint crystal, close enough for its name and E to show. Using it registers
        // it and opens the zone map's world view; then it's closed.
        NextTo("crystal"),
        Wait(23),
        Shot("questeria-waypoint.png"),
        UseThing("crystal"),
        WaitFor(() => ProofMap() is not null),
        Wait(ProofScreenComesIn),
        Shot("map-world-first.png"),
        CloseMap(),
        Wait(12),
        Out("festival-square-east"),

        // Along the market with the camera following; Fennick at the board, his lines, the Mirewood contract.
        Do(() => ProofPlace(ProofMarketFrom, Direction.Right)),
        Walk(ProofMarketWalk),
        Shot("questeria-market-scroll.png"),
        TalkTo("fennick"),
        Read(("fennick", "questeria-board.png")),
        Shot("questeria-task.png"),

        // Walking off alone along the market: the Soul-Bound pathfinds after you, partway, then all the way.
        Do(() => ProofPlaceAlone(Leader.Position + ProofAlone, Direction.Right)),
        Wait(98),
        Shot("questeria-catch-up.png"),
        WaitFor(() => Followers().TrueForAll(follower => !follower.IsWalking)),
        Wait(ProofStopFrames),
        Shot("questeria-caught-up.png"),

        // The Flagon's tankard badge with the innkeeper's "!"; the zone map, and a jump to the square.
        Do(() => ProofPlace(FindDoor("flagon").Foot + ProofOffTheFlagon, Direction.Left)),
        Wait(20),
        Shot("questeria-badges.png"),
        ZoneMap(),
        Shot("zone-map-questeria.png"),
        Jump("festival-square"),
        Wait(20),
        Shot("zone-map-jump.png"),

        // Then back to the market and in through the Gilded Flagon's door.
        Out("flagon"));

    /// <summary>Questeria visit distances in art pixels: max walk into the Soul-Bound's trigger, how far past the fountain's west end the path starts and in front of it it ends, the stair offset, the market walk's start and length, and the solo walk distance.</summary>
    private const float ProofIntoTheSoulBound = 80f;
    private const float ProofRoundTheFountain = 16f;
    private const float ProofInFrontOfTheFountain = 12f;
    private const float ProofOffTheStair = 50f;
    private const float ProofMarketWalk = 150f;
    private static readonly Vector2 ProofMarketFrom = new(300f, 192f);
    private static readonly Vector2 ProofAlone = new(220f, 0f);

    /// <summary>Frames after a walk ends before its screenshot, so the step settles, and after reaching someone before their line is up.</summary>
    private const int ProofStopFrames = 12;
    private const int ProofBarkFrames = 20;

    /// <summary>Waits for a click to land (the press reaches the screen two frames after ProofClick), then for the walk it starts, if any, to end.</summary>
    private IEnumerable<ProofBeat> WalkedThere()
    {
        yield return Wait(3);
        yield return WaitFor(() => _path is null);
    }

    /// <summary>
    /// A floor point near a spot for the fake mouse to show a path from: the first of a few tries around
    /// it that keeps ProofAimRoom away from every townsperson's figure, since wanderers move. If none do,
    /// the try with the most room.
    /// </summary>
    private Vector2 ClearOfPeople(Vector2 spot)
    {
        Vector2 best = spot;
        float most = -1f;
        foreach (Vector2 offset in ProofAimTries)
        {
            Vector2 tried = _walk.NearestOnFloor(spot + offset);
            if (MemberAt(tried) is not null || ThingAt(tried) is not null) continue;
            float room = float.MaxValue;
            foreach (Npc npc in _npcs)
            {
                BoundingRectangle figure = npc.Walker.Figure;
                float dx = MathF.Max(0f, MathF.Max(figure.Left - tried.X, tried.X - figure.Right));
                float dy = MathF.Max(0f, MathF.Max(figure.Top - tried.Y, tried.Y - figure.Bottom));
                room = MathF.Min(room, MathF.Sqrt(dx * dx + dy * dy));
            }
            if (room >= ProofAimRoom) return tried;
            if (room > most) (best, most) = (tried, room);
        }
        return best;
    }

    /// <summary>Tries around a spot for ClearOfPeople, nearest first, and the room it wants from anyone, in art pixels. They stay in front of the fountain, between the planters.</summary>
    private static readonly Vector2[] ProofAimTries =
    {
        Vector2.Zero, new(-8f, 0f), new(8f, 0f), new(0f, 6f), new(-8f, 6f), new(8f, 6f), new(-16f, 0f), new(-16f, 6f), new(16f, 6f),
    };
    private const float ProofAimRoom = 8f;

    /// <summary>Where you stand to point at the elder, the city gate and the Flagon's badge, relative to their feet, in art pixels.</summary>
    private static readonly Vector2 ProofOffTheElder = new(-40f, 6f);
    private static readonly Vector2 ProofOffTheGate = new(-60f, 40f);
    private static readonly Vector2 ProofOffTheFlagon = new(60f, 42f);

    /// <summary>Where the fake mouse goes for the no-path test: up over the painting, well off to one side, away from any door, exit, NPC or object.</summary>
    private Vector2 NoWayFrom(Vector2 you)
    {
        float x = MathF.Max(ProofNoWayIn, you.X - ProofNoWayAside);
        return new Vector2(x, _room.BackEdgeAt(x) - ProofNoWayUp);
    }

    /// <summary>No-path point offsets in art pixels: in from the room's end, to the side of you, and above the floor's back edge.</summary>
    private const float ProofNoWayIn = 60f;
    private const float ProofNoWayAside = 140f;
    private const float ProofNoWayUp = 60f;

    /// <summary>Center and radii of where the festival square's fountain used to be, in art pixels: open floor between the two planters now.</summary>
    private static Vector2 Fountain() => new(400f, 172.5f);
    private static Vector2 FountainRadii() => new(62.5f, 12.5f);

    /// <summary>Inside the Gilded Flagon: the tavern, taking the keeper's job, and back out the door.</summary>
    private IEnumerable<ProofBeat> FlagonBeats() => Seq(
        Shot("flagon.png"),
        TalkTo("innkeeper"),
        Read(("innkeeper", "flagon-innkeeper.png")),
        Out("door"));

    /// <summary>The old road: walk in, the farmland trigger, then at the fork the chest, the sign, the zone map, the waypoint and world map, and fast travel back to Questeria.</summary>
    private IEnumerable<ProofBeat> RoadBeats() => Seq(
        Shot("road.png"),
        Walk(ProofRoadWalk),
        Shot("road-walk.png"),
        Into("watched"),
        Wait(49),
        Shot("road-trigger.png"),
        NextTo("camp"),
        Wait(24),
        Shot("road-camp.png"),
        UseThing("camp"),
        Wait(19),
        Shot("road-chest.png"),
        UseThing("fork"),
        Wait(40),
        Shot("road-sign.png"),
        ZoneMap(),
        Shot("map-road.png"),
        CloseMap(),
        Wait(12),
        UseThing("stone"),
        WaitFor(() => ProofMap() is not null),
        Wait(ProofScreenComesIn),
        Shot("map-world-travel.png"),
        Do(() => ProofMap().ProofTravel("questeria")));

    /// <summary>Walk distance into the road, in art pixels: a bit over a second.</summary>
    private const float ProofRoadWalk = 37f;

    /// <summary>The barrow: the steps in from daylight, darkness further in, the cold, the hall, the locked tomb door, the stuck stone door, the lever and the door it opens, the side room chest, the zone map, a torch, pausing, then quitting to title.</summary>
    private IEnumerable<ProofBeat> BarrowBeats() => Seq(
        Shot("barrow.png"),
        Walk(ProofIntoTheDark),
        Shot("barrow-dark.png"),
        Into("cold"),
        Wait(30),
        Out("steps-east"),
        Wait(30),
        Shot("barrow-hall.png"),
        AtDoor("tomb"),
        Wait(18),
        Shot("barrow-door.png"),
        Out("tomb"),
        Wait(19),
        Shot("barrow-locked.png"),
        Out("side-shut"),
        Wait(18),
        Shot("barrow-gate-shut.png"),
        UseThing("side-lever"),
        Wait(20),
        Shot("barrow-lever.png"),

        // Back at the stone door, now open, once the line from trying it is gone. Then through to the chest.
        AtDoor("side"),
        Wait(40),
        Shot("barrow-gate-open.png"),
        Out("side"),
        Wait(20),
        UseThing("side-chest"),
        Wait(20),
        Shot("barrow-chest.png"),
        ZoneMap(),
        Shot("map-barrow.png"),
        CloseMap(),
        Wait(12),

        // Right under a torch, then pause and QUIT TO TITLE.
        Do(UnderATorch),
        Wait(22),
        Shot("barrow-torch.png"),
        Do(() => ScreenManager.AddScreen(new PauseMenuScreen())),
        Wait(20),
        Shot("explore-paused.png"),
        Do(() =>
        {
            foreach (GameScreen screen in ScreenManager.GetScreens())
                if (screen is PauseMenuScreen pause) pause.ProofQuitToTitle();
        }));

    /// <summary>Walk distance into the dark along the barrow's steps, in art pixels.</summary>
    private const float ProofIntoTheDark = 110f;

    /// <summary>Places you on the floor right under the room's first torch.</summary>
    private void UnderATorch()
    {
        PropSprite torch = _props.Find(prop => prop.Definition.Light is not null);
        // Placeholder torches are left out of rooms; with none, stay where you are.
        if (torch is null) return;
        ProofPlace(_walk.NearestOnFloor(new Vector2(torch.Foot.X, _room.BackEdgeAt(torch.Foot.X) + ProofUnderTheTorch)), Direction.Right);
    }

    /// <summary>How far onto the floor from the back edge you stand under a torch, in art pixels.</summary>
    private const float ProofUnderTheTorch = 10f;

    /// <summary>Flattens beats and beat lists into one ordered sequence.</summary>
    /// <param name="parts">Each a ProofBeat or a list of them.</param>
    private static IEnumerable<ProofBeat> Seq(params object[] parts)
    {
        foreach (object part in parts)
        {
            if (part is ProofBeat beat) yield return beat;
            else foreach (ProofBeat each in (IEnumerable<ProofBeat>)part) yield return each;
        }
    }

    /// <summary>Waits until a zone room is loaded and faded in, without requesting it. Used after walking into an exit.</summary>
    private ProofBeat WaitRoom(string room) => WaitFor(() => _room.Id == room && _roomChange is null && _roomFade <= 0f);

    /// <summary>Clicks a party card with the fake mouse: move, press, release, a frame apart so the screen reads each.</summary>
    private IEnumerable<ProofBeat> ClickCard(int index)
    {
        yield return Do(() => ScreenManager.Input.ProofMouse(ProofCard(index), false));
        yield return NextFrame();
        yield return Do(() => ScreenManager.Input.ProofMouse(ProofCard(index), true));
        yield return NextFrame();
        yield return Do(() => ScreenManager.Input.ProofMouse(ProofCard(index), false));
    }

    /// <summary>The choices to make, in order, at the next questions in this visit's conversations.</summary>
    private void ProofChoices(params int[] choices)
    {
        _proofChoices.Clear();
        foreach (int choice in choices) _proofChoices.Enqueue(choice);
    }

    /// <summary>Presses through the open conversation every few frames: finish the line, next line, the next queued choice at a question, and roll and close the dice.</summary>
    private void ProofTalk()
    {
        if (_proofHolding is not null || ++_proofTalkClock % ProofReadEvery != 0) return;

        if (ProofDice() is DiceRollOverlay dice)
        {
            dice.ProofPress();
            return;
        }

        if (ProofDialogue() is not DialogueScreen talk) return;
        if (talk.ProofAsking) talk.ProofChoose(_proofChoices.Count > 0 ? _proofChoices.Dequeue() : 0);
        else talk.ProofAdvance();
    }

    /// <summary>Returns true the first time a screenshot is asked for in this run, and marks it taken.</summary>
    private bool ProofOnce(string shot) => _proofShots.Add(shot);

    /// <summary>For a screenshot of a line: finishes typing it the first time, and says to take the screenshot a few frames later, once.</summary>
    private bool ProofHold(DialogueScreen talk, string shot)
    {
        if (_proofHolding != shot)
        {
            if (_proofShots.Contains(shot)) return false;
            _proofHolding = shot;
            _proofHoldClock = 0;
            talk.ProofFinishLine();
            return false;
        }

        if (++_proofHoldClock < ProofHoldFrames) return false;
        _proofHolding = null;
        return ProofOnce(shot);
    }

    /// <summary>The conversation open over this screen, or null.</summary>
    private DialogueScreen ProofDialogue()
    {
        foreach (GameScreen screen in ScreenManager.GetScreens())
            if (screen is DialogueScreen talk && !talk.IsExiting) return talk;
        return null;
    }

    /// <summary>The dice overlay open over this screen, or null.</summary>
    private DiceRollOverlay ProofDice()
    {
        foreach (GameScreen screen in ScreenManager.GetScreens())
            if (screen is DiceRollOverlay dice && !dice.IsExiting) return dice;
        return null;
    }

    /// <summary>An off-window mouse position, so nothing is under it.</summary>
    private static readonly Point OffScreen = new(-1, -1);

    /// <summary>Uses whatever is in range, same as E. Does nothing if nothing is, which the next screenshot will show.</summary>
    private void ProofUse() => UseNearest();

    /// <summary>Keeps the fake mouse over a room point from the next frame on.</summary>
    /// <param name="world">The point, in world pixels.</param>
    private void ProofAimAt(Vector2 world) => _proofAim = world;

    /// <summary>Clicks at the fake mouse: button down next frame, up the frame after.</summary>
    private void ProofClick() => _proofPress = true;

    /// <summary>Moves the fake mouse off the window.</summary>
    private void ProofLetGo()
    {
        _proofAim = null;
        ScreenManager.Input.ProofMouse(OffScreen, false);
    }

    /// <summary>A room NPC by zone file id (or origin id for campers).</summary>
    /// <exception cref="InvalidOperationException">If they aren't here, meaning a beat names someone the room doesn't have, or who isn't present with the current flags.</exception>
    private Npc ProofNpc(string id) => _npcs.Find(npc => npc.Definition.Id == id) ?? throw Missing("person", id);

    /// <summary>Center of a party card, on screen.</summary>
    private Point ProofCard(int index) => _strip.ProofCard(index);

    /// <summary>The zone map open over this screen, or null.</summary>
    private ZoneMapScreen ProofMap()
    {
        foreach (GameScreen screen in ScreenManager.GetScreens())
            if (screen is ZoneMapScreen map && !map.IsExiting) return map;
        return null;
    }

    /// <summary>Places you in the room facing a direction, with the camera snapped to you and the party behind you.</summary>
    /// <param name="feet">Position, in world pixels.</param>
    /// <param name="facing">Direction to face.</param>
    private void ProofPlace(Vector2 feet, Direction facing)
    {
        ProofPlaceAlone(feet, facing);
        GatherBehind(Followers());
        SeedTrail();
    }

    /// <summary>Places only you in the room, leaving the others to pathfind to you.</summary>
    /// <param name="feet">Position, in world pixels.</param>
    /// <param name="facing">Direction to face.</param>
    private void ProofPlaceAlone(Vector2 feet, Direction facing)
    {
        Halt();
        Leader.Position = feet;
        Leader.Facing = facing;
        _camera.SnapTo(Leader.Position);
    }
}
