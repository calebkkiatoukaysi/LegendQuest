using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Quest markers and indicators on the zone screen: a gold "!" over anyone with a job or quest, a red
/// one over an event, edge arrows for markers off screen, and the room's badges, chevrons, nameplates
/// and glints (drawn by IndicatorLayer).
/// </summary>
/// <remarks>
/// Markers only change when flags or the party change, so they're recalculated then (after a
/// conversation, trigger, use, or switching characters), not every frame. Same for the "!" on rooms
/// behind doors and exits. Party members with something new to say get marked too, but never the one
/// you control. Markers are drawn after the darkness at the streets' zoom (MarkerScale), the same
/// size in every room, and bob a little to catch the eye. Rooms are screen height, so an off-screen marker is only ever off the left or right side.
/// Markers, prompts and speech above someone with a nameplate start above it, and markers move
/// out of the way of everything else over the room (OverheadSpace).
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Size of one cell in markers.png and width of the "!" in it, in art pixels. Must match MARKER and BANG_WIDTH in tools/generate_ui.py.</summary>
    private const int MarkerCell = 14;
    private const int BangWidth = 8;

    /// <summary>Columns in markers.png: the "!" and the right-pointing off-screen arrow. Each marker kind has its own row.</summary>
    private const int BangColumn = 0;
    private const int ArrowColumn = 1;

    /// <summary>Screen pixels per art pixel of a "!": the streets' zoom. Fixed, so a "!" stays this size indoors, where the camera zooms in more for the bigger people.</summary>
    private const int MarkerScale = (int)ZoneCatalog.RoomScale;

    /// <summary>How far above a head a "!" floats, and how high it bobs, in art pixels.</summary>
    private const float MarkerGap = 2f;
    private const float MarkerBob = 2f;

    /// <summary>Bob speed, and the phase offset per art pixel so a row of markers doesn't bob in sync.</summary>
    private const float MarkerBobRate = 2.4f;
    private const float MarkerBobStagger = 0.05f;

    /// <summary>How far above a trigger's center its "!" floats, in art pixels.</summary>
    private const float MarkerOverArea = 6f;

    /// <summary>How far a marker can move out of the way before it's left out, across plus up, in screen pixels: about two markers' height.</summary>
    private const int MarkerRise = 128;

    /// <summary>Where off-screen arrows go, in screen pixels: inset from the sides, and the top (below the heading and keys) and bottom limits. On the left they also keep this far below the party cards.</summary>
    private const int ArrowInset = 40;
    private const int ArrowTop = 150;
    private const int ArrowBelowCards = 32;

    /// <summary>Arrow draw scale, and how far they nudge toward their target, in screen pixels.</summary>
    private const float ArrowScale = 3f;
    private const float ArrowNudge = 5f;

    /// <summary>Glint height on a sprite as a fraction of its height from the feet: a bit above the middle.</summary>
    private const float GlintRise = 0.6f;

    private readonly IndicatorLayer _indicators = new();

    private Texture2D _markers;

    /// <summary>Everything marked: the sprite it floats over (null for a trigger), the spot (where they stood or the trigger's center), and the marker kind.</summary>
    /// <remarks>The marker follows anyone who moves. The spot only sets the bob phase, so the bob doesn't change speed as they walk.</remarks>
    private readonly List<(WalkerSprite Walker, Vector2 Spot, MarkerKind Kind)> _marked = new();

    /// <summary>Cached "!" for rooms behind doors and exits, by zone and room. Cleared when flags change.</summary>
    private readonly Dictionary<(string Zone, string Room), MarkerKind> _behind = new();

    /// <summary>Sprites with a nameplate showing this frame.</summary>
    private readonly HashSet<WalkerSprite> _plated = new();

    /// <summary>
    /// Recalculates markers from the current flags: room NPCs whose conversation has a marker, party
    /// members except you, and active untriggered room triggers. Clears the cache of rooms behind doors.
    /// </summary>
    private void RefreshMarkers()
    {
        _marked.Clear();
        _behind.Clear();

        foreach (Npc npc in _npcs)
        {
            MarkerKind kind = ScriptFor(npc)?.Marker ?? MarkerKind.None;
            if (kind != MarkerKind.None) _marked.Add((npc.Walker, npc.Walker.Position, kind));
        }

        for (int i = 0; i < _walkers.Count; i++)
        {
            if (i == _game.Leader) continue;

            MarkerKind kind = ScriptFor(_game.Party[i])?.Marker ?? MarkerKind.None;
            if (kind != MarkerKind.None) _marked.Add((_walkers[i], _walkers[i].Position, kind));
        }

        foreach (MapTrigger trigger in _room.Triggers)
        {
            if (!trigger.Mark || !trigger.Presence.Holds(_game.Flags) || Used(trigger)) continue;

            var middle = new Vector2(trigger.Area.X + trigger.Area.Width / 2f, trigger.Area.Y + trigger.Area.Height / 2f);
            _marked.Add((null, middle, MarkerKind.Event));
        }
    }

    /// <summary>The "!" for a room behind a door or exit, calculated on first request after flags change.</summary>
    private MarkerKind MarkerBehind(string zone, string room)
    {
        if (!_behind.TryGetValue((zone, room), out MarkerKind kind)) _behind[(zone, room)] = kind = RoomMarkers.In(zone, room, _game);
        return kind;
    }

    /// <summary>What IndicatorLayer draws this frame: the room, nameplates, glints on unused things, player and mouse positions, and whether Alt is held. Records who has a nameplate.</summary>
    private IndicatorFrame Indicators()
    {
        _plated.Clear();
        var plates = new List<(string Name, Vector2 Head, MarkerKind Marker, BadgeKind? Badge, bool Named, bool Hostile)>();
        // The NPC you're next to already has their name in the prompt (DrawPromptWords), so skip the nameplate.
        Npc prompted = _nearNpc is Npc near && Prompting() is not null ? near : null;
        foreach (Npc npc in _npcs)
        {
            bool hostile = Hostile(npc);
            bool named = hostile || npc.Definition.Cast is not null || npc.Definition.Talk is not null || npc.Definition.Badge is not null || _campers.Contains(npc);
            MarkerKind marker = MarkerKind.None;
            foreach ((WalkerSprite walker, _, MarkerKind kind) in _marked)
                if (walker == npc.Walker) marker = kind;
            if (npc == prompted) continue;
            plates.Add((npc.Definition.Name, HeadOf(npc.Walker), marker, npc.Definition.Badge, named, hostile));
            if (named || _showAll || NpcAt(_mouseWorld) == npc) _plated.Add(npc.Walker);
        }

        var glints = new List<Vector2>();
        foreach ((MapInteractable thing, PropSprite sprite) in _things)
            if (_world.CanUse(thing)) glints.Add(thing.Foot - new Vector2(0f, sprite.Size.Y * GlintRise));

        return new IndicatorFrame(_room, _game.Flags, _showAll, Leader.Position, _mouseWorld, plates, glints, MarkerBehind);
    }

    /// <summary>Top of a sprite's head on screen, moved above their nameplate if one is showing.</summary>
    private Vector2 HeadOnScreen(WalkerSprite walker) =>
        _camera.ToScreen(HeadOf(walker)) - new Vector2(0f, _plated.Contains(walker) ? IndicatorLayer.PlateRoom : 0f);

    /// <summary>Where a marker floats on screen: over a sprite's head (clear of the nameplate) or a bit above a trigger's center.</summary>
    private Vector2 MarkedAt(WalkerSprite walker, Vector2 spot) =>
        walker is not null ? HeadOnScreen(walker) : _camera.ToScreen(spot - new Vector2(0f, MarkerOverArea));

    /// <summary>Lays out the markers on screen over heads or triggers, moved out of the way of everything already over the room, or left out if that's too far.</summary>
    /// <param name="marks">Filled with each marker's screen area (with room for the bob), kind and bob phase.</param>
    private void PlaceMarkers(List<(Rectangle Box, MarkerKind Kind, float Phase)> marks)
    {
        const int zoom = MarkerScale;
        foreach ((WalkerSprite walker, Vector2 spot, MarkerKind kind) in _marked)
        {
            Vector2 screen = MarkedAt(walker, spot);
            if (!OnScreen(screen)) continue;

            int height = (int)((MarkerCell + MarkerBob) * zoom);
            var box = new Rectangle((int)(screen.X - BangWidth * zoom / 2f), (int)(screen.Y - MarkerGap * zoom) - height, BangWidth * zoom, height);
            if (_space.Fit(box, MarkerRise) is Rectangle placed) marks.Add((placed, kind, spot.X * MarkerBobStagger));
        }
    }

    /// <summary>Draws the markers at MarkerScale, bobbing up from the bottom of their area.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="marks">Marker layout from PlaceMarkers.</param>
    /// <param name="gameTime">Frame time, for the bob.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawMarkers(SpriteBatch spriteBatch, List<(Rectangle Box, MarkerKind Kind, float Phase)> marks, GameTime gameTime, float alpha)
    {
        float time = (float)gameTime.TotalGameTime.TotalSeconds;
        const int zoom = MarkerScale;
        foreach ((Rectangle box, MarkerKind kind, float phase) in marks)
        {
            float bob = MathF.Round((0.5f - 0.5f * MathF.Cos(time * MarkerBobRate + phase)) * MarkerBob * zoom);
            spriteBatch.Draw(_markers, new Vector2(box.Center.X, box.Bottom - bob), Cell(BangColumn, kind), Color.White * alpha,
                0f, new Vector2(MarkerCell / 2f, MarkerCell), zoom, SpriteEffects.None, 0f);
        }
    }

    /// <summary>Draws an edge arrow for each off-screen marker, in its color, pointing toward it at its height.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="gameTime">Frame time, for the nudge.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawArrows(SpriteBatch spriteBatch, GameTime gameTime, float alpha)
    {
        float nudge = (0.5f - 0.5f * MathF.Cos((float)gameTime.TotalGameTime.TotalSeconds * MarkerBobRate)) * ArrowNudge;
        int belowCards = Math.Max(ArrowTop, PartyStrip.Area(_walkers.Count).Bottom + ArrowBelowCards);

        foreach ((WalkerSprite walker, Vector2 spot, MarkerKind kind) in _marked)
        {
            Vector2 screen = MarkedAt(walker, spot);
            if (OnScreen(screen)) continue;

            bool left = screen.X < LegendQuestGame.ScreenWidth / 2f;
            float x = left ? ArrowInset - nudge : LegendQuestGame.ScreenWidth - ArrowInset + nudge;
            float y = Math.Clamp(screen.Y, left ? belowCards : ArrowTop, LegendQuestGame.ScreenHeight - ArrowInset);
            spriteBatch.Draw(_markers, new Vector2(MathF.Round(x), MathF.Round(y)), Cell(ArrowColumn, kind), Color.White * alpha,
                0f, new Vector2(MarkerCell / 2f), ArrowScale, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
    }

    /// <summary>One cell of markers.png: a column in the given marker kind's row.</summary>
    private static Rectangle Cell(int column, MarkerKind kind) =>
        new(column * MarkerCell, ((int)kind - 1) * MarkerCell, MarkerCell, MarkerCell);
}
