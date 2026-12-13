using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.Dialogue;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// World interaction on the zone screen: using objects, talking to NPCs, triggers, room edge exits,
/// doors and stairs, toasts, the zone map and fast travel.
/// </summary>
/// <remarks>
/// WorldState makes the decisions and returns what happened. This part just plays the sound and shows
/// the line for each, like The Black Box's TableCues did for a round. An exit is an edge exit (the last
/// few pixels at either end of the floor), a stair (a strip at the back or front of the floor), or a door
/// (a box in the painting on the back of the floor, used with E or a click). Each leads to another room
/// in the zone (with a fade), a spawn in another zone (through the loading screen), or back out of a
/// building to where you went in. A locked one says why when you try it.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Gap above a sprite for its name and prompt, in screen pixels.</summary>
    private const float PromptGap = 6f;

    /// <summary>Talk range in art pixels, feet to feet. Wider NPCs can be talked to from further away (see ReachOf).</summary>
    private const float TalkReach = 28f;

    /// <summary>Height of a person's head above their feet, in art pixels, for text above it, when they aren't drawn from a painted sheet. Taller creature frames get more (see HeadOf).</summary>
    private const float HeadHeight = 44f;

    /// <summary>How opaque a texel has to be to count as the top of a painted figure, so its soft edge doesn't.</summary>
    private const int TopAlpha = 64;

    /// <summary>How tall each painted sheet's standing figure is above its feet, in texels, by sheet. Measured the first time it's asked for.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Texture2D, object> PaintedTops = new();

    /// <summary>Where a building exit goes when the save doesn't know where you came in.</summary>
    private const string QuesteriaZone = "questeria";

    /// <summary>Shown in the next room or zone if the autosave on the way couldn't be written.</summary>
    private const string AutosaveFailedLine = "The autosave couldn't be written";

    /// <summary>How far in front of a door, or in from a room's end, you're placed when coming back out of a building, in art pixels.</summary>
    private const float BackStep = 10f;

    /// <summary>How far from the back of the floor you can use a door, in art pixels: a quarter of the band.</summary>
    private const float DoorDepth = 16f;

    /// <summary>Stair strip size at the back or front of the floor: half-width either side of its base, and depth, in art pixels.</summary>
    private const float StairHalfWidth = 14f;
    private const float StairDepth = 10f;

    /// <summary>Prompt text for a door that opens, and one that's locked.</summary>
    private const string EnterPrompt = "ENTER";
    private const string LockedPrompt = "LOCKED";

    /// <summary>The key that talks to, uses or goes through whatever you're next to.</summary>
    private const string UseKey = "E";

    /// <summary>How far the name sits into the key cap's row under it, in screen pixels. The font has room above its letters.</summary>
    private const int PromptTuck = 4;

    /// <summary>How much of a figure, from the top of the head down, the prompt keeps off: about the head.</summary>
    private const float FaceShare = 0.3f;


    /// <summary>The prompt's key and action word as a hint row, by action word, so one isn't made every frame.</summary>
    private readonly Dictionary<string, KeyHint[]> _promptHints = new();

    private readonly InputAction _use = new(new[] { Buttons.A }, new[] { Keys.E, Keys.Space, Keys.Enter }, true);
    private readonly InputAction _openMap = new(new[] { Buttons.Y }, new[] { Keys.M }, true);

    private readonly WorldState _world;
    private readonly Toast _toast = new();

    /// <summary>Usable objects in the room, with their sprites.</summary>
    private readonly List<(MapInteractable Thing, PropSprite Sprite)> _things = new();
    private readonly List<(MapInteractable Thing, PropSprite Sprite)> _everyThing = new();

    /// <summary>Exits and triggers your feet are in, by id, so each only fires when you walk into it.</summary>
    private readonly HashSet<string> _inside = new();

    /// <summary>The nearest usable object, the nearest NPC in talk range, the door you're at, or the party slot of the nearest member with something to say. At most one is set.</summary>
    private MapInteractable _near;
    private Npc _nearNpc;
    private RoomDoor _nearDoor;
    private int? _nearMember;

    /// <summary>Fires any trigger you just walked into, then takes any exit you just walked into.</summary>
    /// <remarks>
    /// Only your feet count; the others follow you through. A trigger that only starts a banter doesn't
    /// fire while its banter can't play, so it's still there later.
    /// </remarks>
    private void CheckAreas()
    {
        BoundingRectangle feet = FeetAt(Leader.Position);

        foreach (MapTrigger trigger in _room.Triggers)
        {
            if (!trigger.Presence.Holds(_game.Flags) || !Entered(trigger.Id, trigger.Area, feet)) continue;

            bool barks = trigger.Bark is not null && !Used(trigger) && CanBark(trigger);
            if (trigger.OnlyBarks && !barks) continue;

            if (_world.Enter(trigger) is WorldEvent said) Cue(said);
            if (barks) Bark(trigger);
            Refresh();
        }

        foreach (RoomExit exit in _room.Exits)
        {
            if (!exit.Presence.Holds(_game.Flags) || !Entered(exit.Id, ExitArea(exit), feet)) continue;

            TakeExit(exit);
            return;
        }
    }

    /// <summary>The floor area that takes an exit: feet within EdgeReach of the floor's end (so the feet box is in a strip half its width narrower), or a stair strip at the back (up) or front (down).</summary>
    private BoundingRectangle ExitArea(RoomExit exit)
    {
        float edge = RoomExit.EdgeReach - RoomWalker.FeetSize.X / 2f;
        switch (exit.Side)
        {
            case ExitSide.West:
                return new BoundingRectangle(0f, 0f, edge, ZoneCatalog.RoomHeight);
            case ExitSide.East:
                return new BoundingRectangle(_room.Width - edge, 0f, edge, ZoneCatalog.RoomHeight);
            case ExitSide.Up:
                return new BoundingRectangle(exit.X - StairHalfWidth, _room.BackEdgeAt(exit.X) - StairDepth, StairHalfWidth * 2f, StairDepth * 2f);
            default:
                return new BoundingRectangle(exit.X - StairHalfWidth, _room.FrontEdgeAt(exit.X) - StairDepth, StairHalfWidth * 2f, StairDepth * 2f);
        }
    }

    /// <summary>Where you walk to take an exit: the middle of its strip, on the floor.</summary>
    private Vector2 ExitSpot(RoomExit exit)
    {
        BoundingRectangle area = ExitArea(exit);
        float x = area.X + area.Width / 2f;
        float y = exit.Side switch
        {
            ExitSide.Up => _room.BackEdgeAt(x) + StairDepth / 2f,
            ExitSide.Down => _room.FrontEdgeAt(x) - StairDepth / 2f,
            _ => Leader.Position.Y,
        };
        return _walk.NearestOnFloor(new Vector2(x, y));
    }

    /// <summary>Takes an exit: says why if it's locked, otherwise goes back out of the building, to another room, or to another zone, remembering a way back.</summary>
    private void TakeExit(RoomExit exit)
    {
        if (exit.LockedWhy is not null)
        {
            SayLocked(exit.LockedWhy);
            return;
        }

        if (exit.ToZone == RoomExit.Back)
        {
            GoBack();
            return;
        }

        if (exit.ToZone == _zone.Id)
        {
            ChangeRoom(exit.ToRoom, exit.ToSpawn);
            return;
        }

        float inward = exit.Side == ExitSide.East ? -BackStep : exit.Side == ExitSide.West ? BackStep : 0f;
        RememberWayBack(Leader.Position + new Vector2(inward, 0f));
        GoTo(exit.ToZone, exit.ToSpawn);
    }

    /// <summary>Goes through a door: says why if it's locked, otherwise goes back out, to another room, or to another zone, remembering a spot in front of it to come back to.</summary>
    private void UseDoor(RoomDoor door)
    {
        Halt();
        Leader.Face(door.Foot);
        if (door.LockedWhy is not null)
        {
            SayLocked(door.LockedWhy);
            return;
        }

        TutorialDone(TutorialCatalog.Enter);
        if (door.ToZone == RoomExit.Back)
        {
            GoBack();
            return;
        }

        if (door.ToZone == _zone.Id)
        {
            ChangeRoom(door.ToRoom, door.ToSpawn);
            return;
        }

        RememberWayBack(_walk.NearestOnFloor(door.Foot + new Vector2(0f, BackStep)));
        GoTo(door.ToZone, door.ToSpawn);
    }

    /// <summary>Shows why a door or exit is locked, with the locked door sound.</summary>
    private void SayLocked(string why)
    {
        _audio.Play(Sfx.DoorLocked);
        _toast.Show(why);
    }

    /// <summary>Saves where to come back out to when a building's exit goes back: this room, at a point.</summary>
    /// <param name="at">The point, in world pixels.</param>
    private void RememberWayBack(Vector2 at)
    {
        _game.BackZone = _zone.Id;
        _game.BackRoom = _room.Id;
        _game.BackX = at.X;
        _game.BackY = at.Y;
    }

    /// <summary>Leaves a building back where you came in, facing the same way. If the save doesn't know where, goes to Questeria's start.</summary>
    private void GoBack()
    {
        if (_game.BackZone is string zone && ZoneCatalog.Contains(zone) && ZoneCatalog.Get(zone).Room(_game.BackRoom ?? string.Empty) is RoomDefinition room)
        {
            Travel(zone, room.Id, new Vector2(_game.BackX, _game.BackY), Leader.Facing);
            return;
        }

        GoTo(QuesteriaZone, ZoneLoader.StartSpawn);
    }

    /// <summary>Whether the feet just entered an area: in it now but not last frame.</summary>
    /// <param name="id">The exit or trigger id, to track it.</param>
    /// <param name="area">Its rectangle.</param>
    /// <param name="feet">The feet box.</param>
    private bool Entered(string id, BoundingRectangle area, BoundingRectangle feet)
    {
        if (feet.CollidesWith(area)) return _inside.Add(id);

        _inside.Remove(id);
        return false;
    }

    /// <summary>Registers every exit and trigger your feet are already in, so arriving in one doesn't fire it. You have to walk out and back in.</summary>
    private void NoteWhereYouStand()
    {
        _inside.Clear();
        BoundingRectangle feet = FeetAt(Leader.Position);
        foreach (RoomExit exit in _room.Exits)
            if (feet.CollidesWith(ExitArea(exit))) _inside.Add(exit.Id);
        foreach (MapTrigger trigger in _room.Triggers)
            if (feet.CollidesWith(trigger.Area)) _inside.Add(trigger.Id);
    }

    /// <summary>Whether a one-time trigger has already fired. The save stores it as zone/id, same as WorldState.</summary>
    private bool Used(MapTrigger trigger) => trigger.Once && _game.Triggered.Contains(_zone.Id + "/" + trigger.Id);

    /// <summary>Finds whichever is nearest: a usable object with something left to do, an NPC in talk range, or the door you're at. If none, the nearest party member with something to say.</summary>
    /// <remarks>
    /// Measured from your feet to its base, so height doesn't matter. The party is always right next to
    /// you, so they only get E when nothing else is in range, or they'd keep stealing it from the chest
    /// you're standing at.
    /// </remarks>
    private void FindNearest()
    {
        _near = null;
        _nearNpc = null;
        _nearDoor = null;
        _nearMember = null;
        float best = float.MaxValue;

        foreach ((MapInteractable thing, _) in _things)
        {
            float distance = Vector2.Distance(Leader.Position, thing.Foot);
            if (distance > thing.Reach || distance >= best || !_world.CanUse(thing)) continue;

            _near = thing;
            best = distance;
        }

        foreach (Npc npc in _npcs)
        {
            float distance = Vector2.Distance(Leader.Position, TalkSpot(npc));
            if (distance > ReachOf(npc) || distance >= best) continue;

            _near = null;
            _nearNpc = npc;
            best = distance;
        }

        foreach (RoomDoor door in Doors())
        {
            float distance = Vector2.Distance(Leader.Position, door.Foot);
            if (!AtDoor(door, Leader.Position) || distance >= best) continue;

            _near = null;
            _nearNpc = null;
            _nearDoor = door;
            best = distance;
        }

        if (_near is not null || _nearNpc is not null || _nearDoor is not null) return;

        for (int i = 0; i < _walkers.Count; i++)
        {
            float distance = Vector2.Distance(Leader.Position, _walkers[i].Position);
            if (i == _game.Leader || distance > TalkReach || distance >= best || ScriptFor(_game.Party[i]) is null) continue;

            _nearMember = i;
            best = distance;
        }
    }

    /// <summary>The room's doors that are present. A door and its locked twin are never both present.</summary>
    private IEnumerable<RoomDoor> Doors()
    {
        foreach (RoomDoor door in _room.Doors)
            if (door.Presence.Holds(_game.Flags)) yield return door;
    }

    /// <summary>Whether feet are at a door: horizontally under its box, and near the back of the floor.</summary>
    private static bool AtDoor(RoomDoor door, Vector2 feet) =>
        feet.X >= door.Area.Left && feet.X <= door.Area.Right && feet.Y - door.Foot.Y <= DoorDepth;

    /// <summary>Where you stand to use a door: at its base, a bit onto the floor.</summary>
    private Vector2 DoorSpot(RoomDoor door) => _walk.NearestOnFloor(door.Foot + new Vector2(0f, DoorDepth / 2f));

    /// <summary>Talks to or uses whatever is nearest, like E.</summary>
    /// <returns>True if there was something.</returns>
    private bool UseNearest()
    {
        if (_nearNpc is Npc npc)
        {
            Halt();
            Talk(npc);
            return true;
        }

        if (_nearDoor is RoomDoor door)
        {
            UseDoor(door);
            return true;
        }

        if (_nearMember is int member)
        {
            Halt();
            TalkToMember(member);
            return true;
        }

        if (_near is null) return false;

        Halt();
        Use(_near);
        return true;
    }

    /// <summary>Talks to an NPC: you face each other, and it's their current conversation if they have one, or their line if not. A camper with no new conversation offers to join the party.</summary>
    private void Talk(Npc npc)
    {
        if (Hostile(npc))
        {
            Engage(npc);
            return;
        }
        TutorialDone(TutorialCatalog.Talk);
        Leader.Face(npc.Walker.Position);

        DialogueScript script = ScriptFor(npc);
        // A camper's repeat scene (no marker, like a lesson again) never runs out, so it gives way to the offer to join.
        if (_campers.Contains(npc) && script is { Marker: MarkerKind.None }) script = null;
        script ??= _campers.Contains(npc) ? CampOffer(npc.Definition.Id) : null;
        npc.TalkTo(Leader.Position, script is null);
        if (script is not null) Converse(script, null);
    }

    /// <summary>Talks to a party member you aren't controlling, if they have something to say: you face each other, they stop, and their conversation starts.</summary>
    /// <param name="index">Their party slot.</param>
    private void TalkToMember(int index)
    {
        if (ScriptFor(_game.Party[index]) is not DialogueScript script) return;

        TutorialDone(TutorialCatalog.Companion);
        WalkerSprite walker = _walkers[index];
        Leader.Face(walker.Position);
        walker.Face(Leader.Position);
        walker.IsWalking = false;
        Converse(script, null);
    }

    /// <summary>The conversation an NPC starts now: the zone's talk entry if it can start, otherwise their first one in DialogueCatalog that can. Null if neither.</summary>
    private DialogueScript ScriptFor(Npc npc)
    {
        if (DialogueCatalog.Get(npc.Definition.Talk) is DialogueScript talk && talk.CanStart(_game.Flags)) return talk;
        return DialogueCatalog.For(npc.Definition.Id, _game.Flags);
    }

    /// <summary>The conversation a party member starts now: their first one in DialogueCatalog (by origin id) that can start, or null.</summary>
    private DialogueScript ScriptFor(PartyMember member) => DialogueCatalog.For(member.Id, _game.Flags);

    /// <summary>Talk range for an NPC: TalkReach for a person, plus however much wider they are on each side, so a cart-sized beast can be talked to from beside it.</summary>
    private static float ReachOf(Npc npc) =>
        TalkReach + (npc.Walker.Shape.Footprint.X - WalkerShape.Person.Footprint.X) / 2f;

    /// <summary>Where you talk to an NPC from: their feet, or for someone on a ship, the back of the floor below them.</summary>
    private Vector2 TalkSpot(Npc npc) =>
        npc.Definition.Aboard is null ? npc.Walker.Position : new Vector2(npc.Walker.Position.X, _room.BackEdgeAt(npc.Walker.Position.X));

    /// <summary>
    /// Top of a sprite's head in world pixels. For someone drawn from a painted sheet it's the real
    /// top of their standing figure, so a child's prompt and name sit over a child. Otherwise
    /// HeadHeight above a person's feet, plus however much taller a creature's frame is, or for an
    /// imported sprite, scaled to its own height the same way.
    /// </summary>
    private static Vector2 HeadOf(WalkerSprite walker)
    {
        if (walker.People is PeopleSheet sheet) return walker.Position - new Vector2(0f, PaintedHeight(sheet) * PeopleArt.TexelSize);
        return walker.Position - new Vector2(0f, !walker.DrawsArt
            ? HeadHeight + walker.Shape.Feet.Y - WalkerShape.Person.Feet.Y
            : walker.Size.Y + HeadHeight - WalkerShape.Person.Figure.Y);
    }

    /// <summary>How tall a painted sheet's standing figure is above its feet, in texels: from its first frame's top row with any paint on it, without a weapon held up past the head.</summary>
    private static float PaintedHeight(PeopleSheet sheet)
    {
        Texture2D body = sheet.Bare ?? sheet.Texture;
        if (PaintedTops.TryGetValue(body, out object known)) return (float)known;

        var frame = new Rectangle(0, 0, Math.Min(sheet.Frame.X, body.Width), Math.Min(sheet.Frame.Y, body.Height));
        var pixels = new Color[frame.Width * frame.Height];
        body.GetData(0, frame, pixels, 0, pixels.Length);
        int first = Array.FindIndex(pixels, pixel => pixel.A >= TopAlpha);
        float tall = first < 0 ? sheet.Feet.Y : sheet.Feet.Y - first / frame.Width;
        PaintedTops.AddOrUpdate(body, tall);
        return tall;
    }

    /// <summary>Uses an object: turns you to face it, cues the result, and opens the zone map for travel if it was a waypoint.</summary>
    /// <param name="thing">The object.</param>
    private void Use(MapInteractable thing)
    {
        TutorialUsed(thing);
        Leader.IsWalking = false;
        Leader.Face(thing.Foot);

        bool travel = false;
        foreach (WorldEvent happened in _world.Use(thing))
        {
            Cue(happened);
            travel |= happened.Kind is WorldEventKind.WaypointFound or WorldEventKind.WaypointUsed;
        }

        Refresh();
        if (travel) OpenMap(thing);
    }

    /// <summary>Plays the sound for an event and shows its line.</summary>
    /// <remarks>Doors have no sound here. Refresh plays it when it sees a door move, since a lever across the room can move one too.</remarks>
    /// <param name="happened">The event.</param>
    private void Cue(WorldEvent happened)
    {
        Sfx? sound = happened.Kind switch
        {
            WorldEventKind.ChestOpened => Sfx.Chest,
            WorldEventKind.GoldTaken => Sfx.Pickup,
            WorldEventKind.DoorLocked or WorldEventKind.DoorStuck => Sfx.DoorLocked,
            WorldEventKind.LeverPulled => Sfx.Lever,
            WorldEventKind.WaypointFound => Sfx.Waypoint,
            WorldEventKind.ItemsTaken => Sfx.Pickup,
            _ => null,
        };

        if (happened.Kind == WorldEventKind.TriggerTalked)
        {
            Converse(DialogueCatalog.Get(happened.Text), null);
            return;
        }

        if (sound is Sfx play) _audio.Play(play);
        Announce(happened);
    }

    /// <summary>Syncs sprites and markers with the save after something is used or walked into. If a door moved, plays its sound and updates the paths.</summary>
    private void Refresh()
    {
        RefreshMarkers();
        if (!MatchSave()) return;

        _audio.Play(Sfx.Door);
        BuildNav();
        _previewFor = null;
    }

    /// <summary>Sets every sprite to match the save: open or shut, up or down.</summary>
    /// <returns>True if a door moved.</returns>
    private bool MatchSave()
    {
        bool doorMoved = false;

        foreach ((MapInteractable thing, PropSprite sprite) in _things)
        {
            int frame = _world.IsOpen(thing) ? 1 : 0;
            if (sprite.Frame == frame) continue;

            sprite.Frame = frame;
            doorMoved |= thing.Kind == InteractableKind.Door;
        }

        return doorMoved;
    }

    /// <summary>Opens the zone map over this screen.</summary>
    /// <param name="waypoint">The waypoint you're traveling from, or null to just look.</param>
    private void OpenMap(MapInteractable waypoint)
    {
        Halt();
        TutorialDone(TutorialCatalog.Map);

        var map = new ZoneMapScreen(_game, _zone.Id, _room.Id, travelling: waypoint is not null) { CanJump = !InCombat && !_talking };
        map.JumpTo += room => ChangeRoom(room, ArrivalIn(_zone.Room(room)));
        map.TravelTo += TravelTo;
        ScreenManager.AddScreen(map);
    }

    /// <summary>The spawn used when jumping to a room from the zone map: its first.</summary>
    private static string ArrivalIn(RoomDefinition room)
    {
        foreach (string spawn in room.Spawns.Keys) return spawn;
        throw new InvalidOperationException($"Zones/{room.ZoneId}.txt: room {room.Id} has no spawn to jump to.");
    }

    /// <summary>Fast travels to a discovered zone waypoint: next to the stone, in its room.</summary>
    /// <param name="zone">The zone.</param>
    private void TravelTo(string zone)
    {
        foreach (RoomDefinition room in ZoneCatalog.Get(zone).Rooms)
        {
            foreach (MapInteractable thing in room.Things)
            {
                if (thing.Kind != InteractableKind.Waypoint || !_game.Waypoints.Contains(zone + "/" + thing.Id)) continue;
                Travel(zone, room.Id, thing.Beside, Leader.Facing);
                return;
            }
        }
    }

    /// <summary>Goes to a spawn in a zone. Another room in this zone swaps in with a fade; another zone is a new screen through the loading screen, autosaving on the way. An unknown spawn means the zone's start.</summary>
    /// <param name="zone">The zone id.</param>
    /// <param name="spawn">The spawn name.</param>
    private void GoTo(string zone, string spawn)
    {
        if (!ZoneCatalog.TryResolve(zone, spawn, out RoomDefinition room, out MapSpawn at))
        {
            spawn = ZoneLoader.StartSpawn;
            ZoneCatalog.TryResolve(zone, spawn, out room, out at);
        }

        if (zone == _zone.Id)
        {
            ChangeRoom(room.Id, spawn);
            return;
        }
        Travel(zone, room.Id, at.Feet, at.Facing);
    }

    /// <summary>Goes to another zone: moves the save there, writes the autosave, and hands over to the loading screen.</summary>
    /// <remarks>
    /// Everyone is put on the arrival spot, and the next zone spreads the others out behind you. The
    /// autosave is written before any fade, so it matches exactly what the next zone starts from. If it
    /// fails, the game carries on and the next zone shows a message.
    /// </remarks>
    /// <param name="zone">The zone.</param>
    /// <param name="room">The room you arrive in.</param>
    /// <param name="feet">Arrival position, in world pixels.</param>
    /// <param name="facing">Direction you face on arrival.</param>
    private void Travel(string zone, string room, Vector2 feet, Direction facing)
    {
        Halt();

        _game.ZoneId = zone;
        _game.RoomId = room;
        foreach (PartyMember member in _game.Party)
        {
            member.Feet = feet;
            member.Facing = facing;
        }

        var next = new ExploreScreen(_game);
        if (!SaveSystem.Write(SaveSystem.AutoSlot, _game)) next._toast.Show(AutosaveFailedLine);

        LoadingScreen.Load(ScreenManager, ZoneCatalog.Get(zone).Name.ToUpperInvariant(), next);
    }

    /// <summary>The prompt over whatever you're next to: its name, the action word for the E key, and the top-center point on screen.</summary>
    /// <remarks>Not shown over someone who's already saying something, since their line goes there.</remarks>
    /// <returns>The prompt, or null if there's nothing to prompt for.</returns>
    private (string Name, string Use, Vector2 Top)? Prompting()
    {
        if (_nearNpc is Npc npc)
        {
            if (npc.Line is not null || SayingBanter(npc.Walker)) return null;
            return (npc.Definition.Name.ToUpperInvariant(), Hostile(npc) ? FightPrompt : TalkPrompt, HeadOnScreen(npc.Walker));
        }

        if (_nearDoor is RoomDoor door)
        {
            var middle = new Vector2(door.Foot.X, door.Area.Y + door.Area.Height / 2f);
            return (door.Name.ToUpperInvariant(), door.LockedWhy is not null ? LockedPrompt : EnterPrompt, _camera.ToScreen(middle));
        }

        if (_nearMember is int member)
        {
            WalkerSprite walker = _walkers[member];
            if (SayingBanter(walker)) return null;
            return (_game.Party[member].Name.ToUpperInvariant(), TalkPrompt, HeadOnScreen(walker));
        }

        if (_near is not MapInteractable thing) return null;

        PropSprite sprite = null;
        foreach ((MapInteractable each, PropSprite drawn) in _things)
            if (each == thing) sprite = drawn;
        if (sprite is null) return null;
        return (thing.Name.ToUpperInvariant(), thing.Prompt, _camera.ToScreen(thing.Foot - new Vector2(0f, sprite.Size.Y)));
    }

    /// <summary>The action word for talking to someone.</summary>
    private const string TalkPrompt = "TALK";

    /// <summary>The action word next to a field foe. E starts the fight, same as clicking them.</summary>
    private const string FightPrompt = "FIGHT";

    /// <summary>The E key and an action word as a row of key hints.</summary>
    private KeyHint[] PromptHints(string use)
    {
        if (!_promptHints.TryGetValue(use, out KeyHint[] hints)) _promptHints[use] = hints = new[] { new KeyHint(use, UseKey) };
        return hints;
    }

    /// <summary>
    /// Screen area the prompt takes up, so everything else over the room avoids it: the name over the
    /// key cap and action word, just over what you're next to, kept on screen and off the party cards.
    /// If that would cover the face of someone in the party standing in front of it, it goes just over
    /// their head instead.
    /// </summary>
    /// <returns>The area, or null if there's no prompt.</returns>
    private Rectangle? PromptBox()
    {
        if (Prompting() is not { } prompt) return null;

        float width = MathF.Max(_detailFont.MeasureString(prompt.Name).X, _promptKey.Measure(PromptHints(prompt.Use)));
        float height = _detailFont.LineSpacing - PromptTuck + HintBar.Height;
        var box = _space.Sideways(new Rectangle((int)(prompt.Top.X - width / 2f), (int)(prompt.Top.Y - PromptGap - height), (int)MathF.Ceiling(width), (int)height));

        // Each move puts it over one more face, so it can't take more moves than there are of them.
        WalkerSprite own = _nearNpc is null && _nearDoor is null && _nearMember is int member ? _walkers[member] : null;
        for (int moves = 0; moves < _walkers.Count; moves++)
        {
            int above = int.MaxValue;
            foreach (WalkerSprite walker in _walkers)
            {
                if (walker == own || _hiddenWalkers.Contains(walker)) continue;
                Rectangle face = FaceOnScreen(walker);
                if (face.Intersects(box)) above = Math.Min(above, face.Top);
            }
            if (above == int.MaxValue) break;
            box.Y = above - (int)PromptGap - box.Height;
        }
        return box;
    }

    /// <summary>The top part of a figure on screen, where the face is: FaceShare of its height, as wide as the figure.</summary>
    private Rectangle FaceOnScreen(WalkerSprite walker)
    {
        Vector2 head = _camera.ToScreen(HeadOf(walker)), feet = _camera.ToScreen(walker.Position);
        float wide = walker.Size.X * _camera.Zoom;
        return new Rectangle((int)(head.X - wide / 2f), (int)head.Y, (int)wide, (int)((feet.Y - head.Y) * FaceShare));
    }

    /// <summary>Where the prompt's key and action word go: centered along the bottom of its box.</summary>
    private static Vector2 PromptKeyAt(Rectangle box) => new(box.Center.X, box.Bottom - HintBar.Height);

    /// <summary>Draws the E key cap under the name of whatever you're next to, where LayOutOverheads put it. Goes in a point-sampled batch.</summary>
    private void DrawPromptCap(SpriteBatch spriteBatch, float alpha)
    {
        if (Prompting() is not { } prompt || _promptBox is not Rectangle box) return;
        _promptKey.DrawCaps(spriteBatch, PromptHints(prompt.Use), PromptKeyAt(box), alpha);
    }

    /// <summary>Draws the name of whatever you're next to above it, and the action word beside the key cap, outlined so they read over any room. Goes in a linear-sampled batch after DrawPromptCap.</summary>
    private void DrawPromptWords(SpriteBatch spriteBatch, float alpha)
    {
        if (Prompting() is not { } prompt || _promptBox is not Rectangle box) return;

        HudKit.Outlined(spriteBatch, _detailFont, prompt.Name, new Vector2(box.Center.X, box.Y), Palette.Bone * alpha, alpha, align: 0.5f, reach: HintOutline);
        _promptKey.DrawWords(spriteBatch, PromptHints(prompt.Use), PromptKeyAt(box), alpha);
    }
}
