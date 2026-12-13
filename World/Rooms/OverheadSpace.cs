using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// The screen over a room for one frame: every rectangle that words and marks drawn over the room
/// have to keep clear of. The HUD goes in first (the place's plate, the corner's keys, the party
/// cards and any toast), then whatever is laid out over the room, in order.
/// </summary>
/// <remarks>
/// <para>Things pinned to the room (door plaques, exit chevrons and labels, the prompt) stay where
/// they are, but are kept on screen and moved right off the party cards. A pinned thing that would
/// sit on the rest of the HUD is hidden.</para>
/// <para>Things that float over heads (names, lines people say, markers) start where they'd like to
/// be and move the shortest way clear of anything already there: up over it, or to either side.
/// One that would have to go into the band across the top, onto the HUD, or further than its reach
/// from where it started is dropped instead.</para>
/// <para>Only rectangles, so the self-test can check the rules without a window.</para>
/// </remarks>
public sealed class OverheadSpace
{
    /// <summary>Gap left when something moves out of the way of something else, and between anything and the party cards. Screen pixels.</summary>
    public const int Gap = 2;
    public const int CardsGap = 10;

    /// <summary>Most spots Fit looks at before it gives up.</summary>
    private const int MostTries = 64;

    private readonly List<Rectangle> _hud = new();
    private readonly List<Rectangle> _taken = new();
    private Rectangle _open;
    private Rectangle _cards;

    /// <summary>Everything placed so far this frame, not counting the HUD.</summary>
    public IReadOnlyList<Rectangle> Taken => _taken;

    /// <summary>Starts a new frame with nothing placed.</summary>
    /// <param name="open">Where things may go: the screen inside its margins, with its top below the HUD's top band.</param>
    /// <param name="cards">The party cards. Anything on them moves right, past them.</param>
    /// <param name="hud">The rest of the HUD: the plate, the keys, a toast. Nothing may sit on these.</param>
    public void Begin(Rectangle open, Rectangle cards, IEnumerable<Rectangle> hud)
    {
        _open = open;
        _cards = cards;
        _cards.Inflate(CardsGap, CardsGap);
        _hud.Clear();
        _hud.AddRange(hud);
        _taken.Clear();
    }

    /// <summary>Moves a box sideways onto the screen, then right past the party cards if it's on them.</summary>
    /// <param name="box">The box, in screen pixels.</param>
    public Rectangle Sideways(Rectangle box)
    {
        box.X = Math.Clamp(box.X, _open.Left, Math.Max(_open.Left, _open.Right - box.Width));
        if (!_cards.IsEmpty && _cards.Intersects(box)) box.X = _cards.Right;
        return box;
    }

    /// <summary>Marks an area as used, as it is. For things that always show, like the prompt.</summary>
    /// <param name="box">The area, in screen pixels.</param>
    public void Take(Rectangle box) => _taken.Add(box);

    /// <summary>Places something pinned to the room: on screen and off the cards, and marked as used.</summary>
    /// <param name="box">Where it goes, moved sideways if it needs to be.</param>
    /// <returns>False if it would sit on the HUD, so it isn't shown. Nothing is marked then.</returns>
    public bool Pin(ref Rectangle box)
    {
        box = Sideways(box);
        if (OnHud(box)) return false;
        _taken.Add(box);
        return true;
    }

    /// <summary>Finds room for something floating over a head, as near where it would like to be as it can, and marks it as used.</summary>
    /// <remarks>Looks at the nearest spot first. Anything in the way gives three more spots: just above it, and just past either side of it.</remarks>
    /// <param name="box">Where it would like to be.</param>
    /// <param name="reach">How far it may move from there, across plus up, in screen pixels.</param>
    /// <returns>Where it goes, or null if there's no room for it.</returns>
    public Rectangle? Fit(Rectangle box, int reach = int.MaxValue)
    {
        Rectangle start = Sideways(box);
        var spots = new List<Rectangle> { start };
        var tried = new HashSet<Point>();
        for (int tries = 0; tries < MostTries && spots.Count > 0; tries++)
        {
            int nearest = 0;
            for (int i = 1; i < spots.Count; i++)
                if (Distance(spots[i], start) < Distance(spots[nearest], start)) nearest = i;
            Rectangle at = spots[nearest];
            spots.RemoveAt(nearest);
            if (!tried.Add(at.Location)) continue;

            bool clear = true;
            foreach (Rectangle other in Blocking(at))
            {
                clear = false;
                Consider(spots, new Rectangle(at.X, other.Top - Gap - at.Height, at.Width, at.Height), start, reach);
                Consider(spots, new Rectangle(other.Left - Gap - at.Width, at.Y, at.Width, at.Height), start, reach);
                Consider(spots, new Rectangle(other.Right + Gap, at.Y, at.Width, at.Height), start, reach);
            }
            if (!clear || at.Top < _open.Top) continue;

            _taken.Add(at);
            return at;
        }
        return null;
    }

    /// <summary>Adds a spot to look at, kept on screen and off the cards, unless it's in the top band or out of reach.</summary>
    private void Consider(List<Rectangle> spots, Rectangle at, Rectangle start, int reach)
    {
        at = Sideways(at);
        if (at.Top >= _open.Top && Distance(at, start) <= reach) spots.Add(at);
    }

    /// <summary>How far a spot is from where something started, across plus up or down.</summary>
    private static int Distance(Rectangle at, Rectangle start) => Math.Abs(at.X - start.X) + Math.Abs(at.Y - start.Y);

    /// <summary>Everything a box is on: the HUD and anything placed so far.</summary>
    private IEnumerable<Rectangle> Blocking(Rectangle box)
    {
        foreach (Rectangle area in _hud)
            if (area.Intersects(box)) yield return area;
        foreach (Rectangle area in _taken)
            if (area.Intersects(box)) yield return area;
    }

    /// <summary>Whether a box is on any of the HUD besides the cards.</summary>
    private bool OnHud(Rectangle box)
    {
        foreach (Rectangle area in _hud)
            if (area.Intersects(box)) return true;
        return false;
    }
}
