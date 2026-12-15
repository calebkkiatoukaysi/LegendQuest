using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Components;
using LegendQuest.Rules;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Mouse handling on the zone screen: what's under the cursor, the tooltip and cursor for it, the path
/// preview, and walking the path on click.
/// </summary>
/// <remarks>
/// Clicking the floor walks there with A*. Clicking an NPC, object or door out of range walks you into
/// range first, then talks, uses or goes through, same as E. Clicking an exit's chevrons walks into it.
/// Above the floor is just the painted background, so clicks there do nothing unless on a door or exit.
/// Keyboard movement always cancels a path. Party cards, NPCs, objects, doors and the floor each have
/// their own cursor. Clicking a party member switches to them, unless they have something to say, in
/// which case you talk to them and the cursor and tooltip show that.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>How close to a path point you get before heading to the next, in art pixels.</summary>
    private const float ArriveDistance = 2f;

    /// <summary>How long you can be stuck on a path before giving up.</summary>
    private const float PathStuckSeconds = 0.4f;

    /// <summary>How far inside something's reach to aim, so you end up inside it, not on the edge.</summary>
    private const float ReachMargin = 2f;

    /// <summary>How close to the spot in front of a door you need to be to go through, in art pixels.</summary>
    private const float DoorReach = 6f;

    /// <summary>How far out from the wall wall-mounted things are used from, in art pixels.</summary>
    private const float WallStep = 8f;

    /// <summary>Spacing between path preview dots, in art pixels.</summary>
    private const float PathDotSpacing = 6f;

    /// <summary>Size of one mark in map-marks.png, in art pixels. Must match MARK in tools/generate_ui.py.</summary>
    private const int MarkSize = 12;

    /// <summary>The soft light under whatever the mouse is over: size in art pixels, and color.</summary>
    private static readonly Vector2 HighlightSize = new(28f, 10f);
    private static readonly Color HighlightColor = new Color(255, 226, 170) * 0.35f;

    /// <summary>Tooltip suffix for a party member who has something to say.</summary>
    private const string TalkTip = "  ·  Talk";

    private readonly Tooltip _tooltip = new();
    private readonly PartyStrip _strip = new();

    private CursorSprite _cursor;
    private Texture2D _marks;

    /// <summary>The path being walked, the point you're heading to, and how long you've been stuck.</summary>
    private List<Vector2> _path;
    private int _pathStep;
    private float _pathStuck;

    /// <summary>The action to run when you reach your destination, if any: where, how close counts, and what to do.</summary>
    private (Vector2 At, float Reach, Action Act)? _pending;

    /// <summary>The path preview for the mouse position, and the path cells it was computed for, so it only recomputes when one changes.</summary>
    private List<Vector2> _preview;
    private (Point From, Point To)? _previewFor;

    /// <summary>This frame's tooltip text (null for none), the mouse in screen and world space, and where the highlight goes.</summary>
    private string _tipName;
    private string _tipDetail;
    private Point _mouse;
    private Vector2 _mouseWorld;
    private Vector2? _highlight;

    /// <summary>Works out what the mouse is over, sets the cursor and tooltip, and handles clicks.</summary>
    private void HandlePointer(InputState input)
    {
        _tipName = null;
        _tipDetail = null;
        _highlight = null;
        _mouse = input.MousePosition;
        bool click = input.IsNewLeftClick;

        if (!new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight).Contains(_mouse))
        {
            _preview = null;
            return;
        }

        // The tip card is on top of everything; clicking it closes it (HandleTutorialInput).
        if (PointingAtTutorial())
        {
            _preview = null;
            _cursor.Shape = CursorShape.Use;
            return;
        }

        // Party cards are in front of the room, so check them first.
        if (_strip.CardAt(_mouse, _walkers.Count) is int card)
        {
            _preview = null;
            DescribeMember(card);
            if (click) SelectLeader(card);
            return;
        }

        Vector2 world = _camera.ToWorld(_mouse.ToVector2());
        _mouseWorld = world;

        if (NpcAt(world) is Npc npc)
        {
            _preview = null;
            if (Hostile(npc))
            {
                // The red name shows who it is; the hand cursor means a click starts a fight.
                _highlight = npc.Walker.Position;
                _cursor.Shape = CursorShape.Use;
                if (click) Engage(npc);
                return;
            }
            _tipName = npc.Definition.Name;
            _highlight = npc.Walker.Position;
            _cursor.Shape = CursorShape.Talk;
            if (click) Approach(TalkSpot(npc), ReachOf(npc), () => Talk(npc));
            return;
        }

        if (MemberAt(world) is int member)
        {
            _preview = null;
            DescribeMember(member);
            _highlight = _walkers[member].Position;

            if (member != _game.Leader && ScriptFor(_game.Party[member]) is not null)
            {
                _tipDetail += TalkTip;
                _cursor.Shape = CursorShape.Talk;
                if (click) Approach(_walkers[member].Position, TalkReach, () => TalkToMember(member));
                return;
            }

            if (click) SelectLeader(member);
            return;
        }

        if (ThingAt(world) is MapInteractable thing)
        {
            _preview = null;
            _tipName = thing.Name;
            _highlight = UseSpot(thing);
            bool usable = _world.CanUse(thing);
            if (usable) _cursor.Shape = CursorShape.Use;
            if (click && usable) Approach(thing.Foot, thing.Reach, () => Use(thing));
            return;
        }

        // A door's plaque shows its name and why it's locked, so no tooltip.
        if (_indicators.DoorAt(_room, _game.Flags, world) is RoomDoor door)
        {
            _preview = null;
            _cursor.Shape = CursorShape.Door;
            if (click) Approach(DoorSpot(door), DoorReach, () => UseDoor(door));
            return;
        }

        if (_indicators.ChevronAt(_room, _game.Flags, world) is RoomExit exit)
        {
            _preview = null;
            _cursor.Shape = CursorShape.Door;
            if (click && _walk.FindPath(Leader.Position, ExitSpot(exit), 0f) is List<Vector2> way) StartPath(way, null);
            return;
        }

        // Above the floor is just the painting.
        if (world.Y < _room.BackEdgeAt(world.X))
        {
            _preview = null;
            _cursor.Shape = CursorShape.Invalid;
            return;
        }

        // The floor: the preview path, only recomputed when you or the mouse change cells.
        Point from = PathCell(Leader.Position), to = PathCell(world);
        if (_previewFor != (from, to))
        {
            _previewFor = (from, to);
            _preview = _walk.FindPath(Leader.Position, world, 0f);
        }

        _cursor.Shape = _preview is null ? CursorShape.Invalid : CursorShape.Move;
        if (click && _preview is not null) StartPath(_preview, null);
    }

    /// <summary>The path cell a point is in, to tell when the path preview needs recomputing.</summary>
    private static Point PathCell(Vector2 world) =>
        new((int)MathF.Floor(world.X / RoomWalker.Cell), (int)MathF.Floor(world.Y / RoomWalker.Cell));

    /// <summary>Tooltip for a party member: name, level, class and HP.</summary>
    private void DescribeMember(int index)
    {
        PartyMember member = _game.Party[index];
        _tipName = member.Name;
        _tipDetail = string.Format(CultureInfo.InvariantCulture, "Level {0} {1}  ·  {2} / {3} HP",
            member.Level, ClassCatalog.Get(member.Class).Name, member.Hp, member.MaxHp);
    }

    /// <summary>Uses something now if in range, otherwise walks into range and uses it on arrival.</summary>
    /// <param name="at">Its position, in world pixels.</param>
    /// <param name="reach">How close you need to be.</param>
    /// <param name="act">What to do once there.</param>
    private void Approach(Vector2 at, float reach, Action act)
    {
        if (Vector2.Distance(Leader.Position, at) <= reach)
        {
            Halt();
            act();
            return;
        }

        List<Vector2> path = _walk.FindPath(Leader.Position, at, reach - ReachMargin);
        if (path is not null) StartPath(path, (at, reach, act));
    }

    /// <summary>Starts walking a path, with an optional action at the end.</summary>
    private void StartPath(List<Vector2> path, (Vector2 At, float Reach, Action Act)? pending)
    {
        _path = path;
        _pathStep = 0;
        _pathStuck = 0f;
        _pending = pending;
    }

    /// <summary>Clears the current path and its pending action.</summary>
    private void StopPath()
    {
        _path = null;
        _pending = null;
    }

    /// <summary>Walks you along your path. Runs the pending action once in range, and gives up if stuck. Returns true while walking a path.</summary>
    private bool FollowPath(GameTime gameTime)
    {
        if (_path is null) return false;

        if (_pending is { } pending && Vector2.Distance(Leader.Position, pending.At) <= pending.Reach)
        {
            Halt();
            pending.Act();
            return false;
        }

        Vector2 before = Leader.Position;
        if (!StepAlong(Leader, _path, ref _pathStep, WalkSpeed, gameTime, null))
        {
            StopPath();
            return false;
        }

        _pathStuck = Vector2.Distance(before, Leader.Position) < StuckMovement
            ? _pathStuck + (float)gameTime.ElapsedGameTime.TotalSeconds
            : 0f;
        if (_pathStuck > PathStuckSeconds) Halt();
        return true;
    }

    /// <summary>The NPC under the mouse (the front one if they overlap), or null.</summary>
    private Npc NpcAt(Vector2 world)
    {
        Npc found = null;
        foreach (Npc npc in _npcs)
            if (Contains(npc.Walker.Figure, world) && (found is null || npc.Walker.Position.Y > found.Walker.Position.Y)) found = npc;
        return found;
    }

    /// <summary>The party member under the mouse (the front one if they overlap), or null.</summary>
    private int? MemberAt(Vector2 world)
    {
        int? found = null;
        for (int i = 0; i < _walkers.Count; i++)
        {
            if (Contains(_walkers[i].Figure, world) && (found is not int best || _walkers[i].Position.Y > _walkers[best].Position.Y))
                found = i;
        }
        return found;
    }

    /// <summary>The object under the mouse, by its sprite (the front one if they overlap), or null.</summary>
    private MapInteractable ThingAt(Vector2 world)
    {
        MapInteractable found = null;
        foreach ((MapInteractable thing, PropSprite sprite) in _things)
        {
            Vector2 size = sprite.Size;
            var picture = new BoundingRectangle(sprite.Foot.X - size.X / 2f, sprite.Foot.Y - size.Y, size.X, size.Y);
            if (Contains(picture, world) && (found is null || thing.Foot.Y > found.Foot.Y)) found = thing;
        }
        return found;
    }

    /// <summary>Where you stand to use something: its base, or the floor below it for wall-mounted things.</summary>
    private static Vector2 UseSpot(MapInteractable thing) =>
        thing.Look.Placement == PropPlacement.Wall ? thing.Foot + new Vector2(0f, WallStep) : thing.Foot;

    /// <summary>Whether a point is inside a rectangle.</summary>
    private static bool Contains(BoundingRectangle box, Vector2 point) =>
        point.X >= box.Left && point.X <= box.Right && point.Y >= box.Top && point.Y <= box.Bottom;

    /// <summary>Draws the soft light under whatever the mouse is over. Goes in the additive batch.</summary>
    private void DrawHighlight(SpriteBatch spriteBatch)
    {
        if (_highlight is not Vector2 at) return;

        var area = new Rectangle((int)(at.X - HighlightSize.X / 2f), (int)(at.Y - HighlightSize.Y / 2f), (int)HighlightSize.X, (int)HighlightSize.Y);
        spriteBatch.Draw(_glow, area, HighlightColor);
    }

    /// <summary>Draws dots along the preview path and a ring at its end. In world space.</summary>
    private void DrawPathPreview(SpriteBatch spriteBatch)
    {
        if (_preview is null) return;

        Vector2 from = Leader.Position;
        float carry = PathDotSpacing;
        foreach (Vector2 to in _preview)
        {
            float length = Vector2.Distance(from, to);
            for (; carry <= length; carry += PathDotSpacing) DrawMark(spriteBatch, MapMark.Dot, Vector2.Lerp(from, to, carry / length));
            carry -= length;
            from = to;
        }
        DrawMark(spriteBatch, MapMark.Here, from);
    }

    /// <summary>Draws one mark from map-marks.png at native size, centered on a world point.</summary>
    private void DrawMark(SpriteBatch spriteBatch, MapMark mark, Vector2 centre)
    {
        var source = new Rectangle((int)mark * MarkSize, 0, MarkSize, MarkSize);
        spriteBatch.Draw(_marks, new Vector2(MathF.Round(centre.X), MathF.Round(centre.Y)), source, Color.White,
            0f, new Vector2(MarkSize / 2f), 1f, SpriteEffects.None, 0f);
    }

    /// <summary>Shows the tooltip by the mouse for this frame if it's over something that has one, and hides it otherwise.</summary>
    /// <param name="inControl">Whether you're in control: nothing's playing and no conversation is up.</param>
    private void PlaceTooltip(bool inControl)
    {
        if (_tipName is null || !inControl || !IsActive) _tooltip.Hide();
        else _tooltip.Show(_mouse, _tipName.ToUpperInvariant(), _tipDetail?.ToUpperInvariant(), _toast.Area(ToastTop));
    }
}
