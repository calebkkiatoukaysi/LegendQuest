namespace LegendQuest;

/// <summary>
/// Where a tutorial tip's card goes on screen, so it's next to what it's about and out of the way.
/// </summary>
/// <remarks>Not saved, so the order doesn't matter. TutorialPanel has the positions.</remarks>
public enum TipAnchor
{
    /// <summary>Bottom right, clear of the party cards. Most tips go here.</summary>
    BottomRight,

    /// <summary>Top left, under the current objective, so it points at that line.</summary>
    TopLeft,

    /// <summary>Under the key hints at the top right, where M and Esc are shown.</summary>
    TopRight,

    /// <summary>Just above the party cards, bottom left.</summary>
    AboveStrip,

    /// <summary>Right edge, halfway down, clear of a fight's turn order at the top and hotbar at the bottom.</summary>
    Right,

    /// <summary>Middle of the screen, for a tip that pauses everything until it's read.</summary>
    Centre,
}
