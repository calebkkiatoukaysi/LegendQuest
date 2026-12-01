namespace LegendQuest;

/// <summary>
/// Every sound effect. The file is the name in kebab case under Content/Sfx, so MenuMove is
/// Sfx/menu-move.
/// </summary>
/// <remarks>Grouped by where you hear them. If you rename one, also rename its file and its line in Content.mgcb.</remarks>
public enum Sfx
{
    // Menus.

    /// <summary>Moving the cursor to another button.</summary>
    MenuMove,

    /// <summary>Pressing a button.</summary>
    MenuConfirm,

    /// <summary>Backing out of a menu.</summary>
    MenuBack,

    /// <summary>Changing a value with left or right in the options.</summary>
    OptionChange,

    /// <summary>Opening the pause menu.</summary>
    Pause,

    // Walking.

    /// <summary>A step on something hard. Pitch and pan vary each step.</summary>
    FootstepStone,

    /// <summary>A step on grass or dirt.</summary>
    FootstepGrass,

    // Interacting.

    /// <summary>A door opening.</summary>
    Door,

    /// <summary>Trying a locked door.</summary>
    DoorLocked,

    /// <summary>A chest opening.</summary>
    Chest,

    /// <summary>A lever being pulled.</summary>
    Lever,

    /// <summary>Picking something up. Only coins for now.</summary>
    Pickup,

    /// <summary>A waypoint stone activating the first time it's found.</summary>
    Waypoint,

    // Conversations.

    /// <summary>The d20 rolling across the panel.</summary>
    DiceRoll,

    /// <summary>A check passing.</summary>
    CheckPass,

    /// <summary>A check failing.</summary>
    CheckFail,

    /// <summary>A companion approves of what you said.</summary>
    Approve,

    /// <summary>A companion disapproves.</summary>
    Disapprove,

    // The story.

    /// <summary>One heartbeat, then two: the Prologue title card.</summary>
    Heartbeat,

    /// <summary>A ship's alarm bell.</summary>
    ShipBell,

    /// <summary>A gloomfang howl in the trees, and another answering.</summary>
    WolfHowl,

    /// <summary>The black crystal's hum: a deep, wrong sound that pulses three times.</summary>
    CrystalPulse,

    /// <summary>Distant war horns: the Hollowed are coming.</summary>
    WarHorn,

    /// <summary>A bow firing and the arrow flying off.</summary>
    Bowshot,

    /// <summary>A coin flipped and caught, or pay counted out.</summary>
    Coin,

    // Fighting.

    /// <summary>A blade hit.</summary>
    SwordHit,

    /// <summary>A missed attack: just a whoosh.</summary>
    Miss,

    /// <summary>A critical hit: a harder hit with a boom under it and Steel's call on chimes.</summary>
    Crit,

    /// <summary>A blunt hit: a mace, hammer or fist.</summary>
    Thud,

    /// <summary>A hit blocked by a shield.</summary>
    Shield,

    /// <summary>A bow shot in a fight. Shorter and tighter than Bowshot, which is for the story.</summary>
    Bow,

    /// <summary>A spell cast.</summary>
    Cast,

    /// <summary>Fire catching and roaring: a fire bolt hit, or alchemist's fire.</summary>
    Fire,

    /// <summary>Frost spreading: a ray of frost hit.</summary>
    Frost,

    /// <summary>Someone healed.</summary>
    Heal,

    /// <summary>Drinking a potion.</summary>
    Potion,

    /// <summary>The Soul-Link: two heartbeats syncing and two voices meeting as the duo strike together.</summary>
    SoulLink,

    /// <summary>Your turn starts: Steel's call played fast on plucked strings.</summary>
    TurnStart,

    /// <summary>A party member goes down, then one heartbeat after: down, not dead.</summary>
    Downed,

    /// <summary>Something dies.</summary>
    Death,

    /// <summary>Fight won: Steel's call on trumpet over horns.</summary>
    Victory,

    /// <summary>Party wiped: the call played upside down, with a choir and a big bell.</summary>
    GameOver,

    // Gear and shops.

    /// <summary>Equipping gear: leather, a buckle, a bit of mail.</summary>
    Equip,

    /// <summary>Buying something: a purse set down and a coin on the counter.</summary>
    Buy,
}
