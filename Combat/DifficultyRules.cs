using System;

namespace LegendQuest.Combat;

/// <summary>
/// What each difficulty changes: foe HP and rolls, the party's starting Focus, healing after story
/// fights, the options after a loss, and random fights.
/// </summary>
/// <remarks>
/// Table from 11-combat.md §6.1. HP and roll changes only apply to foes, never guests. Difficulty
/// is a setting (Settings.Mode), not saved in the game. Loss counts and "retry on Story" live in
/// RetryState while the game runs; Offered turns them into the game over options.
/// </remarks>
public static class DifficultyRules
{
    /// <summary>Losses on Story before "Win this fight" is offered.</summary>
    public const int LossesBeforeWin = 2;

    /// <summary>Party HP multiplier on every difficulty (10-classes.md §1.4), so fights are more forgiving.</summary>
    public const float PartyHpScale = 1.5f;

    /// <summary>Foe HP multiplier on every difficulty, applied before FoeHp, so fights are shorter.</summary>
    public const float FoeHpScale = 0.75f;

    /// <summary>Foe HP multiplier for a difficulty.</summary>
    public static float FoeHp(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => 0.65f,
        Difficulty.Tactician => 1.25f,
        _ => 1f,
    };

    /// <summary>Added to a foe's attack bonuses, ability DCs and spell save DC.</summary>
    public static int FoeRolls(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => -2,
        Difficulty.Tactician => 1,
        _ => 0,
    };

    /// <summary>Focus everyone on the party's side starts with, guests included.</summary>
    public static int StartFocus(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => 60,
        Difficulty.Tactician => 30,
        _ => 40,
    };

    /// <summary>HP a party member gets back after winning a non-random fight: all on Story, half (rounded up) on Balanced, none on Tactician.</summary>
    /// <param name="difficulty">The difficulty.</param>
    /// <param name="hp">Current HP.</param>
    /// <param name="max">Max HP.</param>
    public static int HealAfterStoryFight(Difficulty difficulty, int hp, int max)
    {
        int missing = Math.Max(0, max - hp);
        return difficulty switch
        {
            Difficulty.Story => missing,
            Difficulty.Tactician => 0,
            _ => (missing + 1) / 2,
        };
    }

    /// <summary>Every option a difficulty can offer after a loss. Story: retry, and win after LossesBeforeWin losses. Balanced: retry, or retry once on Story. Tactician: retry only.</summary>
    public static LossOptions Losing(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => LossOptions.Retry | LossOptions.WinAfterTwoLosses,
        Difficulty.Tactician => LossOptions.Retry,
        _ => LossOptions.Retry | LossOptions.RetryOnStory,
    };

    /// <summary>The game over options for this loss. "Win this fight" only shows after LossesBeforeWin losses.</summary>
    /// <remarks>A fight being retried on Story is lost on Story, so pass Story for it.</remarks>
    /// <param name="difficulty">The difficulty it was lost on.</param>
    /// <param name="losses">Losses in a row on this fight, this one included.</param>
    public static LossOptions Offered(Difficulty difficulty, int losses)
    {
        LossOptions options = Losing(difficulty);
        return losses >= LossesBeforeWin ? options : options & ~LossOptions.WinAfterTwoLosses;
    }

    /// <summary>The difficulty a fight runs on: Story if it's a "retry on Story", otherwise the setting.</summary>
    /// <param name="setting">The difficulty in settings.</param>
    /// <param name="retryOnStory">True if the player picked "retry on Story" after losing.</param>
    public static Difficulty ForFight(Difficulty setting, bool retryOnStory) => retryOnStory ? Difficulty.Story : setting;

    /// <summary>Random fight settings. A stub until M10.</summary>
    public static RandomFights Random(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => RandomFights.Optional,
        Difficulty.Tactician => RandomFights.MoreAmbushes,
        _ => RandomFights.On,
    };
}
