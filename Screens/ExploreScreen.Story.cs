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
/// Story handling in a room: conversations, auto-playing scenes, the objective in the corner,
/// wandering townsfolk, and arriving at the harbour.
/// </summary>
/// <remarks>
/// After the Prologue you land on the harbour quay with the Soul-Bound, the ship already docked behind
/// you, and Act 1's title card shows. Then the harbour's own scene (the Red Gulls) takes over. The
/// ship's crew stand on its deck. Scenes are data in the zone files. Escape skips the card.
/// </remarks>
public partial class ExploreScreen
{
    private const string FirstChapter = "Chapter 1  ·  Saltwind Welcome";
    private const string ControlsLine = "WASD or click to walk  ·  E to talk  ·  ALT to show all  ·  M for the zone map";

    /// <summary>Flag set once Act 1's card is done after landing.</summary>
    public const string Arrived = "arrived";

    /// <summary>The harbour zone, and the props for the ship and its near rail.</summary>
    private const string HarbourZone = "docks";
    private const string ShipProp = "ship";
    private const string RailProp = "gangplank";

    /// <summary>The objective's plate under the place's name: its top and height, the scale of its "!", the gap before its words, and the widest the words go before they're drawn smaller. Screen pixels.</summary>
    private const int ObjectiveY = 50;
    private const int ObjectiveHeight = 48;
    private const float ObjectiveBangScale = 2f;
    private const int ObjectiveGap = 6;
    private const float ObjectiveWidth = 900f;

    /// <summary>Frames for the docked ship and its near rail with the plank down, as tools/generate_harbour.py makes them.</summary>
    private const int ShipMoored = 0;
    private const int PlankDown = 0;

    /// <summary>Letterbox bar height while Act 1's card is up, how fast they slide, and how long the card shows.</summary>
    private const int BarHeight = 70;
    private const float BarSeconds = 0.8f;
    private const float CardSeconds = 4.2f;

    /// <summary>How far up the ship's side from its base the crew stand.</summary>
    private const float CrewOnDeck = -44f;

    /// <summary>The Soul-Bound's offset from you on the quay: a bit ahead and deeper, so you both look down the quay at the trouble.</summary>
    private static readonly Vector2 SoulBoundAshore = new(20f, -12f);

    private readonly InputAction _skip = new(new[] { Buttons.Start, Buttons.Back }, new[] { Keys.Escape }, true);

    /// <summary>Chapter 1's card, shown at the end of the arrival.</summary>
    private readonly ChapterCard _chapterCard = new();

    /// <summary>Whether Act 1's card is up after landing.</summary>
    private enum Arriving { None, Card }

    private Arriving _arriving;
    private float _arrivalClock;
    private float _bars;
    private PropSprite _ship;
    private PropSprite _gangplank;
    private bool _talking;

    /// <summary>Moves anyone aboard a prop up onto its deck (in this room, the ship's crew). Called whenever the room is built.</summary>
    /// <remarks>The zone file puts them at the back of the floor in front of the ship; the deck is CrewOnDeck up from its base.</remarks>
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

    /// <summary>Puts you on the quay and shows Act 1's card, if this is the harbour, the Prologue is done, and you haven't landed yet.</summary>
    /// <remarks>The ship stays as the zone has it: docked, with the plank down.</remarks>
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

    /// <summary>Esc skips Act 1's card. Nothing else works while it's up.</summary>
    /// <returns>True if it's up, so nothing else should handle input.</returns>
    private bool HandleArrivalInput(InputState input)
    {
        if (_arriving == Arriving.None) return false;

        if (_skip.Occurred(input)) EndArrival();
        return true;
    }

    /// <summary>Updates Act 1's card.</summary>
    /// <returns>True if it's up, so it controls the party and camera.</returns>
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

    /// <summary>Moves the ship from its docked spot, along with its near rail and crew.</summary>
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

    /// <summary>Your spot on the quay: the room's start spawn, or where you are if it has none.</summary>
    private Vector2 YouAshore() =>
        _room.Spawns.TryGetValue(ZoneLoader.StartSpawn, out MapSpawn start) ? start.Feet : _walkers[0].Position;

    /// <summary>Places you and the Soul-Bound on the quay, both facing down it toward the trouble.</summary>
    private void PlaceAshore()
    {
        Vector2 you = YouAshore();
        _walkers[0].Position = you;
        _walkers[1].Position = you + SoulBoundAshore;
        foreach (WalkerSprite walker in _walkers) walker.IsWalking = false;
        _walkers[0].Facing = Direction.Right;
        _walkers[1].Facing = Direction.Right;
    }

    /// <summary>Ends Act 1's card, whether it finished or was skipped: ship docked with plank down, you both on the quay, and the harbour scene next.</summary>
    /// <remarks>The controls toast only shows with tutorial tips off. With tips on, they teach the same things one at a time.</remarks>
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

    /// <summary>Writes the autosave with everyone's current positions and room.</summary>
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

    /// <summary>Plays the first room scene that can play and hasn't yet, if nothing else is happening.</summary>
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

    /// <summary>Starts a conversation over the room, with the room as the stage for its cues. When it ends, the follow-up runs, and if it (or a travel-actor cue) sends the party somewhere, it goes.</summary>
    /// <param name="script">The conversation.</param>
    /// <param name="then">What happens after, or null.</param>
    private void Converse(DialogueScript script, Action then)
    {
        if (script is null || _talking) return;

        Halt();
        _talking = true;
        _toast.Clear(); // otherwise the room's last line covers the conversation's first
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

    /// <summary>Updates the room for something a conversation did: NPCs appearing or leaving with the flags, and someone joining, going to camp, or swapping with a camper.</summary>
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

    /// <summary>Looks up a conversation speaker id: their name, their portrait sheet, and their imported sprite (whose head is used instead) if they have one.</summary>
    /// <remarks>
    /// Checks the party first, then room NPCs (including campers), then the story cast. Sheet creatures
    /// get no portrait because the crop would come from the wrong part of a non-human sheet; imported
    /// sprites do, since they know where the head is. A "voice" is looked up the same way but has no
    /// name, since it's heard, not spoken by anyone present.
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

    /// <summary>Moves each wandering townsperson a step toward their goal. They stop when they arrive or something's in the way.</summary>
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

    /// <summary>Whether a townsperson's (or creature's) feet at a point would leave the floor or hit something: a prop, another NPC, or the party.</summary>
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

    /// <summary>Draws the letterbox bars, the skip hint and the act card during the arrival.</summary>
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

    /// <summary>The objective's plate, sized to its words, or null if there's no objective to show.</summary>
    private Rectangle? ObjectivePlate()
    {
        if (string.IsNullOrEmpty(_game.Objective) || _arriving != Arriving.None) return null;

        float words = MathF.Min(ObjectiveWidth, _detailFont.MeasureString(_game.Objective.ToUpperInvariant()).X);
        int width = ObjectiveWordsLeft + (int)MathF.Ceiling(words) + HudPlate.Lip + ObjectiveGap;
        return new Rectangle(PartyStrip.Left, ObjectiveY, width, ObjectiveHeight);
    }

    /// <summary>How far in from the plate's left the objective's words start: past the "!".</summary>
    private static int ObjectiveWordsLeft => HudPlate.Lip + (int)(MarkerCell * ObjectiveBangScale) - ObjectiveGap;

    /// <summary>Draws the objective's plate and the gold "!" on it, the same one a quest giver has. Goes in a point-sampled batch.</summary>
    private void DrawObjectivePlate(SpriteBatch spriteBatch, float alpha)
    {
        if (ObjectivePlate() is not Rectangle plate) return;

        HudPlate.Draw(spriteBatch, _plate, plate, alpha);
        var bang = new Vector2(plate.X + HudPlate.Rim, plate.Center.Y - MarkerCell * ObjectiveBangScale / 2f);
        spriteBatch.Draw(_markers, bang, Cell(BangColumn, MarkerKind.Quest), Color.White * alpha, 0f, Vector2.Zero, ObjectiveBangScale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws the objective's words on its plate, in gold under the place's name. Goes in a linear-sampled batch after DrawObjectivePlate.</summary>
    private void DrawObjective(SpriteBatch spriteBatch, float alpha)
    {
        if (ObjectivePlate() is not Rectangle plate) return;

        Text.Draw(spriteBatch, _detailFont, _game.Objective.ToUpperInvariant(), plate.X + ObjectiveWordsLeft, plate.Center.Y - _detailFont.LineSpacing / 2f + 1f,
            Palette.Torch * alpha, Palette.Shadow * alpha, width: ObjectiveWidth);
    }
}
