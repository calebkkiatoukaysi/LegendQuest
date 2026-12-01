namespace LegendQuest;

/// <summary>
/// The two rows each side stands in during a fight: the front, facing the other side across the
/// middle of the room, and the back, a step behind.
/// </summary>
/// <remarks>A side with nobody in its front row uses its back row as the front (Formation.FrontOf).</remarks>
public enum Row
{
    /// <summary>The row facing the other side. Melee can reach it.</summary>
    Front,

    /// <summary>A step behind the front row. Out of melee reach while the front row holds.</summary>
    Back,
}
