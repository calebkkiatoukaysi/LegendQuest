using System;
using System.Collections.Generic;

namespace LegendQuest.Characters;

/// <summary>
/// Maps a scene's anim cues to Legacy sheet poses: the nearest fighting pose, or standing for
/// clips that get someone back up.
/// </summary>
/// <remarks>
/// A Legacy sheet only has five poses after the walk (wind-up, strike, cast, hurt, downed), while
/// 03-art-overhaul.md §4.2 and §4.3 list dozens of cutscene clips. Only clips that match one of the
/// five are here (e.g. a pommel strike is a strike, a heal is a cast, a fall is downed). Others
/// like sit, kneel and bow show nothing. Slump is left out even though the rig plays it as a fall,
/// since Brannock slumped over his table would end up on the floor. Idle, stand, rise and revive
/// clear the pose.
/// </remarks>
public static class LegacyClips
{
    /// <summary>How long a pose is held before the next cue, in seconds.</summary>
    public const float Seconds = 0.5f;

    /// <summary>Prefix of a class's own wind-up or strike before its weapon class, as in windup-two-hand.</summary>
    private const string WindUpPrefix = "windup-";
    private const string StrikePrefix = "strike-";

    private static readonly Dictionary<string, WalkerPose> Table = new()
    {
        ["windup"] = WalkerPose.WindUp,
        ["draw"] = WalkerPose.WindUp,
        ["strike"] = WalkerPose.Strike,
        ["pommel-strike"] = WalkerPose.Strike,
        ["loose"] = WalkerPose.Strike,
        ["blade-at-throat"] = WalkerPose.Strike,
        ["cast"] = WalkerPose.Cast,
        ["channel"] = WalkerPose.Cast,
        ["heal"] = WalkerPose.Cast,
        ["drain"] = WalkerPose.Cast,
        ["chant"] = WalkerPose.Cast,
        ["address-crowd"] = WalkerPose.Cast,
        ["hurt"] = WalkerPose.Hurt,
        ["stagger"] = WalkerPose.Hurt,
        ["burn"] = WalkerPose.Hurt,
        ["catch"] = WalkerPose.Hurt,
        ["downed"] = WalkerPose.Downed,
        ["die"] = WalkerPose.Downed,
        ["fall"] = WalkerPose.Downed,
        ["slip"] = WalkerPose.Downed,
        ["ash"] = WalkerPose.Downed,
        ["consumed"] = WalkerPose.Downed,
        ["idle"] = WalkerPose.None,
        ["stand"] = WalkerPose.None,
        ["rise"] = WalkerPose.None,
        ["revive"] = WalkerPose.None,
    };

    /// <summary>Gets the pose a clip maps to, if any.</summary>
    /// <param name="clip">The clip name from the cue.</param>
    /// <param name="pose">The pose, or None for standing.</param>
    /// <returns>False if Legacy shows nothing for this clip.</returns>
    public static bool TryGet(string clip, out WalkerPose pose)
    {
        if (clip is null)
        {
            pose = WalkerPose.None;
            return false;
        }
        if (Table.TryGetValue(clip, out pose)) return true;

        pose = clip.StartsWith(WindUpPrefix, StringComparison.Ordinal) ? WalkerPose.WindUp : clip.StartsWith(StrikePrefix, StringComparison.Ordinal) ? WalkerPose.Strike : WalkerPose.None;
        return pose != WalkerPose.None;
    }
}
