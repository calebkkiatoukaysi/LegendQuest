namespace LegendQuest;

/// <summary>
/// What a conversation effect does to the game.
/// </summary>
public enum EffectKind
{
    /// <summary>Sets a flag.</summary>
    SetFlag,

    /// <summary>Clears a flag.</summary>
    ClearFlag,

    /// <summary>Adds to a meter (negative to subtract), clamped to its range.</summary>
    AddMeter,

    /// <summary>Sets a meter to a number.</summary>
    SetMeter,

    /// <summary>Gives gold.</summary>
    Gold,

    /// <summary>Gives a key item.</summary>
    GiveItem,

    /// <summary>Takes a key item away.</summary>
    TakeItem,

    /// <summary>Changes the current objective.</summary>
    Objective,

    /// <summary>Someone joins the party, or waits at camp if it's full. Someone already waiting joins once there's room.</summary>
    Recruit,

    /// <summary>Someone waiting at camp swaps places with a party companion. The id is "waiting member", both origin ids. Used by the camp's offer and by scripts.</summary>
    Swap,

    /// <summary>Sets the voice you talk in.</summary>
    Voice,

    /// <summary>Travels to another map when the conversation ends. The id is "map spawn".</summary>
    Travel,

    /// <summary>Opens a shop when the conversation ends. The id is the shop's ShopCatalog id.</summary>
    Shop,

    /// <summary>Starts a fight on the current map when the conversation ends. The id is the encounter's EncounterCatalog id.</summary>
    Fight,

    /// <summary>A long rest for everyone in the party and at camp: full HP. The id is the rest kind.</summary>
    Rest,

    /// <summary>Someone leaves the party or camp for a while. They stay in the save, but can't be picked, talked to or taken into a fight until they're back.</summary>
    Leave,

    /// <summary>Someone who left comes back, into the party even if it's full.</summary>
    Rejoin,

    /// <summary>Experience for everyone, in the party, at camp and away (xp +n). Leveling handles any level-ups.</summary>
    Experience,

    /// <summary>A support in the current fight stops acting (support-off). The id is the support's. Only in a fight interlude.</summary>
    SupportOff,

    /// <summary>More foes join the current fight (fight-add). The id is their EnemyCatalog id, the amount is how many. Only in a fight interlude.</summary>
    FightAdd,

    /// <summary>A guest joins the party's side in the current fight (fight-guest). The id is an origin or EnemyCatalog id. Only in a fight interlude.</summary>
    FightGuest,

    /// <summary>Adds an item to the bag (loot). The id is its ItemCatalog id, the amount is how many.</summary>
    Loot,

    /// <summary>Opens the class trainer's screen when the conversation ends (train). The id is the trainer's TrainerCatalog id.</summary>
    Train,

    /// <summary>Gives class points to the equipped class of the character you control (cp +n).</summary>
    ClassPoints,
}
