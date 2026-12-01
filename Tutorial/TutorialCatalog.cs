using System;
using System.Collections.Generic;
using LegendQuest.Components;

namespace LegendQuest.Tutorial;

/// <summary>
/// Every tutorial tip, in HOW TO PLAY order, and the ids the game uses for them.
/// </summary>
/// <remarks>
/// A static table like the class catalog, checked at startup, so a tip with no text, a duplicate
/// id, or one too long to read at a glance is caught then instead of showing as a wall of text in
/// play. Combat and inventory tips are written already so their screens only need to call them.
/// Some only appear in HOW TO PLAY: the conversation ones (a conversation fills the screen, so a
/// card can't go over it), and ones with no single moment to show. Only use characters the fonts
/// have: plain ASCII and the middle dot.
/// </remarks>
public static class TutorialCatalog
{
    /// <summary>Walking with the keys or mouse. Shown the first moment you have control.</summary>
    public const string Move = "explore-move";

    /// <summary>Alt shows every badge, name and exit at once. HOW TO PLAY only.</summary>
    public const string ShowAll = "explore-alt";

    /// <summary>Chests, doors, levers and signs. Shown the first time one is in reach.</summary>
    public const string Use = "explore-use";

    /// <summary>Entering a building. Shown the first time you're near a door into one.</summary>
    public const string Enter = "explore-enter";

    /// <summary>M for the map. Shown the first time you're somewhere on the world map.</summary>
    public const string Map = "explore-map";

    /// <summary>Activating a waypoint stone and traveling between them. Shown the first time one is in reach.</summary>
    public const string Waypoint = "explore-waypoint";

    /// <summary>Where every control is. Shown after you've seen a few tips.</summary>
    public const string Help = "explore-help";

    /// <summary>E or click to talk. Shown the first time someone is in reach.</summary>
    public const string Talk = "explore-talk";

    /// <summary>Continuing and answering in a conversation. HOW TO PLAY only, since a conversation fills the screen.</summary>
    public const string Choices = "talk-choices";

    /// <summary>The d20 behind a risky answer. HOW TO PLAY only, for the same reason.</summary>
    public const string Checks = "talk-checks";

    /// <summary>The red "!". Shown the first time there's one.</summary>
    public const string Event = "explore-event";

    /// <summary>The gold "!" over someone not in the party. Shown the first time there's one.</summary>
    public const string Work = "explore-work";

    /// <summary>The objective line under the map name. Shown the first time it changes.</summary>
    public const string Objective = "explore-objective";

    /// <summary>The Lantern Market's quest board. Shown the first time it's in reach.</summary>
    public const string Board = "explore-board";

    /// <summary>Tab and F1 to F4. Shown once there are two of you and you've walked a while.</summary>
    public const string Party = "explore-party";

    /// <summary>A party member has something to say. Shown the first time.</summary>
    public const string Companion = "explore-companion";

    /// <summary>Approval. HOW TO PLAY only, since the toasts already say when it changes.</summary>
    public const string Approval = "party-approval";

    /// <summary>Swapping with whoever is waiting at the Gilded Flagon. Shown the first time anyone is waiting there.</summary>
    public const string Camp = "explore-camp";

    /// <summary>Real-time fighting. The combat screen shows it when the first fight starts and pauses the fight while it's up.</summary>
    public const string CombatStart = "combat-start";

    /// <summary>Targeting a foe. The tutorial fight's first lesson, while you have no target.</summary>
    public const string CombatTarget = "combat-target";

    /// <summary>The cooldown sweep and global cooldown. The lesson after your first skill.</summary>
    public const string CombatCooldown = "combat-cooldown";

    /// <summary>The potion on 6. The lesson the first time you're hurt, or a while after Focus.</summary>
    public const string CombatPotion = "combat-potion";

    /// <summary>The slot in the Focus lesson's body that says how your class fills Focus.</summary>
    public const string FocusSlot = "focus";

    /// <summary>Moving in a fight and stepping out of a marker. The combat screen shows it a bit into the first fight.</summary>
    public const string CombatMove = "combat-move";

    /// <summary>Focus, skill costs, and how your class fills it. The lesson after cooldowns.</summary>
    public const string CombatFocus = "combat-focus";

    /// <summary>Guests and supports. The combat screen shows it in the first fight with an ally.</summary>
    public const string CombatAllies = "combat-allies";

    /// <summary>The auto attack and its swing. The lesson once you have a foe targeted.</summary>
    public const string CombatAttack = "combat-attack";

    /// <summary>Your first skill, on 2. The lesson once your first swing lands.</summary>
    public const string CombatAbility = "combat-ability";

    /// <summary>A foe's telegraph: its wind-up and the floor marker. The combat screen shows it the first time a foe winds up.</summary>
    public const string CombatTelegraph = "combat-telegraph";

    /// <summary>The Soul-Link. The combat screen shows it the first time the sigil is full.</summary>
    public const string CombatSoulLink = "combat-soul-link";

    /// <summary>Being Downed and reviving someone. The combat screen shows it the first time a party member goes down.</summary>
    public const string CombatDowned = "combat-downed";

    /// <summary>Winning. The combat screen shows it after the first fight you win.</summary>
    public const string CombatVictory = "combat-victory";

    /// <summary>I for the bag and C for the sheet. Shown the next time something goes in the bag after the loot tip (another chest, or a purchase), unless the bag was already opened.</summary>
    public const string InventoryOpen = "inventory-open";

    /// <summary>Equipping gear. The inventory shows it the first time it opens.</summary>
    public const string InventoryEquip = "inventory-equip";

    /// <summary>Potions. The inventory shows it the first time it opens with one in the bag.</summary>
    public const string InventoryPotion = "inventory-potion";

    /// <summary>Loot going in the bag. The map shows it the first time anything comes out of a chest.</summary>
    public const string Loot = "loot";

    /// <summary>Max characters in a title or body so every tip reads at a glance: a title fits one row of the card, a body three.</summary>
    private const int LongestTitle = 26;
    private const int LongestBody = 120;

    /// <summary>Max characters on one key cap, so a row of them fits under the body.</summary>
    private const int LongestKey = 12;

    /// <summary>Max key caps per tip.</summary>
    private const int MostKeys = 6;

    /// <summary>Every id the game uses by name. Each needs a row, so a tip renamed in the table but not here shows up at startup.</summary>
    private static readonly string[] Called =
    {
        Move, ShowAll, Use, Enter, Map, Waypoint, Help, Talk, Choices, Checks, Event, Work, Objective, Board,
        Party, Companion, Approval, Camp, CombatStart, CombatTarget, CombatMove, CombatAttack, CombatAbility, CombatCooldown,
        CombatFocus, CombatPotion, CombatTelegraph, CombatSoulLink, CombatAllies, CombatDowned, CombatVictory, InventoryOpen, InventoryEquip,
        InventoryPotion, Loot,
    };

    private static readonly TutorialTip[] Table =
    {
        // Exploring.
        new()
        {
            Id = Move, Topic = TipTopic.Exploring, Title = "Finding your feet",
            Body = "Walk with WASD or the arrows, or click the ground to walk there. The dotted line shows the way first.",
            Keys = new[] { "W", "A", "S", "D", KeyCaps.Click },
        },
        new()
        {
            Id = ShowAll, Topic = TipTopic.Exploring, Title = "Everything at once",
            Body = "Hold Alt to see every door's badge, every name and every way out of the room.",
            Keys = new[] { "ALT" },
        },
        new()
        {
            Id = Use, Topic = TipTopic.Exploring, Title = "Chests, doors and levers",
            Body = "When something's name comes up over it, E opens, pulls or reads it. Click it and you'll walk over to do the same.",
            Keys = new[] { "E", KeyCaps.Click },
        },
        new()
        {
            Id = Enter, Topic = TipTopic.Exploring, Title = "Going inside",
            Body = "Walk into a building's door to go in, and back out through it to leave.",
        },
        new()
        {
            Id = Map, Topic = TipTopic.Exploring, Title = "The map", Anchor = TipAnchor.TopRight,
            Body = "M opens the map: all you've seen of this place, and the world beyond it. Tab turns between the two.",
            Keys = new[] { "M", "TAB" },
        },
        new()
        {
            Id = Waypoint, Topic = TipTopic.Exploring, Title = "Waypoint stones",
            Body = "Use a waypoint stone to wake it. From any stone you've woken, you can travel to any other.",
            Keys = new[] { "E" },
        },
        new()
        {
            Id = Help, Topic = TipTopic.Exploring, Title = "Every control", Anchor = TipAnchor.TopRight,
            Body = "Forgotten a key? Press Esc and pick HOW TO PLAY. Every control and every tip is there.",
            Keys = new[] { "ESC" },
        },

        // Talking and the story.
        new()
        {
            Id = Talk, Topic = TipTopic.Story, Title = "Someone to talk to",
            Body = "When a name and E · TALK come up over someone, press E to talk to them. Or click them from anywhere.",
            Keys = new[] { "E", KeyCaps.Click },
        },
        new()
        {
            Id = Choices, Topic = TipTopic.Story, Title = "Saying your piece",
            Body = "Enter, Space or a click carries a conversation on. At a question, answer with 1 to 4, or click one.",
            Keys = new[] { "ENTER", "1-4", KeyCaps.Click },
        },
        new()
        {
            Id = Checks, Topic = TipTopic.Story, Title = "The dice",
            Body = "An answer with a die by it is a risk: a d20, plus what you're good at, against a number. Space rolls.",
            Keys = new[] { "SPACE" },
        },
        new()
        {
            Id = Event, Topic = TipTopic.Story, Title = "A red mark",
            Body = "A red ! is something about to happen. Walk up to it and it starts. An arrow at the edge points to one out of sight.",
        },
        new()
        {
            Id = Work, Topic = TipTopic.Story, Title = "A gold mark",
            Body = "A gold ! is someone with work for you, or waiting to hear how it went. Talk to them.",
            Keys = new[] { "E" },
        },
        new()
        {
            Id = Objective, Topic = TipTopic.Story, Title = "What's next", Anchor = TipAnchor.TopLeft,
            Body = "The gold line under the place's name is what you're to do next. It moves on as the story does.",
        },
        new()
        {
            Id = Board, Topic = TipTopic.Story, Title = "The quest board",
            Body = "Anyone with a problem and a coin posts it here. Read the board, or ask Fennick beside it.",
            Keys = new[] { "E" },
        },

        // The party.
        new()
        {
            Id = Party, Topic = TipTopic.Party, Title = "Your party", Anchor = TipAnchor.AboveStrip,
            Body = "Tab changes who you're controlling, or F1 to F4 picks one. The rest follow. Clicking a card works too.",
            Keys = new[] { "TAB", "F1-F4", KeyCaps.Click },
        },
        new()
        {
            Id = Companion, Topic = TipTopic.Party, Title = "Something to say", Anchor = TipAnchor.AboveStrip,
            Body = "A gold ! over one of the party means they've something to say. Press E beside them, or click them.",
            Keys = new[] { "E", KeyCaps.Click },
        },
        new()
        {
            Id = Approval, Topic = TipTopic.Party, Title = "What they think",
            Body = "Your companions notice what you say and do. When one approves or disapproves, you'll hear about it.",
        },
        new()
        {
            Id = Camp, Topic = TipTopic.Party, Title = "Waiting at the Flagon",
            Body = "Four can travel together. Anyone else waits here: talk to them to swap them in for someone with you.",
            Keys = new[] { "E" },
        },

        // Fighting: the tutorial fight's lessons in teaching order (Story/11-combat.md section 7.2), each
        // pausing the fight while it's up, then the ones any fight shows the first time.
        new()
        {
            Id = CombatStart, Topic = TipTopic.Combat, Title = "A fight", Anchor = TipAnchor.Centre, Blocking = true,
            Body = "Fights are in real time, where you stand. Your companions fight on their own; you lead. Click a foe to begin.",
        },
        new()
        {
            Id = CombatTarget, Topic = TipTopic.Combat, Title = "Pick a foe", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Click a foe to target it: its frame comes up at the top and a ring marks it. Tab picks the nearest.",
            Keys = new[] { KeyCaps.Click, "TAB" },
        },
        new()
        {
            Id = CombatAttack, Topic = TipTopic.Combat, Title = "The auto attack", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Targeted, you walk into reach and swing on your own. The bar over slot 1 is the swing; 1 stops it.",
            Keys = new[] { "1" },
        },
        new()
        {
            Id = CombatAbility, Topic = TipTopic.Combat, Title = "Your first skill", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Press 2 or click the slot to use your first skill on your target. 3 to 5 come as your class rank grows.",
            Keys = new[] { "2", KeyCaps.Click },
        },
        new()
        {
            Id = CombatCooldown, Topic = TipTopic.Combat, Title = "Cooldowns", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "The dark sweep is the skill cooling down. Skills share a short global cooldown too, so they can't all go at once.",
        },
        new()
        {
            Id = CombatFocus, Topic = TipTopic.Combat, Title = "Focus", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Skills cost Focus, the blue bar under your health. {focus}",
            Fill = new Dictionary<string, string> { [FocusSlot] = "Each class fills it its own way." },
        },
        new()
        {
            Id = CombatPotion, Topic = TipTopic.Combat, Title = "A potion", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Hurt? 6 drinks the bag's best healing potion. It takes half a minute to come round again, so keep it for need.",
            Keys = new[] { "6" },
        },
        new()
        {
            Id = CombatTelegraph, Topic = TipTopic.Combat, Title = "Big moves", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "A foe winding up a big move marks the floor it will hit. Step out of the marker before it fills.",
        },
        new()
        {
            Id = CombatSoulLink, Topic = TipTopic.Combat, Title = "The Soul-Link", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Hit the same foe as the Soul-Bound and the sigil fills. Full, press 7 and the two of you strike as one.",
            Keys = new[] { "7" },
        },
        new()
        {
            Id = CombatMove, Topic = TipTopic.Combat, Title = "On the move", Anchor = TipAnchor.Right,
            Body = "Walk with the keys or click the floor. Moving doesn't stop your auto attack, but it breaks a cast.",
            Keys = new[] { "W", "A", "S", "D", KeyCaps.Click },
        },
        new()
        {
            Id = CombatAllies, Topic = TipTopic.Combat, Title = "Help at hand", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "Some fights bring allies. A guest fights beside you; a support acts from behind on its own timer.",
        },
        new()
        {
            Id = CombatDowned, Topic = TipTopic.Combat, Title = "Downed", Anchor = TipAnchor.Right, HoldsFight = true,
            Body = "At 0 hit points a friend goes down and rolls against death. Heal them, or click them to help them up.",
            Keys = new[] { KeyCaps.Click },
        },
        new()
        {
            Id = CombatVictory, Topic = TipTopic.Combat, Title = "The fight's won", Anchor = TipAnchor.Right,
            Body = "Everyone who fought gets the experience and class points, and whatever the fallen carried is yours to take.",
        },

        // Gear.
        new()
        {
            Id = InventoryOpen, Topic = TipTopic.Gear, Title = "The bag",
            Body = "I opens the party's bag, and C the character sheet: what everyone's wearing, and how they're doing.",
            Keys = new[] { "I", "C" },
        },
        new()
        {
            Id = InventoryEquip, Topic = TipTopic.Gear, Title = "Wearing it",
            Body = "Click a piece of gear to put it on whoever you've picked. What they wear shows on them as they walk.",
            Keys = new[] { KeyCaps.Click },
        },
        new()
        {
            Id = InventoryPotion, Topic = TipTopic.Gear, Title = "Potions",
            Body = "Drink a healing potion from the bag, or in a fight as a bonus action. It's worth keeping a couple.",
        },
        new()
        {
            Id = Loot, Topic = TipTopic.Gear, Title = "Something for you",
            Body = "Whatever you find goes in the party's bag. Press I to look through it.",
            Keys = new[] { "I" },
        },
    };

    private static readonly Dictionary<string, TutorialTip> ById = new();

    /// <summary>Builds the lookup and checks every tip has text, reads at a glance, and uses an id listed here.</summary>
    /// <remarks>Throws on purpose so a bad row shows up at startup.</remarks>
    static TutorialCatalog()
    {
        foreach (TutorialTip tip in Table)
        {
            if (string.IsNullOrWhiteSpace(tip.Title) || string.IsNullOrWhiteSpace(tip.Body))
                throw new InvalidOperationException($"Tutorial tip {tip.Id} has no title or no words.");
            if (tip.Title.Length > LongestTitle)
                throw new InvalidOperationException($"Tutorial tip {tip.Id}'s title is {tip.Title.Length} letters, past the {LongestTitle} that fit on its card.");
            if (tip.Words().Length > LongestBody)
                throw new InvalidOperationException($"Tutorial tip {tip.Id} is {tip.Words().Length} letters long, past the {LongestBody} that read at a glance. Split it, or say it shorter.");
            if (tip.Keys.Count > MostKeys)
                throw new InvalidOperationException($"Tutorial tip {tip.Id} shows {tip.Keys.Count} keys, past the {MostKeys} that fit under it.");
            foreach (string key in tip.Keys)
            {
                if (string.IsNullOrWhiteSpace(key) || key.Length > LongestKey)
                    throw new InvalidOperationException($"Tutorial tip {tip.Id} has a key cap \"{key}\", which is empty or longer than {LongestKey} letters.");
            }
            if (!ById.TryAdd(tip.Id, tip)) throw new InvalidOperationException($"Two tutorial tips are called {tip.Id}.");
        }

        foreach (string id in Called)
            if (!ById.ContainsKey(id)) throw new InvalidOperationException($"Tutorial tip {id} is called by the game and isn't in TutorialCatalog.");
        if (ById.Count != Called.Length)
            throw new InvalidOperationException($"TutorialCatalog has {ById.Count} tips and {Called.Length} ids to call them by; one of them has no id.");
    }

    /// <summary>Every tip, in HOW TO PLAY order.</summary>
    public static IReadOnlyList<TutorialTip> All => Table;

    /// <summary>Gets a tip by id.</summary>
    /// <param name="id">Its id.</param>
    /// <exception cref="ArgumentException">No tip has that id, so there's a typo where it's called.</exception>
    public static TutorialTip Get(string id) =>
        id is not null && ById.TryGetValue(id, out TutorialTip tip) ? tip : throw new ArgumentException($"There's no tutorial tip called {id}.", nameof(id));
}
