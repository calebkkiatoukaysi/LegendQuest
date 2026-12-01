using System;

namespace LegendQuest;

/// <summary>Which art style the world is drawn in.</summary>
/// <remarks>Saved in settings.json by name, so reordering is safe but renaming one resets it to the default.</remarks>
public enum ArtLook
{
    /// <summary>The original smooth painted figures at full screen resolution.</summary>
    Painted,

    /// <summary>Pixel art: the world drawn at 800x450 art pixels, scaled up 2x with hard edges, figures posed 12 times a second.</summary>
    Pixel,
}

/// <summary>
/// The current art style and the numbers the pixel style uses (docs/pixel-art-brief.md section 1):
/// world size in art pixels, screen pixels per art pixel, and pose rate.
/// </summary>
/// <remarks>
/// The style is a player setting (Settings.ArtLook), read at startup and changed in options.
/// LQ_LOOK=Painted or LQ_LOOK=Pixel in the environment overrides it, so a proof run can capture
/// either. Only drawing depends on it: clips, hit and release times and everything the fight
/// engine reads are the same in both.
/// </remarks>
public static class ArtSettings
{
    /// <summary>Screen pixels per art pixel in the pixel style.</summary>
    public const int ArtScale = 2;

    /// <summary>World size in art pixels in the pixel style.</summary>
    public const int ArtWidth = LegendQuestGame.ScreenWidth / ArtScale, ArtHeight = LegendQuestGame.ScreenHeight / ArtScale;

    /// <summary>Poses per second for figures in the pixel style, like hand-drawn sprite frames. Position still updates every frame.</summary>
    public const float PoseRate = 12f;

    /// <summary>The style when settings don't have one.</summary>
    public const ArtLook Default = ArtLook.Pixel;

    /// <summary>The current style.</summary>
    public static ArtLook Look { get; set; } = FromEnvironment() ?? Default;

    /// <summary>Whether the world is drawn as pixel art. Always true while mannequins are on (Characters.Mannequins), since they replace the painted figures.</summary>
    public static bool Pixel => Look == ArtLook.Pixel || Characters.Mannequins.On;

    /// <summary>Uses the style from settings, unless the environment sets one.</summary>
    public static void Apply(ArtLook saved) => Look = FromEnvironment() ?? saved;

    /// <summary>The style LQ_LOOK names, or null if it's not set or not valid.</summary>
    private static ArtLook? FromEnvironment() =>
        Enum.TryParse(Environment.GetEnvironmentVariable("LQ_LOOK"), true, out ArtLook look) && Enum.IsDefined(look) ? look : null;
}
