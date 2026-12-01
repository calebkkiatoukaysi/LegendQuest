namespace LegendQuest;

/// <summary>
/// The music tracks. Each screen or map asks for one when it opens and AudioManager crossfades.
/// </summary>
/// <remarks>Map files use these names (music = Exploring), so renaming one means fixing the maps too. The loader reports which.</remarks>
public enum Track
{
    /// <summary>"Embers": the title, options and save slots.</summary>
    Title,

    /// <summary>"Hearthsmoke": exploring a lit map.</summary>
    Exploring,

    /// <summary>"Cold Stone": exploring dark underground places.</summary>
    Underground,

    /// <summary>"Salt and Lanterns": on the Gull's Wager at sea.</summary>
    Sea,

    /// <summary>"Meadowlark": the sunny fields around Questeria on the Old Road.</summary>
    Meadow,

    /// <summary>"Sunspire": the royal keep. Gold light and ceremony.</summary>
    Court,

    /// <summary>"Steel": fights. Strings and drums under a horn call.</summary>
    Battle,

    /// <summary>"The Hunger": boss fights. Steel's call distorted over the black crystal's hum.</summary>
    Boss,

    /// <summary>Victory jingle after a won fight. Plays once, no loop; AudioManager.EndBattle then brings back the map's track.</summary>
    Victory,

    /// <summary>Defeat jingle after a lost fight. Plays once, no loop, like Victory.</summary>
    Defeat,
}
