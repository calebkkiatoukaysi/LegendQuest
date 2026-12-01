using LegendQuest.Save;

namespace LegendQuest.Items;

/// <summary>
/// Buying and selling at a shop: moving gold and items, and saying why a deal can't happen.
/// </summary>
/// <remarks>
/// Prices come from the shop (ShopDefinition.Price and Offer). This just moves the gold and items,
/// both in the save, so a deal can't be half done. A shop never runs out of stock or gold. Draws nothing.
/// </remarks>
public static class Trade
{
    /// <summary>Why the party can't buy an item at a price, or null if it can.</summary>
    /// <param name="game">The game, for the party's gold.</param>
    /// <param name="item">The item to buy.</param>
    /// <param name="price">Its price here.</param>
    /// <returns>A message for the player, or null.</returns>
    public static string WhyNotBuy(SaveData game, ItemDefinition item, int price) =>
        game.Gold < price ? $"{item.Name} is {price} gold, and the party has {game.Gold}." : null;

    /// <summary>Why a shop won't buy an item, or null if it will. It won't pay nothing for it.</summary>
    /// <param name="shop">The shop.</param>
    /// <param name="item">The item to sell.</param>
    /// <returns>A message for the player, or null.</returns>
    public static string WhyNotSell(ShopDefinition shop, ItemDefinition item) =>
        shop.Offer(item) < 1 ? $"{shop.Name} won't give a copper for {item.Name}." : null;

    /// <summary>Buys one item: takes the gold and adds it to the bag. Check WhyNotBuy first.</summary>
    /// <param name="game">The game.</param>
    /// <param name="id">The item.</param>
    /// <param name="price">Its price here.</param>
    public static void Buy(SaveData game, string id, int price)
    {
        game.Gold -= price;
        game.Bag.Add(id);
    }

    /// <summary>Sells some of an item from the bag at the shop's offer price.</summary>
    /// <param name="game">The game.</param>
    /// <param name="shop">The shop.</param>
    /// <param name="id">The item.</param>
    /// <param name="count">How many. The bag must have that many.</param>
    /// <returns>Gold received, or 0 if the bag didn't have enough and nothing was sold.</returns>
    public static int Sell(SaveData game, ShopDefinition shop, string id, int count)
    {
        if (!game.Bag.Remove(id, count)) return 0;

        int gold = shop.Offer(ItemCatalog.Get(id)) * count;
        game.Gold += gold;
        return gold;
    }
}
