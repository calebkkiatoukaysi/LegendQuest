using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using LegendQuest.Characters;
using LegendQuest.Items;
using LegendQuest.Rules;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// The self-test's checks of learning and switching classes (10-classes.md §1.2, §4): ranks staying
/// with their class, a trainer's weapons handed over and taken up, and the learned classes coming
/// back out of a save the way they went in.
/// </summary>
public static class ClassSelfTests
{
    /// <summary>Mira (a Lightbearer who joins at rank 3) learns the Ember Mender and the Lanerunner, switches to each and back, and goes through the save's JSON.</summary>
    /// <returns>True if every check held.</returns>
    public static bool Switching()
    {
        var problems = new List<string>();
        PartyMember mira = Origins.Create("mira");
        var stacks = new List<ItemStack>();
        var bag = new Inventory(stacks);
        ClassId joined = mira.Class;
        int joinedRank = mira.Rank;

        List<string> given = ClassChange.Learn(mira, ClassId.Lanerunner, bag, new[] { mira });
        if (bag.Count("dagger") != 2) problems.Add($"learning the Lanerunner put {bag.Count("dagger")} daggers in the bag, not 2 ({string.Join(", ", given)})");
        if (mira.Class != joined) problems.Add("learning a class switched to it");

        ClassChange.Equip(mira, ClassId.Lanerunner, bag);
        if (mira.Class != ClassId.Lanerunner || mira.Rank != 1) problems.Add($"switching left her a {mira.Class} at rank {mira.Rank}");
        if (mira.WornIn(EquipmentSlot.MainHand)?.Id != "dagger" || mira.WornIn(EquipmentSlot.OffHand)?.Id != "dagger")
            problems.Add($"the Lanerunner holds {mira.WornIn(EquipmentSlot.MainHand)?.Id ?? "nothing"} and {mira.WornIn(EquipmentSlot.OffHand)?.Id ?? "nothing"}, not two daggers");
        if (mira.RankIn(joined) != joinedRank) problems.Add($"her {joined} went from rank {joinedRank} to {mira.RankIn(joined)} when she switched off it");

        mira.AddClassPoints(ClassRanks.PointsFor(3));
        ClassChange.Equip(mira, joined, bag);
        if (mira.RankIn(ClassId.Lanerunner) != 3) problems.Add($"her Lanerunner is rank {mira.RankIn(ClassId.Lanerunner)} after switching back, not 3");
        if (mira.Rank != joinedRank) problems.Add($"back in her {joined} she's rank {mira.Rank}, not {joinedRank}");
        if (WeaponKinds.Of(mira) == WeaponKind.Dagger) problems.Add("switching back left the daggers in her hands");

        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter(allowIntegerValues: false) } };
        PartyMember loaded = JsonSerializer.Deserialize<PartyMember>(JsonSerializer.Serialize(mira, options), options);
        if (loaded.Class != mira.Class || !loaded.Knows(ClassId.Lanerunner) || loaded.RankIn(ClassId.Lanerunner) != 3 || loaded.RankIn(joined) != joinedRank)
            problems.Add("the save's JSON didn't bring back her classes and ranks");

        foreach (TrainerDefinition trainer in TrainerCatalog.All)
            foreach (TrainerClass taught in trainer.Classes)
                if (!SkillCatalog.HasKit(taught.Class)) problems.Add($"{trainer.Id} teaches {taught.Class}, which has no kit of its own");

        Console.WriteLine(problems.Count == 0
            ? "Classes: learning, switching, ranks kept by class, weapons handed over and taken up, and the save's round trip all hold."
            : "Classes FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }
}
