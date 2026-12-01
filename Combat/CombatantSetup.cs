using System;
using LegendQuest.Characters;

namespace LegendQuest.Combat;

/// <summary>
/// Who starts a fight, where, and on which side. The explore screen or simulator hands this to the engine.
/// </summary>
/// <param name="Id">A party member's origin id, or a foe's map npc id or spawned id.</param>
/// <param name="Side">Their side.</param>
/// <param name="Member">The party member, or null for a stat block fighter.</param>
/// <param name="Enemy">The stat block, or null for a party member.</param>
/// <param name="Guest">True if they fight for the party without being in it, run by the AI.</param>
public sealed record CombatantSetup(string Id, Side Side, PartyMember Member, EnemyDefinition Enemy, bool Guest)
{
    /// <summary>Starting slot, or null to let the engine pick.</summary>
    public Slot? Slot { get; init; }

    /// <summary>Real-time start position of their feet in world pixels, or null to let the arena place them.</summary>
    public System.Numerics.Vector2? At { get; init; }

    /// <summary>Real-time join time in seconds. 0 means there from the start.</summary>
    public int FromSeconds { get; init; }

    /// <summary>A party member on the party's side.</summary>
    /// <param name="member">Who.</param>
    /// <param name="slot">Starting slot, or null to place them by their kit.</param>
    public static CombatantSetup ForMember(PartyMember member, Slot? slot = null) =>
        new(member.Id, Side.Party, member, null, false) { Slot = slot };

    /// <summary>A foe from the encounter's line for it, in the encounter's slot.</summary>
    /// <param name="foe">The encounter's line.</param>
    /// <param name="id">The map npc's id, or a made-up one.</param>
    public static CombatantSetup ForFoe(EncounterFoe foe, string id) =>
        new(id, Side.Foes, null, EnemyCatalog.Get(foe.Enemy), false) { Slot = foe.Slot };

    /// <summary>A guest fighting with the party: a companion who hasn't joined yet, or anyone from a stat block.</summary>
    /// <remarks>A companion guest is a fresh full-health copy, so nothing that happens to them now carries over after they join.</remarks>
    public static CombatantSetup ForGuest(EncounterGuest guest)
    {
        CombatantSetup setup = Origins.Exists(guest.Id) ? new(guest.Id, Side.Party, Origins.Create(guest.Id), null, true)
            : EnemyCatalog.Exists(guest.Id) ? new(guest.Id, Side.Party, null, EnemyCatalog.Get(guest.Id), true)
            : throw new ArgumentException($"Guest {guest.Id} is neither an origin nor an enemy.", nameof(guest));
        return setup with { FromSeconds = guest.JoinsAtSeconds };
    }
}
