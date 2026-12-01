using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// Small ambient motion in a box in a room: gulls, clouds, chimney smoke, a flag, water shimmer,
/// leaves, motes, ash or candle flicker (12-rooms §3.2).
/// </summary>
/// <param name="Kind">gulls, clouds, smoke, flag, shimmer, leaves, motes, ash or candle.</param>
/// <param name="Area">Where it happens, in world pixels.</param>
public sealed record RoomLife(string Kind, BoundingRectangle Area);
