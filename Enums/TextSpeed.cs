namespace LegendQuest;

/// <summary>
/// How fast dialogue types out. Set on the options screen.
/// </summary>
/// <remarks>Saved in settings.json by name, so reordering is safe but renaming one resets it to Normal.</remarks>
public enum TextSpeed
{
    /// <summary>Slow enough to read along as it types.</summary>
    Slow,

    /// <summary>The default.</summary>
    Normal,

    /// <summary>For fast readers.</summary>
    Fast,

    /// <summary>The whole line at once.</summary>
    Instant,
}
