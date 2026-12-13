using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Dialogue;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Proof run beats: a zone visit written as a sequence of steps (walk into this, talk to them, read
/// through picking these answers, leave that way) instead of on a timer, plus helpers that find what
/// a beat names in the zone.
/// </summary>
/// <remarks>
/// <para>
/// Visits are mostly conversations, walks and room changes, and how long each takes depends on the
/// lines, choices and fades. So each visit is a queue of beats, each finishing when what it waits for
/// has happened. Everything still goes through the player's code: triggers and exits fire through the
/// same check as walking into them, talking and using go through E's code (or the same call E would
/// make if something closer would take the E), walking uses the movement key code, and the mouse is the
/// fake one the screen reads like the real one.
/// </para>
/// <para>
/// NPCs, triggers, doors, exits, objects and spawns are found by their zone file ids, so moving one
/// doesn't break the run. Helpers work across the zone: if a beat names something in another room, it
/// changes room first with the normal fade and waits. The run places you in a trigger or exit at the
/// first clear spot from your side (so a prop inside doesn't block it), beside an NPC to talk, at a
/// door's base to go through, and in range of an object to use it.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Max frames a zone visit runs before the run gives up and moves on: a bit under two minutes, well past the longest. Every visit normally ends sooner by leaving the zone.</summary>
    internal const int ProofVisitEnd = Settled + 6000;

    /// <summary>Frames in a row with no conversation or dice before a reading beat counts it as over. Long enough for a scene that starts right after another to begin.</summary>
    private const int ProofQuietFrames = 40;

    /// <summary>Search step for finding a clear spot in an area, in art pixels.</summary>
    private const float FootholdStep = 2f;

    /// <summary>How far to the side of an NPC you stand to talk, in art pixels: well inside TalkReach and clear of their feet.</summary>
    private const float TalkSide = 12f;

    /// <summary>Spots to try around an object's base for using it, front first, in art pixels.</summary>
    private static readonly Vector2[] UseOffsets = { new(0f, 8f), new(-14f, 4f), new(14f, 4f), new(0f, 14f), new(-18f, 10f), new(18f, 10f) };

    /// <summary>Frames a walking beat can make no progress before it stops.</summary>
    private const int ProofStuckFrames = 20;

    /// <summary>Frames a waiting beat waits before giving up and letting the run continue.</summary>
    private const int ProofWaitFrames = 600;

    /// <summary>Hold marker for a reading beat meaning the first question, dice in the air, or dice landing, instead of someone's line.</summary>
    private const string Asked = "?";
    private const string Thrown = "~";
    private const string Rolled = "#";

    /// <summary>A beat's result for a frame: whether it's finished, and the screenshot to take, if any.</summary>
    private readonly record struct ProofTick(bool Done, string Shot = null);

    /// <summary>One beat of a visit, called once per frame until it's done.</summary>
    private delegate ProofTick ProofBeat();

    /// <summary>Remaining beats for this visit, built the first frame they're needed.</summary>
    private Queue<ProofBeat> _proofBeats;

    /// <summary>Beats done this visit, so a lost fight can resume the visit after reloading instead of restarting it in the wrong room.</summary>
    internal static int ProofBeatsDone;

    /// <summary>Beats the next visit skips as done. Set when a lost fight's save loads, used when the visit's beats are built.</summary>
    internal static int ProofResumeAt;

    /// <summary>Whether the run is holding Alt.</summary>
    private bool _proofAlt;

    /// <summary>Plays a visit's beats in order, one frame at a time.</summary>
    /// <param name="frame">Drawn frame number within the visit.</param>
    /// <param name="beats">Builds the visit's beats the first time they're needed.</param>
    /// <returns>The file to write the frame to, or null.</returns>
    private string Beats(int frame, Func<IEnumerable<ProofBeat>> beats)
    {
        if (frame < Settled) return null;

        if (_proofBeats is null)
        {
            _proofBeats = new Queue<ProofBeat>(beats());
            ProofBeatsDone = 0;

            // Back from a lost fight: earlier beats already happened and the save is from just before the
            // fight, so skip ahead to the beat that was playing.
            for (; ProofResumeAt > 0 && _proofBeats.Count > 0; ProofResumeAt--, ProofBeatsDone++) _proofBeats.Dequeue();
            ProofResumeAt = 0;
        }

        while (_proofBeats.Count > 0)
        {
            ProofTick tick = _proofBeats.Peek()();
            if (tick.Done)
            {
                _proofBeats.Dequeue();
                ProofBeatsDone++;
            }
            if (tick.Shot is not null) return tick.Shot;
            if (!tick.Done) return null;
        }
        return null;
    }

    /// <summary>Takes a screenshot as is.</summary>
    private static ProofBeat Shot(string name) => () => new ProofTick(true, name);

    /// <summary>Runs an action once.</summary>
    private static ProofBeat Do(Action action) => () =>
    {
        action();
        return new ProofTick(true);
    };

    /// <summary>Waits some frames.</summary>
    private static ProofBeat Wait(int frames)
    {
        int left = frames;
        return () => new ProofTick(--left <= 0);
    }

    /// <summary>Ends this frame's beats; the next beat runs next frame. Done beats otherwise all run in one frame.</summary>
    private static ProofBeat NextFrame() => Wait(2);

    /// <summary>Waits until a condition is true, or ProofWaitFrames, whichever comes first.</summary>
    private static ProofBeat WaitFor(Func<bool> condition)
    {
        int left = ProofWaitFrames;
        return () => new ProofTick(condition() || --left <= 0);
    }

    /// <summary>Sets the answers for the next questions, in order. Any question after those gets its first option.</summary>
    private ProofBeat Answer(params int[] choices) => Do(() => ProofChoices(choices));

    /// <summary>Reads through any conversations to the end, answering with the set choices, and holding on each named speaker's first line for a screenshot.</summary>
    /// <param name="holds">Who to hold on (a speaker id, Asked for the first question, Thrown for dice in the air, Rolled for dice landing) and the screenshot to take.</param>
    private ProofBeat Read(params (string Speaker, string Shot)[] holds) => ReadUntil(() => true, holds);

    /// <summary>Like Read, but only finishes once a condition is also true. For a scene with a fight in the middle, or one that only ends by leaving.</summary>
    /// <param name="over">Condition that must also be true, besides nothing being open.</param>
    /// <param name="holds">Who to hold on, as for Read.</param>
    private ProofBeat ReadUntil(Func<bool> over, params (string Speaker, string Shot)[] holds)
    {
        int quiet = 0;
        return () =>
        {
            DialogueScreen talk = ProofDialogue();
            DiceRollOverlay dice = ProofDice();
            if (talk is null && dice is null)
                return new ProofTick(++quiet >= ProofQuietFrames && over());

            quiet = 0;
            _proofMove = Vector2.Zero;
            foreach ((string speaker, string shot) in holds)
            {
                if (speaker == Thrown)
                {
                    if (dice is not null && dice.ProofThrown && ProofOnce(shot)) return new ProofTick(false, shot);
                    continue;
                }
                if (speaker == Rolled)
                {
                    if (dice is not null && dice.ProofLanded && ProofOnce(shot)) return new ProofTick(false, shot);
                    continue;
                }
                if (talk is null) continue;

                // Once a hold starts it goes on to its screenshot whatever the line becomes: finishing a
                // question line turns it into the question, and nothing advances while a hold is waiting.
                if (speaker == Asked)
                {
                    if (_proofHolding is null && talk.ProofAsking && ProofOnce(shot)) return new ProofTick(false, shot);
                    continue;
                }

                bool says = _proofHolding == shot || talk.ProofLine is DialogueNode line && line.Speaker == speaker;
                if (says && ProofHold(talk, shot)) return new ProofTick(false, shot);
            }

            ProofTalk();
            return new ProofTick(false);
        };
    }

    /// <summary>Stops walking wherever the party is.</summary>
    private ProofBeat Stop() => Do(() => _proofMove = Vector2.Zero);

    /// <summary>Walks along the room with the movement keys (left if negative), stopping at the distance, at an obstacle, or when a conversation starts.</summary>
    /// <param name="dx">Distance, in art pixels.</param>
    private ProofBeat Walk(float dx)
    {
        float? from = null;
        float best = 0f;
        int stuck = 0;
        return () =>
        {
            from ??= Leader.Position.X;
            float gone = MathF.Abs(Leader.Position.X - from.Value);
            stuck = gone > best + 0.01f ? 0 : stuck + 1;
            best = MathF.Max(best, gone);

            bool done = gone >= MathF.Abs(dx) || stuck > ProofStuckFrames || ProofDialogue() is not null || _roomChange is not null;
            _proofMove = done ? Vector2.Zero : new Vector2(MathF.Sign(dx), 0f);
            return new ProofTick(done);
        };
    }

    /// <summary>Holds or releases Alt.</summary>
    private ProofBeat ShowAll(bool on) => Do(() => _proofAlt = on);

    /// <summary>Changes room if the id is in another room of the zone, and waits for the new room.</summary>
    /// <param name="id">Any NPC, trigger, door, exit, object or spawn in the zone. Anyone the zone doesn't place (a camper) is assumed to be in this room.</param>
    private IEnumerable<ProofBeat> To(string id)
    {
        if (RoomOf(id) is string room) yield return InRoom(room);
    }

    /// <summary>Changes to a zone room, arriving at its first spawn, unless you're already in it; then waits for the fade.</summary>
    private ProofBeat InRoom(string room)
    {
        bool asked = false;
        int left = ProofWaitFrames;
        return () =>
        {
            if (!asked && _room.Id != room && _roomChange is null)
            {
                ChangeRoom(room, ArrivalIn(_zone.Room(room)));
                asked = true;
            }
            return new ProofTick(_room.Id == room && _roomChange is null && _roomFade <= 0f || --left <= 0);
        };
    }

    /// <summary>Which zone room an id is in, or null if the zone file doesn't place it.</summary>
    private string RoomOf(string id)
    {
        foreach (RoomDefinition room in _zone.Rooms)
        {
            if (room.Spawns.ContainsKey(id)) return room.Id;
            foreach (MapNpc npc in room.Npcs) if (npc.Id == id) return room.Id;
            foreach (MapTrigger trigger in room.Triggers) if (trigger.Id == id) return room.Id;
            foreach (MapInteractable thing in room.Things) if (thing.Id == id) return room.Id;
            foreach (RoomExit exit in room.Exits) if (exit.Id == id) return room.Id;
            foreach (RoomDoor door in room.Doors) if (door.Id == id) return room.Id;
        }
        return null;
    }

    /// <summary>Goes to a zone spawn: its room, then onto it, facing its direction.</summary>
    private IEnumerable<ProofBeat> GoToSpawn(string spawn)
    {
        foreach (ProofBeat beat in To(spawn)) yield return beat;
        yield return Do(() =>
        {
            MapSpawn at = _room.Spawns[spawn];
            ProofPlace(at.Feet, at.Facing);
        });
    }

    /// <summary>Walks up to an NPC and talks to them: beside them, facing them, then E.</summary>
    /// <param name="id">Their zone file id, or origin id if they're a camper.</param>
    private IEnumerable<ProofBeat> TalkTo(string id)
    {
        foreach (ProofBeat beat in To(id)) yield return beat;
        yield return Do(() =>
        {
            Vector2 feet = ProofNpc(id).Walker.Position;
            Vector2 spot = _walk.Fits(feet - new Vector2(TalkSide, 0f)) ? feet - new Vector2(TalkSide, 0f) : feet + new Vector2(TalkSide, 0f);
            ProofPlace(spot, spot.X < feet.X ? Direction.Right : Direction.Left);
        });
        yield return Wait(2);
        yield return Do(() =>
        {
            Npc npc = ProofNpc(id);
            if (_nearNpc == npc) ProofUse();
            else
            {
                Halt();
                Talk(npc);
            }
        });
    }

    /// <summary>Walks up to a party member and talks to them: beside them, facing them, then E.</summary>
    /// <param name="id">Their origin id.</param>
    private IEnumerable<ProofBeat> TalkToFollower(string id)
    {
        yield return Do(() =>
        {
            Vector2 feet = _walkers[_game.Party.FindIndex(member => member.Id == id)].Position;
            Vector2 spot = _walk.Fits(feet - new Vector2(TalkSide, 0f)) ? feet - new Vector2(TalkSide, 0f) : feet + new Vector2(TalkSide, 0f);
            ProofPlaceAlone(spot, spot.X < feet.X ? Direction.Right : Direction.Left);
        });
        yield return Wait(2);
        yield return Do(() =>
        {
            int index = _game.Party.FindIndex(member => member.Id == id);
            if (_nearMember == index) ProofUse();
            else
            {
                Halt();
                TalkToMember(index);
            }
        });
    }

    /// <summary>Steps into a trigger from your side, the way walking would. Being in it fires it next frame. Arriving in a room already inside it (on a spawn) counts as having walked out first.</summary>
    /// <param name="id">The trigger's zone file id.</param>
    private IEnumerable<ProofBeat> Into(string id)
    {
        foreach (ProofBeat beat in To(id)) yield return beat;
        yield return Do(() =>
        {
            _inside.Remove(id);
            StandIn(Trigger(id).Area);
        });
    }

    /// <summary>Leaves the room by an exit or door: stands in the exit strip (taken next frame), or at the door's base and presses E. Then waits for the new room if it's in this zone. A locked door just says why.</summary>
    /// <param name="id">The exit's or door's zone file id.</param>
    private IEnumerable<ProofBeat> Out(string id)
    {
        foreach (ProofBeat beat in To(id)) yield return beat;
        if (DoorInZone(id))
        {
            foreach (ProofBeat beat in AtDoor(id)) yield return beat;
            yield return Wait(2);
            yield return Do(() =>
            {
                RoomDoor door = FindDoor(id);
                if (_nearDoor == door) ProofUse();
                else UseDoor(door);
            });
        }
        else
        {
            yield return Do(() =>
            {
                _inside.Remove(id);
                StandIn(ExitArea(FindExit(id)));
            });
            yield return Wait(2);
        }
        yield return WaitFor(() => IsExiting || _roomChange is null && _roomFade <= 0f);
    }

    /// <summary>Whether an id is a door in any room of the zone, not an exit. Checked while building beats, before any room change.</summary>
    private bool DoorInZone(string id)
    {
        foreach (RoomDefinition room in _zone.Rooms)
            foreach (RoomDoor door in room.Doors)
                if (door.Id == id) return true;
        return false;
    }

    /// <summary>Stands at a door's base facing it, without going through.</summary>
    /// <param name="id">The door's zone file id.</param>
    private IEnumerable<ProofBeat> AtDoor(string id)
    {
        foreach (ProofBeat beat in To(id)) yield return beat;
        yield return Do(() =>
        {
            RoomDoor door = FindDoor(id);
            ProofPlace(DoorSpot(door), Leader.Position.X < door.Foot.X ? Direction.Right : Direction.Left);
        });
    }

    /// <summary>Walks up to an object and uses it: in range, facing it, then E.</summary>
    /// <param name="id">The object's zone file id.</param>
    private IEnumerable<ProofBeat> UseThing(string id)
    {
        foreach (ProofBeat beat in NextTo(id)) yield return beat;
        yield return Wait(2);
        yield return Do(() =>
        {
            MapInteractable thing = FindThing(id);
            if (_near == thing) ProofUse();
            else
            {
                Halt();
                Use(thing);
            }
        });
    }

    /// <summary>Stands in range of an object facing it, without using it: the first clear in-range spot around its base.</summary>
    /// <param name="id">The object's zone file id.</param>
    private IEnumerable<ProofBeat> NextTo(string id)
    {
        foreach (ProofBeat beat in To(id)) yield return beat;
        yield return Do(() =>
        {
            MapInteractable thing = FindThing(id);
            Vector2 spot = UseSpot(thing) + UseOffsets[0];
            foreach (Vector2 offset in UseOffsets)
            {
                Vector2 tried = _walk.NearestOnFloor(UseSpot(thing) + offset);
                if (!_walk.Fits(tried) || Vector2.Distance(tried, thing.Foot) > thing.Reach - ReachMargin) continue;
                spot = tried;
                break;
            }
            ProofPlace(spot, spot.X <= thing.Foot.X ? Direction.Right : Direction.Left);
        });
    }

    /// <summary>Keeps the fake mouse on an NPC, door, exit chevrons or object in this room, by id.</summary>
    /// <param name="id">Its zone file id, or a camper's origin id.</param>
    private ProofBeat Hover(string id) => Do(() => ProofAimAt(PointOf(id)));

    /// <summary>Opens the zone map and waits for it to slide in.</summary>
    private IEnumerable<ProofBeat> ZoneMap()
    {
        yield return Do(() => OpenMap(null));
        yield return WaitFor(() => ProofMap() is not null);
        yield return Wait(ProofScreenComesIn);
    }

    /// <summary>Jumps to a room from the open zone map and waits for the fade.</summary>
    private IEnumerable<ProofBeat> Jump(string room)
    {
        yield return Do(() => ProofMap().ProofJump(room));
        yield return InRoom(room);
    }

    /// <summary>Closes the open zone map.</summary>
    private ProofBeat CloseMap() => Do(() => ProofMap()?.ExitScreen());

    /// <summary>Walks to a waypoint in the zone, uses it, and fast travels from the world map it opens.</summary>
    /// <param name="waypoint">The waypoint's zone file id.</param>
    /// <param name="zone">The destination zone.</param>
    private IEnumerable<ProofBeat> TravelFrom(string waypoint, string zone)
    {
        foreach (ProofBeat beat in UseThing(waypoint)) yield return beat;
        yield return WaitFor(() => ProofMap() is not null);
        yield return Wait(ProofScreenComesIn);
        yield return Do(() => ProofMap().ProofTravel(zone));
    }

    /// <summary>Goes straight to a spawn in another zone. Used to skip walks that are just walking.</summary>
    private ProofBeat Teleport(string zone, string spawn) => Do(() => GoTo(zone, spawn));

    /// <summary>Places the party at the first clear spot in an area from your side, scanning a step at a time from the middle of the floor's depth outward. Falls back to the area's center on the floor if nothing is clear.</summary>
    private void StandIn(BoundingRectangle area)
    {
        bool fromLeft = Leader.Position.X <= area.X + area.Width / 2f;
        Vector2 spot = _walk.NearestOnFloor(new Vector2(area.X + area.Width / 2f, area.Y + area.Height / 2f));
        bool found = false;
        for (float into = FootholdStep; into < area.Width && !found; into += FootholdStep)
        {
            float x = fromLeft ? area.X + into : area.Right - into;
            float back = MathF.Max(area.Top, _room.BackEdgeAt(x)), front = MathF.Min(area.Bottom, _room.FrontEdgeAt(x));
            float middle = (back + front) / 2f;
            for (float off = 0f; off <= (front - back) / 2f && !found; off += FootholdStep)
            {
                foreach (float side in new[] { off, -off })
                {
                    var tried = new Vector2(x, middle + side);
                    if (!_walk.Fits(tried)) continue;
                    spot = tried;
                    found = true;
                    break;
                }
            }
        }

        ProofPlace(spot, fromLeft ? Direction.Right : Direction.Left);
        _proofMove = Vector2.Zero;
    }

    /// <summary>Where the fake mouse points for an id in this room: an NPC's chest, a door's center, an exit's chevrons, or the center of an object's sprite.</summary>
    private Vector2 PointOf(string id)
    {
        if (_npcs.Find(npc => npc.Definition.Id == id) is Npc npc) return npc.Walker.Position - new Vector2(0f, npc.Walker.Size.Y / 2f);
        if (FindDoor(id) is RoomDoor door) return new Vector2(door.Foot.X, door.Area.Y + door.Area.Height / 2f);
        if (FindThing(id) is MapInteractable thing) return thing.Foot - new Vector2(0f, ProofThingHeight);

        RoomExit exit = FindExit(id);
        return exit.Side switch
        {
            ExitSide.West => new Vector2(ProofChevronIn, _room.BackEdgeAt(ProofChevronIn) + ProofChevronUp),
            ExitSide.East => new Vector2(_room.Width - ProofChevronIn, _room.BackEdgeAt(_room.Width - ProofChevronIn) + ProofChevronUp),
            _ => new Vector2(exit.X, _room.BackEdgeAt(exit.X) - ProofChevronUp),
        };
    }

    /// <summary>Where the fake mouse points at exit chevrons: inset from the end, and onto (or for stairs, above) the back of the floor, in art pixels.</summary>
    private const float ProofChevronIn = 16f;
    private const float ProofChevronUp = 12f;

    /// <summary>How far up an object's sprite the fake mouse points, in art pixels.</summary>
    private const float ProofThingHeight = 10f;

    /// <summary>Frames a menu opened over the room gets to slide in before it's used or screenshotted.</summary>
    private const int ProofScreenComesIn = 24;

    /// <summary>A trigger in this room, by id.</summary>
    /// <exception cref="InvalidOperationException">If there isn't one, meaning a beat names a trigger the zone file doesn't have.</exception>
    private MapTrigger Trigger(string id) =>
        _room.Triggers.FirstOrDefault(trigger => trigger.Id == id) ?? throw Missing("trigger", id);

    /// <summary>An exit from this room, by id.</summary>
    private RoomExit FindExit(string id) =>
        _room.Exits.FirstOrDefault(exit => exit.Id == id) ?? throw Missing("way out", id);

    /// <summary>A door in this room by id, or null.</summary>
    private RoomDoor FindDoor(string id) => _room.Doors.FirstOrDefault(door => door.Id == id);

    /// <summary>An object in this room by id, or null.</summary>
    private MapInteractable FindThing(string id) => _room.Things.FirstOrDefault(thing => thing.Id == id);

    /// <summary>The error for a beat that names something that isn't where it should be.</summary>
    private InvalidOperationException Missing(string what, string id) =>
        new($"The proof run looked for the {what} {id} in {_zone.Id}/{_room.Id}, and it isn't there.");
}
