using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Components;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The zone map popup over the current room (12-rooms §2.3). One tab shows the zone's rooms as
/// thumbnails laid out by how they connect, with badges, "!"s and your position; you can jump to a
/// room you've visited. The other tab is the world map, with every place you've been and the roads
/// between them. When opened from a waypoint, the world tab is where you pick a travel destination.
/// </summary>
/// <remarks>
/// <para>Rooms are placed by how they connect: east and west along a row, up and down a row apart, and a
/// door into another room one row down (since a door leads in or behind). If a spot is taken the room
/// moves along its row, and an unconnected room starts a new row, so every room in the zone file shows.
/// Thumbnails are Content/Rooms/&lt;paint&gt;/thumb.png, at 2x if they all fit, 1x if not, or smaller if
/// needed; a room without one is a plain plate. Unvisited rooms are dark with no badges, but keep their
/// "!" since that's why you'd go there. The screen that opened the map does the jump, through JumpTo,
/// and sets CanJump to say whether you can (not in a fight or scene).</para>
/// <para>The world tab is the old map screen's, with zones instead of maps: a zone appears once you've
/// entered any of its rooms, and its waypoint once you've found it. Inside a building, which isn't on
/// the world map, your position is the zone you entered from.</para>
/// </remarks>
public class ZoneMapScreen : GameScreen
{
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    /// <summary>Panel size in screen pixels, same as the map screen's.</summary>
    private const int PanelWidth = 1380;
    private const int PanelHeight = 860;

    /// <summary>Gap between the two tab names at the top, and between them and the content below.</summary>
    private const float TabGap = 90f;
    private const float AreaGap = 18f;

    /// <summary>Thumbnail size in its own pixels. Must match what tools/rooms/generate_room_placeholders.py writes; others get stretched to it.</summary>
    private static readonly Point ThumbSize = new(200, 113);

    /// <summary>Max thumbnail scale, and the gaps between thumbnails across and down (below their text rows), in screen pixels. Narrow enough for a three-room row like the docks to fit at 2x.</summary>
    private const float ThumbMaxScale = 2f;
    private static readonly Point RoomGap = new(40, 22);

    /// <summary>Thumbnail border thickness, in screen pixels.</summary>
    private const int FrameWidth = 3;

    /// <summary>Max rows a room name wraps to under its thumbnail.</summary>
    private const int NameRowsMost = 2;

    /// <summary>Gap between a thumbnail and the text under it, and between its badges and its bottom edge.</summary>
    private const float NameGap = 6f;
    private const float BadgeInset = 2f;

    /// <summary>Size of one mark in map-marks.png in art pixels, and its draw scale. Must match MARK in tools/generate_ui.py.</summary>
    private const int MarkSize = 12;
    private const float MarkScale = 3f;

    /// <summary>Size of one cell in markers.png and width of the "!" in it, in art pixels, and the draw scale for a room's "!". Must match MARKER and BANG_WIDTH.</summary>
    private const int MarkerCell = 14;
    private const int BangWidth = 8;
    private const float MarkerScale = 2f;

    /// <summary>Size of one cell in indicators.png, and the rows and column used here. Must match INDICATOR and the columns in tools/generate_ui.py.</summary>
    private const int BadgeCell = 18;
    private const int BadgeRow = 0;
    private const int LockedBadgeRow = 1;
    private const int PadlockColumn = 13;

    /// <summary>A room "!"'s bob: height in art pixels, and speed.</summary>
    private const float BobHeight = 2f;
    private const float BobRate = 2.4f;

    /// <summary>World map roads: dot spacing, and how far short of each place they stop, in screen pixels. The same dots connect the rooms.</summary>
    private const float DotSpacing = 14f;
    private const float RoadClear = 24f;

    /// <summary>How close the mouse must be to a world map place to select it.</summary>
    private const float PickReach = 30f;

    /// <summary>Offset of a place's name below it, and of its waypoint mark above it.</summary>
    private const float NameDrop = 22f;
    private static readonly Vector2 WaypointOver = new(0f, -34f);

    /// <summary>Tint for unvisited rooms, and the plate color for rooms without a thumbnail.</summary>
    private static readonly Color Unvisited = new(96, 88, 140);
    private static readonly Color Blank = new(48, 42, 108);

    /// <summary>Thumbnail border colors: your room, the selected one, and the rest.</summary>
    private static readonly Color OtherEdge = Palette.Plum * 0.9f;

    private const string WorldName = "THE WORLD";

    /// <summary>Label under a room for an exit back the way you came in, when its destination isn't known.</summary>
    private const string OutLabel = "OUT";

    /// <summary>Format for zone exits under the room they leave from: off the west end, and off the east end.</summary>
    private const string WestLeaving = "< {0}";
    private const string EastLeaving = "{0} >";

    private const string JumpHint = "ARROWS  ·  CHOOSE      ENTER  ·  GO TO {0}      TAB  ·  THE WORLD      M  ·  CLOSE";
    private const string HereHint = "YOU'RE HERE      TAB  ·  THE WORLD      M  ·  CLOSE";
    private const string UnvisitedHint = "YOU HAVEN'T BEEN THERE YET      TAB  ·  THE WORLD      M  ·  CLOSE";
    private const string BusyHint = "NOT IN THE MIDDLE OF THIS      TAB  ·  THE WORLD      M  ·  CLOSE";
    private const string WorldHint = "TAB  ·  {0}      M  ·  CLOSE";
    private const string TravelHint = "ARROWS  ·  CHOOSE      ENTER  ·  TRAVEL TO {0}      ESC  ·  STAY";
    private const string NowhereHint = "THERE'S NO OTHER WAYPOINT FOUND YET      ESC  ·  CLOSE";

    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Y, Buttons.Back }, new[] { Keys.Escape, Keys.M }, true);
    private readonly InputAction _switch = new(new[] { Buttons.LeftShoulder, Buttons.RightShoulder }, new[] { Keys.Tab }, true);
    private readonly InputAction _previous = new(new[] { Buttons.DPadLeft, Buttons.DPadUp, Buttons.LeftThumbstickLeft }, new[] { Keys.Left, Keys.Up, Keys.A, Keys.W }, true);
    private readonly InputAction _next = new(new[] { Buttons.DPadRight, Buttons.DPadDown, Buttons.LeftThumbstickRight }, new[] { Keys.Right, Keys.Down, Keys.D, Keys.S }, true);
    private readonly InputAction _go = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space, Keys.E }, true);

    private readonly SaveData _game;
    private readonly ZoneDefinition _zone;
    private readonly RoomDefinition _here;
    private readonly bool _travelling;
    private readonly List<(RoomDefinition Room, Point Cell)> _rooms;
    private readonly List<(int From, int To)> _joins = new();
    private readonly List<ZoneDefinition> _destinations = new();
    private readonly ZoneDefinition _place;
    private readonly FormPanel _panel = new();

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _marks;
    private Texture2D _markers;
    private Texture2D _indicators;
    private Texture2D _pixel;
    private Texture2D[] _thumbs;

    private Rectangle _panelBounds;
    private Rectangle _area;
    private Rectangle _hereTab;
    private Rectangle _worldTab;
    private Rectangle[] _thumbBounds;
    private float _thumbScale;
    private MapView _view;
    private int _selectedRoom;
    private int _selected;

    /// <summary>Raised when a room is picked to jump to, with its id in this zone. Whoever opened the map does the jump.</summary>
    public event Action<string> JumpTo;

    /// <summary>Raised when a place is picked to travel to, with its zone id. Whoever opened the map does the travel, to its waypoint.</summary>
    public event Action<string> TravelTo;

    /// <summary>Whether rooms can be jumped to (not in a fight or during a scene). True unless the opener says otherwise.</summary>
    public bool CanJump { get; init; } = true;

    /// <summary>Opens the zone map on the room tab, or the world tab if traveling.</summary>
    /// <param name="game">The save, for visited rooms, found waypoints and markers.</param>
    /// <param name="zone">The current zone.</param>
    /// <param name="room">The current room.</param>
    /// <param name="travelling">True if opened from a waypoint, so you can pick a destination.</param>
    public ZoneMapScreen(SaveData game, string zone, string room, bool travelling)
    {
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        _game = game;
        _zone = ZoneCatalog.Get(zone);
        _here = _zone.Room(room);
        _travelling = travelling;
        _rooms = Arrange(_zone);
        _selectedRoom = _rooms.FindIndex(placed => placed.Room == _here);
        _view = travelling ? MapView.World : MapView.Here;

        // Each connection once, from the room earlier in the list.
        for (int i = 0; i < _rooms.Count; i++)
        {
            foreach ((string to, _) in JoinsOf(_zone, _rooms[i].Room))
            {
                int j = _rooms.FindIndex(placed => placed.Room.Id == to);
                if (!_joins.Contains((Math.Min(i, j), Math.Max(i, j)))) _joins.Add((Math.Min(i, j), Math.Max(i, j)));
            }
        }

        if (travelling)
        {
            foreach (ZoneDefinition other in ZoneCatalog.All)
                if (other != _zone && other.World is not null && HasWaypoint(other)) _destinations.Add(other);
        }

        ZoneDefinition back = game.BackZone is string id && ZoneCatalog.Contains(id) ? ZoneCatalog.Get(id) : null;
        _place = _zone.World is not null ? _zone : back?.World is not null ? back : null;
    }

    /// <summary>Loads the panel, fonts, marks and every room thumbnail, and lays everything out.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();

        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _marks = _content.Load<Texture2D>("map-marks");
        _markers = _content.Load<Texture2D>("markers");
        _indicators = _content.Load<Texture2D>("indicators");
        _thumbs = _rooms.ConvertAll(placed => Thumbnail(placed.Room)).ToArray();

        _pixel = new Texture2D(ScreenManager.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        LayOut();
        _audio.Play(Sfx.MenuConfirm);
    }

    /// <summary>Unloads everything and disposes the pixel texture, since the content manager didn't create it.</summary>
    public override void Unload()
    {
        _pixel?.Dispose();
        _content?.Unload();
    }

    /// <summary>Closing, switching tabs, selecting and jumping to a room, and on the world tab, selecting and traveling to a place.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_close.Occurred(input))
        {
            _audio.Play(Sfx.MenuBack);
            ExitScreen();
            return;
        }

        Rectangle otherTab = _view == MapView.Here ? _worldTab : _hereTab;
        if (_switch.Occurred(input) || input.IsNewLeftClick && otherTab.Contains(input.MousePosition))
        {
            _view = _view == MapView.Here ? MapView.World : MapView.Here;
            _audio.Play(Sfx.OptionChange);
            return;
        }

        if (_view == MapView.Here) HandleRooms(input);
        else HandleWorld(input);
    }

    /// <summary>Draws the veil and panel, then the current tab, then the tab names and the hint.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, _panelBounds, alpha);
        spriteBatch.End();

        if (_view == MapView.Here) DrawRooms(gameTime, spriteBatch, alpha);
        else DrawWorld(spriteBatch, alpha);

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        DrawTab(spriteBatch, _zone.Name.ToUpperInvariant(), _hereTab, _view == MapView.Here, alpha);
        DrawTab(spriteBatch, WorldName, _worldTab, _view == MapView.World, alpha);
        Text.Draw(spriteBatch, _detailFont, HintLine(), _panelBounds.Center.X, _panelBounds.Bottom - FormPanel.Padding - _detailFont.LineSpacing,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        spriteBatch.End();
    }

    /// <summary>For the proof run, which can't press keys: jumps to a room.</summary>
    /// <param name="room">The room id in this zone. Must be one you've visited.</param>
    internal void ProofJump(string room)
    {
        _selectedRoom = _rooms.FindIndex(placed => placed.Room.Id == room);
        Jump();
    }

    /// <summary>For the proof run: selects a place by zone id and travels there.</summary>
    /// <param name="zone">The destination zone. Must be one of the available places.</param>
    internal void ProofTravel(string zone)
    {
        _selected = _destinations.FindIndex(place => place.Id == zone);
        Go();
    }

    /// <summary>Selecting a room with the mouse or arrows, and jumping to it with a click or Enter if allowed.</summary>
    private void HandleRooms(InputState input)
    {
        int was = _selectedRoom;
        int? pointedAt = RoomAt(input.MousePosition);
        if (input.MouseMoved && pointedAt is int hovered) _selectedRoom = hovered;
        if (_previous.Occurred(input)) _selectedRoom = (_selectedRoom + _rooms.Count - 1) % _rooms.Count;
        if (_next.Occurred(input)) _selectedRoom = (_selectedRoom + 1) % _rooms.Count;
        if (_selectedRoom != was) _audio.Play(Sfx.MenuMove);

        if ((_go.Occurred(input) || input.IsNewLeftClick && pointedAt == _selectedRoom) && CanGoTo(_selectedRoom)) Jump();
    }

    /// <summary>Selecting a travel destination with the mouse or arrows, and going there, when opened from a waypoint.</summary>
    private void HandleWorld(InputState input)
    {
        if (_destinations.Count == 0) return;

        int was = _selected;
        int? pointedAt = DestinationAt(input.MousePosition);
        if (input.MouseMoved && pointedAt is int hovered) _selected = hovered;
        if (_previous.Occurred(input)) _selected = (_selected + _destinations.Count - 1) % _destinations.Count;
        if (_next.Occurred(input)) _selected = (_selected + 1) % _destinations.Count;
        if (_selected != was) _audio.Play(Sfx.MenuMove);

        if (_go.Occurred(input) || input.IsNewLeftClick && pointedAt == _selected) Go();
    }

    /// <summary>Closes the map and reports the room to jump to.</summary>
    private void Jump()
    {
        _audio.Play(Sfx.MenuConfirm);
        ExitScreen();
        JumpTo?.Invoke(_rooms[_selectedRoom].Room.Id);
    }

    /// <summary>Closes the map and reports the travel destination.</summary>
    private void Go()
    {
        _audio.Play(Sfx.MenuConfirm);
        ExitScreen();
        TravelTo?.Invoke(_destinations[_selected].Id);
    }

    /// <summary>The bottom hint: the keys for this tab, and whether you can go to the selected room.</summary>
    private string HintLine()
    {
        if (_view == MapView.World)
        {
            if (!_travelling) return string.Format(CultureInfo.InvariantCulture, WorldHint, _zone.Name.ToUpperInvariant());
            if (_destinations.Count == 0) return NowhereHint;
            return string.Format(CultureInfo.InvariantCulture, TravelHint, _destinations[_selected].Name.ToUpperInvariant());
        }

        RoomDefinition picked = _rooms[_selectedRoom].Room;
        if (picked == _here) return HereHint;
        if (!Visited(picked)) return UnvisitedHint;
        if (!CanJump) return BusyHint;
        return string.Format(CultureInfo.InvariantCulture, JumpHint, picked.Name.ToUpperInvariant());
    }

    /// <summary>Draws the zone's rooms: thumbnails, connecting dots, borders, badges and "!"s, your position, and names and zone exits under them.</summary>
    private void DrawRooms(GameTime gameTime, SpriteBatch spriteBatch, float alpha)
    {
        float time = (float)gameTime.TotalGameTime.TotalSeconds;
        bool whole = _thumbScale == MathF.Floor(_thumbScale);

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, whole ? SamplerState.PointClamp : SamplerState.LinearClamp);
        for (int i = 0; i < _rooms.Count; i++)
        {
            Color tint = Visited(_rooms[i].Room) ? Color.White : Unvisited;
            if (_thumbs[i] is Texture2D thumb) spriteBatch.Draw(thumb, _thumbBounds[i], tint * alpha);
            else spriteBatch.Draw(_pixel, _thumbBounds[i], Blank * alpha);
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        foreach ((int from, int to) in _joins) DrawJoin(spriteBatch, from, to, alpha);
        for (int i = 0; i < _rooms.Count; i++)
        {
            RoomDefinition room = _rooms[i].Room;
            Rectangle thumb = _thumbBounds[i];
            Color edge = room == _here ? Palette.Torch : i == _selectedRoom ? Palette.Bone : OtherEdge;
            DrawFrame(spriteBatch, thumb, edge * alpha);

            if (Visited(room)) DrawBadges(spriteBatch, room, thumb, alpha);
            MarkerKind marker = RoomMarkers.In(_zone.Id, room.Id, _game);
            if (marker != MarkerKind.None)
            {
                float bob = MathF.Round((0.5f - 0.5f * MathF.Cos(time * BobRate + i)) * BobHeight * MarkerScale);
                var foot = new Vector2(thumb.Right - BangWidth * MarkerScale, thumb.Top + MarkerCell * MarkerScale + FrameWidth - bob);
                DrawBang(spriteBatch, marker, foot, MarkerScale, alpha);
            }
            if (room == _here) DrawMark(spriteBatch, MapMark.You, thumb.Center.ToVector2(), alpha);
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        for (int i = 0; i < _rooms.Count; i++)
        {
            RoomDefinition room = _rooms[i].Room;
            Rectangle thumb = _thumbBounds[i];
            Color colour = i == _selectedRoom ? Palette.Torch : room == _here ? Palette.Heading : Visited(room) ? Palette.Bone : Palette.Note;
            float y = thumb.Bottom + FrameWidth + NameGap;
            // A name wider than its room plus half the gaps on each side wraps, so it doesn't run into the next one.
            foreach (string row in NameRows(room, thumb))
            {
                Text.Draw(spriteBatch, _detailFont, row, thumb.Center.X, y, colour * alpha, Palette.FormShadow * alpha, centred: true);
                y += _detailFont.LineSpacing;
            }

            foreach (RoomExit exit in room.Exits)
            {
                if (exit.LockedWhy is not null || exit.ToZone == _zone.Id || exit.Side is ExitSide.Up or ExitSide.Down || !exit.Presence.Holds(_game.Flags)) continue;

                bool west = exit.Side == ExitSide.West;
                string text = string.Format(CultureInfo.InvariantCulture, west ? WestLeaving : EastLeaving, LeavingTo(exit).ToUpperInvariant());
                Text.Draw(spriteBatch, _detailFont, text, west ? thumb.Left : thumb.Right, y,
                    Palette.Note * alpha, Palette.FormShadow * alpha, rightAligned: !west);
            }
        }
        spriteBatch.End();
    }

    /// <summary>Draws a room's badges along the bottom of its thumbnail, at each door's position: plain doors only when there's a "!" behind them, locked doors greyed with a padlock, and the "!" of the room behind each.</summary>
    private void DrawBadges(SpriteBatch spriteBatch, RoomDefinition room, Rectangle thumb, float alpha)
    {
        float scale = MathF.Max(1f, MathF.Floor(_thumbScale));
        float size = BadgeCell * scale;
        foreach (RoomDoor door in room.Doors)
        {
            if (!door.Presence.Holds(_game.Flags)) continue;

            bool locked = door.LockedWhy is not null;
            bool leads = door.ToZone is not null && door.ToZone != RoomExit.Back;
            MarkerKind behind = leads ? RoomMarkers.In(door.ToZone, door.ToRoom, _game) : MarkerKind.None;
            if (door.Badge == BadgeKind.Door && behind == MarkerKind.None) continue;

            var at = new Vector2(MathF.Round(thumb.Left + door.Foot.X / room.Width * thumb.Width - size / 2f), MathF.Round(thumb.Bottom - BadgeInset - size));
            var source = new Rectangle((int)door.Badge * BadgeCell, (locked ? LockedBadgeRow : BadgeRow) * BadgeCell, BadgeCell, BadgeCell);
            spriteBatch.Draw(_indicators, at, source, Color.White * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            if (locked)
            {
                var padlock = new Rectangle(PadlockColumn * BadgeCell, BadgeRow * BadgeCell, BadgeCell, BadgeCell);
                spriteBatch.Draw(_indicators, at, padlock, Color.White * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }
            if (behind != MarkerKind.None) DrawBang(spriteBatch, behind, at + new Vector2(size * 0.8f, size * 0.3f), scale, alpha);
        }
    }

    /// <summary>Draws the dots between two connected rooms, center to center, skipping any that would land on a room or its text.</summary>
    private void DrawJoin(SpriteBatch spriteBatch, int from, int to, float alpha)
    {
        Vector2 start = _thumbBounds[from].Center.ToVector2(), end = _thumbBounds[to].Center.ToVector2();
        float length = Vector2.Distance(start, end);
        Vector2 step = (end - start) / length;

        for (float along = DotSpacing / 2f; along < length; along += DotSpacing)
        {
            Vector2 dot = start + step * along;
            bool covered = false;
            for (int i = 0; i < _rooms.Count && !covered; i++) covered = Footprint(i).Contains(dot);
            if (!covered) DrawMark(spriteBatch, MapMark.Dot, dot, alpha);
        }
    }

    /// <summary>Draws the world map: a mark for every visited place, roads between them, known but unvisited places, waypoints, and your position.</summary>
    private void DrawWorld(SpriteBatch spriteBatch, float alpha)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            if (!Discovered(zone) || zone.World is null) continue;

            // Each road once: from a place to any destination that isn't discovered or comes later in the list.
            foreach (string id in ZoneCatalog.Links(zone.Id))
            {
                ZoneDefinition other = ZoneCatalog.Get(id);
                if (!Discovered(other) || string.CompareOrdinal(zone.Id, other.Id) < 0)
                    DrawRoad(spriteBatch, PlaceOf(zone), PlaceOf(other), alpha);
                if (!Discovered(other)) DrawMark(spriteBatch, MapMark.Unknown, PlaceOf(other), alpha);
            }

            DrawMark(spriteBatch, MapMark.Place, PlaceOf(zone), alpha);
            if (zone == _place) DrawMark(spriteBatch, MapMark.Here, PlaceOf(zone), alpha);
            if (HasWaypoint(zone)) DrawMark(spriteBatch, MapMark.Waypoint, PlaceOf(zone) + WaypointOver, alpha);
        }
        if (_destinations.Count > 0) DrawMark(spriteBatch, MapMark.Selected, PlaceOf(_destinations[_selected]), alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            if (!Discovered(zone) || zone.World is null) continue;

            bool picked = _destinations.Count > 0 && _destinations[_selected] == zone;
            Color colour = picked ? Palette.Torch : zone == _place ? Palette.Heading : Palette.Bone;
            Vector2 at = PlaceOf(zone);
            Text.Draw(spriteBatch, _detailFont, zone.Name.ToUpperInvariant(), at.X, at.Y + NameDrop,
                colour * alpha, Palette.FormShadow * alpha, centred: true);
        }
        spriteBatch.End();
    }

    /// <summary>Draws a tab name: bright if it's the current tab, dim if not.</summary>
    private void DrawTab(SpriteBatch spriteBatch, string name, Rectangle tab, bool up, float alpha) =>
        Text.Draw(spriteBatch, _font, name, tab.Center.X, tab.Top, (up ? Palette.Heading : Palette.Note) * alpha,
            Palette.FormShadow * alpha, centred: true);

    /// <summary>Draws a dotted road between two places, stopping short of each.</summary>
    private void DrawRoad(SpriteBatch spriteBatch, Vector2 from, Vector2 to, float alpha)
    {
        float length = Vector2.Distance(from, to);
        int dots = (int)((length - RoadClear * 2f) / DotSpacing);
        Vector2 step = (to - from) / length;

        for (int i = 0; i <= dots; i++)
            DrawMark(spriteBatch, MapMark.Dot, from + step * (RoadClear + i * DotSpacing), alpha);
    }

    /// <summary>Draws one mark from map-marks.png, centered on a point.</summary>
    private void DrawMark(SpriteBatch spriteBatch, MapMark mark, Vector2 centre, float alpha)
    {
        var source = new Rectangle((int)mark * MarkSize, 0, MarkSize, MarkSize);
        var at = new Vector2(MathF.Round(centre.X), MathF.Round(centre.Y));
        spriteBatch.Draw(_marks, at, source, Color.White * alpha, 0f, new Vector2(MarkSize / 2f), MarkScale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws one "!" from markers.png standing on a point.</summary>
    private void DrawBang(SpriteBatch spriteBatch, MarkerKind kind, Vector2 foot, float scale, float alpha)
    {
        var source = new Rectangle(0, ((int)kind - 1) * MarkerCell, MarkerCell, MarkerCell);
        var at = new Vector2(MathF.Round(foot.X), MathF.Round(foot.Y));
        spriteBatch.Draw(_markers, at, source, Color.White * alpha, 0f, new Vector2(MarkerCell / 2f, MarkerCell), scale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws the border around a thumbnail, just outside it.</summary>
    private void DrawFrame(SpriteBatch spriteBatch, Rectangle thumb, Color colour)
    {
        Rectangle outer = thumb;
        outer.Inflate(FrameWidth, FrameWidth);
        spriteBatch.Draw(_pixel, new Rectangle(outer.Left, outer.Top, outer.Width, FrameWidth), colour);
        spriteBatch.Draw(_pixel, new Rectangle(outer.Left, thumb.Bottom, outer.Width, FrameWidth), colour);
        spriteBatch.Draw(_pixel, new Rectangle(outer.Left, thumb.Top, FrameWidth, thumb.Height), colour);
        spriteBatch.Draw(_pixel, new Rectangle(thumb.Right, thumb.Top, FrameWidth, thumb.Height), colour);
    }

    /// <summary>A room's screen area including its border and two text rows, which the connecting dots avoid.</summary>
    private Rectangle Footprint(int index)
    {
        Rectangle thumb = _thumbBounds[index];
        thumb.Inflate(FrameWidth * 2, FrameWidth * 2);
        thumb.Height += (int)(NameGap + _detailFont.LineSpacing * 2);
        return thumb;
    }

    /// <summary>The room thumbnail under the mouse, or null.</summary>
    private int? RoomAt(Point mouse)
    {
        for (int i = 0; i < _thumbBounds.Length; i++)
            if (_thumbBounds[i].Contains(mouse)) return i;
        return null;
    }

    /// <summary>The travel destination under the mouse, or null.</summary>
    private int? DestinationAt(Point mouse)
    {
        for (int i = 0; i < _destinations.Count; i++)
            if (Vector2.Distance(mouse.ToVector2(), PlaceOf(_destinations[i])) <= PickReach) return i;
        return null;
    }

    /// <summary>A zone's position on the world tab, in screen pixels. Only for zones shown on it.</summary>
    private Vector2 PlaceOf(ZoneDefinition zone) => new(
        _area.Center.X - ZoneCatalog.WorldWidth / 2f + zone.World.Value.X,
        _area.Center.Y - ZoneCatalog.WorldHeight / 2f + zone.World.Value.Y);

    /// <summary>Whether you can jump to a room: visited, not the current one, and jumping is allowed.</summary>
    private bool CanGoTo(int index) => CanJump && _rooms[index].Room != _here && Visited(_rooms[index].Room);

    /// <summary>Whether you've visited a room in this zone. The current room always counts, whatever the save says.</summary>
    private bool Visited(RoomDefinition room) => room == _here || _game.Visited.Contains(_zone.Id + "/" + room.Id);

    /// <summary>Whether any room in a zone has been entered, which puts it on the world map.</summary>
    private bool Discovered(ZoneDefinition zone)
    {
        foreach (RoomDefinition room in zone.Rooms)
            if (_game.Visited.Contains(zone.Id + "/" + room.Id)) return true;
        return false;
    }

    /// <summary>Whether a zone's waypoint has been found, in whichever room it's in.</summary>
    private bool HasWaypoint(ZoneDefinition zone)
    {
        foreach (RoomDefinition room in zone.Rooms)
            foreach (MapInteractable thing in room.Things)
                if (thing.Kind == InteractableKind.Waypoint && _game.Waypoints.Contains(zone.Id + "/" + thing.Id)) return true;
        return false;
    }

    /// <summary>Where a zone exit leads, for the label under its room: the destination zone, or back where you came in from.</summary>
    private string LeavingTo(RoomExit exit)
    {
        if (exit.ToZone != RoomExit.Back) return ZoneCatalog.Get(exit.ToZone).Name;
        return _game.BackZone is string back && ZoneCatalog.Contains(back) ? ZoneCatalog.Get(back).Name : OutLabel;
    }

    /// <summary>A room's thumbnail, or null if it has none.</summary>
    private Texture2D Thumbnail(RoomDefinition room)
    {
        try
        {
            return _content.Load<Texture2D>($"Rooms/{room.Paint}/thumb");
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>Centers the panel, positions the tabs, content area and hint inside it, and fits the rooms into the area.</summary>
    private void LayOut()
    {
        _panelBounds = new Rectangle(
            (LegendQuestGame.ScreenWidth - PanelWidth) / 2,
            (LegendQuestGame.ScreenHeight - PanelHeight) / 2,
            PanelWidth,
            PanelHeight);

        int tabsTop = _panelBounds.Top + FormPanel.Padding;
        Vector2 here = _font.MeasureString(_zone.Name.ToUpperInvariant());
        Vector2 world = _font.MeasureString(WorldName);
        float left = _panelBounds.Center.X - (here.X + TabGap + world.X) / 2f;

        _hereTab = new Rectangle((int)left, tabsTop, (int)here.X, _font.LineSpacing);
        _worldTab = new Rectangle((int)(left + here.X + TabGap), tabsTop, (int)world.X, _font.LineSpacing);

        int areaTop = (int)(tabsTop + _font.LineSpacing + AreaGap);
        int areaBottom = (int)(_panelBounds.Bottom - FormPanel.Padding - _detailFont.LineSpacing - AreaGap);
        _area = new Rectangle(_panelBounds.Left + FormPanel.Padding, areaTop, PanelWidth - FormPanel.Padding * 2, areaBottom - areaTop);

        LayOutRooms();
    }

    /// <summary>A room's name under its thumbnail, wrapped to stay within the thumbnail plus half the gap on each side (at most two rows, as LayOutRooms allows).</summary>
    private List<string> NameRows(RoomDefinition room, Rectangle thumb)
    {
        List<string> rows = Text.Wrap(room.Name.ToUpperInvariant(), _detailFont, thumb.Width + RoomGap.X - FrameWidth * 2);
        if (rows.Count > NameRowsMost) rows = new List<string> { string.Join(" ", rows.GetRange(0, NameRowsMost - 1)), string.Join(" ", rows.GetRange(NameRowsMost - 1, rows.Count - NameRowsMost + 1)) };
        return rows;
    }

    /// <summary>Picks the thumbnail scale (the largest whole scale up to ThumbMaxScale that fits, or smaller if needed) and positions each room, centering the grid in the area.</summary>
    private void LayOutRooms()
    {
        int columns = 0, rows = 0;
        foreach ((_, Point cell) in _rooms)
        {
            columns = Math.Max(columns, cell.X + 1);
            rows = Math.Max(rows, cell.Y + 1);
        }

        // Up to two rows of name, plus the exit line under them.
        float writing = FrameWidth + NameGap + _detailFont.LineSpacing * (NameRowsMost + 1);
        float spareWidth = _area.Width - (columns - 1) * RoomGap.X - columns * FrameWidth * 2f;
        float spareHeight = _area.Height - (rows - 1) * RoomGap.Y - rows * (writing + FrameWidth);
        float fit = MathF.Min(spareWidth / (columns * ThumbSize.X), spareHeight / (rows * ThumbSize.Y));
        _thumbScale = fit >= 1f ? MathF.Min(MathF.Floor(fit), ThumbMaxScale) : fit;

        int width = (int)(ThumbSize.X * _thumbScale), height = (int)(ThumbSize.Y * _thumbScale);
        int stepX = width + FrameWidth * 2 + RoomGap.X, stepY = (int)(height + FrameWidth + writing + RoomGap.Y);
        int gridWidth = columns * stepX - RoomGap.X, gridHeight = rows * stepY - RoomGap.Y;
        int originX = _area.Center.X - gridWidth / 2 + FrameWidth, originY = _area.Center.Y - gridHeight / 2 + FrameWidth;

        _thumbBounds = new Rectangle[_rooms.Count];
        for (int i = 0; i < _rooms.Count; i++)
        {
            Point cell = _rooms[i].Cell;
            _thumbBounds[i] = new Rectangle(originX + cell.X * stepX, originY + cell.Y * stepY, width, height);
        }
    }

    /// <summary>Places every room in a zone on a grid by how they connect, starting from the first, and lists them row by row, top to bottom.</summary>
    private static List<(RoomDefinition Room, Point Cell)> Arrange(ZoneDefinition zone)
    {
        var cells = new Dictionary<RoomDefinition, Point>();
        var taken = new HashSet<Point>();
        var queue = new Queue<RoomDefinition>();

        void Put(RoomDefinition room, Point cell)
        {
            cells[room] = cell;
            taken.Add(cell);
            queue.Enqueue(room);
        }

        // The first free cell along a row: in the direction it was going for an edge exit, or alternating sides otherwise.
        Point Free(Point wanted, int along)
        {
            for (int i = 0; ; i++)
            {
                int offset = along != 0 ? along * i : (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);
                var cell = new Point(wanted.X + offset, wanted.Y);
                if (!taken.Contains(cell)) return cell;
            }
        }

        foreach (RoomDefinition start in zone.Rooms)
        {
            if (cells.ContainsKey(start)) continue;

            // The first room starts the grid, and any unconnected room starts a new row below everything so far.
            int row = 0;
            foreach (Point cell in taken) row = Math.Max(row, cell.Y + 1);
            Put(start, new Point(0, row));

            while (queue.Count > 0)
            {
                RoomDefinition room = queue.Dequeue();
                foreach ((string to, Point step) in JoinsOf(zone, room))
                {
                    RoomDefinition next = zone.Room(to);
                    if (cells.ContainsKey(next)) continue;

                    Point from = cells[room];
                    Put(next, Free(new Point(from.X + step.X, from.Y + step.Y), step.Y == 0 ? step.X : 0));
                }
            }
        }

        // Shift the grid to start at 0, 0, whichever way the rooms spread from the first.
        int left = int.MaxValue, top = int.MaxValue;
        foreach (Point cell in cells.Values)
        {
            left = Math.Min(left, cell.X);
            top = Math.Min(top, cell.Y);
        }

        var placed = new List<(RoomDefinition Room, Point Cell)>();
        foreach ((RoomDefinition room, Point cell) in cells) placed.Add((room, new Point(cell.X - left, cell.Y - top)));
        placed.Sort((a, b) => a.Cell.Y != b.Cell.Y ? a.Cell.Y.CompareTo(b.Cell.Y) : a.Cell.X.CompareTo(b.Cell.X));
        return placed;
    }

    /// <summary>Where a room's exits and doors lead within its zone, and the grid direction for each: edge exits along the row, stairs a row up or down, doors a row down.</summary>
    private static IEnumerable<(string To, Point Step)> JoinsOf(ZoneDefinition zone, RoomDefinition room)
    {
        foreach (RoomExit exit in room.Exits)
        {
            if (exit.ToZone != zone.Id) continue;
            yield return (exit.ToRoom, exit.Side switch
            {
                ExitSide.West => new Point(-1, 0),
                ExitSide.East => new Point(1, 0),
                ExitSide.Up => new Point(0, -1),
                _ => new Point(0, 1),
            });
        }
        foreach (RoomDoor door in room.Doors)
            if (door.ToZone == zone.Id) yield return (door.ToRoom, new Point(0, 1));
    }
}
