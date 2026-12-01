using System;
using System.Collections.Generic;

namespace LegendQuest.Items;

/// <summary>
/// One shop: its name, what it sells, and its markup.
/// </summary>
/// <remarks>
/// A shop never runs out of stock and buys anything for half its value, as the spec says selling
/// works. Data only; the shop screen does the buying and selling with the party's gold and bag.
/// </remarks>
public sealed class ShopDefinition
{
    /// <summary>Sell price divisor: you get half an item's value.</summary>
    private const int SellDivisor = 2;

    /// <summary>Id used by scripts.</summary>
    public required string Id { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>Item ids it sells, in display order.</summary>
    public IReadOnlyList<string> Stock { get; init; } = Array.Empty<string>();

    /// <summary>Price multiplier on an item's value. 1 is a fair price.</summary>
    public float BuyMarkup { get; init; } = 1f;

    /// <summary>Buy price here: value times markup, rounded, at least 1 gold.</summary>
    public int Price(ItemDefinition item) =>
        Math.Max(1, (int)MathF.Round(item.Value * BuyMarkup, MidpointRounding.AwayFromZero));

    /// <summary>Sell price here: half the value, rounded down.</summary>
    public int Offer(ItemDefinition item) => item.Value / SellDivisor;
}
