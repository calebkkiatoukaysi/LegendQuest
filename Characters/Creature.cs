namespace LegendQuest.Characters;

/// <summary>
/// One kind of creature: its display name and the shape of its sheet's frames.
/// </summary>
/// <param name="Id">The id maps use with creature=, and the sheet's name.</param>
/// <param name="Name">Display name, unless the map sets name=.</param>
/// <param name="Shape">Frame size, feet position, and so on.</param>
public sealed record Creature(string Id, string Name, WalkerShape Shape)
{
    /// <summary>Content name of its sheet.</summary>
    public string Texture => "Creatures/" + Id;
}
