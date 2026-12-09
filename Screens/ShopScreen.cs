using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Items;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// Shop popup over the map: the shop's stock on the left at its prices, and the party's bag on the
/// right at what the shop pays. Clicking buys or sells one; Shift-click sells the whole stack.
/// </summary>
/// <remarks>
/// Opened by a conversation (DialogueEffect.Shop) once it ends. Prices come from the shop
/// (ShopDefinition.Price, a markup over the item's value, and Offer, half), and Trade moves the gold
/// and items. Anything sold here goes on the end of the shelf until you leave, at the price you got,
/// so a misclick can be bought back for free. Tooltips compare gear against a party member (Q and E
/// pick who, with their caps either side of the name), same as the inventory. Things you can't afford
/// are greyed with the price in red. Only the bag can be sold from; equipped gear has to be taken off in
/// the inventory first. The hint bar is in the panel's footer, where a line about each trade shows for
/// a few seconds.
/// </remarks>
public class ShopScreen : GameScreen
{
    /// <summary>The panel, the whole canvas inside its margins, split down the middle: shelf on the left, bag on the right.</summary>
    private static readonly Rectangle Panel = FormLayout.Full;

    /// <summary>The center divider: thickness, and color.</summary>
    private const int DividerWidth = 2;
    private static readonly Color DividerColour = Palette.Trim * 0.5f;

    /// <summary>Grid layout for both sides: columns, visible rows, space for the price under each slot, and the top offset (the same as the inventory's bag).</summary>
    private const int GridColumns = 8;
    private const int GridRows = 5;
    private const int PriceHeight = 28;
    private const int GridTop = Ui.Padding + Ui.RowHeight + Ui.Section + Ui.Gap;

    /// <summary>Y of the "comparing against" line under the bag, from the panel's top.</summary>
    private const int CompareTop = GridTop + GridRows * (ItemIcons.Size + PriceHeight + Ui.Hair) + Ui.Gap;

    /// <summary>A markup this close to 1 counts as a fair price.</summary>
    private const float FairTolerance = 0.001f;

    private const string BagHeading = "THE BAG";
    private const string FairPrices = "FAIR PRICES";
    private const string PricesLine = "PRICES AT {0}% OF WHAT THINGS ARE WORTH";
    private const string CompareLine = "MEASURED AGAINST {0}";

    private static readonly KeyHint[] Hints =
    {
        new("BUY OR SELL", "ENTER", KeyCaps.Click), new("ALL OF IT", "SHIFT"), new("SIDES", "TAB"), KeyHint.Close,
    };

    /// <summary>The keys that change who gear is measured against, drawn either side of their name.</summary>
    private static readonly string[] PreviousKey = { "Q" };
    private static readonly string[] NextKey = { "E" };

    private const string BuyAction = "CLICK  ·  BUY";
    private const string SellAction = "CLICK  ·  SELL";
    private const string SellAllAction = "CLICK  ·  SELL ONE    SHIFT  ·  ALL";

    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.Escape }, true);
    private readonly InputAction _switchSide = new(new[] { Buttons.Y }, new[] { Keys.Tab }, true);
    private readonly InputAction _previousMember = new(new[] { Buttons.LeftShoulder }, new[] { Keys.Q }, true);
    private readonly InputAction _nextMember = new(new[] { Buttons.RightShoulder }, new[] { Keys.E }, true);
    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _left = new(new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft }, new[] { Keys.Left, Keys.A }, true);
    private readonly InputAction _right = new(new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight }, new[] { Keys.Right, Keys.D }, true);
    private readonly InputAction _act = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space }, true);
    private readonly InputAction _actAll = new(new[] { Buttons.X }, Array.Empty<Keys>(), true);

    private readonly ShopDefinition _shop;
    private readonly SaveData _game;
    private readonly ItemGrid _shelf = new(new Point(Panel.Left + Panel.Width / 4 - ItemGrid.WidthOf(GridColumns) / 2, Panel.Top + GridTop), GridColumns, GridRows, PriceHeight);
    private readonly ItemGrid _bagGrid = new(new Point(Panel.Right - Panel.Width / 4 - ItemGrid.WidthOf(GridColumns) / 2, Panel.Top + GridTop), GridColumns, GridRows, PriceHeight);
    private readonly FormPanel _panel = new();
    private readonly ItemIcons _icons = new();
    private readonly ItemTooltip _tooltip = new();
    private readonly HintBar _hintBar = new();
    private readonly KeyCaps _keys = new();

    /// <summary>Items sold here this visit, shown at the end of the shelf at the price they sold for, plus its wrapper for adding and removing.</summary>
    private readonly List<ItemStack> _soldHere = new();
    private readonly Inventory _soldBack;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;

    /// <summary>The bag as displayed, sorted.</summary>
    private List<ItemStack> _bag = new();

    /// <summary>Keyboard focus side and slot, whether its tooltip is showing, what the tooltip was built for, and where it goes.</summary>
    private ShopSide _side = ShopSide.Shelf;
    private int _index;
    private bool _showTip;
    private (ShopSide Side, int Index, int Member, int Version)? _tipFor;
    private Rectangle? _tipBeside;

    /// <summary>Bumped on every buy or sell, so stale tooltips get rebuilt.</summary>
    private int _version;

    /// <summary>The party member tooltips compare gear against.</summary>
    private int _compare;

    /// <summary>Whether anything was bought, for whoever opened the shop.</summary>
    private bool _bought;

    /// <summary>Raised when the shop closes, with whether anything was bought.</summary>
    public event Action<bool> Closed;

    /// <summary>Opens a shop for a game.</summary>
    /// <param name="shop">The shop.</param>
    /// <param name="game">The game: gold, bag, and the party for tooltip comparisons.</param>
    public ShopScreen(ShopDefinition shop, SaveData game)
    {
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;

        _shop = shop;
        _game = game;
        _compare = game.Leader;
        _soldBack = new Inventory(_soldHere);
    }

    /// <summary>Loads the panel, fonts, icons and tooltip, fills both sides, and plays a coin sound.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();

        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _icons.LoadContent(_content);
        _tooltip.LoadContent(_content, ScreenManager.BlankTexture);
        _hintBar.LoadContent(_content);
        _keys.LoadContent(_content);
        _shelf.LoadContent(ScreenManager.BlankTexture);
        _bagGrid.LoadContent(ScreenManager.BlankTexture);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");

        Refill();
        _audio.Play(Sfx.Coin);
    }

    /// <summary>Unloads everything.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Closing, switching sides, the comparison member, the mouse, and the keys.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_close.Occurred(input))
        {
            _audio.Play(Sfx.MenuBack);
            ExitScreen();
            Closed?.Invoke(_bought);
            return;
        }

        if (_previousMember.Occurred(input)) Compare((_compare + _game.Party.Count - 1) % _game.Party.Count);
        if (_nextMember.Occurred(input)) Compare((_compare + 1) % _game.Party.Count);

        bool all = input.IsKeyPressed(Keys.LeftShift) || input.IsKeyPressed(Keys.RightShift);
        if (HandleMouse(input, all)) return;

        if (_switchSide.Occurred(input) && Focus(Other(_side), Grid(Other(_side)).EnterFrom(Grid(_side).CellAt(_index).Center.Y, _side == ShopSide.Shelf)))
        {
            _showTip = true;
            _audio.Play(Sfx.MenuMove);
        }

        int across = (_right.Occurred(input) ? 1 : 0) - (_left.Occurred(input) ? 1 : 0);
        int down = (_down.Occurred(input) ? 1 : 0) - (_up.Occurred(input) ? 1 : 0);
        if ((across != 0 || down != 0) && Move(across, across == 0 ? down : 0))
        {
            _showTip = true;
            _audio.Play(Sfx.MenuMove);
        }

        bool sellAll = _actAll.Occurred(input);
        if (_act.Occurred(input) || sellAll)
        {
            _showTip = true;
            Act(all || sellAll);
        }
    }

    /// <summary>Updates the bottom line timer and positions the tooltip.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _hintBar.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        _tipBeside = PlaceTip();
    }

    /// <summary>Draws the veil, panel and divider, both grids, headings, gold and the hint bar, then the tooltip.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        Vector2 footer = HintBar.FooterOf(Panel);
        Matrix rise = Rise;
        (Vector2 previous, Vector2 next, string compare) = CompareRow();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
        _panel.DrawVeil(spriteBatch, alpha, Ui.FullVeil);
        _panel.Draw(spriteBatch, Panel, alpha);
        int dividerTop = Panel.Top + GridTop, dividerBottom = (int)footer.Y - Ui.Section;
        spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle(Panel.Center.X - DividerWidth / 2, dividerTop, DividerWidth, dividerBottom - dividerTop),
            DividerColour * alpha);
        _shelf.DrawCells(spriteBatch, _icons, _side == ShopSide.Shelf ? _index : -1, alpha);
        _bagGrid.DrawCells(spriteBatch, _icons, _side == ShopSide.Bag ? _index : -1, alpha);
        if (_game.Party.Count > 1)
        {
            _keys.DrawCaps(spriteBatch, PreviousKey, previous, alpha);
            _keys.DrawCaps(spriteBatch, NextKey, next, alpha);
        }
        _hintBar.DrawCaps(spriteBatch, Hints, footer, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
        DrawHeadings(spriteBatch, alpha);
        _shelf.DrawWords(spriteBatch, _detailFont, alpha);
        _bagGrid.DrawWords(spriteBatch, _detailFont, alpha);
        Text.Draw(spriteBatch, _detailFont, compare, Panel.Right - Panel.Width / 4f, Text.CentredOn(_detailFont, previous.Y + KeyCaps.FaceMiddle),
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        if (_game.Party.Count > 1)
        {
            _keys.DrawLetters(spriteBatch, PreviousKey, previous, alpha);
            _keys.DrawLetters(spriteBatch, NextKey, next, alpha);
        }
        _hintBar.DrawWords(spriteBatch, Hints, footer, alpha, width: Panel.Width - Ui.Padding * 2);
        spriteBatch.End();

        if (_tipBeside is not Rectangle beside) return;
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
        _tooltip.DrawCard(spriteBatch, beside, alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
        _tooltip.DrawWords(spriteBatch, beside, alpha);
        spriteBatch.End();
    }

    /// <summary>The line under the bag saying who gear is measured against, and where the Q and E caps go either side of it.</summary>
    private (Vector2 Previous, Vector2 Next, string Line) CompareRow()
    {
        string line = string.Format(CultureInfo.InvariantCulture, CompareLine, _game.Party[_compare].Name.ToUpperInvariant());
        float middle = Panel.Right - Panel.Width / 4f, half = _detailFont.MeasureString(line).X / 2f + Ui.Gap;
        float top = Panel.Top + CompareTop;
        return (new Vector2(middle - half - _keys.Measure(PreviousKey), top), new Vector2(middle + half, top), line);
    }

    /// <summary>Mouse handling: the wheel scrolls the grid under it, and hovering or clicking a slot on either side.</summary>
    /// <returns>True if it bought or sold something, which ends this frame's input.</returns>
    private bool HandleMouse(InputState input, bool all)
    {
        Point mouse = input.MousePosition;
        if (input.WheelTurn != 0)
        {
            if (_shelf.Bounds.Contains(mouse)) _shelf.ScrollBy(-input.WheelTurn);
            if (_bagGrid.Bounds.Contains(mouse)) _bagGrid.ScrollBy(-input.WheelTurn);
        }

        if (!input.MouseMoved && !input.IsNewLeftClick) return false;

        ShopSide side = ShopSide.Shelf;
        int index = _shelf.IndexAt(mouse);
        if (index < 0)
        {
            side = ShopSide.Bag;
            index = _bagGrid.IndexAt(mouse);
        }

        if (index < 0)
        {
            if (input.MouseMoved) _showTip = false;
            return false;
        }

        if (side != _side || index != _index) _audio.Play(Sfx.MenuMove);
        _side = side;
        _index = index;
        _showTip = true;

        if (!input.IsNewLeftClick) return false;
        Act(all);
        return true;
    }

    /// <summary>Moves keyboard focus one step in its grid, or across the middle to the other grid.</summary>
    /// <param name="across">-1 left, 1 right, or 0.</param>
    /// <param name="down">-1 up, 1 down, or 0. Only one is ever set.</param>
    /// <returns>True if it moved.</returns>
    private bool Move(int across, int down)
    {
        ItemGrid grid = Grid(_side);
        int next = grid.Step(_index, across, down);
        if (next >= 0) return Focus(_side, next);

        bool outward = _side == ShopSide.Shelf ? across > 0 : across < 0;
        if (!outward) return false;
        return Focus(Other(_side), Grid(Other(_side)).EnterFrom(grid.CellAt(_index).Center.Y, fromLeft: across > 0));
    }

    /// <summary>Puts keyboard focus on a slot on one side and scrolls to it.</summary>
    /// <returns>True if there was a slot there.</returns>
    private bool Focus(ShopSide side, int index)
    {
        ItemGrid grid = Grid(side);
        if (index < 0 || index >= grid.Count) return false;

        _side = side;
        _index = index;
        grid.Reveal(index);
        return true;
    }

    /// <summary>Changes who tooltips compare against.</summary>
    private void Compare(int index)
    {
        _compare = index;
        _version++;
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Buys or sells whatever has keyboard focus.</summary>
    /// <param name="all">For a bag item, whether to sell the whole stack instead of one.</param>
    private void Act(bool all)
    {
        if (_index >= Grid(_side).Count) return;
        if (_side == ShopSide.Shelf) Buy();
        else Sell(_bag[_index], all);
    }

    /// <summary>Buys one of the focused shelf item if the party can afford it: from stock at the shop's price, or back from the sold items at what it sold for.</summary>
    private void Buy()
    {
        bool back = _index >= _shop.Stock.Count;
        ItemDefinition item = ItemCatalog.Get(back ? _soldHere[_index - _shop.Stock.Count].Id : _shop.Stock[_index]);
        int price = back ? _shop.Offer(item) : _shop.Price(item);

        if (Trade.WhyNotBuy(_game, item, price) is string why)
        {
            Refuse(why);
            return;
        }

        Trade.Buy(_game, item.Id, price);
        if (back) _soldBack.Remove(item.Id);
        _bought = true;
        _audio.Play(Sfx.Buy);
        Say($"Bought the {item.Name} for {Gold(price)}.", Palette.Gold);
        AfterTrade();
    }

    /// <summary>Sells one of a bag item, or the whole stack.</summary>
    private void Sell(ItemStack stack, bool all)
    {
        ItemDefinition item = ItemCatalog.Get(stack.Id);
        if (Trade.WhyNotSell(_shop, item) is string why)
        {
            Refuse(why);
            return;
        }

        int count = all ? stack.Count : 1;
        int gold = Trade.Sell(_game, _shop, item.Id, count);
        _soldBack.Add(item.Id, count);
        _audio.Play(Sfx.Coin);
        Say(count == 1
            ? $"Sold the {item.Name} for {Gold(gold)}."
            : $"Sold {count.ToString(CultureInfo.InvariantCulture)} of the {item.Name} for {Gold(gold)}.", Palette.Gold);
        AfterTrade();
    }

    /// <summary>Shows why a trade can't happen, with the error sound.</summary>
    private void Refuse(string why)
    {
        _audio.Play(Sfx.MenuBack);
        Say(why, Palette.Ember);
    }

    /// <summary>Refills both sides after a trade, keeping focus on something that's still there.</summary>
    private void AfterTrade()
    {
        _version++;
        Refill();

        ItemGrid grid = Grid(_side);
        if (_index < grid.Count) return;
        if (grid.Count > 0) Focus(_side, grid.Count - 1);
        else Focus(Other(_side), 0);
    }

    /// <summary>Fills the shelf (stock, then items sold here) and the bag with prices, greying what the party can't afford.</summary>
    private void Refill()
    {
        var shelf = new List<GridEntry>(_shop.Stock.Count + _soldHere.Count);
        foreach (string id in _shop.Stock)
        {
            ItemDefinition item = ItemCatalog.Get(id);
            shelf.Add(Priced(item, 1, _shop.Price(item)));
        }
        foreach (ItemStack sold in _soldHere)
        {
            ItemDefinition item = ItemCatalog.Get(sold.Id);
            shelf.Add(Priced(item, sold.Count, _shop.Offer(item)));
        }
        _shelf.Fill(shelf);

        _bag = BagOrder.Of(_game.Inventory);
        var bag = new List<GridEntry>(_bag.Count);
        foreach (ItemStack stack in _bag)
        {
            ItemDefinition item = ItemCatalog.Get(stack.Id);
            int offer = _shop.Offer(item);
            bag.Add(new GridEntry(item, stack.Count, offer.ToString(CultureInfo.InvariantCulture), offer > 0 ? Palette.Gold : Palette.Note, false));
        }
        _bagGrid.Fill(bag);
    }

    /// <summary>A shelf slot: price in gold, or greyed with the price in red if the party can't afford it.</summary>
    private GridEntry Priced(ItemDefinition item, int count, int price)
    {
        bool dear = price > _game.Gold;
        return new GridEntry(item, count, price.ToString(CultureInfo.InvariantCulture), dear ? Palette.Ember : Palette.Gold, dear);
    }

    /// <summary>The grid for a side.</summary>
    private ItemGrid Grid(ShopSide side) => side == ShopSide.Shelf ? _shelf : _bagGrid;

    /// <summary>The opposite side.</summary>
    private static ShopSide Other(ShopSide side) => side == ShopSide.Shelf ? ShopSide.Bag : ShopSide.Shelf;

    /// <summary>A gold amount as text: "15 gold".</summary>
    private static string Gold(int amount) => amount.ToString(CultureInfo.InvariantCulture) + " gold";

    /// <summary>Shows a message on the hint bar for a few seconds, in place of the key hints.</summary>
    private void Say(string line, Color colour) => _hintBar.Say(line, colour);

    /// <summary>Where the tooltip goes, if one is showing. Rebuilds it first if its item changed.</summary>
    /// <returns>The slot it's next to, or null for no tooltip.</returns>
    private Rectangle? PlaceTip()
    {
        ItemGrid grid = Grid(_side);
        if (!_showTip || _index >= grid.Count) return null;

        Rectangle slot = grid.CellAt(_index);
        if (!grid.Bounds.Contains(slot.Center)) return null;

        var tipFor = (_side, _index, _compare, _version);
        if (_tipFor != tipFor)
        {
            _tipFor = tipFor;
            MakeTip();
        }
        return slot;
    }

    /// <summary>Builds the tooltip for the focused item, with its price, compared against the selected party member.</summary>
    private void MakeTip()
    {
        PartyMember member = _game.Party[_compare];
        if (_side == ShopSide.Bag)
        {
            ItemStack stack = _bag[_index];
            ItemDefinition item = ItemCatalog.Get(stack.Id);
            int offer = _shop.Offer(item);
            string action = offer < 1 ? null : stack.Count > 1 ? SellAllAction : SellAction;
            _tooltip.ShowItem(item, member, item.SlotOn(member.Equipment), "SELLS FOR " + Gold(offer).ToUpperInvariant(), action);
            return;
        }

        bool back = _index >= _shop.Stock.Count;
        ItemDefinition onShelf = ItemCatalog.Get(back ? _soldHere[_index - _shop.Stock.Count].Id : _shop.Stock[_index]);
        int price = back ? _shop.Offer(onShelf) : _shop.Price(onShelf);
        string line = (back ? "BUY BACK  ·  " : "BUY  ·  ") + Gold(price).ToUpperInvariant();
        _tooltip.ShowItem(onShelf, member, onShelf.SlotOn(member.Equipment), line, price > _game.Gold ? null : BuyAction);
    }

    /// <summary>Draws the shop name over the shelf with its price level below, and the bag heading over the bag with the party's gold below.</summary>
    private void DrawHeadings(SpriteBatch spriteBatch, float alpha)
    {
        float left = Panel.Left + Panel.Width / 4f, right = Panel.Right - Panel.Width / 4f;
        float top = FormLayout.HeadingTop(Panel, _font), under = FormLayout.NoteTop(Panel, _font, _detailFont);

        Text.Draw(spriteBatch, _font, _shop.Name.ToUpperInvariant(), left, top, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        string prices = MathF.Abs(_shop.BuyMarkup - 1f) < FairTolerance
            ? FairPrices
            : string.Format(CultureInfo.InvariantCulture, PricesLine, MathF.Round(_shop.BuyMarkup * 100f));
        Text.Draw(spriteBatch, _detailFont, prices, left, under, Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);

        Text.Draw(spriteBatch, _font, BagHeading, right, top, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        Text.Draw(spriteBatch, _detailFont, Gold(_game.Gold).ToUpperInvariant(), right, under, Palette.Gold * alpha, Palette.FormShadow * alpha, centred: true);
    }
}
