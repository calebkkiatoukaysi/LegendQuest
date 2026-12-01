namespace LegendQuest;

/// <summary>
/// Every ability in a fight: common actions, each class's level-1 kit, and enemy abilities.
/// Enemies list theirs in EnemyDefinition.Abilities. The real-time engine checks it for
/// Multiattack, Pack Tactics and Sneak Attack. SkillCatalog has the moves.
/// </summary>
/// <remarks>
/// In hotbar order: common actions, then each class in ClassId order, then enemies. The ability
/// icons in Content/Combat use this order too, so add new ones at the end. Names are from the
/// SRD 5.1 where it has one.
/// </remarks>
public enum AbilityId
{
    // Common actions.

    /// <summary>One attack with the weapon in the main hand, or a foe's attacks.</summary>
    Attack,

    /// <summary>A bonus-action attack with a light weapon in the off hand, after attacking with a light one in the main hand.</summary>
    OffHandAttack,

    /// <summary>Not in any kit since fights moved to rows. Kept for its icon slot.</summary>
    Dash,

    /// <summary>Leaving the front row doesn't provoke opportunity attacks this turn. Not in any kit since fights moved to rows.</summary>
    Disengage,

    /// <summary>Attacks against you have disadvantage until your next turn.</summary>
    Dodge,

    /// <summary>Gets a Downed ally back up with 1 HP, or gives an ally advantage on their next attack.</summary>
    Help,

    /// <summary>Drinks a healing potion from the party bag as a bonus action.</summary>
    DrinkPotion,

    /// <summary>Throws a flask of alchemist's fire from the party bag.</summary>
    ThrowAlchemistsFire,

    /// <summary>You and the Soul-Bound hit one foe together: an automatic hit with both weapons plus radiant damage.</summary>
    SoulLinkStrike,

    // Fighter.

    /// <summary>Bonus action that heals 1d10 + level. Once per short rest.</summary>
    SecondWind,

    /// <summary>Defense fighting style: +1 AC while wearing armor.</summary>
    Defence,

    // Rogue.

    /// <summary>Extra 1d6 once per turn with a finesse or ranged weapon, if the attack has advantage, an ally hit the target this round, or the target is Marked or Prone.</summary>
    SneakAttack,

    /// <summary>Cunning Action: Dash as a bonus action. Not in any kit since fights moved to rows. Kept for its icon slot.</summary>
    CunningDash,

    /// <summary>Cunning Step: a free Shift that provokes no attacks, plus Dodge, as a bonus action.</summary>
    CunningDisengage,

    // Cleric.

    /// <summary>Radiant damage on a foe that fails a Dexterity save. Cantrip.</summary>
    SacredFlame,

    /// <summary>Bonus-action heal at range.</summary>
    HealingWord,

    /// <summary>Bigger heal by touch.</summary>
    CureWounds,

    // Wizard.

    /// <summary>Throws a mote of fire at a foe. Cantrip.</summary>
    FireBolt,

    /// <summary>Cold beam that slows the target. Cantrip.</summary>
    RayOfFrost,

    /// <summary>Three force darts that always hit.</summary>
    MagicMissile,

    // Paladin.

    /// <summary>Pool of healing by touch, spent 1 HP at a time.</summary>
    LayOnHands,

    /// <summary>Protection fighting style: with a shield up, a reaction that gives disadvantage to an attack on someone next to you.</summary>
    Protection,

    // Druid (also gets Healing Word).

    /// <summary>Throws a flame from the hand. Cantrip.</summary>
    ProduceFlame,

    /// <summary>Vines that restrain everyone in an area.</summary>
    Entangle,

    // Warlock.

    /// <summary>A beam of force. Cantrip.</summary>
    EldritchBlast,

    /// <summary>Curse: extra 1d6 necrotic on every hit against the target.</summary>
    Hex,

    // Bard (also gets Healing Word).

    /// <summary>Magic insult: psychic damage and disadvantage on the target's next attack. Cantrip.</summary>
    ViciousMockery,

    /// <summary>Gives an ally a d6 to add to an attack or save.</summary>
    BardicInspiration,

    // Foes.

    /// <summary>The Attack action makes all of the foe's attacks, not just one.</summary>
    Multiattack,

    /// <summary>Advantage against a front-row target when an ally of the foe is in its own front row.</summary>
    PackTactics,

    /// <summary>A melee hit knocks the target Prone unless it passes a Strength save.</summary>
    Trip,

    /// <summary>Bonus-action smoke cloud: the foe Dodges and Disengages until its next turn.</summary>
    SmokeBomb,

    /// <summary>Thrown blasting powder: fire damage to everyone near where it lands.</summary>
    BlastingCharge,

    /// <summary>Thorns burst from the Thornmother into the row in front of her.</summary>
    ThornBurst,

    // Common again. The hotbar shows it next to Drink Potion.

    /// <summary>Drinks an elixir of focus from the party bag as a bonus action. Restores a spent spell slot.</summary>
    DrinkElixir,

    // Rogue again. The first skill that can reach past the front row.

    /// <summary>A weapon strike on any foe, front or back row.</summary>
    Backstab,
}
