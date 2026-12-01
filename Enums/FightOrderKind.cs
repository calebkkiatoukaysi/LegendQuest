namespace LegendQuest;

/// <summary>
/// What a script can change about a fight in progress, from a conversation in the middle of it.
/// </summary>
/// <remarks>Add new ones at the end.</remarks>
public enum FightOrderKind
{
    /// <summary>A support stops acting (support-off), e.g. the wall falls or the battlemages are spent.</summary>
    SupportOff,

    /// <summary>More foes join (fight-add).</summary>
    AddFoes,

    /// <summary>A guest joins the party's side (fight-guest).</summary>
    AddGuest,
}
