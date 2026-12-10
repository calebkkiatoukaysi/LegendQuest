using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Components;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Inventory and character sheet popup over the map. Party portraits on the left, the selected member
/// large in the middle (turning in place in their gear, with their nine slots around them), and on the
/// right either the party's bag, gold and key items, or their character sheet.
/// </summary>
/// <remarks>
/// Clicking (or Enter on) a bag item equips it on the selected member in its slot, and whatever was there
/// goes back in the bag. Clicking a slot unequips it, or for an empty slot finds something in the bag for
/// it. Potions are drunk the same way. The rules are Wardrobe's, and the tooltip text comes from
/// ItemReadout and GearComparison. The sprite is rebaked from the paperdoll as soon as anything changes,
/// and Changed tells the map so the party sprites match. Campers can be viewed but not changed, since
/// their gear is at the Flagon with them. Arrow keys move between slots, bag and key items by screen
/// position, Q and E change the selected member (their caps sit either side of the name), Tab changes
/// the page (its cap sits beside the tab strip), and I or C on its own page closes it, matching how it
/// was opened. The page's footer has the hint bar, where a line about what just happened shows for a
/// few seconds. A new page fades in over the last.
/// </remarks>
public class InventoryScreen : GameScreen
{
    /// <summary>The two panels, side by side right of the portrait rail and as tall as the canvas allows: the selected member, and the page with the bag or sheet.</summary>
    private static readonly Rectangle MemberPanel = new(136, Ui.FullTop, 620, Ui.FullHeight);
    private static readonly Rectangle PagePanel = new(MemberPanel.Right + Ui.Gap, Ui.FullTop, LegendQuestGame.ScreenWidth - Ui.Margin - MemberPanel.Right - Ui.Gap, Ui.FullHeight);

    /// <summary>Slot layout around the sprite: column inset from the panel sides, first row Y, row gap, and the Y of the feet slot below them.</summary>
    private const int SlotInset = Ui.Padding + Ui.Hair;
    private const int SlotsTop = 170;
    private const int SlotGap = 28;
    private const int FeetSlotTop = 568;

    /// <summary>Slots in the left and right columns, top to bottom, with the feet slot below. The main hand is on the left, the side it's on when they face you.</summary>
    private static readonly EquipmentSlot[] LeftColumn = { EquipmentSlot.Head, EquipmentSlot.Cloak, EquipmentSlot.Body, EquipmentSlot.MainHand };
    private static readonly EquipmentSlot[] RightColumn = { EquipmentSlot.Amulet, EquipmentSlot.Ring, EquipmentSlot.Hands, EquipmentSlot.OffHand };

    /// <summary>The full-length sprite: scale over art pixels, feet Y in the panel, feet position (centered between the slots), and the shadow.</summary>
    private const float FigureScale = 7f;
    private const float FeetTop = 538f;
    private static readonly Vector2 FigureFeet = new(MemberPanel.Center.X, MemberPanel.Top + FeetTop);
    private static readonly Point ShadowSize = new(140, 30);
    private static readonly Color ShadowColor = Palette.Shade * 0.45f;

    /// <summary>Paperdoll frame size and the feet point in it, in art pixels. Must match the paperdoll sheets (spec 6.5).</summary>
    private const int FrameWidth = 32;
    private const int FrameHeight = 48;
    private static readonly Vector2 FeetAnchor = new(16f, 46f);

    /// <summary>Paperdoll columns: the four walk frames, and the swing's wind-up and strike.</summary>
    private const int FirstStep = 1;
    private const int Steps = 4;
    private const int WindUpColumn = 5;
    private const int StrikeColumn = 6;

    /// <summary>How long they face each direction before turning, and the length of a step.</summary>
    private const float TurnSeconds = 2.2f;
    private const float StepSeconds = 0.16f;

    /// <summary>Turn order: down, right, up, left, so it looks like turning in place.</summary>
    private static readonly Direction[] Turning = { Direction.Down, Direction.Right, Direction.Up, Direction.Left };

    /// <summary>Change feedback: swing duration for a new weapon (wind-up first half, strike second), and the gold glow behind them.</summary>
    private const float SwingSeconds = 0.5f;

    /// <summary>Painted sprite settings: standard adult height, and lean back and through a swing (radians).</summary>
    private const int PaintedHeight = 330;

    /// <summary>Screen pixels per art pixel for the sprite in the pixel look: a bit smaller than the painted one, rounded to a whole number.</summary>
    private const int PixelZoom = 3;

    /// <summary>Screen pixels per texel for a ChatGPT sprite cut at two texels to an art pixel (PeopleArt.Density): the old sheets used PixelZoom.</summary>
    private const int PeopleZoom = 2;

    /// <summary>A ChatGPT sprite's wind-up and strike frames (moves are 0 to 7, fight 8 to 15).</summary>
    private const int PeopleWindUp = 9, PeopleStrike = 10;
    private const float PaintedSwingLean = 0.08f;
    private const float GlowSeconds = 0.8f;
    private static readonly Point GlowSize = new(300, 380);
    private static readonly Color GlowColour = new Color(240, 200, 104) * 0.4f;

    /// <summary>The HP, AC and speed tiles below them: Y in the panel, count, and gap.</summary>
    private const int TilesTop = 668;
    private const int TileCount = 3;
    private const int TileGap = Ui.Tight;

    /// <summary>Bag grid: columns, visible rows, and top Y on the page, under the tab strip. The character sheet starts there too.</summary>
    private const int GridColumns = 9;
    private const int GridRows = 5;
    private const int GridTop = Ui.Padding + TabStrip.Height + Ui.Gap;

    /// <summary>Gold and key items below the bag: the gold row's Y on the page, and the key items' two columns.</summary>
    private const int GoldTop = GridTop + GridRows * (ItemIcons.Size + Ui.Hair) + Ui.Gap;
    private const int KeyColumns = 2;
    private const int KeyWidth = 340;

    private const string BagTab = "THE BAG";
    private const string SheetTab = "CHARACTER";
    private const string KeyItemsHeading = "KEY ITEMS";
    private const string NoKeyItems = "Nothing yet.";

    private static readonly KeyHint[] BagHints = { new("USE", "ENTER"), new("CLOSE", "I", "ESC") };
    private static readonly KeyHint[] SheetHints = { new("SKILLS", KeyCaps.Left, KeyCaps.Right, KeyCaps.Up, KeyCaps.Down), new("CLASSES", "K"), new("CLOSE", "C", "ESC") };

    /// <summary>The keys that change who's shown, drawn either side of their name.</summary>
    private static readonly string[] PreviousKey = { "Q" };
    private static readonly string[] NextKey = { "E" };

    private const string PutOn = "CLICK  ·  PUT IT ON";
    private const string Drink = "CLICK  ·  DRINK IT";
    private const string TakeOff = "CLICK  ·  TAKE IT OFF";
    private const string Find = "CLICK  ·  FIND SOMETHING FOR IT";
    private const string NothingWorn = "Nothing worn here.";
    private const string NothingFits = "Nothing in the bag goes there.";

    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.Escape }, true);
    private readonly InputAction _bagKey = new(Array.Empty<Buttons>(), new[] { Keys.I }, true);
    private readonly InputAction _sheetKey = new(Array.Empty<Buttons>(), new[] { Keys.C }, true);
    private readonly InputAction _switchPage = new(new[] { Buttons.Y }, new[] { Keys.Tab }, true);
    private readonly InputAction _classesKey = new(Array.Empty<Buttons>(), new[] { Keys.K }, true);
    private readonly InputAction _previousMember = new(new[] { Buttons.LeftShoulder }, new[] { Keys.Q }, true);
    private readonly InputAction _nextMember = new(new[] { Buttons.RightShoulder }, new[] { Keys.E }, true);
    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _left = new(new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft }, new[] { Keys.Left, Keys.A }, true);
    private readonly InputAction _right = new(new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight }, new[] { Keys.Right, Keys.D }, true);
    private readonly InputAction _act = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space }, true);
    private readonly InputAction[] _pickMember =
    {
        new(Array.Empty<Buttons>(), new[] { Keys.F1 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F2 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F3 }, true),
        new(Array.Empty<Buttons>(), new[] { Keys.F4 }, true),
    };

    private readonly SaveData _game;
    private readonly List<PartyMember> _members = new();
    private readonly int _partyCount;
    private readonly List<Texture2D> _sheets = new();

    /// <summary>Each member's imported sprite as rooms and fights draw it, for their portrait card (the HUD portrait, not the old paperdoll one), or null.</summary>
    private readonly List<ImportedFigure> _faces = new();
    private readonly Dictionary<EquipmentSlot, Rectangle> _slots = new();
    private readonly List<Rectangle> _tiles = new();
    private readonly ItemGrid _grid = new(new Point(PagePanel.Center.X - ItemGrid.WidthOf(GridColumns) / 2, PagePanel.Top + GridTop), GridColumns, GridRows, 0);
    private readonly FormPanel _panel = new();
    private readonly Paperdoll _paperdoll = new();
    private readonly ItemIcons _icons = new();
    private readonly ItemTooltip _tooltip = new();
    private readonly PortraitRail _rail = new();
    private readonly StatTiles _statTiles = new();
    private readonly CharacterSheet _sheet = new();
    private readonly TutorialPanel _tutorialPanel = new();
    private readonly HintBar _hintBar = new();
    private readonly KeyCaps _keys = new();
    private readonly TabStrip _tabs = new(new[] { BagTab, SheetTab }, after: new[] { "TAB" });
    private readonly Random _random = new();

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private Texture2D _glow;
    private Tutorials _tutorials;

    /// <summary>The bag as displayed, sorted, and the key item ids.</summary>
    private List<ItemStack> _bag = new();
    private List<string> _keyItems = new();

    private InventoryPage _page;
    private int _selected;
    private int _hoveredCard = -1;

    /// <summary>How far the fade from the last page to this one has got, 0 to 1.</summary>
    private float _switched = 1f;

    /// <summary>Keyboard focus (a slot, a bag slot or a key item), whether its tooltip is showing, what the tooltip was built for (so it's only rebuilt when that changes), and where it goes, or null.</summary>
    private InventorySpot _spot = InventorySpot.Bag;
    private EquipmentSlot _slot = EquipmentSlot.MainHand;
    private int _index;
    private bool _showTip;
    private (InventorySpot Spot, EquipmentSlot Slot, int Index, int Member, int Version)? _tipFor;
    private Rectangle? _tipBeside;

    /// <summary>Bumped on every change, so stale tooltips get rebuilt.</summary>
    private int _version;

    /// <summary>The turning timer, and what's left of the swing and glow after a change.</summary>
    private float _turnClock;

    /// <summary>The last built painted sprite, drawn until the one for the current gear is ready.</summary>
    private PartCatalog.Standing _standing;
    private float _swingClock;
    private float _glowClock;

    /// <summary>Raised when anyone's gear or HP changes, so the map can redress them.</summary>
    public event Action Changed;

    /// <summary>Sets up the inventory for a game, on the character you're controlling.</summary>
    /// <param name="game">The game: party, camp, bag, gold and key items.</param>
    /// <param name="page">The starting page: the bag for I, the sheet for C.</param>
    public InventoryScreen(SaveData game, InventoryPage page)
    {
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        _game = game;
        _page = page;
        _tabs.Open = (int)page;
        _tabs.Picked += tab => ShowPage((InventoryPage)tab);
        _members.AddRange(game.Party);
        _members.AddRange(game.Camp);
        _partyCount = game.Party.Count;
        _selected = game.Leader;
    }

    /// <summary>The selected member.</summary>
    private PartyMember Member => _members[_selected];

    /// <summary>Whether the selected member is at camp, so their gear can be viewed but not changed.</summary>
    private bool AtCamp => _selected >= _partyCount;

    /// <summary>Loads everything, bakes every sprite, lays it out, and queues the equip and potion tips.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        Texture2D pixel = ScreenManager.BlankTexture;

        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _paperdoll.LoadContent(_content);
        _icons.LoadContent(_content);
        _tooltip.LoadContent(_content, pixel);
        _rail.LoadContent(_content, pixel);
        _statTiles.LoadContent(_content);
        _sheet.LoadContent(_content, ScreenManager.GraphicsDevice);
        _tutorialPanel.LoadContent(_content, pixel);
        _hintBar.LoadContent(_content);
        _keys.LoadContent(_content);
        _tabs.LoadContent(_content, pixel);
        _grid.LoadContent(pixel);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _glow = _content.Load<Texture2D>("glow");

        foreach (PartyMember member in _members)
        {
            _sheets.Add(Bake(member));
            _faces.Add(ImportedArt.For(member));
        }
        LayOut();
        Refill();
        _sheet.Show(Member, SheetArea());

        _tutorials = new Tutorials(_game, _audio.Settings);
        _tutorials.Complete(TutorialCatalog.InventoryOpen);
        _tutorials.Show(TutorialCatalog.InventoryEquip);
        if (_game.Bag.Count(ItemCatalog.HealingPotion) > 0) _tutorials.Show(TutorialCatalog.InventoryPotion);

        _audio.Play(Sfx.MenuConfirm);
    }

    /// <summary>Releases the baked sheets and unloads everything else.</summary>
    public override void Unload()
    {
        foreach (Texture2D sheet in _sheets) sheet.Dispose();
        _content?.Unload();
    }

    /// <summary>Tip card first, then closing, pages, member selection, the mouse and the keys.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_tutorialPanel.HandleInput(input, _tutorials)) return;

        if (_close.Occurred(input) || _bagKey.Occurred(input) && _page == InventoryPage.Bag || _sheetKey.Occurred(input) && _page == InventoryPage.Character)
        {
            _audio.Play(Sfx.MenuBack);
            ExitScreen();
            return;
        }

        if (_classesKey.Occurred(input) && _page == InventoryPage.Character)
        {
            if (_selected >= _partyCount)
            {
                Refuse(AtCampLine(Member));
                return;
            }
            var classes = new ClassTrainerScreen(_game, null, _selected);
            PartyMember picked = Member;
            classes.Changed += () => AfterChange(picked, true);
            ScreenManager.AddScreen(classes);
            return;
        }

        if (_bagKey.Occurred(input) || _sheetKey.Occurred(input) || _switchPage.Occurred(input))
        {
            ShowPage(_page == InventoryPage.Bag ? InventoryPage.Character : InventoryPage.Bag);
            return;
        }

        if (_previousMember.Occurred(input)) Pick((_selected + _members.Count - 1) % _members.Count);
        if (_nextMember.Occurred(input)) Pick((_selected + 1) % _members.Count);
        for (int i = 0; i < _pickMember.Length && i < _partyCount; i++)
            if (_pickMember[i].Occurred(input)) Pick(i);

        if (HandleMouse(gameTime, input)) return;
        HandleKeys(input);
    }

    /// <summary>Turns the sprite, runs the swing, glow and bottom line timers, positions the tooltip, and updates the tip card.</summary>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has input focus.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _turnClock += seconds;
        _swingClock = MathF.Max(0f, _swingClock - seconds);
        _glowClock = MathF.Max(0f, _glowClock - seconds);
        _switched = MathF.Min(1f, _switched + seconds / Ui.SwitchSeconds);
        _hintBar.Update(seconds);
        _tipBeside = PlaceTip();
        _tutorialPanel.Update(gameTime, _tutorials, IsActive);
    }

    /// <summary>Draws the veil and panels, portraits, slots, tab strip and page, the sprite with its shadow and glow, all text and hints, then the tooltip and tip card on top. While the page changes, the last one fades out under the new one.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        float coming = alpha * Ui.EaseOut(_switched), going = alpha - coming;
        InventoryPage other = _page == InventoryPage.Bag ? InventoryPage.Character : InventoryPage.Bag;
        KeyHint[] hints = _page == InventoryPage.Bag ? BagHints : SheetHints;
        Vector2 footer = HintBar.FooterOf(PagePanel);
        Matrix rise = Rise;

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
        _panel.DrawVeil(spriteBatch, alpha, Ui.FullVeil);
        _panel.Draw(spriteBatch, MemberPanel, alpha);
        _panel.Draw(spriteBatch, PagePanel, alpha);
        _rail.DrawCards(spriteBatch, _members, _sheets, _partyCount, _selected, _hoveredCard, alpha, _faces);
        DrawSlots(spriteBatch, alpha);
        foreach (Rectangle tile in _tiles) _statTiles.DrawTile(spriteBatch, tile, alpha);
        _tabs.Opacity = alpha;
        _tabs.DrawPlates(gameTime, spriteBatch);
        if (going > 0f) DrawPagePlates(spriteBatch, other, going);
        DrawPagePlates(spriteBatch, _page, coming);
        if (_members.Count > 1)
        {
            _keys.DrawCaps(spriteBatch, PreviousKey, PreviousKeyAt(), alpha);
            _keys.DrawCaps(spriteBatch, NextKey, NextKeyAt(), alpha);
        }
        _hintBar.DrawCaps(spriteBatch, hints, footer, alpha);
        spriteBatch.End();

        // The shadow is the glow texture squashed flat, and the change glow is the same texture drawn
        // additively, so both need smoothing.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
        spriteBatch.Draw(_glow, new Rectangle((int)FigureFeet.X - ShadowSize.X / 2, (int)FigureFeet.Y - ShadowSize.Y / 2, ShadowSize.X, ShadowSize.Y),
            ShadowColor * alpha);
        spriteBatch.End();

        if (_glowClock > 0f)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, Blends.PremultipliedAdditive, SamplerState.LinearClamp, transformMatrix: rise);
            var glow = new Rectangle((int)FigureFeet.X - GlowSize.X / 2, (int)FigureFeet.Y - GlowSize.Y + ShadowSize.Y, GlowSize.X, GlowSize.Y);
            spriteBatch.Draw(_glow, glow, GlowColour * (alpha * _glowClock / GlowSeconds));
            spriteBatch.End();
        }

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
        DrawFigure(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
        DrawHeader(spriteBatch, alpha);
        DrawTileWords(spriteBatch, alpha);
        _tabs.DrawLabels(spriteBatch);
        if (going > 0f) DrawPageWords(spriteBatch, other, going);
        DrawPageWords(spriteBatch, _page, coming);
        _rail.DrawWords(spriteBatch, _members.Count, _partyCount, alpha);
        if (_members.Count > 1)
        {
            _keys.DrawLetters(spriteBatch, PreviousKey, PreviousKeyAt(), alpha);
            _keys.DrawLetters(spriteBatch, NextKey, NextKeyAt(), alpha);
        }
        _hintBar.DrawWords(spriteBatch, hints, footer, alpha, width: PagePanel.Width - Ui.Padding * 2);
        spriteBatch.End();

        if (_tipBeside is Rectangle beside)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
            _tooltip.DrawCard(spriteBatch, beside, alpha);
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
            _tooltip.DrawWords(spriteBatch, beside, alpha);
            spriteBatch.End();
        }

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp);
        _tutorialPanel.DrawCard(spriteBatch, alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _tutorialPanel.DrawWords(spriteBatch, alpha);
        spriteBatch.End();
    }

    /// <summary>Mouse handling: member portraits, page tabs, bag scrolling, abilities on the sheet, and hovering or clicking slots, bag items or key items.</summary>
    /// <returns>True if it did something that ends this frame's input.</returns>
    private bool HandleMouse(GameTime gameTime, InputState input)
    {
        Point mouse = input.MousePosition;
        _hoveredCard = PortraitRail.CardAt(mouse, _members.Count, _partyCount);

        if (input.IsNewLeftClick && _hoveredCard >= 0)
        {
            Pick(_hoveredCard);
            return true;
        }

        // The tab strip raises Picked on a click, which changes the page.
        InventoryPage was = _page;
        _tabs.Update(gameTime, input);
        if (_page != was) return true;

        if (_page == InventoryPage.Bag && input.WheelTurn != 0 && _grid.Bounds.Contains(mouse)) _grid.ScrollBy(-input.WheelTurn);
        if (_page == InventoryPage.Character && input.MouseMoved && _sheet.PickAt(mouse)) _audio.Play(Sfx.MenuMove);

        if (!input.MouseMoved && !input.IsNewLeftClick) return false;

        if (SpotAt(mouse) is not { } found)
        {
            if (input.MouseMoved) _showTip = false;
            return false;
        }

        if (found.Spot != _spot || found.Slot != _slot || found.Index != _index) _audio.Play(Sfx.MenuMove);
        _spot = found.Spot;
        _slot = found.Slot;
        _index = found.Index;
        _showTip = true;

        if (!input.IsNewLeftClick) return false;
        Act();
        return true;
    }

    /// <summary>Keyboard handling: around the skills on the sheet; around the slots, bag and key items on the bag page, with Enter to use the focused one.</summary>
    private void HandleKeys(InputState input)
    {
        int across = (_right.Occurred(input) ? 1 : 0) - (_left.Occurred(input) ? 1 : 0);
        int down = (_down.Occurred(input) ? 1 : 0) - (_up.Occurred(input) ? 1 : 0);

        if (_page == InventoryPage.Character)
        {
            if ((across != 0 || down != 0) && _sheet.Move(across, across == 0 ? down : 0)) _audio.Play(Sfx.MenuMove);
            return;
        }

        if ((across != 0 || down != 0) && Move(across, across == 0 ? down : 0))
        {
            _showTip = true;
            _audio.Play(Sfx.MenuMove);
        }

        if (!_act.Occurred(input)) return;
        _showTip = true;
        Act();
    }

    /// <summary>Moves keyboard focus one step, by screen position.</summary>
    /// <param name="across">-1 left, 1 right, or 0.</param>
    /// <param name="down">-1 up, 1 down, or 0. Only one is ever set.</param>
    /// <returns>True if focus moved.</returns>
    private bool Move(int across, int down) => _spot switch
    {
        InventorySpot.Slot => MoveFromSlot(across, down),
        InventorySpot.Bag => MoveFromBag(across, down),
        _ => MoveFromKey(across, down),
    };

    /// <summary>Moving from a slot: up and down a column, across between columns, down from the hands to the feet, and right from the right column into the bag.</summary>
    private bool MoveFromSlot(int across, int down)
    {
        if (_slot == EquipmentSlot.Feet)
        {
            if (down < 0 || across < 0) return FocusSlot(EquipmentSlot.MainHand);
            return across > 0 && FocusSlot(EquipmentSlot.OffHand);
        }

        bool onLeft = Array.IndexOf(LeftColumn, _slot) >= 0;
        EquipmentSlot[] column = onLeft ? LeftColumn : RightColumn;
        int row = Array.IndexOf(column, _slot);

        if (down != 0)
        {
            int next = row + down;
            if (next >= column.Length) return FocusSlot(EquipmentSlot.Feet);
            return next >= 0 && FocusSlot(column[next]);
        }

        if (onLeft) return across > 0 && FocusSlot(RightColumn[row]);
        if (across < 0) return FocusSlot(LeftColumn[row]);
        return FocusBag(_grid.EnterFrom(_slots[_slot].Center.Y, fromLeft: true));
    }

    /// <summary>Moving in the bag: a step in the grid, out the left edge to the level slot, and off the bottom to the key items.</summary>
    private bool MoveFromBag(int across, int down)
    {
        int next = _grid.Step(_index, across, down);
        if (next >= 0) return FocusBag(next);
        if (across < 0) return FocusSlot(SlotBeside(_grid.CellAt(_index).Center.Y));
        if (down > 0 && KeysShown() > 0) return FocusKey(_index % GridColumns < GridColumns / 2 ? 0 : Math.Min(1, KeysShown() - 1));
        return false;
    }

    /// <summary>Moving in the key items: across and down their two columns, up into the bag, and left to the slots.</summary>
    private bool MoveFromKey(int across, int down)
    {
        int column = _index % KeyColumns;
        if (across < 0) return column == 0 ? FocusSlot(SlotBeside(KeyRect(_index).Center.Y)) : FocusKey(_index - 1);
        if (across > 0) return column < KeyColumns - 1 && FocusKey(_index + 1);

        int next = _index + down * KeyColumns;
        if (next < 0) return FocusBag(_grid.Count - 1);
        return FocusKey(next);
    }

    /// <summary>Focuses a slot. Always returns true, so a move can end there.</summary>
    private bool FocusSlot(EquipmentSlot slot)
    {
        _spot = InventorySpot.Slot;
        _slot = slot;
        return true;
    }

    /// <summary>Focuses a bag slot and scrolls to it.</summary>
    /// <returns>True if the slot exists.</returns>
    private bool FocusBag(int index)
    {
        if (index < 0 || index >= _grid.Count) return false;
        _spot = InventorySpot.Bag;
        _index = index;
        _grid.Reveal(index);
        return true;
    }

    /// <summary>Focuses a key item.</summary>
    /// <returns>True if it exists.</returns>
    private bool FocusKey(int index)
    {
        if (index < 0 || index >= KeysShown()) return false;
        _spot = InventorySpot.KeyItem;
        _index = index;
        return true;
    }

    /// <summary>The right column slot closest in height to a point, for moving left out of the bag or key items.</summary>
    private EquipmentSlot SlotBeside(float y)
    {
        EquipmentSlot nearest = RightColumn[0];
        foreach (EquipmentSlot slot in RightColumn)
            if (MathF.Abs(_slots[slot].Center.Y - y) < MathF.Abs(_slots[nearest].Center.Y - y)) nearest = slot;
        return nearest;
    }

    /// <summary>What a click or Enter does on the focused thing: unequips a slot (or finds something for an empty one), or equips or drinks a bag item. Key items are read-only.</summary>
    private void Act()
    {
        if (_spot == InventorySpot.Slot) ActOnSlot();
        else if (_spot == InventorySpot.Bag && _index < _bag.Count) Use(ItemCatalog.Get(_bag[_index].Id));
    }

    /// <summary>Unequips the focused slot, or finds a bag item for it if it's empty.</summary>
    private void ActOnSlot()
    {
        PartyMember member = Member;
        if (member.WornIn(_slot) is not ItemDefinition worn)
        {
            FindFor(_slot);
            return;
        }

        if (AtCamp)
        {
            Refuse(AtCampLine(member));
            return;
        }

        Wardrobe.TakeOff(member, _game.Bag, _slot);
        _audio.Play(Sfx.Equip);
        Say($"{member.Name} takes off the {worn.Name}.", Palette.Gold);
        AfterChange(member, swing: false);
    }

    /// <summary>Focuses the first bag item that fits a slot, on the bag page, or says there's nothing.</summary>
    private void FindFor(EquipmentSlot slot)
    {
        int index = _bag.FindIndex(stack => ItemCatalog.Get(stack.Id).Fits(slot));
        if (index < 0)
        {
            Refuse(NothingFits);
            return;
        }

        if (_page != InventoryPage.Bag) ShowPage(InventoryPage.Bag);
        FocusBag(index);
        _showTip = true;
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Equips or drinks a bag item on the selected member, if they can.</summary>
    private void Use(ItemDefinition item)
    {
        PartyMember member = Member;
        if (AtCamp)
        {
            Refuse(AtCampLine(member));
            return;
        }

        if (Wardrobe.WhyNot(member, item) is string why)
        {
            Refuse(why);
            return;
        }

        if (item.Slot is not null) Wear(member, item);
        else Quaff(member, item);
    }

    /// <summary>Equips an item and says so, or says they aren't trained with it.</summary>
    private void Wear(PartyMember member, ItemDefinition item)
    {
        Wardrobe.Wear(member, _game.Bag, item.Id);
        _audio.Play(Sfx.Equip);
        _tutorials.Complete(TutorialCatalog.InventoryEquip);

        bool held = item.Kind is ItemKind.Weapon or ItemKind.Shield;
        if (ClassCatalog.Get(member.Class).Proficient(item))
            Say(held ? $"{member.Name} takes up the {item.Name}." : $"{member.Name} puts on the {item.Name}.", Palette.Gold);
        else
            Say($"{member.Name} isn't trained with the {item.Name}.", Palette.Ember);
        AfterChange(member, swing: item.Kind == ItemKind.Weapon);
    }

    /// <summary>Drinks an item and says what it did.</summary>
    private void Quaff(PartyMember member, ItemDefinition item)
    {
        int amount = Wardrobe.Drink(member, _game.Bag, item, _random);
        _audio.Play(Sfx.Potion);
        _tutorials.Complete(TutorialCatalog.InventoryPotion);

        string count = amount.ToString(CultureInfo.InvariantCulture);
        Say(item.Heals.IsNone
            ? $"{member.Name} drinks the {item.Name}: {count} spell slot{(amount == 1 ? string.Empty : "s")} back."
            : $"{member.Name} drinks the {item.Name}: +{count} HP.", Palette.Gold);
        AfterChange(member, swing: false);
    }

    /// <summary>Shows why something can't be done, with the error sound.</summary>
    private void Refuse(string why)
    {
        _audio.Play(Sfx.MenuBack);
        Say(why, Palette.Ember);
    }

    /// <summary>The bottom line message when trying to change a camper's gear.</summary>
    private static string AtCampLine(PartyMember member) => $"{member.Name} is waiting at {ZoneCatalog.Get(ZoneCatalog.Camp).Name}, kit and all.";

    /// <summary>Updates everything after a member's gear changed: rebakes their sheet, refills the bag and character sheet, turns them to face you, and notifies the map.</summary>
    /// <param name="member">Who changed.</param>
    /// <param name="swing">Whether they picked up a new weapon, which they swing once.</param>
    private void AfterChange(PartyMember member, bool swing)
    {
        _version++;
        int index = _members.IndexOf(member);
        _sheets[index].Dispose();
        _sheets[index] = Bake(member);
        _faces[index] = ImportedArt.For(member);

        Refill();
        _sheet.Show(Member, SheetArea());
        _turnClock = 0f;
        _glowClock = GlowSeconds;
        _swingClock = swing ? SwingSeconds : 0f;
        Changed?.Invoke();
    }

    /// <summary>Selects a member to view: their sheet, slots, and the sprite turning to face you.</summary>
    private void Pick(int index)
    {
        if (index == _selected) return;

        _selected = index;
        _version++;
        _turnClock = 0f;
        _swingClock = 0f;
        _sheet.PickFirst();
        _sheet.Show(Member, SheetArea());
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Switches page, fading it in over the last. The tooltip hides until something on it is pointed at.</summary>
    private void ShowPage(InventoryPage page)
    {
        if (page != _page) _switched = 0f;
        _page = page;
        _tabs.Open = (int)page;
        _showTip = false;
        if (page == InventoryPage.Character) _sheet.Show(Member, SheetArea());
        _audio.Play(Sfx.OptionChange);
    }

    /// <summary>Refills the bag grid and key items from the save, keeping focus on something that's still there.</summary>
    private void Refill()
    {
        _bag = BagOrder.Of(_game.Inventory);
        var entries = new List<GridEntry>(_bag.Count);
        foreach (ItemStack stack in _bag) entries.Add(new GridEntry(ItemCatalog.Get(stack.Id), stack.Count, null, Color.Transparent, false));
        _grid.Fill(entries);

        _keyItems = _game.Items.FindAll(KeyItems.Exists);

        if (_spot == InventorySpot.Bag && _index >= _bag.Count)
        {
            if (_bag.Count > 0) FocusBag(_bag.Count - 1);
            else FocusSlot(EquipmentSlot.MainHand);
        }
        if (_spot == InventorySpot.KeyItem && _index >= KeysShown()) FocusSlot(EquipmentSlot.MainHand);
    }

    /// <summary>Shows a message on the hint bar for a few seconds, in place of the key hints.</summary>
    private void Say(string line, Color colour) => _hintBar.Say(line, colour);

    /// <summary>Bakes a member's sheet from the paperdoll in their current gear.</summary>
    /// <returns>A new sheet, which this screen disposes.</returns>
    private Texture2D Bake(PartyMember member) => _paperdoll.Compose(ScreenManager.GraphicsDevice, member.Look, Paperdoll.GearOf(member));

    /// <summary>Screen rect of what the keys or mouse are on (slot, bag slot or key item), if it has a tooltip. Rebuilds the tooltip first if its target changed.</summary>
    /// <returns>The rect, or null for no tooltip.</returns>
    private Rectangle? PlaceTip()
    {
        if (!_showTip) return null;

        Rectangle? beside = _spot switch
        {
            InventorySpot.Slot => _slots[_slot],
            InventorySpot.Bag when _page == InventoryPage.Bag && _index < _bag.Count => _grid.CellAt(_index),
            InventorySpot.KeyItem when _page == InventoryPage.Bag && _index < KeysShown() => KeyRect(_index),
            _ => null,
        };
        if (beside is not Rectangle rectangle || !OnScreen(rectangle)) return null;

        var tipFor = (_spot, _slot, _index, _selected, _version);
        if (_tipFor != tipFor)
        {
            _tipFor = tipFor;
            MakeTip();
        }
        return rectangle;
    }

    /// <summary>Whether a slot is visible: equipment slots and key items always are, bag slots when not scrolled out of view.</summary>
    private bool OnScreen(Rectangle slot) => _spot != InventorySpot.Bag || _grid.Bounds.Contains(slot.Center);

    /// <summary>Builds the tooltip for the focused thing: equipped gear, an empty slot, a bag item compared against the selected member's gear, or a key item.</summary>
    private void MakeTip()
    {
        PartyMember member = Member;
        switch (_spot)
        {
            case InventorySpot.Slot when member.WornIn(_slot) is ItemDefinition worn:
                _tooltip.ShowItem(worn, member, null, Worth(worn), AtCamp ? null : TakeOff);
                break;

            case InventorySpot.Slot:
                _tooltip.ShowText(ItemReadout.SlotName(_slot).ToUpperInvariant(), NothingWorn, AtCamp ? null : Find);
                break;

            case InventorySpot.Bag:
                ItemDefinition item = ItemCatalog.Get(_bag[_index].Id);
                string action = AtCamp ? null : item.Slot is not null ? PutOn : Wardrobe.WhyNot(member, item) is null ? Drink : null;
                _tooltip.ShowItem(item, member, item.SlotOn(member.Equipment), Worth(item), action);
                break;

            default:
                KeyItem key = KeyItems.Get(_keyItems[_index]);
                _tooltip.ShowText(key.Name.ToUpperInvariant(), key.Description, null);
                break;
        }
    }

    /// <summary>An item's value as the tooltip shows it.</summary>
    private static string Worth(ItemDefinition item) => "WORTH " + item.Value.ToString(CultureInfo.InvariantCulture) + " GOLD";

    /// <summary>What's under a point: a slot, a bag slot, or a key item.</summary>
    /// <returns>The kind and which one, or null for nothing.</returns>
    private (InventorySpot Spot, EquipmentSlot Slot, int Index)? SpotAt(Point point)
    {
        foreach ((EquipmentSlot slot, Rectangle rectangle) in _slots)
            if (rectangle.Contains(point)) return (InventorySpot.Slot, slot, _index);

        if (_page != InventoryPage.Bag) return null;

        int index = _grid.IndexAt(point);
        if (index >= 0) return (InventorySpot.Bag, _slot, index);

        for (int i = 0; i < KeysShown(); i++)
            if (KeyRect(i).Contains(point)) return (InventorySpot.KeyItem, _slot, i);
        return null;
    }

    /// <summary>A key item's name rect on the page.</summary>
    private Rectangle KeyRect(int index)
    {
        Rectangle grid = _grid.Bounds;
        int top = PagePanel.Top + GoldTop + _font.LineSpacing;
        return new Rectangle(grid.Left + index % KeyColumns * KeyWidth, top + index / KeyColumns * _detailFont.LineSpacing, KeyWidth, _detailFont.LineSpacing);
    }

    /// <summary>How many key items fit on the page, two per row, above its bottom edge.</summary>
    private int KeysShown()
    {
        int rows = (PageBottom - KeyRect(0).Top) / _detailFont.LineSpacing;
        return Math.Min(_keyItems.Count, rows * KeyColumns);
    }

    /// <summary>Y where a page's contents end: above the hint bar in the footer.</summary>
    private static int PageBottom => (int)HintBar.FooterOf(PagePanel).Y - Ui.Gap;

    /// <summary>The character sheet's area on its page: below the tabs, as wide as the bag, down to the footer.</summary>
    private Rectangle SheetArea()
    {
        Rectangle grid = _grid.Bounds;
        return new Rectangle(grid.Left, grid.Top, grid.Width, PageBottom - grid.Top);
    }

    /// <summary>Where the Q cap goes: at the left of the member panel, level with the name.</summary>
    private Vector2 PreviousKeyAt() => new(MemberPanel.Left + Ui.Padding, NameMiddle() - KeyCaps.FaceMiddle);

    /// <summary>Where the E cap goes: at the right of the member panel, level with the name.</summary>
    private Vector2 NextKeyAt() => new(MemberPanel.Right - Ui.Padding - _keys.Measure(NextKey), NameMiddle() - KeyCaps.FaceMiddle);

    /// <summary>Y of the middle of the name's letters at the top of the member panel.</summary>
    private float NameMiddle() => MemberPanel.Top + Ui.Padding + Text.Caps(_font).Height / 2f;

    /// <summary>Draws what's under a page's words: the bag's slots, or the sheet's tiles, icons and picked row.</summary>
    private void DrawPagePlates(SpriteBatch spriteBatch, InventoryPage page, float alpha)
    {
        if (page == InventoryPage.Bag) _grid.DrawCells(spriteBatch, _icons, _spot == InventorySpot.Bag ? _index : -1, alpha);
        else _sheet.DrawTiles(spriteBatch, _panel, alpha);
    }

    /// <summary>Draws a page's words: the bag's counts, gold and key items, or the sheet.</summary>
    private void DrawPageWords(SpriteBatch spriteBatch, InventoryPage page, float alpha)
    {
        if (page == InventoryPage.Bag)
        {
            _grid.DrawWords(spriteBatch, _detailFont, alpha);
            DrawGoldAndKeys(spriteBatch, alpha);
        }
        else
        {
            _sheet.DrawWords(spriteBatch, alpha);
        }
    }

    /// <summary>Positions the slots, the tiles below them, and the tab strip.</summary>
    private void LayOut()
    {
        int left = MemberPanel.Left + SlotInset, right = MemberPanel.Right - SlotInset - ItemIcons.Size;
        for (int row = 0; row < LeftColumn.Length; row++)
        {
            int top = MemberPanel.Top + SlotsTop + row * (ItemIcons.Size + SlotGap);
            _slots[LeftColumn[row]] = new Rectangle(left, top, ItemIcons.Size, ItemIcons.Size);
            _slots[RightColumn[row]] = new Rectangle(right, top, ItemIcons.Size, ItemIcons.Size);
        }
        _slots[EquipmentSlot.Feet] = new Rectangle((int)FigureFeet.X - ItemIcons.Size / 2, MemberPanel.Top + FeetSlotTop, ItemIcons.Size, ItemIcons.Size);

        int width = (MemberPanel.Width - Ui.Padding * 2 - TileGap * (TileCount - 1)) / TileCount;
        for (int i = 0; i < TileCount; i++)
            _tiles.Add(new Rectangle(MemberPanel.Left + Ui.Padding + i * (width + TileGap), MemberPanel.Top + TilesTop, width, _statTiles.Height));

        _tabs.LayOut(PagePanel.Center.X, PagePanel.Top + Ui.Padding);
    }

    /// <summary>Draws the equipment slots: each well (highlighted when focused, gold where the focused bag item would go), then the equipped item, or an outline of what goes there if empty.</summary>
    private void DrawSlots(SpriteBatch spriteBatch, float alpha)
    {
        PartyMember member = Member;
        EquipmentSlot? target = _spot == InventorySpot.Bag && _page == InventoryPage.Bag && _index < _bag.Count
            ? ItemCatalog.Get(_bag[_index].Id).SlotOn(member.Equipment)
            : null;

        foreach ((EquipmentSlot slot, Rectangle rectangle) in _slots)
        {
            WellLook look = _spot == InventorySpot.Slot && _slot == slot ? WellLook.Hover : target == slot ? WellLook.Picked : WellLook.Plain;
            _icons.DrawWell(spriteBatch, rectangle, look, alpha);
            if (member.WornIn(slot) is ItemDefinition worn) _icons.DrawItem(spriteBatch, rectangle, worn, alpha);
            else _icons.DrawOutline(spriteBatch, rectangle, slot, alpha);
        }
    }

    /// <summary>
    /// Draws the full-length sprite in their gear: the painted sprite if they have a painted body (leaning
    /// into a swing of a new weapon), otherwise the paperdoll, turning in place and walking, or
    /// facing you and swinging.
    /// </summary>
    private void DrawFigure(SpriteBatch spriteBatch, float alpha)
    {
        // Anyone with a ChatGPT sprite is drawn from it: standing still, or winding up and
        // striking when a new weapon goes on.
        if (_selected < _faces.Count && PeopleArt.SheetFor(_faces[_selected]) is PeopleSheet people)
        {
            int frame = 0;
            if (_swingClock > 0f && people.Frames >= 16) frame = _swingClock > SwingSeconds / 2f ? PeopleWindUp : PeopleStrike;
            var cell = new Rectangle(frame * people.Frame.X, 0, people.Frame.X, people.Frame.Y);
            var at = new Vector2(MathF.Round(FigureFeet.X), MathF.Round(FigureFeet.Y));
            spriteBatch.Draw(people.Texture, at, cell, Color.White * alpha, 0f, people.Feet, PeopleArt.Density > 1 ? PeopleZoom : PixelZoom, SpriteEffects.None, 0f);
            return;
        }

        // Built off the main thread when gear changes; the last image stays until the new one is ready.
        Outfit outfit = PartCatalog.OutfitOf(Member);
        // In the pixel look this is the same sprite a room draws, at PixelZoom screen pixels per art pixel.
        if (ArtSettings.Pixel && PartCatalog.PixelPicture(outfit, PixelZoom) is PartCatalog.Standing pixel)
        {
            _standing = pixel;
            if (pixel.HasBody)
            {
                // Still and on whole pixels: stretching or rotating would make the art pixels non-square.
                var feet = new Vector2(MathF.Round(FigureFeet.X - pixel.Feet.X), MathF.Round(FigureFeet.Y - pixel.Feet.Y));
                spriteBatch.Draw(pixel.Picture, feet, Color.White * alpha);
                return;
            }
        }
        else if (PartCatalog.PictureWhenReady(outfit, PaintedHeight) is PartCatalog.Standing ready) _standing = ready;
        else if (outfit is null) _standing = null;
        if (_standing is { HasBody: true } standing)
        {
            float lean = _swingClock <= 0f ? 0f : _swingClock > SwingSeconds / 2f ? -PaintedSwingLean : PaintedSwingLean;
            spriteBatch.Draw(standing.Picture, FigureFeet, null, Color.White * alpha, lean, standing.Feet, Vector2.One, SpriteEffects.None, 0f);
            return;
        }

        Direction facing = Turning[(int)(_turnClock / TurnSeconds) % Turning.Length];
        int column = FirstStep + (int)(_turnClock / StepSeconds) % Steps;
        if (_swingClock > 0f)
        {
            facing = Direction.Down;
            column = _swingClock > SwingSeconds / 2f ? WindUpColumn : StrikeColumn;
        }

        var source = new Rectangle(column * FrameWidth, (int)facing * FrameHeight, FrameWidth, FrameHeight);
        spriteBatch.Draw(_sheets[_selected], FigureFeet, source, Color.White * alpha, 0f, FeetAnchor, FigureScale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws their name, with race, class and level below, and their location if they're at camp.</summary>
    private void DrawHeader(SpriteBatch spriteBatch, float alpha)
    {
        PartyMember member = Member;
        Text.Draw(spriteBatch, _font, member.Name.ToUpperInvariant(), MemberPanel.Center.X, FormLayout.HeadingTop(MemberPanel, _font),
            Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);

        float y = FormLayout.NoteTop(MemberPanel, _font, _detailFont);
        string summary = member.Look.Ancestry.ToString().ToUpperInvariant() + "  ·  " + ClassCatalog.Get(member.Class).Name.ToUpperInvariant()
            + "  ·  LEVEL " + member.Level.ToString(CultureInfo.InvariantCulture);
        Text.Draw(spriteBatch, _detailFont, summary, MemberPanel.Center.X, y, Palette.Bone * alpha, Palette.FormShadow * alpha, centred: true);

        if (!AtCamp) return;
        y += _detailFont.LineSpacing;
        Text.Draw(spriteBatch, _detailFont, "WAITING AT " + ZoneCatalog.Get(ZoneCatalog.Camp).Name.ToUpperInvariant(), MemberPanel.Center.X, y,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
    }

    /// <summary>Draws HP, AC and speed on the tiles below them.</summary>
    private void DrawTileWords(SpriteBatch spriteBatch, float alpha)
    {
        PartyMember member = Member;
        string hp = member.Hp.ToString(CultureInfo.InvariantCulture) + " / " + member.MaxHp.ToString(CultureInfo.InvariantCulture);
        _statTiles.DrawWords(spriteBatch, _tiles[0], "HP", hp, null, Palette.Note, alpha);
        _statTiles.DrawWords(spriteBatch, _tiles[1], "AC", CombatStats.ArmourClassOf(member).ToString(CultureInfo.InvariantCulture), null, Palette.Note, alpha);
        _statTiles.DrawWords(spriteBatch, _tiles[2], "SPEED", ItemReadout.Metres(CombatStats.SpeedOf(member)) + " M", null, Palette.Note, alpha);
    }

    /// <summary>Draws the party's gold and the key items under their heading, two per row, with the focused one in torchlight color.</summary>
    private void DrawGoldAndKeys(SpriteBatch spriteBatch, float alpha)
    {
        Rectangle grid = _grid.Bounds;
        float top = PagePanel.Top + GoldTop;
        Text.Draw(spriteBatch, _font, _game.Gold.ToString(CultureInfo.InvariantCulture) + " GOLD", grid.Right, top, Palette.Gold * alpha, Palette.FormShadow * alpha,
            rightAligned: true);
        Text.Draw(spriteBatch, _detailFont, KeyItemsHeading, grid.Left, top + (_font.LineSpacing - _detailFont.LineSpacing) / 2f,
            Palette.Heading * alpha, Palette.FormShadow * alpha);

        if (_keyItems.Count == 0)
        {
            Rectangle first = KeyRect(0);
            Text.Draw(spriteBatch, _detailFont, NoKeyItems, first.Left, first.Top, Palette.Note * alpha, Palette.FormShadow * alpha);
            return;
        }

        for (int i = 0; i < KeysShown(); i++)
        {
            Rectangle key = KeyRect(i);
            bool focused = _spot == InventorySpot.KeyItem && _index == i;
            Text.Draw(spriteBatch, _detailFont, KeyItems.Get(_keyItems[i]).Name, key.Left, key.Top, (focused ? Palette.Torch : Palette.Gold) * alpha,
                Palette.FormShadow * alpha);
        }
    }
}
