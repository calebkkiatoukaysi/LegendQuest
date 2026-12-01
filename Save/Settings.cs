using System;
using System.Text.Json.Serialization;

namespace LegendQuest.Save;

/// <summary>
/// Settings that aren't part of a saved game: volumes, full screen, text speed, tutorial tips,
/// difficulty, and fight effects (shake, flashes, damage numbers).
/// </summary>
/// <remarks>Kept out of the save slots on purpose. Volume shouldn't depend on which game you loaded, and difficulty can change any time outside a fight (build plan section 10).</remarks>
public class Settings
{
    /// <summary>Master volume. Multiplied into the other two.</summary>
    public float MasterVolume { get; set; } = 0.8f;

    /// <summary>Music volume.</summary>
    public float MusicVolume { get; set; } = 0.7f;

    /// <summary>Sound effect volume.</summary>
    public float SfxVolume { get; set; } = 0.9f;

    /// <summary>Whether the game is full screen. F11 also toggles it.</summary>
    public bool FullScreen { get; set; }

    /// <summary>Text speed for dialogue, by name.</summary>
    public string TextSpeed { get; set; } = nameof(LegendQuest.TextSpeed.Normal);

    /// <summary>Whether tutorial tips show while you play. On by default, including for older files without it.</summary>
    public bool TutorialTips { get; set; } = true;

    /// <summary>Fight difficulty, by name. Balanced by default, including for older files without it.</summary>
    public string Difficulty { get; set; } = nameof(LegendQuest.Difficulty.Balanced);

    /// <summary>Screen shake strength in fights, by name (ShakeStrength). Full by default; Reduced is a third, Off is none. Older files get Full.</summary>
    public string ScreenShake { get; set; } = nameof(LegendQuest.Components.ShakeStrength.Full);

    /// <summary>Whether people flash white when hit. On by default; can be turned off if the flashing bothers you.</summary>
    public bool HitFlashes { get; set; } = true;

    /// <summary>Whether damage and healing numbers pop up in fights. On by default.</summary>
    public bool DamageNumbers { get; set; } = true;

    /// <summary>The art style, by name (ArtLook). Pixel by default; Painted is the original smooth figures. Older files get Pixel.</summary>
    public string ArtLook { get; set; } = ArtSettings.Default.ToString();

    /// <summary>ArtLook as the enum, or the default if the value isn't recognized. Setting it updates ArtLook.</summary>
    [JsonIgnore]
    public ArtLook Look
    {
        get => Enum.TryParse(ArtLook, out ArtLook look) && Enum.IsDefined(look) ? look : ArtSettings.Default;
        set => ArtLook = value.ToString();
    }

    /// <summary>ScreenShake as the enum, or Full if the value isn't recognized. Setting it updates ScreenShake.</summary>
    [JsonIgnore]
    public LegendQuest.Components.ShakeStrength Shake
    {
        get => Enum.TryParse(ScreenShake, out LegendQuest.Components.ShakeStrength shake) && Enum.IsDefined(shake) ? shake : LegendQuest.Components.ShakeStrength.Full;
        set => ScreenShake = value.ToString();
    }

    /// <summary>TextSpeed as the enum, or Normal if the value isn't recognized.</summary>
    [JsonIgnore]
    public TextSpeed Typing =>
        Enum.TryParse(TextSpeed, out TextSpeed speed) && Enum.IsDefined(speed) ? speed : LegendQuest.TextSpeed.Normal;

    /// <summary>Difficulty as the enum, or Balanced if the value isn't recognized. Setting it updates Difficulty.</summary>
    [JsonIgnore]
    public Difficulty Mode
    {
        get => Enum.TryParse(Difficulty, out Difficulty mode) && Enum.IsDefined(mode) ? mode : LegendQuest.Difficulty.Balanced;
        set => Difficulty = value.ToString();
    }

    /// <summary>Clamps every volume to 0-1 in case the file was edited by hand.</summary>
    /// <returns>This, for chaining.</returns>
    public Settings Clamped()
    {
        MasterVolume = Math.Clamp(MasterVolume, 0f, 1f);
        MusicVolume = Math.Clamp(MusicVolume, 0f, 1f);
        SfxVolume = Math.Clamp(SfxVolume, 0f, 1f);
        return this;
    }
}
