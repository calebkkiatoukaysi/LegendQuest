using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Dialogue.Scripts.Generated;
using LegendQuest.Rules;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Character creation for you, then the Soul-Bound: name, race, class and look, shown large on the
/// Gull's Wager's deck as it changes. It also covers the Prologue's first three scenes.
/// </summary>
/// <remarks>
/// It runs twice. First for you; after you're done the narrator names you and asks what drives you,
/// which sets your voice. Second for the Soul-Bound, as a memory: the pier where you met is in the
/// background, their name starts empty and must be typed, and they have a pronouns row. After that
/// the narrator remembers them, the game is saved to its slot, and the ship sets sail. Rows are split
/// across tabs: WHO (name, race, class), LOOK (painted face, skin, hair, eyes, height and build),
/// EXTRAS, and ARMOR (Base and Trim dye for their gear, and whether the helm and cape show). A row
/// only shows when it changes what's drawn, and a tab with no rows is left off the strip: the hero
/// drawn from a painted look sheet has no dye or cape, and no helm until they wear one, so ARMOR
/// goes. Left and right change a row (or a click on its arrows), Q and E change the tab (or the keys
/// can walk onto the tab strip). The selected row shows all its options below the rows (face
/// thumbnails, swatches or a slider) to click on. The keys are on the hint bar in the panel's footer.
/// <para>
/// They stand on the ship's main deck (the Prologue's room, with its sky, sea and lanterns moving)
/// drawn the way rooms draw them, in their class's starting gear. The sprite is built large off the
/// main thread (PartCatalog.LargeWhenReady) and fades in over the previous one when ready, so changes
/// never stall a frame. It walks, attacks and casts (F), turns around (R), and shows its
/// original painted colors while V is held. Without a painted face the paperdoll is shown instead,
/// turning, with its own rows. The name is typed into the box on the top-left card (click it or press
/// Tab), next to their face. Grid thumbnails are also built off the main thread
/// (PartCatalog.ThumbnailWhenReady) and show a soft placeholder until ready. Ability scores use the
/// class's recommended spread for now; point buy will come with the character sheet.
/// </para>
/// </remarks>
public class CharacterCreationScreen : MenuScreen
{
    private const string YouHeading = "WHO ARE YOU, WANDERER?";
    private const string SoulBoundHeading = "WHO WALKS BESIDE YOU?";
    private const string SoulBoundLine = "No one walks into legend alone.";

    /// <summary>Size of the head close-up on the LOOK and EXTRAS tabs, and its offset below the text under the name card.</summary>
    private const int CloseUpSize = 300;
    private const float CloseUpBelow = 16f;

    /// <summary>Left inset of the text under the name card (scores and the Soul-Bound line).</summary>
    private const float SoulBoundInset = 14f;
    private const string NeedsNameNote = "THEY NEED A NAME. CLICK THE NAME BOX TO TYPE IT.";
    private const string NamePlaceholder = "Click to type a name";
    private const string DefaultName = "Wanderer";

    /// <summary>How long an error stays on the hint bar, in seconds.</summary>
    private const float ErrorSeconds = 8f;

    private static readonly KeyHint[] Hints = { KeyHint.Change, new("TABS", "Q", "E") };
    private static readonly KeyHint[] TypingHints = { new("TYPE THE NAME"), new("DONE", "ENTER") };

    /// <summary>The key that starts typing the name, and the one that ends it, drawn at the end of the name box.</summary>
    private static readonly string[] NameKey = { "TAB" };
    private static readonly string[] NameDoneKey = { "ENTER" };

    /// <summary>The tabs, in order. Each is a page of rows.</summary>
    private static readonly string[] Tabs = { "WHO", "LOOK", "EXTRAS", "ARMOR" };

    /// <summary>Max name length. Long enough for most names, short enough to fit on a party card.</summary>
    private const int NameLength = 12;

    /// <summary>The options panel down the right of the canvas, and the name and portrait card at the top left over the deck.</summary>
    private const int PanelWidth = 576;
    private static readonly Rectangle OptionsPanel = new(LegendQuestGame.ScreenWidth - Ui.Margin - PanelWidth, Ui.FullTop, PanelWidth, Ui.FullHeight);
    private static readonly Rectangle NameCard = new(Ui.Margin, Ui.FullTop, 500, 176);

    /// <summary>On the card: the portrait well, the label above the name box, the box, and the line below it.</summary>
    private static readonly Rectangle PortraitWell = new(NameCard.Left + 24, NameCard.Top + 26, 120, 124);
    private static readonly Vector2 NameLabelAt = new(NameCard.Left + 166f, NameCard.Top + 28f);
    private static readonly Rectangle NameBox = new(NameCard.Left + 164, NameCard.Top + 56, 312, 54);
    private const float SummaryGap = Ui.Small;

    /// <summary>Name text inset in its box, caret blink speed, and caret width.</summary>
    private const float NameInset = Ui.RowInset;
    private const float CaretSeconds = 0.53f;
    private const int CaretWidth = 3;

    /// <summary>
    /// Layout down the panel: the tab strip under the heading, the rows under that, and the three
    /// buttons above the hint bar. Rows are as wide as the panel inside its padding.
    /// </summary>
    private const int Inner = PanelWidth - Ui.Padding * 2;
    private static readonly Point RowSize = new(Inner, Ui.RowHeight);
    private const float RowGap = Ui.Tight;
    private static readonly Point ButtonSize = new((Inner - Ui.Small * 2) / 3, Ui.RowHeight);
    private const float ButtonGap = Ui.Small;
    private static readonly float ButtonsY = OptionsPanel.Bottom - Ui.Padding - HintBar.Room - Ui.RowHeight / 2f;

    /// <summary>Size of the three buttons' labels, as a fraction of the font: the biggest that fits RANDOM, so they all match.</summary>
    private const float SmallLabel = 0.58f;

    /// <summary>Row intro animation when a tab opens: fade and rise duration, and rise distance.</summary>
    private const float RowsInSeconds = Ui.SwitchSeconds;
    private const float RowsRise = Ui.Small;

    /// <summary>
    /// Full-length paperdoll scale over art pixels, and where the feet go on the deck for either sprite:
    /// far enough left of the panel that a sword or staff held out stops short of it whichever way they
    /// face (the widest hero frame reaches 405 screen pixels from the feet), and far enough right of the
    /// name card that a tall head with horns doesn't go behind it.
    /// </summary>
    private const float FigureScale = 11f;
    private static readonly Vector2 FigureFeet = new(595f, 800f);

    /// <summary>The paperdoll's face crop for the card (head and shoulders of the down-facing frame), and its size.</summary>
    private static readonly Rectangle Bust = new(4, 4, 24, 24);
    private const float BustScale = 4.5f;

    /// <summary>Size of the shadow under their feet.</summary>
    private static readonly Point ShadowSize = new(230, 46);

    /// <summary>Standard adult painted sprite height on the deck, in screen pixels.</summary>
    private const int PaintedHeight = 600;

    /// <summary>Scale over room size for the sprite in the pixel look: the whole number that gets closest to the painted height.</summary>
    private const float PixelZoom = 3f;

    /// <summary>Fade-in time for a new sprite over the old one.</summary>
    private const float FigureFadeSeconds = 0.18f;

    /// <summary>The deck background: the Prologue's ship zone and room, the spawn they stand on, and how much it's dimmed so they stand out.</summary>
    private const string DeckZone = "gulls-wager", DeckRoom = "deck", DeckSpot = "start";
    private static readonly Color DeckVeil = Palette.Veil * 0.28f;

    /// <summary>A grid thumbnail still being built: a soft pulsing box.</summary>
    private const float WaitingPulse = 3f;

    /// <summary>Preview actions that F cycles through: its label, and how long an attack and a cast last before looping.</summary>
    private enum PreviewAction { Standing, Walking, Attacking, Casting }
    private const float AttackSeconds = 1.6f, WindUpSeconds = 0.4f, StrikeSeconds = 0.75f;
    private const float CastSeconds = 2.2f, CastHeldSeconds = 1.4f;

    /// <summary>The option grid below the rows: offset from the last row, gap between items, max per line, and item frames.</summary>
    private const float DetailTop = 22f;
    private const int DetailGap = 6;
    private const int MostAcross = 14;
    private const int PickedFrame = 3, HoverFrame = 2;

    /// <summary>Minimum grid item scale (fraction of full size), and the side space in a windowed grid for the "more" counts.</summary>
    private const float LeastScale = 0.75f;
    private const int WindowArrows = 56;
    private static readonly Point ChipCell = new(44, 44), FaceCell = new(64, 64), NotchCell = new(56, 22);

    /// <summary>
    /// The sprite stands in the open deck between the name card and the panel, so nothing on their head
    /// (horns, antlers, tall ears) goes behind the card and a hand or sword held out stops short of the
    /// panel. Scores go under the card; the preview keys under their feet as key caps; each on a soft
    /// violet backing.
    /// </summary>
    private const float ScoresBelow = Ui.Small;
    private static readonly float PreviewKeysY = LegendQuestGame.ScreenHeight - Ui.Margin - HintBar.Height;
    private const int UnderThemEnds = 40;

    /// <summary>Color row swatch: size, its gap after the row's left arrow, and frame.</summary>
    private static readonly Point ChipSize = new(28, 28);
    private const int ChipLead = 6;
    private const int ChipFrame = 2;

    /// <summary>Width kept on a row for its name, in screen pixels. The value gets the rest.</summary>
    private const float RowNameRoom = 136f;
    private static readonly Color ShadowColor = Palette.Shade * 0.45f;

    /// <summary>How long they face each direction before turning, and the length of a step.</summary>
    private const float TurnSeconds = 2.2f;
    private const float StepSeconds = 0.14f;

    /// <summary>Turn order: down, right, up, left, so it looks like turning in place.</summary>
    private static readonly Direction[] Turning = { Direction.Down, Direction.Right, Direction.Up, Direction.Left };

    private readonly InputAction _previousTab = new(new[] { Buttons.LeftShoulder }, new[] { Keys.Q }, true);
    private readonly InputAction _nextTab = new(new[] { Buttons.RightShoulder }, new[] { Keys.E }, true);

    private readonly int _slot;
    private readonly SaveData _game;
    private readonly bool _soulBound;
    private readonly PartyMember _member;
    private readonly Paperdoll _paperdoll = new();
    private readonly FormPanel _panel = new();
    private readonly HintBar _hintBar = new();
    private readonly HintBar _previewBar = new() { Words = Palette.Bone };
    private readonly KeyCaps _keys = new();
    private readonly TabStrip _tabStrip;

    /// <summary>The pages that have a tab on the strip, in order: those with rows to show.</summary>
    private readonly List<int> _tabPages = new();
    private readonly Camera2D _camera = new(new Point(LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight));
    private RoomScene _deck;
    private Color _deckTint = Color.White;
    private readonly Random _random = new();
    private readonly StringBuilder _name = new();
    private readonly List<(MenuEntry Row, string Label, Func<string> Value)> _rows = new();
    private readonly List<List<MenuEntry>> _pages = new() { new(), new(), new(), new() };

    /// <summary>Rows that are only sometimes shown, and when: painted sprite rows with a painted face, paperdoll rows without.</summary>
    private readonly Dictionary<MenuEntry, Func<bool>> _shownWhen = new();

    /// <summary>The selected swatch for each color row, drawn next to its value. Null means the original painted color.</summary>
    private readonly Dictionary<MenuEntry, Func<Color?>> _chips = new();

    /// <summary>The option grid each row shows below the rows while it's selected.</summary>
    private readonly Dictionary<MenuEntry, Detail> _details = new();

    /// <summary>The painted sprite on the deck, a walker like in rooms, with its feet at FigureFeet.</summary>
    private readonly WalkerSprite _preview = new() { Facing = Direction.Right };

    /// <summary>The sprite being shown, the one it's fading in over (or null), and the fade progress.</summary>
    private ImportedFigure _shown, _leaving;
    private float _fade = 1f;

    /// <summary>Each row's target position on the tab, and time since the tab's rows started animating in.</summary>
    private readonly Dictionary<MenuEntry, Vector2> _rowAt = new();
    private float _rowsClock = RowsInSeconds;

    /// <summary>Whether the mouse is over the name box.</summary>
    private bool _onNameBox;

    /// <summary>F cycles the preview action. R turns it around.</summary>
    private readonly InputAction _nextAction = new(new[] { Buttons.Y }, new[] { Keys.F }, true);
    private readonly InputAction _turnRound = new(new[] { Buttons.X }, new[] { Keys.R }, true);

    private PreviewAction _action;
    private float _actionClock;
    private bool _comparing;

    /// <summary>The row whose grid is showing (the last selected row on this tab that has one), and the grid item under the mouse, or -1.</summary>
    private MenuEntry _detailRow;
    private int _hovered = -1;

    /// <summary>Y where the last row on the tab ends; the grid goes below it.</summary>
    private float _rowsBottom;

    /// <summary>
    /// The option grid a row shows while selected: Count items of Size each, drawn by DrawItem (box,
    /// index, alpha), with Current framed, and Pick called on a click. Name gives an item's name for the
    /// hover note.
    /// </summary>
    private sealed record Detail(int Count, Func<int> Current, Action<int> Pick, Point Size, Action<SpriteBatch, Rectangle, int, float> DrawItem, Func<int, string> Name)
    {
        /// <summary>Whether the items form one bar (slider notches): all on one line, narrowed to fit, never wrapped or windowed.</summary>
        public bool OneLine { get; init; }
    }
    private readonly List<MenuEntry> _tabs = new();
    private readonly List<MenuEntry> _buttons = new();
    private readonly MenuEntry _peopleRow;
    private readonly MenuEntry _classRow;

    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _glow;
    private Texture2D _sheet;
    private float _clock;
    private int _page;
    private bool _typing;
    private bool _busy;

    /// <summary>The preview keys under the figure, rebuilt when what they say changes, and the hint naming the option under the mouse.</summary>
    private KeyHint[] _previewHints;
    private (PreviewAction Action, bool Comparing) _previewHintsFor;
    private KeyHint[] _hoverHint;
    private (Detail Grid, int Index) _hoverHintFor;

    /// <summary>Starts a new game in a slot: the Prologue's first card, then character creation for you.</summary>
    /// <param name="screens">The screen manager.</param>
    /// <param name="slot">The save slot for the game.</param>
    public static void Begin(ScreenManager screens, int slot)
    {
        SaveData game = SaveData.NewGame(Origins.Create(Origins.You), Origins.Create(Origins.SoulBound));

        var card = new DialogueScreen(StoryPrologueAct1.P_01, game, NoFace, new Random());
        card.Finished += _ => screens.AddScreen(new CharacterCreationScreen(slot, game, soulBound: false));
        screens.AddScreen(card);
    }

    /// <summary>Builds the rows for each part of the character, the tabs, and the three buttons.</summary>
    /// <param name="slot">The save slot for the game.</param>
    /// <param name="game">The new game, which this pass changes.</param>
    /// <param name="soulBound">Whether this pass makes the Soul-Bound instead of you.</param>
    public CharacterCreationScreen(int slot, SaveData game, bool soulBound)
    {
        _slot = slot;
        _game = game;
        _soulBound = soulBound;
        _member = soulBound ? game.Member(Origins.SoulBound) : game.You;
        _name.Append(_member.Name);
        TransitionOnTime = Ui.Slow;
        TransitionOffTime = Ui.Slow;

        if (soulBound)
            Adjustable(0, "PRONOUNS", () => (int)_member.Pronouns, v => _member.Pronouns = (Pronouns)v, new[] { "THEY / THEM", "HE / HIM", "SHE / HER" });
        _peopleRow = AddRow(0, "PEOPLE", () => _member.Look.Ancestry.ToString().ToUpperInvariant());
        _peopleRow.Adjusted += step =>
        {
            Ancestry[] all = Enum.GetValues<Ancestry>();
            _member.Look.Ancestry = all[LookOptions.Wrap(Array.IndexOf(all, _member.Look.Ancestry) + step, all.Length)];
            _member.Look.Lineage = 0;
            Refresh();
        };
        MenuEntry lineage = AddRow(0, "LINE", () => Lineages()[LookOptions.Wrap(_member.Look.Lineage, Lineages().Count)]);
        lineage.Adjusted += step =>
        {
            _member.Look.Lineage = LookOptions.Wrap(_member.Look.Lineage + step, Lineages().Count);
            Refresh();
        };
        _classRow = AddRow(0, "CLASS", () => ClassCatalog.Get(_member.Class).Name.ToUpperInvariant());
        _classRow.Adjusted += step => SetClass(Step(_member.Class, step));

        // LOOK: the face, skin, hair and eyes. ARMOR: Base and Trim dye for their gear, and whether the
        // helm and cape show. With a painted face these are the painted sprite's swatches; with the drawn
        // face, the paperdoll's own rows.
        Func<bool> painted = () => Painted, drawn = () => !Painted;
        if (PartCatalog.PlayerFaces.Count > 0)
        {
            MenuEntry portrait = Adjustable(1, "FACE", () => PortraitIndex(), v => _member.Look.Portrait = PlayerPortraits.HeroFaces[v], PortraitNames());
            portrait.Adjusted += _ => ShowPage(_page, keep: portrait);
            IReadOnlyList<string> portraits = PortraitNames();
            _details[portrait] = new Detail(portraits.Count, PortraitIndex, v =>
            {
                _member.Look.Portrait = PlayerPortraits.HeroFaces[v];
                Refresh();
                ShowPage(_page, keep: portrait);
            }, FaceCell, DrawFace, v => portraits[v]);
        }
        // The finished hero portraits have their own hairstyle, and the sprite's matches it. With them the HAIR
        // row picks between the face's own and the hairstyles ChatGPT repainted it with; without them it's
        // every hairstyle on the layered portrait. A finished portrait with its hair painted in greys takes any
        // hair colour, and so does the sprite.
        Func<bool> hairRows = () => painted() && !PlayerPortraits.HaveHeroPortraits;
        Func<bool> hairColour = () => painted() && (!PlayerPortraits.HaveHeroPortraits
            || PlayerPortraits.FaceTakesHairColour(_member.Look.Portrait, PeopleArt.BaseOf(_member), _member.Look.HairStyle));
        HairRow(hairRows);
        HeroHairRow(() => painted() && PlayerPortraits.HaveHeroPortraits);
        Swatch(1, "HAIR COLOUR", () => _member.Look.HairTint, v => _member.Look.HairTint = v, Swatches.Hair, hairColour);
        Swatch(1, "SKIN", () => _member.Look.SkinTint, v => _member.Look.SkinTint = v, Swatches.Skin, painted);
        Swatch(1, "EYES", () => _member.Look.EyeTint, v => _member.Look.EyeTint = v, Swatches.Eyes, painted);
        Slider(1, "HEIGHT", () => _member.Look.HeightStep, v => _member.Look.HeightStep = v,
            CharacterLook.ShortestStep, CharacterLook.TallestStep, CharacterLook.HeightPerStep, painted);
        Slider(1, "BUILD", () => _member.Look.BuildStep, v => _member.Look.BuildStep = v,
            CharacterLook.SlightestStep, CharacterLook.BroadestStep, CharacterLook.BuildPerStep, painted);
        Adjustable(1, "SKIN", () => _member.Look.Skin, v => _member.Look.Skin = v, LookOptions.Skins, drawn);
        Adjustable(1, "FACE", () => _member.Look.Face, v => _member.Look.Face = v, Names(LookOptions.Faces), drawn);
        Adjustable(1, "EYES", () => _member.Look.Eyes, v => _member.Look.Eyes = v, LookOptions.Eyes, drawn);
        Adjustable(1, "HAIR", () => _member.Look.Hair, v => _member.Look.Hair = v, Names(LookOptions.Hair), drawn);
        Adjustable(1, "HAIR COLOUR", () => _member.Look.HairColour, v => _member.Look.HairColour = v, LookOptions.HairColours, drawn);
        Adjustable(1, "BEARD", () => _member.Look.Beard, v => _member.Look.Beard = v, Names(LookOptions.Beards), drawn);

        // EXTRAS: things on or around the head, with a painted face: beard (men only), earrings, face
        // items, marks, and race ears and horns.
        foreach ((string kind, string label, _, _, _, bool manOnly) in PartCatalog.ExtraKinds)
            ExtraRow(kind, label, manOnly, painted);

        // A hero with a painted look sheet (PeopleArt) is drawn from it, not from their parts. The sheets have
        // no dye marks and no cape, so BASE, TRIM and CAPE only show for the parts figure. HELM shows once
        // they wear something on their head; no starting kit has a helmet.
        Func<bool> parts = () => painted() && HeroGear.For(_member) is null;
        Func<bool> helmed = () => painted() && _member.WornIn(EquipmentSlot.Head) is not null;
        Swatch(3, "BASE", () => _member.Look.BaseTint, v => _member.Look.BaseTint = v, Swatches.Cloth, parts);
        Swatch(3, "TRIM", () => _member.Look.TrimTint, v => _member.Look.TrimTint = v, Swatches.Cloth, parts);
        Adjustable(3, "HELM", () => _member.Look.HideHelm ? 1 : 0, v => _member.Look.HideHelm = v == 1, new[] { "SHOWN", "HIDDEN" }, helmed);
        Adjustable(3, "CAPE", () => _member.Look.HideCape ? 1 : 0, v => _member.Look.HideCape = v == 1, new[] { "SHOWN", "HIDDEN" }, parts);
        Adjustable(3, "HAT", () => _member.Look.Hat, v => _member.Look.Hat = v, Names(LookOptions.Hats), drawn);
        Adjustable(3, "SHIRT", () => _member.Look.Shirt, v => _member.Look.Shirt = v, LookOptions.Shirts, drawn);
        Adjustable(3, "VEST", () => _member.Look.Vest, v => _member.Look.Vest = v, LookOptions.Vests, drawn);
        Adjustable(3, "LEGS", () => _member.Look.Legs, v => _member.Look.Legs = v, Names(LookOptions.Legs), drawn);
        Adjustable(3, "LEGS COLOUR", () => _member.Look.LegsColour, v => _member.Look.LegsColour = v, LookOptions.LegsColours, drawn);
        Adjustable(3, "CLOAK", () => _member.Look.Cloak, v => _member.Look.Cloak = v, LookOptions.Cloaks, drawn);

        // Their class's kit goes on first, since whether a row shows can depend on what they wear.
        SetClass(_member.Class);

        // A tab for each page with rows to show, as wide as fits. Each tab is an entry round one of the
        // strip's plates, so the keys can walk onto it; the strip draws it.
        for (int page = 0; page < Tabs.Length; page++)
            if (_pages[page].Exists(Shown)) _tabPages.Add(page);
        List<string> names = _tabPages.ConvertAll(page => Tabs[page]);
        _tabStrip = new TabStrip(names, tabWidth: (Inner - Ui.Tight * (names.Count - 1)) / names.Count);
        for (int i = 0; i < _tabPages.Count; i++)
        {
            int page = _tabPages[i];
            var tab = new MenuEntry(_tabStrip.Plates[i]);
            tab.Selected += () => ShowPage(page);
            _tabs.Add(tab);
        }
        AddButton("RANDOM", Palette.Bone, Randomise);
        AddButton("BEGIN", Palette.Torch, Confirm);
        AddButton("BACK", Palette.Ember, Back);

        // Add every entry now so MenuScreen loads them all; ShowPage keeps just one tab's.
        foreach (MenuEntry tab in _tabs) MenuEntries.Add(tab);
        foreach (List<MenuEntry> page in _pages)
            foreach (MenuEntry row in page) MenuEntries.Add(row);
        foreach (MenuEntry button in _buttons) MenuEntries.Add(button);
    }

    /// <summary>Whether a row is showing now: it's always shown, or its condition says so.</summary>
    private bool Shown(MenuEntry row) => !_shownWhen.TryGetValue(row, out Func<bool> shown) || shown();

    /// <summary>Opens the tab a step away from the open one, wrapping around.</summary>
    private void StepTab(int step) => ShowPage(_tabPages[LookOptions.Wrap(_tabPages.IndexOf(_page) + step, _tabPages.Count)]);

    /// <summary>Loads the paperdoll, bakes the sprite, lays out the rows, and starts listening for typing.</summary>
    public override void Activate()
    {
        base.Activate();

        _panel.LoadContent(Content, ScreenManager.GraphicsDevice);
        _hintBar.LoadContent(Content);
        _previewBar.LoadContent(Content);
        _keys.LoadContent(Content);
        _tabStrip.LoadContent(Content, ScreenManager.BlankTexture);
        _paperdoll.LoadContent(Content);
        LoadDeck();
        _font = Content.Load<SpriteFont>("spectral-ui");
        _detailFont = Content.Load<SpriteFont>("spectral-detail");
        _glow = Content.Load<Texture2D>("glow");
        _preview.LoadContent(Content);

        LayOut();
        ShowPage(0);
        Refresh();
        ScreenManager.Game.Window.TextInput += OnTextInput;
    }

    /// <summary>Stops listening for typing and releases the baked sheet.</summary>
    public override void Unload()
    {
        ScreenManager.Game.Window.TextInput -= OnTextInput;
        _sheet?.Dispose();
        _deck?.Unload();
        base.Unload();
    }

    /// <summary>Loads the ship deck background: its room, the camera placed so their spot is under FigureFeet, and its lighting.</summary>
    private void LoadDeck()
    {
        RoomDefinition room = ZoneCatalog.Get(DeckZone).Room(DeckRoom);
        _deck = new RoomScene(room);
        _deck.LoadContent(ScreenManager.Game.Services, ScreenManager.GraphicsDevice);
        _deckTint = room.Tint;
        _camera.LockTo(_deck.Bounds, (int)ZoneCatalog.RoomScale);
        Vector2 spot = room.Spawns.TryGetValue(DeckSpot, out MapSpawn spawn) ? spawn.Feet : new Vector2(_deck.Bounds.Width / 2f, ZoneCatalog.RoomHeight * 0.8f);
        float half = LegendQuestGame.ScreenWidth / 2f;
        _camera.SnapTo(new Vector2(spot.X + (half - FigureFeet.X) / ZoneCatalog.RoomScale, ZoneCatalog.RoomHeight / 2f));
    }

    /// <summary>While typing a name the menu doesn't move (WASD are letters too). Otherwise Q and E change the tab, and the rest is normal menu input.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_busy) return;

        _onNameBox = NameBox.Contains(input.MousePosition);
        if (_typing)
        {
            if (input.IsNewKeyPress(Keys.Enter) || input.IsNewKeyPress(Keys.Escape) || input.IsNewKeyPress(Keys.Tab)
                || input.IsNewLeftClick && !_onNameBox)
                StopTyping();
            return;
        }
        if (input.IsNewKeyPress(Keys.Tab) || input.IsNewLeftClick && _onNameBox)
        {
            StartTyping();
            Audio?.Play(Sfx.MenuMove);
            return;
        }

        if (_previousTab.Occurred(input)) StepTab(-1);
        else if (_nextTab.Occurred(input)) StepTab(1);
        if (_nextAction.Occurred(input) || input.IsNewLeftClick && FigureBox().Contains(input.MousePosition)) NextAction();
        if (_turnRound.Occurred(input)) _preview.Facing = _preview.Facing == Direction.Right ? Direction.Left : Direction.Right;
        _comparing = input.IsKeyPressed(Keys.V);

        // The option grid: hovering an item highlights it, clicking picks it.
        _hovered = -1;
        if (ShownDetail() is Detail detail)
        {
            Rectangle[] boxes = DetailBoxes(detail).Boxes;
            for (int i = 0; i < boxes.Length; i++)
                if (boxes[i].Contains(input.MousePosition)) _hovered = i;
            if (_hovered >= 0 && input.IsNewLeftClick && _hovered != detail.Current())
            {
                detail.Pick(_hovered);
                Refresh();
                Audio?.Play(Sfx.MenuMove);
            }
        }

        base.HandleInput(gameTime, input);
        if (SelectedEntry < MenuEntries.Count && _details.ContainsKey(MenuEntries[SelectedEntry])) _detailRow = MenuEntries[SelectedEntry];
    }

    /// <summary>F, or clicking the sprite: cycles the preview through walk, attack, cast, and back to standing.</summary>
    private void NextAction()
    {
        _action = (PreviewAction)(((int)_action + 1) % Enum.GetValues<PreviewAction>().Length);
        _actionClock = 0f;
        Audio?.Play(Sfx.MenuMove);
    }

    /// <summary>The preview's clickable area.</summary>
    private static Rectangle FigureBox() =>
        new((int)FigureFeet.X - PaintedHeight / 3, (int)FigureFeet.Y - PaintedHeight, PaintedHeight * 2 / 3, PaintedHeight);

    /// <summary>The option grid showing below the rows, or null: the one for the last selected row on this tab, if there is one.</summary>
    private Detail ShownDetail() =>
        _detailRow is not null && MenuEntries.Contains(_detailRow) && _details.TryGetValue(_detailRow, out Detail detail) ? detail : null;

    /// <summary>
    /// Lays out a grid's items centered below the rows, as evenly as possible: on however many lines makes
    /// the items biggest, at most MostAcross full-size per line, shrunk if there are more than fit between
    /// the last row and the buttons. Never shrunk below LeastScale; a grid with too many (fifty hairstyles)
    /// shows a window around the selected one, and the rest are Rectangle.Empty and not drawn. Returns the
    /// boxes and how many are hidden before and after the window.
    /// </summary>
    private (Rectangle[] Boxes, int Before, int After) DetailBoxes(Detail detail)
    {
        float top = _rowsBottom + DetailTop;
        float room = ButtonsY - ButtonSize.Y / 2f - DetailGap * 2 - top;
        (int Lines, float Scale) Layout(int count)
        {
            (int Lines, float Scale) best = (1, 0f);
            for (int lines = (count + MostAcross - 1) / MostAcross; lines <= count; lines++)
            {
                int across = (count + lines - 1) / lines;
                float scale = MathF.Min(1f, MathF.Min((RowSize.X - (across - 1) * DetailGap) / (float)(across * detail.Size.X),
                                                      (room - (lines - 1) * DetailGap) / (lines * detail.Size.Y)));
                if (scale > best.Scale + 0.001f) best = (lines, scale);
                if (scale >= 1f) break;
            }
            return best;
        }

        // If they don't all fit at LeastScale, show a window around the selected one.
        int shown = detail.Count, first = 0;
        (int Lines, float Scale) layout = Layout(shown);
        if (detail.OneLine)
        {
            // Slider notches: one bar across, each as wide as fits and as tall as its size.
            int wide = Math.Max(4, Math.Min(detail.Size.X, (RowSize.X - (shown - 1) * DetailGap) / shown));
            var bar = new Rectangle[detail.Count];
            float across = shown * wide + (shown - 1) * DetailGap, start = OptionsPanel.Center.X - across / 2f;
            for (int k = 0; k < shown; k++) bar[k] = new Rectangle((int)(start + k * (wide + DetailGap)), (int)top, wide, detail.Size.Y);
            return (bar, 0, 0);
        }
        if (layout.Scale < LeastScale)
        {
            int lines = Math.Max(1, (int)((room + DetailGap) / (detail.Size.Y * LeastScale + DetailGap)));
            int across = Math.Max(1, (int)((RowSize.X - WindowArrows * 2 + DetailGap) / (detail.Size.X * LeastScale + DetailGap)));
            shown = Math.Min(detail.Count, lines * across);
            first = Math.Clamp(detail.Current() - shown / 2, 0, detail.Count - shown);
            layout = (lines, LeastScale);
        }
        int perLine = (shown + layout.Lines - 1) / layout.Lines;
        var size = new Point(Math.Max(1, (int)(detail.Size.X * layout.Scale)), Math.Max(1, (int)(detail.Size.Y * layout.Scale)));
        var boxes = new Rectangle[detail.Count];
        for (int k = 0; k < shown; k++)
        {
            int line = k / perLine, column = k % perLine;
            int here = Math.Min(perLine, shown - line * perLine);
            float width = here * size.X + (here - 1) * DetailGap;
            float left = OptionsPanel.Center.X - width / 2f;
            boxes[first + k] = new Rectangle((int)(left + column * (size.X + DetailGap)), (int)(top + line * (size.Y + DetailGap)), size.X, size.Y);
        }
        return (boxes, first, detail.Count - first - shown);
    }

    /// <summary>Updates the walk and turn timer, and the pier's sway behind the Soul-Bound.</summary>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has input focus.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += seconds;
        _hintBar.Update(seconds);
        _deck?.Update(gameTime);
        UpdateFigure(seconds);
        UpdateRows(seconds);

        if (_proofHold > 0) _proofHold--;
        _actionClock += seconds;
        _preview.IsWalking = _action == PreviewAction.Walking;
        WalkerPose pose = _action switch
        {
            PreviewAction.Attacking => (_actionClock % AttackSeconds) switch
            {
                < WindUpSeconds => WalkerPose.WindUp,
                < StrikeSeconds => WalkerPose.Strike,
                _ => WalkerPose.None,
            },
            PreviewAction.Casting => _actionClock % CastSeconds < CastHeldSeconds ? WalkerPose.Cast : WalkerPose.None,
            _ => WalkerPose.None,
        };
        if (pose != _preview.Pose)
        {
            if (pose == WalkerPose.None) _preview.Release();
            else _preview.Play(pose);
        }
        _preview.Update(gameTime);
    }

    /// <summary>
    /// Picks the sprite to show: the one for their current look once it's built, faded in over the last.
    /// Until then the last one stays.
    /// </summary>
    private void UpdateFigure(float seconds)
    {
        Outfit outfit = PartCatalog.OutfitOf(_member);
        if (_comparing && outfit is not null) outfit = outfit with { Tints = default };
        if (FigureOf(outfit) is ImportedFigure ready && ready != _shown)
        {
            _leaving = _shown;
            // Tagged with who's being made, so their ChatGPT hero sprite (PeopleArt) is used if there is one.
            _shown = PeopleArt.Tagged(ready, _member);
            _fade = _leaving is null ? 1f : 0f;
        }
        _fade = MathF.Min(1f, _fade + seconds / FigureFadeSeconds);
        if (_fade >= 1f) _leaving = null;
        _preview.Art = _shown is { HasBody: true } ? _shown : null;
    }

    /// <summary>
    /// The sprite for an outfit once it's built: the large painted one, or in the pixel look the room
    /// sprite (from the pixel kit), which DrawPreview scales up with hard edges.
    /// </summary>
    private static ImportedFigure FigureOf(Outfit outfit) =>
        ArtSettings.Pixel && PartCatalog.Of(outfit) is ImportedFigure { Pixel: not null } room ? room : PartCatalog.LargeWhenReady(outfit, PaintedHeight);

    /// <summary>Animates the tab's rows rising into place and fading in, eased.</summary>
    private void UpdateRows(float seconds)
    {
        _rowsClock = MathF.Min(RowsInSeconds, _rowsClock + seconds);
        float rise = (1f - Ui.EaseOut(_rowsClock / RowsInSeconds)) * RowsRise;
        foreach ((MenuEntry row, Vector2 at) in _rowAt) row.Plate.Center = at + new Vector2(0f, rise);
    }

    /// <summary>Whether they're shown as their painted sprite (a painted face that can build one) instead of the paperdoll.</summary>
    private bool ShowsPainted => Painted && !PartCatalog.CantMake(PartCatalog.OutfitOf(_member), PaintedHeight);

    /// <summary>Draws the deck background, the card, the sprite, the panel, headings and note, then the rows.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        // 1. The ship deck with its moving sky, sea and lanterns, dimmed a bit so the character stands out.
        //    It comes up out of plum, like every fade.
        if (_deck is not null)
        {
            Color tint = Color.Lerp(Palette.Fade, _deckTint, alpha);
            _deck.DrawBack(gameTime, spriteBatch, _camera, tint);
            _deck.DrawFront(spriteBatch, _camera, tint);
        }
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), DeckVeil * alpha);
        spriteBatch.End();

        // 2. The character on the deck with the shadow under them (the glow texture squashed flat, so smoothed).
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        spriteBatch.Draw(_glow, new Rectangle((int)FigureFeet.X - ShadowSize.X / 2, (int)FigureFeet.Y - ShadowSize.Y / 2,
            ShadowSize.X, ShadowSize.Y), ShadowColor * alpha);
        spriteBatch.End();
        if (ShowsPainted) DrawPreview(spriteBatch, alpha);
        else
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            DrawFigure(spriteBatch, alpha);
            spriteBatch.End();
        }

        // 3. The soft backings behind the words drawn straight on the deck: the scores, the Soul-Bound
        //    line, and the preview keys.
        KeyHint[] hints = PanelHints();
        KeyHint[] preview = PreviewHints();
        Vector2 footer = HintBar.FooterOf(OptionsPanel);
        var previewAt = new Vector2(FigureFeet.X, PreviewKeysY);
        float scoresY = NameCard.Bottom + ScoresBelow, lineY = scoresY + _detailFont.LineSpacing + 6f;

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        if (_preview.DrawsArt)
        {
            float keys = _previewBar.Measure(preview);
            Text.DrawBacking(spriteBatch, _glow, new Rectangle((int)(previewAt.X - keys / 2f), (int)previewAt.Y - Ui.Small, (int)keys, HintBar.Height + Ui.Small * 2),
                UnderThemEnds, Palette.Backing * alpha);
        }
        float scoresWidth = MathF.Min(NameCard.Width - SoulBoundInset * 2f, _detailFont.MeasureString(Scores()).X);
        // One backing behind both lines, tall enough that the words sit in its solid middle.
        float wordsWidth = MathF.Max(scoresWidth, _soulBound ? _detailFont.MeasureString(SoulBoundLine).X : 0f);
        float wordsHeight = _detailFont.LineSpacing + (_soulBound ? _detailFont.LineSpacing + 6f : 0f);
        Text.DrawBacking(spriteBatch, _glow, new Rectangle((int)(NameCard.Left + SoulBoundInset) - 6, (int)scoresY - Ui.Small, (int)wordsWidth + 12, (int)wordsHeight + Ui.Small * 2),
            UnderThemEnds, Palette.Backing * alpha);
        spriteBatch.End();

        // 4. The card with their face and the name box, the panel on the right, and everything pixel art
        //    on them: the tab strip, the rows (a new tab's fade in as they rise into place), the buttons
        //    and the key caps.
        float rowsIn = Ui.EaseOut(_rowsClock / RowsInSeconds);
        string[] nameKey = _typing ? NameDoneKey : NameKey;
        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.Draw(spriteBatch, NameCard, alpha);
        _panel.Draw(spriteBatch, OptionsPanel, alpha);
        DrawNameBox(spriteBatch, alpha);
        _keys.DrawCaps(spriteBatch, nameKey, NameKeyAt(nameKey), alpha);
        _tabStrip.Opacity = alpha;
        _tabStrip.DrawPlates(gameTime, spriteBatch);
        foreach (MenuEntry entry in MenuEntries)
        {
            if (_tabs.Contains(entry)) continue;
            entry.Plate.Opacity = alpha * (_rowAt.ContainsKey(entry) ? rowsIn : 1f);
            entry.Plate.DrawPlate(gameTime, spriteBatch);
        }
        _hintBar.DrawCaps(spriteBatch, hints, footer, alpha);
        if (_preview.DrawsArt) _previewBar.DrawCaps(spriteBatch, preview, previewAt, alpha);
        spriteBatch.End();

        // 5. Their face on the card, the close-up, the rows' swatches and the option grid, in draw order.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        DrawBust(spriteBatch, alpha);
        DrawCloseUp(spriteBatch, alpha);
        DrawChips(spriteBatch);
        spriteBatch.End();

        // 6. All the words.
        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        string heading = _soulBound ? SoulBoundHeading : YouHeading;
        Text.Draw(spriteBatch, _font, heading, OptionsPanel.Center.X, FormLayout.HeadingTop(OptionsPanel, _font),
            Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true, width: Inner);
        DrawName(spriteBatch, alpha);
        _keys.DrawLetters(spriteBatch, nameKey, NameKeyAt(nameKey), alpha);
        Text.Draw(spriteBatch, _detailFont, "NAME", NameLabelAt.X, NameLabelAt.Y, Palette.Note * alpha, Palette.FormShadow * alpha);
        Text.Draw(spriteBatch, _detailFont, Summary(), NameBox.X + 2f, NameBox.Bottom + SummaryGap,
            Palette.Bone * alpha, Palette.FormShadow * alpha, width: NameBox.Width - Ui.Tight);

        // Under the card: their scores, and under those the Soul-Bound line.
        if (_soulBound)
            Text.Draw(spriteBatch, _detailFont, SoulBoundLine, NameCard.Left + SoulBoundInset, lineY,
                Palette.Narration * alpha, Palette.FormShadow * alpha);
        Text.Draw(spriteBatch, _detailFont, Scores(), NameCard.Left + SoulBoundInset, scoresY,
            Palette.Bone * alpha, Palette.FormShadow * alpha, width: NameCard.Width - SoulBoundInset * 2f);
        Text.Draw(spriteBatch, _detailFont, About(), OptionsPanel.Center.X, ButtonsY - ButtonSize.Y / 2f - Ui.Small - _detailFont.LineSpacing,
            Palette.Narration * alpha, Palette.FormShadow * alpha, centred: true, width: Inner);

        _tabStrip.DrawLabels(spriteBatch);
        foreach (MenuEntry entry in MenuEntries)
            if (!_tabs.Contains(entry)) entry.Plate.DrawLabel(spriteBatch);
        _hintBar.DrawWords(spriteBatch, hints, footer, alpha, width: Inner);
        if (_preview.DrawsArt) _previewBar.DrawWords(spriteBatch, preview, previewAt, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        DrawDetail(spriteBatch, alpha);
        spriteBatch.End();
    }

    /// <summary>The hint bar in the panel's footer: how to finish typing while the name is being typed, the name of the option under the mouse, otherwise the keys that change a row and the tab.</summary>
    private KeyHint[] PanelHints()
    {
        if (_typing) return TypingHints;
        if (_hovered < 0 || ShownDetail() is not Detail detail) return Hints;

        if (_hoverHint is null || _hoverHintFor != (detail, _hovered))
        {
            _hoverHintFor = (detail, _hovered);
            _hoverHint = new[] { new KeyHint(detail.Name(_hovered), KeyCaps.Click) };
        }
        return _hoverHint;
    }

    /// <summary>The preview keys under the figure: what F does next, turning, and comparing. Rebuilt only when what they say changes.</summary>
    private KeyHint[] PreviewHints()
    {
        if (_previewHints is null || _previewHintsFor != (_action, _comparing))
        {
            _previewHintsFor = (_action, _comparing);
            _previewHints = new KeyHint[]
            {
                new(_action.ToString().ToUpperInvariant(), "F"), new("TURN", "R"), new(_comparing ? "AS PAINTED" : "COMPARE", "V"),
            };
        }
        return _previewHints;
    }

    /// <summary>Where the key that starts or ends typing goes: inside the name box, at its right end.</summary>
    private Vector2 NameKeyAt(string[] key) => new(NameBox.Right - Ui.Tight - _keys.Measure(key), NameBox.Center.Y - KeyCaps.Height / 2f);

    /// <summary>
    /// Draws the painted sprite on the deck: the walker, built large in their gear and dye (original colors
    /// while V is held), drawn at room scale so it moves like it will in rooms. A new one fades in over the
    /// last. Draws nothing until the first is built.
    /// </summary>
    private void DrawPreview(SpriteBatch spriteBatch, float alpha)
    {
        if (_shown is not { HasBody: true }) return;

        // The room's pixel sprite is scaled up by a whole number with hard edges, to about the painted height.
        bool pixel = _shown.Pixel is not null && ArtSettings.Pixel;
        float scale = ZoneCatalog.RoomScale * (pixel ? PixelZoom : 1f);
        _preview.Position = FigureFeet / scale;
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, pixel ? SamplerState.PointClamp : SamplerState.LinearClamp, transformMatrix: Matrix.CreateScale(scale, scale, 1f));
        if (_leaving is { HasBody: true } leaving)
        {
            _preview.Art = leaving;
            _preview.Opacity = alpha * (1f - _fade);
            _preview.Draw(spriteBatch, 0.5f, 1f / scale, Color.White);
        }
        _preview.Art = _shown;
        _preview.Opacity = alpha * (_leaving is null ? 1f : _fade);
        _preview.Draw(spriteBatch, 0.5f, 1f / scale, Color.White);
        spriteBatch.End();
    }

    /// <summary>Draws the name box: a well set into the card, with a gold frame while typing or a cream one under the mouse.</summary>
    private void DrawNameBox(SpriteBatch spriteBatch, float alpha)
    {
        _panel.Fill(spriteBatch, NameBox, Palette.Well * alpha);
        Color frame = _typing ? Palette.Gold : _onNameBox ? Palette.Bone : Palette.Note * 0.7f;
        _panel.Frame(spriteBatch, NameBox, _typing ? 3 : 2, frame * alpha);
    }

    /// <summary>Draws the name in its box with a blinking caret while typing, or the placeholder when it's empty. A long name shrinks to keep clear of the key cap at the box's end.</summary>
    private void DrawName(SpriteBatch spriteBatch, float alpha)
    {
        string name = Typed();
        float x = NameBox.X + NameInset;
        float room = NameKeyAt(_typing ? NameDoneKey : NameKey).X - Ui.Small - x;
        if (name.Length == 0 && !_typing)
        {
            Text.Draw(spriteBatch, _detailFont, NamePlaceholder, x, Text.CentredOn(_detailFont, NameBox.Center.Y),
                Palette.Note * alpha, Color.Transparent, width: room);
            return;
        }
        float width = _font.MeasureString(name).X, fit = MathF.Min(1f, room / MathF.Max(1f, width));
        Text.Draw(spriteBatch, _font, name, x, Text.CentredOn(_font, NameBox.Center.Y, fit), Palette.Heading * alpha, Palette.FormShadow * alpha, scale: fit);
        if (_typing && (int)(_clock / CaretSeconds) % 2 == 0)
            spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle((int)(x + width * fit + 3f), NameBox.Y + 11, CaretWidth, NameBox.Height - 22), Palette.Gold * alpha);
    }

    /// <summary>Draws the option grid: each item, the selected one with a bright frame and the hovered one with a pale frame.</summary>
    private void DrawDetail(SpriteBatch spriteBatch, float alpha)
    {
        if (ShownDetail() is not Detail detail) return;
        (Rectangle[] boxes, int before, int after) = DetailBoxes(detail);
        int current = detail.Current();
        Rectangle shown = Rectangle.Empty;
        for (int i = 0; i < boxes.Length; i++)
        {
            Rectangle box = boxes[i];
            if (box.IsEmpty) continue;
            shown = shown.IsEmpty ? box : Rectangle.Union(shown, box);
            spriteBatch.Draw(ScreenManager.BlankTexture, box, Palette.Well * alpha);
            detail.DrawItem(spriteBatch, new Rectangle(box.X + ChipFrame, box.Y + ChipFrame, box.Width - ChipFrame * 2, box.Height - ChipFrame * 2), i, alpha);
            if (i == current) Frame(spriteBatch, box, PickedFrame, Palette.Torch * alpha);
            else if (i == _hovered) Frame(spriteBatch, box, HoverFrame, Palette.Bone * alpha);
        }
        // A windowed grid: how many more there are on each side.
        float middle = shown.Center.Y - _detailFont.LineSpacing / 2f;
        if (before > 0)
            Text.Draw(spriteBatch, _detailFont, "< " + before, shown.Left - WindowArrows / 2f, middle,
                Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        if (after > 0)
            Text.Draw(spriteBatch, _detailFont, after + " >", shown.Right + WindowArrows / 2f, middle,
                Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
    }

    /// <summary>Draws a frame inside a box.</summary>
    private void Frame(SpriteBatch spriteBatch, Rectangle box, int thickness, Color colour)
    {
        Texture2D blank = ScreenManager.BlankTexture;
        spriteBatch.Draw(blank, new Rectangle(box.X, box.Y, box.Width, thickness), colour);
        spriteBatch.Draw(blank, new Rectangle(box.X, box.Bottom - thickness, box.Width, thickness), colour);
        spriteBatch.Draw(blank, new Rectangle(box.X, box.Y, thickness, box.Height), colour);
        spriteBatch.Draw(blank, new Rectangle(box.Right - thickness, box.Y, thickness, box.Height), colour);
    }

    /// <summary>
    /// The HAIR row: bald or one of the hero hairstyles, on the sprite and the portrait. The grid shows
    /// their portrait with each.
    /// </summary>
    private void HairRow(Func<bool> painted)
    {
        IReadOnlyList<string> styles = PeopleArt.Hairstyles;
        var names = new List<string> { "BALD" };
        foreach (string style in styles) names.Add(style.ToUpperInvariant());
        int Get() => PeopleArt.HairStyleOf(_member.Look) is string style ? 1 + Math.Max(0, IndexOf(styles, style)) : 0;
        void Set(int v) => _member.Look.HairStyle = v == 0 ? string.Empty : styles[v - 1];
        MenuEntry row = Adjustable(1, "HAIR", Get, Set, names, painted);
        _details[row] = new Detail(names.Count, Get, v =>
        {
            Set(v);
            Refresh();
        }, FaceCell, (batch, box, index, alpha) => DrawPortraitWith(batch, box, alpha, look => look.HairStyle = index == 0 ? string.Empty : styles[index - 1]),
            index => names[index]);
    }

    /// <summary>
    /// The HAIR row with the finished hero portraits: the face's own hairstyle, then each one its portrait was
    /// repainted with. Only shows when the face has more than one. The grid shows their portrait with each, and
    /// is remade when the face changes, since each face has its own.
    /// </summary>
    private void HeroHairRow(Func<bool> painted)
    {
        IReadOnlyList<string> Styles() => PlayerPortraits.HeroStylesOf(_member.Look.Portrait, PeopleArt.BaseOf(_member));
        int Get() => Math.Max(0, IndexOf(Styles(), PlayerPortraits.HeroHairStyle(_member)));
        void Set(int v)
        {
            IReadOnlyList<string> styles = Styles();
            if (styles.Count > 0) _member.Look.HairStyle = styles[LookOptions.Wrap(v, styles.Count)];
        }
        MenuEntry row = AddRow(1, "HAIR", () => Styles() is { Count: > 0 } styles ? styles[Get()].ToUpperInvariant() : string.Empty);
        row.Adjusted += step =>
        {
            Set(Get() + step);
            Refresh();
        };
        _shownWhen[row] = () => painted() && Styles().Count > 1;
        _heroHairGrid = () =>
        {
            IReadOnlyList<string> styles = Styles();
            _details[row] = new Detail(styles.Count, Get, v =>
            {
                Set(v);
                Refresh();
            }, FaceCell, (batch, box, index, alpha) => DrawPortraitWith(batch, box, alpha, look => look.HairStyle = styles[index]),
                index => styles[index].ToUpperInvariant());
        };
        _heroHairGrid();
    }

    /// <summary>Remakes the hero HAIR row's grid for the face they have now.</summary>
    private Action _heroHairGrid;

    /// <summary>
    /// An EXTRAS row for one kind of extra (PartCatalog.ExtraKinds): none or any painted one, by its card
    /// name; the grid shows them wearing each. Men-only kinds (beards) only show with a male face.
    /// </summary>
    private void ExtraRow(string kind, string label, bool manOnly, Func<bool> painted)
    {
        IReadOnlyList<string> extras = PartCatalog.PlayerExtras(kind);
        if (extras.Count == 0) return;
        var names = new List<string> { "NONE" };
        foreach (string id in extras) names.Add(PartCatalog.NameOf(id) ?? id.ToUpperInvariant());
        // What they have of this kind: the selected one, or if none is selected, the one their recipe
        // gives (the default woman's freckles), so the row never says NONE over something they're wearing.
        int Get()
        {
            if (_member.Look.Extras is { } picked && picked.TryGetValue(kind, out string id))
                return string.IsNullOrEmpty(id) ? 0 : 1 + Math.Max(0, IndexOf(extras, id));
            foreach (string worn in PartCatalog.OutfitOf(_member)?.Extras ?? Array.Empty<string>())
                if (PartCatalog.ExtraKind(worn) == kind)
                    return 1 + Math.Max(0, IndexOf(extras, worn.EndsWith("-f", StringComparison.Ordinal) ? worn[..^2] : worn));
            return 0;
        }
        void Set(int v) => (_member.Look.Extras ??= new Dictionary<string, string>())[kind] = v == 0 ? string.Empty : extras[v - 1];
        Func<bool> shown = manOnly ? () => painted() && OnMan : painted;
        MenuEntry row = Adjustable(2, label, Get, Set, names, shown);
        _details[row] = new Detail(names.Count, Get, Set, FaceCell, (batch, box, index, alpha) =>
        {
            CharacterLook look = _member.Look;
            Dictionary<string, string> kept = look.Extras;
            look.Extras = kept is null ? new Dictionary<string, string>() : new Dictionary<string, string>(kept);
            look.Extras[kind] = index == 0 ? string.Empty : extras[index - 1];
            Outfit outfit = PartCatalog.OutfitOf(_member);
            look.Extras = kept;
            DrawThumbnail(batch, outfit, box, alpha);
        }, index => names[index]);
    }

    /// <summary>Whether their painted face is a male one (beards are men only).</summary>
    private bool OnMan => _member.Look.Portrait is string face && face.StartsWith("face-m", StringComparison.Ordinal);

    /// <summary>Draws each face in the FACE grid, with their hair, colours and armour.</summary>
    private void DrawFace(SpriteBatch spriteBatch, Rectangle box, int index, float alpha)
    {
        string face = PlayerPortraits.HeroFaces[index];
        if (!DrawPortraitWith(spriteBatch, box, alpha, look => look.Portrait = face))
            DrawThumbnail(spriteBatch, PartCatalog.OutfitForFace(_member.Id, face), box, alpha);
    }

    /// <summary>
    /// Draws their portrait's neutral head and shoulders with one change to their look, for a grid
    /// cell. False if there's no portrait to draw.
    /// </summary>
    private bool DrawPortraitWith(SpriteBatch spriteBatch, Rectangle box, float alpha, Action<CharacterLook> change)
    {
        CharacterLook kept = _member.Look;
        CharacterLook trying = kept.Copy();
        change(trying);
        _member.Look = trying;
        (Texture2D Sheet, string[] Rows)? made = PlayerPortraits.For(_member);
        _member.Look = kept;
        if (made is not (Texture2D sheet, _)) return false;
        int grid = sheet.Width;
        spriteBatch.Draw(sheet, box, new Rectangle(grid / 6, grid / 24, grid * 2 / 3, grid * 2 / 3), Color.White * alpha);
        return true;
    }

    /// <summary>Draws an outfit's grid thumbnail once it's built; until then a soft pulsing box.</summary>
    private void DrawThumbnail(SpriteBatch spriteBatch, Outfit outfit, Rectangle box, float alpha)
    {
        if (PartCatalog.ThumbnailWhenReady(outfit, box.Size) is Texture2D thumbnail)
        {
            spriteBatch.Draw(thumbnail, box, Color.White * alpha);
            return;
        }
        float breath = 0.12f + 0.08f * MathF.Sin(_clock * WaitingPulse);
        spriteBatch.Draw(ScreenManager.BlankTexture, box, Palette.Bone * (breath * alpha));
    }

    /// <summary>Draws a swatch in a color grid: its color, or for AS PAINTED an empty box with a line through it.</summary>
    private void DrawSwatch(SpriteBatch spriteBatch, Rectangle box, Color? colour, float alpha)
    {
        if (colour is Color c)
        {
            spriteBatch.Draw(ScreenManager.BlankTexture, box, c * alpha);
            return;
        }
        spriteBatch.Draw(ScreenManager.BlankTexture, box, Palette.Note * (0.25f * alpha));
        float across = MathF.Sqrt(box.Width * box.Width + box.Height * box.Height);
        spriteBatch.Draw(ScreenManager.BlankTexture, box.Center.ToVector2(), null, Palette.Ember * alpha, -MathF.Atan2(box.Height, box.Width),
            new Vector2(0.5f, 0.5f), new Vector2(across - 6f, 3f), SpriteEffects.None, 0f);
    }

    /// <summary>Draws each color row's swatch in the space its plate keeps before the value: the selected color, or an empty box with a line through it for as painted.</summary>
    private void DrawChips(SpriteBatch spriteBatch)
    {
        foreach ((MenuEntry row, Func<Color?> chip) in _chips)
        {
            if (!_rowAt.ContainsKey(row)) continue;
            Rectangle value = row.Plate.ValueArea;
            float fade = row.Plate.Opacity;
            var box = new Rectangle(value.Left + ChipLead, value.Center.Y - ChipSize.Y / 2 - 2, ChipSize.X, ChipSize.Y);
            spriteBatch.Draw(ScreenManager.BlankTexture, box, Palette.Shade * (0.7f * fade));
            var inside = new Rectangle(box.X + ChipFrame, box.Y + ChipFrame, box.Width - ChipFrame * 2, box.Height - ChipFrame * 2);
            DrawSwatch(spriteBatch, inside, chip(), fade);
        }
    }

    /// <summary>Escape works like BACK.</summary>
    protected override void OnCancel() => Back();

    /// <summary>For the proof run: types a name like a player would.</summary>
    /// <param name="name">The name.</param>
    internal void ProofType(string name)
    {
        _name.Clear().Append(name);
        Refresh();
    }

    /// <summary>For the proof run: sets a look and class as if picked row by row.</summary>
    /// <param name="look">The look.</param>
    /// <param name="classId">The class.</param>
    internal void ProofLook(CharacterLook look, ClassId classId)
    {
        _member.Look = look;
        SetClass(classId);
        ShowPage(_page);
    }

    /// <summary>For the proof run: sets the Soul-Bound's pronouns as if picked on their row.</summary>
    internal void ProofPronouns(Pronouns pronouns)
    {
        _member.Pronouns = pronouns;
        Refresh();
    }

    /// <summary>For the proof run: switches to a page's tab. Does nothing if the page has no tab.</summary>
    internal void ProofPage(int page)
    {
        if (ProofHasPage(page)) ShowPage(page);
    }

    /// <summary>For the proof run: whether a page has a tab on the strip.</summary>
    internal bool ProofHasPage(int page) => _tabPages.Contains(page);

    /// <summary>For the proof run: sets height and build as if stepped to on their rows, and selects the tab row whose grid shows.</summary>
    /// <param name="height">Height step.</param>
    /// <param name="build">Build step.</param>
    /// <param name="row">Row index on the tab, from the top.</param>
    internal void ProofShape(int height, int build, int row)
    {
        _member.Look.HeightStep = height;
        _member.Look.BuildStep = build;
        Refresh();
        SelectedEntry = _tabs.Count + row;
        if (_details.ContainsKey(MenuEntries[SelectedEntry])) _detailRow = MenuEntries[SelectedEntry];
    }

    /// <summary>For the tour: the preview plays a game clip by name (kneel, sit), held at its end, and a screenshot waits for it.</summary>
    internal void ProofClip(string name)
    {
        _action = PreviewAction.Standing;
        _actionClock = 0f;
        _preview.Release();
        _proofHold = (int)MathF.Ceiling(_preview.PlayClip(name) * 60f) + 20;
    }

    /// <summary>Frames left before a clip the tour asked for finishes.</summary>
    private int _proofHold;

    /// <summary>For the proof run: sets the preview to walking (1), attacking (2) or casting (3), as if F had been pressed enough times.</summary>
    internal void ProofPreview(int action)
    {
        _action = (PreviewAction)action;
        _actionClock = 0f;
    }

    /// <summary>For the proof run: BEGIN.</summary>
    internal void ProofBegin() => Confirm();

    // The tour (LegendQuestGame's --tour): picks every row and every option the way a player's keys
    // and clicks would, to look at each.

    /// <summary>For the tour: how many rows the tab is showing.</summary>
    internal int ProofRowCount => MenuEntries.Count - _tabs.Count - _buttons.Count;

    /// <summary>For the tour: a shown row's label (HAIR, BEARD), or null past the last.</summary>
    internal string ProofRowLabel(int row)
    {
        if (row < 0 || row >= ProofRowCount) return null;
        MenuEntry entry = MenuEntries[_tabs.Count + row];
        foreach ((MenuEntry candidate, string label, Func<string> _) in _rows)
            if (candidate == entry) return label;
        return null;
    }

    /// <summary>For the tour: a row's index on the tab by its label, or -1 if it isn't shown.</summary>
    internal int ProofFindRow(string label)
    {
        for (int row = 0; row < ProofRowCount; row++)
            if (ProofRowLabel(row) == label) return row;
        return -1;
    }

    /// <summary>For the tour: how many options a row's grid has, or -1 for a row with no grid.</summary>
    internal int ProofOptionCount(int row) =>
        row >= 0 && row < ProofRowCount && _details.TryGetValue(MenuEntries[_tabs.Count + row], out Detail detail) ? detail.Count : -1;

    /// <summary>For the tour: picks a grid item as if it were clicked.</summary>
    internal void ProofPick(int row, int index)
    {
        if (row < 0 || row >= ProofRowCount) return;
        SelectedEntry = _tabs.Count + row;
        MenuEntry entry = MenuEntries[SelectedEntry];
        if (!_details.TryGetValue(entry, out Detail detail)) return;
        _detailRow = entry;
        if (index == detail.Current()) return;
        detail.Pick(index);
        Refresh();
    }

    /// <summary>For the tour: steps a row left or right, as if by the arrow keys.</summary>
    internal void ProofAdjust(int row, int step)
    {
        if (row < 0 || row >= ProofRowCount) return;
        SelectedEntry = _tabs.Count + row;
        MenuEntry entry = MenuEntries[SelectedEntry];
        entry.OnAdjust(step);
        int now = MenuEntries.IndexOf(entry);
        if (now >= 0 && _details.ContainsKey(entry)) _detailRow = entry;
    }

    /// <summary>For the tour: RANDOM.</summary>
    internal void ProofRandom() => Randomise();

    /// <summary>For the tour: R, turning them to face the other way.</summary>
    internal void ProofTurn() => _preview.Facing = _preview.Facing == Direction.Right ? Direction.Left : Direction.Right;

    /// <summary>For the tour: whether the sprite for the current look is built and faded in, so a screenshot shows it.</summary>
    internal bool ProofSettled
    {
        get
        {
            if (_proofHold > 0) return false;
            if (!Painted) return true;
            Outfit outfit = PartCatalog.OutfitOf(_member);
            return outfit is null || (FigureOf(outfit) is ImportedFigure ready && ready == _shown && _fade >= 1f);
        }
    }

    /// <summary>Adds a row with a value between arrows, on a tab.</summary>
    private MenuEntry AddRow(int page, string label, Func<string> value)
    {
        var row = new MenuEntry(label, Palette.Torch, RowSize);
        row.Plate.Value = string.Empty;
        row.Plate.NameRoom = RowNameRoom;
        _pages[page].Add(row);
        _rows.Add((row, label, value));
        return row;
    }

    /// <summary>Adds a row that cycles through a list, wrapping around, shown always or only when `shown` says.</summary>
    private MenuEntry Adjustable(int page, string label, Func<int> get, Action<int> set, IReadOnlyList<string> names, Func<bool> shown = null)
    {
        MenuEntry row = AddRow(page, label, () => names[LookOptions.Wrap(get(), names.Count)]);
        row.Adjusted += step =>
        {
            set(LookOptions.Wrap(get() + step, names.Count));
            Refresh();
        };
        if (shown is not null) _shownWhen[row] = shown;
        return row;
    }

    /// <summary>Adds a swatch row: AS PAINTED, then each in the list, with the selected one drawn next to the name.</summary>
    private void Swatch(int page, string label, Func<int> get, Action<int> set, IReadOnlyList<Swatches.Swatch> list, Func<bool> shown)
    {
        var names = new string[list.Count + 1];
        for (int i = 0; i < names.Length; i++) names[i] = Swatches.NameOf(list, i);
        MenuEntry row = Adjustable(page, label, get, set, names, shown);
        row.Plate.ValueInset = ChipLead + ChipSize.X;
        _chips[row] = () => Swatches.Pick(list, get());
        _details[row] = new Detail(names.Length, get, set, ChipCell,
            (batch, box, index, alpha) => DrawSwatch(batch, box, Swatches.Pick(list, index), alpha), index => names[index]);
    }

    /// <summary>
    /// Adds a row that steps a number between two limits without wrapping, shown as a percent of the
    /// recipe's value (100% in the middle). Its grid is a notch per step, lit up to the current one.
    /// </summary>
    private void Slider(int page, string label, Func<int> get, Action<int> set, int least, int most, float perStep, Func<bool> shown)
    {
        string Name(int step) => ((int)MathF.Round((1f + perStep * step) * 100f)).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
        MenuEntry row = AddRow(page, label, () => Name(Math.Clamp(get(), least, most)));
        row.Adjusted += step =>
        {
            set(Math.Clamp(get() + step, least, most));
            Refresh();
        };
        _shownWhen[row] = shown;
        _details[row] = new Detail(most - least + 1, () => Math.Clamp(get(), least, most) - least, v => set(least + v), NotchCell,
            (batch, box, index, alpha) =>
            {
                int on = Math.Clamp(get(), least, most) - least, middle = -least;
                bool lit = index >= Math.Min(on, middle) && index <= Math.Max(on, middle);
                batch.Draw(ScreenManager.BlankTexture, box, (lit ? Palette.Torch * 0.75f : Palette.Note * 0.2f) * alpha);
                if (index == middle) batch.Draw(ScreenManager.BlankTexture, new Rectangle(box.Center.X - 1, box.Y, 2, box.Height), Palette.Bone * alpha);
            }, index => Name(least + index)) { OneLine = true };
    }

    /// <summary>Adds one of the bottom buttons, its label the same size as the tabs'.</summary>
    private void AddButton(string label, Color accent, Action picked)
    {
        var button = new MenuEntry(label, accent, ButtonSize);
        button.Plate.LabelScale = SmallLabel;
        button.Plate.LabelInset = ButtonSprite.RimInset;
        button.Selected += picked;
        _buttons.Add(button);
    }

    /// <summary>
    /// Shows one tab's currently visible rows down the panel, with the tabs above and buttons below.
    /// Other tabs' rows, and this tab's hidden rows, are left out.
    /// </summary>
    /// <param name="page">The tab.</param>
    /// <param name="keep">A row to keep selected when its change shows or hides others; otherwise the first row is selected.</param>
    private void ShowPage(int page, MenuEntry keep = null)
    {
        if (page != _page || _rowAt.Count == 0) _rowsClock = 0f;
        _page = page;
        _heroHairGrid?.Invoke();
        MenuEntries.Clear();
        _rowAt.Clear();
        foreach (MenuEntry tab in _tabs) MenuEntries.Add(tab);
        float y = _rowsTop;
        foreach (MenuEntry row in _pages[page])
        {
            if (!Shown(row)) continue;
            MenuEntries.Add(row);
            _rowAt[row] = new Vector2(OptionsPanel.Center.X, y + RowSize.Y / 2f);
            y += RowSize.Y + RowGap;
        }
        UpdateRows(0f);
        _rowsBottom = y - RowGap;
        foreach (MenuEntry button in _buttons) MenuEntries.Add(button);

        _tabStrip.Open = _tabPages.IndexOf(page);
        int kept = keep is null ? -1 : MenuEntries.IndexOf(keep);
        SelectedEntry = kept >= 0 ? kept : _tabs.Count;

        // The grid starts as the selected row's, or the first one on the tab that has one.
        _detailRow = null;
        foreach (MenuEntry entry in MenuEntries)
        {
            if (!_details.ContainsKey(entry)) continue;
            if (_detailRow is null || entry == keep) _detailRow = entry;
        }
    }

    /// <summary>Whether they have a painted face, so the painted sprite's rows are shown.</summary>
    private bool Painted => _member.Look.Portrait is string face && PartCatalog.Has(face);

    /// <summary>The names from a list of options.</summary>
    private static IReadOnlyList<string> Names(IReadOnlyList<LookOptions.Option> options)
    {
        var names = new string[options.Count];
        for (int i = 0; i < names.Length; i++) names[i] = options[i].Name;
        return names;
    }

    /// <summary>The lineages for their race.</summary>
    private IReadOnlyList<string> Lineages() => LookOptions.Lineages(_member.Look.Ancestry);

    /// <summary>The class a step away from another, wrapping around. Only the eight base classes, since advanced ones are learned in the story.</summary>
    private static ClassId Step(ClassId from, int step)
    {
        ClassId[] all = Enum.GetValues<ClassId>()[..ClassCatalog.BaseClasses];
        return all[LookOptions.Wrap(Array.IndexOf(all, from) + step, all.Length)];
    }

    /// <summary>Sets their class along with its recommended scores.</summary>
    private void SetClass(ClassId id)
    {
        _member.Class = id;
        _member.Scores = ClassCatalog.Get(id).Recommended;
        _member.PutOn(Origins.KitFor(_member.Id, id));
        _member.Hp = _member.MaxHp;
        Refresh();
    }

    /// <summary>RANDOM: a new random look, including a painted face if there are any, with about half the colors left as painted and the rest from the swatches. Name and class stay.</summary>
    private void Randomise()
    {
        CharacterLook look = LookOptions.Random(_random);
        IReadOnlyList<string> faces = PlayerPortraits.HeroFaces;
        if (faces.Count > 0) look.Portrait = faces[_random.Next(faces.Count)];
        int Maybe(int count) => _random.Next(2) == 0 ? 0 : _random.Next(1, count + 1);
        look.HairStyle = PeopleArt.Hairstyles[_random.Next(PeopleArt.Hairstyles.Length)];
        // A few random extras now and then. Race ears and horns are left for the player to pick.
        look.Extras = new Dictionary<string, string>();
        bool man = look.Portrait is string face && face.StartsWith("face-m", StringComparison.Ordinal);
        foreach ((string kind, _, _, _, _, bool manOnly) in PartCatalog.ExtraKinds)
        {
            IReadOnlyList<string> extras = PartCatalog.PlayerExtras(kind);
            double chance = kind switch { "beard" => 0.45, "earrings" => 0.3, "face" => 0.12, "piercings" => 0.08, "marks" => 0.15, _ => 0.0 };
            look.Extras[kind] = extras.Count > 0 && (man || !manOnly) && _random.NextDouble() < chance ? extras[_random.Next(extras.Count)] : string.Empty;
        }
        look.HairTint = Maybe(Swatches.Hair.Count);
        look.EyeTint = Maybe(Swatches.Eyes.Count);
        look.BaseTint = Maybe(Swatches.Cloth.Count);
        look.TrimTint = Maybe(Swatches.Cloth.Count);
        look.HeightStep = _random.Next(CharacterLook.ShortestStep, CharacterLook.TallestStep + 1);
        look.BuildStep = _random.Next(CharacterLook.SlightestStep, CharacterLook.BroadestStep / 2 + 1);
        _member.Look = look;
        Refresh();
        ShowPage(_page, keep: MenuEntries.Count > 0 ? MenuEntries[Math.Min(SelectedEntry, MenuEntries.Count - 1)] : null);
    }

    /// <summary>Their face's place on the FACE row: the six men's, then the six women's.</summary>
    private int PortraitIndex()
    {
        string onBase = PeopleArt.BaseOf(_member);
        string hero = PlayerPortraits.HeroPortraitOf(_member.Look.Portrait, onBase);
        int n = int.Parse(hero[(hero.LastIndexOf('-') + 1)..], System.Globalization.CultureInfo.InvariantCulture);
        return (onBase == "female" ? PlayerPortraits.HeroPortraitsPerBase : 0) + n - 1;
    }

    /// <summary>FACE row names: MAN 1 to 6, then WOMAN 1 to 6. The HAIR row names the hairstyle.</summary>
    private static IReadOnlyList<string> PortraitNames()
    {
        var names = new List<string>();
        int men = 0, women = 0;
        foreach (string face in PlayerPortraits.HeroFaces)
            names.Add(face[5] == 'm' ? "MAN " + ++men : "WOMAN " + ++women);
        return names;
    }

    private static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i] == value) return i;
        return -1;
    }

    /// <summary>Starts typing the name.</summary>
    private void StartTyping()
    {
        _typing = true;
        _hintBar.Hush();
        Refresh();
    }

    /// <summary>Stops typing and cleans up the name.</summary>
    private void StopTyping()
    {
        _typing = false;
        string tidy = _name.ToString().Trim();
        _name.Clear().Append(tidy);
        Refresh();
    }

    /// <summary>Handles a typed character while editing the name. Backspace deletes one.</summary>
    private void OnTextInput(object sender, TextInputEventArgs e)
    {
        if (!_typing) return;

        if (e.Key == Keys.Back)
        {
            if (_name.Length > 0) _name.Length--;
        }
        else if (_name.Length < NameLength && (char.IsLetter(e.Character) || e.Character is ' ' or '-' or '\''))
        {
            _name.Append(e.Character);
        }
        Refresh();
    }

    /// <summary>The typed name. You start with the default if nothing is typed; the Soul-Bound starts empty.</summary>
    private string Typed() => _name.Length > 0 || _typing || _soulBound ? _name.ToString() : DefaultName;

    /// <summary>BACK: for you, returns to the title without saving; for the Soul-Bound, goes back to you.</summary>
    private void Back()
    {
        Audio.Play(Sfx.MenuBack);
        ExitScreen();
        if (_soulBound) ScreenManager.AddScreen(new CharacterCreationScreen(_slot, _game, soulBound: false));
    }

    /// <summary>BEGIN: names them, plays this pass's narrator scene, then goes to the next pass or the voyage.</summary>
    private void Confirm()
    {
        string name = Typed().Trim();
        if (_soulBound && name.Length == 0)
        {
            _hintBar.Say(NeedsNameNote, Palette.Ember, ErrorSeconds);
            Audio.Play(Sfx.MenuBack);
            return;
        }
        _member.Name = name.Length > 0 ? name : DefaultName;
        _busy = true;

        DialogueScript scene = _soulBound ? StoryPrologueAct1.P_03 : StoryPrologueAct1.P_02;
        var talk = new DialogueScreen(scene, _game, NoFace, _random);
        talk.Finished += _ =>
        {
            _busy = false;
            if (_soulBound)
            {
                SetSail();
                return;
            }
            ExitScreen();
            ScreenManager.AddScreen(new CharacterCreationScreen(_slot, _game, soulBound: true));
        };
        ScreenManager.AddScreen(talk);
    }

    /// <summary>Saves the new game to its slot and goes to the ship. If the slot can't be written, it says so and stays.</summary>
    private void SetSail()
    {
        if (!SaveSystem.Write(_slot, _game))
        {
            _hintBar.Say("COULD NOT WRITE THE SLOT. " + SaveSystem.LastError, Palette.Ember, ErrorSeconds);
            return;
        }

        LoadingScreen.Load(ScreenManager, ZoneCatalog.Get(_game.ZoneId).Name.ToUpperInvariant(), new ExploreScreen(_game));
    }

    /// <summary>Speaker lookup before the ship: the narrator with no face, and cast members by name only (Corra on the pier), since there are no sprites to take faces from yet.</summary>
    private static (string Name, Texture2D Sheet, ImportedFigure Art) NoFace(string id) => (Cast.Get(id)?.Name ?? string.Empty, null, null);

    /// <summary>Rebakes the sprite and updates every row's value text.</summary>
    private void Refresh()
    {
        foreach ((MenuEntry row, string _, Func<string> value) in _rows) row.Plate.Value = value();

        if (ScreenManager is null || _font is null) return;
        _sheet?.Dispose();
        _sheet = _paperdoll.Compose(ScreenManager.GraphicsDevice, _member.Look, Paperdoll.GearOf(_member));
    }

    /// <summary>Lays out the tab strip under the heading, where each tab's rows start below it, and the buttons along the bottom above the hint bar.</summary>
    private void LayOut()
    {
        float tabsTop = OptionsPanel.Top + Ui.Padding + FormLayout.HeadHeight(_font, null) + Ui.Section;
        _tabStrip.LayOut(OptionsPanel.Center.X, tabsTop);
        _rowsTop = tabsTop + TabStrip.Height + Ui.Gap;

        float width = _buttons.Count * ButtonSize.X + (_buttons.Count - 1) * ButtonGap;
        float left = OptionsPanel.Center.X - width / 2f;
        foreach (MenuEntry button in _buttons)
        {
            button.Plate.Center = new Vector2(left + ButtonSize.X / 2f, ButtonsY);
            left += ButtonSize.X + ButtonGap;
        }
    }

    /// <summary>Y where a tab's rows start, under the tab strip.</summary>
    private float _rowsTop;

    /// <summary>Draws the full-length paperdoll walking in place and turning, for characters with no painted body (DrawPreview handles those that have one).</summary>
    private void DrawFigure(SpriteBatch spriteBatch, float alpha)
    {
        if (_sheet is null) return;

        Direction facing = Turning[(int)(_clock / TurnSeconds) % Turning.Length];
        int frame = 1 + (int)(_clock / StepSeconds) % 4;
        var source = new Rectangle(frame * 32, (int)facing * 48, 32, 48);
        spriteBatch.Draw(_sheet, FigureFeet, source, Color.White * alpha, 0f, new Vector2(16f, 46f), FigureScale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws a large close-up of their head under the name card on the LOOK and EXTRAS tabs, since a stud
    /// or scar is only a few pixels on the sprite. Smooth sampled, since it's the sprite's own image drawn larger.
    /// </summary>
    private void DrawCloseUp(SpriteBatch spriteBatch, float alpha)
    {
        if (_page is not (1 or 2) || !ShowsPainted || _shown is null) return;
        int top = (int)(NameCard.Bottom + ScoresBelow + (_detailFont.LineSpacing + 6f) * (_soulBound ? 2 : 1) + CloseUpBelow);
        var well = new Rectangle(NameCard.Left, top, CloseUpSize, CloseUpSize);
        spriteBatch.Draw(ScreenManager.BlankTexture, well, Palette.Enamel * alpha);
        Frame(spriteBatch, well, 2, Palette.Trim * alpha);
        var inside = new Rectangle(well.X + 4, well.Y + 4, well.Width - 8, well.Height - 8);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        spriteBatch.Draw(_shown.Portrait(inside.Size), inside, Color.White * alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
    }

    /// <summary>Draws their face in the card's well: the painted one from their sprite, or the paperdoll's scaled up.</summary>
    private void DrawBust(SpriteBatch spriteBatch, float alpha)
    {
        spriteBatch.Draw(ScreenManager.BlankTexture, PortraitWell, Palette.EnamelDeep * (0.5f * alpha));
        Frame(spriteBatch, PortraitWell, 2, Palette.Trim * alpha);
        var inside = new Rectangle(PortraitWell.X + 4, PortraitWell.Y + 4, PortraitWell.Width - 8, PortraitWell.Height - 8);
        if (ShowsPainted)
        {
            if (_shown is not null) spriteBatch.Draw(_shown.Portrait(inside.Size), inside, Color.White * alpha);
            return;
        }
        if (_sheet is null) return;
        var size = new Vector2(Bust.Width * BustScale, Bust.Height * BustScale);
        spriteBatch.Draw(_sheet, inside.Center.ToVector2() - size / 2f, Bust, Color.White * alpha, 0f, Vector2.Zero, BustScale, SpriteEffects.None, 0f);
    }

    /// <summary>Their race, class and HP, under their name.</summary>
    private string Summary() =>
        _member.Look.Ancestry.ToString().ToUpperInvariant() + "  ·  " + ClassCatalog.Get(_member.Class).Name.ToUpperInvariant() + "  ·  " + _member.MaxHp + " HP";

    /// <summary>A description of the selected row, if it's the race or class row.</summary>
    private string About()
    {
        MenuEntry selected = SelectedEntry < MenuEntries.Count ? MenuEntries[SelectedEntry] : null;
        if (selected == _peopleRow) return LookOptions.Peoples[(int)_member.Look.Ancestry];
        if (selected == _classRow) return ClassCatalog.Get(_member.Class).Role;
        return string.Empty;
    }

    /// <summary>Their six ability scores, shown under them.</summary>
    private string Scores()
    {
        AbilityScores s = _member.Scores;
        return $"STR {s.Strength}  DEX {s.Dexterity}  CON {s.Constitution}  INT {s.Intelligence}  WIS {s.Wisdom}  CHA {s.Charisma}";
    }
}
