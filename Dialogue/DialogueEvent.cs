using LegendQuest.Combat;
using LegendQuest.Rules;

namespace LegendQuest.Dialogue;

/// <summary>Something a conversation did, for the screen to show or play.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="Id">The flag, meter, item, origin, objective, map spawn, support, enemy or guest it was about.</param>
/// <param name="Amount">How much a meter, gold or XP changed. For Recruited: 1 = joined the party, 0 = waits at camp, -1 = left. For LevelUp: the level. For a FightOrder adding foes: how many.</param>
/// <param name="Check">The check that was rolled, for a Check event.</param>
public sealed record DialogueEvent(DialogueEventKind Kind, string Id, int Amount = 0, CheckResult Check = null)
{
    /// <summary>The change to pass to Battle.Apply for a FightOrder event, otherwise null.</summary>
    public FightOrder Order { get; init; }
}
