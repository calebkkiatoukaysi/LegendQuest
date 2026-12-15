using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Overhead talk on the zone screen that isn't a conversation: trigger banter shown one line at a time
/// while you keep walking, ambient townsfolk chatter, and laying out everything over the room so
/// nothing overlaps.
/// </summary>
/// <remarks>
/// One banter plays at a time. A new one waits for the current one; if one is already waiting, the new
/// one is dropped (three at once was too much to read). Lines whose speaker isn't present are skipped.
/// A conversation or menu over the room pauses the current line and restarts it after. A line with no
/// room to show (a plaque or the prompt is where it would go) waits a moment for room, then shows where
/// it would be anyway; one under a toast waits for the toast to go. If the conversation changed the
/// flags so the banter no longer applies (e.g. the Red Gulls got beaten mid-banter), it stops. Party
/// roaming banters need no trigger: after walking a while in silence, the first one whose flags match
/// and whose speakers are all in the party plays, once per game.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Banter line timing: base time on screen, extra per letter, fade time, and the pause before the next line.</summary>
    private const float BanterLineSeconds = 2.2f;
    private const float BanterSecondsPerLetter = 0.05f;
    private const float BanterFadeInSeconds = 0.15f;
    private const float BanterFadeOutSeconds = 0.4f;
    private const float BanterGapSeconds = 0.35f;

    /// <summary>Cooldown before a repeatable trigger can start its banter again, in seconds of play.</summary>
    private const float BarkCooldownSeconds = 45f;

    /// <summary>Seconds of walking in silence before the party starts a roaming banter.</summary>
    private const float RoamQuietSeconds = 35f;

    /// <summary>Prefix for a roaming banter's id in the save's list of seen events, so it plays once per game.</summary>
    private const string RoamedPrefix = "party/";

    /// <summary>Seconds walked in silence.</summary>
    private float _roamQuiet;

    /// <summary>Range for ambient chatter, in art pixels (five old tiles), and how many lines can be over heads before nobody else starts chattering.</summary>
    private const float ChatterReach = 80f;
    private const int MostLines = 2;

    /// <summary>Max width of an overhead line before it wraps, in screen pixels.</summary>
    private const float BubbleWidth = 380f;

    /// <summary>How far a townsperson's chatter can move out of the way before it's left out, and how far banter or a line you asked for looks for room before it shows where it would be anyway. Across plus up, in screen pixels.</summary>
    private const int ChatterShift = 120;
    private const int LineShift = 320;

    /// <summary>How far the soft backing behind an overhead line extends past it, horizontally and vertically.</summary>
    private static readonly Vector2 LineSpread = new(14f, 10f);

    /// <summary>The shared screen space everything over the room is laid out in this frame.</summary>
    private readonly OverheadSpace _space = new();

    /// <summary>Where the prompt goes this frame, or null if there's nothing to prompt for.</summary>
    private Rectangle? _promptBox;

    /// <summary>Longest a banter line waits for room when it isn't under a toast, in seconds.</summary>
    private const float BanterMostWait = 2.5f;

    /// <summary>Whether the banter line had no room last frame, so it waits; how long it's waited; and whether it's shown yet, after which it stays.</summary>
    private bool _banterWaiting;
    private float _banterWaited;
    private bool _banterShown;

    /// <summary>The current banter, its current line, time shown and duration, and its text with tokens filled in.</summary>
    private Banter _banter;
    private int _banterLine;
    private float _banterClock;
    private float _banterLength;
    private string _banterText;

    /// <summary>The banter waiting for the current one to finish, or null.</summary>
    private Banter _banterNext;

    /// <summary>When each repeatable trigger last started its banter, in seconds of play, for the cooldown.</summary>
    private readonly Dictionary<string, double> _barked = new();

    /// <summary>Whether a trigger's banter can start: flags match, and for repeatable triggers the cooldown is over.</summary>
    /// <param name="trigger">A trigger with bark= set.</param>
    private bool CanBark(MapTrigger trigger)
    {
        if (!Banters.Get(trigger.Bark).CanPlay(_game.Flags)) return false;
        return trigger.Once || !_barked.TryGetValue(trigger.Id, out double last) || _game.PlaytimeSeconds - last >= BarkCooldownSeconds;
    }

    /// <summary>Starts a trigger's banter, or queues it if one is playing. Dropped if one is already queued.</summary>
    /// <param name="trigger">A trigger with bark= set whose banter can play.</param>
    private void Bark(MapTrigger trigger)
    {
        if (_banter is not null && _banterNext is not null) return;

        if (!trigger.Once) _barked[trigger.Id] = _game.PlaytimeSeconds;
        Banter banter = Banters.Get(trigger.Bark);
        if (_banter is not null)
        {
            _banterNext = banter;
            return;
        }

        _banter = banter;
        _banterLine = -1;
        NextBanterLine();
    }

    /// <summary>Counts silence while walking, and after long enough starts the first unplayed roaming banter whose speakers are all in the party.</summary>
    private void Roam(GameTime gameTime)
    {
        if (_banter is not null || _talking)
        {
            _roamQuiet = 0f;
            return;
        }

        if (!Leader.IsWalking) return;
        _roamQuiet += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_roamQuiet < RoamQuietSeconds) return;

        _roamQuiet = 0f;
        foreach (Banter banter in Banters.Roaming)
        {
            if (_game.Triggered.Contains(RoamedPrefix + banter.Id) || !banter.CanPlay(_game.Flags) || !AllInParty(banter)) continue;

            _game.Triggered.Add(RoamedPrefix + banter.Id);
            _banter = banter;
            _banterLine = -1;
            NextBanterLine();
            return;
        }
    }

    /// <summary>Whether everyone with a line in a banter is in the party, so none of it gets skipped.</summary>
    private bool AllInParty(Banter banter)
    {
        foreach (BanterLine line in banter.Lines)
            if (!_game.InParty(line.Speaker)) return false;
        return true;
    }

    /// <summary>Runs the banter timer and moves to the next line once the current one and its pause are done.</summary>
    private void UpdateBanter(GameTime gameTime)
    {
        if (_banter is null) return;

        if (!_banter.CanPlay(_game.Flags))
        {
            _banterLine = _banter.Lines.Count;
            NextBanterLine();
            return;
        }

        if (_banterWaiting)
        {
            HoldBanter();
            _banterWaited += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }
        _banterClock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_banterClock >= _banterLength + BanterGapSeconds) NextBanterLine();
    }

    /// <summary>Restarts the current banter line while a conversation or menu covers the room, or it has no room yet, so it can be read after.</summary>
    private void HoldBanter()
    {
        if (_banterClock < _banterLength) _banterClock = 0f;
    }

    /// <summary>Moves to the next banter line whose speaker is present, then to the queued banter when this one runs out, if it can still play.</summary>
    private void NextBanterLine()
    {
        while (_banter is not null)
        {
            while (_banter.CanPlay(_game.Flags) && ++_banterLine < _banter.Lines.Count)
            {
                BanterLine line = _banter.Lines[_banterLine];
                if (FindSpeaker(line.Speaker) is null) continue;

                _banterText = TextTokens.Fill(line.Line, _game);
                _banterLength = BanterLineSeconds + _banterText.Length * BanterSecondsPerLetter;
                _banterClock = 0f;
                _banterWaited = 0f;
                _banterShown = false;
                return;
            }

            _banter = _banterNext;
            _banterNext = null;
            _banterLine = -1;
        }
    }

    /// <summary>Who is saying the current banter line, and whether they're in the party.</summary>
    /// <returns>Null between lines, with no banter, or if the speaker left mid-line.</returns>
    private (WalkerSprite Walker, bool Party)? BanterSpeaking()
    {
        if (_banter is null || _banterClock >= _banterLength) return null;
        return FindSpeaker(_banter.Lines[_banterLine].Speaker);
    }

    /// <summary>Finds a banter speaker: a party member by id (you, the Soul-Bound, a companion) or a room NPC by id.</summary>
    /// <param name="id">The line's speaker.</param>
    /// <returns>Their sprite and whether they're in the party, or null if not present.</returns>
    private (WalkerSprite Walker, bool Party)? FindSpeaker(string id)
    {
        for (int i = 0; i < _game.Party.Count; i++)
            if (_game.Party[i].Id == id) return (_walkers[i], true);
        foreach (Npc npc in _npcs)
            if (npc.Definition.Id == id) return (npc.Walker, false);
        return null;
    }

    /// <summary>Whether a sprite is saying the current banter line.</summary>
    private bool SayingBanter(WalkerSprite walker) => BanterSpeaking() is { } speaking && speaking.Walker == walker;

    /// <summary>Current banter line opacity, 0 to 1, for fading in and out.</summary>
    private float BanterAlpha() =>
        MathHelper.Clamp(MathF.Min(_banterClock / BanterFadeInSeconds, (_banterLength - _banterClock) / BanterFadeOutSeconds), 0f, 1f);

    /// <summary>Lets nearby NPCs who've been quiet long enough say an ambient line, as long as fewer than two lines are already over heads and no conversation is open.</summary>
    /// <remarks>
    /// Every line counts, fading or not: chatter, a line you asked for, and the banter. Skips the NPC
    /// you're next to (their name and talk key are over their head) and anyone in a banter.
    /// </remarks>
    private void Chatter()
    {
        int chattering = BanterSpeaking() is null ? 0 : 1;
        foreach (Npc npc in _npcs)
            if (npc.Line is not null) chattering++;

        foreach (Npc npc in _npcs)
        {
            if (!npc.ReadyToChatter) continue;

            bool near = Vector2.Distance(Leader.Position, npc.Walker.Position) <= ChatterReach;
            if (!near || _talking || chattering >= MostLines || npc == _nearNpc || SayingBanter(npc.Walker))
            {
                npc.WaitToChatter();
                continue;
            }

            npc.Chatter();
            chattering++;
        }
    }

    /// <summary>
    /// Lays out everything over the room this frame in one shared space, so nothing overlaps or sits on
    /// the HUD: the HUD goes in first, then the prompt (which stays put, or hides under a toast), the
    /// room's plaques, chevrons and labels, the names over heads, the lines people say, and the markers.
    /// </summary>
    /// <param name="gameTime">Frame time, for the indicators' pulse and bob.</param>
    /// <param name="bubbles">Filled with each line's screen area, rows, color and opacity.</param>
    /// <param name="marks">Filled with each marker's screen area, kind and bob phase.</param>
    private void LayOutOverheads(GameTime gameTime, List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> bubbles,
        List<(Rectangle Box, MarkerKind Kind, float Phase)> marks)
    {
        (Rectangle cards, Rectangle[] hud) = HudAreas();
        int top = TopClear + HudDrop;
        _space.Begin(new Rectangle((int)Margin, top, LegendQuestGame.ScreenWidth - (int)Margin * 2, LegendQuestGame.ScreenHeight - top), cards, hud);

        IndicatorFrame indicators = Indicators();
        // The prompt stays put, but not under a toast. E still works while it's hidden.
        // Drawn where Pin put it, since lifting it over a face can land it back on the cards.
        _promptBox = PromptBox() is Rectangle prompt && _space.Pin(ref prompt) ? prompt : null;
        _indicators.LayOut(_camera, indicators, gameTime, _space);
        PlaceBubbles(bubbles);
        PlaceMarkers(marks);
    }

    /// <summary>Places each overhead line, the banter first and then the rest lowest on screen first, each moved out of the way of what's already there.</summary>
    /// <remarks>
    /// Chatter that would have to move far from its speaker is left out. A line you asked for with no
    /// room near its speaker shows where it would be anyway, unless a toast is there. A banter line
    /// with no room waits (see the class remarks).
    /// </remarks>
    /// <param name="bubbles">Filled with each line's screen area, rows, color and opacity.</param>
    private void PlaceBubbles(List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> bubbles)
    {
        if (BanterSpeaking() is { } speaking && OnScreen(HeadOnScreen(speaking.Walker)))
        {
            (Rectangle box, List<string> rows) = Bubble(HeadOnScreen(speaking.Walker), _banterText);
            Rectangle? placed = _space.Fit(box, LineShift);
            Rectangle spot = _space.Sideways(box);
            if (placed is null && (_banterShown || _banterWaited >= BanterMostWait) && !(_toast.Area(ToastTop) is Rectangle toast && toast.Intersects(spot)))
            {
                placed = spot;
                _space.Take(spot);
            }

            if (placed is Rectangle shown)
            {
                bubbles.Add((shown, rows, speaking.Party ? Palette.Torch : Palette.Bone, BanterAlpha()));
                _banterShown = true;
            }
            else _banterWaiting = true;
        }

        var said = new List<(Npc Speaker, Vector2 Head, string Text, float Shown, bool Asked)>();
        foreach (Npc npc in _npcs)
            if (npc.Line is string line)
                said.Add((npc, HeadOnScreen(npc.Walker), TextTokens.Fill(line, _game), npc.LineAlpha, !npc.Chattering));

        // The lowest speaker on screen is in front, so they keep their spot and the others move.
        said.Sort((a, b) => b.Head.Y.CompareTo(a.Head.Y));

        foreach ((Npc speaker, Vector2 head, string text, float opacity, bool asked) in said)
        {
            if (!OnScreen(head)) continue;
            (Rectangle box, List<string> rows) = Bubble(head, text);
            Rectangle? placed = _space.Fit(box, asked ? LineShift : ChatterShift);

            // A line you asked for shows even with no room, unless a toast is over it.
            Rectangle spot = _space.Sideways(box);
            if (placed is null && asked && !(_toast.Area(ToastTop) is Rectangle toast && toast.Intersects(spot)))
            {
                placed = spot;
                _space.Take(spot);
            }
            if (placed is Rectangle at) bubbles.Add((at, rows, Palette.Bone, opacity));
            // A line you asked for that a toast is covering waits for it to go.
            else if (asked) speaker.LineWaiting = true;
        }
    }

    /// <summary>Where an overhead line would like to go, just over a head, and its wrapped rows.</summary>
    /// <param name="head">Top of the speaker's head (or their nameplate) on screen.</param>
    /// <param name="text">The line.</param>
    private (Rectangle Box, List<string> Rows) Bubble(Vector2 head, string text)
    {
        List<string> rows = Text.Wrap(text, _detailFont, BubbleWidth);
        float width = 0f;
        foreach (string row in rows) width = MathF.Max(width, _detailFont.MeasureString(row).X);
        float height = rows.Count * _detailFont.LineSpacing;
        var box = new Rectangle((int)(head.X - width / 2f - LineSpread.X), (int)(head.Y - PromptGap - height - LineSpread.Y),
            (int)(width + LineSpread.X * 2f), (int)(height + LineSpread.Y * 2f));
        return (box, rows);
    }

    /// <summary>Draws each overhead line on its soft backing, fading in and out. Party lines use the torchlight color, same as speaker names in conversations.</summary>
    /// <param name="spriteBatch">Linear-sampled batch, back to front.</param>
    /// <param name="bubbles">Layout from LayOutOverheads.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawBubbles(SpriteBatch spriteBatch, List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> bubbles, float alpha)
    {
        foreach ((Rectangle box, List<string> rows, Color colour, float shown) in bubbles)
        {
            float fade = shown * alpha;
            var area = new Rectangle(box.X + (int)LineSpread.X, box.Y, box.Width - (int)LineSpread.X * 2, box.Height);
            Text.DrawBacking(spriteBatch, _glow, area, (int)LineSpread.X, Palette.Backing * fade);

            for (int i = 0; i < rows.Count; i++)
                Text.Draw(spriteBatch, _detailFont, rows[i], box.Center.X, box.Y + LineSpread.Y + i * _detailFont.LineSpacing,
                    colour * fade, Palette.Shadow * fade, centred: true);
        }
    }

    /// <summary>Whether a point is on screen.</summary>
    private static bool OnScreen(Vector2 point) =>
        point.X >= 0f && point.Y >= 0f && point.X < LegendQuestGame.ScreenWidth && point.Y < LegendQuestGame.ScreenHeight;
}
