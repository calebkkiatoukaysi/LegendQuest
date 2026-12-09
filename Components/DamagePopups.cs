using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>Type of combat popup. Sets its color, size and motion.</summary>
public enum PopupKind
{
    /// <summary>Damage dealt by the party: white.</summary>
    Dealt,

    /// <summary>A crit: gold, bigger, pops in large and bounces once.</summary>
    Critical,

    /// <summary>Damage taken by the party: red.</summary>
    Taken,

    /// <summary>Healing: green with a "+", rises slower.</summary>
    Heal,

    /// <summary>A damage or healing over time tick: smaller, in the element's color.</summary>
    Tick,

    /// <summary>MISS, DODGE or BLOCK: lavender, smaller, no pop.</summary>
    Avoided,

    /// <summary>Any other text or number, in a given color (used by the old screen).</summary>
    Other,
}

/// <summary>
/// Floating combat text over characters: damage, healing, MISS, DODGE, BLOCK, CRITICAL,
/// conditions and death saves.
/// </summary>
/// <remarks>
/// <para>
/// Each popup is pinned to a world point and follows its owner if they move. It's drawn in screen
/// space at native size so it stays crisp. It pops in, rises while easing out, and fades at the end.
/// Numbers use spectral-number, words use the UI font. Colors follow the usual convention: white for
/// damage dealt, gold and bigger for crits, red for damage taken, green with "+" for heals, lavender
/// for misses, and smaller tinted numbers for ticks. At most MostPerTarget show over one character; past
/// that, new numbers are added into the newest one of the same kind. Numbers can be turned off in
/// the options (Shown), but words always show.
/// </para>
/// <para>
/// Popups never overlap. Each one reserves a screen box as big as it's drawn (including the pop and
/// crit bounce, plus padding). A new popup takes the nearest free spot above its owner's nameplate:
/// up first, then sideways, never below its start, and not closer to someone else's nameplate than
/// its own. Older popups are placed first each frame so a new one never pushes an old one. If the
/// HUD, a nameplate, a banner, a bark or the screen edge covers one, it gets nudged a few pixels per
/// frame. If there's no room nearby, a brand-new popup is moved (or merged into a running total);
/// one that's been up long enough to be read fades out quickly instead, since moving it far would
/// look like a new number. Popups with no room, and callouts (from Word) while Holding is set, wait,
/// and are dropped if they wait too long. The pop only grows into free space.
/// </para>
/// </remarks>
public class DamagePopups
{
    /// <summary>Lifetime of a number and of a word, in seconds.</summary>
    private const float NumberSeconds = 1.15f;
    private const float WordSeconds = 1.05f;

    /// <summary>Total rise in screen pixels, and the multiplier for heals.</summary>
    private const float Rise = 48f;
    private const float HealRise = 0.7f;

    /// <summary>Pop settle time, and how much bigger it starts.</summary>
    private const float PopSeconds = 0.14f;
    private const float PopOvershoot = 0.45f;

    /// <summary>Crit pop: start scale and ease time, then the bounce height (screen pixels) and duration.</summary>
    private const float CriticalStart = 1.6f;
    private const float CriticalPopSeconds = 0.12f;
    private const float BounceHeight = 9f;
    private const float BounceSeconds = 0.22f;

    /// <summary>Extra seconds a running total stays up after a number is added to it.</summary>
    private const float MergedSeconds = 0.8f;

    /// <summary>Fraction of its life before it starts fading.</summary>
    private const float FadeFrom = 0.65f;

    /// <summary>Draw scales for numbers, crits, ticks, callouts and miss words, relative to their fonts.</summary>
    private const float NumberScale = 0.62f;
    private const float CriticalScale = 0.9f;
    private const float TickScale = 0.5f;
    private const float WordScale = 0.58f;
    private const float AvoidedScale = 0.56f;

    /// <summary>Horizontal offset for alternating popups over one character, in screen pixels.</summary>
    private const float Fan = 12f;

    /// <summary>Gap between the nameplate top and the popup's baseline, in screen pixels.</summary>
    private const float OverPlate = 6f;

    /// <summary>Max distance up and sideways a popup can move to make room, and the search steps, in screen pixels. It can only move down as far as it has risen.</summary>
    private const int MostClimb = 96;
    private const int MostAside = 96;
    private const int Step = 4;
    private const int AsideStep = 8;

    /// <summary>Wider search range for when there's no room nearby (like under a banner), in screen pixels.</summary>
    private const int WideClimb = 240;
    private const int WideAside = 192;

    /// <summary>Move costs relative to moving up one pixel, so it prefers up, then sideways, then down. StayCost keeps placed popups from moving.</summary>
    private const float AsideCost = 2f;
    private const float DownCost = 4f;
    private const float StayCost = 5f;

    /// <summary>Padding beside, above and below each popup, and from the screen edge, in screen pixels. Wide sideways so two numbers never read as one.</summary>
    private const int RoomAcross = 8;
    private const int RoomUp = 3;
    private const int Edge = 4;

    /// <summary>Nudge speed (screen pixels per second), min and max nudge per frame, and nudge step.</summary>
    private const float NudgeSpeed = 960f;
    private const int LeastNudge = 2;
    private const int MostNudge = 20;
    private const int NudgeStep = 2;

    /// <summary>Fade-out time when a popup gives way, and how long it must be up before it fades instead of moving.</summary>
    private const float YieldSeconds = 0.25f;
    private const float ReadSeconds = 0.35f;

    /// <summary>Max wait before a popup that hasn't shown yet is dropped, in seconds.</summary>
    private const float MostWait = 2.5f;

    /// <summary>Max popups over one character. Extra numbers are merged into one already up.</summary>
    public const int MostPerTarget = 6;

    /// <summary>Shadow offset at number size.</summary>
    private static readonly Vector2 ShadowOffset = new(3f, 3f);

    private static readonly Color ShadowColour = Palette.LabelShadow;

    /// <summary>Colors for damage dealt, crits, damage taken, healing and misses.</summary>
    public static readonly Color DealtColour = new(250, 248, 240);
    public static readonly Color CriticalColour = new(255, 204, 64);
    public static readonly Color TakenColour = new(240, 64, 52);
    public static readonly Color HealColour = new(96, 228, 110);
    public static readonly Color AvoidedColour = Palette.Note;

    private readonly List<Popup> _popups = new();
    private readonly Dictionary<string, int> _fans = new();

    /// <summary>Reused lists for placement order, popups placed this frame and their boxes.</summary>
    private readonly List<Popup> _order = new();
    private readonly List<Popup> _placed = new();
    private readonly List<Rectangle> _taken = new();

    /// <summary>Candidate moves out to the wide range, cheapest first. One list tries right first, the other left. Built once.</summary>
    private static readonly Point[] RightFirst = Moves(true);
    private static readonly Point[] LeftFirst = Moves(false);

    /// <summary>Seconds since the last draw, for nudge distance.</summary>
    private float _sinceDrawn;

    /// <summary>Counter to order popups that appear on the same frame.</summary>
    private int _serial;

    private SpriteFont _numbers;
    private SpriteFont _words;

    /// <summary>Cached glyphs for both fonts, to measure ink height. GetGlyphs makes a copy, so it's cached.</summary>
    private Dictionary<char, SpriteFont.Glyph> _numberGlyphs;
    private Dictionary<char, SpriteFont.Glyph> _wordGlyphs;

    /// <summary>Whether numbers show (the damage numbers option). Words always show.</summary>
    public bool Shown { get; set; } = true;

    /// <summary>Holds callouts while a banner is across the screen (fight start, boss phase) so they don't show behind it.</summary>
    public bool Holding { get; set; }

    /// <summary>One popup and its placement state.</summary>
    private sealed class Popup
    {
        public string Owner;
        public string Over;
        public int Serial;
        public Vector2 Anchor;
        public string Text;
        public PopupKind Kind;
        public Color Colour;
        public bool Number;
        public float Scale;
        public float Clock;
        public float PopClock;
        public float Life;
        public float RiseLife;
        public float Across;
        public int Amount;
        public string Sign;
        public bool Callout;
        public float Waited;
        public bool Placed;
        public Point Moved;
        public Rectangle Box;
        public bool Astray;
        public float Yielding = -1f;
        public float? Lift;
        public Vector2? Follow;
    }

    /// <summary>Loads the two fonts.</summary>
    public void LoadContent(ContentManager content)
    {
        _numbers = content.Load<SpriteFont>("spectral-number");
        _words = content.Load<SpriteFont>("spectral-ui");
        _numberGlyphs = _numbers.GetGlyphs();
        _wordGlyphs = _words.GetGlyphs();
    }

    /// <summary>Shows a callout like a skill name, INTERRUPTED, TAUNTED or DOWN!. Waits while Holding.</summary>
    /// <param name="anchor">World point it shows over, in world pixels.</param>
    /// <param name="text">The text, in capitals.</param>
    /// <param name="colour">Text color.</param>
    /// <param name="over">Id of the character whose nameplate it goes over, or null.</param>
    public void Word(Vector2 anchor, string text, Color colour, string over = null) =>
        Add(null, over, anchor, text, 0, PopupKind.Other, colour, false, WordScale, WordSeconds, true);

    /// <summary>Starting size of a Word callout in screen pixels, for keeping it on screen and off the HUD.</summary>
    public Vector2 WordSize(string text) => _words is null ? Vector2.Zero : _words.MeasureString(text) * WordScale;

    /// <summary>Shows a damage number: white for damage dealt, red for damage taken, crits gold (or deeper red), bigger and bouncing.</summary>
    /// <param name="owner">Character id, for the per-target limit and nameplate. Null for no limit.</param>
    /// <param name="anchor">Top of their head, in world pixels.</param>
    /// <param name="amount">Damage amount.</param>
    /// <param name="critical">Whether it was a crit.</param>
    /// <param name="taken">Whether the party took it.</param>
    public void Damage(string owner, Vector2 anchor, int amount, bool critical, bool taken)
    {
        if (!Shown) return;
        PopupKind kind = critical ? PopupKind.Critical : taken ? PopupKind.Taken : PopupKind.Dealt;
        Color colour = taken ? critical ? new Color(255, 96, 60) : TakenColour : critical ? CriticalColour : DealtColour;
        Add(owner, owner, anchor, "", amount, kind, colour, true, critical ? CriticalScale : NumberScale, NumberSeconds, false);
    }

    /// <summary>Shows healing: green with a "+", rising slower.</summary>
    public void Heal(string owner, Vector2 anchor, int amount)
    {
        if (!Shown) return;
        Add(owner, owner, anchor, "+", amount, PopupKind.Heal, HealColour, true, NumberScale, NumberSeconds, false);
    }

    /// <summary>Shows a damage or healing over time tick: smaller, in the element's color (green for healing).</summary>
    /// <param name="owner">Character id.</param>
    /// <param name="anchor">World point, in world pixels.</param>
    /// <param name="amount">Tick amount.</param>
    /// <param name="tint">Element color (CombatEffects.ColourOf).</param>
    /// <param name="heal">Whether it's healing.</param>
    public void Tick(string owner, Vector2 anchor, int amount, Color tint, bool heal = false)
    {
        if (!Shown) return;
        Add(owner, owner, anchor, heal ? "+" : "", amount, PopupKind.Tick, heal ? HealColour : tint, true, TickScale, NumberSeconds * 0.9f, false);
    }

    /// <summary>Shows MISS, DODGE or BLOCK in small grey text with no pop.</summary>
    public void Avoided(string owner, Vector2 anchor, string word) =>
        Add(owner, owner, anchor, word, 0, PopupKind.Avoided, AvoidedColour, false, AvoidedScale, WordSeconds, false);

    /// <summary>Number of popups over a character right now.</summary>
    public int CountOver(string owner)
    {
        int count = 0;
        foreach (Popup popup in _popups)
            if (popup.Owner == owner) count++;
        return count;
    }

    /// <summary>Advances popup timers and removes finished ones. Popups not shown yet wait, and are dropped after MostWait.</summary>
    /// <param name="seconds">Seconds since the last update.</param>
    public void Update(float seconds)
    {
        _sinceDrawn += seconds;
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            Popup popup = _popups[i];
            if (!popup.Placed)
            {
                popup.Waited += seconds;
                if (popup.Waited >= MostWait) _popups.RemoveAt(i);
                continue;
            }
            popup.Clock += seconds;
            popup.PopClock += seconds;
            if (popup.Yielding >= 0f) popup.Yielding += seconds;
            if (popup.Clock >= popup.Life || popup.Yielding >= YieldSeconds) _popups.RemoveAt(i);
        }
    }

    /// <summary>Removes all popups, for the end of a fight.</summary>
    public void Clear()
    {
        _popups.Clear();
        _fans.Clear();
    }

    /// <summary>Draws every popup, rising and fading, each in its own space.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="toScreen">World to screen conversion (the camera's ToScreen).</param>
    /// <param name="alpha">Screen fade.</param>
    /// <param name="keepOff">Screen areas popups must avoid (HUD frames, nameplates, banners, barks), or null.</param>
    /// <param name="plates">Nameplates on screen by character id, or null. Popups start over their owner's and stay closer to it than any other.</param>
    /// <param name="whereIs">Current position of a character by id (null if gone), or null to keep popups where they were pinned.</param>
    public void Draw(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float alpha, IReadOnlyList<Rectangle> keepOff = null, IReadOnlyList<(string Id, Rectangle Box)> plates = null,
        Func<string, Vector2?> whereIs = null)
    {
        int nudge = Math.Clamp((int)MathF.Ceiling(NudgeSpeed * _sinceDrawn / NudgeStep) * NudgeStep, LeastNudge, MostNudge);
        _sinceDrawn = 0f;

        // Placed popups go first, oldest first, so they keep their spots and new ones never push them.
        // Then new ones, in the order they were added.
        _order.Clear();
        foreach (Popup popup in _popups)
            if (popup.Placed || !popup.Callout || !Holding) _order.Add(popup);
        _order.Sort((a, b) => a.Placed != b.Placed ? b.Placed.CompareTo(a.Placed) : a.Clock != b.Clock ? b.Clock.CompareTo(a.Clock) : a.Serial.CompareTo(b.Serial));
        _placed.Clear();
        _taken.Clear();
        var screen = new Rectangle(Edge, Edge, LegendQuestGame.ScreenWidth - Edge * 2, LegendQuestGame.ScreenHeight - Edge * 2);

        for (int i = 0; i < _order.Count; i++)
        {
            Popup popup = _order[i];
            if (popup.Over is not null && whereIs?.Invoke(popup.Over) is Vector2 stands)
            {
                popup.Follow ??= popup.Anchor - stands;
                popup.Anchor = stands + popup.Follow.Value;
            }
            SpriteFont font = popup.Number ? _numbers : _words;
            (float inkTop, float inkFoot) = Ink(popup.Number ? _numberGlyphs : _wordGlyphs, font, popup.Text);
            var size = new Vector2(font.MeasureString(popup.Text).X, inkFoot - inkTop) * popup.Scale;
            Vector2 anchor = toScreen(popup.Anchor);
            float start = anchor.Y;
            if (popup.Lift is float lift) start -= lift;
            else if (PlateOf(plates, popup.Over) is Rectangle own) start = MathF.Min(start, own.Top - OverPlate);

            // Rise is based on the original lifetime, so a merged total doesn't jump.
            float risen = MathF.Min(1f, popup.Clock / popup.RiseLife);
            float eased = 1f - (1f - risen) * (1f - risen);
            float climbed = Rise * eased * (popup.Kind == PopupKind.Heal ? HealRise : 1f);
            float foot = start - climbed; // baseline of the text
            float centre = anchor.X + popup.Across;

            // The box covers the full drawn size from now on: any remaining pop and the bounce still to come.
            Rectangle full = BoxAt(centre, foot, size * MathF.Max(1f, Pop(popup)), HopToCome(popup));
            Rectangle settled = BoxAt(centre, foot, size, 0f);
            var place = new Placing
            {
                Screen = screen, KeepOff = keepOff, Plates = plates, Over = popup.Over, Home = new Vector2(anchor.X, start),
                Drop = (int)climbed, After = i + 1, Astray = popup.Astray,
            };

            Point? move = null;
            bool popped = true, searched = false;
            if (popup.Placed && popup.Yielding < 0f)
            {
                // Stay put if possible, else nudge. The pop only grows into free space.
                // Placed popups use the wide range and ignore nameplates, since they've already been read there.
                move = Nudge(full, popup.Moved, nudge, place with { Astray = true, Wide = true });
                if (move is null && full != settled)
                {
                    popped = false;
                    move = Nudge(settled, popup.Moved, nudge, place with { Astray = true, Wide = true });
                }
                searched = move is null;
                bool read = popup.Clock >= ReadSeconds;
                if (!read)
                {
                    move ??= Search(settled, popup.Across >= 0f, place) ?? Search(settled, popup.Across >= 0f, place with { Astray = true })
                        ?? Search(settled, popup.Across >= 0f, place with { Astray = true, Wide = true });
                    if (move is null && MergeInto(popup)) continue;
                }
                if (move is null) popup.Yielding = 0f;
            }
            else if (!popup.Placed)
            {
                searched = true;
                move = Search(full, popup.Across >= 0f, place);
                if (move is null && MergeInto(popup)) continue;
                move ??= Search(full, popup.Across >= 0f, place with { Astray = true }) ?? Search(full, popup.Across >= 0f, place with { Astray = true, Wide = true });
                if (move is null) continue;
            }

            // A popup giving way stays in last frame's box (the others avoided it) and fades out there.
            Rectangle box = move is Point to ? Offset(popped ? full : settled, to) : popup.Box;
            if (move is Point moved)
            {
                popup.Moved = moved;
                if (searched) popup.Astray = Near(box, place);
            }
            popup.Placed = true;
            popup.Lift ??= anchor.Y - start;
            popup.Box = box;
            _taken.Add(box);
            _placed.Add(popup);

            bool giving = popup.Yielding >= 0f;
            float t = popup.Clock / popup.Life;
            float shown = (t < FadeFrom ? 1f : 1f - (t - FadeFrom) / (1f - FadeFrom)) * alpha;
            if (giving) shown *= MathF.Max(0f, 1f - popup.Yielding / YieldSeconds);
            float scale = popup.Scale * (popped && !giving ? Pop(popup) : 1f);
            float hop = popped && !giving && popup.Kind == PopupKind.Critical ? Bounce(popup.PopClock - CriticalPopSeconds) : 0f;
            float wide = font.MeasureString(popup.Text).X * scale;
            var at = giving
                ? new Vector2(MathF.Round(box.Center.X - wide / 2f), box.Bottom - RoomUp - MathF.Round(inkFoot * scale))
                : new Vector2(MathF.Round(centre + popup.Moved.X - wide / 2f), MathF.Round(foot + popup.Moved.Y - hop - inkFoot * scale));

            spriteBatch.DrawString(font, popup.Text, at + ShadowOffset * popup.Scale, ShadowColour * shown, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            spriteBatch.DrawString(font, popup.Text, at, popup.Colour * shown, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }

    /// <summary>Placement rules for a popup: screen bounds, areas to avoid, nameplates, its owner and start, how far down it can go, where unplaced popups start in the order, and whether it can go near other nameplates or use the wide range.</summary>
    private readonly record struct Placing
    {
        public Rectangle Screen { get; init; }
        public IReadOnlyList<Rectangle> KeepOff { get; init; }
        public IReadOnlyList<(string Id, Rectangle Box)> Plates { get; init; }
        public string Over { get; init; }
        public Vector2 Home { get; init; }
        public int Drop { get; init; }
        public int After { get; init; }
        public bool Astray { get; init; }
        public bool Wide { get; init; }
    }

    /// <summary>The box a popup reserves with its baseline at a point: text width, ink height, bounce, and padding (enough for the shadow).</summary>
    private static Rectangle BoxAt(float centre, float foot, Vector2 size, float hop) =>
        new((int)MathF.Floor(centre - size.X / 2f) - RoomAcross, (int)MathF.Floor(foot - size.Y - hop) - RoomUp,
            (int)MathF.Ceiling(size.X) + RoomAcross * 2, (int)MathF.Ceiling(size.Y + hop) + RoomUp * 2);

    /// <summary>Top and bottom of the ink for some text at the font's native size. The box wraps the ink, not the full line height.</summary>
    private static (float Top, float Foot) Ink(Dictionary<char, SpriteFont.Glyph> glyphs, SpriteFont font, string text)
    {
        float top = float.MaxValue, foot = float.MinValue;
        if (glyphs is not null)
            foreach (char letter in text)
                if (glyphs.TryGetValue(letter, out SpriteFont.Glyph glyph) && glyph.BoundsInTexture.Height > 0)
                {
                    top = MathF.Min(top, glyph.Cropping.Y);
                    foot = MathF.Max(foot, glyph.Cropping.Y + glyph.BoundsInTexture.Height);
                }
        return top <= foot ? (top, foot) : (0f, font.LineSpacing);
    }

    /// <summary>Offsets a box.</summary>
    private static Rectangle Offset(Rectangle box, Point move) => new(box.X + move.X, box.Y + move.Y, box.Width, box.Height);

    /// <summary>
    /// Where a placed popup goes this frame: where it was if still free, else the cheapest free spot
    /// within the nudge range. Null if there's none.
    /// </summary>
    private Point? Nudge(Rectangle own, Point last, int reach, in Placing place)
    {
        if (Fits(own, last, place)) return last;
        Point? best = null;
        float least = float.MaxValue;
        for (int dy = -reach; dy <= reach; dy += NudgeStep)
            for (int dx = -reach; dx <= reach; dx += NudgeStep)
            {
                var move = new Point(last.X + dx, last.Y + dy);
                float cost = Cost(move.X, move.Y) + StayCost * (Math.Abs(dx) + Math.Abs(dy));
                if (cost >= least || !Fits(own, move, place)) continue;
                least = cost;
                best = move;
            }
        return best;
    }

    /// <summary>Cheapest free spot from the starting point: up, then sideways (fan side first), down only as far as it has risen. Null if none in range.</summary>
    private Point? Search(Rectangle own, bool rightFirst, in Placing place)
    {
        foreach (Point move in rightFirst ? RightFirst : LeftFirst)
            if (Fits(own, move, place)) return move;
        return null;
    }

    /// <summary>Whether a moved box is free: in range, on screen, off avoided areas and other popups, and (unless Astray) not closer to another nameplate than its own.</summary>
    private bool Fits(Rectangle own, Point move, in Placing place)
    {
        if (move.Y > place.Drop || move.Y < -(place.Wide ? WideClimb : MostClimb) || Math.Abs(move.X) > (place.Wide ? WideAside : MostAside)) return false;
        Rectangle box = Offset(own, move);
        if (!place.Screen.Contains(box) || Hits(box, _taken) || place.KeepOff is not null && Hits(box, place.KeepOff)) return false;
        for (int j = place.After; j < _order.Count; j++)
            if (_order[j].Placed && _order[j].Box.Intersects(box)) return false;
        return place.Astray || !Near(box, place);
    }

    /// <summary>Whether a box is closer to another character's nameplate than to its own start, so it would look like theirs.</summary>
    private static bool Near(Rectangle box, in Placing place)
    {
        if (place.Plates is null) return false;
        var foot = new Vector2(box.Center.X, box.Bottom);
        float mine = Vector2.DistanceSquared(foot, place.Home);
        foreach ((string id, Rectangle plate) in place.Plates)
            if (id != place.Over && Vector2.DistanceSquared(foot, new Vector2(plate.Center.X, plate.Top)) < mine) return true;
        return false;
    }

    /// <summary>A character's nameplate on screen, or null.</summary>
    private static Rectangle? PlateOf(IReadOnlyList<(string Id, Rectangle Box)> plates, string id)
    {
        if (plates is null || id is null) return null;
        foreach ((string each, Rectangle box) in plates)
            if (each == id) return box;
        return null;
    }

    /// <summary>
    /// Merges a number with no room into the newest matching total placed this frame (same owner, kind,
    /// color and sign), which pops again with the sum. Returns false if there's nothing to merge into.
    /// </summary>
    private bool MergeInto(Popup popup)
    {
        if (!popup.Number || popup.Kind == PopupKind.Critical || popup.Owner is null) return false;
        Popup into = null;
        foreach (Popup other in _placed)
            if (other.Owner == popup.Owner && other.Number && other.Kind == popup.Kind && other.Colour == popup.Colour && other.Sign == popup.Sign
                && other.Yielding < 0f && (into is null || other.Clock < into.Clock)) into = other;
        if (into is null) return false;
        into.Amount += popup.Amount;
        into.Text = into.Sign + into.Amount;
        into.PopClock = 0f;
        into.Life = MathF.Max(into.Life, into.Clock + MergedSeconds);
        _popups.Remove(popup);
        return true;
    }

    /// <summary>Cost of a move: 1 per pixel up, AsideCost per pixel sideways, DownCost per pixel down.</summary>
    private static float Cost(int dx, int dy) => Math.Abs(dx) * AsideCost + (dy < 0 ? -dy : dy * DownCost);

    /// <summary>All moves out to the wide range, sorted by cost. Ties try one side first.</summary>
    private static Point[] Moves(bool rightFirst)
    {
        var moves = new List<(float Cost, int Index, Point Move)>();
        for (int across = 0; across <= WideAside; across += AsideStep)
            for (int side = 0; side < (across == 0 ? 1 : 2); side++)
            {
                int dx = side == 0 == rightFirst ? across : -across;
                for (int dy = -WideClimb; dy <= (int)Rise; dy += Step) moves.Add((Cost(dx, dy), moves.Count, new Point(dx, dy)));
            }
        moves.Sort((a, b) => a.Cost != b.Cost ? a.Cost.CompareTo(b.Cost) : a.Index.CompareTo(b.Index));
        var sorted = new Point[moves.Count];
        for (int i = 0; i < sorted.Length; i++) sorted[i] = moves[i].Move;
        return sorted;
    }

    /// <summary>Whether a box overlaps any of the others.</summary>
    private static bool Hits(Rectangle box, IReadOnlyList<Rectangle> others)
    {
        for (int i = 0; i < others.Count; i++)
            if (others[i].Intersects(box)) return true;
        return false;
    }

    /// <summary>Current pop scale: a quick pop that settles, a bigger back-eased one for crits, none for misses.</summary>
    private static float Pop(Popup popup)
    {
        switch (popup.Kind)
        {
            case PopupKind.Avoided:
                return 1f;
            case PopupKind.Critical:
            {
                if (popup.PopClock >= CriticalPopSeconds) return 1f;
                float u = popup.PopClock / CriticalPopSeconds, w = u - 1f;
                const float s = 1.70158f;
                float f = 1f + (s + 1f) * w * w * w + s * w * w;
                return CriticalStart + (1f - CriticalStart) * f;
            }
            default:
                return popup.PopClock < PopSeconds ? 1f + PopOvershoot * (1f - popup.PopClock / PopSeconds) : 1f;
        }
    }

    /// <summary>The crit bounce after its pop: up and back down, in screen pixels.</summary>
    private static float Bounce(float clock) =>
        clock <= 0f || clock >= BounceSeconds ? 0f : BounceHeight * MathF.Sin(MathF.PI * clock / BounceSeconds);

    /// <summary>The highest the crit bounce will still lift it, in screen pixels: the full height until the peak, then its current height.</summary>
    private static float HopToCome(Popup popup)
    {
        if (popup.Kind != PopupKind.Critical) return 0f;
        float clock = popup.PopClock - CriticalPopSeconds;
        return clock < BounceSeconds / 2f ? BounceHeight : Bounce(clock);
    }

    /// <summary>
    /// Adds a popup, alternating left and right over its owner (Draw finds it a spot). If the owner is
    /// at the limit, a number is merged into the newest one of its kind (or any number). Crits are
    /// never merged; the oldest non-crit popup is removed to make room instead, same as for a word.
    /// </summary>
    private void Add(string owner, string over, Vector2 anchor, string sign, int amount, PopupKind kind, Color colour, bool number, float scale, float life, bool callout)
    {
        if (owner is not null && CountOver(owner) >= MostPerTarget)
        {
            Popup into = null;
            if (number && kind != PopupKind.Critical)
            {
                for (int i = _popups.Count - 1; i >= 0 && into is null; i--)
                    if (_popups[i].Owner == owner && _popups[i].Number && _popups[i].Kind == kind) into = _popups[i];
                for (int i = _popups.Count - 1; i >= 0 && into is null; i--)
                    if (_popups[i].Owner == owner && _popups[i].Number && _popups[i].Kind != PopupKind.Critical) into = _popups[i];
            }
            if (into is not null)
            {
                into.Amount += amount;
                into.Text = into.Sign + into.Amount;
                into.PopClock = 0f;
                into.Life = MathF.Max(into.Life, into.Clock + MergedSeconds);
                return;
            }
            // Nothing to merge into, so the oldest popup goes. Crits go last.
            int oldest = -1;
            for (int i = 0; i < _popups.Count && oldest < 0; i++)
                if (_popups[i].Owner == owner && _popups[i].Kind != PopupKind.Critical) oldest = i;
            for (int i = 0; i < _popups.Count && oldest < 0; i++)
                if (_popups[i].Owner == owner) oldest = i;
            if (oldest >= 0) _popups.RemoveAt(oldest);
        }

        float across = 0f;
        if (owner is not null)
        {
            int turn = _fans.GetValueOrDefault(owner);
            _fans[owner] = turn + 1;
            across = turn % 2 == 0 ? Fan * (turn % 4 == 0 ? -0.5f : 0.5f) : Fan * (turn % 4 == 1 ? 1f : -1f);
        }

        string text = number ? sign + amount : sign;
        _popups.Add(new Popup
        {
            Owner = owner, Over = over, Serial = _serial++, Anchor = anchor, Text = text, Kind = kind, Colour = colour, Number = number, Scale = scale,
            Life = life, RiseLife = life, Across = across, Amount = amount, Sign = number ? sign : "", Callout = callout,
        });
    }
}
