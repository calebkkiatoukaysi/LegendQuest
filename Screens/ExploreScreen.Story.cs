using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The story in a room: conversations, the scenes that play by themselves, what you're to do next in
/// the corner of the screen, the townsfolk strolling about, and landing at the harbour.
/// </summary>
/// <remarks>
/// Once the Prologue's over you land on the harbourside's quay with the Soul-Bound, the ship already
/// tied up behind you, and Act 1's card comes up. Then the harbour's own scene takes over (the Red
/// Gulls). The ship's crew stand on her deck. The scenes are data, in the zone files. Escape skips
/// the card.
/// </remarks>
public partial class ExploreScreen
{
    private const string FirstChapter = "Chapter 1  ·  Saltwind Welcome";
    private const string ControlsLine = "WASD or click to walk  ·  E to talk  ·  ALT to show all  ·  M for the zone map";

    /// <summary>The flag landing at the harbour sets once Act 1's card is done.</summary>
    public const string Arrived = "arrived";

    /// <summary>The harbour, and the props that are the ship and her near rail there.</summary>
    private const string HarbourZone = "docks";
    private const string ShipProp = "ship";
    private const string RailProp = "gangplank";

    /// <summary>Where what you're to do next goes, under the zone's name.</summary>
    private const float ObjectiveY = 50f;

    /// <summary>The ship's picture tied up, and her near rail's with the plank down on the pier, as tools/generate_harbour.py has them.</summary>
    private const int ShipMoored = 0;
    private const int PlankDown = 0;

    /// <summary>The black bars across the top and bottom while Act 1's card is up, how fast they come and go, and how long the card is up.</summary>
    private const int BarHeight = 70;
    private const float BarSeconds = 0.8f;
    private const float CardSeconds = 4.2f;

    /// <summary>How far up her side from her foot the ship's crew stand on her deck.</summary>
    private const float CrewOnDeck = -44f;

    /// <summary>Where the Soul-Bound ends up from you on the quay: a little ahead and a little deeper, so you're both looking along it at the trouble.</summary>
    private static readonly Vector2 SoulBoundAshore = new(20f, -12f);

    private readonly InputAction _skip = new(new[] { Buttons.Start, Buttons.Back }, new[] { Keys.Escape }, true);

    /// <summary>Chapter 1's card, which the arrival ends on.</summary>
    private readonly ChapterCard _chapterCard = new();

    /// <summary>Whether Act 1's card is up after landing, or None when it isn't.</summary>
    private enum Arriving { None, Card }

    private Arriving _arriving;
    private float _arrivalClock;
    private float _bars;
    private PropSprite _ship;
    private PropSprite _gangplank;
    private bool _talking;

    /// <summary>Stands everyone aboard a prop on its deck, wherever it's got to: in this room, that's the ship's crew. Called whenever the room's put together.</summary>
    /// <remarks>The zone file stands them at the back of the floor in front of her; the deck is CrewOnDeck up her side from her foot.</remarks>
    private void Board()
    {
        _ship = null;
        _gangplank = null;
        foreach (PropSprite prop in _everyProp)
        {
            if (prop.Definition.Id == ShipProp) _ship = prop;
            if (prop.Definition.Id == RailProp) _gangplank = prop;
        }
        if (_ship is not null) MoveShip(_ship.Offset);
    }

    /// <summary>Lands you on the harbourside's quay and puts Act 1's card up, if this is the harbour, the Prologue's over, and you've not landed yet.</summary>
    /// <remarks>The ship stays as the zone has her: tied up, with her plank down on the quay.</remarks>
    private void BeginArrival()
    {
        if (_zone.Id != HarbourZone || !_game.Flags.Contains(Prologue.Done) || _game.Flags.Contains(Arrived)) return;
        if (_walkers.Count < 2) return;

        _arriving = Arriving.Card;
        _arrivalClock = 0f;
        _bars = 1f;
        PlaceAshore();
        _camera.SnapTo((_walkers[0].Position + _walkers[1].Position) / 2f);
    }

    /// <summary>Esc skips Act 1's card. Nothing else does anything while it's up.</summary>
    /// <returns>True if it's up, so nothing else should look at the input.</returns>
    private bool HandleArrivalInput(InputState input)
    {
        if (_arriving == Arriving.None) return false;

        if (_skip.Occurred(input)) EndArrival();
        return true;
    }

    /// <summary>Runs Act 1's card a frame on.</summary>
    /// <returns>True if it's up, so the party and the camera are its to move.</returns>
    private bool UpdateArrival(GameTime gameTime)
    {
        if (_arriving == Arriving.None)
        {
            _bars = MathF.Max(0f, _bars - (float)gameTime.ElapsedGameTime.TotalSeconds / BarSeconds);
            return false;
        }

        _arrivalClock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_arrivalClock >= CardSeconds) EndArrival();

        foreach (WalkerSprite walker in _walkers) walker.Update(gameTime);
        _camera.Follow((_walkers[0].Position + _walkers[1].Position) / 2f, gameTime);
        return true;
    }

    /// <summary>Moves the ship off where she ties up, her near rail with her, and her crew on her deck.</summary>
    private void MoveShip(Vector2 offset)
    {
        _ship.Offset = offset;
        if (_gangplank is not null) _gangplank.Offset = offset;
        foreach (Npc npc in _everyNpc)
        {
            if (npc.Definition.Aboard != _ship.Definition.Id) continue;
            npc.Walker.Position = new Vector2(npc.Definition.Feet.X, _ship.Foot.Y + CrewOnDeck) + offset;
        }
    }

    /// <summary>Where you end up on the quay: the room's start, or where you are if it hasn't one.</summary>
    private Vector2 YouAshore() =>
        _room.Spawns.TryGetValue(ZoneLoader.StartSpawn, out MapSpawn start) ? start.Feet : _walkers[0].Position;

    /// <summary>Stands you and the Soul-Bound on the quay, both looking along it at the trouble.</summary>
    private void PlaceAshore()
    {
        Vector2 you = YouAshore();
        _walkers[0].Position = you;
        _walkers[1].Position = you + SoulBoundAshore;
        foreach (WalkerSprite walker in _walkers) walker.IsWalking = false;
        _walkers[0].Facing = Direction.Right;
        _walkers[1].Facing = Direction.Right;
    }

    /// <summary>Ends Act 1's card, whether it played out or got skipped: the ship tied up with her plank down, you both on the quay looking along it at the trouble, and the harbour's scene next.</summary>
    /// <remarks>The controls go up as a toast only with the tutorial's tips off. With them on, the tips teach the same things one at a time.</remarks>
    private void EndArrival()
    {
        if (_ship is not null)
        {
            MoveShip(Vector2.Zero);
            _ship.Frame = ShipMoored;
        }
        if (_gangplank is not null) _gangplank.Frame = PlankDown;
        PlaceAshore();
        _arriving = Arriving.None;

        _game.Flags.Add(Arrived);
        SelectLeader(0);
        SeedTrail();
        RefreshPresence();
        if (!TutorialsOn) _toast.Show(ControlsLine);
        if (!Autosave()) _toast.Show(AutosaveFailedLine);
    }

    /// <summary>Writes the autosave with everyone where they're stood, in the room they're in.</summary>
    private bool Autosave()
    {
        Leader.IsWalking = false;
        _game.RoomId = _room.Id;
        for (int i = 0; i < _walkers.Count; i++)
        {
            _game.Party[i].Feet = _walkers[i].Position;
            _game.Party[i].Facing = _walkers[i].Facing;
        }
        return SaveSystem.Write(SaveSystem.AutoSlot, _game);
    }

    /// <summary>Plays the first of the room's scenes that can play and hasn't, if nothing else is going on.</summary>
    /// <returns>True if one started.</returns>
    private bool PlayScenes()
    {
        if (_talking) return false;

        foreach (MapScene scene in _room.Scenes)
        {
            string key = _zone.Id + "/" + scene.Id;
            if (_game.Triggered.Contains(key) || !scene.Presence.Holds(_game.Flags)) continue;

            _game.Triggered.Add(key);
            Converse(DialogueCatalog.Get(scene.Talk), null);
            return true;
        }
        return false;
    }

    /// <summary>Starts a conversation over the room, with the room as the stage its cues play on. When it's over, whatever's to happen next does, and if it (or a travel-actor cue) sends the party somewhere, it goes.</summary>
    /// <param name="script">What gets said.</param>
    /// <param name="then">What happens after, or null.</param>
    private void Converse(DialogueScript script, Action then)
    {
        if (script is null || _talking) return;

        Halt();
        _talking = true;
        _toast.Clear(); // the room's last line would sit over the conversation's first
        var talk = new DialogueScreen(script, _game, Speaker, _random, this);
        talk.Happened += OnDialogue;
        talk.Finished += travel =>
        {
            _talking = false;
            travel ??= _cueTravel;
            _cueTravel = null;
            then?.Invoke();
            OpenAwaitedShop();
            OpenAwaitedTrainer();
            StartAwaitedFight();
            if (travel is null) return;

            string[] where = travel.Split(' ');
            GoTo(where[0], where[1]);
        };
        ScreenManager.AddScreen(talk);
    }

    /// <summary>Catches the room up with something a conversation did: people coming and going with the flags, and someone joining the party, going to wait at camp, or swapping places with someone waiting.</summary>
    private void OnDialogue(DialogueEvent happened)
    {
        switch (happened.Kind)
        {
            case DialogueEventKind.Flag:
                RefreshPresence();
                break;

            case DialogueEventKind.Recruited:
                CatchUpParty();
                break;

            case DialogueEventKind.Shop:
                _shopAfterTalk = happened.Id;
                break;

            case DialogueEventKind.Train:
                _trainAfterTalk = happened.Id;
                break;

            case DialogueEventKind.Fight:
                _fightAfterTalk = happened.Id;
                break;
        }
    }

    /// <summary>Who a speaker id in a conversation is: their name, the sheet their face comes off, and the imported picture whose head is their face instead, if they've one.</summary>
    /// <remarks>
    /// The party first, then whoever's in the room (whoever's waiting at camp too), then the story's
    /// cast wherever they are. A creature off a sheet has no face to give: its sheet isn't a person's,
    /// so the portrait's crop would come off the wrong part of it, and its frame is left empty. One
    /// drawn as an imported picture has, since the picture knows where its head is. A voice is
    /// whoever it's the voice of, found the same way, with no name: it's heard, not said by anyone
    /// there.
    /// </remarks>
    private (string Name, Texture2D Sheet, ImportedFigure Art) Speaker(string id)
    {
        if (Speakers.VoiceOf(id) is string whose)
        {
            (_, Texture2D sheet, ImportedFigure art) = Speaker(whose);
            return (string.Empty, sheet, art);
        }

        for (int i = 0; i < _game.Party.Count; i++)
            if (_game.Party[i].Id == id) return (_game.Party[i].Name, _walkers[i].Sheet, _walkers[i].Art);
        foreach (Npc npc in _everyNpc)
        {
            if (npc.Definition.Id == id || npc.Definition.Cast == id)
                return (npc.Definition.Name, npc.Definition.Creature is null ? npc.Walker.Sheet : null, npc.Walker.Art);
        }
        if (Cast.Get(id) is CastMember cast)
        {
            Texture2D sheet = cast.Look is not null ? SheetFor(cast.Look)
                : cast.Sheet is not null ? _content.Load<Texture2D>(Townsfolk.Texture(cast.Sheet)) : null;
            return (cast.Name, sheet, ImportedArt.Get(id));
        }
        return (id, null, null);
    }

    /// <summary>Walks every townsperson who's strolling somewhere a step nearer it. They stop and rest if they get there, or if anything's in the way.</summary>
    private void MoveTownsfolk(GameTime gameTime)
    {
        float step = Npc.StrollSpeed * (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (Npc npc in _npcs)
        {
            if (npc.Heading is not Vector2 to) continue;

            Vector2 at = npc.Walker.Position, gap = to - at;
            if (gap.Length() <= step)
            {
                npc.Arrive();
                continue;
            }

            Vector2 next = at + Vector2.Normalize(gap) * step;
            if (Crowded(npc, next))
            {
                npc.Arrive();
                continue;
            }

            npc.Walker.Position = next;
            npc.Walker.IsWalking = true;
            npc.Walker.Face(to);
        }
    }

    /// <summary>Whether a townsperson's feet (or a creature's) would leave the floor or bump into anything at a point: a prop, someone else, or the party.</summary>
    private bool Crowded(Npc mover, Vector2 at)
    {
        if (!_room.OnFloor(at)) return true;

        BoundingRectangle feet = mover.FootprintAt(at);
        foreach (PropSprite prop in AllProps())
            foreach (BoundingRectangle footprint in prop.Footprints)
                if (feet.CollidesWith(footprint)) return true;
        foreach (Npc other in _npcs)
            if (other != mover && feet.CollidesWith(other.Footprint)) return true;
        foreach (WalkerSprite walker in _walkers)
            if (feet.CollidesWith(Grown(FeetAt(walker.Position), 2f))) return true;
        return false;
    }

    /// <summary>The black bars, the skip hint and the act's card while the ship comes in.</summary>
    private void DrawArrival(SpriteBatch spriteBatch, float alpha)
    {
        if (_bars <= 0f) return;

        int height = (int)MathF.Round(BarHeight * _bars);
        spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, height), null,
            Color.Black * alpha, 0f, Vector2.Zero, SpriteEffects.None, Layers.Veil);
        spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle(0, LegendQuestGame.ScreenHeight - height, LegendQuestGame.ScreenWidth, height), null,
            Color.Black * alpha, 0f, Vector2.Zero, SpriteEffects.None, Layers.Veil);

        if (_arriving != Arriving.Card) return;

        float t = _arrivalClock / CardSeconds;
        float shown = MathHelper.Clamp(MathF.Min(t * 4f, (1f - t) * 3f), 0f, 1f) * alpha;
        _chapterCard.Draw(spriteBatch, FirstChapter, _game.Meter(Meters.Act), shown);
    }

    /// <summary>What you're to do next, under the zone's name, on its smudge.</summary>
    private void DrawObjective(SpriteBatch spriteBatch, float alpha)
    {
        if (string.IsNullOrEmpty(_game.Objective) || _arriving != Arriving.None) return;

        string text = _game.Objective.ToUpperInvariant();
        Vector2 size = _detailFont.MeasureString(text);
        var area = new Rectangle((int)Margin, (int)(ObjectiveY - HeadingSpread.Y), (int)size.X, (int)(size.Y + HeadingSpread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, area, (int)HeadingSpread.X, HeadingBacking * alpha);
        Text.Draw(spriteBatch, _detailFont, text, Margin, ObjectiveY, Palette.Torch * alpha, Palette.Shadow * alpha);
    }
}
