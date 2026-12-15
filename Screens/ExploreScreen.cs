using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Collisions;
using LegendQuest.Combat;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The zone screen: shows one side-view room of a zone at a time, with its painting, props, usable
/// objects, NPCs, the party, and darkness for dark rooms.
/// </summary>
/// <remarks>
/// Based on The Black Box's lobby screen, but rooms are read from a zone file instead of being in code.
/// A room is screen height and up to three screens wide; the camera slides along it and stops at the
/// ends, and everyone on the floor band is sorted by how far down their feet are. Rooms in a zone swap
/// inside this screen with a quick fade and an autosave; another zone is a new screen via the loading
/// screen. Split into partials: this one handles walking, drawing and room swaps; Party has the party
/// and followers; Pointer the mouse; World objects, talking, triggers, doors and exits; Banter the
/// banter and overhead lines; Markers the "!"s; Camp the campers; Tutorial the tips; Story the
/// conversations and the ship arrival; Stage the room as a cutscene stage. Fights are in Combat and the
/// Combat* partials, which take over input, update and drawing while a fight is on.
/// </remarks>
public partial class ExploreScreen : GameScreen
{
    /// <summary>Walk speed, in art pixels per second.</summary>
    /// <remarks>2 tiles a second (128 screen pixels), so a screen takes 12.5 s to cross. It's under WalkerSprite's stroll speed so the party plays the walk, not the jog.</remarks>
    private const float WalkSpeed = 32f;

    /// <summary>Smallest push (squared) that counts as walking, so stick drift doesn't move anyone.</summary>
    private const float MinimumPush = 0.04f;

    /// <summary>Horizontal push needed to turn that way. Walking mostly up or down with a bit of sideways keeps the current facing.</summary>
    private const float TurnPush = 0.2f;

    /// <summary>Zone fade in/out time.</summary>
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.8);

    /// <summary>Fade out and fade in time when changing rooms within a zone, in seconds. Same as any whole scene's fade (Ui.Slow).</summary>
    private static readonly float RoomFadeSeconds = (float)Ui.Slow.TotalSeconds;

    /// <summary>Footsteps: volume, pitch variation, and pan range.</summary>
    private const float StepVolume = 0.8f;
    private const float StepPitch = 0.1f;
    private const float StepPan = 0.12f;

    /// <summary>Flickering torch light in dark rooms: radius (painting units, so smaller in world pixels in a room with people bigger) and color at full strength.</summary>
    private const float GlowRadius = 40f;
    private static readonly Color GlowColor = new Color(255, 150, 70) * 0.16f;

    /// <summary>Margin from the screen's edges for the HUD's words, in screen pixels.</summary>
    private const float Margin = 24f;

    /// <summary>
    /// The plate in the top left with the place's name and, under it, the objective: where its bottom
    /// sits (just over the party cards), its height with the name alone, the text inset, the name's top
    /// offset, how far under it the objective's row is, how much taller the objective makes the plate,
    /// and the widest a row goes before it's drawn smaller. Screen pixels.
    /// </summary>
    private const int PlaceBottom = 90;
    private const int PlaceHeight = 48;
    private const int PlaceInset = 18;
    private const int PlaceNameDrop = 6;
    private const int PlaceRowDrop = 32;
    private const int PlaceObjectiveRoom = 34;
    private const float PlaceWidth = 660f;

    /// <summary>The objective's gold "!": its draw scale, and how much room it takes before the words.</summary>
    private const float ObjectiveBangScale = 2f;
    private const int ObjectiveBangRoom = 22;

    /// <summary>Top of the key hints in the top right corner, and the outline round their words, in screen pixels. The outline's thick, since a room can be busy behind them.</summary>
    private const float HintsY = 10f;
    private const int HintOutline = 2;

    /// <summary>The keys in the top right corner. Tab is left out while you're alone, since there's nobody to switch to.</summary>
    private static readonly KeyHint[] Hints = { new("SWITCH", "TAB"), new("SHOW ALL", "ALT"), new("MAP", "M"), new("PAUSE", "ESC") };
    private static readonly KeyHint[] HintsAlone = { Hints[1], Hints[2], Hints[3] };

    /// <summary>Separator between the zone name and room name in the heading.</summary>
    private const string HeadingJoin = "  ·  ";

    /// <summary>How far down the screen the place's plate and the keys reach, in screen pixels. Lines people say keep below it.</summary>
    private const int TopClear = PlaceBottom + 4;

    /// <summary>Top of a toast's text in a room, in screen pixels: below the place's plate and the keys.</summary>
    private const float ToastTop = 128f;

    private readonly InputAction _pause = new(new[] { Buttons.Start, Buttons.Back }, new[] { Keys.Escape }, true);
    private readonly InputAction _walkUp = new(new[] { Buttons.DPadUp }, new[] { Keys.W, Keys.Up }, false);
    private readonly InputAction _walkDown = new(new[] { Buttons.DPadDown }, new[] { Keys.S, Keys.Down }, false);
    private readonly InputAction _walkLeft = new(new[] { Buttons.DPadLeft }, new[] { Keys.A, Keys.Left }, false);
    private readonly InputAction _walkRight = new(new[] { Buttons.DPadRight }, new[] { Keys.D, Keys.Right }, false);
    private readonly InputAction _showEverything = new(new[] { Buttons.LeftShoulder }, new[] { Keys.LeftAlt, Keys.RightAlt }, false);

    private readonly SaveData _game;
    private readonly ZoneDefinition _zone;
    private readonly List<PropSprite> _props = new();
    private readonly List<PropSprite> _everyProp = new();
    private readonly List<TorchSprite> _torches = new();
    private readonly List<Npc> _npcs = new();
    private readonly List<Npc> _everyNpc = new();
    private readonly Camera2D _camera = new(new Point(LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight));
    private readonly Paperdoll _paperdoll = new();
    private readonly Random _random = ProofSeed is int seed ? new Random(seed) : new Random();

    /// <summary>Prop ids from the room file, for the props that have one, so a scene can show or hide them.</summary>
    private readonly Dictionary<PropSprite, string> _propIds = new();

    /// <summary>RNG seed for every zone in the proof run, so fights play out the same each time. Null for random.</summary>
    internal static int? ProofSeed { get; set; }

    /// <summary>Baked party sprite sheets, one per look, so lookalikes share one.</summary>
    private readonly Dictionary<string, Texture2D> _sheets = new();

    /// <summary>The current room, its painting, and its walking.</summary>
    private RoomDefinition _room;
    private RoomScene _scene;
    private RoomWalker _walk;

    /// <summary>The room and spawn you're moving to while the current room fades out, or null.</summary>
    private (string Room, string Spawn)? _roomChange;

    /// <summary>Room change fade amount, 0 (none) to 1 (black), and whether it's fading back in.</summary>
    private float _roomFade;
    private bool _roomFadingIn;

    /// <summary>The next room being built under the full fade, one part a frame, or null.</summary>
    private System.Collections.IEnumerator _building;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _detailFont;
    private Texture2D _glow;
    private Texture2D _plate;
    private bool _stepLeft;

    /// <summary>The key hints in the top corner, and the key and action word over what you're next to. Both sit straight over the room, so their words are outlined.</summary>
    private readonly HintBar _hints = new() { Words = Palette.Bone, Outline = HintOutline };
    private readonly HintBar _promptKey = new() { Words = Palette.Torch, Outline = HintOutline };

    /// <summary>Whether Alt is held, which shows every badge, name, label and glint at once.</summary>
    private bool _showAll;

    /// <summary>Opens the zone and room the save says.</summary>
    /// <param name="game">The game being played.</param>
    public ExploreScreen(SaveData game)
    {
        _game = game;
        _zone = ZoneCatalog.Get(game.ZoneId);
        _room = _zone.Room(game.RoomId ?? string.Empty) ?? _zone.RoomOfSpawn(ZoneLoader.StartSpawn);
        _world = new WorldState(game, _zone.Id);

        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        foreach (PartyMember member in game.Party)
        {
            _walkers.Add(new WalkerSprite());
            _members.Add(member);
        }
    }

    /// <summary>This zone's id, so the proof run and the zone map can tell zone screens apart.</summary>
    internal string ZoneId => _zone.Id;

    /// <summary>Loads the room and its NPCs (and the fight art if a fight can start here), places the party from the save, and starts the zone music.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _cursor = ScreenManager.Game.Services.GetService<CursorSprite>();

        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _glow = _content.Load<Texture2D>("glow");
        _marks = _content.Load<Texture2D>("map-marks");
        _markers = _content.Load<Texture2D>("markers");
        _plate = _content.Load<Texture2D>(HudPlate.Asset);
        _hints.LoadContent(_content);
        _promptKey.LoadContent(_content);
        _toast.LoadContent(_content);
        _tooltip.LoadContent(_content, ScreenManager.BlankTexture);
        _strip.LoadContent(_content, ScreenManager.GraphicsDevice);
        _indicators.LoadContent(_content);
        LoadTutorial();

        // A zone with fights loads their art now, behind the loading screen, not as the first fight starts.
        if (HasFights()) LoadCombat();

        // Party sprites are baked from the paperdoll, each with their look and gear.
        _paperdoll.LoadContent(_content);
        for (int i = 0; i < _walkers.Count; i++) DressWalker(_walkers[i], _game.Party[i]);

        EnterRoom();
        Arrive();
        _camera.SnapTo(Leader.Position);
        _chapterCard.LoadContent(_content);
        BeginArrival();

        _audio.PlaySong(_zone.Music);
    }

    /// <summary>Whether a fight can start in this zone: one of its rooms holds a story fight's foes or a field.</summary>
    private bool HasFights() =>
        EncounterCatalog.FightRooms().Concat(EncounterCatalog.FieldRooms()).Any(room => _zone.Rooms.Contains(room));

    /// <summary>Unloads the room and zone, and disposes what the content manager didn't create: the baked sheets, the strip's pixel and the fight HUD's sweep and glint.</summary>
    public override void Unload()
    {
        _scene?.Unload();
        _pixelWorld.Dispose();
        foreach (Texture2D sheet in _sheets.Values) sheet.Dispose();
        _strip.Unload();
        _hud.Unload();
        _content?.Unload();
    }

    /// <summary>Handles the pause menu, tip cards, zone map, character switching, using things, the mouse, and walking. Nothing while a room is fading.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        _showAll = _proofAlt || _showEverything.Occurred(input);
        if (_roomChange is not null || _roomFade > 0f) return;
        if (HandleArrivalInput(input)) return;
        if (HandleCombatInput(gameTime, input)) return;

        if (_pause.Occurred(input))
        {
            Halt();
            ScreenManager.AddScreen(new PauseMenuScreen(() => OpenInventory(InventoryPage.Bag), journal: OpenJournal));
            return;
        }

        if (HandleTutorialInput(input)) return;
        if (HandleDebugInput(input)) return;
        if (HandleInventoryInput(input)) return;
        if (HandleJournalInput(input)) return;
        if (HandleClassesInput(input)) return;

        if (_openMap.Occurred(input))
        {
            OpenMap(null);
            return;
        }

        if (HandleSwitching(input)) return;
        if (HandleRestInput(input)) return;

        if (_use.Occurred(input) && UseNearest()) return;

        HandlePointer(input);

        // Keyboard movement always overrides a mouse path.
        Vector2 push = ReadMovement(input);
        if (push.LengthSquared() >= MinimumPush)
        {
            StopPath();
            Walk(Leader, push, WalkSpeed, gameTime, null);
        }
        else if (!FollowPath(gameTime))
        {
            Leader.IsWalking = false;
        }
    }

    /// <summary>Updates everything that moves by itself (party, NPCs, torches, ambient life, camera, clock, and any leftover scene shake or tint), checks what you walked into, then runs banter and townsfolk chatter. Only the fade runs while a room is fading.</summary>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has input focus.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        UpdateTutorial(gameTime);

        // Paused: nothing moves, not even the clock, and the banter line waits.
        if (!IsActive)
        {
            foreach (WalkerSprite walker in _walkers) walker.IsWalking = false;
            HoldBanter();
            return;
        }

        _game.PlaytimeSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        if (UpdateRoomChange(gameTime)) return;

        SettleStage(gameTime);
        _scene.Update(gameTime);
        UpdateRest(gameTime);
        if (UpdateCombat(gameTime)) return;

        MoveTownsfolk(gameTime);
        foreach (Npc npc in _npcs) npc.Update(gameTime);
        foreach (TorchSprite torch in _torches) torch.Update(gameTime);
        _toast.Update(gameTime);
        WatchQuests();
        if (WatchActEnd()) return;
        if (UpdateArrival(gameTime)) return;
        if (ResumeSavedFight()) return;
        if (PlayScenes()) return;

        MoveFollowers(gameTime);
        foreach (WalkerSprite walker in _walkers) walker.Update(gameTime);
        FidgetParty(gameTime);
        _camera.Follow(Leader.Position, gameTime);

        FindNearest();
        CheckAreas();
        if (UpdateField(gameTime)) return;
        UpdateBanter(gameTime);
        Roam(gameTime);
        Chatter();
    }

    /// <summary>
    /// Starts drawing the world. In the pixel look it draws to the art-pixel buffer (PixelWorld) with the
    /// camera snapped to whole art pixels; in the painted look it draws straight to the screen.
    /// </summary>
    /// <param name="shake">Screen shake, applied after the camera.</param>
    /// <returns>The matrix to put after the camera's for everything in the world: the shake, plus the scale down to art pixels in the pixel look.</returns>
    private Matrix BeginWorld(Matrix shake)
    {
        _inPixelWorld = ArtSettings.Pixel;
        _camera.Grain = _inPixelWorld ? ArtSettings.ArtScale : 1;
        if (!_inPixelWorld) return shake;
        _pixelWorld.Begin(ScreenManager.GraphicsDevice);
        return PixelWorld.Lens(shake);
    }

    /// <summary>Finishes drawing the world. In the pixel look, scales the art-pixel buffer up onto the screen.</summary>
    private void EndWorld(SpriteBatch spriteBatch)
    {
        if (_inPixelWorld) _pixelWorld.End(spriteBatch);
        _inPixelWorld = false;
    }

    /// <summary>The pixel look's art-pixel world buffer, and whether the world is being drawn to it right now.</summary>
    private readonly PixelWorld _pixelWorld = new();
    private bool _inPixelWorld;

    /// <summary>Draws the room background, everyone on the floor sorted by depth in the room's (or a scene's) tint, the foreground, darkness, light, then overhead text and the screen layer. Just plum while the next room is being built.</summary>
    public override void Draw(GameTime gameTime)
    {
        // Half built under the full fade, so there's nothing to see yet.
        if (_building is not null)
        {
            ScreenManager.FadeBackBufferToPlum(1f);
            return;
        }

        if (InCombat)
        {
            DrawCombat(gameTime);
            return;
        }

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        if (_barUp > 0f) SlideFightBar(gameTime, false);
        Matrix lens = BeginWorld(_cueShake.Transform);
        Matrix world = _camera.Transform * lens;
        float pixel = _camera.Pixel;
        Color tint = WorldTint;

        // 1. Background: sky, far layer, tile strip and mid layer.
        _scene.DrawBack(gameTime, spriteBatch, _camera, tint, lens);

        // 2. Everything on the floor sorted by depth, in the room tint. Not the flames, since
        //    they're the light source.
        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        foreach (PropSprite prop in AllProps()) prop.Draw(spriteBatch, prop.Layer(_room.Height), tint);
        foreach (TorchSprite torch in _torches) torch.Draw(spriteBatch, Layers.WallFlame);
        foreach (Npc npc in _npcs) npc.Walker.Draw(spriteBatch, OnFloor(npc.Walker.Position), pixel, tint);
        foreach (WalkerSprite walker in _walkers)
            if (!_hiddenWalkers.Contains(walker)) walker.Draw(spriteBatch, OnFloor(walker.Position), pixel, tint);
        spriteBatch.End();

        // 3. Foreground, then darkness over everything in dark rooms.
        _scene.DrawFront(spriteBatch, _camera, tint, lens);
        _scene.DrawDark(spriteBatch, _camera, lens);

        // 4. Additive light: torch flicker in dark rooms, glows on actors a scene lit, and the
        //    highlight under the mouse, which shows even in the dark.
        spriteBatch.Begin(SpriteSortMode.Deferred, Blends.PremultipliedAdditive, SamplerState.LinearClamp, transformMatrix: world);
        if (_room.Dark)
            foreach (TorchSprite torch in _torches) torch.DrawGlow(spriteBatch, GlowRadius / _room.People, GlowColor);
        DrawGlows(spriteBatch);
        DrawHighlight(spriteBatch);
        spriteBatch.End();

        // 5. The path preview, over the whole room so it shows in the dark too.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        DrawPathPreview(spriteBatch);
        spriteBatch.End();
        EndWorld(spriteBatch);

        // 6. Everything over the room, laid out in one shared space so nothing sits on the HUD or
        //    on anything else (OverheadSpace): door badges, exit and stair chevrons, the prompt,
        //    nameplates, lines people say and markers. Hidden during the arrival or a conversation.
        //    Then the indicators, over the darkness.
        float alpha = TransitionAlpha;
        bool playing = _arriving != Arriving.None;
        bool overheads = !playing && !_talking;
        var bubbles = new List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)>();
        var marks = new List<(Rectangle Box, MarkerKind Kind, float Phase)>();
        _banterWaiting = false;
        foreach (Npc npc in _npcs) npc.LineWaiting = false;
        if (overheads)
        {
            LayOutOverheads(gameTime, bubbles, marks);
            _indicators.Draw(spriteBatch, alpha);
        }
        PlaceTooltip(overheads);

        // 7. Markers and off-screen arrows, point-sampled at the room's zoom, over the darkness.
        //    Then the prompt over what you're next to.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        if (overheads)
        {
            DrawMarkers(spriteBatch, marks, gameTime, alpha);
            DrawArrows(spriteBatch, gameTime, alpha);
            DrawPromptCap(spriteBatch, alpha);
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        if (overheads) DrawPromptWords(spriteBatch, alpha);
        spriteBatch.End();

        // 8. The HUD's art, point-sampled: the fight's bar sliding away, the party cards, the
        //    place's plate, the corner's key caps, and the sigil beside the cards if a scene shows
        //    it. Then its words. During the arrival it's the letterbox bars and the card instead,
        //    and while the bars slide away after it the HUD rides down with the top one so it's
        //    never cut.
        var hud = Matrix.CreateTranslation(0f, HudDrop, 0f);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        if (_barUp > 0f) Hotbar.DrawDock(spriteBatch, _hud.Kit, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: hud);
        if (!playing) DrawHudArt(spriteBatch, gameTime, overheads, alpha);
        DrawSigil(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: hud);
        if (!playing) DrawHudWords(spriteBatch, overheads, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        if (!playing) DrawBubbles(spriteBatch, bubbles, alpha);
        DrawArrival(spriteBatch, alpha);
        spriteBatch.End();

        // 9. The toast below the place's plate and the keys, and the tooltip over everything:
        //    its plate point-sampled, then the words.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _tooltip.DrawCard(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _toast.Draw(spriteBatch, alpha, ToastTop);
        _tooltip.DrawWords(spriteBatch, alpha);
        spriteBatch.End();

        // 10. Tutorial tip card, over the room and under any conversation.
        DrawTutorial(spriteBatch, alpha);

        ScreenManager.FadeBackBufferToPlum(MathF.Max(TransitionPosition, _roomFade));
    }

    /// <summary>Builds the current room all at once: painting, walking, props, objects, NPCs, campers, what's open, and the camera.</summary>
    /// <remarks>On activate, behind the loading screen. A room change builds it a part a frame instead (SwapRoom).</remarks>
    private void EnterRoom()
    {
        System.Collections.IEnumerator parts = BuildRoom();
        while (parts.MoveNext()) { }
    }

    /// <summary>NPCs dressed per frame while a room is built under the fade.</summary>
    private const int DressedPerFrame = 4;

    /// <summary>
    /// Builds the current room in parts, stopping after each so a room change can spread them over
    /// frames: the old room released and the painting loaded; props and objects; NPCs and campers a few
    /// at a time; the sheets of whoever is here a few at a time; then what's open, the paths and the camera.
    /// </summary>
    /// <remarks>Runs after releasing the old room. Party sprites carry over; Arrive or SwapRoom places them.</remarks>
    private System.Collections.IEnumerator BuildRoom()
    {
        // Whatever was near you was in the old room; the next update finds what's near here.
        _near = null;
        _nearNpc = null;
        _nearDoor = null;
        _nearMember = null;

        var clock = System.Diagnostics.Stopwatch.StartNew();
        _scene?.Unload();
        _scene = new RoomScene(_room);
        _scene.LoadContent(ScreenManager.Game.Services, ScreenManager.GraphicsDevice);
        LegendQuestGame.Note("room pictures (" + _room.Id + ")", clock.Elapsed.TotalMilliseconds);
        _walk = new RoomWalker(_room);
        _camera.LockTo(_scene.Bounds, _room.Zoom);

        _game.RoomId = _room.Id;
        _game.Visited.Add(_zone.Id + "/" + _room.Id);
        _tintFrom = _room.Tint;
        _tintTo = _room.Tint;
        _tintLength = 0f;
        yield return null;

        clock.Restart();
        _everyProp.Clear();
        _propIds.Clear();
        _torches.Clear();
        foreach (MapProp placed in _room.Props)
        {
            var prop = new PropSprite(placed, _room.People);
            prop.LoadContent(_content);
            if (Scenery(placed, prop)) continue;
            _everyProp.Add(prop);
            if (placed.Id is not null) _propIds[prop] = placed.Id;
            if (placed.Prop.Light is not { } light) continue;

            // A torch is part of the painting, so it shrinks with it in a room with people bigger.
            var torch = new TorchSprite(placed.Foot + light.Flame / _room.People, 1f / _room.People);
            torch.LoadContent(_content);
            _torches.Add(torch);
        }

        _everyThing.Clear();
        foreach (MapInteractable thing in _room.Things)
        {
            var sprite = new PropSprite(new MapProp(thing.Look, thing.Foot, thing.Presence), _room.People);
            sprite.LoadContent(_content);
            _everyThing.Add((thing, sprite));
        }
        LegendQuestGame.Note("props and objects", clock.Elapsed.TotalMilliseconds);
        yield return null;

        // Townsfolk and creatures come pre-dressed; story cast are baked from the paperdoll with
        // their look, unless they use a townsfolk sheet.
        _everyNpc.Clear();
        _brought.Clear();
        _remembered.Clear();
        _campers.Clear();
        clock.Restart();
        for (int i = 0; i < _room.Npcs.Count; i++)
        {
            if (i > 0 && i % DressedPerFrame == 0)
            {
                LegendQuestGame.Note("people dressed", clock.Elapsed.TotalMilliseconds);
                yield return null;
                clock.Restart();
            }
            _everyNpc.Add(Dressed(new Npc(_room.Npcs[i], _walk)));
        }
        PlaceField();
        SeatCampers();
        LegendQuestGame.Note("people dressed", clock.Elapsed.TotalMilliseconds);
        yield return null;

        // The sheets of whoever is here load now, a few a frame, instead of all on the first frame drawn.
        clock.Restart();
        for (int i = 0, loaded = 0; i < _everyNpc.Count; i++)
        {
            Npc npc = _everyNpc[i];
            if (!Present(npc.Definition.Id, npc.Definition.Presence) || Fallen(npc) || Resting(npc)) continue;
            PeopleArt.SheetFor(npc.Walker.Art);
            if (++loaded % DressedPerFrame != 0) continue;
            LegendQuestGame.Note("people's sheets", clock.Elapsed.TotalMilliseconds);
            yield return null;
            clock.Restart();
        }
        LegendQuestGame.Note("people's sheets", clock.Elapsed.TotalMilliseconds);
        yield return null;

        clock.Restart();
        _props.Clear();
        _npcs.Clear();
        _things.Clear();
        _inside.Clear();
        _previewFor = null;
        RefreshPresence();
        MatchSave();
        BuildNav();
        Board();
        LegendQuestGame.Note("campers, presence, paths", clock.Elapsed.TotalMilliseconds);
    }

    /// <summary>Starts fading out to another room in the zone. You arrive on a spawn there with the party behind you, and the game autosaves once you're in.</summary>
    /// <remarks>For the other partials and the proof run: nothing moves and no input is read until the new room has faded in.</remarks>
    /// <param name="room">The room id in the zone.</param>
    /// <param name="spawn">The spawn to arrive on.</param>
    private void ChangeRoom(string room, string spawn)
    {
        Halt();
        _roomChange = (room, spawn);
        _roomFadingIn = false;
    }

    /// <summary>Runs the room change: fade out, build the next room a part a frame under the full fade, then fade in.</summary>
    /// <returns>True while changing, so nothing else moves.</returns>
    private bool UpdateRoomChange(GameTime gameTime)
    {
        if (_building is not null)
        {
            if (!_building.MoveNext())
            {
                _building = null;
                _roomFadingIn = true;
            }
            // A part can take longer than a frame. Without this the game would run catch-up updates
            // and build the rest in the same frame, and the fade in would jump ahead.
            ScreenManager.Game.ResetElapsedTime();
            return true;
        }
        if (_roomChange is null && _roomFade <= 0f) return false;

        float step = (float)gameTime.ElapsedGameTime.TotalSeconds / RoomFadeSeconds;
        if (_roomFadingIn)
        {
            _roomFade = MathF.Max(0f, _roomFade - step);
            if (_roomFade <= 0f) _roomFadingIn = false;
            return _roomFade > 0f;
        }

        _roomFade = MathF.Min(1f, _roomFade + step);
        if (_roomFade < 1f || _roomChange is not (string room, string spawn)) return true;

        _roomChange = null;
        _building = SwapRoom(room, spawn);
        return true;
    }

    /// <summary>
    /// Swaps to another room in the zone under the full fade, a part a frame so the frames keep
    /// coming: the room (BuildRoom), then you on a spawn with the party behind you, then the autosave.
    /// </summary>
    /// <param name="room">The room id in the zone.</param>
    /// <param name="spawn">The spawn to arrive on.</param>
    private System.Collections.IEnumerator SwapRoom(string room, string spawn)
    {
        _room = _zone.Room(room);
        MapSpawn at = _room.Spawns[spawn];
        System.Collections.IEnumerator parts = BuildRoom();
        while (parts.MoveNext()) yield return null;
        _toast.Clear(); // a line about the old room (like the vault's plates) shouldn't carry over

        Leader.Position = at.Feet;
        Leader.Facing = at.Facing;
        foreach (WalkerSprite follower in Followers()) follower.Facing = at.Facing;
        GatherBehind(Followers());
        SeedTrail();
        NoteWhereYouStand();
        _camera.SnapTo(Leader.Position);
        yield return null;

        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (!Autosave()) _toast.Show(AutosaveFailedLine);
        LegendQuestGame.Note("autosave", clock.Elapsed.TotalMilliseconds);
    }

    /// <summary>The keys shown in the top right corner right now.</summary>
    private KeyHint[] RoomHints => _walkers.Count > 1 ? Hints : HintsAlone;

    /// <summary>Where the corner's keys end: the right margin.</summary>
    private static Vector2 HintsAt => new(LegendQuestGame.ScreenWidth - Margin, HintsY);

    /// <summary>How far down the HUD sits while the letterbox bars slide away after the arrival: the top bar's height, so the bar never cuts it.</summary>
    private int HudDrop => (int)MathF.Round(BarHeight * _bars);

    /// <summary>
    /// The HUD on screen this frame, for what's laid out over the room to keep off: the party cards,
    /// then the place's plate, the corner's keys and a toast. Moved down with the HUD while the bars
    /// slide away.
    /// </summary>
    private (Rectangle Cards, Rectangle[] Others) HudAreas()
    {
        int drop = HudDrop;
        Rectangle cards = PartyStrip.Area(_walkers.Count), plate = PlacePlate();
        float keys = _hints.Measure(RoomHints);
        var corner = new Rectangle((int)(HintsAt.X - keys), (int)HintsY, (int)MathF.Ceiling(keys), HintBar.Height);
        cards.Offset(0, drop);
        plate.Offset(0, drop);
        corner.Offset(0, drop);
        return _toast.Area(ToastTop) is Rectangle toast ? (cards, new[] { plate, corner, toast }) : (cards, new[] { plate, corner });
    }

    /// <summary>Draws the room HUD's art: the party cards (the one under the mouse lit), the place's plate, and the corner's key caps. Goes in a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="gameTime">Frame time, for the low-health pulse.</param>
    /// <param name="overheads">Whether you're in control: no conversation is up.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawHudArt(SpriteBatch spriteBatch, GameTime gameTime, bool overheads, float alpha)
    {
        int? hovered = overheads && IsActive ? _strip.CardAt(_mouse, _walkers.Count) : null;
        _strip.DrawCards(spriteBatch, _game.Party, _walkers, _game.Leader, hovered, (float)gameTime.TotalGameTime.TotalSeconds, alpha);
        DrawPlacePlate(spriteBatch, alpha);
        if (overheads) _hints.DrawCaps(spriteBatch, RoomHints, HintsAt, alpha, align: 1f);
    }

    /// <summary>Draws the room HUD's words: the place's name, the corner's keys, the objective, and the names and numbers on the party cards. Goes in a linear-sampled batch after DrawHudArt.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="overheads">Whether you're in control: no conversation is up.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawHudWords(SpriteBatch spriteBatch, bool overheads, float alpha)
    {
        DrawPlaceWords(spriteBatch, alpha);
        if (overheads) _hints.DrawWords(spriteBatch, RoomHints, HintsAt, alpha, align: 1f);
        _strip.DrawNames(spriteBatch, _game.Party, _game.Leader, alpha);
    }

    /// <summary>The zone's name and a separator, to go before the room's name on the place's plate. Empty when the room is named the same as its zone.</summary>
    private string ZoneHeading => _zone.Name == _room.Name ? string.Empty : _zone.Name.ToUpperInvariant() + HeadingJoin;

    /// <summary>The objective to show under the place's name, or null if there's none.</summary>
    private string ObjectiveShown => string.IsNullOrEmpty(_game.Objective) ? null : _game.Objective;

    /// <summary>How wide a row of the place's plate is drawn: its own width, up to the most a row gets.</summary>
    private float PlaceRow(string text) => MathF.Min(PlaceWidth, _detailFont.MeasureString(text).X);

    /// <summary>
    /// The plate in the top left that the place's name and the objective sit on, sized to the wider of
    /// the two. Its bottom stays put just over the party cards, so it grows upward when there's an objective.
    /// </summary>
    private Rectangle PlacePlate()
    {
        float wide = PlaceRow(ZoneHeading + _room.Name.ToUpperInvariant());
        int height = PlaceHeight;
        if (ObjectiveShown is string objective)
        {
            wide = MathF.Max(wide, ObjectiveBangRoom + PlaceRow(objective));
            height += PlaceObjectiveRoom;
        }
        return new Rectangle(PartyStrip.Left, PlaceBottom - height, (int)MathF.Ceiling(wide) + PlaceInset * 2, height);
    }

    /// <summary>Draws the place's plate and, by the objective, the gold "!" a quest giver has. Goes in a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawPlacePlate(SpriteBatch spriteBatch, float alpha)
    {
        Rectangle plate = PlacePlate();
        HudPlate.Draw(spriteBatch, _plate, plate, alpha);
        if (ObjectiveShown is null) return;

        // The cell has a little room left of its "!", so it starts that much before the inset.
        float middle = plate.Y + PlaceNameDrop + PlaceRowDrop + _detailFont.LineSpacing / 2f;
        var bang = new Vector2(plate.X + PlaceInset - (MarkerCell - BangWidth) / 2f * ObjectiveBangScale, MathF.Round(middle - MarkerCell * ObjectiveBangScale / 2f));
        spriteBatch.Draw(_markers, bang, Cell(BangColumn, MarkerKind.Quest), Color.White * alpha, 0f, Vector2.Zero, ObjectiveBangScale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws the words on the place's plate: the zone's name, then the room's brighter, and under them
    /// the objective in gold. Goes in a linear-sampled batch after DrawPlacePlate.
    /// </summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="alpha">Screen fade.</param>
    private void DrawPlaceWords(SpriteBatch spriteBatch, float alpha)
    {
        Rectangle plate = PlacePlate();
        string zone = ZoneHeading, room = _room.Name.ToUpperInvariant();
        float x = plate.X + PlaceInset, y = plate.Y + PlaceNameDrop;
        float full = _detailFont.MeasureString(zone + room).X;
        if (full <= PlaceWidth)
        {
            Text.Draw(spriteBatch, _detailFont, zone, x, y, Palette.Note * alpha, Palette.Shadow * alpha);
            Text.Draw(spriteBatch, _detailFont, room, x + _detailFont.MeasureString(zone).X, y, Palette.Heading * alpha, Palette.Shadow * alpha);
        }
        else
        {
            Text.Draw(spriteBatch, _detailFont, zone + room, x, y, Palette.Heading * alpha, Palette.Shadow * alpha, width: PlaceWidth);
        }

        if (ObjectiveShown is string objective)
            Text.Draw(spriteBatch, _detailFont, objective, x + ObjectiveBangRoom, y + PlaceRowDrop, Palette.Torch * alpha, Palette.Shadow * alpha, width: PlaceWidth);
    }

    /// <summary>Sets up a party member's sprite: shadow, sheet baked with their gear, imported sprite if they have one, and footsteps.</summary>
    private void DressWalker(WalkerSprite walker, PartyMember member)
    {
        walker.LoadContent(_content);
        walker.Sheet = SheetFor(member.Look, Paperdoll.GearOf(member));
        walker.Art = ImportedArt.For(member);
        walker.Stepped += () => Footstep(walker);
    }

    /// <summary>Sets up a room NPC (shadow, sheet, and imported sprite if they have one) and returns it.</summary>
    private Npc Dressed(Npc npc)
    {
        npc.Walker.LoadContent(_content);
        npc.Walker.Sheet = NpcSheet(npc.Definition);
        npc.Walker.Art = ArtFor(npc.Definition);
        return npc;
    }

    /// <summary>The imported sprite for a room NPC, or null: from their creature, cast member, their own look or sheet, or their townsfolk sheet.</summary>
    private static ImportedFigure ArtFor(MapNpc npc) => ImportedArt.Get(PeopleArt.NpcArtId(npc));

    /// <summary>A room NPC's sheet: a creature's own, one baked for their look (crowds and campers), their townsfolk sheet, or their cast member's (baked if it's a look).</summary>
    private Texture2D NpcSheet(MapNpc npc)
    {
        if (npc.Creature is not null) return CreatureSheet(Creatures.Get(npc.Creature));
        if (npc.Look is not null) return SheetFor(npc.Look);
        if (npc.Cast is null) return _content.Load<Texture2D>(Townsfolk.Texture(npc.Sheet));

        CastMember cast = Cast.Get(npc.Cast);
        return cast.Sheet is not null ? _content.Load<Texture2D>(Townsfolk.Texture(cast.Sheet)) : SheetFor(cast.Look);
    }

    /// <summary>A creature's sheet, checked to be big enough for every frame its sprite uses.</summary>
    /// <remarks>
    /// Throws if not, which means the sheet's cutter and Creatures disagree on frame size. Makes the
    /// white hit-flash copy now, so the first hit in a fight doesn't stall a frame.
    /// </remarks>
    private Texture2D CreatureSheet(Creature creature)
    {
        var sheet = _content.Load<Texture2D>(creature.Texture);
        if (!WalkerSprite.Fits(sheet, creature.Shape))
            throw new InvalidOperationException($"{creature.Texture}.png is {sheet.Width} by {sheet.Height}, which hasn't room for a {creature.Id}'s {creature.Shape.Frame.X} by {creature.Shape.Frame.Y} frames. Recut it with tools/pixel/cut_creature.py.");
        Characters.Motion.Silhouettes.Of(sheet);
        return sheet;
    }

    /// <summary>
    /// Hides grey placeholder props in painted rooms (the harbour ship, the square's fountain, crates and
    /// benches). The painting already shows them, even where ChatGPT has a smaller picture of the prop.
    /// Props a flag or cue uses stay. Only while the mannequins are on.
    /// </summary>
    private static bool Scenery(MapProp placed, PropSprite prop) =>
        Mannequins.On && placed.Id is null && placed.Presence == MapPresence.Always && prop.Unpainted;

    /// <summary>
    /// Whether an NPC is an extra with no sprite yet (a grey mannequin): a passer-by with a line or two,
    /// not cast, a shopkeeper, a trainer, or anyone with a conversation. They're hidden until they get a
    /// sprite. Only while the mannequins are on, and never for actors a scene brings on.
    /// </summary>
    private bool Extra(Npc npc)
    {
        MapNpc d = npc.Definition;
        if (!Mannequins.On || d.Creature is not null || d.Cast is not null || d.Badge is not null || d.Talk is not null) return false;
        if (_cueShown.Contains(d.Id) || npc.Walker.People is not null) return false;
        return !Dialogue.DialogueCatalog.Any(d.Id);
    }

    /// <summary>Works out who and what is in the room from the current flags (plus scene show/hide) and who's marked. Rebuilds the paths if anything changed.</summary>
    /// <returns>True if anything changed.</returns>
    private bool RefreshPresence()
    {
        List<PropSprite> props = _everyProp.FindAll(prop => _propIds.TryGetValue(prop, out string id) ? Present(id, prop.Presence) : prop.Presence.Holds(_game.Flags));
        List<Npc> npcs = _everyNpc.FindAll(npc => Present(npc.Definition.Id, npc.Definition.Presence) && !Fallen(npc) && !Resting(npc) && !Extra(npc));
        var things = _everyThing.FindAll(each => Present(each.Thing.Id, each.Thing.Presence));
        bool changed = !props.SequenceEqual(_props) || !npcs.SequenceEqual(_npcs) || !things.SequenceEqual(_things);

        _props.Clear();
        _props.AddRange(props);
        _npcs.Clear();
        _npcs.AddRange(npcs);
        _things.Clear();
        _things.AddRange(things);

        if (changed) BuildNav();
        RefreshMarkers();
        return changed;
    }

    /// <summary>The sheet for a look and gear (none for townsfolk and cast), baked on first request and cached.</summary>
    private Texture2D SheetFor(CharacterLook look, IReadOnlyList<string> gear = null)
    {
        string key = Paperdoll.Key(look, gear);
        if (!_sheets.TryGetValue(key, out Texture2D sheet))
        {
            sheet = _paperdoll.Compose(ScreenManager.GraphicsDevice, look, gear);
            _sheets[key] = sheet;
        }
        return sheet;
    }

    /// <summary>Sort depth for a position on the floor.</summary>
    private float OnFloor(Vector2 feet) => _scene.Depth(feet);

    /// <summary>All props in the room, including usable ones, for drawing.</summary>
    private IEnumerable<PropSprite> AllProps()
    {
        foreach (PropSprite prop in _props) yield return prop;
        foreach ((_, PropSprite sprite) in _things) yield return sprite;
    }

    /// <summary>Movement direction from WASD, arrows, d-pad or stick.</summary>
    private Vector2 ReadMovement(InputState input)
    {
        if (_proofMove is Vector2 scripted) return scripted;

        Vector2 push = Vector2.Zero;
        if (_walkUp.Occurred(input)) push.Y -= 1f;
        if (_walkDown.Occurred(input)) push.Y += 1f;
        if (_walkLeft.Occurred(input)) push.X -= 1f;
        if (_walkRight.Occurred(input)) push.X += 1f;

        Vector2 stick = input.CurrentGamePadStates[0].ThumbSticks.Left;
        push += new Vector2(stick.X, -stick.Y);

        return push;
    }

    /// <summary>Moves a sprite along the floor one axis at a time, so walking into something at an angle slides along it instead of stopping, and turns it to face its horizontal direction.</summary>
    /// <remarks>Based on The Black Box's LobbyScreen.Walk, generalized to any sprite, with the room's RoomWalker doing the movement.</remarks>
    /// <param name="walker">The sprite.</param>
    /// <param name="push">Direction and strength (up to 1).</param>
    /// <param name="speed">Speed at full push, in art pixels per second.</param>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="avoid">An extra box to avoid, or null. Followers use it to stay off your feet.</param>
    private void Walk(WalkerSprite walker, Vector2 push, float speed, GameTime gameTime, BoundingRectangle? avoid)
    {
        if (push.LengthSquared() < MinimumPush)
        {
            walker.IsWalking = false;
            return;
        }

        // So diagonals aren't faster.
        if (push.LengthSquared() > 1f) push.Normalize();

        Vector2 step = push * speed * (float)gameTime.ElapsedGameTime.TotalSeconds;
        walker.Position = _walk.Move(walker.Position, step, avoid);
        walker.IsWalking = true;
        if (MathF.Abs(push.X) >= TurnPush) walker.Facing = push.X < 0f ? Direction.Left : Direction.Right;
    }

    /// <summary>Everything in the room you can't walk through: props, NPCs, and objects that aren't open doors. Paths go around these.</summary>
    /// <param name="standingOnly">Whether to skip wandering NPCs, who'll have moved by the time you get there.</param>
    private IEnumerable<BoundingRectangle> Footprints(bool standingOnly = false)
    {
        foreach (PropSprite prop in _props)
            foreach (BoundingRectangle footprint in prop.Footprints) yield return footprint;
        foreach ((MapInteractable thing, PropSprite sprite) in _things)
        {
            if (thing.Kind == InteractableKind.Door && _world.IsOpen(thing)) continue;
            foreach (BoundingRectangle footprint in sprite.Footprints) yield return footprint;
        }
        foreach (Npc npc in _npcs)
            if (!standingOnly || !npc.Moves) yield return npc.Footprint;
    }

    /// <summary>Updates the room's pathfinding with what's standing in it. Runs when the room is built, and when anyone comes or goes or a door opens or closes.</summary>
    /// <remarks>Wandering NPCs aren't included: you walk through them like AQW townsfolk, and they stop short of you.</remarks>
    private void BuildNav() => _walk.Rebuild(Footprints(standingOnly: true));

    /// <summary>The feet box at a position.</summary>
    private static BoundingRectangle FeetAt(Vector2 at) => RoomWalker.FeetAt(at);

    /// <summary>Plays a footstep for the ground type, varied each time and alternating left and right.</summary>
    /// <remarks>Only yours. Four sets of footsteps was too much, and yours are the ones you want to hear change from grass to stone.</remarks>
    /// <param name="walker">Whose foot it was.</param>
    private void Footstep(WalkerSprite walker)
    {
        if (walker != Leader) return;

        _stepLeft = !_stepLeft;
        Sfx sound = _scene.SurfaceAt(walker.Position) == Surface.Grass ? Sfx.FootstepGrass : Sfx.FootstepStone;
        float pitch = ((float)_random.NextDouble() * 2f - 1f) * StepPitch;
        _audio.Play(sound, StepVolume, pitch, _stepLeft ? -StepPan : StepPan);
    }
}
