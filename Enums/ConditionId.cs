namespace LegendQuest;

/// <summary>
/// Conditions a fight can put on someone. Each shows as an icon on the party strip and the
/// initiative bar, in this order.
/// </summary>
/// <remarks>
/// From the SRD 5.1, cut down to what the level-1 kits and current enemies can cause. Helped and
/// Mocked are added so the Help action's advantage and Vicious Mockery's disadvantage show up.
/// Add new ones at the end.
/// </remarks>
public enum ConditionId
{
    /// <summary>At 0 HP and out of the fight. A party member rolls death saves until healed, helped up, stable or dead.</summary>
    Downed,

    /// <summary>On the ground: melee attacks against them have advantage, ranged attacks disadvantage, and their own attacks disadvantage. Standing up uses their Shift.</summary>
    Prone,

    /// <summary>Can't Shift on their next turn (Ray of Frost).</summary>
    Slowed,

    /// <summary>Leaving the front row doesn't provoke opportunity attacks for the rest of this turn.</summary>
    Disengaged,

    /// <summary>Attacks against them have disadvantage and their Dexterity saves have advantage until the start of their next turn.</summary>
    Dodging,

    /// <summary>Held in place: no Shift, attacks against them have advantage, theirs have disadvantage. A Strength save at the end of each of their turns ends it (Entangle).</summary>
    Restrained,

    /// <summary>Cursed: whoever hexed them deals an extra 1d6 necrotic on every hit.</summary>
    Hexed,

    /// <summary>Has a bardic inspiration die. It's added to the first attack roll or save that fails by no more than the die can make up.</summary>
    Inspired,

    /// <summary>Downed but not dying: no more death saves, but out until healed.</summary>
    Stable,

    /// <summary>Being helped: advantage on their next attack roll before the end of their next turn.</summary>
    Helped,

    /// <summary>Hit by Vicious Mockery: disadvantage on their next attack roll before the end of their next turn.</summary>
    Mocked,

    /// <summary>The next attack on them has advantage and removes the mark.</summary>
    Marked,

    /// <summary>Their single-target attacks must target whoever taunted them (the Source) when they can.</summary>
    Taunted,

    /// <summary>On fire: takes the condition's die in fire damage at the start of each of their turns.</summary>
    Burning,

    /// <summary>Takes the condition's die in damage at the start of each of their turns.</summary>
    Bleeding,

    /// <summary>Frozen in time: skips their turns, and only area attacks (any target shape except one foe or one ally) can hit them.</summary>
    Frozen,

    /// <summary>Takes the condition's die in poison damage at the start of each of their turns, and has disadvantage on attacks.</summary>
    Poisoned,

    /// <summary>Skips their turns, and attacks on them have advantage.</summary>
    Stunned,

    /// <summary>Disadvantage on their attacks, and attacks on them have advantage.</summary>
    Blinded,

    /// <summary>Disadvantage on their attacks.</summary>
    Frightened,

    /// <summary>Can't attack whoever charmed them (the Source).</summary>
    Charmed,
}
