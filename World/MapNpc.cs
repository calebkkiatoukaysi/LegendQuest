using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;

namespace LegendQuest.World;

/// <summary>
/// Someone standing on a map who isn't in the party: who they are, where they stand, how they
/// look, and what they say.
/// </summary>
/// <param name="Id">Id in the map file.</param>
/// <param name="Name">Display name.</param>
/// <param name="Feet">Foot position in world pixels.</param>
/// <param name="Facing">Which way they face when idle.</param>
/// <param name="Sheet">Which townsfolk sheet they use, or null if they're cast, a look or a creature.</param>
/// <param name="Cast">Their Cast id if they're a story character, or null for townsfolk.</param>
/// <param name="Look">The look the paperdoll bakes them from, picked from a seed so crowds vary, or null if they have a sheet or are cast.</param>
/// <param name="Creature">Their Creatures id, or null if they're a person.</param>
/// <param name="Say">Lines they say in turn when you talk to them and DialogueCatalog has no conversation for them, and sometimes on their own. Empty if none.</param>
/// <param name="Talk">The DialogueCatalog id of the conversation talking to them starts, while it can start, or null to look it up by their id.</param>
/// <param name="Wander">How far they wander from their spot, in world pixels. 0 to stand still.</param>
/// <param name="Presence">When they're there.</param>
/// <param name="Aboard">Id of the moving prop they stand on (the crew on the ship coming into the harbor), or null if on the ground.</param>
/// <param name="Patrol">The stretch of floor they walk back and forth, resting at each end, in world pixels, or null. Zone NPCs only; map NPCs never patrol.</param>
/// <param name="Badge">The badge next to their name (a shop purse, the smith's anvil) if you can buy from or train with them, or null.</param>
public sealed record MapNpc(string Id, string Name, Vector2 Feet, Direction Facing, string Sheet, string Cast, CharacterLook Look,
    string Creature, IReadOnlyList<string> Say, string Talk, float Wander, MapPresence Presence, string Aboard = null,
    (float Left, float Right)? Patrol = null, BadgeKind? Badge = null);
