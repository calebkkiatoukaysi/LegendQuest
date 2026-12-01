using System;
using System.IO;
using System.Text.Json;

namespace LegendQuest.Save;

/// <summary>Reads and writes settings.json, next to the Saves folder.</summary>
/// <remarks>Like SaveSystem, it writes a .tmp file first so a crash can't leave half a file, and it never throws. A bad file just means defaults.</remarks>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Path to settings.json.</summary>
    private static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LegendQuest", "settings.json");

    /// <summary>When true nothing is written. The proof run sets this so it doesn't touch the real file.</summary>
    public static bool ReadOnly { get; set; }

    /// <summary>Loads the settings, or the defaults if the file is missing or unreadable.</summary>
    public static Settings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new Settings();
            return (JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Options) ?? new Settings()).Clamped();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Settings();
        }
    }

    /// <summary>Saves the settings. A failure is fine since the game still has them in memory.</summary>
    public static void Save(Settings settings)
    {
        if (ReadOnly || settings is null) return;

        string temporary = FilePath + ".tmp";

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings, Options));
            File.Move(temporary, FilePath, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Don't leave a half-written temp file. If this fails too, there's nothing else to do.
            try { File.Delete(temporary); }
            catch (Exception) { }
        }
    }
}
