namespace LegendQuest;

/// <summary>
/// Which part of the proof run is playing. Goes through the screens in the order a player would.
/// </summary>
/// <remarks>Each stage from Voyage on is one visit to a zone, ending when the party leaves it.</remarks>
public enum ProofStage
{
    /// <summary>The title, options and save slots.</summary>
    Menus,

    /// <summary>New game: the Prologue card, making your character, your voice, the Soul-Bound, the memory and the oath.</summary>
    Creation,

    /// <summary>The Gull's Wager deck at night: walk to the bow, the Prologue voyage, the sea-wraiths, and Questeria at dawn.</summary>
    Voyage,

    /// <summary>The harbor: the ship docking, walking off, the Act 1 card, the Red Gulls and Captain Hale, then through the fish market up to the city.</summary>
    Docks,

    /// <summary>Questeria room by room: the gate plaza, the festival square (path, elder, city gate, Alt, stair, waypoint), the Lantern Market (Fennick's board, badges, zone map), then into the Gilded Flagon.</summary>
    Questeria,

    /// <summary>Inside the Gilded Flagon: the innkeeper's errand, then out the door.</summary>
    Flagon,

    /// <summary>Outside the Flagon again, then over to the festival square and out the city gate.</summary>
    QuesteriaOut,

    /// <summary>The old road: the farmland trigger, then at the fork the chest, sign, zone map, waypoint, and fast travel back to Questeria.</summary>
    Road,

    /// <summary>Back in Questeria from the waypoint, then straight back to the road.</summary>
    QuesteriaAgain,

    /// <summary>The road again from its waypoint, past the cleared fallen tree, and east into the Mirewood.</summary>
    RoadAgain,

    /// <summary>Chapter 2 starts: the Mirewood edge, the gloomfangs, Sera, and on to the quarry entrance.</summary>
    Mirewood,

    /// <summary>The Old Quarry: the roots Sera clears, the courier and his letter, the Thornmother, and the crystal.</summary>
    Quarry,

    /// <summary>The Mirewood night camp, a talk with Sera, and fast travel home from the camp's stone.</summary>
    MirewoodCamp,

    /// <summary>Fennick pays up, then east out of the city to Thornbridge.</summary>
    QuesteriaPaid,

    /// <summary>Chapter 3: the east gate, the camp, Mira and her errands, the Hollowed raid, and back into the city.</summary>
    Thornbridge,

    /// <summary>The royal messenger outside the Gilded Flagon, then inside.</summary>
    QuesteriaMessenger,

    /// <summary>Chapter 4: Elara in her booth, then out.</summary>
    FlagonElara,

    /// <summary>Up to the Sunspire Steps, then down the stair under the terrace into the vault.</summary>
    QuesteriaVault,

    /// <summary>The Old Crown Vault: the hall plates, Kael on his shelf in the strongroom, the sappers, and back up the stair.</summary>
    Vault,

    /// <summary>Into the keep through its door on the Sunspire Steps.</summary>
    QuesteriaKeep,

    /// <summary>Sunspire Keep: the audience with King Leon, Crane in the great hall, then out.</summary>
    Keep,

    /// <summary>Back down through the city and out the gate plaza to the harbor.</summary>
    QuesteriaDocks,

    /// <summary>The fish market, over to the harbor, and in through the Rusty Anvil's door.</summary>
    DocksAnvil,

    /// <summary>The Rusty Anvil: Brannock at his corner table.</summary>
    Anvil,

    /// <summary>The Gilded Flagon with Kael and Brannock waiting at tables: talk to one, swap, then head to the road.</summary>
    FlagonCamp,

    /// <summary>The road again, and in through the barrow gate at the fork.</summary>
    RoadToBarrow,

    /// <summary>The barrow: the dark steps, the cold, the locked hall door, the lever and its door, the side room chest, the zone map, a torch, then out through the pause menu.</summary>
    Barrow,

    /// <summary>Back at the title after QUIT TO TITLE, and the slots with the autosave.</summary>
    TitleAgain,

    /// <summary>The fighting moves filmed frame by frame in their own room (LegendQuestGame.ProofMoves). Only when asked for by name, and it starts right away without the menus.</summary>
    Moves,

    /// <summary>Writes the audio log and quits.</summary>
    Done,

    /// <summary>Not part of the run: contact sheets of the cast, painted and pixel art, standing, walking and fighting (LegendQuestGame.ProofSprites). Asked for on its own (--proof &lt;dir&gt; Sprites).</summary>
    Sprites,

    /// <summary>Not part of the run: the real-time HUD drawn from fake views over a room, in each state, plus its icons. Asked for on its own (--proof &lt;dir&gt; Hud).</summary>
    Hud,

    /// <summary>Not part of the run: story fights from the Red Gulls to the sappers, the fields and two indoor fights, each a fresh game in its own room, fought by the party AI (LegendQuestGame.ProofArena). Asked for on its own (--proof &lt;dir&gt; Arena).</summary>
    Arena,

    /// <summary>Not part of the run: the Thornmother through her three phases, with Thorn Burst filmed. Asked for on its own (--proof &lt;dir&gt; Boss).</summary>
    Boss,

    /// <summary>Not part of the run: seven classes as the player in the Thornbridge raid, each using its skills. Asked for on its own (--proof &lt;dir&gt; Classes).</summary>
    Classes,

    /// <summary>Every room through the runtime scene loader, at its ends and middle, with a figure for scale (--proof &lt;dir&gt; Rooms).</summary>
    Rooms,

    /// <summary>The current named cast's neutral faces, hair and fitted outfits, standing and walking.</summary>
    Cast,

    /// <summary>Not part of the run: each side quest played start to finish, each a fresh game in its hook's room, then the journal with all four active (LegendQuestGame.ProofQuests). Asked for on its own (--proof &lt;dir&gt; Quests).</summary>
    Quests,

    /// <summary>Not part of the run: the ten Act 1 advanced classes as the player in the Thornbridge raid, each using its skills, with its ultimate filmed. Asked for on its own (--proof &lt;dir&gt; Advanced).</summary>
    Advanced,

    /// <summary>Not part of the run: the Act 1 trainer screens, learning a class and switching to it on the Classes page, and the Watchblade trial (--proof &lt;dir&gt; Trainers).</summary>
    Trainers,

    /// <summary>Not part of the run: the characters' own sprites (PeopleArt) as the game picks frames, the heroes recolored with their hair and heights, a standing townsperson, and the player's composed portraits (LegendQuestGame.ProofPeople). Asked for on its own (--proof &lt;dir&gt; People).</summary>
    People,

    /// <summary>Renders every registered story painting twice through its animated renderer.</summary>
    Paintings,
}
