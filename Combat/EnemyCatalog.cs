using System;
using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Combat.Realtime;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Story;

namespace LegendQuest.Combat;

/// <summary>
/// Every foe's stat block, by id.
/// </summary>
/// <remarks>
/// Shaped like SRD 5.1 stat blocks but built for these encounters. A level-1 party is fragile and
/// two fights are the duo alone, so early foes are a bit weaker than the SRD's bandits and wolves.
/// Numbers are tuned against CombatSimulator's targets (README, "Combat"): the party's damage per
/// round against the foe's HP, and the foe's damage against theirs. Looks come from Creatures if
/// drawn, otherwise the Cast. Each drops its own LootTableCatalog table with the same id.
///
/// In real time (11-combat.md §5.1) each foe also has an auto attack swing (2.5 s, 2.0 s for quick
/// beasts, 3.0 s for big ones), Multiattack as a combo on one swing, and telegraphed moves by
/// SkillCatalog id (SkillCatalog.Foes.cs). Boss phases (§5.2) are on the stat block. Three
/// real-time levers set the difficulty: HpScale (HP as a multiple of average hit dice),
/// DamageScale (share of rolled damage dealt) and HitShift (added to attack rolls, +10 by default,
/// so hits land more often but lighter and armor matters less). The README's "Tuning" section
/// explains each value. The turn-based engine ignores the real-time fields.
/// </remarks>
public static class EnemyCatalog
{
    private static readonly EnemyDefinition[] Table =
    {
        // P-05, the tutorial: three slow, weak wraiths to learn on. Each takes two hits (13 HP, more
        // than almost any level-1 hit), so both of you hit the same one and the Soul-Link fills twice
        // before the last. Their grasp only does 1d2, so going down takes a lot of bad luck. In real
        // time they swing every 3 s at +4 (not 2 s at +10) with 12x their hit dice. At normal numbers
        // three of them downed a 12 HP Shadowstep or Skald every few seconds, and a Skald and Wildcaller
        // lost the tutorial 3 times in 4. At 8x the fight was over in 17 s, before the lessons had room.
        new()
        {
            Id = "sea-wraith", Name = "Sea-wraith", Creature = "sea-wraith", ArmourClass = 10, HitDice = Dice("3d8"), Speed = 7.5f,
            Scores = new AbilityScores { Strength = 10, Dexterity = 10, Constitution = 10, Intelligence = 6, Wisdom = 10, Charisma = 6 },
            Attacks = new[] { new EnemyAttack("Clammy Grasp", 2, Dice("1d2"), DamageType.Cold, Reach.Melee, WeaponProperty.None) },
            LootTable = "sea-wraith", Xp = 25,
            AttackMs = 3000, Weapon = WeaponKind.Unarmed, Undead = true, HpScale = 12f, HitShift = 4,
        },

        // A1-C1-01: the Red Gulls shaking down Tomas, and their bosun. Still a cudgel brawl, but the
        // Soul-Bound can step back behind you, so thugs take a couple of hits each (2d6+2) and hit a bit
        // better (+2). Grell's hook and cutlass (+5) are the real danger. Both last about twice as long
        // as they did, so the duo can lose the docks now and then. They hit nearly every swing and the
        // thugs swing every 3.5 s, so a leader in leather isn't hit much more often than one in plate.
        new()
        {
            Id = "red-gull-thug", Name = "Red Gull Thug", Cast = "red-gull", ArmourClass = 10, HitDice = Dice("2d6+2"), Speed = 9f,
            Scores = new AbilityScores { Strength = 11, Dexterity = 11, Constitution = 11, Intelligence = 9, Wisdom = 9, Charisma = 10 },
            Attacks = new[] { new EnemyAttack("Cudgel", 2, Dice("1d4"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            LootTable = "red-gull-thug", Xp = 25,
            Weapon = WeaponKind.OneHand, DamageScale = 0.4f, HitShift = 13, HpScale = 12.5f, AttackMs = 3500,
        },
        new()
        {
            Id = "bosun-grell", Name = "Bosun Grell", Cast = "grell", ArmourClass = 12, HitDice = Dice("3d8+3"), Speed = 9f,
            Scores = new AbilityScores { Strength = 13, Dexterity = 10, Constitution = 13, Intelligence = 10, Wisdom = 10, Charisma = 12 },
            Attacks = new[]
            {
                new EnemyAttack("Hook Hand", 5, Dice("1d4+1"), DamageType.Piercing, Reach.Melee, WeaponProperty.None),
                new EnemyAttack("Cutlass", 5, Dice("1d6+1"), DamageType.Slashing, Reach.Melee, WeaponProperty.None),
            },
            Abilities = new[] { AbilityId.Multiattack },
            LootTable = "bosun-grell", Xp = 100,
            Weapon = WeaponKind.Hook, Skills = new[] { "foe-hook-pull" }, DamageScale = 0.36f, HitShift = 10, HpScale = 10f,
        },

        // SQ-Ledger: the Gull who comes out of the back of the warehouse with a belaying pin. Thugs on
        // their own never put the duo down (Grell does that at the docks), so the warehouse needs him.
        new()
        {
            Id = "red-gull-bruiser", Name = "Red Gull Bruiser", Cast = "red-gull", ArmourClass = 11, HitDice = Dice("3d8+3"), Speed = 9f,
            Scores = new AbilityScores { Strength = 14, Dexterity = 10, Constitution = 12, Intelligence = 9, Wisdom = 9, Charisma = 10 },
            Attacks = new[] { new EnemyAttack("Belaying Pin", 4, Dice("1d6+2"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            LootTable = "red-gull-thug", Xp = 75,
            Weapon = WeaponKind.OneHand, DamageScale = 0.8f, HitShift = 9, HpScale = 12f,
        },

        // Side quest foes (SideQuests): the whelps from the culvert into the Flagon's cellar, with rot
        // in their eyes and a nip worse than a summoned pup's; and Fernhollow's charcoal-burners on the
        // Mirewood road with hatchets and a woodaxe. They're no harder than the Red Gulls since they're
        // open from Act 1 chapter 1. Each takes about 15 s to bring down and bites for 1-3, so a side
        // quest is a real fight and not over in ten seconds. Like the Red Gulls they hit nearly every
        // swing but swing slower, so armour decides less.
        new()
        {
            Id = "black-eyed-whelp", Name = "Black-eyed Whelp", Creature = "gloomfang", ArmourClass = 10, HitDice = Dice("2d6+2"), Speed = 12f,
            Scores = new AbilityScores { Strength = 9, Dexterity = 14, Constitution = 11, Intelligence = 3, Wisdom = 12, Charisma = 6 },
            Attacks = new[] { new EnemyAttack("Nip", 3, Dice("1d4"), DamageType.Piercing, Reach.Melee, WeaponProperty.None) },
            Abilities = new[] { AbilityId.PackTactics },
            LootTable = "gloomfang", Xp = 20,
            AttackMs = 2650, Weapon = WeaponKind.Unarmed, Beast = true, DamageScale = 0.65f, HitShift = 12, HpScale = 16f,
        },
        new()
        {
            Id = "highwayman", Name = "Charcoal-burner", Cast = "bandit", ArmourClass = 10, HitDice = Dice("2d6+2"), Speed = 9f,
            Scores = new AbilityScores { Strength = 12, Dexterity = 10, Constitution = 11, Intelligence = 9, Wisdom = 10, Charisma = 9 },
            Attacks = new[] { new EnemyAttack("Hatchet", 2, Dice("1d4"), DamageType.Slashing, Reach.Melee, WeaponProperty.None) },
            LootTable = "red-gull-thug", Xp = 25,
            Weapon = WeaponKind.OneHand, DamageScale = 0.7f, HitShift = 13, HpScale = 13f, AttackMs = 3100,
        },
        new()
        {
            Id = "highwayman-hob", Name = "Hob of Fernhollow", Cast = "bandit", ArmourClass = 11, HitDice = Dice("3d8+3"), Speed = 9f,
            Scores = new AbilityScores { Strength = 13, Dexterity = 10, Constitution = 12, Intelligence = 10, Wisdom = 11, Charisma = 11 },
            Attacks = new[] { new EnemyAttack("Woodaxe", 4, Dice("1d6+1"), DamageType.Slashing, Reach.Melee, WeaponProperty.None) },
            LootTable = "red-gull-thug", Xp = 75,
            Weapon = WeaponKind.OneHand, DamageScale = 0.66f, HitShift = 9, HpScale = 12f,
        },

        // A1-C2: the Mirewood wolves, with black smoke leaking from their eyes. A pack for a level-2
        // party: a few hits each (3d6+3), a real bite (+4, 1d6), Pack Tactics and Trip. Four of them
        // should be able to put the duo down once in a while, so they bite for 1-2 and last longer.
        // They hit nearly every bite, so armour decides less.
        new()
        {
            Id = "gloomfang", Name = "Gloomfang Wolf", Creature = "gloomfang", ArmourClass = 11, HitDice = Dice("3d6+3"), Speed = 12f,
            Scores = new AbilityScores { Strength = 10, Dexterity = 14, Constitution = 11, Intelligence = 3, Wisdom = 12, Charisma = 6 },
            Attacks = new[] { new EnemyAttack("Bite", 4, Dice("1d6"), DamageType.Piercing, Reach.Melee, WeaponProperty.None) },
            Abilities = new[] { AbilityId.PackTactics, AbilityId.Trip },
            LootTable = "gloomfang", Xp = 25,
            AttackMs = EnemyDefinition.QuickSwingMs, Weapon = WeaponKind.Unarmed, Skills = new[] { "foe-trip" }, Beast = true, DamageScale = 0.35f, HpScale = 9.5f, HitShift = 11,
        },

        // The Thornmother's whelps, called in during her second phase. Half-grown, a nip instead of a
        // bite, and no loot. They last a few seconds more than they did, so the back row has to deal
        // with them. They nip every 5 s but nearly always hit: at 2 s and +3 they only ever hurt the
        // lightly armoured, and a party with nobody in plate lost to them.
        new()
        {
            Id = "gloomfang-whelp", Name = "Gloomfang Whelp", Creature = "gloomfang", ArmourClass = 10, HitDice = Dice("2d6"), Speed = 12f,
            Scores = new AbilityScores { Strength = 8, Dexterity = 14, Constitution = 10, Intelligence = 3, Wisdom = 12, Charisma = 6 },
            Attacks = new[] { new EnemyAttack("Nip", 3, Dice("1d4"), DamageType.Piercing, Reach.Melee, WeaponProperty.None) },
            Abilities = new[] { AbilityId.PackTactics },
            Xp = 10,
            AttackMs = 5000, Weapon = WeaponKind.Unarmed, HpScale = 4.5f, Beast = true, DamageScale = 0.3f, HitShift = 12,
        },

        // A1-C2-02's boss: the she-bear taken by the crystal, with two attacks a turn and thorns in her
        // hide. She's a boss because she lasts a round or two longer than her attacks alone would need,
        // and her Trip knocks you down so her second attack has advantage and you spend time getting up.
        // In rows she hits less reliably than on the grid (+5) but has a tougher hide. In real time she
        // hits for 2-4 a blow and lasts about 80 s, so the party goes down to her about one time in eight.
        // Her claws go to whoever is beside her (SpreadsCombo), so one fighter doesn't take every blow:
        // with nobody in plate in front, she used to wear the leader down again and again.
        new()
        {
            Id = "thornmother", Name = "The Thornmother", Creature = "thornmother", ArmourClass = 15, HitDice = Dice("12d10+24"), Speed = 9f,
            Scores = new AbilityScores { Strength = 18, Dexterity = 10, Constitution = 15, Intelligence = 3, Wisdom = 12, Charisma = 7 },
            Attacks = new[]
            {
                new EnemyAttack("Bite", 5, Dice("1d8+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.None),
                new EnemyAttack("Claws", 5, Dice("2d4+3"), DamageType.Slashing, Reach.Melee, WeaponProperty.None),
            },
            Abilities = new[] { AbilityId.Multiattack, AbilityId.ThornBurst, AbilityId.Trip },
            LootTable = "thornmother", Xp = 450, Big = true,
            Weapon = WeaponKind.Unarmed, Skills = new[] { "foe-trip" }, Beast = true, HpScale = 12.4f, DamageScale = 0.44f, SpreadsCombo = true,
            Phases = new[]
            {
                new FoePhase(0.66, "Thorns")
                {
                    Bark = "The Thornmother roars, and the den floor cracks around her.", Adds = new[] { "foe-thorn-burst" },
                    Summons = "gloomfang-whelp", SummonCount = 2,
                },
                new FoePhase(0.33, "Enraged")
                {
                    Bark = "Thorns split her hide. She's beyond pain now.", Adds = new[] { "foe-uprooting-charge" }, HastePct = 25,
                    Cooldowns = new Dictionary<string, int> { ["foe-thorn-burst"] = 10000 },
                },
            },
        },

        // A1-C3-02: Doomward's dead attacking Thornbridge. Footmen are the bulk of the raid (and the
        // courier's escort in the guard wave): tough (4d8+4) with heavy rusted blades (1d10+1), so the
        // front row has to hold them. Hexers shoot from the back. Both used to miss plate almost every
        // time (+4 and +1 to hit), so nobody ever went down; now they hit nearly every swing for less.
        new()
        {
            Id = "hollowed-footman", Name = "Hollowed Footman", Creature = "hollowed-footman", ArmourClass = 13, HitDice = Dice("4d8+4"), Speed = 9f,
            Scores = new AbilityScores { Strength = 13, Dexterity = 10, Constitution = 12, Intelligence = 5, Wisdom = 8, Charisma = 5 },
            Attacks = new[] { new EnemyAttack("Rusted Longsword", 3, Dice("1d10+1"), DamageType.Slashing, Reach.Melee, WeaponProperty.None) },
            LootTable = "hollowed-footman", Xp = 50,
            Weapon = WeaponKind.OneHand, Undead = true, Skills = new[] { "foe-overhead-chop" }, HpScale = 7f, DamageScale = 0.34f, HitShift = 12,
        },
        new()
        {
            Id = "hollowed-hexer", Name = "Hollowed Hexer", Creature = "hollowed-hexer", ArmourClass = 11, HitDice = Dice("3d8"), Speed = 9f,
            Scores = new AbilityScores { Strength = 9, Dexterity = 12, Constitution = 10, Intelligence = 13, Wisdom = 11, Charisma = 14 },
            Attacks = new[]
            {
                new EnemyAttack("Ashen Bolt", 3, Dice("1d8"), DamageType.Necrotic, Reach.Ranged, WeaponProperty.Ranged),
                new EnemyAttack("Dagger", 3, Dice("1d4+1"), DamageType.Piercing, Reach.Melee, WeaponProperty.Finesse),
            },
            Abilities = new[] { AbilityId.Hex },
            LootTable = "hollowed-hexer", Xp = 100, Ranged = true,
            Weapon = WeaponKind.Staff, Undead = true, AutoSkill = "foe-ashen-bolt", Skills = new[] { "foe-hex" }, HpScale = 7f, DamageScale = 0.75f, HitShift = 12,
        },

        // A1-C4-02: the Hollowed who tunneled into the vault, and their leader. Sappers are diggers, not
        // soldiers (+3 with a pick), so five of them against four isn't a massacre of anyone in leather.
        // They're dangerous because they're tough (4d8+4) and throw blasting powder over the front row
        // (Blasting Charge). Two more come up through the floor partway in (the encounter's wave), which
        // is what lets them overrun a party with two healers now and then.
        new()
        {
            Id = "hollowed-sapper", Name = "Hollowed Sapper", Creature = "hollowed-sapper", ArmourClass = 12, HitDice = Dice("4d8+4"), Speed = 9f,
            Scores = new AbilityScores { Strength = 14, Dexterity = 11, Constitution = 13, Intelligence = 6, Wisdom = 8, Charisma = 5 },
            Attacks = new[] { new EnemyAttack("Pick", 3, Dice("1d8+2"), DamageType.Piercing, Reach.Melee, WeaponProperty.None) },
            Abilities = new[] { AbilityId.BlastingCharge },
            LootTable = "hollowed-sapper", Xp = 50,
            Weapon = WeaponKind.OneHand, Undead = true, Skills = new[] { "foe-blasting-charge" }, HpScale = 9f, DamageScale = 0.8f, HitShift = 5,
        },
        new()
        {
            Id = "sapper-chief", Name = "Sapper Chief", Creature = "hollowed-sapper", ArmourClass = 14, HitDice = Dice("7d8+14"), Speed = 9f,
            Scores = new AbilityScores { Strength = 16, Dexterity = 11, Constitution = 14, Intelligence = 8, Wisdom = 10, Charisma = 8 },
            Attacks = new[]
            {
                new EnemyAttack("Pick", 4, Dice("1d8+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.None),
                new EnemyAttack("Lantern", 5, Dice("1d6+3"), DamageType.Fire, Reach.Melee, WeaponProperty.None),
            },
            Abilities = new[] { AbilityId.Multiattack, AbilityId.BlastingCharge },
            LootTable = "sapper-chief", Xp = 200,
            Weapon = WeaponKind.OneHand, Undead = true, Skills = new[] { "foe-blasting-charge" }, HpScale = 9f, DamageScale = 0.85f, HitShift = 6,
        },

        // The vault guardians: stone and gold, slow, and very tough.
        new()
        {
            Id = "vault-construct", Name = "Vault Construct", Creature = "vault-construct", ArmourClass = 15, HitDice = Dice("5d10+10"), Speed = 6f,
            Scores = new AbilityScores { Strength = 17, Dexterity = 8, Constitution = 15, Intelligence = 3, Wisdom = 10, Charisma = 1 },
            Attacks = new[] { new EnemyAttack("Gilded Slam", 5, Dice("1d8+3"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            Abilities = new[] { AbilityId.Trip },
            LootTable = "vault-construct", Xp = 200,
            AttackMs = EnemyDefinition.BigSwingMs, Weapon = WeaponKind.Unarmed, Skills = new[] { "foe-trip" },
        },

        // A1-C4-02's duel: Kael, quick and slippery, with a rapier, a dagger, a feint each turn, smoke
        // and decoys. He gives up when hurt enough (YieldsAt), so his HP only sets how long the duel
        // lasts, and there's no loot. One duelist against four in rows only reaches the front, so he's
        // the best blade in Act 1 (+8, 2d8+3 rapier) and tough (16d8+16) until he gets past your front line.
        // Alone he never beat four with two healers, however hard he hit: whoever he dropped was helped
        // up. So his second phase brings three doubles out of the smoke, and the duel can be lost.
        new()
        {
            Id = "kael-duel", Name = "Kael", Cast = "kael", ArmourClass = 15, HitDice = Dice("16d8+16"), Speed = 10.5f,
            Scores = new AbilityScores { Strength = 10, Dexterity = 17, Constitution = 12, Intelligence = 13, Wisdom = 12, Charisma = 15 },
            Attacks = new[]
            {
                new EnemyAttack("Rapier", 8, Dice("2d8+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.Finesse),
                new EnemyAttack("Off-hand Dagger", 8, Dice("1d6+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.Finesse),
                new EnemyAttack("Feint and Stab", 8, Dice("1d6+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.Finesse),
            },
            Abilities = new[] { AbilityId.Multiattack, AbilityId.SneakAttack, AbilityId.SmokeBomb, AbilityId.CunningDisengage },
            Xp = 200,
            Weapon = WeaponKind.OneHand, Combo = 2, Skills = new[] { "foe-feint", "foe-cunning-disengage" }, HpScale = 13f, HitShift = 8, DamageScale = 0.42f,
            Phases = new[]
            {
                new FoePhase(0.6, "Smoke and Mirrors")
                {
                    Bark = "KAEL: Enough fencing. Let's see how you fight blind.", Adds = new[] { "foe-smoke-bomb" },
                    Summons = "kael-decoy", SummonCount = 3,
                },
            },
        },

        // Kael's doubles from his second phase: decoys in his coat with a lighter rapier. They go for
        // whoever's nearest, so the back row has to fight too. No loot.
        new()
        {
            Id = "kael-decoy", Name = "Kael's Double", Cast = "kael", ArmourClass = 13, HitDice = Dice("4d8"), Speed = 10.5f,
            Scores = new AbilityScores { Strength = 10, Dexterity = 17, Constitution = 10, Intelligence = 13, Wisdom = 12, Charisma = 15 },
            Attacks = new[] { new EnemyAttack("Rapier", 6, Dice("1d8+3"), DamageType.Piercing, Reach.Melee, WeaponProperty.Finesse) },
            Weapon = WeaponKind.OneHand, HpScale = 5f, HitShift = 9, DamageScale = 0.88f,
        },

        // Not foes: allies summoned by two class skills (11-combat.md §5.4's Summoned). They fight for
        // the party under the party AI for the rest of the fight. Their HP and damage are on the party's
        // scale (HpScale and DamageScale near 1), so a summon lasts and hits about like a party member.
        // No loot.

        // The Watchblade's Whistle for the Watch: a City Watch guard with cudgel and shield.
        new()
        {
            Id = "watchman", Name = "Watchman", Cast = "watch", ArmourClass = 15, HitDice = Dice("4d8+4"), Speed = 9f,
            Scores = new AbilityScores { Strength = 13, Dexterity = 12, Constitution = 12, Intelligence = 10, Wisdom = 11, Charisma = 10 },
            Attacks = new[] { new EnemyAttack("Cudgel", 4, Dice("1d6+2"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            Weapon = WeaponKind.OneHand, HpScale = 1.4f, DamageScale = 1f,
        },

        // trial-watch (10-classes.md §4.3): one of Hale's sergeants in the yard, fought alone at rank 1
        // with a cudgel. Nonlethal. Built like the Red Gulls but tougher and hitting harder, so Hold the
        // Line and Arrest matter. Two rounds should take about 30 s and be lost now and then.
        new()
        {
            Id = "watch-sergeant", Name = "Watch Sergeant", Cast = "watch", ArmourClass = 13, HitDice = Dice("3d8+3"), Speed = 9f,
            Scores = new AbilityScores { Strength = 14, Dexterity = 11, Constitution = 12, Intelligence = 10, Wisdom = 11, Charisma = 10 },
            Attacks = new[] { new EnemyAttack("Cudgel", 4, Dice("1d6+2"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            Weapon = WeaponKind.OneHand, DamageScale = 0.62f, HitShift = 8, HpScale = 4.5f,
        },
        new()
        {
            Id = "sergeant-brisk", Name = "Sergeant Brisk", Cast = "brisk", ArmourClass = 13, HitDice = Dice("3d8+3"), Speed = 9f,
            Scores = new AbilityScores { Strength = 14, Dexterity = 11, Constitution = 12, Intelligence = 10, Wisdom = 11, Charisma = 10 },
            Attacks = new[] { new EnemyAttack("Cudgel", 4, Dice("1d6+2"), DamageType.Bludgeoning, Reach.Melee, WeaponProperty.None) },
            Weapon = WeaponKind.OneHand, DamageScale = 0.62f, HitShift = 8, HpScale = 4.5f,
        },

        // The Gilded Knight's Call the Order: a Gilded Chapterhouse knight in full plate.
        new()
        {
            Id = "gilded-order-knight", Name = "Knight of the Order", Cast = "royal-guard", ArmourClass = 18, HitDice = Dice("6d8+12"), Speed = 9f,
            Scores = new AbilityScores { Strength = 16, Dexterity = 10, Constitution = 14, Intelligence = 10, Wisdom = 12, Charisma = 14 },
            Attacks = new[] { new EnemyAttack("Longsword", 6, Dice("1d8+3"), DamageType.Slashing, Reach.Melee, WeaponProperty.None) },
            Weapon = WeaponKind.OneHand, HpScale = 1.2f, DamageScale = 1f,
        },
    };

    private static readonly Dictionary<string, EnemyDefinition> ById = new();

    /// <summary>Builds the lookup and checks every stat block.</summary>
    /// <remarks>Throws on purpose, so a stat block that can't fight, or names a missing look or ability, shows up at launch.</remarks>
    static EnemyCatalog()
    {
        foreach (EnemyDefinition row in Table)
        {
            Check(row);
            if (!ById.TryAdd(row.Id, row)) throw new InvalidOperationException($"Two enemies are called {row.Id}.");
        }
    }

    /// <summary>Every stat block, in table order.</summary>
    public static IEnumerable<EnemyDefinition> All => Table;

    /// <summary>True if an enemy with this id exists.</summary>
    public static bool Exists(string id) => ById.ContainsKey(id ?? string.Empty);

    /// <summary>One stat block. The id must exist.</summary>
    public static EnemyDefinition Get(string id) => ById[id];

    /// <summary>Shorthand for parsing dice in the table.</summary>
    private static DiceExpression Dice(string text) => DiceExpression.Parse(text);

    /// <summary>Checks one stat block and throws with the problem if it can't fight.</summary>
    private static void Check(EnemyDefinition row)
    {
        string name = $"Enemy {row.Id}";
        if (string.IsNullOrWhiteSpace(row.Name)) throw new InvalidOperationException($"{name} has no name.");
        if ((row.Creature is null) == (row.Cast is null)) throw new InvalidOperationException($"{name} needs a creature or a cast member to look like, and only one.");
        if (row.Creature is not null && Creatures.Get(row.Creature) is null) throw new InvalidOperationException($"{name} looks like creature {row.Creature}, which isn't in Creatures.");
        if (row.Cast is not null && Cast.Get(row.Cast) is null) throw new InvalidOperationException($"{name} looks like {row.Cast}, who isn't in the Cast.");
        if (row.ArmourClass < 1 || row.HitDice.Average < 1 || row.Speed <= 0f || row.Xp < 0)
            throw new InvalidOperationException($"{name} needs an AC, hit dice and speed above nothing, and no negative XP.");
        if (row.Attacks.Count == 0) throw new InvalidOperationException($"{name} has no attacks.");
        if (row.LootTable is not null && !LootTableCatalog.Exists(row.LootTable))
            throw new InvalidOperationException($"{name} drops loot table {row.LootTable}, which isn't in LootTableCatalog.");

        bool reaches = false;
        foreach (EnemyAttack attack in row.Attacks)
        {
            if (string.IsNullOrWhiteSpace(attack.Name) || attack.Damage.IsNone || attack.Reach == Reach.Weapon)
                throw new InvalidOperationException($"{name} has an attack with no name, damage or reach of its own.");
            reaches |= attack.Reach is Reach.Ranged or Reach.AnyRow;
        }
        if (row.Ranged && !reaches) throw new InvalidOperationException($"{name} fights from range with nothing that reaches past melee.");

        foreach (AbilityId ability in row.Abilities)
            if (AbilityCatalog.IsCommon(ability)) throw new InvalidOperationException($"{name} lists {ability}, which every foe has already.");
    }
}
