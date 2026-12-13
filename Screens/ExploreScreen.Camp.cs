using System;
using System.Collections.Generic;
using System.Globalization;
using LegendQuest.Characters;
using LegendQuest.Dialogue;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// The camp on the zone screen: companions not in the party stand at the room's camp seats and can
/// swap into the party when you talk to them.
/// </summary>
/// <remarks>
/// They're normal room NPCs, so they idle, face you and get markers like anyone else. Talking to one
/// plays their own conversation if a marked one can start; otherwise (nothing, or only a repeat scene
/// like a lesson again) they offer to swap with a companion or join if there's room. The player and the Soul-Bound are never offered, since the story is about
/// them. The offer is a conversation built on the spot, so the swap goes through DialogueRunner.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>What a camper says when offering: one line for a full party, one for when there's room.</summary>
    private const string OfferLine = "Need me out there? Say whose place I'm taking.";
    private const string RoomLine = "There's room for one more out there. Say the word.";

    /// <summary>Offer options: take someone's place (with their name), come along, and not now.</summary>
    private const string TakePlace = "Take {0}'s place";
    private const string ComeAlong = "Come with us";
    private const string NotNow = "Not now";

    /// <summary>What they say after joining (so the join toasts stay up long enough to read), and its line id.</summary>
    private const string JoinedLine = "Right behind you.";
    private const string Joined = "joined";

    /// <summary>Id prefix for an offer, followed by the camper's id. Never in DialogueCatalog, so no clashes.</summary>
    private const string OfferId = "camp-";

    /// <summary>Campers with a seat in this room, in camp order.</summary>
    private readonly List<Npc> _campers = new();

    /// <summary>Places campers at this room's camp seats in order, as many as fit, dressed. Clears anyone already seated first.</summary>
    private void SeatCampers()
    {
        foreach (Npc camper in _campers) _everyNpc.Remove(camper);
        _campers.Clear();

        int seated = Math.Min(_game.Camp.Count, _room.Camp.Count);
        for (int i = 0; i < seated; i++)
        {
            PartyMember waiting = _game.Camp[i];
            MapCamp place = _room.Camp[i];
            var camper = Dressed(new Npc(new MapNpc(waiting.Id, waiting.Name, place.Feet, place.Facing, Sheet: null, Cast: null,
                Look: waiting.Look, Creature: null, Say: Array.Empty<string>(), Talk: null, Wander: 0f, Presence: MapPresence.Always), _walk));

            _campers.Add(camper);
            _everyNpc.Add(camper);
        }
    }

    /// <summary>The offer conversation for a camper with no conversation of their own: join, swap with a companion, or wait.</summary>
    /// <remarks>
    /// A full party has at least two companions to swap with, and with room there's "come along", so there
    /// are always 2 to 4 options including "not now".
    /// </remarks>
    private DialogueScript CampOffer(string waiting)
    {
        bool room = _game.Party.Count < Origins.PartySize;
        var options = new List<DialogueOption>();

        if (room) options.Add(new DialogueOption { Text = ComeAlong, Effects = new[] { DialogueEffect.Recruit(waiting) }, Next = Joined });
        foreach (PartyMember member in _game.Party)
        {
            if (member == _game.You || member.Id == Origins.SoulBound) continue;

            options.Add(new DialogueOption
            {
                Text = string.Format(CultureInfo.InvariantCulture, TakePlace, member.Name),
                Effects = new[] { new DialogueEffect(EffectKind.Swap, waiting + " " + member.Id) },
                Next = Joined,
            });
        }
        options.Add(new DialogueOption { Text = NotNow, Next = DialogueScript.End });

        var offer = new DialogueScript
        {
            Id = OfferId + waiting,
            With = waiting,
            Nodes = new[]
            {
                new DialogueNode { Speaker = waiting, Line = room ? RoomLine : OfferLine, Options = options },
                new DialogueNode { Id = Joined, Speaker = waiting, Line = JoinedLine, Next = DialogueScript.End },
            },
        };

        // Indexes the lines for the runner and checks the script like any other.
        offer.Validate();
        return offer;
    }
}
