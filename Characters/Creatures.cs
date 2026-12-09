using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// Creatures a map can place with npc ... creature=(id): sea-wraiths, beasts, the Hollowed and the
/// vault guardians, each with a name and frame shape.
/// </summary>
/// <remarks>
/// Each sheet is Content/Creatures/(id).png with the usual layout (ten columns, four facing rows)
/// but its own frame size, feet centered at the bottom, two pixels up. The sea-wraith, gloomfang,
/// Thornmother and vault construct are cut by tools/pixel/cut_creature.py at four texels per art
/// pixel, which is one texel per screen pixel in a room, like the people's sheets. The Hollowed are
/// drawn by tools/generate_creatures.py and use a person's shape. For now they stand around and
/// stroll like townsfolk.
/// </remarks>
public static class Creatures
{
    /// <summary>How far up a creature's feet are from the bottom of its frame, in art pixels. Same as a person's, so the shadow fits.</summary>
    private const float FeetLift = 2f;

    private static readonly Creature[] Table =
    {
        // The Prologue's drowned things. Person-sized frame, but it floats, so it gets a small
        // shadow a bit below it.
        new("sea-wraith", "Sea-wraith",
            Standing(48, 56, figure: new(16f, 40f), shadow: new(12f, 4f), footprint: new(10f, 4f))),

        // Mirewood wolf with smoke from its eyes. Long and low.
        new("gloomfang", "Gloomfang Wolf",
            Standing(48, 56, figure: new(34f, 26f), shadow: new(30f, 6f), footprint: new(18f, 5f))),

        // Boss of the old quarry: a giant corrupted bear with thorns and black crystal.
        // Takes up most of her den.
        new("thornmother", "The Thornmother",
            Standing(104, 88, figure: new(76f, 72f), shadow: new(70f, 12f), footprint: new(52f, 12f))),

        // The Hollowed: Doomward's undead, in a person's frame.
        new("hollowed-footman", "Hollowed Footman", WalkerShape.Person),
        new("hollowed-hexer", "Hollowed Hexer", WalkerShape.Person),
        new("hollowed-sapper", "Hollowed Sapper", WalkerShape.Person),

        // The vault's stone and gold guardians.
        new("vault-construct", "Vault Construct",
            Standing(72, 68, figure: new(32f, 58f), shadow: new(30f, 7f), footprint: new(22f, 7f))),
    };

    private static readonly Dictionary<string, Creature> ById = new();

    /// <summary>Indexes the table and checks every row.</summary>
    /// <remarks>Throws on purpose so a bad row shows up at startup.</remarks>
    static Creatures()
    {
        foreach (Creature creature in Table)
        {
            if (string.IsNullOrWhiteSpace(creature.Name))
                throw new InvalidOperationException($"Creature {creature.Id} has no name.");
            if (creature.Shape.Problem() is string problem)
                throw new InvalidOperationException($"Creature {creature.Id} {problem}.");
            if (!ById.TryAdd(creature.Id, creature))
                throw new InvalidOperationException($"Two creatures are called {creature.Id}.");
        }
    }

    /// <summary>Every creature id in table order, for error messages.</summary>
    public static IEnumerable<string> Ids
    {
        get
        {
            foreach (Creature creature in Table) yield return creature.Id;
        }
    }

    /// <summary>Returns a creature by id, or null if there isn't one.</summary>
    public static Creature Get(string id) => ById.GetValueOrDefault(id ?? string.Empty);

    /// <summary>Frame shape for a creature, feet centered at the bottom and FeetLift up.</summary>
    /// <param name="width">Frame width, in art pixels.</param>
    /// <param name="height">Frame height, in art pixels.</param>
    /// <param name="figure">Click box: width, and height up from the feet.</param>
    /// <param name="shadow">Shadow width and height.</param>
    /// <param name="footprint">Blocked floor: width, and depth up from the feet.</param>
    private static WalkerShape Standing(int width, int height, Vector2 figure, Vector2 shadow, Vector2 footprint) =>
        new(new Point(width, height), new Vector2(width / 2f, height - FeetLift), figure, shadow, footprint);
}
