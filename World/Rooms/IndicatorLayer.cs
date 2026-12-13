using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Collisions;
using LegendQuest.Components;

namespace LegendQuest.World;

/// <summary>
/// The marks that make a room readable (12-rooms §2): a badge and plaque over each door, chevrons at
/// the floor ends and stairs with a label for where they go, names over heads, a glint on anything
/// still unused, and everything at once while Alt is held.
/// </summary>
/// <remarks>
/// <para>A badge floats BadgeLift above its doorway: always for a shop, inn, trainer or story place,
/// and for a plain door only on hover, with Alt, or when someone inside has something for you. A
/// locked door or exit is washed lavender with a padlock and shows why on hover. A small "!" over a
/// badge or next to an end's chevrons is the marker of the room beyond. An end's label shows on
/// hover or within LabelReach, with a compass if it leads elsewhere on the world map; a stair's only
/// on hover. A townsperson's name only shows on hover, and nobody's shows while their head is off
/// screen.</para>
/// <para>Everything is laid out in the frame's OverheadSpace, so it keeps off the HUD and the prompt.
/// Plaques and labels stay over their door or exit but are kept on screen and off the party cards,
/// and hidden under a toast. Names move out of the way of what's already there, and are left out
/// if they'd have to go too far.</para>
/// <para>Drawn in screen space over the room and its darkness, so it shows in the dark too. The
/// camera is locked at ZoneCatalog.RoomScale in a room, so a canvas pixel is a screen pixel; sizes
/// here are both, and DoorAt and ChevronAt divide by RoomScale to test in world pixels. The art is
/// indicators.png and markers.png, point sampled at 3x like the rest of the UI (2x for an inline
/// icon). Text is linear sampled over the soft smudge used behind overhead text. So LayOut works out
/// everything first, then Draw draws smudges, art and text, each in its own batch.</para>
/// </remarks>
public sealed class IndicatorLayer
{
    /// <summary>Cell size in indicators.png and the positions in it. Must match INDICATOR and the columns in tools/generate_ui.py.</summary>
    private const int Cell = 18;
    private const int BadgeRow = 0;
    private const int ChevronRow = 2;
    private const int PadlockColumn = 13;
    private const int CompassColumn = 14;
    private const int GlintColumn = 4;
    private const int GlintFrames = 4;
    private const int PlaqueColumn = 8;
    private const int OutlineColumn = 9;

    /// <summary>Nine-slice size for the plaque and doorway outline, each in the top left of its cell. Must match PLAQUE and PLAQUE_CORNER.</summary>
    private const int PlaqueFrame = 12;
    private const int PlaqueCorner = 4;

    /// <summary>Cell size in markers.png and the width of its "!". Must match MARKER and BANG_WIDTH.</summary>
    private const int MarkerCell = 14;
    private const int BangWidth = 8;

    /// <summary>Art scale: same as the rest of the UI, smaller for an inline icon.</summary>
    private const float Scale = 3f;
    private const float InlineScale = 2f;

    /// <summary>Badge and plaque layout: plaque bottom height above the doorway, plaque height, padding around the name, badge size, and how far the badge overlaps the plaque's top edge.</summary>
    private const int BadgeLift = 30;
    private const int PlaqueHeight = (int)(PlaqueFrame * Scale);
    private const int PlaqueRoom = 18;
    private const int BadgeSize = (int)(Cell * Scale);
    private const int BadgeOverlap = 6;

    /// <summary>Chevron positions: outer one's inset from an end and inner one's inset from that; for a stair, the lower one's height above the floor's back edge and the upper one's above that.</summary>
    private const float EdgeInset = 40f;
    private const float EdgeSpacing = 40f;
    private const float StairLift = 36f;
    private const float StairSpacing = 34f;

    /// <summary>Chevron pulse toward the exit: speed, lag between inner and outer, minimum fade, and nudge distance.</summary>
    private const float PulseRate = 3f;
    private const float PulseLag = 1.1f;
    private const float PulseFloor = 0.45f;
    private const float PulseNudge = 4f;

    /// <summary>How close you must be to an end for its label to show without hover: 300 canvas pixels, in world pixels.</summary>
    private const float LabelReach = 300f / ZoneCatalog.RoomScale;

    /// <summary>Exit hover area: for an end, how far in and how high above the floor's back edge (covering the label); for a stair, how far either side of its foot and how far above and below the floor's back edge.</summary>
    private const float EdgeHitWidth = 160f;
    private const float EdgeHitAbove = 100f;
    private const float StairHitHalf = 80f;
    private const float StairHitAbove = 130f;
    private const float StairHitBelow = 48f;

    /// <summary>Text layout: an end label's inset from the room end, gap between a label and what it's over, wrap width for a locked reason, gap between icon and text, and gap under a name plate.</summary>
    private const float LabelInset = 16f;
    private const float LabelGap = 10f;
    private const float WhyWidth = 340f;
    private const float IconGap = 6f;
    private const float PlateGap = 6f;

    /// <summary>Space a name plate takes over a head, in screen pixels. Markers and speech lines go this much higher to clear it.</summary>
    public const int PlateRoom = 48;

    /// <summary>How far a name can move out of the way before it's left out: three names' worth, across plus up, in screen pixels.</summary>
    private const int NameReach = PlateRoom * 3;

    /// <summary>Hover area under the top of a head for showing a townsperson's name, in world pixels: half-width and depth.</summary>
    private static readonly Vector2 FigureReach = new(8f, 44f);

    /// <summary>Glint timing: seconds per cycle, frame length, phase offset per world pixel, and the frame held while Alt is held.</summary>
    private const float GlintCycle = 3f;
    private const float GlintFrameTime = 0.11f;
    private const float GlintStagger = 0.37f;
    private const int GlintFull = 2;

    /// <summary>Bob for the small "!"s, like the overhead markers: height in art pixels, speed, and phase offset per world pixel.</summary>
    private const float BobHeight = 2f;
    private const float BobRate = 2.4f;
    private const float BobStagger = 0.05f;

    /// <summary>How far a badge's "!" reaches above the badge at the top of its bob, in screen pixels.</summary>
    private const int BangRise = (int)(MarkerCell * InlineScale / 2f + BobHeight * InlineScale);

    /// <summary>End labels for opening the world map, going back the way you came, and a locked exit with no label in the zone file.</summary>
    private const string TravelLabel = "Travel";
    private const string OutLabel = "Out";
    private const string LockedLabel = "No way through";

    /// <summary>Name plate colors: blue for vendors and trainers, red for anyone with an event.</summary>
    private static readonly Color PlateBlue = new(156, 198, 248);
    private static readonly Color PlateRed = new(246, 134, 124);

    /// <summary>Color of the outline around a hovered doorway.</summary>
    private static readonly Color OutlineLight = new(255, 226, 170);

    /// <summary>Smudge color behind text, and how far it spreads.</summary>
    private static readonly Color Backing = Palette.Shadow;
    private static readonly Vector2 BackingSpread = new(14f, 6f);

    /// <summary>This frame's layout: smudges, nine-sliced plaques and outlines, other art, and text.</summary>
    private readonly List<Rectangle> _backings = new();
    private readonly List<(Rectangle Destination, int Column, int Row, Color Tint)> _slices = new();
    private readonly List<(Texture2D Sheet, Rectangle Source, Vector2 At, float Scale, Color Tint)> _sprites = new();
    private readonly List<(string Text, Vector2 At, Color Colour)> _lines = new();

    private Texture2D _sheet;
    private Texture2D _markers;
    private Texture2D _glow;
    private SpriteFont _font;

    /// <summary>Loads the art, the smudge glow, and the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    public void LoadContent(ContentManager content)
    {
        _sheet = content.Load<Texture2D>("indicators");
        _markers = content.Load<Texture2D>("markers");
        _glow = content.Load<Texture2D>("glow");
        _font = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Lays out everything for a room this frame in the screen's shared space. Draw draws it.</summary>
    /// <param name="camera">The room camera, for screen positions.</param>
    /// <param name="frame">The room and its contents this frame.</param>
    /// <param name="gameTime">Frame timing, for the pulse, glints and bob.</param>
    /// <param name="space">What's on screen already. Plaques, labels and names are added to it.</param>
    public void LayOut(Camera2D camera, IndicatorFrame frame, GameTime gameTime, OverheadSpace space)
    {
        _backings.Clear();
        _slices.Clear();
        _sprites.Clear();
        _lines.Clear();
        float time = (float)gameTime.TotalGameTime.TotalSeconds;

        RoomExit pointedExit = ChevronAt(frame.Room, frame.Flags, frame.Mouse);
        RoomDoor pointedDoor = DoorAt(frame.Room, frame.Flags, frame.Mouse);
        foreach (Vector2 at in frame.Glints) LayOutGlint(camera, at, frame.ShowAll, time);
        foreach (RoomExit exit in frame.Room.Exits)
            if (exit.Presence.Holds(frame.Flags)) LayOutExit(camera, frame, exit, exit == pointedExit, time, space);
        foreach (RoomDoor door in frame.Room.Doors)
            if (door.Presence.Holds(frame.Flags)) LayOutDoor(camera, frame, door, door == pointedDoor, time, space);
        // Nearest first (lowest on the floor), so the one further back is the one whose name moves.
        foreach ((string Name, Vector2 Head, MarkerKind Marker, BadgeKind? Badge, bool Named, bool Hostile) plate in frame.Plates.OrderByDescending(p => p.Head.Y))
            LayOutPlate(camera, frame, plate, space);
    }

    /// <summary>Draws what LayOut laid out. Begins and ends its own batches in screen space, so call it between batches.</summary>
    /// <param name="spriteBatch">The SpriteBatch to draw with.</param>
    /// <param name="alpha">The screen's fade-in amount.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        foreach (Rectangle area in _backings) Text.DrawBacking(spriteBatch, _glow, area, (int)BackingSpread.X, Backing * alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        foreach ((Rectangle destination, int column, int row, Color tint) in _slices)
            NineSlice.Draw(spriteBatch, _sheet, destination, new Point(column * Cell, row * Cell), PlaqueFrame, PlaqueCorner, Scale, tint * alpha, 0f);
        foreach ((Texture2D sheet, Rectangle source, Vector2 at, float scale, Color tint) in _sprites)
            spriteBatch.Draw(sheet, at, source, tint * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        foreach ((string text, Vector2 at, Color colour) in _lines)
            Text.Draw(spriteBatch, _font, text, at.X, at.Y, colour * alpha, Palette.Shadow * alpha);
        spriteBatch.End();
    }

    /// <summary>The door under the mouse: its doorway, or its badge, plaque and the gap down to the doorway, so the mouse can move between them. Only doors that exist count, locked ones included. Needs LoadContent first, since the plaque width depends on the name.</summary>
    /// <param name="room">The room.</param>
    /// <param name="flags">The game's flags, for which doors exist.</param>
    /// <param name="world">The point in world pixels.</param>
    /// <returns>The door, or null.</returns>
    public RoomDoor DoorAt(RoomDefinition room, ISet<string> flags, Vector2 world)
    {
        const float toWorld = 1f / ZoneCatalog.RoomScale;
        foreach (RoomDoor door in room.Doors)
        {
            if (!door.Presence.Holds(flags)) continue;
            if (Inside(door.Area, world)) return door;

            (Rectangle plaque, Rectangle badge) = BadgeLayout(door);
            float x = world.X - (door.Area.X + door.Area.Width / 2f), y = world.Y - door.Area.Top;
            if (x >= Math.Min(plaque.Left, badge.Left) * toWorld && x <= Math.Max(plaque.Right, badge.Right) * toWorld
                && y >= badge.Top * toWorld && y <= 0f)
                return door;
        }
        return null;
    }

    /// <summary>The exit whose chevrons are under the mouse: the floor stretch at an end and the label area above it, or around a stair. Only exits that exist count, locked ones included.</summary>
    /// <param name="room">The room.</param>
    /// <param name="flags">The game's flags, for which exits exist.</param>
    /// <param name="world">The point in world pixels.</param>
    /// <returns>The exit, or null.</returns>
    public RoomExit ChevronAt(RoomDefinition room, ISet<string> flags, Vector2 world)
    {
        const float toWorld = 1f / ZoneCatalog.RoomScale;
        foreach (RoomExit exit in room.Exits)
        {
            if (!exit.Presence.Holds(flags)) continue;

            if (exit.Side is ExitSide.Up or ExitSide.Down)
            {
                float back = room.BackEdgeAt(exit.X);
                if (MathF.Abs(world.X - exit.X) <= StairHitHalf * toWorld
                    && world.Y >= back - StairHitAbove * toWorld && world.Y <= back + StairHitBelow * toWorld)
                    return exit;
            }
            else if (MathF.Abs(world.X - exit.X) <= EdgeHitWidth * toWorld
                && world.Y >= room.BackEdgeAt(world.X) - EdgeHitAbove * toWorld && world.Y <= room.FrontEdgeAt(world.X))
            {
                return exit;
            }
        }
        return null;
    }

    /// <summary>Lays out a door's badge and plaque, plus its outline on hover and its locked reason on hover. No plaque while the door is off screen or the plaque would be on the HUD.</summary>
    private void LayOutDoor(Camera2D camera, IndicatorFrame frame, RoomDoor door, bool pointed, float time, OverheadSpace space)
    {
        bool locked = door.LockedWhy is not null;
        MarkerKind behind = Leads(door.ToZone) ? frame.MarkerBehind(door.ToZone, door.ToRoom) : MarkerKind.None;

        if (pointed)
        {
            Vector2 from = camera.ToScreen(new Vector2(door.Area.Left, door.Area.Top));
            Vector2 to = camera.ToScreen(new Vector2(door.Area.Right, door.Area.Bottom));
            var outline = new Rectangle((int)MathF.Round(from.X), (int)MathF.Round(from.Y), (int)MathF.Round(to.X - from.X), (int)MathF.Round(to.Y - from.Y));
            _slices.Add((outline, OutlineColumn, ChevronRow, OutlineLight * (0.75f + 0.25f * Wave(time, 0f))));
        }

        if (door.Badge == BadgeKind.Door && !pointed && !frame.ShowAll && behind == MarkerKind.None) return;

        Vector2 top = camera.ToScreen(new Vector2(door.Area.X + door.Area.Width / 2f, door.Area.Top));
        if (!OnScreen(top.X)) return;
        var at = new Point((int)MathF.Round(top.X), (int)MathF.Round(top.Y));
        (Rectangle plaque, Rectangle badge) = BadgeLayout(door);
        plaque.Offset(at);
        badge.Offset(at);

        // The plaque, badge and the "!" bobbing on it move together, sideways onto the screen and off the cards.
        Rectangle whole = Rectangle.Union(plaque, badge), placed = whole;
        if (behind != MarkerKind.None) placed = whole = new Rectangle(whole.X, whole.Y - BangRise, whole.Width, whole.Height + BangRise);
        if (!space.Pin(ref placed)) return;
        Point shift = placed.Location - whole.Location;
        plaque.Offset(shift);
        badge.Offset(shift);

        Color look = locked ? Palette.LockedMark : Color.White;
        _slices.Add((plaque, PlaqueColumn, ChevronRow, look));
        _sprites.Add((_sheet, CellOf((int)door.Badge, BadgeRow), badge.Location.ToVector2(), Scale, look));
        if (locked) _sprites.Add((_sheet, CellOf(PadlockColumn, BadgeRow), badge.Location.ToVector2(), Scale, Palette.Note));
        if (behind != MarkerKind.None)
            AddBang(behind, new Vector2(badge.Right - BadgeSize / 4f, badge.Top + MarkerCell * InlineScale / 2f), Bob(time, door.Area.X));

        string name = door.Name.ToUpperInvariant();
        float width = _font.MeasureString(name).X;
        _lines.Add((name, new Vector2(MathF.Round(plaque.Center.X - width / 2f), MathF.Round(plaque.Center.Y - _font.LineSpacing / 2f)),
            locked ? Palette.Note : Palette.Bone));

        if (locked && pointed) AddWhy(door.LockedWhy, badge.Center.X, badge.Top - LabelGap, space);
    }

    /// <summary>Lays out an exit's chevrons (pulsing, or washed lavender and still with a padlock if locked), the "!" for the room beyond, and its label and reason when shown.</summary>
    private void LayOutExit(Camera2D camera, IndicatorFrame frame, RoomExit exit, bool pointed, float time, OverheadSpace space)
    {
        RoomDefinition room = frame.Room;
        bool stair = exit.Side is ExitSide.Up or ExitSide.Down;
        bool locked = exit.LockedWhy is not null;
        const float half = Cell * Scale / 2f;

        // Screen positions of the two chevrons (inner first, so the pulse runs outward), the exit
        // direction, and the x the label lines up with.
        Vector2 inner, outer, way;
        float anchor;
        if (stair)
        {
            Vector2 foot = camera.ToScreen(new Vector2(exit.X, room.BackEdgeAt(exit.X)));
            Vector2 lower = foot - new Vector2(0f, StairLift), upper = lower - new Vector2(0f, StairSpacing);
            bool up = exit.Side == ExitSide.Up;
            (inner, outer) = up ? (lower, upper) : (upper, lower);
            way = up ? -Vector2.UnitY : Vector2.UnitY;
            anchor = foot.X;
        }
        else
        {
            float inward = exit.Side == ExitSide.East ? -1f : 1f;
            float sample = exit.X + inward * (EdgeInset + EdgeSpacing / 2f) / ZoneCatalog.RoomScale;
            Vector2 edge = camera.ToScreen(new Vector2(exit.X, (room.BackEdgeAt(sample) + room.FrontEdgeAt(sample)) / 2f));
            outer = edge + new Vector2(inward * EdgeInset, 0f);
            inner = outer + new Vector2(inward * EdgeSpacing, 0f);
            way = new Vector2(-inward, 0f);
            anchor = edge.X + inward * LabelInset;
        }

        Rectangle source = CellOf(ChevronColumn(exit.Side), ChevronRow);
        if (locked)
        {
            AddCell(source, inner, Palette.LockedMark);
            AddCell(source, outer, Palette.LockedMark);
            AddCell(CellOf(PadlockColumn, BadgeRow), inner, Palette.Note);
        }
        else
        {
            Vector2 nudge = way * MathF.Round(PulseNudge * Wave(time, 0f));
            AddCell(source, inner + nudge, Color.White * (PulseFloor + (1f - PulseFloor) * Wave(time, 0f)));
            AddCell(source, outer + nudge, Color.White * (PulseFloor + (1f - PulseFloor) * Wave(time, PulseLag)));
        }

        MarkerKind behind = Leads(exit.ToZone) ? frame.MarkerBehind(exit.ToZone, exit.ToRoom) : MarkerKind.None;
        if (behind != MarkerKind.None)
        {
            // Next to the chevrons, on the side away from the exit: to the right of a stair's.
            Vector2 middle = (inner + outer) / 2f;
            float aside = half + BangWidth * InlineScale;
            Vector2 beside = stair ? middle + new Vector2(aside, 0f) : inner - way * aside;
            AddBang(behind, beside + new Vector2(0f, MarkerCell * InlineScale / 2f), Bob(time, exit.X));
            space.Take(CellArea(beside));
        }
        // Nothing floats over the chevrons, pulse included.
        space.Take(Rectangle.Union(CellArea(inner), CellArea(outer)));

        bool near = !stair && MathF.Abs(frame.Leader.X - exit.X) <= LabelReach;
        if (!pointed && !near && !frame.ShowAll) return;
        // With Alt held, the far end's label stays off screen with its chevrons instead of sticking to the edge.
        if (!OnScreen(anchor)) return;

        // The label above the chevrons, inset from the room end, with the compass in front for an exit
        // elsewhere on the world map, and a locked reason above that.
        string label = LabelOf(room, exit).ToUpperInvariant();
        bool compass = !locked && (exit.Travel || exit.ToZone != room.ZoneId && Leads(exit.ToZone) && ZoneCatalog.Get(exit.ToZone).World is not null);
        float icon = compass ? Cell * InlineScale + IconGap : 0f;
        float width = icon + _font.MeasureString(label).X;
        float height = compass ? Cell * InlineScale : _font.LineSpacing;
        float left = stair ? anchor - width / 2f : exit.Side == ExitSide.East ? anchor - width : anchor;
        float top = MathF.Min(inner.Y, outer.Y) - half - LabelGap - height;
        if (PinLine(label, left, top, width, height, icon, locked ? Palette.Note : Palette.Bone, space) is not float moved) return;
        left = moved;
        if (compass) _sprites.Add((_sheet, CellOf(CompassColumn, BadgeRow), new Vector2(MathF.Round(left), MathF.Round(top)), InlineScale, Color.White));

        if (locked && pointed) AddWhy(exit.LockedWhy, left + width / 2f, top - BackingSpread.Y - LabelGap, space);
    }

    /// <summary>Lays out one glint: its current twinkle frame, or its brightest frame while Alt is held.</summary>
    private void LayOutGlint(Camera2D camera, Vector2 at, bool showAll, float time)
    {
        int frame = GlintFull;
        if (!showAll)
        {
            frame = (int)((time + at.X * GlintStagger) % GlintCycle / GlintFrameTime);
            if (frame >= GlintFrames) return;
        }

        // The star's center is the pixel just up and left of the cell's center.
        Vector2 screen = camera.ToScreen(at) - new Vector2(Cell / 2 - 0.5f) * Scale;
        _sprites.Add((_sheet, CellOf(GlintColumn + frame, ChevronRow), new Vector2(MathF.Round(screen.X), MathF.Round(screen.Y)), Scale, Color.White));
    }

    /// <summary>Lays out a name over a head, if it shows and there's room. In front of it go the "!" if they have a marker and the badge if they're a vendor or trainer, with the name in their color.</summary>
    private void LayOutPlate(Camera2D camera, IndicatorFrame frame, (string Name, Vector2 Head, MarkerKind Marker, BadgeKind? Badge, bool Named, bool Hostile) plate, OverheadSpace space)
    {
        Vector2 mouse = frame.Mouse;
        bool pointed = MathF.Abs(mouse.X - plate.Head.X) <= FigureReach.X && mouse.Y >= plate.Head.Y && mouse.Y <= plate.Head.Y + FigureReach.Y;
        if (!plate.Named && !pointed && !frame.ShowAll) return;

        string name = plate.Name.ToUpperInvariant();
        Color colour = plate.Hostile ? PlateRed : plate.Marker switch
        {
            MarkerKind.Quest => Palette.Gold,
            MarkerKind.Event => PlateRed,
            _ => plate.Badge is null ? Palette.Bone : PlateBlue,
        };

        float bang = plate.Marker != MarkerKind.None ? BangWidth * InlineScale + IconGap : 0f;
        float badge = plate.Badge is not null ? Cell * InlineScale + IconGap : 0f;
        float width = bang + badge + _font.MeasureString(name).X;
        float height = plate.Badge is not null || plate.Marker != MarkerKind.None ? Cell * InlineScale : _font.LineSpacing;

        // Nobody's name shows while their head is off screen, so it never sticks to the edge over someone else.
        Vector2 head = camera.ToScreen(plate.Head);
        if (!OnScreen(head.X)) return;

        // A name moves clear of anything in its way, and is left out if that takes it too far from the head.
        float left = head.X - width / 2f;
        float top = head.Y - PlateGap - BackingSpread.Y - height;
        Rectangle box = LineBox(left, top, width, height);
        if (space.Fit(box, NameReach) is not Rectangle placed) return;
        left += placed.X - box.X;
        top += placed.Y - box.Y;
        AddLine(name, left, top, width, height, bang + badge, colour);
        if (plate.Marker != MarkerKind.None)
            AddBang(plate.Marker, new Vector2(MathF.Round(left) + BangWidth * InlineScale / 2f, MathF.Round(top) + height / 2f + MarkerCell * InlineScale / 2f), 0f);
        if (plate.Badge is BadgeKind kind)
            _sprites.Add((_sheet, CellOf((int)kind, BadgeRow), new Vector2(MathF.Round(left + bang), MathF.Round(top)), InlineScale, Color.White));
    }

    /// <summary>The space a line and its smudge take, as AddLine lays it out, plus half the smudge's soft spread on each side so two lines never touch.</summary>
    private static Rectangle LineBox(float left, float top, float width, float height) =>
        new((int)MathF.Round(left - BackingSpread.X / 2f), (int)(MathF.Round(top) - BackingSpread.Y), (int)MathF.Ceiling(width + BackingSpread.X), (int)(height + BackingSpread.Y * 2f));

    /// <summary>Adds a line that stays where it's put, only moved sideways onto the screen and off the cards.</summary>
    /// <returns>Its left edge after moving, or null if it would be on the HUD and is left out.</returns>
    private float? PinLine(string text, float left, float top, float width, float height, float icons, Color colour, OverheadSpace space)
    {
        Rectangle box = LineBox(left, top, width, height), placed = box;
        if (!space.Pin(ref placed)) return null;
        left += placed.X - box.X;
        AddLine(text, left, top, width, height, icons, colour);
        return left;
    }

    /// <summary>Adds a line of text on its smudge, after space for any icons in front, vertically centered.</summary>
    private void AddLine(string text, float left, float top, float width, float height, float icons, Color colour)
    {
        left = MathF.Round(left);
        top = MathF.Round(top);
        _backings.Add(new Rectangle((int)left, (int)(top - BackingSpread.Y), (int)width, (int)(height + BackingSpread.Y * 2f)));
        _lines.Add((text, new Vector2(left + icons, MathF.Round(top + (height - _font.LineSpacing) / 2f)), colour));
    }

    /// <summary>Adds a locked reason, wrapped and centered over a point with its last row ending there, kept on screen.</summary>
    private void AddWhy(string why, float centre, float bottom, OverheadSpace space)
    {
        List<string> rows = Text.Wrap(why, _font, WhyWidth);
        for (int i = 0; i < rows.Count; i++)
        {
            float width = _font.MeasureString(rows[i]).X;
            float top = bottom - (rows.Count - i) * _font.LineSpacing;
            PinLine(rows[i], centre - width / 2f, top, width, _font.LineSpacing, 0f, Palette.Narration, space);
        }
    }

    /// <summary>The area of one indicators.png cell at 3x centered on a screen point, with room for the pulse's nudge.</summary>
    private static Rectangle CellArea(Vector2 centre)
    {
        var area = new Rectangle((int)MathF.Round(centre.X - Cell * Scale / 2f), (int)MathF.Round(centre.Y - Cell * Scale / 2f), (int)(Cell * Scale), (int)(Cell * Scale));
        area.Inflate((int)PulseNudge, (int)PulseNudge);
        return area;
    }

    /// <summary>Whether an x on screen is inside the screen.</summary>
    private static bool OnScreen(float x) => x >= 0f && x < LegendQuestGame.ScreenWidth;

    /// <summary>Adds one indicators.png cell at 3x, centered on a screen point.</summary>
    private void AddCell(Rectangle source, Vector2 centre, Color tint)
    {
        Vector2 at = centre - new Vector2(Cell * Scale / 2f);
        _sprites.Add((_sheet, source, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), Scale, tint));
    }

    /// <summary>Adds a small "!" from markers.png standing on a point, raised by its bob.</summary>
    private void AddBang(MarkerKind kind, Vector2 foot, float bob)
    {
        var at = new Vector2(MathF.Round(foot.X - MarkerCell * InlineScale / 2f), MathF.Round(foot.Y - MarkerCell * InlineScale - bob));
        _sprites.Add((_markers, new Rectangle(0, ((int)kind - 1) * MarkerCell, MarkerCell, MarkerCell), at, InlineScale, Color.White));
    }

    /// <summary>Where a door's plaque and badge go, in canvas pixels from the top center of its doorway: the plaque as wide as the name plus padding, its bottom BadgeLift above the doorway, and the badge on its top edge.</summary>
    private (Rectangle Plaque, Rectangle Badge) BadgeLayout(RoomDoor door)
    {
        int width = (int)MathF.Round(_font.MeasureString(door.Name.ToUpperInvariant()).X) + PlaqueRoom * 2;
        var plaque = new Rectangle(-width / 2, -BadgeLift - PlaqueHeight, width, PlaqueHeight);
        var badge = new Rectangle(-BadgeSize / 2, plaque.Top + BadgeOverlap - BadgeSize, BadgeSize, BadgeSize);
        return (plaque, badge);
    }

    /// <summary>An end or stair label: the reason if locked with no label, Travel if it opens the world map, the zone file's label, or the destination's name.</summary>
    private static string LabelOf(RoomDefinition room, RoomExit exit)
    {
        if (exit.LockedWhy is not null) return exit.Label ?? LockedLabel;
        if (exit.Travel) return TravelLabel;
        if (exit.Label is not null) return exit.Label;
        if (exit.ToZone == RoomExit.Back) return OutLabel;
        return exit.ToZone == room.ZoneId ? ZoneCatalog.Get(room.ZoneId).Room(exit.ToRoom).Name : ZoneCatalog.Get(exit.ToZone).Name;
    }

    /// <summary>Whether an exit leads to a room we can get a marker for: not locked, and not back the way you came.</summary>
    private static bool Leads(string toZone) => toZone is not null && toZone != RoomExit.Back;

    /// <summary>The indicators.png column for an exit's chevrons.</summary>
    private static int ChevronColumn(ExitSide side) => side switch
    {
        ExitSide.East => 0,
        ExitSide.West => 1,
        ExitSide.Up => 2,
        _ => 3,
    };

    /// <summary>One cell of indicators.png.</summary>
    private static Rectangle CellOf(int column, int row) => new(column * Cell, row * Cell, Cell, Cell);

    /// <summary>Chevron pulse, 0 to 1, with a phase lag.</summary>
    private static float Wave(float time, float lag) => 0.5f - 0.5f * MathF.Cos(time * PulseRate - lag);

    /// <summary>How high a small "!" has bobbed, in screen pixels, offset by its position.</summary>
    private static float Bob(float time, float x) =>
        MathF.Round((0.5f - 0.5f * MathF.Cos(time * BobRate + x * BobStagger)) * BobHeight * InlineScale);

    /// <summary>Whether a point is inside a rectangle, edges included.</summary>
    private static bool Inside(BoundingRectangle box, Vector2 point) =>
        point.X >= box.Left && point.X <= box.Right && point.Y >= box.Top && point.Y <= box.Bottom;
}
