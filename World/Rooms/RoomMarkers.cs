using System.Collections.Generic;
using LegendQuest.Dialogue;
using LegendQuest.Save;

namespace LegendQuest.World;

/// <summary>
/// The "!" a room has for you, worked out without being in it. Shown over door badges and exit
/// chevrons leading there, and on its zone map thumbnail.
/// </summary>
/// <remarks>
/// Read from the zone file and the save, not from live NPCs, so it works for any room. Red if a
/// marked trigger there hasn't fired or a scene there is waiting; gold if anyone there has a
/// gold-marker conversation that would start if you talked to them (the one ExploreScreen marks
/// over their head); otherwise none. Red beats gold, since story beats errands. The save stores
/// fired triggers and scenes as zone/id, same as WorldState.
/// </remarks>
public static class RoomMarkers
{
    /// <summary>A room's marker given the current save.</summary>
    /// <param name="zone">The zone.</param>
    /// <param name="room">The room's id in the zone. Both must exist.</param>
    /// <param name="game">The save, for flags and what's fired.</param>
    /// <returns>Event, Quest or None.</returns>
    public static MarkerKind In(string zone, string room, SaveData game)
    {
        RoomDefinition here = ZoneCatalog.Get(zone).Room(room);
        ISet<string> flags = game.Flags;

        foreach (MapTrigger trigger in here.Triggers)
        {
            bool spent = trigger.Once && game.Triggered.Contains(zone + "/" + trigger.Id);
            if (trigger.Mark && trigger.Presence.Holds(flags) && !spent) return MarkerKind.Event;
        }
        foreach (MapScene scene in here.Scenes)
            if (scene.Presence.Holds(flags) && !game.Triggered.Contains(zone + "/" + scene.Id)) return MarkerKind.Event;

        MarkerKind marker = MarkerKind.None;
        foreach (MapNpc npc in here.Npcs)
        {
            if (!npc.Presence.Holds(flags)) continue;

            MarkerKind theirs = ScriptFor(npc, flags)?.Marker ?? MarkerKind.None;
            if (theirs == MarkerKind.Event) return MarkerKind.Event;
            if (theirs == MarkerKind.Quest) marker = MarkerKind.Quest;
        }
        return marker;
    }

    /// <summary>The conversation talking to someone would start now: their talk= one from the zone file if it can start, otherwise their first one in DialogueCatalog that can. Null if neither.</summary>
    private static DialogueScript ScriptFor(MapNpc npc, ISet<string> flags)
    {
        if (DialogueCatalog.Get(npc.Talk) is DialogueScript talk && talk.CanStart(flags)) return talk;
        return DialogueCatalog.For(npc.Id, flags);
    }
}
