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
/// while you keep walking, ambient townsfolk chatter, and laying out all overhead lines so they don't overlap.
/// </summary>
/// <remarks>
/// One banter plays at a time. A new one waits for the current one; if one is already waiting, the new
/// one is dropped (three at once was too much to read). Lines whose speaker isn't present are skipped.
/// A conversation or menu over the room pauses the current line and restarts it after. If the
/// conversation changed the flags so the banter no longer applies (e.g. the Red Gulls got beaten
/// mid-banter), it stops. Party roaming banters need no trigger: after walking a while in silence, the
/// first one whose flags match and whose speakers are all in the party plays, once per game.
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

    /// <summary>Range for ambient chatter, in art pixels (five old tiles), and how many can chatter at once.</summary>
    private const float ChatterReach = 80f;
    private const int MostChattering = 2;

    /// <summary>Max width of an overhead line before it wraps, in screen pixels.</summary>
    private const float BubbleWidth = 380f;

    /// <summary>Gap between overhead items when one moves out of another's way, in screen pixels.</summary>
    private const int BubbleGap = 2;

    /// <summary>How far the soft backing behind an overhead line extends past it, horizontally and vertically.</summary>
    private static readonly Vector2 LineSpread = new(14f, 10f);

    /// <summary>Gap kept between an overhead line or prompt and the party cards, in screen pixels.</summary>
    private const int CardsClear = 10;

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

        _banterClock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_banterClock >= _banterLength + BanterGapSeconds) NextBanterLine();
    }

    /// <summary>Restarts the current banter line while a conversation or menu covers the room, so it can be read after.</summary>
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

    /// <summary>Lets nearby NPCs who've been quiet long enough say an ambient line, as long as fewer than two are already talking and no conversation is open.</summary>
    /// <remarks>Skips the NPC you're next to (their name and talk key are over their head) and anyone in a banter.</remarks>
    private void Chatter()
    {
        int chattering = 0;
        foreach (Npc npc in _npcs)
            if (npc.Chattering) chattering++;

        foreach (Npc npc in _npcs)
        {
            if (!npc.ReadyToChatter) continue;

            bool near = Vector2.Distance(Leader.Position, npc.Walker.Position) <= ChatterReach;
            if (!near || _talking || chattering >= MostChattering || npc == _nearNpc || SayingBanter(npc.Walker))
            {
                npc.WaitToChatter();
                continue;
            }

            npc.Chatter();
            chattering++;
        }
    }

    /// <summary>Lays out everything above heads this frame so nothing overlaps: the prompt stays put, speech goes above it, markers above that.</summary>
    /// <param name="bubbles">Filled with each line's screen area, rows, color and opacity.</param>
    /// <param name="marks">Filled with each marker's screen area, kind and bob phase.</param>
    private void LayOutOverheads(List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> bubbles,
        List<(Rectangle Box, MarkerKind Kind, float Phase)> marks)
    {
        var taken = new List<Rectangle>();
        if (PromptBox() is Rectangle prompt) taken.Add(prompt);
        PlaceBubbles(taken, bubbles);
        PlaceMarkers(taken, marks);
    }

    /// <summary>Places each overhead line (chatter and banter), lowest on screen first, each moved up out of the way of what's already there.</summary>
    /// <param name="taken">Screen areas already used above heads. Each line's area gets added.</param>
    /// <param name="bubbles">Filled with each line's screen area, rows, color and opacity.</param>
    private void PlaceBubbles(List<Rectangle> taken, List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> bubbles)
    {
        var said = new List<(Vector2 Head, string Text, Color Colour, float Shown)>();
        foreach (Npc npc in _npcs)
            if (npc.Line is string line) said.Add((HeadOnScreen(npc.Walker), TextTokens.Fill(line, _game), Palette.Bone, npc.LineAlpha));
        if (BanterSpeaking() is { } speaking)
            said.Add((HeadOnScreen(speaking.Walker), _banterText, speaking.Party ? Palette.Torch : Palette.Bone, BanterAlpha()));

        // The lowest speaker on screen is in front, so they keep their spot and the others move.
        said.Sort((a, b) => b.Head.Y.CompareTo(a.Head.Y));

        foreach ((Vector2 head, string text, Color colour, float shown) in said)
        {
            if (!OnScreen(head)) continue;

            List<string> rows = Text.Wrap(text, _detailFont, BubbleWidth);
            float width = 0f;
            foreach (string row in rows) width = MathF.Max(width, _detailFont.MeasureString(row).X);
            float height = rows.Count * _detailFont.LineSpacing;

            var box = new Rectangle((int)(head.X - width / 2f - LineSpread.X), (int)(head.Y - PromptGap - height - LineSpread.Y),
                (int)(width + LineSpread.X * 2f), (int)(height + LineSpread.Y * 2f));
            // Keep it off the screen edge, same margin as the heading, and off the party cards.
            box.X = Math.Clamp(box.X, (int)Margin, LegendQuestGame.ScreenWidth - (int)Margin - box.Width);
            box = ClearOfCards(box);
            // A line pushed up into the heading, keys and objective is dropped, since it would
            // cover them. Only chatter ever gets pushed that far.
            Rectangle placed = MakeRoom(box, taken);
            if (placed.Top < TopClear) continue;
            bubbles.Add((placed, rows, colour, shown));
        }
    }

    /// <summary>Moves a box sideways off the party cards in the top left, if it's on them.</summary>
    /// <param name="box">The box, in screen pixels.</param>
    private Rectangle ClearOfCards(Rectangle box)
    {
        Rectangle cards = PartyStrip.Area(_walkers.Count);
        cards.Inflate(CardsClear, CardsClear);
        if (cards.Intersects(box)) box.X = cards.Right;
        return box;
    }

    /// <summary>Moves a box up past anything it overlaps, then marks its area as taken.</summary>
    /// <param name="box">Starting position, in screen pixels.</param>
    /// <param name="taken">Areas already used.</param>
    /// <returns>The final position.</returns>
    private static Rectangle MakeRoom(Rectangle box, List<Rectangle> taken)
    {
        // Each move puts it above one of the others, so it can't take more moves than there are boxes.
        for (int moves = 0; moves < taken.Count; moves++)
        {
            Rectangle? under = null;
            foreach (Rectangle other in taken)
                if (other.Intersects(box)) under = other;
            if (under is not Rectangle hit) break;

            box.Y = hit.Top - BubbleGap - box.Height;
        }

        taken.Add(box);
        return box;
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
