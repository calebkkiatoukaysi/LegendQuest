namespace LegendQuest;

/// <summary>
/// What a sigil cue does to the Soul-Link sigil. The states from the art spec
/// (03-art-overhaul.md §4.4), e.g. sigil you on, sigil both gold, sigil soulbound flicker-violet.
/// </summary>
/// <remarks>
/// Cues write them in kebab case; the enum name is the same without hyphens, so flicker-gold is
/// FlickerGold. The two flickers flash and then go back to the previous state.
/// </remarks>
public enum SigilState
{
    /// <summary>The mark shown normally.</summary>
    On,

    /// <summary>Hidden.</summary>
    Off,

    /// <summary>Gold, as when the bond is charged.</summary>
    Gold,

    /// <summary>Gold with a glow, as when it's full.</summary>
    Glow,

    /// <summary>Violet, as when one of you is down.</summary>
    Violet,

    /// <summary>Grey: broken.</summary>
    Grey,

    /// <summary>Cold: a colder grey than broken.</summary>
    Cold,

    /// <summary>A flash of gold.</summary>
    FlickerGold,

    /// <summary>A flash of violet.</summary>
    FlickerViolet,
}
