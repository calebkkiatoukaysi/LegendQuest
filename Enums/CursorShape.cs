namespace LegendQuest;

/// <summary>
/// Which cursor shows. Screens set it every frame for whatever the mouse is over. Unset means Default.
/// </summary>
/// <remarks>Same order as the frames in cursors.png.</remarks>
public enum CursorShape
{
    /// <summary>An arrow: menus, and anything you can't interact with.</summary>
    Default,

    /// <summary>A ring: walk here.</summary>
    Move,

    /// <summary>A hand: open, pull, read, travel.</summary>
    Use,

    /// <summary>A speech bubble: talk.</summary>
    Talk,

    /// <summary>A crossed-out circle: can't go there.</summary>
    Invalid,

    /// <summary>A door: go through it, or use the stairs.</summary>
    Door,
}
