using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.World;

/// <summary>
/// What IndicatorLayer needs about a room for one frame: who's there and where, what's still
/// unused, where the mouse and player are, and whether Alt is held.
/// </summary>
/// <remarks>
/// The room and flags say which doors and exits exist and which are locked; the rest only the
/// screen knows. Everything is in world pixels.
/// </remarks>
/// <param name="Room">The room.</param>
/// <param name="Flags">The game's flags, for which doors and exits exist, including locked versions.</param>
/// <param name="ShowAll">Whether Alt is held, which shows every badge, name, label and glint.</param>
/// <param name="Leader">Where the character you control stands. An end's label shows once they're near it.</param>
/// <param name="Mouse">The room point under the mouse.</param>
/// <param name="Plates">Everyone with a name over their head: the name, top of the head, marker, badge if you can buy from or train with them (or null), whether they're named, and whether they're a fightable foe (a field's, EncounterCatalog.Field) shown in red. Townsfolk aren't named, so their names only show on hover or with Alt.</param>
/// <param name="Glints">Glint positions for each unused thing. A bit above the middle of its image reads best.</param>
/// <param name="MarkerBehind">The marker for a room by zone and room, shown on badges and end chevrons leading there. RoomMarkers.In, or a cache of it.</param>
public sealed record IndicatorFrame(RoomDefinition Room, ISet<string> Flags, bool ShowAll, Vector2 Leader, Vector2 Mouse,
    IReadOnlyList<(string Name, Vector2 Head, MarkerKind Marker, BadgeKind? Badge, bool Named, bool Hostile)> Plates,
    IReadOnlyList<Vector2> Glints, Func<string, string, MarkerKind> MarkerBehind);
