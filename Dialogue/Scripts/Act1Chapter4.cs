using LegendQuest.Characters;
using LegendQuest.Story;

namespace LegendQuest.Dialogue.Scripts;

/// <summary>
/// Act 1, Chapter 4, "The Sunheart": the royal messenger, Princess Elara in the Flagon's back booth,
/// Kael in the Old Crown Vault, the audience with King Leon, Chancellor Crane in the great hall, and
/// Brannock Ironvein at the Rusty Anvil.
/// </summary>
/// <remarks>
/// A1-C4-01 to A1-C4-05 are compiled from Story/04-script-prologue-act1.md into StoryPrologueAct1.
/// This class holds their flag names and the scenes 04 leaves to the build: the messenger who finds
/// you after Thornbridge (A1-C4-00), and the follow-up lines for the King, the Princess, the
/// Chancellor, the royal guards and the Anvil's barkeep. The vault is three conversations around two
/// fights: Kael, then his duel (EncounterCatalog's a1-c4-02-kael, he yields at 30%); the sappers
/// break in and a truce, then the sappers with Kael on your side; then the Sunheart, the coin, and
/// Kael joining. The party is full by now, so Kael and Brannock wait at the Gilded Flagon when they
/// join. Mira is always in the party in the booth and vault (nobody is waiting to swap with her yet).
/// At court she may be at the Flagon, but she still comes up to speak.
/// </remarks>
public static class Act1Chapter4
{
    private const string SoulBound = Origins.SoulBound;

    /// <summary>The messenger found you and sent you to the Flagon.</summary>
    public const string MessengerMet = "a1-c4-00";

    /// <summary>Elara asked for the Sunheart. Opens the vault door in the terrace wall.</summary>
    public const string SummonsDone = "a1-c4-01";

    /// <summary>The Hollowed sappers broke into the vault and Kael called a truce. The sappers appear.</summary>
    public const string KaelTruce = "kael-truce";

    /// <summary>The sappers are beaten. They leave the vault.</summary>
    public const string SappersBeaten = "sappers-beaten";

    /// <summary>Set in A1-C4-02 when you flirt with Kael. Read by his romance.</summary>
    public const string KaelFlirt = "kael-flirt-1";

    /// <summary>Set in A1-C4-02 when Kael describes the buyer who paid in Doomward coin: a hood and good perfume. Read by sb-talk-3 once you've met Crane, and by A1-C7-03.</summary>
    public const string SpySeed = "spy-seed-1";

    /// <summary>Kael joined. He leaves the relic shelf.</summary>
    public const string KaelRecruited = "kael-recruited";

    /// <summary>The vault is done and you carry the Sunheart. Opens the palace door.</summary>
    public const string VaultDone = "a1-c4-02";

    /// <summary>Set in A1-C4-03 when you back the Soul-Bound in front of the King.</summary>
    public const string BackedSbCourt = "mc-backed-sb-court";

    /// <summary>Set in A1-C4-03 when you apologise to the King for the Soul-Bound.</summary>
    public const string ApologisedAtCourt = "mc-apologised-court";

    /// <summary>The Princess's regard for you. Saying nothing at court lets her speak for you, which raises it.</summary>
    private const string ElaraRegard = "affinity-elara";

    /// <summary>Where her regard gets to if she spoke for you at court: its start of 20 and the 3 that adds.</summary>
    private const int ElaraSpokeForYou = 23;

    /// <summary>The audience is over. Crane waits in the great hall and the Rusty Anvil's door opens.</summary>
    public const string AudienceDone = "a1-c4-03";

    /// <summary>Set in A1-C4-04: Crane has the Soul-Bound's ear. Read by A1-C7-03.</summary>
    public const string CraneContact = "crane-contact";

    /// <summary>Crane said his piece in the great hall. He leaves it.</summary>
    public const string CraneDone = "a1-c4-04";

    /// <summary>Set in A1-C4-05 when Brannock hears the Soul-Bound talk like a warlord. Read by Act 3's tracker.</summary>
    public const string BrannockWary = "brannock-wary-sb";

    /// <summary>Set in A1-C4-05 when you ask Brannock to make sure Greywatch doesn't happen again. He starts from it in brannock-talk-1.</summary>
    public const string BrannockAsked = "brannock-asked";

    /// <summary>Set in A1-C4-05 when you tell Brannock to stay and drink. He starts from it in brannock-talk-1.</summary>
    public const string BrannockDared = "brannock-dared";

    /// <summary>Brannock joined. He leaves the Anvil's corner table.</summary>
    public const string BrannockRecruited = "brannock-recruited";

    /// <summary>The chapter is over. The caravan for Greywatch leaves at dawn.</summary>
    public const string ChapterDone = "a1-c4";

    /// <summary>Met the caravan at the east gate, where it's still loading. The end of what's built, so it opens the end of act screen.</summary>
    public const string GateDone = "a1-c4-gate";

    /// <summary>A1-C4-00: a messenger in royal livery finds you in the street and sends you to the Flagon's back booth.</summary>
    public static readonly DialogueScript Messenger = new()
    {
        Id = "a1-c4-00",
        With = "messenger",
        Needs = new[] { Act1Chapter3.ChapterDone },
        Unless = new[] { MessengerMet, SummonsDone },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = Speakers.Chapter, Line = "Chapter 4  ·  The Sunheart" },
            new()
            {
                Speaker = Speakers.Narrator,
                Line = "A young man in royal blue and gold is working his way along the street, checking every face against a note in his glove. He gets to yours, and his whole face lights up.",
            },
            new() { Speaker = "royal-messenger", Line = "You'll be the ones from Thornbridge. Oh, thank goodness. I've been up and down this street four times." },
            new()
            {
                Speaker = "royal-messenger", Direction = "beaming", Line = "They're singing {sb}'s name outside the east gate, did you know? Badly. But loudly.",
                Conditions = new[] { DialogueCondition.Is(Act1Chapter3.CrowdLoved) },
            },
            new() { Speaker = "royal-messenger", Line = "Somebody would like a word. Not here. The Gilded Flagon, the back booth. Come as you are, and come quietly." },
            new() { Speaker = SoulBound, Line = "Somebody?" },
            new()
            {
                Speaker = "royal-messenger", Line = "Somebody who pays my wages, and doesn't like waiting. I'd hurry. I'd hurry a lot.",
                Effects = new[] { DialogueEffect.Set(MessengerMet), DialogueEffect.Objective("Meet whoever's waiting in the Gilded Flagon's back booth") },
            },
        },
    };

    /// <summary>The messenger, if you haven't gone to the booth yet.</summary>
    public static readonly DialogueScript MessengerWaiting = new()
    {
        Id = "a1-c4-00-after",
        With = "messenger",
        Needs = new[] { MessengerMet },
        Unless = new[] { SummonsDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "royal-messenger", Line = "The Flagon. The back booth. Please hurry. If you're late, it's me that's in trouble." },
        },
    };

    /// <summary>King Leon after the audience: one line, by whether you backed the Soul-Bound, apologised for them, or said nothing.</summary>
    /// <remarks>Each line has its own conditions and none has a Next, so the two that don't apply are skipped.</remarks>
    public static readonly DialogueScript LeonAfter = new()
    {
        Id = "a1-c4-leon",
        With = "leon",
        Needs = new[] { AudienceDone },
        Nodes = new DialogueNode[]
        {
            new()
            {
                Speaker = "leon", Line = "You told me waiting costs lives. I've buried enough men to know it. Bring me Aldric's report, and don't spare the horses.",
                Conditions = new[] { DialogueCondition.Is(BackedSbCourt) },
            },
            new()
            {
                Speaker = "leon", Line = "Your friend was rude and right, and you were sorry for it. Don't be. Bring Aldric's report back yourselves.",
                Conditions = new[] { DialogueCondition.Is(ApologisedAtCourt) },
            },
            new()
            {
                Speaker = "leon", Direction = "kindly, and tired", Line = "Dawn, at the east gate. Bring Aldric's report back yourselves. I'd like to see your faces when you do.",
                Conditions = new[] { DialogueCondition.Not(BackedSbCourt), DialogueCondition.Not(ApologisedAtCourt) },
            },
        },
    };

    /// <summary>Princess Elara after the audience, holding the Sunheart. She says more if she spoke for you at court.</summary>
    public static readonly DialogueScript ElaraAfter = new()
    {
        Id = "a1-c4-elara",
        With = "elara",
        Needs = new[] { AudienceDone },
        Nodes = new DialogueNode[]
        {
            new()
            {
                Speaker = "elara", Line = "You kept quiet and let me say it to him. Nobody at this court does that. Go to Greywatch and make me right.",
                Conditions = new[] { DialogueCondition.AtLeast(ElaraRegard, ElaraSpokeForYou) },
            },
            new() { Speaker = "elara", Direction = "turning the Sunheart in her hands", Line = "Back in the wall by tonight, and nobody the wiser. I owe you. I hate owing people. Go to Greywatch and let me pay it back." },
        },
    };

    /// <summary>The Lord Chancellor back in the throne room after his talk with the Soul-Bound.</summary>
    public static readonly DialogueScript CraneAfter = new()
    {
        Id = "a1-c4-crane",
        With = "crane-court",
        Needs = new[] { CraneDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "crane", Direction = "smiling", Line = "Off to Greywatch? How thrilling. Do write. I so rarely get letters from anyone interesting." },
        },
    };

    /// <summary>The royal guard on the Chancellor's side of the throne.</summary>
    public static readonly DialogueScript KeepGuard = new()
    {
        Id = "a1-c4-guard-2",
        With = "guard-2",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "royal-guard", Line = "Twelve years I've stood at this door. Never once seen His Majesty bow his head to anyone." },
        },
    };

    /// <summary>The royal guard on the Princess's side of the throne. Her own guard, who never knows where she is.</summary>
    public static readonly DialogueScript ElaraGuard = new()
    {
        Id = "a1-c4-guard-1",
        With = "guard-1",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "royal-guard", Line = "I'm Her Highness's guard. Officially. She was at the Flagon twice this week, and I found out from the cook." },
        },
    };

    /// <summary>The Rusty Anvil's barkeep, before Brannock leaves.</summary>
    public static readonly DialogueScript Barkeep = new()
    {
        Id = "a1-c4-barkeep",
        With = "barkeep",
        Unless = new[] { BrannockRecruited },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "anvil-barkeep", Line = "After the big one? Corner table. Don't wake him sudden. He wakes swinging." },
        },
    };

    /// <summary>The barkeep after Brannock leaves.</summary>
    public static readonly DialogueScript BarkeepAfter = new()
    {
        Id = "a1-c4-barkeep-after",
        With = "barkeep",
        Needs = new[] { BrannockRecruited },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "anvil-barkeep", Line = "Eleven months he sat in that corner. Feels wrong, seeing it empty. Feels good, too." },
        },
    };
}
