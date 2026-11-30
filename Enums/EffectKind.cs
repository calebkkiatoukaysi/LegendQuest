namespace LegendQuest;

/// <summary>
/// What an effect in a conversation does to the game.
/// </summary>
public enum EffectKind
{
    /// <summary>Sets a flag.</summary>
    SetFlag,

    /// <summary>Clears a flag.</summary>
    ClearFlag,

    /// <summary>Adds to a meter (or takes away, with a negative amount), kept inside its range.</summary>
    AddMeter,

    /// <summary>Sets a meter to a number.</summary>
    SetMeter,

    /// <summary>Hands over gold.</summary>
    Gold,

    /// <summary>Hands over a key item.</summary>
    GiveItem,

    /// <summary>Takes a key item away.</summary>
    TakeItem,

    /// <summary>Changes what you're to do next.</summary>
    Objective,

    /// <summary>Someone joins the party, or waits at camp if it's full. Someone already waiting comes along once there's room.</summary>
    Recruit,

    /// <summary>Someone waiting at camp takes a companion's place in the party, and the companion waits in their seat: the id is "waiting member", both origin ids. The camp's offer does it, and so can a script.</summary>
    Swap,

    /// <summary>Picks the voice you talk in.</summary>
    Voice,

    /// <summary>Takes the party to another map once the conversation's over: the id is "map spawn".</summary>
    Travel,

    /// <summary>Opens a shop once the conversation's over: the id is the shop's, in ShopCatalog.</summary>
    Shop,

    /// <summary>Starts a fight once the conversation's over, on the map it's on: the id is the encounter's, in EncounterCatalog.</summary>
    Fight,

    /// <summary>A long rest for everyone, in the party and waiting at camp: hit points full. The id is the kind of rest.</summary>
    Rest,

    /// <summary>Someone goes away for a while, out of the party or the camp: kept in the save, but nobody can pick them, talk to them or take them into a fight until they're back.</summary>
    Leave,

    /// <summary>Someone who went away comes back, into the party even if it's full.</summary>
    Rejoin,

    /// <summary>Experience for everyone, in the party, at camp and away (xp +n): the amount's how much, and Leveling takes them up the levels it reaches.</summary>
    Experience,

    /// <summary>A support in the fight that's going stops acting (support-off): the id is the support's. Only in a fight's interlude.</summary>
    SupportOff,

    /// <summary>More foes join the fight that's going (fight-add): the id is their EnemyCatalog id and the amount how many. Only in a fight's interlude.</summary>
    FightAdd,

    /// <summary>A guest joins the party's side of the fight that's going (fight-guest): the id is an origin or an EnemyCatalog id. Only in a fight's interlude.</summary>
    FightGuest,

    /// <summary>Puts something from the item catalogue in the bag (loot): the id is its ItemCatalog id and the amount how many.</summary>
    Loot,

    /// <summary>The class trainer's screen opens once the talking's done (train): the id is the trainer's, in TrainerCatalog.</summary>
    Train,

    /// <summary>Class points to the equipped class of whoever you're controlling (cp +n): the amount's how many.</summary>
    ClassPoints,
}
