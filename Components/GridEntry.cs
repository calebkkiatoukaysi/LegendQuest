using Microsoft.Xna.Framework;
using LegendQuest.Items;

namespace LegendQuest.Components;

/// <summary>
/// One slot in an ItemGrid: the item, the count, and an optional label under it.
/// </summary>
/// <param name="Item">The item.</param>
/// <param name="Count">Stack size. Shown in the corner if over one.</param>
/// <param name="Label">Line under the slot, like a price, or null.</param>
/// <param name="LabelColour">Label color.</param>
/// <param name="Dim">Whether it's greyed out, like something the party can't afford.</param>
public readonly record struct GridEntry(ItemDefinition Item, int Count, string Label, Color LabelColour, bool Dim);
