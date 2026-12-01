using System.Collections.Generic;
using LegendQuest.Characters;

namespace LegendQuest.Story;

/// <summary>
/// A story character: their name, and either the townsfolk sheet or the paperdoll look they're
/// drawn with. A voice-only character has neither.
/// </summary>
/// <remarks>
/// Characters whose look changes mid-scene (a swap cue) list their other looks by name, like the
/// Princess with her hood up in the Flagon.
/// </remarks>
/// <param name="Id">Id used by maps and conversations.</param>
/// <param name="Name">Name shown on screen.</param>
/// <param name="Sheet">Townsfolk sheet they're drawn from, or null.</param>
/// <param name="Look">Paperdoll look they're baked from, or null.</param>
/// <param name="Alternates">Other looks by swap-cue name, or null.</param>
public sealed record CastMember(string Id, string Name, string Sheet, CharacterLook Look, IReadOnlyDictionary<string, CharacterLook> Alternates = null)
{
    /// <summary>Gets a look by swap-cue name: their own id for the usual look, or one of the Alternates.</summary>
    /// <returns>The look, or null if there's none by that name (or they use a sheet and it's their own id).</returns>
    public CharacterLook LookCalled(string name) =>
        name == Id ? Look : Alternates is not null && Alternates.TryGetValue(name ?? string.Empty, out CharacterLook other) ? other : null;
}
