using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The zone screen as a cutscene stage: runs stage cues on the room and its actors when a
/// CutsceneDirector asks.
/// </summary>
/// <remarks>
/// <para>
/// Actor ids are resolved by ICutsceneStage's rule, in this order: the party (party, both, you,
/// soulbound, or a companion's origin id), then room NPCs by id, then a group (everyone playing that
/// cast member plus numbered copies like guard-1, guard-2), then the same without a trailing s, so
/// royal-guards means every royal guard. Someone a cue places or echoes who isn't here but is in the
/// cast or creature list gets spawned, dressed from their Cast entry or creature sheet, and stays while
/// the room is loaded.
/// </para>
/// <para>
/// A spawn can be any of the zone's (found with ZoneCatalog.TryResolve); it's only a valid spot if it's
/// in this room, and actors face its direction unless the cue says otherwise. Other spots search for the
/// nearest floor point where feet fit: beside is party spacing to one side, before is a bit nearer, over
/// is a bit deeper, on is right where they stand, and crowd is the nearest free spot to you. Groups and
/// copies spread out around the spot. Walks use the mouse's pathfinding, walking through anyone in the
/// way; unreachable spots are teleported to. Everyone faces left or right. A clip plays the pose
/// LegacyClips gives it, held through the line; downed is held until a clip gets them up. Glow is the
/// glow texture drawn additively; echo is the actor at half opacity; tint fades the room tint to the
/// cue's; shake is a ScreenShake over everything; the sigil shows in the corner of the party cards.
/// Show and hide override the flags while the zone is loaded, for NPCs, objects and named props. A
/// travel-actor to another zone, or to a spawn in another room, can't happen mid-scene, so the party
/// goes when the conversation ends (like a Travel effect) and anyone else is removed for the rest of
/// the scene.
/// </para>
/// </remarks>
public partial class ExploreScreen : ICutsceneStage
{
    /// <summary>How close the camera must be to a camera cue's target to count as there, in world pixels.</summary>
    private const float CameraNear = 1f;

    /// <summary>How much nearer a "before" spot is, and deeper an "over" spot, in world pixels.</summary>
    private const float SpotDepth = 12f;

    /// <summary>How close to the target a walk with no full path will settle for, in world pixels.</summary>
    private const float WalkNear = 16f;

    /// <summary>Echo opacity: 50%, from build plan §5.3.</summary>
    private const float EchoOpacity = 0.5f;

    /// <summary>Glow settings: size relative to the sprite, min and max strength of its pulse, and pulse speed in radians per second.</summary>
    private const float GlowWidth = 2.6f;
    private const float GlowHeight = 1.5f;
    private const float GlowLeast = 0.45f;
    private const float GlowMost = 0.65f;
    private const float GlowRate = 3f;

    /// <summary>Actors walking because of a cue, their path, and the point they're heading to.</summary>
    private readonly Dictionary<WalkerSprite, (List<Vector2> Path, int Step)> _cueWalks = new();

    /// <summary>Actors holding a clip pose for their line, and actors held down until a clip gets them up.</summary>
    private readonly HashSet<WalkerSprite> _gestures = new();
    private readonly HashSet<WalkerSprite> _downed = new();

    /// <summary>Glowing actors and their color, and actors drawn as echoes.</summary>
    private readonly Dictionary<WalkerSprite, Color> _glows = new();
    private readonly HashSet<WalkerSprite> _echoes = new();

    /// <summary>Actors spawned by cues, and ones spawned by an echo, removed when the scene ends.</summary>
    private readonly List<Npc> _brought = new();
    private readonly List<Npc> _remembered = new();

    /// <summary>Show and hide overrides on the flags, by zone id, and party sprites hidden for the scene.</summary>
    private readonly HashSet<string> _cueShown = new();
    private readonly HashSet<string> _cueHidden = new();
    private readonly HashSet<WalkerSprite> _hiddenWalkers = new();

    /// <summary>Screen shake started by a shake cue.</summary>
    private readonly ScreenShake _cueShake = new();

    /// <summary>Where a camera cue sent the camera, or null to follow you as usual.</summary>
    private Vector2? _cueCamera;

    /// <summary>The room tint fade: from, to, progress and duration; plus the glow timer.</summary>
    private Color _tintFrom;
    private Color _tintTo;
    private float _tintClock;
    private float _tintLength;
    private float _glowClock;

    /// <summary>Whether the sigil is showing on the party cards for the scene.</summary>
    private bool _sigilUp;

    /// <summary>Whether a cue moved any party member, so the follow trail restarts from where they are afterwards.</summary>
    private bool _partyStaged;

    /// <summary>Where a travel-actor sent the party, as "zone spawn", applied when the conversation ends; or null.</summary>
    private string _cueTravel;

    /// <summary>The current room light color: its own tint, a tint cue's, or a blend between them.</summary>
    private Color WorldTint => Color.Lerp(_tintFrom, _tintTo, _tintLength <= 0f ? 1f : MathHelper.Clamp(_tintClock / _tintLength, 0f, 1f));

    /// <inheritdoc/>
    public IReadOnlyList<string> Actors(string id)
    {
        var keys = new List<string>();
        foreach ((string key, _, _) in Figures(id)) keys.Add(key);
        return keys;
    }

    /// <inheritdoc/>
    public bool TryGetSpawn(string name, out Vector2 at)
    {
        MapSpawn spawn = SpawnHere(name);
        at = spawn?.Feet ?? Vector2.Zero;
        return spawn is not null;
    }

    /// <inheritdoc/>
    public bool TryGetSpot(CueSpot spot, out Vector2 at)
    {
        at = Vector2.Zero;
        switch (spot.Kind)
        {
            case CueSpotKind.Spawn:
                return TryGetSpawn(spot.Name, out at);

            case CueSpotKind.Crowd:
                at = FreeNear(Leader.Position, _walkers.ConvertAll(walker => walker.Position));
                return true;

            case CueSpotKind.Beside:
                if (Figures(spot.Name) is not [var beside, ..]) return false;
                Vector2 by = beside.Walker.Position;
                foreach (float side in new[] { Spacing, -Spacing })
                {
                    if (!Standable(by + new Vector2(side, 0f))) continue;
                    at = by + new Vector2(side, 0f);
                    return true;
                }
                at = FreeNear(by, new List<Vector2> { by });
                return true;

            default:
                if (!TryGetFoot(spot.Name, out Vector2 foot)) return false;
                float ahead = spot.Kind switch { CueSpotKind.Before => SpotDepth, CueSpotKind.Over => -SpotDepth, _ => 0f };
                at = ahead == 0f ? foot : FreeNear(_walk.NearestOnFloor(foot + new Vector2(0f, ahead)), new List<Vector2>());
                return true;
        }
    }

    /// <inheritdoc/>
    public bool Place(string actor, CueSpot spot, CueFacing? facing, int copies)
    {
        if (copies > 0) return PlaceCopies(actor, spot, facing, copies);

        var figures = Figures(actor);
        if (figures.Count == 0 && Bring(actor, actor) is not null) figures = Figures(actor);
        if (figures.Count == 0 || !TryGetSpot(spot, out Vector2 at)) return false;

        Direction? way = facing is CueFacing turned ? Turned(turned)
            : spot.Kind == CueSpotKind.Spawn ? _room.Spawns[spot.Name].Facing
            : spot.Kind == CueSpotKind.Beside ? Figures(spot.Name)[0].Walker.Facing
            : null;
        List<Vector2> spots = Round(at, figures.Count);
        for (int i = 0; i < figures.Count; i++) Put(figures[i].Walker, spots[i], way);
        BuildNav();
        return true;
    }

    /// <inheritdoc/>
    public void Walk(string actor, Vector2 to)
    {
        var figures = Figures(actor);
        List<Vector2> spots = Round(to, figures.Count);
        for (int i = 0; i < figures.Count; i++)
        {
            WalkerSprite walker = figures[i].Walker;
            List<Vector2> path = _walk.FindPath(walker.Position, spots[i], 0f);
            if (path is not null && path[^1] != spots[i]) path.Add(spots[i]);
            path ??= _walk.FindPath(walker.Position, spots[i], WalkNear);

            if (path is null)
            {
                Put(walker, spots[i], null);
                continue;
            }
            _cueWalks[walker] = (path, 0);
            if (_walkers.Contains(walker)) _partyStaged = true;
        }
    }

    /// <inheritdoc/>
    public bool IsWalking(string key) => Figures(key) is [var figure, ..] && _cueWalks.ContainsKey(figure.Walker);

    /// <inheritdoc/>
    public void Face(string actor, CueFacing way)
    {
        foreach ((_, WalkerSprite walker, _) in Figures(actor)) walker.Facing = Turned(way);
    }

    /// <inheritdoc/>
    public void FaceToward(string actor, string other)
    {
        if (Figures(other) is not [var them, ..]) return;
        foreach ((_, WalkerSprite walker, _) in Figures(actor))
            if (walker != them.Walker) walker.Face(them.Walker.Position);
    }

    /// <inheritdoc/>
    public float Animate(string actor, string clip, string partner)
    {
        Vector2? toward = partner is not null && Figures(partner) is [var them, ..] ? them.Walker.Position : null;
        // Part-built sprites play the clip; sheet sprites use the closest pose.
        float played = 0f;
        foreach ((_, WalkerSprite walker, _) in Figures(actor))
        {
            if (!walker.PlaysClips) continue;
            _gestures.Remove(walker);
            _downed.Remove(walker);
            if (toward is Vector2 near && near != walker.Position) walker.Face(near);
            float seconds = walker.PlayClip(clip);
            if (seconds > 0f) _gestures.Add(walker);
            played = MathF.Max(played, MathF.Min(seconds, LegacyClips.Seconds));
        }
        if (!LegacyClips.TryGet(clip, out WalkerPose pose)) return played;

        foreach ((_, WalkerSprite walker, _) in Figures(actor))
        {
            if (walker.PlaysClips) continue;
            _gestures.Remove(walker);
            _downed.Remove(walker);
            if (pose == WalkerPose.None)
            {
                walker.Release();
                continue;
            }

            if (toward is Vector2 at && at != walker.Position) walker.Face(at);
            walker.Play(pose);
            if (pose == WalkerPose.Downed) _downed.Add(walker);
            else _gestures.Add(walker);
        }
        return pose == WalkerPose.None ? played : MathF.Max(played, LegacyClips.Seconds);
    }

    /// <inheritdoc/>
    public void EndGestures()
    {
        foreach (WalkerSprite walker in _gestures) walker.Release();
        _gestures.Clear();
    }

    /// <inheritdoc/>
    public void Glow(string actor, Color? colour)
    {
        foreach ((_, WalkerSprite walker, _) in Figures(actor))
        {
            if (colour is Color glow) _glows[walker] = glow;
            else _glows.Remove(walker);
        }
    }

    /// <inheritdoc/>
    public void Echo(string actor)
    {
        foreach ((_, WalkerSprite walker, Npc npc) in Figures(actor))
        {
            walker.Opacity = EchoOpacity;
            _echoes.Add(walker);
            if (npc is not null && _brought.Contains(npc) && !_remembered.Contains(npc)) _remembered.Add(npc);
        }
    }

    /// <inheritdoc/>
    public bool Show(string thing, Vector2? at)
    {
        if (OnMap(thing))
        {
            _cueHidden.Remove(thing);
            _cueShown.Add(thing);
            RefreshPresence();
        }
        else if (Figures(thing).Count == 0)
        {
            return false;
        }

        foreach ((_, WalkerSprite walker, _) in Figures(thing))
        {
            _hiddenWalkers.Remove(walker);
            if (at is Vector2 spot) Put(walker, spot, null);
        }
        return true;
    }

    /// <inheritdoc/>
    public bool Hide(string thing)
    {
        var figures = Figures(thing);
        if (OnMap(thing))
        {
            _cueShown.Remove(thing);
            _cueHidden.Add(thing);
            RefreshPresence();
            return true;
        }

        foreach ((_, WalkerSprite walker, Npc npc) in figures)
        {
            if (npc is null) _hiddenWalkers.Add(walker);
            else _cueHidden.Add(npc.Definition.Id);
        }
        RefreshPresence();
        return figures.Count > 0;
    }

    /// <inheritdoc/>
    public bool Swap(string actor, string look)
    {
        var figures = Figures(actor);
        foreach ((string key, WalkerSprite walker, Npc npc) in figures)
        {
            string castId = npc?.Definition.Cast ?? key;
            if (Cast.Get(castId)?.LookCalled(look) is not CharacterLook changed) return false;
            walker.Sheet = SheetFor(changed);
            walker.Art = ImportedArt.Get(look);
        }
        return figures.Count > 0;
    }

    /// <inheritdoc/>
    public void Tint(Color? colour, float seconds)
    {
        _tintFrom = WorldTint;
        _tintTo = colour ?? _room.Tint;
        _tintClock = 0f;
        _tintLength = seconds;
    }

    /// <inheritdoc/>
    public void Camera(Vector2 at) => _cueCamera = at;

    /// <inheritdoc/>
    public bool CameraMoving => _cueCamera is Vector2 at && !_camera.IsNear(at, CameraNear);

    /// <inheritdoc/>
    public void Shake(float strength) =>
        _cueShake.Kick(strength / StageDirection.MostShake, new Vector2(LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight) / 2f);

    /// <inheritdoc/>
    public void Sigil(SigilState state, bool oneFrame)
    {
        LoadCombat();
        _sigil.Mark(state, oneFrame);
        _sigilUp = true;
    }

    /// <inheritdoc/>
    public void TravelActor(string actor, string mapOrZone, string spawn)
    {
        if (mapOrZone == _zone.Id && SpawnHere(spawn) is not null)
        {
            Place(actor, CueSpot.At(spawn), null, 0);
            return;
        }

        if (actor is Origins.You or StageDirection.Party)
        {
            _cueTravel = mapOrZone + " " + spawn;
            _hiddenWalkers.UnionWith(_walkers);
            return;
        }
        Hide(actor);
    }

    /// <inheritdoc/>
    public void Advance(float seconds)
    {
        var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));
        _glowClock += seconds;
        _tintClock += seconds;
        _cueShake.Update(time);
        if (_sigilUp) _sigil.Update(time);
        if (_cueCamera is Vector2 look) _camera.Follow(look, time);

        bool moved = false;
        foreach (WalkerSprite walker in new List<WalkerSprite>(_cueWalks.Keys))
        {
            (List<Vector2> path, int step) = _cueWalks[walker];
            float left = WalkSpeed * seconds;
            while (step < path.Count && left > 0f)
            {
                Vector2 gap = path[step] - walker.Position;
                walker.Face(path[step]);
                if (gap.Length() <= left)
                {
                    walker.Position = path[step];
                    left -= gap.Length();
                    step++;
                }
                else
                {
                    walker.Position += Vector2.Normalize(gap) * left;
                    left = 0f;
                }
            }

            walker.IsWalking = step < path.Count;
            walker.Update(time);
            if (walker.IsWalking)
            {
                _cueWalks[walker] = (path, step);
                continue;
            }
            _cueWalks.Remove(walker);
            moved = true;
        }
        if (moved) BuildNav();
        KeepFiguresAlive(time);
    }

    /// <inheritdoc/>
    public void Finish()
    {
        foreach ((WalkerSprite walker, (List<Vector2> path, _)) in _cueWalks)
        {
            walker.Face(path[^1]);
            walker.Position = path[^1];
            walker.IsWalking = false;
        }
        if (_cueWalks.Count > 0) BuildNav();
        _cueWalks.Clear();

        if (_cueCamera is Vector2 look) _camera.SnapTo(look);
        _tintClock = _tintLength;
    }

    /// <inheritdoc/>
    public void Wrap()
    {
        Finish();
        foreach (WalkerSprite walker in _gestures) walker.Release();
        foreach (WalkerSprite walker in _downed) walker.Release();
        _gestures.Clear();
        _downed.Clear();
        _glows.Clear();

        foreach (WalkerSprite walker in _echoes) walker.Opacity = 1f;
        _echoes.Clear();
        foreach (Npc memory in _remembered)
        {
            _everyNpc.Remove(memory);
            _brought.Remove(memory);
        }
        _remembered.Clear();

        _hiddenWalkers.Clear();
        _cueCamera = null;
        _sigilUp = false;
        _sigil.Unmark();
        RefreshPresence();

        if (!_partyStaged) return;
        _partyStaged = false;
        SeedTrail();
    }

    /// <summary>Lets a shake or tint from a finished scene settle on the zone's own clock.</summary>
    private void SettleStage(GameTime gameTime)
    {
        _cueShake.Update(gameTime);
        _tintClock += (float)gameTime.ElapsedGameTime.TotalSeconds;
    }

    /// <summary>A zone spawn if it's in this room: a place a cue can put anyone.</summary>
    /// <param name="name">The spawn's name.</param>
    /// <returns>The spawn, or null if it doesn't exist or is in another room.</returns>
    private MapSpawn SpawnHere(string name) =>
        ZoneCatalog.TryResolve(_zone.Id, name, out RoomDefinition room, out MapSpawn spawn) && room == _room ? spawn : null;

    /// <summary>Whether an id exists in the room, present or not: a placed NPC, a cue-spawned actor, an object, or a named prop. These are what show and hide can override.</summary>
    private bool OnMap(string id) =>
        _everyNpc.Exists(npc => npc.Definition.Id == id) || _everyThing.Exists(each => each.Thing.Id == id) || _propIds.ContainsValue(id);

    /// <summary>Whether something in the room is present now: the show/hide override, otherwise the flags.</summary>
    private bool Present(string id, MapPresence presence) => !_cueHidden.Contains(id) && (_cueShown.Contains(id) || presence.Holds(_game.Flags));

    /// <summary>Everyone on stage an actor id refers to, each with a key, their sprite, and their Npc if they're a room NPC rather than party.</summary>
    private List<(string Key, WalkerSprite Walker, Npc Npc)> Figures(string id)
    {
        var found = new List<(string Key, WalkerSprite Walker, Npc Npc)>();
        if (id is null) return found;

        if (id == StageDirection.Party || id == StageDirection.Both)
        {
            for (int i = 0; i < _walkers.Count; i++)
                if (id == StageDirection.Party || _members[i].Id is Origins.You or Origins.SoulBound) found.Add((_members[i].Id, _walkers[i], null));
            return found;
        }

        int place = _members.FindIndex(member => member.Id == id);
        if (place >= 0)
        {
            found.Add((id, _walkers[place], null));
            return found;
        }

        if (_npcs.Find(npc => npc.Definition.Id == id) is Npc one)
        {
            found.Add((id, one.Walker, one));
            return found;
        }

        AddGroup(id, found);
        if (found.Count == 0 && id.EndsWith('s')) AddGroup(id[..^1], found);
        return found;
    }

    /// <summary>Adds room NPCs in a group: those playing that cast member, or numbered after it.</summary>
    private void AddGroup(string id, List<(string Key, WalkerSprite Walker, Npc Npc)> found)
    {
        foreach (Npc npc in _npcs)
        {
            string name = npc.Definition.Id;
            bool numbered = name.Length > id.Length + 1 && name.StartsWith(id + "-", StringComparison.Ordinal)
                && int.TryParse(name[(id.Length + 1)..], out _);
            if (npc.Definition.Cast == id || numbered) found.Add((name, npc.Walker, npc));
        }
    }

    /// <summary>Places numbered copies of an actor (from 1, after their id) around a spot, spawning any that don't exist yet.</summary>
    private bool PlaceCopies(string actor, CueSpot spot, CueFacing? facing, int copies)
    {
        if (!TryGetSpot(spot, out Vector2 at)) return false;

        List<Vector2> spots = Round(at, copies);
        Direction? way = facing is CueFacing turned ? Turned(turned) : spot.Kind == CueSpotKind.Spawn ? _room.Spawns[spot.Name].Facing : null;
        for (int i = 0; i < copies; i++)
        {
            string id = actor + "-" + (i + 1);
            WalkerSprite walker = _npcs.Find(npc => npc.Definition.Id == id)?.Walker ?? Bring(id, actor)?.Walker;
            if (walker is null) return false;
            Put(walker, spots[i], way);
        }
        BuildNav();
        return true;
    }

    /// <summary>Spawns someone who isn't here: a cast member dressed from their entry, or a creature. They appear at your position until placed.</summary>
    /// <param name="id">Their stage id.</param>
    /// <param name="who">A cast id or creature id.</param>
    /// <returns>The NPC, or null if it's neither.</returns>
    private Npc Bring(string id, string who)
    {
        CastMember cast = Cast.Get(who) is CastMember member && (member.Look is not null || member.Sheet is not null) ? member : null;
        Creature creature = cast is null ? Creatures.Get(who) : null;
        if (cast is null && creature is null) return null;

        var definition = new MapNpc(id, cast?.Name ?? creature.Name, Leader.Position, Leader.Facing, Sheet: null, Cast: cast?.Id, Look: null,
            Creature: creature?.Id, Say: Array.Empty<string>(), Talk: null, Wander: 0f, Presence: MapPresence.Always);
        Npc npc = Dressed(new Npc(definition, _walk));
        _everyNpc.Add(npc);
        _brought.Add(npc);
        RefreshPresence();
        return npc;
    }

    /// <summary>Puts a sprite at a spot, facing a direction if given, and stops it there.</summary>
    private void Put(WalkerSprite walker, Vector2 at, Direction? way)
    {
        _cueWalks.Remove(walker);
        walker.Position = at;
        walker.IsWalking = false;
        if (way is Direction facing) walker.Facing = facing;
        if (_walkers.Contains(walker)) _partyStaged = true;
    }

    /// <summary>Where something stands: an actor first, then an object by id, then a named prop, then the nearest prop of that kind to you.</summary>
    private bool TryGetFoot(string id, out Vector2 foot)
    {
        foot = Vector2.Zero;
        if (Figures(id) is [var someone, ..])
        {
            foot = someone.Walker.Position;
            return true;
        }
        foreach ((MapInteractable thing, _) in _things)
        {
            if (thing.Id != id) continue;
            foot = thing.Foot;
            return true;
        }

        foreach (PropSprite prop in _props)
        {
            if (!_propIds.TryGetValue(prop, out string named) || named != id) continue;
            foot = prop.Foot;
            return true;
        }

        bool found = false;
        foreach (PropSprite prop in _props)
        {
            if (prop.Definition.Id != id || found && Vector2.Distance(prop.Foot, Leader.Position) >= Vector2.Distance(foot, Leader.Position)) continue;
            foot = prop.Foot;
            found = true;
        }
        return found;
    }

    /// <summary>Spots for a number of people around a point: the point itself first, then the nearest free spots at party spacing, along the room before deeper or nearer.</summary>
    private List<Vector2> Round(Vector2 at, int count)
    {
        var spots = new List<Vector2> { at };
        if (count > 1) spots.AddRange(_walk.SpotsNear(at, Spacing, count - 1, Direction.Down));
        return spots;
    }

    /// <summary>The nearest spot to a point where feet fit, at party spacing from every taken spot. The point itself if it's free or nothing is.</summary>
    /// <param name="near">The point, in world pixels.</param>
    /// <param name="taken">Spots already used.</param>
    private Vector2 FreeNear(Vector2 near, List<Vector2> taken)
    {
        if (Standable(near) && taken.TrueForAll(other => Vector2.Distance(other, near) >= Spacing)) return near;
        return _walk.SpotsNear(near, Spacing, 1, Direction.Down, taken)[0];
    }

    /// <summary>Whether feet fit at a point: on the floor, clear of props, and clear of room NPCs and the party.</summary>
    private bool Standable(Vector2 feet)
    {
        if (!_walk.Fits(feet)) return false;

        BoundingRectangle box = FeetAt(feet);
        foreach (Npc npc in _npcs)
            if (box.CollidesWith(npc.Footprint)) return false;
        foreach (WalkerSprite walker in _walkers)
            if (box.CollidesWith(Grown(FeetAt(walker.Position), 2f))) return false;
        return true;
    }

    /// <summary>A cue facing as a sheet row direction.</summary>
    private static Direction Turned(CueFacing way) => way == CueFacing.Left ? Direction.Left : Direction.Right;

    /// <summary>Draws the pulsing glows around lit actors. Goes in the additive batch, in world space.</summary>
    private void DrawGlows(SpriteBatch spriteBatch)
    {
        float breathe = MathHelper.Lerp(GlowLeast, GlowMost, 0.5f + 0.5f * MathF.Sin(_glowClock * GlowRate));
        foreach ((WalkerSprite walker, Color colour) in _glows)
        {
            if (_hiddenWalkers.Contains(walker)) continue;
            Vector2 figure = walker.Size;
            var size = new Vector2(figure.X * GlowWidth, figure.Y * GlowHeight);
            Vector2 middle = walker.Position - new Vector2(0f, figure.Y / 2f);
            var area = new Rectangle((int)(middle.X - size.X / 2f), (int)(middle.Y - size.Y / 2f), (int)size.X, (int)size.Y);
            spriteBatch.Draw(_glow, area, colour * (breathe * walker.Opacity));
        }
    }

    /// <summary>Draws the sigil on the party cards while a scene has it up. Goes in a point-sampled screen batch.</summary>
    private void DrawSigil(SpriteBatch spriteBatch, float alpha)
    {
        if (_sigilUp && _sigil.Marked) _sigil.DrawMark(spriteBatch, PartyStrip.Corner(SoulLinkSigil.Size), alpha);
    }
}
