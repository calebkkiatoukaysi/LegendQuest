namespace LegendQuest.Story;

/// <summary>A story item that matters to the plot.</summary>
/// <param name="Id">Id used by the scripts and the save.</param>
/// <param name="Name">Name shown on screen.</param>
/// <param name="Description">One line about it, for the toast and later the inventory.</param>
public sealed record KeyItem(string Id, string Name, string Description);
