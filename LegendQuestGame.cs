using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Items;
using LegendQuest.Save;
using LegendQuest.Screens;
using LegendQuest.StateManagement;
using LegendQuest.World;

namespace LegendQuest;

/// <summary>
/// Legend Quest. Sets up the window and the two things every screen shares (the screen manager and
/// audio), then opens the title.
/// </summary>
/// <remarks>
/// Kept to setup only, like The Black Box ended up. Every screen is a GameScreen on a ScreenManager,
/// like the game state management tutorial.
/// </remarks>
public partial class LegendQuestGame : Game
{
    internal const int ScreenWidth = 1600;
    internal const int ScreenHeight = 900;

    /// <summary>The background color. Not quite black, so the darkest stone still looks like stone.</summary>
    private static readonly Color VoidColor = new(8, 7, 9);

    private readonly GraphicsDeviceManager _graphics;
    private readonly ScreenManager _screenManager;
    private readonly AudioManager _audio;
    private readonly CursorSprite _cursor = new();
    private readonly ScreenCanvas _canvas;

    /// <summary>Sets up the window and adds audio and the screen manager as components and services.</summary>
    public LegendQuestGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = ScreenWidth;
        _graphics.PreferredBackBufferHeight = ScreenHeight;
        _graphics.ApplyChanges();
        _canvas = new ScreenCanvas(this, _graphics);
        Content.RootDirectory = "Content";
        Window.Title = "Legend Quest";

        // The game draws its own cursor so it can change shape.
        IsMouseVisible = false;

        // Audio and screens are components so they keep running whatever screen is up, and services so any
        // screen can get them (like the achievement service in the services tutorial).
        _audio = new AudioManager(this, SettingsStore.Load());
        ArtSettings.Apply(_audio.Settings.Look);
        Components.Add(_audio);
        Services.AddService(_audio);

        _screenManager = new ScreenManager(this);
        Components.Add(_screenManager);
        Services.AddService(_screenManager);

        // The cursor isn't a component since it has to draw after the screens and doesn't need anything
        // else a component gives. It's a service so screens can change its shape.
        Services.AddService(_cursor);

        // Options toggles full screen through the canvas, and the mouse is mapped from the window to it.
        Services.AddService(_canvas);
        _screenManager.Input.MouseMap = _canvas.ToCanvas;
    }

    /// <summary>Sizes the window for the current screen, now that the command line switches are read.</summary>
    /// <remarks>Not in the constructor since ProofDirectory is set after it. The proof run always uses a window.</remarks>
    protected override void Initialize()
    {
        _canvas.SetUp(ProofDirectory is null && _audio.Settings.FullScreen);
        base.Initialize();
    }

    /// <summary>Reads every map and zone and checks every table loaded from them: conversations, shops, loot, and the imported character pictures.</summary>
    /// <remarks>
    /// Throws on the first problem, saying what and where. The game runs this at startup, and
    /// --validate runs it alone with no window, so data can be checked in a second instead of a proof
    /// run. Shops and loot tables aren't otherwise read until a shop opens or a fight is won, so a bad
    /// row would only show up then. Order: zones first (conversations check their travel against
    /// them), then conversations, then the rest of the zone checks (talks, barks, each fight's foes),
    /// then each fight's support figures and that every fight room has enough floor (BattleFloor).
    /// Last, every imported picture's .json (must match someone in the tables) and the character
    /// parts' parts.json.
    /// </remarks>
    public static void LoadAndCheckData()
    {
        ZoneCatalog.LoadAll();
        DialogueCatalog.ValidateAll();
        ZoneCatalog.ValidateAfterDialogue();
        EncounterCatalog.ValidateAfterZones();
        foreach (RoomDefinition room in EncounterCatalog.FightRooms()) BattleFloor.Check(room);
        EncounterCatalog.ValidateField();
        foreach (RoomDefinition room in EncounterCatalog.FieldRooms()) BattleFloor.Check(room);
        _ = ShopCatalog.All.Count() + LootTableCatalog.All.Count();
        ImportedArt.LoadAll();
        PartCatalog.LoadAll();
    }

    /// <summary>Reads every map, prepares the imported character pictures, loads all sounds, then opens the gate and the title.</summary>
    /// <remarks>
    /// The first screens are added here instead of the constructor because the gate starts the title
    /// music when it opens. Maps are read first because loading a save checks its map exists, and a
    /// broken map file should stop the game here, not when someone walks onto it.
    /// </remarks>
    protected override void LoadContent()
    {
        LoadAndCheckData();

        if (ProofDirectory is not null)
        {
            PartCatalog.Synchronous = true;
            BeginProof();
        }

        ImportedArt.LoadContent(Services, GraphicsDevice);
        PeopleArt.LoadContent(Services, GraphicsDevice);
        PartCatalog.LoadContent(Services, GraphicsDevice);
        RegisterCrowds();
        // These proof galleries load only the art they render.
        if (ProofDirectory is null || ProofLast is not (ProofStage.Sprites or ProofStage.Paintings)) PartCatalog.Prewarm();
        _audio.LoadContent(Content);
        _cursor.LoadContent(Content);
        _canvas.LoadContent(GraphicsDevice);

        _screenManager.AddScreen(new TitleBackgroundScreen());
        _screenManager.AddScreen(new TitleScreen());
    }

    /// <summary>
    /// Gives everyone in the rooms and cast without their own recipe a look from the shared parts
    /// (PartCatalog.Crowd), under the id the rooms use for their picture, so nobody is drawn as the
    /// old pixel figures once the painted parts exist. Creatures keep their own pictures.
    /// </summary>
    private static void RegisterCrowds()
    {
        foreach (Story.CastMember member in Story.Cast.All) PartCatalog.Crowd(member.Id, member.Name, member.Look?.Ancestry);
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            foreach (RoomDefinition room in zone.Rooms)
            {
                foreach (MapNpc npc in room.Npcs)
                {
                    if (npc.Creature is not null || npc.Cast is not null) continue;
                    PartCatalog.Crowd(PeopleArt.NpcArtId(npc), npc.Name, npc.Look?.Ancestry);
                }
            }
        }
    }

    /// <summary>Advances the proof run if there is one, updates the components (screens and audio), then handles F11 for full screen.</summary>
    protected override void Update(GameTime gameTime)
    {
        StartFrameTime();
        gameTime = ProofClock(gameTime);
        long proof = System.Diagnostics.Stopwatch.GetTimestamp();
        UpdateProof();
        NoteSince("proof script", proof);
        PartCatalog.Update();
        base.Update(gameTime);

        if (_screenManager.Input.IsNewKeyPress(Keys.F11))
        {
            _canvas.SetFullScreen(!_canvas.FullScreen);
            _audio.Settings.FullScreen = _canvas.FullScreen;
            SettingsStore.Save(_audio.Settings);
        }
    }

    /// <summary>Clears the canvas, draws the screens and then the cursor, saves a picture if one is due, and presents it to the window.</summary>
    protected override void Draw(GameTime gameTime)
    {
        MarkFrameDraw();
        _canvas.Begin(GraphicsDevice);
        GraphicsDevice.Clear(VoidColor);
        PixelFrames.Tick();
        // Hero sheets replaced last frame are safe to free now.
        PeopleArt.NextFrame();

        gameTime = _proofTime ?? gameTime;
        base.Draw(gameTime);
        _cursor.Draw(gameTime, _screenManager.SpriteBatch, _screenManager.Input.MousePosition);

        EndFrameTime();
        EndProofCapture();
        _canvas.Present(GraphicsDevice);
    }

    /// <summary>The proof run's clock, or null outside it.</summary>
    private GameTime _proofTime;

    /// <summary>
    /// In the proof run, exactly one update per drawn frame, each one fixed step long. Otherwise a slow
    /// frame (writing a screenshot, building a room) makes MonoGame run catch-up updates while the run's
    /// script waits for the next frame, so the party walks a little further or stands somewhere else
    /// depending on how long the disk took, and a seeded fight plays out differently from run to run.
    /// </summary>
    private GameTime ProofClock(GameTime gameTime)
    {
        if (ProofDirectory is null) return gameTime;
        IsFixedTimeStep = false;
        _proofTime = new GameTime((_proofTime?.TotalGameTime ?? TimeSpan.Zero) + TargetElapsedTime, TargetElapsedTime);
        return _proofTime;
    }
}
