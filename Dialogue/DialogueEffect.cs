using System;
using System.Collections.Generic;
using System.Linq;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Save;
using LegendQuest.Story;

namespace LegendQuest.Dialogue;

/// <summary>
/// Something a line or option does to the game: a flag, a meter, gold, an item, XP, the objective,
/// someone joining, leaving or rejoining, your voice, travel, a shop, a fight, or during a fight's
/// interlude, a change to the fight.
/// </summary>
/// <param name="Kind">What it does.</param>
/// <param name="Id">The flag, meter, item, text, origin, voice, "map spawn", "waiting member", shop, encounter, support, enemy or guest it's about.</param>
/// <param name="Amount">How much, for meters, gold and XP, and how many foes for FightAdd.</param>
public readonly record struct DialogueEffect(EffectKind Kind, string Id, int Amount = 0)
{
    /// <summary>What must be true when its line is said or option picked for it to happen. Null for always.</summary>
    /// <remarks>
    /// Lets one effect in a list depend on the game without its own line, like valencia's rejoin
    /// approval only applying if you claimed her. Checked in order, so an earlier effect in the same
    /// list can make it true.
    /// </remarks>
    public IReadOnlyList<DialogueCondition> Conditions { get; init; }

    /// <summary>Sets a flag.</summary>
    public static DialogueEffect Set(string flag) => new(EffectKind.SetFlag, flag);

    /// <summary>Clears a flag.</summary>
    public static DialogueEffect Clear(string flag) => new(EffectKind.ClearFlag, flag);

    /// <summary>Adds to a meter, or subtracts.</summary>
    public static DialogueEffect Add(string meter, int amount) => new(EffectKind.AddMeter, meter, amount);

    /// <summary>Gives gold.</summary>
    public static DialogueEffect Gold(int amount) => new(EffectKind.Gold, "gold", amount);

    /// <summary>Gives a key item.</summary>
    public static DialogueEffect Give(string item) => new(EffectKind.GiveItem, item);

    /// <summary>Takes a key item back, for one that changes hands.</summary>
    public static DialogueEffect Take(string item) => new(EffectKind.TakeItem, item);

    /// <summary>Sets a meter to a value instead of adding to it.</summary>
    public static DialogueEffect SetMeter(string meter, int value) => new(EffectKind.SetMeter, meter, value);

    /// <summary>Someone joins: into the party if there's room, otherwise to camp.</summary>
    public static DialogueEffect Recruit(string origin) => new(EffectKind.Recruit, origin);

    /// <summary>Someone at camp takes a companion's place in the party, and the companion takes their spot at camp.</summary>
    /// <param name="waiting">Who's at camp, by origin id.</param>
    /// <param name="member">Whose place they take, by origin id. Never you or the Soul-Bound.</param>
    public static DialogueEffect Swap(string waiting, string member) => new(EffectKind.Swap, waiting + " " + member);

    /// <summary>Someone leaves the party or camp for a while, until a Rejoin brings them back.</summary>
    public static DialogueEffect Leave(string origin) => new(EffectKind.Leave, origin);

    /// <summary>Someone who left comes back, into the party even if it's full.</summary>
    public static DialogueEffect Rejoin(string origin) => new(EffectKind.Rejoin, origin);

    /// <summary>Sets the current objective.</summary>
    public static DialogueEffect Objective(string text) => new(EffectKind.Objective, text);

    /// <summary>Sets your voice.</summary>
    public static DialogueEffect Speak(Voice voice) => new(EffectKind.Voice, voice.ToString());

    /// <summary>Moves the party to a map spawn after the conversation ends.</summary>
    public static DialogueEffect Travel(string map, string spawn) => new(EffectKind.Travel, map + " " + spawn);

    /// <summary>Opens a shop after the conversation ends, like a shopkeeper's "let's see what you've got".</summary>
    /// <param name="shop">The shop's id in ShopCatalog.</param>
    public static DialogueEffect Shop(string shop) => new(EffectKind.Shop, shop);

    /// <summary>Starts a fight on the current map after the conversation ends.</summary>
    /// <param name="encounter">The fight's id in EncounterCatalog.</param>
    public static DialogueEffect Fight(string encounter) => new(EffectKind.Fight, encounter);

    /// <summary>A long rest for everyone (camp, or a bed at the inn). It heals; nothing else carries between fights.</summary>
    public static DialogueEffect Rest() => new(EffectKind.Rest, nameof(RestKind.Long));

    /// <summary>XP for everyone in the party, at camp and away (xp +n).</summary>
    /// <param name="amount">XP each. More than 0.</param>
    public static DialogueEffect Experience(int amount) => new(EffectKind.Experience, "xp", amount);

    /// <summary>Puts an ItemCatalog item in the bag, for rewards that are gear or potions instead of key items.</summary>
    /// <param name="item">The item's id in ItemCatalog.</param>
    /// <param name="count">How many. 1 or more.</param>
    public static DialogueEffect Loot(string item, int count = 1) => new(EffectKind.Loot, item, count);

    /// <summary>Opens a class trainer's screen after the conversation (train x), like Shop.</summary>
    /// <param name="trainer">The trainer's id in TrainerCatalog.</param>
    public static DialogueEffect Train(string trainer) => new(EffectKind.Train, trainer);

    /// <summary>Class points for the controlled character's equipped class (cp +n).</summary>
    /// <param name="amount">How many. More than 0.</param>
    public static DialogueEffect ClassPoints(int amount) => new(EffectKind.ClassPoints, "cp", amount);

    /// <summary>A support in the current fight stops acting for the rest of it (support-off), like the wall falling or the battlemages running out. Interludes only.</summary>
    /// <param name="support">The support's id in the encounter.</param>
    public static DialogueEffect SupportOff(string support) => new(EffectKind.SupportOff, support);

    /// <summary>More foes join the current fight (fight-add). Interludes only.</summary>
    /// <param name="enemy">Their EnemyCatalog id.</param>
    /// <param name="count">How many. 1 or more.</param>
    public static DialogueEffect FightAdd(string enemy, int count) => new(EffectKind.FightAdd, enemy, count);

    /// <summary>A guest joins the party's side in the current fight (fight-guest). Interludes only.</summary>
    /// <param name="guest">An origin id or an EnemyCatalog id.</param>
    public static DialogueEffect FightGuest(string guest) => new(EffectKind.FightGuest, guest);

    /// <summary>The fight change for SupportOff, FightAdd or FightGuest, which the screen passes to Battle.Apply. Null for other kinds.</summary>
    public FightOrder Order => Kind switch
    {
        EffectKind.SupportOff => new FightOrder(FightOrderKind.SupportOff, Id, 0),
        EffectKind.FightAdd => new FightOrder(FightOrderKind.AddFoes, Id, Amount),
        EffectKind.FightGuest => new FightOrder(FightOrderKind.AddGuest, Id, 0),
        _ => null,
    };

    /// <summary>The same effect, only applied if these are true as well as any existing conditions.</summary>
    /// <param name="conditions">What must be true.</param>
    public DialogueEffect If(params DialogueCondition[] conditions) =>
        this with { Conditions = (Conditions ?? Array.Empty<DialogueCondition>()).Concat(conditions).ToArray() };

    /// <summary>Whether it applies in this game: all its Conditions are true, or it has none.</summary>
    public bool Applies(SaveData game)
    {
        if (Conditions is null) return true;
        foreach (DialogueCondition condition in Conditions)
            if (!condition.Holds(game)) return false;
        return true;
    }

    /// <summary>What's wrong with it, or null if it's valid. Checks conditions first, then the effect.</summary>
    /// <remarks>Travel targets are checked by DialogueCatalog after all maps are read. It also checks that fight changes are in an interlude of that fight with a matching support.</remarks>
    public string Problem()
    {
        foreach (DialogueCondition condition in Conditions ?? Array.Empty<DialogueCondition>())
            if (condition.Problem() is string problem) return $"only happens on a condition that {problem}";

        return Kind switch
        {
            _ when string.IsNullOrWhiteSpace(Id) => "names nothing",
            EffectKind.AddMeter or EffectKind.SetMeter when !Meters.Exists(Id) => $"names a meter, {Id}, that doesn't exist",
            EffectKind.GiveItem when !KeyItems.Exists(Id) && !ItemCatalog.Exists(Id) => $"names an item, {Id}, that doesn't exist",
            EffectKind.TakeItem when !KeyItems.Exists(Id) => $"names an item, {Id}, that doesn't exist",
            EffectKind.Recruit when !Origins.Exists(Id) => $"recruits {Id}, who has no origin",
            EffectKind.Swap when Id.Split(' ') is not [_, _] => $"swaps '{Id}', which isn't who's waiting and whose place they take",
            EffectKind.Swap when Id.Split(' ') is [string waiting, string member] && (!Origins.Exists(waiting) || !Origins.Exists(member)) => $"swaps '{Id}', and one of them has no origin",
            EffectKind.Swap when Id.Split(' ') is [_, Origins.You or Origins.SoulBound] => $"swaps '{Id}', and the story's about the two of you",
            EffectKind.Leave when !Origins.Exists(Id) => $"sends {Id} away, who has no origin",
            EffectKind.Leave when Id == Origins.You => "sends you away, and the party's yours",
            EffectKind.Rejoin when !Origins.Exists(Id) => $"brings {Id} back, who has no origin",
            EffectKind.Voice when !Enum.TryParse(Id, out Voice voice) || voice == LegendQuest.Voice.None => $"names a voice, {Id}, that can't be picked",
            EffectKind.Travel when Id.Split(' ').Length != 2 => $"travels to '{Id}', which isn't a map and a spawn",
            EffectKind.Shop when !ShopCatalog.Exists(Id) => $"opens a shop, {Id}, that doesn't exist",
            EffectKind.Fight when !EncounterCatalog.Exists(Id) => $"starts a fight, {Id}, that isn't in EncounterCatalog",
            EffectKind.Train when !TrainerCatalog.Exists(Id) => $"opens a trainer, {Id}, that isn't in TrainerCatalog",
            EffectKind.ClassPoints when Amount <= 0 => $"gives {Amount} class points, and it has to be more than none",
            EffectKind.Experience when Amount <= 0 => $"gives {Amount} experience, and it has to be more than none",
            EffectKind.FightAdd when !EnemyCatalog.Exists(Id) => $"adds {Id} to the fight, which isn't in EnemyCatalog",
            EffectKind.FightAdd when Amount < 1 => $"adds {Amount} {Id} to the fight",
            EffectKind.FightGuest when !Origins.Exists(Id) && !EnemyCatalog.Exists(Id) => $"brings {Id} into the fight as a guest, who's neither an origin nor an enemy",
            EffectKind.Loot when !ItemCatalog.Exists(Id) => $"puts {Id} in the bag, which isn't in ItemCatalog",
            EffectKind.Loot when Amount < 1 => $"puts {Amount} {Id} in the bag",
            EffectKind.FightGuest when Id is Origins.You or Origins.SoulBound => $"brings {Id} into the fight as a guest, who's always in the party",
            _ => null,
        };
    }
}
