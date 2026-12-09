using LegendQuest.Characters;
using LegendQuest.Story;

namespace LegendQuest.Dialogue.Scripts;

/// <summary>
/// The four side quests behind the townsfolk hooks (Townspeople): Maud's ring in the harbor mud, the
/// black-eyed "rats" in the Gilded Flagon's cellar, Osric's stolen ledger, and the highwaymen on the
/// Mirewood road.
/// </summary>
/// <remarks>
/// My own writing, based on the story bible. All are open from Act 1 Chapter 1 since their hooks
/// are. None read or set a main quest flag, so they can be done in any order between chapters, and
/// whoever is in the party has something to say. Each starts at its hook flag (Townspeople), and
/// Quests has its steps for the journal. The fights reuse existing foes: Red Gull thugs in the docks
/// warehouse, gloomfang whelps coming up the canal culvert into the cellar (Pip's "rats"), and three
/// Fernhollow charcoal-burners turned highwaymen, drawn like the party. The people a quest returns to
/// have their thank-you scripts before their old lines in DialogueCatalog, so those win while they
/// can start.
/// </remarks>
public static class SideQuests
{
    private const string You = Origins.You;
    private const string SoulBound = Origins.SoulBound;

    /// <summary>SQ-Widow: you searched the mud by the jetty posts and found a mudlark's holes.</summary>
    public const string WidowSearched = "sq-widow-searched";

    /// <summary>SQ-Widow: Maud told you what's engraved inside the ring (her hook's INSIGHT check).</summary>
    public const string WidowEngraving = "sq-widow-engraving";

    /// <summary>SQ-Widow: the harbor kid handed the ring over.</summary>
    public const string WidowRing = "sq-widow-ring";

    /// <summary>SQ-Widow: you refused Maud's money.</summary>
    public const string WidowRefused = "sq-widow-refused";

    /// <summary>SQ-Widow is done. Maud has her ring.</summary>
    public const string WidowDone = "sq-widow-done";

    /// <summary>SQ-Cellar: the third whelp is gone, chased down the culvert before the fight or beaten in it (the cellar's whelp-3 stays unless this is set).</summary>
    public const string CellarScared = "sq-cellar-scared";

    /// <summary>SQ-Cellar: the whelps are beaten (set by the fight's victory).</summary>
    public const string CellarCleared = "sq-cellar-cleared";

    /// <summary>SQ-Cellar: the Red Gulls' purse is going back to the harbor.</summary>
    public const string CellarCoinsBack = "sq-cellar-coins-back";

    /// <summary>SQ-Cellar is done. Pip paid you.</summary>
    public const string CellarDone = "sq-cellar-done";

    /// <summary>SQ-Ledger: Wren told you the ledger went to the docks warehouse.</summary>
    public const string LedgerLead = "sq-ledger-lead";

    /// <summary>SQ-Ledger: the Red Gulls in the warehouse are beaten (set by the fight's victory).</summary>
    public const string LedgerGullsBeaten = "sq-ledger-gulls-beaten";

    /// <summary>SQ-Ledger: you have the ledger.</summary>
    public const string LedgerGot = "sq-ledger-got";

    /// <summary>SQ-Ledger: you opened it.</summary>
    public const string LedgerRead = "sq-ledger-read";

    /// <summary>SQ-Ledger is done. Osric has it back.</summary>
    public const string LedgerDone = "sq-ledger-done";

    /// <summary>SQ-Tollroad: Brisk told the gate you're friends of the Watch (his hook's PERSUADE check).</summary>
    public const string TollroadFriends = "sq-tollroad-friends";

    /// <summary>SQ-Tollroad: you noticed the highwaymen have charcoal-burners' hands.</summary>
    public const string TollroadBurners = "sq-tollroad-burners";

    /// <summary>SQ-Tollroad: the highwaymen are beaten (set by the fight's victory).</summary>
    public const string TollroadBeaten = "sq-tollroad-beaten";

    /// <summary>SQ-Tollroad: you let them go home.</summary>
    public const string TollroadSpared = "sq-tollroad-spared";

    /// <summary>SQ-Tollroad: the road is clear one way or another, and the carter has his cargo back.</summary>
    public const string TollroadSettled = "sq-tollroad-settled";

    /// <summary>SQ-Tollroad is done. Brisk paid you.</summary>
    public const string TollroadDone = "sq-tollroad-done";

    /// <summary>SQ-Tollroad: the carter thanked you for his cart.</summary>
    public const string CarterThanked = "sq-tollroad-carter";

    /// <summary>Sister Hesper told you about Maud and the bells.</summary>
    private const string HesperHeard = "sq-widow-hesper";

    /// <summary>Netty told you what happened to the Red Gulls' purse.</summary>
    private const string NettyHeard = "sq-cellar-netty";

    /// <summary>The key item for SQ-Widow.</summary>
    public const string Ring = "edric-ring";

    /// <summary>The key item for SQ-Ledger.</summary>
    public const string Book = "osric-ledger";

    /// <summary>The fights, by EncounterCatalog id.</summary>
    public const string WhelpsFight = "sq-cellar-whelps";
    public const string FewWhelpsFight = "sq-cellar-whelps-few";
    public const string GullsFight = "sq-ledger-gulls";
    public const string BanditsFight = "sq-tollroad-bandits";

    // ------------------------------------------------------------------------------------------
    // SQ-Widow: the bellringer's widow.
    // ------------------------------------------------------------------------------------------

    /// <summary>The mud by the jetty posts at low tide, from the trigger there once Maud has told you.</summary>
    public static readonly DialogueScript WidowPosts = new()
    {
        Id = "sq-widow-posts",
        Map = "docks",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = Speakers.Narrator, Line = "The tide's out. Black mud, weed, and the stumps of the old jetty posts, green to the knee." },
            new()
            {
                Speaker = SoulBound, Line = "Low water. If it's anywhere, it's in that.",
                Options = new DialogueOption[]
                {
                    new()
                    {
                        Text = "(Wade in and look.)",
                        Check = new DialogueCheck
                        {
                            Label = "PERCEPTION", Ability = Ability.Wisdom,
                            Advantage = new[] { DialogueCondition.IsClass(ClassId.Rogue), DialogueCondition.IsClass(ClassId.LodgeRanger) },
                        },
                        OnSuccess = "holes", OnFailure = "crab",
                    },
                    new() { Text = "(Let {sb} look. Cove mud is cove mud.)", Next = "cove" },
                },
            },
            new() { Id = "holes", Speaker = Speakers.Narrator, Line = "Round the third post the mud's been dug. Small holes, a lot of them, and bare footprints going back up the steps.", Next = "mudlark" },
            new() { Id = "crab", Speaker = Speakers.Narrator, Line = "A crab takes hold of your thumb, and doesn't think much of letting go." },
            new() { Speaker = SoulBound, Direction = "grinning", Line = "Mind the locals. Look, though. Somebody's been digging round that post. Small feet, no boots.", Next = "mudlark" },
            new() { Id = "cove", Speaker = SoulBound, Direction = "sleeves rolled up", Line = "Kettle Cove mud. I learned to walk in this stuff." },
            new() { Speaker = SoulBound, Line = "There. Holes round the third post, and little bare feet going up the steps." },
            new() { Id = "mudlark", Speaker = SoulBound, Line = "Cove kids dig the flats at low water for whatever the boats drop. If the ring was here, it's in somebody's pocket." },
            new() { Speaker = "sera", Line = "One child, barefoot. Came down twice and went up running.", Conditions = new[] { DialogueCondition.With("sera") } },
            new()
            {
                Speaker = You, Line = "The girl on the boardwalk had mud to the knee.",
                Effects = new[] { DialogueEffect.Set(WidowSearched) },
            },
        },
    };

    /// <summary>The harbor kid, once you know he's been digging by the posts.</summary>
    public static readonly DialogueScript WidowBrat = new()
    {
        Id = "sq-widow-brat",
        With = "harbour-brat",
        Marker = MarkerKind.Quest,
        Needs = new[] { WidowSearched },
        Unless = new[] { WidowRing },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "harbour-brat", Line = "Wasn't me. Whatever it was, I was over there." },
            new() { Speaker = SoulBound, Direction = "crouching to her height", Line = "Low water this morning. Find anything good by the posts?" },
            new()
            {
                Speaker = "harbour-brat", Line = "Might have. Finders keepers. That's the harbour's law, that is.",
                Options = new DialogueOption[]
                {
                    new()
                    {
                        Text = "It says 'Ring true' inside. Doesn't it?", Next = "engraved",
                        Conditions = new[] { DialogueCondition.Is(WidowEngraving) }, Locked = true,
                    },
                    new()
                    {
                        Text = "It's the bellringer's widow's. Edric's wife.",
                        Check = new DialogueCheck { Label = "PERSUADE", Advantage = new[] { DialogueCondition.Speaks(Voice.Honorable) } },
                        OnSuccess = "bell-man", OnFailure = "law",
                    },
                    new()
                    {
                        Text = "Five gold says finders sell.", Next = "sold",
                        Conditions = new[] { DialogueCondition.HasGold(5) }, Locked = true,
                        Effects = new[] { DialogueEffect.Gold(-5) },
                    },
                    new()
                    {
                        Text = "Trade you. Tomas's lucky hook.", Next = "hook",
                        Conditions = new[] { DialogueCondition.Has("tomas-hook") }, Locked = true,
                        Effects = new[] { DialogueEffect.Take("tomas-hook") },
                    },
                },
            },
            new() { Id = "engraved", Speaker = "harbour-brat", Line = "How'd you know that? I can't even read it. I just know it's writing." },
            new() { Speaker = SoulBound, Line = "Because it's Maud's. The bell man's widow.", Next = "bell-man" },
            new() { Id = "bell-man", Speaker = "harbour-brat", Direction = "quieter", Line = "The bell man? He gave us his crusts for the gulls. Every morning, before the bells." },
            new() { Speaker = "harbour-brat", Line = "Here. Don't tell nobody I gave something back.", Next = "got" },
            new() { Id = "law", Speaker = "harbour-brat", Line = "Lots of things are somebody's. Doesn't make them not mine." },
            new() { Speaker = SoulBound, Line = "When I was your size I dug flats like these every low water. Know what we never kept?" },
            new() { Speaker = "harbour-brat", Line = "What?" },
            new() { Speaker = SoulBound, Line = "Anything with writing in it. The sea comes back for it." },
            new() { Speaker = "harbour-brat", Direction = "digging in her pocket, fast", Line = "Take it, then. I don't want the sea coming round.", Next = "got" },
            new() { Id = "sold", Speaker = "harbour-brat", Line = "Pleasure doing business. Mind, I'd have taken three.", Next = "got" },
            new() { Id = "hook", Speaker = "harbour-brat", Direction = "turning it over", Line = "A real fishing hook, and brass. Done. No backsies." },
            new() { Speaker = SoulBound, Direction = "to {name}, quietly", Line = "Tomas would like that. Him and his luck.", Next = "got" },
            new()
            {
                Id = "got", Speaker = Speakers.Narrator, Line = "A thin gold ring, muddy, and warm from her pocket.",
                Effects = new[] { DialogueEffect.Give(Ring), DialogueEffect.Set(WidowRing) },
            },
            new() { Speaker = "kael", Line = "Eight crowns of gold, melted down. You're giving it back. Of course you are, chief.", Conditions = new[] { DialogueCondition.With("kael") } },
            new() { Speaker = "brannock", Line = "Lass'll make a quartermaster one day. Or a pirate.", Conditions = new[] { DialogueCondition.With("brannock") } },
            new() { Speaker = "mira", Line = "Gold worn that thin has been on one finger most of a lifetime.", Conditions = new[] { DialogueCondition.With("mira") } },
        },
    };

    /// <summary>Maud with her ring back: Edric's amulet (the Amulet of Vigour), and what she'd pay you.</summary>
    /// <remarks>Listed before Townspeople's WidowWaiting in the catalog, so it wins.</remarks>
    public static readonly DialogueScript WidowReturn = new()
    {
        Id = "sq-widow-return",
        With = "maud",
        Marker = MarkerKind.Quest,
        Needs = new[] { WidowRing },
        Unless = new[] { WidowDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "maud", Line = "You've mud to the knee, the pair of you. What have you been doing?" },
            new() { Speaker = Speakers.Narrator, Line = "You hold out the ring. She doesn't take it at first." },
            new() { Speaker = "maud", Direction = "turning it to the light", Line = "Ring true. He said it every morning on the tower stairs. I thought it was the silliest thing." },
            new()
            {
                Speaker = "maud", Line = "Take his amulet. Thirty years up and down that tower with it on, and he never once ran out of wind.",
                Effects = new[] { DialogueEffect.Take(Ring), DialogueEffect.Loot("amulet-of-vigour") },
            },
            new()
            {
                Speaker = "maud", Line = "And something for your trouble. It isn't much, but it's yours.",
                Options = new DialogueOption[]
                {
                    new() { Text = "Thank you, Maud.", Next = "thanks", Effects = new[] { DialogueEffect.Gold(15) } },
                    new()
                    {
                        Text = "Keep it. Buy the gulls something.", Next = "gulls",
                        Effects = new[] { DialogueEffect.Set(WidowRefused), DialogueEffect.Add(Meters.Bond, 2), DialogueEffect.Add(Meters.Fame, 1) },
                    },
                    new()
                    {
                        Text = "We'll take it. Gulls eat for free.", Next = "free",
                        Conditions = new[] { DialogueCondition.Speaks(Voice.Pragmatic) }, Locked = true,
                        Effects = new[] { DialogueEffect.Gold(15) },
                    },
                },
            },
            new() { Id = "thanks", Speaker = "maud", Line = "Don't thank me. Spend it on something warm. You both look like you sleep in boats.", Next = "close" },
            new() { Id = "gulls", Speaker = "maud", Line = "Edric would have liked you. I've said that already, haven't I. I'll say it again.", Next = "close" },
            new() { Id = "free", Speaker = "maud", Direction = "a small laugh", Line = "They do, don't they. Edric always said they had the best of the bargain." },
            new()
            {
                Id = "close", Speaker = SoulBound, Direction = "to {name}, quietly", Line = "First thing in this city that's gone right for someone who doesn't own a ship.",
                Effects = new[] { DialogueEffect.Set(WidowDone), DialogueEffect.Experience(150) },
            },
        },
    };

    /// <summary>Maud after that.</summary>
    public static readonly DialogueScript WidowAfter = new()
    {
        Id = "sq-widow-after",
        With = "maud",
        Needs = new[] { WidowDone },
        Nodes = new DialogueNode[] { new() { Speaker = "maud", Line = "I've a mind to go up the tower and ring the bells myself. Badly. He'd laugh." } },
    };

    /// <summary>Sister Hesper once Maud has her ring: what Maud did with the noon bell.</summary>
    /// <remarks>Listed before Townspeople's Hesper in the catalog, so it wins once, whether you've met her or not.</remarks>
    public static readonly DialogueScript WidowHesper = new()
    {
        Id = "sq-widow-hesper",
        With = "hesper",
        Needs = new[] { WidowDone },
        Unless = new[] { HesperHeard },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hesper", Line = "Maud came up the steps this morning with her ring on, and asked to ring the noon bell herself." },
            new() { Speaker = "hesper", Direction = "smiling", Line = "She rang it badly. It's the first time this year the bells have sounded like somebody meant them." },
            new() { Speaker = SoulBound, Line = "Ring true.", Effects = new[] { DialogueEffect.Set(HesperHeard) } },
        },
    };

    // ------------------------------------------------------------------------------------------
    // SQ-Cellar: rats in the Flagon.
    // ------------------------------------------------------------------------------------------

    /// <summary>The dark at the bottom of the cellar stairs, from the trigger there once Pip has told you: the "rats", and what to do about them.</summary>
    public static readonly DialogueScript CellarDark = new()
    {
        Id = "sq-cellar-dark",
        Map = "gilded-flagon",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = Speakers.Narrator, Line = "Barrels, cold stone, and the smell of the canal. Low down in the dark, eyes. More than two, and they don't blink." },
            new() { Speaker = SoulBound, Direction = "under their breath", Line = "Rats as big as cats, Pip said." },
            new() { Speaker = "sera", Line = "Those aren't rats. Gloomfang whelps, three. The smoke's in their eyes already.", Conditions = new[] { DialogueCondition.With("sera") } },
            new() { Speaker = SoulBound, Line = "Those aren't rats. Rats don't have teeth like that. Wolf pups, and something's wrong with their eyes.", Conditions = new[] { DialogueCondition.Without("sera") } },
            new()
            {
                Speaker = Speakers.Narrator, Line = "Behind them a grate stands open on black water. They've been chewing the Flagon's hams.",
                Options = new DialogueOption[]
                {
                    new() { Text = "(Draw steel.)", Next = DialogueScript.End, Effects = new[] { DialogueEffect.Fight(WhelpsFight) } },
                    new()
                    {
                        Text = "(Raise the lamp and drive them back to the grate.)",
                        Check = new DialogueCheck
                        {
                            Label = "HANDLE ANIMAL", Ability = Ability.Wisdom,
                            Advantage = new[] { DialogueCondition.With("sera"), DialogueCondition.IsClass(ClassId.Druid), DialogueCondition.IsClass(ClassId.LodgeRanger) },
                        },
                        OnSuccess = "scared", OnFailure = "lunge",
                    },
                    new() { Text = "(Back up the stair and think about it.)", Next = "back" },
                },
            },
            new()
            {
                Id = "scared", Speaker = Speakers.Narrator, Line = "One of them breaks for the grate and the black water past it. The other two don't.",
                Effects = new[] { DialogueEffect.Set(CellarScared) },
            },
            new()
            {
                Speaker = SoulBound, Line = "Two. Two I can manage.",
                Effects = new[] { DialogueEffect.Fight(FewWhelpsFight) }, Next = DialogueScript.End,
            },
            new() { Id = "lunge", Speaker = Speakers.Narrator, Line = "The lamp gutters. They come all at once." },
            new() { Speaker = SoulBound, Line = "Here they come!", Effects = new[] { DialogueEffect.Fight(WhelpsFight) }, Next = DialogueScript.End },
            new() { Id = "back", Speaker = SoulBound, Line = "Fine by me. They'll still be here. That's rather the problem." },
        },
    };

    /// <summary>After the whelps: the grate they came through, and what the Red Gulls left behind it.</summary>
    public static readonly DialogueScript CellarWhelpsAfter = new()
    {
        Id = "sq-cellar-whelps-after",
        Map = "gilded-flagon",
        Nodes = new DialogueNode[]
        {
            new()
            {
                Speaker = Speakers.Narrator, Line = "In the back wall the canal grate hangs off one hinge. Somebody levered it out from the water side.",
                Effects = new[] { DialogueEffect.Set(CellarScared) },
            },
            new() { Speaker = SoulBound, Line = "So that's how they got in. Followed the smell of stew up the culvert." },
            new() { Speaker = Speakers.Narrator, Line = "Wedged behind a barrel there's a sack with a red bandana knotted round its neck, and a purse heavy with copper." },
            new() { Speaker = SoulBound, Direction = "jaw tight", Line = "Red Gulls. They've been using the Flagon's cellar for a back door. That's their dock tax, that is." },
            new() { Speaker = "kael", Line = "Twelve crowns in copper, give or take. Nobody's counting it but us, chief.", Conditions = new[] { DialogueCondition.With("kael") } },
            new() { Speaker = "brannock", Line = "Grate's the only way in. Bar it and they're shut out.", Conditions = new[] { DialogueCondition.With("brannock") } },
            new()
            {
                Speaker = SoulBound, Line = "Well?",
                Options = new DialogueOption[]
                {
                    new() { Text = "(Pocket the purse.)", Next = "pocket", Effects = new[] { DialogueEffect.Gold(12), DialogueEffect.Add(Meters.Bond, -1) } },
                    new()
                    {
                        Text = "It goes back to the harbour. Netty will know whose.", Next = "harbour",
                        Effects = new[] { DialogueEffect.Set(CellarCoinsBack), DialogueEffect.Add(Meters.Bond, 2) },
                    },
                    new()
                    {
                        Text = "Half for us. Half for the harbour.", Next = "half",
                        Conditions = new[] { DialogueCondition.Speaks(Voice.Pragmatic) }, Locked = true,
                        Effects = new[] { DialogueEffect.Gold(6), DialogueEffect.Set(CellarCoinsBack), DialogueEffect.Add(Meters.Bond, 1) },
                    },
                },
            },
            new() { Id = "pocket", Speaker = SoulBound, Direction = "flatly", Line = "Netty paid some of that. So did Tomas.", Next = "bar" },
            new() { Id = "harbour", Speaker = SoulBound, Line = "Netty will have it sorted by supper. She keeps a list in her head of every copper they've had.", Next = "bar" },
            new() { Id = "half", Speaker = SoulBound, Line = "Cove sums. Fair enough.", Next = "bar" },
            new() { Id = "bar", Speaker = Speakers.Narrator, Line = "You jam the grate shut with a barrel stave. It'll hold till a smith sees to it." },
            new() { Speaker = SoulBound, Line = "Pip owes us a very big boot." },
        },
    };

    /// <summary>Pip once the cellar is clear: the board's pay and the potions from behind the bar.</summary>
    /// <remarks>Listed before Townspeople's CellarAfter in the catalog, so it wins.</remarks>
    public static readonly DialogueScript CellarReturn = new()
    {
        Id = "sq-cellar-return",
        With = "pip",
        Marker = MarkerKind.Quest,
        Needs = new[] { CellarCleared },
        Unless = new[] { CellarDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "pip", Line = "You went down there and came back up, both of you. All your fingers?" },
            new() { Speaker = SoulBound, Line = "Wolf pups, Pip. Not rats. They came up the canal culvert after the hams." },
            new() { Speaker = "pip", Direction = "going pale", Line = "Wolf pups in my cellar. I'm telling the boss you're heroes, and I'm telling her I'm retired from cellars." },
            new()
            {
                Speaker = "pip", Line = "She says this is from the board. And potions from behind the bar, for the bites.",
                Effects = new[] { DialogueEffect.Gold(25), DialogueEffect.Loot("healing-potion", 2), DialogueEffect.Experience(150) },
            },
            new()
            {
                Speaker = "pip", Line = "Big boot, I said. I was right, wasn't I?",
                Options = new DialogueOption[]
                {
                    new() { Text = "Get that grate barred properly. Tonight.", Next = "grate" },
                    new()
                    {
                        Text = "You were right. Next time, bring the boot yourself.", Next = "no",
                        Conditions = new[] { DialogueCondition.Speaks(Voice.Witty) }, Locked = true,
                    },
                    new() { Text = "(Ruffle his hair.)", Next = "hair" },
                },
            },
            new() { Id = "grate", Speaker = "pip", Line = "Halden's coming round with an iron bar. I asked very nicely. I cried a bit.", Next = "done" },
            new() { Id = "no", Speaker = "pip", Line = "No.", Next = "done" },
            new() { Id = "hair", Speaker = "pip", Line = "Oi. I've a tray.", Next = "done" },
            new()
            {
                Id = "done", Speaker = "mira", Line = "If anyone was bitten, I'd like to see it. Gloomfang bites go bad.",
                Conditions = new[] { DialogueCondition.With("mira") },
            },
            new() { Speaker = SoulBound, Line = "Free stew?", Effects = new[] { DialogueEffect.Set(CellarDone) } },
            new() { Speaker = "pip", Line = "For a week. Don't push it." },
        },
    };

    /// <summary>Pip after that.</summary>
    public static readonly DialogueScript CellarThanks = new()
    {
        Id = "sq-cellar-thanks",
        With = "pip",
        Needs = new[] { CellarDone },
        Nodes = new DialogueNode[] { new() { Speaker = "pip", Line = "Cellar's barred. I still go down the stairs backwards. Just in case." } },
    };

    /// <summary>Netty once the Red Gulls' purse has gone back to the harbor.</summary>
    /// <remarks>Listed before Townspeople's Netty in the catalog, so it wins once.</remarks>
    public static readonly DialogueScript CellarNetty = new()
    {
        Id = "sq-cellar-netty",
        With = "netty",
        Needs = new[] { CellarCoinsBack, CellarDone },
        Unless = new[] { NettyHeard },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "netty", Direction = "not looking up from the net", Line = "Somebody left a purse of copper on my step. Note in it, in Pip's hand: 'From the Red Gulls, sorry.'" },
            new() { Speaker = "netty", Line = "I've a list. Tomas is getting his back first. He'll pretend he doesn't want it." },
            new() { Speaker = SoulBound, Line = "Make him take it.", Effects = new[] { DialogueEffect.Set(NettyHeard) } },
        },
    };

    // ------------------------------------------------------------------------------------------
    // SQ-Ledger: the missing ledger.
    // ------------------------------------------------------------------------------------------

    /// <summary>Wren in the market, who knows every boy in a red scarf.</summary>
    /// <remarks>Listed before Townspeople's Wren in the catalog, so it wins once Osric has told you, whether you've met her or not.</remarks>
    public static readonly DialogueScript LedgerWren = new()
    {
        Id = "sq-ledger-wren",
        With = "wren",
        Marker = MarkerKind.Quest,
        Needs = new[] { Townspeople.LedgerHeard },
        Unless = new[] { LedgerLead },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "wren", Line = "Whatever it is, I didn't. My pockets are empty. Look." },
            new() { Speaker = SoulBound, Line = "We're after a boy in a red scarf. He took a green book off Osric the clothier." },
            new()
            {
                Speaker = "wren", Direction = "narrowing her eyes", Line = "Lots of boys have red scarves. It's the fashion. The Red Gulls' fashion.",
                Options = new DialogueOption[]
                {
                    new()
                    {
                        Text = "(Give her two gold.)", Next = "tell",
                        Conditions = new[] { DialogueCondition.HasGold(2) }, Locked = true,
                        Effects = new[] { DialogueEffect.Gold(-2) },
                    },
                    new()
                    {
                        Text = "We put the Red Gulls in the harbour. You saw.",
                        Check = new DialogueCheck { Label = "PERSUADE", Advantage = new[] { DialogueCondition.Speaks(Voice.Honorable) } },
                        OnSuccess = "tell", OnFailure = "nope",
                    },
                    new()
                    {
                        Text = "Tell me, and I'll tell you which pocket the money's in.", Next = "pocket",
                        Conditions = new[] { DialogueCondition.Speaks(Voice.Witty) }, Locked = true,
                    },
                },
            },
            new() { Id = "pocket", Speaker = "wren", Line = "Left one. Everybody's is the left one. But fine, you made me laugh.", Next = "tell" },
            new() { Id = "nope", Speaker = "wren", Line = "Never heard of him. Never heard of you." },
            new() { Speaker = SoulBound, Line = "He'll sell every debt in that book to men with cudgels, Wren. Half the Low Ring owes Osric for a coat." },
            new() { Speaker = "wren", Direction = "scowling", Line = "My mam owes him for two. Fine." },
            new() { Id = "tell", Speaker = "wren", Line = "That's Gil. He runs for the Red Gulls. He took it down to the docks, to the warehouse they never rob." },
            new()
            {
                Speaker = SoulBound, Line = "A warehouse the Red Gulls never rob. Because it's theirs.",
                Effects = new[] { DialogueEffect.Set(LedgerLead) },
            },
            new() { Speaker = "wren", Line = "You never heard it from me. I wasn't here. I'm not here now." },
        },
    };

    /// <summary>The tally clerk in the docks warehouse, sitting on the ledger, with two Red Gulls watching him.</summary>
    public static readonly DialogueScript LedgerClerk = new()
    {
        Id = "sq-ledger-clerk",
        With = "tally-clerk",
        Map = "warehouse",
        Marker = MarkerKind.Quest,
        Needs = new[] { LedgerLead },
        Unless = new[] { LedgerGot },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "tally-clerk", Line = "Ninety-nine, a hundred. We're closed. We're always closed." },
            new() { Speaker = SoulBound, Line = "Green book, brass corners. It's under your elbow." },
            new() { Speaker = "tally-clerk", Direction = "not moving his elbow", Line = "Inventory." },
            new()
            {
                Speaker = "ledger-gull-1", Line = "It's the two from the harbour. Grell's still walking funny.",
                Options = new DialogueOption[]
                {
                    new()
                    {
                        Text = "Hand it over and nobody goes in the harbour.",
                        Check = new DialogueCheck
                        {
                            Label = "INTIMIDATE", Ability = Ability.Strength, Dc = 15,
                            Advantage = new[] { DialogueCondition.With("brannock"), DialogueCondition.IsClass(ClassId.Fighter) },
                        },
                        OnSuccess = "folds", OnFailure = "fight",
                    },
                    new()
                    {
                        Text = "Osric's sent for the Watch. They're a street away.",
                        Check = new DialogueCheck { Label = "DECEIVE", Advantage = new[] { DialogueCondition.Speaks(Voice.Witty) } },
                        OnSuccess = "folds", OnFailure = "fight",
                    },
                    new() { Text = "(Draw steel.)", Next = "fight" },
                },
            },
            new() { Id = "fight", Speaker = "ledger-gull-1", Line = "Get them!", Effects = new[] { DialogueEffect.Fight(GullsFight) }, Next = DialogueScript.End },
            new() { Id = "folds", Speaker = "ledger-gull-2", Line = "Not for one book. Not for Gil's book." },
            new() { Speaker = Speakers.Narrator, Line = "The Red Gulls go out the back. Not fast, and looking at you all the way." },
            new()
            {
                Speaker = "tally-clerk", Line = "Take it. I only count things. I count them for whoever's paying.",
                Effects = new[] { DialogueEffect.Give(Book), DialogueEffect.Set(LedgerGot) },
            },
            new()
            {
                Speaker = Speakers.Narrator, Line = "A green book with brass corners. The clasp isn't locked.",
                Options = Opening("read", "shut"),
            },
            new() { Id = "read", Speaker = Speakers.Narrator, Line = "Names and sums in a neat hand. Half the Low Ring owes Osric for a coat or two." },
            new() { Speaker = Speakers.Narrator, Line = "On the last page: 'The Lord Chancellor's household. Plum silk, three bolts. Eleven months unpaid.'" },
            new() { Speaker = SoulBound, Line = "Three bolts of plum silk and a carriage with gold wheels, and his tailor waits." },
            new() { Speaker = "kael", Line = "That page is worth more than the book, chief.", Conditions = new[] { DialogueCondition.With("kael") }, Next = DialogueScript.End },
            new() { Id = "shut", Speaker = SoulBound, Line = "'Ideally,' he said. Fine. Ideally." },
        },
    };

    /// <summary>After the Red Gulls in the warehouse: the clerk hands over the ledger, and whether you open it.</summary>
    public static readonly DialogueScript LedgerGullsAfter = new()
    {
        Id = "sq-ledger-gulls-after",
        Map = "warehouse",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "tally-clerk", Direction = "from under the desk", Line = "I only count things. I count them for whoever's paying. Today that's you." },
            new()
            {
                Speaker = Speakers.Narrator, Line = "He slides a green book with brass corners across the desk. The clasp isn't locked.",
                Effects = new[] { DialogueEffect.Give(Book), DialogueEffect.Set(LedgerGot) },
                Options = Opening("read", "shut"),
            },
            new() { Id = "read", Speaker = Speakers.Narrator, Line = "Names and sums in a neat hand. Half the Low Ring owes Osric for a coat or two." },
            new() { Speaker = Speakers.Narrator, Line = "On the last page: 'The Lord Chancellor's household. Plum silk, three bolts. Eleven months unpaid.'" },
            new() { Speaker = SoulBound, Line = "Three bolts of plum silk and a carriage with gold wheels, and his tailor waits." },
            new() { Speaker = "kael", Line = "That page is worth more than the book, chief.", Conditions = new[] { DialogueCondition.With("kael") }, Next = DialogueScript.End },
            new() { Id = "shut", Speaker = SoulBound, Line = "'Ideally,' he said. Fine. Ideally." },
        },
    };

    /// <summary>Osric with his ledger back.</summary>
    /// <remarks>Listed before Townspeople's LedgerAfter in the catalog, so it wins.</remarks>
    public static readonly DialogueScript LedgerReturn = new()
    {
        Id = "sq-ledger-return",
        With = "osric",
        Marker = MarkerKind.Quest,
        Needs = new[] { LedgerGot },
        Unless = new[] { LedgerDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "osric", Direction = "both hands out", Line = "That's it. Green, with the brass corners. Fifteen years of it." },
            new()
            {
                Speaker = "osric", Line = "Was it, ah. Was it opened at all?",
                Options = new DialogueOption[]
                {
                    new() { Text = "Not by us.", Next = "unopened" },
                    new()
                    {
                        Text = "We read it. The Chancellor owes you for three bolts of silk.", Next = "chancellor",
                        Conditions = new[] { DialogueCondition.Is(LedgerRead) }, Locked = true,
                    },
                    new() { Text = "Does it matter?", Next = "matter" },
                },
            },
            // If you did open it, the Soul-Bound backs the lie first. A line whose conditions fail follows its own Next,
            // so this one has none and drops to Osric's, which is said either way.
            new() { Id = "unopened", Speaker = SoulBound, Direction = "not looking at you", Line = "Not by us. Course not.", Conditions = new[] { DialogueCondition.Is(LedgerRead) } },
            new() { Speaker = "osric", Line = "Marvellous. You've no idea. Really, no idea.", Next = "pay" },
            new() { Id = "chancellor", Speaker = "osric", Direction = "very quietly", Line = "Please don't say that in a market. Please don't say it anywhere." },
            new() { Speaker = "osric", Line = "He'll pay. They always pay in the end. Or they make you sorry you asked.", Next = "pay" },
            new() { Id = "matter", Speaker = "osric", Line = "In my trade, being quiet is half the price of the cloth.", Next = "pay" },
            new()
            {
                Id = "pay", Speaker = "osric", Line = "Here. The best cloak in my shop, and I'm not only saying that because you're standing in it.",
                Effects = new[]
                {
                    DialogueEffect.Take(Book), DialogueEffect.Loot("cloak-of-protection"), DialogueEffect.Gold(30),
                    DialogueEffect.Experience(150), DialogueEffect.Set(LedgerDone),
                },
            },
            new() { Speaker = SoulBound, Line = "Lined, too. {name}, you look like somebody who owns a ship." },
        },
    };

    /// <summary>Osric after that.</summary>
    public static readonly DialogueScript LedgerThanks = new()
    {
        Id = "sq-ledger-thanks",
        With = "osric",
        Needs = new[] { LedgerDone },
        Nodes = new DialogueNode[] { new() { Speaker = "osric", Line = "Green book, back where it belongs. If anyone asks, you never saw a page of it." } },
    };

    // ------------------------------------------------------------------------------------------
    // SQ-Tollroad: the tollroad bandits.
    // ------------------------------------------------------------------------------------------

    /// <summary>The highwaymen's camp at the fork, from the trigger there once Brisk has told you: the toll, and who they really are.</summary>
    public static readonly DialogueScript TollroadCamp = new()
    {
        Id = "sq-tollroad-camp",
        Map = "road",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hob", Line = "Road's got a toll on it now. A crown a head. Two for anybody with a sword." },
            new() { Speaker = SoulBound, Line = "Says who?" },
            new() { Speaker = "hob", Line = "Says me, and him, and him, and the axe." },
            new()
            {
                Speaker = Speakers.Narrator, Line = "Their axes are notched, and their hands are black to the wrist.",
                Options = new DialogueOption[]
                {
                    new() { Text = "(Draw steel.)", Next = "steel" },
                    new()
                    {
                        Text = "Those are charcoal-burners' hands. What happened?",
                        Check = new DialogueCheck { Label = "INSIGHT", Ability = Ability.Wisdom, Advantage = new[] { DialogueCondition.With("sera") } },
                        OnSuccess = "burners", OnFailure = "toll",
                    },
                    new()
                    {
                        Text = "Here's a crown each. Now give the carter his cart.", Next = "paid",
                        Conditions = new[] { DialogueCondition.HasGold(3) }, Locked = true,
                        Effects = new[] { DialogueEffect.Gold(-3) },
                    },
                },
            },
            new() { Id = "paid", Speaker = "hob", Direction = "looking at the coins, not you", Line = "That's the toll. The cart's extra. Who sent you? The Watch?" },
            new() { Speaker = SoulBound, Line = "Brisk. And his dog.", Next = "burners" },
            new() { Id = "toll", Speaker = "hob", Line = "A crown a head. I won't ask twice." },
            new() { Id = "steel", Speaker = SoulBound, Line = "Then don't.", Effects = new[] { DialogueEffect.Fight(BanditsFight) }, Next = DialogueScript.End },
            new()
            {
                Id = "burners", Speaker = "hob", Line = "Fernhollow. We've burned charcoal on the Mirewood's edge since my da's day.",
                Effects = new[] { DialogueEffect.Set(TollroadBurners) },
            },
            new() { Speaker = "hob", Line = "Then the trees went black inside. Burn it and the smoke comes off green and makes you sick. Nobody buys it." },
            new() { Speaker = "sera", Line = "Rot and rain. It's got as far as the edge, then.", Conditions = new[] { DialogueCondition.With("sera") } },
            new() { Speaker = SoulBound, Line = "So you took up robbing carters." },
            new()
            {
                Speaker = "hob", Line = "We took up eating.",
                Options = new DialogueOption[]
                {
                    new()
                    {
                        Text = "Give the carter his cargo and go home. We'll say nothing.",
                        Check = new DialogueCheck
                        {
                            Label = "PERSUADE",
                            Advantage = new[] { DialogueCondition.Speaks(Voice.Honorable), DialogueCondition.Is(TollroadFriends) },
                        },
                        OnSuccess = "home", OnFailure = "proud",
                    },
                    new()
                    {
                        Text = "Go home, or go to Brisk's cells.",
                        Check = new DialogueCheck
                        {
                            Label = "INTIMIDATE", Ability = Ability.Strength,
                            Advantage = new[] { DialogueCondition.With("brannock"), DialogueCondition.IsClass(ClassId.Fighter) },
                        },
                        OnSuccess = "home", OnFailure = "proud",
                    },
                    new() { Text = "Robbing's robbing. (Draw steel.)", Next = "steel" },
                },
            },
            new() { Id = "proud", Speaker = "hob", Line = "Men in boots have been telling us what to do all year. Not you as well.", Next = "steel" },
            new() { Id = "home", Speaker = "hob", Direction = "letting the axe down", Line = "The cart's behind the big oak. All of it. Ask him if we touched his cheese." },
            new()
            {
                Speaker = Speakers.Narrator, Line = "They roll their bedrolls and go west, round the city wall, for the river farms.",
                Effects = new[] { DialogueEffect.Set(TollroadSpared), DialogueEffect.Add(Meters.Bond, 1) },
            },
            new()
            {
                Speaker = SoulBound, Line = "Somebody should be paying them for the charcoal nobody'll buy. Nobody will, though.",
                Effects = new[] { DialogueEffect.Set(TollroadSettled) },
            },
        },
    };

    /// <summary>After the fight at the camp: Hob gives up, and what happens to him.</summary>
    public static readonly DialogueScript TollroadAfterFight = new()
    {
        Id = "sq-tollroad-bandits-after",
        Map = "road",
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "hob", Direction = "on one knee, his axe in the grass", Line = "Enough. We yield. We're charcoal-burners, not soldiers." },
            new() { Speaker = "hob", Line = "From Fernhollow. The trees went black inside, and nobody buys black charcoal.", Conditions = new[] { DialogueCondition.Not(TollroadBurners) } },
            new() { Speaker = "brannock", Line = "Three of them, one sharp axe. They'd not have lasted the winter out here.", Conditions = new[] { DialogueCondition.With("brannock") } },
            new() { Speaker = "kael", Line = "Charcoal at a crown a sack, or the road at a crown a head. I can see why.", Conditions = new[] { DialogueCondition.With("kael") } },
            new() { Speaker = "mira", Line = "Green smoke from black wood. I'd like a sack of that charcoal, if anyone's selling.", Conditions = new[] { DialogueCondition.With("mira") } },
            new()
            {
                Speaker = SoulBound, Line = "The carter's cart?",
                Options = new DialogueOption[]
                {
                    new() { Text = "You'll answer to Sergeant Brisk.", Next = "cells" },
                    new()
                    {
                        Text = "Take your axes and go home.", Next = "home",
                        Effects = new[] { DialogueEffect.Set(TollroadSpared), DialogueEffect.Add(Meters.Bond, 1) },
                    },
                },
            },
            new() { Id = "cells", Speaker = "hob", Line = "Aye. The cells have a roof, at least. The cart's behind the big oak." },
            new() { Speaker = SoulBound, Direction = "flatly", Line = "They're charcoal-burners, {name}. Brisk's cells are full of men like them already.", Next = "settled" },
            new() { Id = "home", Speaker = "hob", Line = "The cart's behind the big oak. All of it. Tell him we never touched his cheese." },
            new() { Speaker = Speakers.Narrator, Line = "They pick up their bedrolls and go west, round the city wall, for the river farms." },
            new()
            {
                Id = "settled", Speaker = SoulBound, Line = "Road's clear, anyway. Brisk will want to hear it.",
                Effects = new[] { DialogueEffect.Set(TollroadSettled) },
            },
        },
    };

    /// <summary>Brisk once the road is clear: the Watch pays, for once.</summary>
    /// <remarks>Listed before every other Brisk script in the catalog, so it wins wherever he is.</remarks>
    public static readonly DialogueScript TollroadReturn = new()
    {
        Id = "sq-tollroad-return",
        With = "brisk",
        Marker = MarkerKind.Quest,
        Needs = new[] { TollroadSettled },
        Unless = new[] { TollroadDone },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "brisk", Line = "Back in one piece. That's more than the carters manage." },
            new() { Speaker = SoulBound, Line = "The road's clear. Charcoal-burners from Fernhollow. Their wood's gone bad." },
            new() { Speaker = "brisk", Line = "And you let them walk. Well. They'd only have eaten my bread.", Conditions = new[] { DialogueCondition.Is(TollroadSpared) } },
            new() { Speaker = "brisk", Line = "And now they're in my cells. Better company than the recruits, I'll say that.", Conditions = new[] { DialogueCondition.Not(TollroadSpared) } },
            new()
            {
                Speaker = "brisk", Line = "The Watch pays when the Watch has coin. Today it has. And a helm nobody's using, since its owner's in Greywatch.",
                Effects = new[] { DialogueEffect.Gold(40), DialogueEffect.Loot("iron-helm"), DialogueEffect.Experience(150), DialogueEffect.Set(TollroadDone) },
            },
            new() { Speaker = SoulBound, Line = "Tell the dog we said hello." },
            new() { Speaker = "brisk", Line = "Nobody tells the dog anything." },
        },
    };

    /// <summary>Brisk after that.</summary>
    public static readonly DialogueScript TollroadThanks = new()
    {
        Id = "sq-tollroad-thanks",
        With = "brisk",
        Needs = new[] { TollroadDone },
        Nodes = new DialogueNode[] { new() { Speaker = "brisk", Line = "Road's quiet. The dog's bored. Mind yourselves." } },
    };

    /// <summary>The carter in the festival square, with his cart back.</summary>
    public static readonly DialogueScript Carter = new()
    {
        Id = "sq-tollroad-carter",
        With = "carter",
        Marker = MarkerKind.Quest,
        Needs = new[] { TollroadSettled },
        Unless = new[] { CarterThanked },
        Nodes = new DialogueNode[]
        {
            new() { Speaker = "carter", Line = "My cart. My cart and my cheese. They never even ate the cheese." },
            new()
            {
                Speaker = "carter", Line = "Here. It's what the toll would have been, and I'd rather it went to you.",
                Effects = new[] { DialogueEffect.Gold(8), DialogueEffect.Set(CarterThanked) },
            },
        },
    };

    /// <summary>The two options at the ledger's clasp: open it or don't.</summary>
    private static DialogueOption[] Opening(string read, string shut) => new DialogueOption[]
    {
        new() { Text = "(Open it.)", Next = read, Effects = new[] { DialogueEffect.Set(LedgerRead) } },
        new() { Text = "(Leave it shut. Osric said unopened.)", Next = shut },
    };
}
