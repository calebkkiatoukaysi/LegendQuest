using System.Collections.Generic;

namespace LegendQuest.Dialogue;

/// <summary>A check an option rolls: its label, the ability, the DC, and what gives advantage.</summary>
/// <remarks>DC 12 normally, 15 when the odds are against you. Advantage when a class, a voice or a named flag is on your side.</remarks>
public sealed class DialogueCheck
{
    /// <summary>The default DC.</summary>
    public const int Usual = 12;

    /// <summary>The label on screen, like PERSUADE or INTIMIDATE.</summary>
    public required string Label { get; init; }

    /// <summary>The ability whose modifier is added to the roll.</summary>
    public Ability Ability { get; init; } = Ability.Charisma;

    /// <summary>The number to meet or beat.</summary>
    public int Dc { get; init; } = Usual;

    /// <summary>If any of these is true, the roll has advantage.</summary>
    public IReadOnlyList<DialogueCondition> Advantage { get; init; } = new DialogueCondition[0];
}
