using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LegendQuest.Characters;

/// <summary>
/// What gear art is in people.json for --validate: what's still missing (notes, since ChatGPT's art
/// comes in over time) and broken data that has to fail.
/// </summary>
internal static class GearReport
{
    private static readonly string[] Bases = { "male", "female" };
    private static readonly string[] Shapes = { "dagger", "shortsword", "longsword", "rapier", "scimitar", "axe", "greatsword", "hammer", "mace", "staff", "spear", "bow", "crossbow" };
    private static readonly string[] ShieldShapes = { "round", "heater" };
    private static readonly string[] HelmKinds = { "cap", "full", "circlet" };
    private const int Angles = 16, HeroPortraits = 12;

    /// <summary>Checks the gear art PeopleArt has read.</summary>
    /// <returns>Notes on what's missing, and problems that must fail validation.</returns>
    public static (List<string> Notes, List<string> Problems) Check()
    {
        var notes = new List<string>();
        var problems = new List<string>();

        foreach (string onBase in Bases)
        {
            string[] missing = HeroGear.Looks.Where(l => !PeopleArt.Looks.ContainsKey(l + "-" + onBase)).ToArray();
            if (missing.Length > 0) notes.Add($"{missing.Length} of {HeroGear.Looks.Length} {onBase} looks not painted yet ({string.Join(", ", missing)})");
            foreach (string look in HeroGear.Looks)
                if (PeopleArt.Looks.TryGetValue(look + "-" + onBase, out PeopleArt.SheetInfo info))
                {
                    string[] sets = new[] { "moves" }.Concat(HeroGear.Sets).Where(s => !info.Sets.Contains(s)).ToArray();
                    if (sets.Length > 0) notes.Add($"look {look}-{onBase} has no {string.Join(" or ", sets)} sheet yet");
                }
        }
        string[] weapons = Shapes.Where(s => !PeopleArt.Weapons.ContainsKey(s)).ToArray();
        if (weapons.Length > 0) notes.Add($"{weapons.Length} of {Shapes.Length} weapons not painted yet");
        string[] shields = ShieldShapes.Where(s => !PeopleArt.Shields.ContainsKey(s)).ToArray();
        if (shields.Length > 0) notes.Add($"{shields.Length} of {ShieldShapes.Length} shields not painted yet");
        string[] helms = HelmKinds.SelectMany(k => Bases.Select(b => k + "-" + b)).Where(h => !PeopleArt.Helms.ContainsKey(h)).ToArray();
        if (helms.Length > 0) notes.Add($"{helms.Length} of {HelmKinds.Length * Bases.Length} helmets not painted yet");
        int armour = PortraitArmour();
        if (armour < HeroGear.Looks.Length * HeroPortraits) notes.Add($"{armour} of {HeroGear.Looks.Length * HeroPortraits} portrait armour layers painted");

        // A look whose cut fight set has no grip anywhere can't hold anything.
        foreach ((string id, PeopleArt.SheetInfo info) in PeopleArt.Looks)
            for (int s = 0; s < HeroGear.Sets.Length; s++)
            {
                if (!info.Sets.Contains(HeroGear.Sets[s])) continue;
                int first = 8 * (s + 1);
                bool any = info.Grips is not null && Enumerable.Range(first, 8).Any(f => f < info.Grips.Length && info.Grips[f] is not null);
                if (!any) problems.Add($"people.json: look {id} has a {HeroGear.Sets[s]} sheet with no grips");
            }
        foreach ((string shape, PeopleArt.GearInfo info) in PeopleArt.Weapons)
            if (info.Grips.Length != Angles) problems.Add($"people.json: weapon {shape} has {info.Grips.Length} angles, not {Angles}");
        return (notes, problems);
    }

    /// <summary>How many portrait armour layers people.json lists.</summary>
    private static int PortraitArmour()
    {
        if (PeopleArt.Portraits is not JsonElement portraits || !portraits.TryGetProperty("armour", out JsonElement armour)) return 0;
        return armour.ValueKind switch
        {
            JsonValueKind.Array => armour.GetArrayLength(),
            JsonValueKind.Object => armour.EnumerateObject().Count(),
            _ => 0,
        };
    }
}
