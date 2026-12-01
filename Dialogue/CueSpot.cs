namespace LegendQuest.Dialogue;

/// <summary>
/// Where a place cue puts someone, in the script's terms: at a spawn, beside someone, on, before
/// or over a prop or person, or a free spot in the crowd.
/// </summary>
/// <remarks>Just names. Whatever plays the cue works out the actual position.</remarks>
/// <param name="Kind">Which kind of spot.</param>
/// <param name="Name">The spawn, person or prop it's relative to. Null for the crowd.</param>
public readonly record struct CueSpot(CueSpotKind Kind, string Name)
{
    /// <summary>At a named spawn.</summary>
    public static CueSpot At(string spawn) => new(CueSpotKind.Spawn, spawn);

    /// <summary>A free spot in the crowd.</summary>
    public static CueSpot Crowd => new(CueSpotKind.Crowd, null);
}

/// <summary>The kinds of spot a place cue can use.</summary>
public enum CueSpotKind
{
    /// <summary>At a spawn, by name.</summary>
    Spawn,

    /// <summary>Next to someone, on whichever side has room.</summary>
    Beside,

    /// <summary>Right where a prop or person stands.</summary>
    On,

    /// <summary>In front of a prop or person.</summary>
    Before,

    /// <summary>Behind a prop or person.</summary>
    Over,

    /// <summary>A free spot among the people standing around, near the party.</summary>
    Crowd,
}
