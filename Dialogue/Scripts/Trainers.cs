using LegendQuest.Characters;

namespace LegendQuest.Dialogue.Scripts;

/// <summary>
/// Scenes for the Act 1 class trainers (10-classes.md sections 5.2 and 5.3) and the Watchblade trial.
/// </summary>
/// <remarks>
/// <para>
/// Each trainer has a first scene, marked as an event, whose last line opens their screen
/// (DialogueEffect.Train) and sets a flag. After that, talking to them only plays that last line
/// (the design's RepeatFrom). Lines are from the design, with a word changed where a place isn't
/// built yet: Hale's yard is the Harbourside boards since there's no Watch House room. Ilsa's scene
/// is new: there's no Arcanum Spire or Thessaly yet, so the Guild Battlemage comes from the Spire's
/// apprentice with the Archmage's permission, after the vault. Mags stands at the fork in the road
/// since there are no random encounters yet, and has a small shop of her own.
/// </para>
/// <para>
/// Companions teach once they've joined and had their first talk (personal quests and affinity 40
/// can't be reached in Act 1 yet, which TrainerCatalog also notes). Their scenes come after their
/// other talks in DialogueCatalog so those always win, and their repeat asks first so talking to a
/// companion doesn't always open a screen.
/// </para>
/// </remarks>
public static class Trainers
{
    private const string SoulBound = Origins.SoulBound;

    /// <summary>Each first scene's flag, set when its trainer's screen opens.</summary>
    public const string HaleTaught = "trainer-hale-met";
    public const string TomasTaught = "trainer-tomas-met";
    public const string OdelleTaught = "trainer-odelle-met";
    public const string TamsinTaught = "trainer-tamsin-met";
    public const string IlsaTaught = "trainer-ilsa-met";
    public const string MagsMet = "trainer-mags-met";
    public const string BrannockTaught = "brannock-teach-done";
    public const string MiraTaught = "mira-teach-done";
    public const string KaelTaught = "kael-teach-done";

    /// <summary>Set when the Watchblade trial is won (EncounterCatalog's trial-watch).</summary>
    public const string WatchTrialWon = "trial-watch-done";

    // Hale, on the Harbourside.

    /// <summary>Captain Hale, once Thornbridge is safe: the Watch's way, a price, and two rounds with his sergeants.</summary>
    public static readonly DialogueScript Hale = new()
    {
        Id = "train-hale",
        With = "hale",
        Needs = new[] { Act1Chapter3.ChapterDone },
        Unless = new[] { HaleTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hale", Line = "You want to learn the Watch's way. Most people learn it from the wrong end." },
            HaleAsks(),
        },
    };

    /// <summary>Hale after the first scene: the price and the question again.</summary>
    public static readonly DialogueScript HaleAgain = new()
    {
        Id = "train-hale-again",
        With = "hale",
        Needs = new[] { HaleTaught },
        Nodes = new DialogueNode[] { HaleAsks() },
    };

    /// <summary>Hale's price, the trial, and whether you want to start.</summary>
    private static DialogueNode HaleAsks() => new()
    {
        Speaker = "hale", Line = "Hundred and fifty for the training, and you'll go two rounds on these boards with my sergeants. They won't hold back. They don't know how.",
        Effects = new[] { DialogueEffect.Set(HaleTaught) },
        Options = new DialogueOption[]
        {
            new() { Text = "When do we start?", Effects = new[] { DialogueEffect.Train("hale") }, Next = DialogueScript.End },
            new() { Text = "Another time.", Next = DialogueScript.End },
        },
    };

    /// <summary>After the trial is won.</summary>
    public static readonly DialogueScript WatchTrialAfter = new()
    {
        Id = "trial-watch-after",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hale", Line = "Not bad. You put Brisk on his back, and he's going to tell everyone it was the cobbles." },
        },
    };

    /// <summary>After the trial is lost: nothing is lost, and you can try again any time.</summary>
    public static readonly DialogueScript WatchTrialLost = new()
    {
        Id = "trial-watch-lost",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hale", Line = "Up you get. They've had twenty years at this and you've had a morning. Ask me again when your ears stop ringing." },
        },
    };

    // Tomas and Odelle, on the Harbourside.

    /// <summary>Old Tomas's nets, after the Red Gulls.</summary>
    public static readonly DialogueScript Tomas = new()
    {
        Id = "train-tomas",
        With = "tomas",
        Needs = new[] { Act1Chapter1.DocksDone, "met-tomas" },
        Unless = new[] { TomasTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "tomas", Line = "Nets. My father's knots, and his father's. Most of it's knowing where a fish wants to go and getting there first." },
            TomasTeaches(),
        },
    };

    /// <summary>Tomas after the first scene.</summary>
    public static readonly DialogueScript TomasAgain = new()
    {
        Id = "train-tomas-again",
        With = "tomas",
        Needs = new[] { TomasTaught },
        Nodes = new DialogueNode[] { TomasTeaches() },
    };

    private static DialogueNode TomasTeaches() => new()
    {
        Speaker = "tomas", Line = "Works on people too. Mostly. A hundred and I'll show you how to throw one without wearing it.",
        Effects = new[] { DialogueEffect.Set(TomasTaught), DialogueEffect.Train("tomas") },
    };

    /// <summary>Captain Odelle at the Gull's Wager's gangway, while she's in port.</summary>
    public static readonly DialogueScript Odelle = new()
    {
        Id = "train-odelle",
        With = "odelle",
        Needs = new[] { Act1Chapter1.DocksDone },
        Unless = new[] { OdelleTaught, "act2-done" },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "odelle", Line = "My crew fight the way the sea taught them. Dirty, fast, and nobody falls overboard." },
            OdelleTeaches(),
        },
    };

    /// <summary>Odelle after the first scene.</summary>
    public static readonly DialogueScript OdelleAgain = new()
    {
        Id = "train-odelle-again",
        With = "odelle",
        Needs = new[] { OdelleTaught },
        Unless = new[] { "act2-done" },
        Nodes = new DialogueNode[] { OdelleTeaches() },
    };

    private static DialogueNode OdelleTeaches() => new()
    {
        Speaker = "odelle", Line = "Hundred and twenty. And if you call for the Wager's guns in a fight, you'd better be standing on dry land and well back.",
        Effects = new[] { DialogueEffect.Set(OdelleTaught), DialogueEffect.Train("odelle") },
    };

    // Tamsin, in the Lantern Market.

    /// <summary>Ranger Tamsin, once Thornbridge is safe: bow, hawk, and a count of everything.</summary>
    public static readonly DialogueScript Tamsin = new()
    {
        Id = "train-tamsin",
        With = "tamsin",
        Needs = new[] { Act1Chapter3.ChapterDone },
        Unless = new[] { TamsinTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "tamsin", Line = "The Lodge trains wardens. Bow, hawk, and a count of everything you can see. Sera says you're not hopeless." },
            new() { Speaker = "sera", Line = "I said not entirely.", Conditions = new[] { DialogueCondition.With("sera") } },
            TamsinTeaches(),
        },
    };

    /// <summary>Tamsin after the first scene.</summary>
    public static readonly DialogueScript TamsinAgain = new()
    {
        Id = "train-tamsin-again",
        With = "tamsin",
        Needs = new[] { TamsinTaught },
        Nodes = new DialogueNode[] { TamsinTeaches() },
    };

    private static DialogueNode TamsinTeaches() => new()
    {
        Speaker = "tamsin", Line = "The hawk's your own. She'll pick you, not the other way round. A hundred and fifty to the Lodge.",
        Effects = new[] { DialogueEffect.Set(TamsinTaught), DialogueEffect.Train("tamsin") },
    };

    // Ilsa, on the Sunspire steps, for the Guild.

    /// <summary>Ilsa Fenwright after the vault, with the Archmage's permission to teach you the Spire's first forms.</summary>
    public static readonly DialogueScript Ilsa = new()
    {
        Id = "train-ilsa",
        With = "ilsa",
        Needs = new[] { Act1Chapter4.VaultDone, "met-ilsa" },
        Unless = new[] { IlsaTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "ilsa", Direction = "holding out a sealed slip", Line = "You're the two who came out of the Old Crown Vault. The Archmage wrote your names down. She never writes names down." },
            new() { Speaker = SoulBound, Line = "Is that good or bad?" },
            new() { Speaker = "ilsa", Line = "It's a licence. The Guild doesn't teach outsiders, except when she says so, and she's said so. In ink." },
            IlsaTeaches(),
        },
    };

    /// <summary>Ilsa after the first scene.</summary>
    public static readonly DialogueScript IlsaAgain = new()
    {
        Id = "train-ilsa-again",
        With = "ilsa",
        Needs = new[] { IlsaTaught },
        Nodes = new DialogueNode[] { IlsaTeaches() },
    };

    private static DialogueNode IlsaTeaches() => new()
    {
        Speaker = "ilsa", Line = "Three hundred to the Guild, and I'm to show you the first forms. She was very firm that I show and don't teach. Please don't set the steps on fire.",
        Effects = new[] { DialogueEffect.Set(IlsaTaught), DialogueEffect.Train("thessaly") },
    };

    // Mags, on the road.

    /// <summary>Pedlar Mags at the fork in the old road (08-random-encounters.md, enc-mags, Act 1 line).</summary>
    public static readonly DialogueScript Mags = new()
    {
        Id = "mags-road",
        With = "mags",
        Unless = new[] { MagsMet },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new()
            {
                Speaker = "mags", Line = "Rope, salt, liniment, and a lucky stone that's never once been lucky. What'll it be?",
                Effects = new[] { DialogueEffect.Set(MagsMet) },
            },
            MagsAsks(),
            MagsTeaches(),
        },
    };

    /// <summary>Mags after the first scene: the question again.</summary>
    public static readonly DialogueScript MagsAgain = new()
    {
        Id = "mags-road-again",
        With = "mags",
        Needs = new[] { MagsMet },
        Nodes = new DialogueNode[] { MagsAsks(), MagsTeaches() },
    };

    private static DialogueNode MagsAsks() => new()
    {
        Speaker = "mags", Line = "Well? Duchess hasn't got all day. She has, actually, but she doesn't like it known.",
        Options = new DialogueOption[]
        {
            new() { Text = "Show me your wares.", Effects = new[] { DialogueEffect.Shop("mags") }, Next = DialogueScript.End },
            new() { Text = "Teach me to travel like you.", Next = "teach" },
            new() { Text = "Another time.", Next = DialogueScript.End },
        },
    };

    private static DialogueNode MagsTeaches() => new()
    {
        Id = "teach", Speaker = "mags", Line = "Four hundred. It's mostly knowing which end of the donkey to stand at.",
        Effects = new[] { DialogueEffect.Train("mags") },
    };

    // The companions.

    /// <summary>Brannock, with his shield, after he's told you about the letters.</summary>
    public static readonly DialogueScript Brannock = new()
    {
        Id = "brannock-teach",
        With = "brannock",
        Needs = new[] { Act1Chapter4.BrannockRecruited, Companions.BrannockTalk1 },
        Unless = new[] { BrannockTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "brannock", Line = "You've been watching me. With the shield. You think I don't notice." },
            new()
            {
                Speaker = "brannock", Line = "Fine. Stand here. Feet under your shoulders. Now don't move for an hour.",
                Effects = new[] { DialogueEffect.Set(BrannockTaught), DialogueEffect.Train("brannock") },
            },
        },
    };

    /// <summary>Brannock after the first scene.</summary>
    public static readonly DialogueScript BrannockAgain = Again("brannock-teach-again", "brannock", BrannockTaught,
        "Feet under your shoulders. You've let them wander.", "Show me the stance again.");

    /// <summary>Mira, after she's told you about the Index.</summary>
    public static readonly DialogueScript Mira = new()
    {
        Id = "mira-teach",
        With = "mira",
        Needs = new[] { Act1Chapter3.MiraRecruited, Companions.MiraTalk1 },
        Unless = new[] { MiraTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "mira", Line = "The Index was a book about taking people apart. Half of it, it turns out, is how to put them back together." },
            new()
            {
                Speaker = "mira", Line = "I've copied that half out. Don't read the margins. The margins are me arguing with myself.",
                Effects = new[] { DialogueEffect.Set(MiraTaught), DialogueEffect.Train("mira") },
            },
        },
    };

    /// <summary>Mira after the first scene.</summary>
    public static readonly DialogueScript MiraAgain = Again("mira-teach-again", "mira", MiraTaught,
        "I've added three pages since. Two of them are about burns. One's an apology.", "Can I see the notes again?");

    /// <summary>Kael, after he's told you about Mother Gannet.</summary>
    public static readonly DialogueScript Kael = new()
    {
        Id = "kael-teach",
        With = "kael",
        Needs = new[] { Act1Chapter4.KaelRecruited, Companions.KaelTalk1 },
        Unless = new[] { KaelTaught },
        Marker = MarkerKind.Event,
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "kael", Direction = "flipping a coin", Line = "Lesson one. That was your coin. Lesson two, you get it back by asking nicely, and I'll explain the rest." },
            new()
            {
                Speaker = "kael", Line = "Free. Don't make that face. I'm only teaching you so I've got someone to blame.",
                Effects = new[] { DialogueEffect.Set(KaelTaught), DialogueEffect.Train("kael") },
            },
        },
    };

    /// <summary>Kael after the first scene.</summary>
    public static readonly DialogueScript KaelAgain = Again("kael-teach-again", "kael", KaelTaught,
        "You want another lesson? Check your pockets first. Go on.", "Teach me the rest.");

    /// <summary>A companion's repeat scene: a line, then whether you want the lesson now.</summary>
    private static DialogueScript Again(string id, string who, string taught, string line, string ask) => new()
    {
        Id = id,
        With = who,
        Needs = new[] { taught },
        Nodes = new DialogueNode[]
        {
            new()
            {
                Speaker = who, Line = line,
                Options = new DialogueOption[]
                {
                    new() { Text = ask, Effects = new[] { DialogueEffect.Train(who) }, Next = DialogueScript.End },
                    new() { Text = "Later.", Next = DialogueScript.End },
                },
            },
        },
    };
}
