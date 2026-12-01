using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LegendQuest.Tutorial;

/// <summary>
/// One tutorial tip: one idea, the keys for it, and where its card goes. TutorialCatalog has them all.
/// </summary>
/// <remarks>
/// One idea per tip, in a sentence or two, shown when you need it and not again. Keys are drawn as
/// key caps instead of written in the text so they stand out. Every tip is also in HOW TO PLAY
/// under its topic, so a dismissed tip can still be found.
/// </remarks>
public sealed class TutorialTip
{
    /// <summary>Its id. The save tracks seen tips by this.</summary>
    public required string Id { get; init; }

    /// <summary>The short title, shown in capitals.</summary>
    public required string Title { get; init; }

    /// <summary>The tip text, a sentence or two.</summary>
    public required string Body { get; init; }

    /// <summary>The HOW TO PLAY page it's on.</summary>
    public required TipTopic Topic { get; init; }

    /// <summary>Keys it teaches, drawn as key caps (KeyCaps.Click and similar are mouse buttons). Empty for tips about something you see, not press.</summary>
    public IReadOnlyList<string> Keys { get; init; } = Array.Empty<string>();

    /// <summary>Where its card goes.</summary>
    public TipAnchor Anchor { get; init; } = TipAnchor.BottomRight;

    /// <summary>Whether it blocks everything but the pause menu until dismissed. Only for the few that must be read first; others let you keep walking.</summary>
    public bool Blocking { get; init; }

    /// <summary>Whether it pauses a fight while it's up and stays until dismissed or done. Keys and mouse still work. Used for the fight lessons (Story/11-combat.md section 7.2).</summary>
    public bool HoldsFight { get; init; }

    /// <summary>Default text for each slot in the body ("{focus}"), used when the game has nothing specific, like in HOW TO PLAY. Every slot needs one.</summary>
    public IReadOnlyDictionary<string, string> Fill { get; init; } = new Dictionary<string, string>();

    /// <summary>The body with its slots filled, from the game's current values (like your class's Focus) or else from Fill.</summary>
    /// <param name="filling">Values for each slot by name, or null.</param>
    public string Words(IReadOnlyDictionary<string, string> filling = null) =>
        Slot.Replace(Body, match =>
            filling is not null && filling.TryGetValue(match.Groups[1].Value, out string said) ? said
            : Fill.TryGetValue(match.Groups[1].Value, out string plain) ? plain : match.Value);

    /// <summary>A slot in the body: a name in braces.</summary>
    private static readonly Regex Slot = new(@"\{([a-z-]+)\}");
}
