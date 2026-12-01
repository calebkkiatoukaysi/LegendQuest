using System;

namespace LegendQuest.Characters.Motion;

/// <summary>
/// Hit feel numbers in one place (research feel.md §10, Story/11-combat.md §8): hit-stop length,
/// flash length and knockback, so every screen stages hits the same way. Frames are at 60 per second.
/// </summary>
/// <remarks>
/// The hit-stop uses the fighting game formula (a base plus a slope on damage, with a cap) at
/// about half the length, since a room has several fighters and frequent auto attacks and long
/// stacked freezes would feel like lag. 3 frames for a light hit up to 10 for a heavy one, 3 more
/// for a crit, at least 10 for a kill, never more than 14.
/// </remarks>
public static class Feel
{
    /// <summary>Frames per second used for everything here.</summary>
    public const float FramesPerSecond = 60f;

    /// <summary>Longest hit-stop, in frames.</summary>
    public const int MostHitStop = 14;

    /// <summary>Shortest hit-stop (a light hit), in frames.</summary>
    public const int LeastHitStop = 3;

    /// <summary>Frames the white flash holds for a normal hit and for a crit, and frames it takes to fade.</summary>
    public const int FlashFrames = 2;
    public const int CriticalFlashFrames = 2;
    public const int FlashFadeFrames = 0;

    /// <summary>Frames a spell's element tint stays on the target after the white flash.</summary>
    public const int ElementTintFrames = 6;

    /// <summary>Knockback in world pixels for an auto attack, a heavy skill and a kill. A crit knocks 50% further.</summary>
    public const float LightKnock = 3f;
    public const float HeavyKnock = 10f;
    public const float KillKnock = 20f;
    public const float CriticalKnock = 1.5f;

    /// <summary>Time for a knockback to return, in seconds.</summary>
    public const float KnockSeconds = 0.15f;

    /// <summary>Squash from a heavy hit: how much shorter the target gets (0.85 of its height) and for how many frames.</summary>
    public const float HeavySquash = 0.15f;
    public const float LightSquash = 0.06f;
    public const int SquashFrames = 8;

    /// <summary>Converts frames to seconds.</summary>
    public static float Seconds(int frames) => frames / FramesPerSecond;

    /// <summary>
    /// Hit-stop frames for the attacker and target: 3 plus 8 times the share of the target's max HP
    /// dealt, from 3 to 10. A crit adds 3 (max 10), a kill is at least 10, and the cap is 14.
    /// </summary>
    /// <param name="damage">Damage dealt.</param>
    /// <param name="targetMost">The target's max HP.</param>
    /// <param name="critical">Whether it was a crit.</param>
    /// <param name="kill">Whether it killed or downed the target.</param>
    public static int HitStopFrames(int damage, int targetMost, bool critical, bool kill)
    {
        float share = targetMost > 0 ? Math.Clamp(damage / (float)targetMost, 0f, 1f) : 0f;
        int frames = Math.Clamp((int)MathF.Round(3f + 8f * share), LeastHitStop, 10);
        if (critical) frames = Math.Min(frames + 3, 10);
        if (kill) frames = Math.Max(frames, 10) + (critical ? 2 : 0);
        return Math.Min(frames, MostHitStop);
    }

    /// <summary>Knockback distance, in world pixels.</summary>
    /// <param name="heavy">Whether it was a heavy skill instead of an auto attack.</param>
    /// <param name="critical">Whether it was a crit.</param>
    /// <param name="kill">Whether it killed.</param>
    public static float Knock(bool heavy, bool critical, bool kill)
    {
        float knock = kill ? KillKnock : heavy ? HeavyKnock : LightKnock;
        return critical && !kill ? knock * CriticalKnock : knock;
    }
}
