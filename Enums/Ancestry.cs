namespace LegendQuest;

/// <summary>
/// Someone's people. Changes how they look, and later what they're good at.
/// </summary>
/// <remarks>Saves store it by name, so don't rename values. Reordering is fine.</remarks>
public enum Ancestry
{
    /// <summary>Humans from all over Fable.</summary>
    Human,

    /// <summary>Long-lived forest people with pointed ears.</summary>
    Sylvan,

    /// <summary>Short, broad mountain clans. Master smiths.</summary>
    Stoneborn,

    /// <summary>Horned, descended from a pact with a fire spirit. Often mistrusted.</summary>
    Emberkin,

    /// <summary>Clans with beast ears and tails: wolf, hawk and bear lines.</summary>
    Wildkin,

    /// <summary>Small, lucky, and clever with tools.</summary>
    Hearthling,
}
