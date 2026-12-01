namespace LegendQuest.World;

/// <summary>
/// A prop in one of a room's painted layers instead of on its floor: buildings along the back, the
/// distant palace, a lamp post in front. Nothing collides with it.
/// </summary>
/// <remarks>The placeholder painter builds a room's layers from these, and the room draws them from prop images while a layer isn't painted yet.</remarks>
/// <param name="Layer">far, mid or fore.</param>
/// <param name="Prop">The prop's PropCatalog id.</param>
/// <param name="X">Its foot position along the room, in world pixels.</param>
public sealed record RoomScenery(string Layer, string Prop, float X);
