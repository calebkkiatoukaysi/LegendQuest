namespace LegendQuest;

/// <summary>
/// How you talk. Picked once at the start; some lines and options only show for one voice.
/// </summary>
/// <remarks>Saves store it by name, so don't rename values. Reordering is fine.</remarks>
public enum Voice
{
    /// <summary>Not picked yet. Only before the creation screen asks.</summary>
    None,

    /// <summary>Doing what's right, even when it costs you.</summary>
    Honorable,

    /// <summary>Getting the job done.</summary>
    Pragmatic,

    /// <summary>Jokes, stories, and a good tavern afterward.</summary>
    Witty,
}
