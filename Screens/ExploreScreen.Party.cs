using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The party on the zone screen: the character you control, the others following behind, switching
/// between them, and where everyone stands when you enter a room.
/// </summary>
/// <remarks>
/// Followers walk your trail. Your feet drop a point every few pixels, and each follower heads for the
/// point their own distance back along it. That keeps them in single file and around obstacles with
/// no extra logic. If one falls too far behind or gets stuck, they use the same A* as the mouse to
/// path back to their spot, then rejoin the trail. Followers never stand on your feet. When you move
/// to another room in the zone they come along and line up behind you.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Spacing between party members along the trail, in art pixels. Any less and they overlapped into one blob.</summary>
    private const float Spacing = 22f;

    /// <summary>How far you move before the trail gets a new point.</summary>
    private const float TrailStep = 3f;

    /// <summary>Max trail points. The last follower needs about 20; the rest is spare.</summary>
    private const int TrailLength = 120;

    /// <summary>How close to their spot a follower stops.</summary>
    private const float FollowSlack = 2f;

    /// <summary>Distance at which followers start slowing down, so they don't overshoot and jitter.</summary>
    private const float FollowEase = 8f;

    /// <summary>Beyond this distance from their spot, a follower pathfinds instead of walking straight.</summary>
    private const float CatchUpDistance = 72f;

    /// <summary>Speed multiplier for a follower who has fallen behind. Twice walking is a jog, so they hurry to catch up and walk again once they have.</summary>
    private const float CatchUpSpeed = 2f;

    /// <summary>How long a follower can be stuck before pathfinding around the obstacle.</summary>
    private const float StuckSeconds = 0.5f;

    /// <summary>Movement per frame below which a follower counts as stuck, in art pixels.</summary>
    private const float StuckMovement = 0.05f;

    /// <summary>Space followers leave around your feet, in art pixels.</summary>
    private const float LeaderRoom = 3f;

    /// <summary>Max distance from you at which a follower keeps their saved position when a zone loads.</summary>
    private const float GatherDistance = 96f;

    private readonly InputAction _nextLeader = new(new[] { Buttons.RightShoulder }, new[] { Keys.Tab }, true);
    private readonly InputAction[] _pickLeader =
    {
        new(Array.Empty<Buttons>(), new[] { Keys.F1 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F2 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F3 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F4 }, true),
    };

    /// <summary>Party member sprites, in party order.</summary>
    private readonly List<WalkerSprite> _walkers = new();

    /// <summary>Owner of each sprite, in the same order, as of the last sync. Lets sprites be matched to members after someone joins or swaps.</summary>
    private readonly List<PartyMember> _members = new();

    /// <summary>Where your feet have been, oldest first.</summary>
    private readonly List<Vector2> _trail = new();

    /// <summary>Followers who are catching up, with their path and progress along it. Anyone not in here follows the trail.</summary>
    private readonly Dictionary<WalkerSprite, (List<Vector2> Path, int Step)> _catchingUp = new();

    /// <summary>How long each follower has been stuck.</summary>
    private readonly Dictionary<WalkerSprite, float> _stuck = new();

    /// <summary>The sprite you control.</summary>
    private WalkerSprite Leader => _walkers[_game.Leader];

    /// <summary>Places you where the save says (or the nearest free floor spot, or the room's first spawn), the party behind you, and registers any exit or trigger you're standing in.</summary>
    /// <remarks>
    /// A hand-edited save might put you off the floor or inside a prop, so you start somewhere you fit
    /// instead of erroring. Followers keep their spot if it's free and close (for loading saves); after an
    /// exit they're all on your spot, so they get placed behind you. Arriving in a trigger doesn't fire
    /// it; you have to walk out and back in.
    /// </remarks>
    private void Arrive()
    {
        PartyMember you = _game.LeaderMember;
        Leader.Position = Landing(you.Feet);
        Leader.Facing = you.Facing;

        var homeless = new List<WalkerSprite>();
        BoundingRectangle room = RoomAroundLeader();
        for (int i = 0; i < _walkers.Count; i++)
        {
            if (i == _game.Leader) continue;

            PartyMember member = _game.Party[i];
            WalkerSprite walker = _walkers[i];
            walker.Facing = member.Facing;

            bool keep = Fits(member.Feet) && Vector2.Distance(member.Feet, Leader.Position) <= GatherDistance
                && !FeetAt(member.Feet).CollidesWith(room);
            if (keep) walker.Position = member.Feet;
            else homeless.Add(walker);
        }
        GatherBehind(homeless);
        SeedTrail();
        NoteWhereYouStand();
    }

    /// <summary>Where you land for a saved position: there if you fit, else the nearest floor point if you fit there, else the room's first spawn.</summary>
    private Vector2 Landing(Vector2 wanted)
    {
        if (Fits(wanted)) return wanted;

        Vector2 onFloor = _walk.NearestOnFloor(wanted);
        if (Fits(onFloor)) return onFloor;
        foreach (MapSpawn spawn in _room.Spawns.Values) return spawn.Feet;
        return onFloor;
    }

    /// <summary>Whether feet fit at a point: on the floor and not inside anything.</summary>
    private bool Fits(Vector2 feet) => _walk.Fits(feet);

    /// <summary>Places followers on free spots around you, spaced apart, behind you if there's room.</summary>
    private void GatherBehind(List<WalkerSprite> followers)
    {
        if (followers.Count == 0) return;

        List<Vector2> spots = _walk.SpotsNear(Leader.Position, Spacing, followers.Count, Leader.Facing);
        for (int i = 0; i < followers.Count; i++)
        {
            followers[i].Position = spots[i];
            followers[i].IsWalking = false;
        }
    }

    /// <summary>Restarts your trail through the followers' positions, last first, so nobody moves until you do.</summary>
    private void SeedTrail()
    {
        _trail.Clear();
        _catchingUp.Clear();
        _stuck.Clear();

        List<WalkerSprite> followers = Followers();
        for (int i = followers.Count - 1; i >= 0; i--) _trail.Add(followers[i].Position);
        _trail.Add(Leader.Position);
    }

    /// <summary>Everyone but you, in party order.</summary>
    private List<WalkerSprite> Followers()
    {
        var followers = new List<WalkerSprite>();
        for (int i = 0; i < _walkers.Count; i++)
            if (i != _game.Leader) followers.Add(_walkers[i]);
        return followers;
    }

    /// <summary>Extends your trail if you moved, then moves each follower toward their trail spot, or along their path if catching up.</summary>
    private void MoveFollowers(GameTime gameTime)
    {
        if (Vector2.Distance(Leader.Position, _trail[^1]) >= TrailStep)
        {
            _trail.Add(Leader.Position);
            if (_trail.Count > TrailLength) _trail.RemoveAt(0);
        }

        BoundingRectangle room = RoomAroundLeader();
        List<WalkerSprite> followers = Followers();
        for (int k = 0; k < followers.Count; k++)
        {
            WalkerSprite walker = followers[k];
            Vector2 spot = TrailPoint((k + 1) * Spacing);

            if (_catchingUp.TryGetValue(walker, out (List<Vector2> Path, int Step) catching))
            {
                bool going = StepAlong(walker, catching.Path, ref catching.Step, WalkSpeed * CatchUpSpeed, gameTime, room);
                if (!going || Vector2.Distance(walker.Position, spot) < Spacing) _catchingUp.Remove(walker);
                else _catchingUp[walker] = catching;
                continue;
            }

            float distance = Vector2.Distance(walker.Position, spot);
            bool atYou = FeetAt(walker.Position).CollidesWith(Grown(room, 1f));
            if (distance <= FollowSlack || atYou)
            {
                walker.IsWalking = false;
                _stuck[walker] = 0f;
                continue;
            }

            if (distance > CatchUpDistance)
            {
                CatchUp(walker, spot);
                continue;
            }

            Vector2 before = walker.Position;
            float speed = WalkSpeed * (distance > Spacing ? CatchUpSpeed : 1f);
            Walk(walker, (spot - walker.Position) / distance * MathF.Min(1f, distance / FollowEase), speed, gameTime, room);

            float stuck = Vector2.Distance(before, walker.Position) < StuckMovement
                ? _stuck.GetValueOrDefault(walker) + (float)gameTime.ElapsedGameTime.TotalSeconds
                : 0f;
            _stuck[walker] = stuck;
            if (stuck > StuckSeconds) CatchUp(walker, spot);
        }
    }

    /// <summary>Starts a follower pathfinding to their spot. If there's no path, they're placed next to you instead.</summary>
    private void CatchUp(WalkerSprite walker, Vector2 spot)
    {
        _stuck[walker] = 0f;
        List<Vector2> path = _walk.FindPath(walker.Position, spot, Spacing / 2f);
        if (path is null) GatherBehind(new List<WalkerSprite> { walker });
        else _catchingUp[walker] = (path, 0);
    }

    /// <summary>The point a given distance back along your trail, in art pixels.</summary>
    private Vector2 TrailPoint(float distance)
    {
        Vector2 from = Leader.Position;
        for (int i = _trail.Count - 1; i >= 0; i--)
        {
            float length = Vector2.Distance(from, _trail[i]);
            if (length >= distance) return Vector2.Lerp(from, _trail[i], distance / length);
            distance -= length;
            from = _trail[i];
        }
        return from;
    }

    /// <summary>Moves a sprite along a path point by point.</summary>
    /// <param name="walker">The sprite to move.</param>
    /// <param name="path">Points to walk through.</param>
    /// <param name="step">Index of the point being walked to. Advances as each is reached.</param>
    /// <param name="speed">Speed in art pixels per second.</param>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="avoid">An extra box to avoid, or null.</param>
    /// <returns>True while there's still path left.</returns>
    private bool StepAlong(WalkerSprite walker, List<Vector2> path, ref int step, float speed, GameTime gameTime, BoundingRectangle? avoid)
    {
        while (step < path.Count && Vector2.Distance(walker.Position, path[step]) <= ArriveDistance) step++;
        if (step >= path.Count)
        {
            walker.IsWalking = false;
            return false;
        }

        // Full speed to every point except the last, then ease in.
        Vector2 to = path[step] - walker.Position;
        float distance = to.Length();
        float push = step == path.Count - 1 ? MathF.Min(1f, distance / FollowEase) : 1f;
        Walk(walker, to / distance * push, speed, gameTime, avoid);
        return true;
    }

    /// <summary>Switches the controlled character. The camera eases over, the old one falls in behind, and markers are recalculated since your own head never has one.</summary>
    private void SelectLeader(int index)
    {
        if (index == _game.Leader || index < 0 || index >= _walkers.Count) return;

        Halt();
        _game.Leader = index;
        SeedTrail();
        RefreshMarkers();
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Syncs the party sprites with the save after someone joins, goes to camp or swaps with a camper, then reseats the campers.</summary>
    /// <remarks>
    /// Members still in the party keep their sprite and position. Someone who took another's place stands
    /// where they stood, so a swap just trades places. Other newcomers appear around you. You keep control
    /// of whoever is in your party slot.
    /// </remarks>
    private void CatchUpParty()
    {
        var figures = new Dictionary<PartyMember, WalkerSprite>();
        for (int i = 0; i < _walkers.Count; i++) figures[_members[i]] = _walkers[i];

        var before = new List<WalkerSprite>(_walkers);
        var beforeMembers = new List<PartyMember>(_members);
        var arrivals = new List<WalkerSprite>();
        _walkers.Clear();
        _members.Clear();

        for (int i = 0; i < _game.Party.Count; i++)
        {
            PartyMember member = _game.Party[i];
            if (!figures.TryGetValue(member, out WalkerSprite walker))
            {
                walker = new WalkerSprite();
                DressWalker(walker, member);

                // The previous member in this slot went to camp, so it's a swap.
                if (i < beforeMembers.Count && !_game.Party.Contains(beforeMembers[i]))
                {
                    walker.Position = before[i].Position;
                    walker.Facing = before[i].Facing;
                }
                else
                {
                    arrivals.Add(walker);
                }
            }

            _walkers.Add(walker);
            _members.Add(member);
        }

        foreach (WalkerSprite arrival in arrivals) arrival.Facing = Leader.Facing;
        GatherBehind(arrivals);
        SeedTrail();
        SeatCampers();
        RefreshPresence();
    }

    /// <summary>Tab (or right shoulder) for the next character, F1 to F4 for a specific one.</summary>
    /// <returns>True if the controlled character changed.</returns>
    private bool HandleSwitching(InputState input)
    {
        int pick = _game.Leader;
        if (_nextLeader.Occurred(input)) pick = (_game.Leader + 1) % _walkers.Count;
        for (int i = 0; i < _pickLeader.Length && i < _walkers.Count; i++)
            if (_pickLeader[i].Occurred(input)) pick = i;

        if (pick == _game.Leader) return false;
        SelectLeader(pick);
        return true;
    }

    /// <summary>Stops you in place: clears the path and any pending action.</summary>
    private void Halt()
    {
        StopPath();
        Leader.IsWalking = false;
    }

    /// <summary>The area around your feet that followers stay out of.</summary>
    private BoundingRectangle RoomAroundLeader() => Grown(FeetAt(Leader.Position), LeaderRoom);

    /// <summary>A rectangle grown by the same amount on every side.</summary>
    private static BoundingRectangle Grown(BoundingRectangle box, float by) =>
        new(box.X - by, box.Y - by, box.Width + by * 2f, box.Height + by * 2f);
}
