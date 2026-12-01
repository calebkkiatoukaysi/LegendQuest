namespace LegendQuest;

/// <summary>
/// Where a screen is in its life on the ScreenManager stack. From the Game State Management tutorial.
/// </summary>
public enum ScreenState
{
    /// <summary>Fading in.</summary>
    TransitionOn,

    /// <summary>Fully on and taking input, if nothing above it has focus.</summary>
    Active,

    /// <summary>Fading out, either for a screen on top or because it's closing.</summary>
    TransitionOff,

    /// <summary>Covered by another screen and not drawn.</summary>
    Hidden,
}
