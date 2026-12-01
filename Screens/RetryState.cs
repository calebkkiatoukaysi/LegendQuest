using System.Collections.Generic;
using LegendQuest.Combat;

namespace LegendQuest.Screens;

/// <summary>
/// Tracks fights lost this session: how many times in a row each was lost, and which ones the player
/// chose to retry on Story.
/// </summary>
/// <remarks>
/// 11-combat §6: retrying restarts the fight for free, Balanced offers a retry on Story, and Story
/// offers to just win the fight after DifficultyRules.LossesBeforeWin losses. This can't go in the
/// save (a retry loads the autosave from before the fight, which would lose it), so it's kept in
/// memory while the game runs. The Story choice only applies to the next attempt. Winning a fight
/// clears its losses.
/// </remarks>
public static class RetryState
{
    private static readonly Dictionary<string, int> Losses = new();
    private static readonly HashSet<string> OnStory = new();

    /// <summary>How many times in a row a fight has been lost this session.</summary>
    /// <param name="fight">The encounter id.</param>
    public static int LossesIn(string fight) => Losses.GetValueOrDefault(fight ?? string.Empty);

    /// <summary>Counts a loss.</summary>
    /// <param name="fight">The encounter id.</param>
    public static void Lost(string fight) => Losses[fight ?? string.Empty] = LossesIn(fight) + 1;

    /// <summary>Clears a won fight: its losses and its Story retry flag.</summary>
    /// <param name="fight">The encounter id.</param>
    public static void Won(string fight)
    {
        Losses.Remove(fight ?? string.Empty);
        OnStory.Remove(fight ?? string.Empty);
    }

    /// <summary>Marks a fight's next attempt to be played on Story, whatever the setting.</summary>
    /// <param name="fight">The encounter id.</param>
    public static void PlayOnStory(string fight) => OnStory.Add(fight ?? string.Empty);

    /// <summary>The difficulty for a fight starting now (DifficultyRules.ForFight): Story if the player picked it for this attempt (which uses up the choice), otherwise the setting.</summary>
    /// <param name="fight">The encounter id.</param>
    /// <param name="setting">The difficulty from the options.</param>
    public static Difficulty Start(string fight, Difficulty setting) => DifficultyRules.ForFight(setting, OnStory.Remove(fight ?? string.Empty));

    /// <summary>What the game-over screen offers for a fight just lost (DifficultyRules.Offered), with the loss already counted.</summary>
    /// <param name="fight">The encounter id.</param>
    /// <param name="difficulty">The difficulty it was played on.</param>
    public static LossOptions Options(string fight, Difficulty difficulty) => DifficultyRules.Offered(difficulty, LossesIn(fight));
}
