using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using LegendQuest.Items;
using LegendQuest.Rules;

namespace LegendQuest.Characters;

/// <summary>
/// A party member: identity, class, HP, equipment, look and position.
/// </summary>
/// <remarks>
/// Plain data saved as is. The sprite that walks them around a map is separate and gets made from
/// this when the map loads. Equipment is item ids by slot, and all gear bonuses are computed from
/// it when asked for, so nothing gets out of sync. Approval and conditions get their fields once
/// those systems exist.
/// </remarks>
public class PartyMember
{
    /// <summary>Base HP at level 1 before Constitution and class (10-classes.md §1.4).</summary>
    public const int FirstLevelHp = 10;

    /// <summary>HP gained per level after the first, before Constitution.</summary>
    public const int LevelHp = 7;

    /// <summary>Internal id: you, or one of the companions in Origins.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Their class.</summary>
    public ClassId Class { get; set; }

    /// <summary>
    /// Every class they know with the class points (CP) earned in it (10-classes.md §1.3). Their own
    /// class doesn't need an entry. Without one it's at the rank they joined at (ClassRanks.JoiningRank).
    /// </summary>
    /// <remarks>Saved by class name, like Class.</remarks>
    public Dictionary<ClassId, int> ClassPoints { get; set; } = new();

    /// <summary>Rank in their equipped class, 1 to 10.</summary>
    [JsonIgnore]
    public int Rank => RankIn(Class);

    /// <summary>Level, 1 to LevelTable.MaxLevel. Changed by Leveling.</summary>
    public int Level { get; set; } = 1;

    /// <summary>XP toward the next level. LevelTable.ToNext levels them up and the rest carries over.</summary>
    public int Xp { get; set; }

    /// <summary>The six ability scores.</summary>
    public AbilityScores Scores { get; set; } = new();

    /// <summary>Current HP.</summary>
    public int Hp { get; set; }

    /// <summary>Equipped items by slot, as ItemCatalog ids. A missing slot is empty.</summary>
    /// <remarks>Change it with Equip, Unequip and PutOn, which handle the hands and keep HP in range.</remarks>
    public Dictionary<EquipmentSlot, string> Equipment { get; set; } = new();

    /// <summary>How they look.</summary>
    public CharacterLook Look { get; set; } = new();

    /// <summary>Pronouns used in dialogue. Only the Soul-Bound's are ever read.</summary>
    public Pronouns Pronouns { get; set; }

    /// <summary>Feet x position on the map, in world pixels.</summary>
    public float X { get; set; }

    /// <summary>Feet y position on the map, in world pixels.</summary>
    public float Y { get; set; }

    /// <summary>Facing direction.</summary>
    public Direction Facing { get; set; }

    /// <summary>Max HP.</summary>
    /// <remarks>
    /// 10-classes.md §1.4: 10 plus the Constitution modifier at level 1, and 7 plus it each level
    /// after, with the class's HpModifier applied (rounded), minimum 1. Then gear bonuses are added.
    /// </remarks>
    [JsonIgnore]
    public int MaxHp
    {
        get
        {
            int constitution = Scores.Modifier(Ability.Constitution);
            int levels = Math.Clamp(Level, 1, LevelTable.MaxLevel) - 1;
            int fromLevel = FirstLevelHp + constitution + levels * (LevelHp + constitution);
            int most = Math.Max(1, (int)Math.Round(fromLevel * (100 + ClassCatalog.Get(Class).HpModifier) / 100.0 * Combat.DifficultyRules.PartyHpScale, MidpointRounding.AwayFromZero));
            foreach (ItemDefinition item in Worn) most += item.MaxHpBonus;
            return most;
        }
    }

    /// <summary>Everything they have equipped.</summary>
    [JsonIgnore]
    public IEnumerable<ItemDefinition> Worn
    {
        get
        {
            foreach (string id in Equipment.Values) yield return ItemCatalog.Get(id);
        }
    }

    /// <summary>X and Y together.</summary>
    [JsonIgnore]
    public Vector2 Feet
    {
        get => new(X, Y);
        set
        {
            X = value.X;
            Y = value.Y;
        }
    }

    /// <summary>The item in a slot, or null if it's empty.</summary>
    public ItemDefinition WornIn(EquipmentSlot slot) => Equipment.TryGetValue(slot, out string id) ? ItemCatalog.Get(id) : null;

    /// <summary>Equips an item, removing whatever is in the way.</summary>
    /// <remarks>
    /// A two-handed weapon clears the off hand, and an off-hand item removes a two-handed weapon.
    /// Proficiency isn't checked: like 5e, anyone can use anything but pays for it in combat. HP drops
    /// if max HP does.
    /// </remarks>
    /// <param name="id">The item. Must exist and fit the slot.</param>
    /// <param name="slot">Where it goes. ItemDefinition.SlotOn gives the right slot.</param>
    /// <returns>Removed items, to go back in the bag.</returns>
    public List<string> Equip(string id, EquipmentSlot slot)
    {
        ItemDefinition item = ItemCatalog.Get(id);
        if (!item.Fits(slot)) throw new ArgumentException($"{id} doesn't go in the {slot} slot.", nameof(slot));

        var off = new List<string>();
        TakeOff(slot, off);
        if (slot == EquipmentSlot.MainHand && item.Has(WeaponProperty.TwoHanded)) TakeOff(EquipmentSlot.OffHand, off);
        if (slot == EquipmentSlot.OffHand && WornIn(EquipmentSlot.MainHand)?.Has(WeaponProperty.TwoHanded) == true) TakeOff(EquipmentSlot.MainHand, off);

        Equipment[slot] = id;
        KeepHpInRange();
        return off;
    }

    /// <summary>Removes whatever is in a slot.</summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The removed item, to go back in the bag, or null if the slot was empty.</returns>
    public string Unequip(EquipmentSlot slot)
    {
        if (!Equipment.Remove(slot, out string id)) return null;
        KeepHpInRange();
        return id;
    }

    /// <summary>Replaces all their equipment with a kit: their class's when created, or a companion's own.</summary>
    /// <remarks>Each item goes where SlotOn puts it, so a second light weapon goes in the off hand. The old equipment is discarded, not put in the bag.</remarks>
    /// <param name="kit">Item ids, all wearable. ClassDefinition.KitProblem checks a kit.</param>
    public void PutOn(IReadOnlyList<string> kit)
    {
        Equipment.Clear();
        foreach (string id in kit)
        {
            EquipmentSlot? slot = ItemCatalog.Get(id).SlotOn(Equipment);
            Equip(id, slot ?? throw new ArgumentException($"{id} isn't something you wear.", nameof(kit)));
        }
    }

    /// <summary>Removes whatever is in a slot and adds it to a list.</summary>
    private void TakeOff(EquipmentSlot slot, List<string> off)
    {
        if (Equipment.Remove(slot, out string id)) off.Add(id);
    }

    /// <summary>Whether they know a class: their own, or one they've learned.</summary>
    public bool Knows(ClassId id) => id == Class || ClassPoints.ContainsKey(id);

    /// <summary>Class points in a class. For their own class with no entry, the points for the rank they joined at. 0 for an unknown class.</summary>
    public int PointsIn(ClassId id) =>
        ClassPoints.TryGetValue(id, out int points) ? points : id == Class ? Combat.ClassRanks.PointsFor(Combat.ClassRanks.JoiningRank(Id)) : 0;

    /// <summary>Rank in a class, 1 to 10 (1 if unknown).</summary>
    public int RankIn(ClassId id) => Combat.ClassRanks.RankOf(PointsIn(id));

    /// <summary>Learns a class at rank 1 if they don't know it yet (from a trainer or a book).</summary>
    public void Learn(ClassId id)
    {
        if (!ClassPoints.ContainsKey(id)) ClassPoints[id] = id == Class ? PointsIn(id) : 0;
    }

    /// <summary>Adds class points to their equipped class (from a fight, a trial, or a script's cp +n).</summary>
    public void AddClassPoints(int points) => ClassPoints[Class] = Math.Max(0, PointsIn(Class) + points);

    /// <summary>Lowers HP to max HP if removing something lowered it.</summary>
    private void KeepHpInRange() => Hp = Math.Min(Hp, MaxHp);
}
