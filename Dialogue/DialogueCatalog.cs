using System;
using System.Collections.Generic;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Dialogue.Scripts;
using LegendQuest.Dialogue.Scripts.Generated;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Dialogue;

/// <summary>
/// Every conversation in the game by id, and which map characters have which.
/// </summary>
/// <remarks>
/// All checked at startup after the maps, so a typo in any script stops the game right there
/// instead of mid-scene. Also catches scripts that send you to a missing map or spawn, or have a
/// line from a speaker the game doesn't know. Talking to someone plays their first script in this
/// list that can start, so later ones for the same person come after earlier ones. The list is the
/// hand-written table in order, then every generated script not already in it, in story file
/// order. A compiled script that replaces a hand-written one takes its place in the table, so the
/// order holds.
/// </remarks>
public static class DialogueCatalog
{
    private static readonly DialogueScript[] Table =
    {
        StoryPrologueAct1.P_01,
        StoryPrologueAct1.P_02,
        StoryPrologueAct1.P_03,
        StoryPrologueAct1.P_04,
        StoryPrologueAct1.P_05_Wraiths_After,
        StoryPrologueAct1.A1_C1_01,
        StoryPrologueAct1.A1_C1_01_Gulls_After,
        StoryPrologueAct1.A1_C1_02,

        // Brisk's tollroad payment, before his chapter lines so it wins wherever he's standing.
        SideQuests.TollroadReturn,

        // Later chapter lines for people who already had some, before their old ones so they win while
        // they can start: Fennick's payment, Tamsin and Lark after the Mirewood, and Brisk at Thornbridge.
        Act1Chapter2.FennickPays,
        Act1Chapter2.FennickAfterPay,
        Act1Chapter2.TamsinBack,
        Act1Chapter2.TamsinAfterThanks,
        Act1Chapter2.LarkVerse,
        Act1Chapter2.LarkAfterVerse,
        Act1Chapter3.BriskCamp,
        Act1Chapter3.BriskAfterRaid,

        // The class trainers (10-classes.md section 5.2), before their old lines so they win once they teach.
        Trainers.Hale,
        Trainers.HaleAgain,
        Trainers.WatchTrialAfter,
        Trainers.WatchTrialLost,
        Trainers.Tomas,
        Trainers.TomasAgain,
        Trainers.Odelle,
        Trainers.OdelleAgain,
        Trainers.Tamsin,
        Trainers.TamsinAgain,
        Trainers.Ilsa,
        Trainers.IlsaAgain,
        Trainers.Mags,
        Trainers.MagsAgain,

        Act1Chapter1.FennickAfter,
        Scripts.Questeria.SoulBoundCity,
        Scripts.Questeria.InnkeeperWork,
        Scripts.Questeria.InnkeeperWaiting,
        Scripts.Questeria.Rosewater,
        Scripts.Questeria.InnkeeperPaid,
        Scripts.Questeria.InnkeeperAfter,
        Townspeople.Tomas,
        Townspeople.TomasAfter,
        SideQuests.CellarNetty,
        Townspeople.Netty,
        Townspeople.NettyAfter,
        SideQuests.WidowReturn,
        SideQuests.WidowAfter,
        Townspeople.Widow,
        Townspeople.WidowWaiting,
        SideQuests.CellarReturn,
        SideQuests.CellarThanks,
        Townspeople.Cellar,
        Townspeople.CellarAfter,
        SideQuests.LedgerReturn,
        SideQuests.LedgerThanks,
        Townspeople.Ledger,
        Townspeople.LedgerAfter,
        SideQuests.TollroadThanks,
        Townspeople.Tollroad,
        Townspeople.TollroadAfter,
        SideQuests.LedgerWren,
        Townspeople.Wren,
        Townspeople.WrenAfter,
        Townspeople.Lark,
        Townspeople.LarkMirewood,
        Townspeople.LarkAfter,
        Townspeople.Ilsa,
        Townspeople.IlsaAfter,
        Townspeople.Tamsin,
        Townspeople.TamsinAfter,
        Townspeople.Oswin,
        Townspeople.OswinAfter,
        SideQuests.WidowHesper,
        Townspeople.Hesper,
        Townspeople.HesperAfter,

        // Side quest scenes: ones a trigger or fight starts, and people who only have quest lines.
        SideQuests.WidowPosts,
        SideQuests.WidowBrat,
        SideQuests.CellarDark,
        SideQuests.CellarWhelpsAfter,
        SideQuests.LedgerClerk,
        SideQuests.LedgerGullsAfter,
        SideQuests.TollroadCamp,
        SideQuests.TollroadAfterFight,
        SideQuests.Carter,
        Shops.TraderHello,
        Shops.TraderAgain,
        Shops.SmithHello,
        Shops.SmithAgain,
        Shops.ChandlerHello,
        Shops.ChandlerAgain,
        Shops.ApothecaryHello,
        Shops.ApothecaryAgain,

        StoryPrologueAct1.A1_C2_01,
        StoryPrologueAct1.A1_C2_01_Gloomfangs_After,
        Act1Chapter2.FirstRoots,
        Act1Chapter2.SecondRoots,
        StoryPrologueAct1.A1_C2_02_Letter,
        Act1Chapter2.Thornmother,
        StoryPrologueAct1.A1_C2_02_Thornmother_After,
        Act1Chapter2.Guarded,
        StoryPrologueAct1.A1_C2_03,
        StoryPrologueAct1.A1_C3_01,
        Act1Chapter3.MotherCamp,
        Act1Chapter3.MotherAfter,
        Act1Chapter3.ChildCamp,
        Act1Chapter3.ChildAfter,
        StoryPrologueAct1.A1_C3_02,
        Act1Chapter3.MiraWaiting,
        Act1Chapter3.MiraStory,
        Act1Chapter3.MiraReady,
        Act1Chapter3.SupplyOne,
        Act1Chapter3.SickOneAfter,
        Act1Chapter3.SupplyTwo,
        Act1Chapter3.SickTwoAfter,
        Act1Chapter3.SupplyThree,
        Act1Chapter3.SickThreeAfter,
        Act1Chapter3.Raid,
        StoryPrologueAct1.A1_C3_02_Raid_After,
        Act1Chapter4.Messenger,
        Act1Chapter4.MessengerWaiting,
        StoryPrologueAct1.A1_C4_01,
        StoryPrologueAct1.A1_C4_02,
        StoryPrologueAct1.A1_C4_02_Kael_After,
        StoryPrologueAct1.A1_C4_02_Sappers_After,
        StoryPrologueAct1.A1_C4_03,
        StoryPrologueAct1.A1_C4_04,
        Act1Chapter4.LeonAfter,
        Act1Chapter4.ElaraAfter,
        Act1Chapter4.CraneAfter,
        Act1Chapter4.KeepGuard,
        Act1Chapter4.ElaraGuard,
        StoryPrologueAct1.A1_C4_05,
        Act1Chapter4.Barkeep,
        Act1Chapter4.BarkeepAfter,

        Companions.SoulBoundMirewood,
        Companions.SoulBoundThornbridge,
        Companions.SoulBoundCourt,
        Companions.SeraJoined,
        Companions.SeraCrystal,
        Companions.SeraThornbridge,
        Companions.MiraJoined,
        Companions.MiraCoin,
        Companions.MiraCourt,
        Companions.KaelJoined,
        Companions.KaelKnights,
        Companions.BrannockJoined,

        // The companions' classes (10-classes.md section 5.3), after all their other talks.
        Trainers.Brannock,
        Trainers.BrannockAgain,
        Trainers.Mira,
        Trainers.MiraAgain,
        Trainers.Kael,
        Trainers.KaelAgain,
    };

    /// <summary>Every script, in the order talking to someone checks them: Table, then the generated scripts not in it.</summary>
    private static readonly IReadOnlyList<DialogueScript> Registered = Register();

    private static readonly Dictionary<string, DialogueScript> ById = new();

    /// <summary>Indexes every script by id so maps can check the ones they name while loading.</summary>
    /// <remarks>Throws on purpose if two share an id, or one is missing (a field read before its class had set it).</remarks>
    static DialogueCatalog()
    {
        foreach (DialogueScript script in Registered)
        {
            if (script is null) throw new InvalidOperationException("A script in the catalog is null: it was read before its class had made it.");
            if (!ById.TryAdd(script.Id, script)) throw new InvalidOperationException($"Two scripts are called {script.Id}.");
        }
    }

    /// <summary>Checks every script can be played, every speaker exists, every cue can play where its script happens, and every fight change is in one of that fight's interludes.</summary>
    /// <remarks>
    /// Throws on purpose. Call after ZoneCatalog.LoadAll, since it checks Travel targets and who's in
    /// the zones (which have every spawn and person their old maps had). A cue that can't play (bad
    /// words, a missing spawn, someone who can't be there) throws in a debug build with every such cue
    /// in the message. In a release build it goes to the error log and CutsceneDirector skips it.
    /// </remarks>
    public static void ValidateAll()
    {
        HashSet<string> onMaps = PeopleInZones();
        Dictionary<string, List<EncounterDefinition>> interludes = Interludes();
        var faults = new List<string>();
        foreach (DialogueScript script in Registered)
        {
            script.Validate();
            CheckTravel(script);
            CheckFightOrders(script, interludes);
            CheckSpeakers(script, onMaps);
            CheckStaging(script, faults);
        }
        Report(faults);
    }

    /// <summary>Gets a script by id.</summary>
    /// <param name="id">Its id.</param>
    /// <returns>The script, or null if there's none with that id.</returns>
    public static DialogueScript Get(string id) => ById.GetValueOrDefault(id ?? string.Empty);

    /// <summary>A map character's first script that can start with these flags set, or null.</summary>
    /// <param name="npcId">Their id on the map.</param>
    /// <param name="flags">The game's flags.</param>
    public static DialogueScript For(string npcId, ISet<string> flags)
    {
        foreach (DialogueScript script in Registered)
            if (script.With == npcId && script.CanStart(flags)) return script;
        return null;
    }

    /// <summary>Whether a map character has any conversation at all, ignoring flags.</summary>
    /// <param name="npcId">Their id on the map.</param>
    public static bool Any(string npcId)
    {
        foreach (DialogueScript script in Registered)
            if (script.With == npcId) return true;
        return false;
    }

    /// <summary>The table, then every generated script not already in it, each in its own order.</summary>
    /// <remarks>Compared by reference, not id. A generated script placed in the table is the same object, and a hand-written one with a generated one's id is a duplicate, which the index throws on.</remarks>
    private static DialogueScript[] Register()
    {
        var registered = new List<DialogueScript>(Table);
        var slotted = new HashSet<DialogueScript>(Table, ReferenceEqualityComparer.Instance);
        foreach (DialogueScript script in GeneratedScripts.All)
            if (!slotted.Contains(script)) registered.Add(script);
        return registered.ToArray();
    }

    /// <summary>The id of everyone a zone places, plus the cast id of any who are cast members.</summary>
    private static HashSet<string> PeopleInZones()
    {
        var people = new HashSet<string>();
        foreach (ZoneDefinition zone in ZoneCatalog.All)
        {
            foreach (RoomDefinition room in zone.Rooms)
            {
                foreach (MapNpc npc in room.Npcs)
                {
                    people.Add(npc.Id);
                    if (npc.Cast is not null) people.Add(npc.Cast);
                }
            }
        }
        return people;
    }

    /// <summary>Throws if a line's speaker is unknown: not an origin, a cast member, one of Speakers, someone in a zone, or the voice of an origin or cast member.</summary>
    /// <remarks>Without this a speaker typo shows as a blank face with the id as the name.</remarks>
    private static void CheckSpeakers(DialogueScript script, HashSet<string> onMaps)
    {
        for (int i = 0; i < script.Nodes.Count; i++)
        {
            string speaker = script.Nodes[i].Speaker;
            bool known = Speakers.VoiceOf(speaker) is string whose
                ? Origins.Exists(whose) || Cast.Get(whose) is not null
                : Speakers.Exists(speaker) || Origins.Exists(speaker) || Cast.Get(speaker) is not null || onMaps.Contains(speaker);
            if (known) continue;

            string where = script.Nodes[i].Id ?? "line " + i;
            throw new InvalidOperationException($"Dialogue {script.Id}: {where} is said by {speaker}, who isn't an origin, one of the cast, one of Speakers, anyone on a map, or the voice of an origin or one of the cast.");
        }
    }

    /// <summary>Records every cue in a script that can't play: its words, and if the script is in a zone, the spawns and people it names.</summary>
    /// <remarks>A script outside a zone (the creation screen's) only gets its words checked. There's nobody on its stage, so cues on people do nothing there.</remarks>
    private static void CheckStaging(DialogueScript script, List<string> faults)
    {
        Staging stage = null;
        if (script.Map is not null)
        {
            if (!ZoneCatalog.Contains(script.Map))
            {
                faults.Add($"Dialogue {script.Id}: happens in {script.Map}, which isn't a zone.");
                return;
            }
            stage = new Staging(ZoneCatalog.Get(script.Map));
        }

        void Check(string where, IReadOnlyList<StageCue> cues)
        {
            foreach (StageCue cue in cues)
            {
                string problem = StageDirection.TryRead(cue, out StageDirection direction, out string wrong) ? stage?.Problem(direction) : wrong;
                if (problem is not null) faults.Add($"Dialogue {script.Id}: {where} has a cue, {cue.Verb} {string.Join(' ', cue.Args)}, that {problem}.");
            }
        }

        for (int i = 0; i < script.Nodes.Count; i++) Check(script.Nodes[i].Id ?? "line " + i, script.Nodes[i].Cues);
        Check("the closing", script.Closing);
    }

    /// <summary>Throws with every cue that can't play in a debug build, or writes each to the error log in release.</summary>
    private static void Report(List<string> faults)
    {
        if (faults.Count == 0) return;
#if DEBUG
        throw new InvalidOperationException(string.Join(Environment.NewLine, faults));
#else
        foreach (string fault in faults) Console.Error.WriteLine(fault);
#endif
    }

    /// <summary>Every effect in a script, from its lines and options.</summary>
    private static List<DialogueEffect> EffectsIn(DialogueScript script)
    {
        var effects = new List<DialogueEffect>();
        foreach (DialogueNode node in script.Nodes)
        {
            effects.AddRange(node.Effects);
            foreach (DialogueOption option in node.Options) effects.AddRange(option.Effects);
        }
        return effects;
    }

    /// <summary>Every script that's an interlude in some fight, by id, with the fights it's an interlude in.</summary>
    private static Dictionary<string, List<EncounterDefinition>> Interludes()
    {
        var interludes = new Dictionary<string, List<EncounterDefinition>>();
        foreach (EncounterDefinition encounter in EncounterCatalog.All)
        {
            foreach (EncounterWave wave in encounter.Waves)
            {
                if (wave.Interlude is null) continue;
                if (!interludes.TryGetValue(wave.Interlude, out List<EncounterDefinition> fights)) interludes[wave.Interlude] = fights = new List<EncounterDefinition>();
                if (!fights.Contains(encounter)) fights.Add(encounter);
            }
        }
        return interludes;
    }

    /// <summary>Throws if a script changes a fight (support-off, fight-add, fight-guest) but isn't an interlude of a wave in one, or turns off a support that fight doesn't have.</summary>
    /// <remarks>What fight-add and fight-guest bring in is checked with the effect itself (DialogueEffect.Problem).</remarks>
    private static void CheckFightOrders(DialogueScript script, Dictionary<string, List<EncounterDefinition>> interludes)
    {
        foreach (DialogueEffect effect in EffectsIn(script))
        {
            if (effect.Order is not FightOrder order) continue;

            if (!interludes.TryGetValue(script.Id, out List<EncounterDefinition> fights))
                throw new InvalidOperationException($"Dialogue {script.Id}: changes a fight ({effect.Kind} {effect.Id}), and it isn't the interlude of any fight's wave: a fight only changes in one.");
            if (order.Kind != FightOrderKind.SupportOff) continue;

            foreach (EncounterDefinition fight in fights)
            {
                bool has = false;
                foreach (EncounterSupport support in fight.Supports) has |= support.Id == order.Id;
                if (!has) throw new InvalidOperationException($"Dialogue {script.Id}: stands down support {order.Id}, and {fight.Id}, which it's an interlude in, has no support called that.");
            }
        }
    }

    /// <summary>Throws if a script travels to a zone or spawn that doesn't exist.</summary>
    private static void CheckTravel(DialogueScript script)
    {
        foreach (DialogueEffect effect in EffectsIn(script))
        {
            if (effect.Kind != EffectKind.Travel) continue;

            string[] where = effect.Id.Split(' ');
            if (!ZoneCatalog.Contains(where[0]))
                throw new InvalidOperationException($"Dialogue {script.Id}: travels to {where[0]}, which isn't a zone.");
            if (!ZoneCatalog.TryResolve(where[0], where[1], out _, out _))
                throw new InvalidOperationException($"Dialogue {script.Id}: travels to {where[0]}'s spawn {where[1]}, which it hasn't got.");
        }
    }

    /// <summary>
    /// Who and what can be in a script's zone, for checking its cues in order: everyone the zone's rooms
    /// place (by id and cast id), their props and what's in them, and anyone earlier cues brought on.
    /// </summary>
    /// <remarks>
    /// Someone can be there if they're the party or both, an origin (you, the Soul-Bound, or a
    /// companion who might be in the party), anyone the zone places whether they've appeared yet or
    /// not, or someone an earlier place or echo cue brought on (a cast member, a creature, or their
    /// copies: place guard x4 brings on guard-1 to guard-4). A group name covers everyone with that id
    /// or cast id and their copies, and so does its plural (royal-guards is every royal-guard). It goes
    /// in script order, not play order, so a cue on one branch sees anyone brought on above it on any
    /// branch.
    /// </remarks>
    private sealed class Staging
    {
        private readonly ZoneDefinition _zone;
        private readonly HashSet<string> _people = new();
        private readonly HashSet<string> _things = new();
        private readonly HashSet<string> _brought = new();
        private readonly HashSet<string> _groups = new();
        private readonly HashSet<string> _held = new();

        /// <summary>Starts with what the zone's rooms place.</summary>
        public Staging(ZoneDefinition zone)
        {
            _zone = zone;
            foreach (RoomDefinition room in zone.Rooms)
            {
                foreach (MapNpc npc in room.Npcs)
                {
                    _people.Add(npc.Id);
                    if (npc.Cast is not null) _people.Add(npc.Cast);
                }
                foreach (MapProp prop in room.Props)
                {
                    _things.Add(prop.Prop.Id);
                    if (prop.Id is not null) _things.Add(prop.Id);
                }
                foreach (MapInteractable thing in room.Things) _things.Add(thing.Id);
            }
        }

        /// <summary>Why a cue can't play in the zone, or null if it can. Remembers who a place or echo brings on and what a hold puts in someone's hand, for later cues.</summary>
        public string Problem(StageDirection cue)
        {
            switch (cue.Verb)
            {
                case "place":
                    if (!Bring(cue.Actor, cue.Count)) return Nobody(cue.Actor);
                    return cue.Spot.Kind switch
                    {
                        CueSpotKind.Spawn => Spawn(_zone.Id, cue.Spot.Name),
                        CueSpotKind.Beside => Someone(cue.Spot.Name),
                        CueSpotKind.Crowd => null,
                        _ => IsActor(cue.Spot.Name) || _things.Contains(cue.Spot.Name) ? null : Nothing(cue.Spot.Name),
                    };

                case "walk":
                case "camera":
                    if (cue.Actor is not null && !IsActor(cue.Actor)) return Nobody(cue.Actor);
                    return ZoneCatalog.TryResolve(_zone.Id, cue.Target, out _, out _) || IsActor(cue.Target) ? null
                        : $"goes to {cue.Target}, which isn't a spawn in {_zone.Id} or anyone who can be there";

                case "face":
                    return Someone(cue.Actor) ?? (cue.Target is null ? null : Someone(cue.Target));

                case "travel-actor":
                    if (Someone(cue.Actor) is string missing) return missing;
                    return ZoneCatalog.Contains(cue.Map) ? Spawn(cue.Map, cue.Spawn) : $"goes to {cue.Map}, which isn't a zone";

                case "anim":
                    return Someone(cue.Actor) ?? (cue.Partner is null || IsActor(cue.Partner) || _things.Contains(cue.Partner) ? null : Nothing(cue.Partner));

                case "hold":
                    _held.Add(cue.Item);
                    return Someone(cue.Actor);

                case "light":
                    return IsActor(cue.Actor) || KeyItems.Exists(cue.Actor) || _held.Contains(cue.Actor) ? null
                        : $"lights {cue.Actor}, who isn't anyone who can be in {_zone.Id}, a key item, or anything a cue's put in someone's hand";

                case "show":
                case "hide":
                    if (!IsActor(cue.Actor) && !_things.Contains(cue.Actor)) return Nothing(cue.Actor);
                    return cue.Target is null ? null : Spawn(_zone.Id, cue.Target);

                case "swap":
                    return Swap(cue);

                case "echo":
                    return Bring(cue.Actor, 0) ? null : Nobody(cue.Actor);

                case "drop":
                case "reflection":
                case "trail":
                    return Someone(cue.Actor);

                default:
                    return null;
            }
        }

        /// <summary>Whether someone with this id can be in the zone: the party, both, an origin, anyone placed or brought on, a group, or a group's plural.</summary>
        private bool IsActor(string id) =>
            id is StageDirection.Party or StageDirection.Both || Origins.Exists(id) || _people.Contains(id) || _brought.Contains(id)
            || _groups.Contains(id) || id.EndsWith('s') && (_people.Contains(id[..^1]) || _groups.Contains(id[..^1]));

        /// <summary>Makes sure someone is on stage: anyone who can be there already is, and a cast member or creature gets brought on. Numbered copies (from 1) are brought on either way.</summary>
        /// <returns>False if they can't be there and can't be brought on.</returns>
        private bool Bring(string id, int copies)
        {
            bool drawn = Cast.Get(id) is CastMember cast && (cast.Look is not null || cast.Sheet is not null) || Creatures.Get(id) is not null;
            if (!drawn && !IsActor(id)) return false;

            if (copies == 0)
            {
                _brought.Add(id);
                return true;
            }
            _groups.Add(id);
            for (int i = 1; i <= copies; i++) _brought.Add(id + "-" + i);
            return true;
        }

        /// <summary>What's wrong with a swap: the target must be a cast member with that look (by their own id or map id), or an item, whose other pictures Legacy doesn't draw.</summary>
        private string Swap(StageDirection cue)
        {
            if (KeyItems.Exists(cue.Actor) || _held.Contains(cue.Actor)) return null;
            if (!IsActor(cue.Actor)) return Nobody(cue.Actor);

            string castId = Cast.Get(cue.Actor) is not null ? cue.Actor : null;
            foreach (RoomDefinition room in _zone.Rooms)
            {
                foreach (MapNpc npc in room.Npcs)
                    if (castId is null && npc.Id == cue.Actor) castId = npc.Cast;
            }
            return Cast.Get(castId)?.LookCalled(cue.Look) is not null ? null : $"changes {cue.Actor} to a look, {cue.Look}, that they haven't got in the cast";
        }

        /// <summary>Null if someone can be on the map, otherwise why not.</summary>
        private string Someone(string id) => IsActor(id) ? null : Nobody(id);

        /// <summary>The error for a cue naming someone who can't be there.</summary>
        private string Nobody(string id) =>
            $"names {id}, who can't be in {_zone.Id}: not the party, an origin, anyone the zone puts down, or one of the cast or the creatures a cue's brought on";

        /// <summary>The error for a cue naming something that isn't there.</summary>
        private string Nothing(string id) => $"names {id}, which isn't anyone who can be in {_zone.Id} or a prop or a thing in it";

        /// <summary>Null if the zone has a spawn with that name, otherwise why not.</summary>
        private static string Spawn(string zone, string spawn) =>
            ZoneCatalog.TryResolve(zone, spawn, out _, out _) ? null : $"names the spawn {spawn}, which {zone} hasn't got";
    }
}
