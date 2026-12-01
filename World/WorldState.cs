using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LegendQuest.Items;
using LegendQuest.Save;

namespace LegendQuest.World;

/// <summary>
/// Rules for the things in a zone: opening chests and doors, pulling levers, reading signs,
/// finding waypoints, and walking into triggers. Reads and changes the save, draws nothing.
/// </summary>
/// <remarks>
/// Same shape as The Black Box's RoundEngine: the screen asks it to do something, it returns what
/// happened, and the screen turns that into a sound and a line. No dice yet, so it doesn't take a
/// Random; it will once locked doors can be forced. The save stores used things as zone/id, and a
/// zone keeps its old map's id, so the keys haven't changed.
/// </remarks>
public class WorldState
{
    /// <summary>Line shown when trying a locked door.</summary>
    private const string LockedLine = "LOCKED";

    /// <summary>Line shown when trying a door something else controls. Hints to go find that thing.</summary>
    private const string StuckLine = "IT WON'T MOVE BY HAND";

    /// <summary>Line for an empty chest.</summary>
    private const string EmptyLine = "EMPTY";

    /// <summary>Line for a chest with gold.</summary>
    private const string GoldLine = "{0} GOLD";

    /// <summary>Format for an item there's more than one of in a chest line: the name, then the count.</summary>
    private const string CountedLine = "{0} x{1}";

    /// <summary>Separator between items in a chest line.</summary>
    private const string ItemSeparator = ", ";

    /// <summary>Line shown the first time a waypoint is used.</summary>
    private const string FoundLine = "WAYPOINT FOUND";

    private readonly SaveData _game;
    private readonly string _zone;

    /// <summary>Sets up the rules for one zone of a game.</summary>
    /// <param name="game">The save, where all changes are stored.</param>
    /// <param name="zone">The current zone's id.</param>
    public WorldState(SaveData game, string zone)
    {
        _game = game;
        _zone = zone;
    }

    /// <summary>Whether a chest or door is open, a lever is pulled, or a waypoint is found. Signs are never open.</summary>
    public bool IsOpen(MapInteractable thing) => thing.Kind switch
    {
        InteractableKind.Sign => false,
        InteractableKind.Lever => _game.Flags.Contains(thing.Flag),
        InteractableKind.Door when thing.Flag is not null => _game.Flags.Contains(thing.Flag),
        InteractableKind.Waypoint => _game.Waypoints.Contains(Key(thing)),
        _ => _game.Opened.Contains(Key(thing)),
    };

    /// <summary>Whether it can still be used. Open chests and doors can't; everything else can be used again.</summary>
    public bool CanUse(MapInteractable thing) =>
        thing.Kind is not (InteractableKind.Chest or InteractableKind.Door) || !IsOpen(thing);

    /// <summary>Uses something: opens, pulls, reads or activates it.</summary>
    /// <param name="thing">The thing. Check CanUse first.</param>
    /// <returns>What happened, in order. Usually one event; a chest gives the lid, then the gold, then the items, for whichever it has.</returns>
    public List<WorldEvent> Use(MapInteractable thing)
    {
        var happened = new List<WorldEvent>();

        switch (thing.Kind)
        {
            case InteractableKind.Chest:
                _game.Opened.Add(Key(thing));
                happened.Add(new WorldEvent(WorldEventKind.ChestOpened, thing.Gold > 0 || thing.Items.Count > 0 ? null : EmptyLine));
                if (thing.Gold > 0)
                {
                    _game.Gold += thing.Gold;
                    happened.Add(new WorldEvent(WorldEventKind.GoldTaken, string.Format(CultureInfo.InvariantCulture, GoldLine, thing.Gold)));
                }
                if (thing.Items.Count > 0)
                {
                    Inventory bag = _game.Bag;
                    foreach (string item in thing.Items) bag.Add(item);
                    happened.Add(new WorldEvent(WorldEventKind.ItemsTaken, ItemsLine(thing.Items)));
                }
                break;

            case InteractableKind.Door when thing.Flag is not null:
                happened.Add(new WorldEvent(WorldEventKind.DoorStuck, StuckLine));
                break;

            case InteractableKind.Door when thing.Locked:
                happened.Add(new WorldEvent(WorldEventKind.DoorLocked, LockedLine));
                break;

            case InteractableKind.Door:
                _game.Opened.Add(Key(thing));
                happened.Add(new WorldEvent(WorldEventKind.DoorOpened, null));
                break;

            case InteractableKind.Lever:
                if (!_game.Flags.Remove(thing.Flag)) _game.Flags.Add(thing.Flag);
                happened.Add(new WorldEvent(WorldEventKind.LeverPulled, null));
                break;

            case InteractableKind.Sign:
                happened.Add(new WorldEvent(WorldEventKind.SignRead, thing.Text));
                break;

            default:
                happened.Add(_game.Waypoints.Add(Key(thing))
                    ? new WorldEvent(WorldEventKind.WaypointFound, FoundLine)
                    : new WorldEvent(WorldEventKind.WaypointUsed, null));
                break;
        }

        return happened;
    }

    /// <summary>Walks into a trigger: marks it used if it's one-time, and sets its flag.</summary>
    /// <param name="trigger">The trigger.</param>
    /// <returns>Its message, or null if it has none (or already fired).</returns>
    public WorldEvent Enter(MapTrigger trigger)
    {
        if (trigger.Once && !_game.Triggered.Add(_zone + "/" + trigger.Id)) return null;
        if (trigger.SetFlag is not null) _game.Flags.Add(trigger.SetFlag);

        if (trigger.Talk is not null) return new WorldEvent(WorldEventKind.TriggerTalked, trigger.Talk);
        return trigger.Say is null ? null : new WorldEvent(WorldEventKind.TriggerSaid, trigger.Say);
    }

    /// <summary>Chest items line: each item's name in list order, with a count when there's more than one.</summary>
    /// <param name="items">The items, one entry each.</param>
    private static string ItemsLine(IReadOnlyList<string> items) =>
        string.Join(ItemSeparator, items.GroupBy(id => id).Select(same => same.Count() == 1
            ? ItemCatalog.Get(same.Key).Name
            : string.Format(CultureInfo.InvariantCulture, CountedLine, ItemCatalog.Get(same.Key).Name, same.Count())));

    /// <summary>Save key for something in this zone: zone/id.</summary>
    private string Key(MapInteractable thing) => _zone + "/" + thing.Id;
}
