using System.Collections.Generic;
using Microsoft.Xna.Framework;
using LegendQuest.Dialogue;

namespace LegendQuest.Screens;

/// <summary>
/// Where a conversation's stage cues play out: the screen under it, with its actors and places.
/// CutsceneDirector decides what happens and when; this applies it to the world.
/// </summary>
/// <remarks>
/// Everything uses the script's own names (actor ids, spawn names, map names) and world positions,
/// never tiles, so both the old tile maps and the side-view rooms can implement it. Anything that
/// takes time (walking, moving the camera, a tint fading in) is started by one call and continues in
/// Advance, so the director owns the clock and can check when it's done. A call naming nobody on the
/// stage does nothing; the director has already checked Actors and logged it.
/// <para>
/// Actor ids (build plan §5.4): you, soulbound, party (everyone in it) and both (you and the
/// Soul-Bound); a companion by origin id while in the party; a map NPC by id, or by cast id, which
/// means everyone the map places as that cast member; copies by number (royal-guard-2). A group id
/// (a cast id used by several NPCs, or the copies a place cue made) means all of them, and so does
/// its plural (royal-guards).
/// </para>
/// </remarks>
public interface ICutsceneStage
{
    /// <summary>Everyone on stage an actor id refers to, one key each, in a stable order. A key refers to that one person again: their origin id in the party, their map id, or a copy's id.</summary>
    /// <param name="id">The actor id from the cue.</param>
    /// <returns>Their keys, or empty if nobody is here.</returns>
    IReadOnlyList<string> Actors(string id);

    /// <summary>Finds a spawn by name.</summary>
    /// <param name="name">The spawn's name.</param>
    /// <param name="at">Its position, in world pixels.</param>
    /// <returns>False if there's no spawn with that name here.</returns>
    bool TryGetSpawn(string name, out Vector2 at);

    /// <summary>Finds a place cue's spot: a spawn, beside someone, on/before/over a prop or someone, or a free spot in the crowd.</summary>
    /// <param name="spot">The spot from the cue.</param>
    /// <param name="at">Its position, in world pixels.</param>
    /// <returns>False if it names a spawn, prop or actor that isn't here.</returns>
    bool TryGetSpot(CueSpot spot, out Vector2 at);

    /// <summary>Instantly places someone at a spot, facing the given way (or the spawn's facing if none). Absent cast members or creatures are spawned; copies are made around the spot, numbered from 1.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="spot">The spot.</param>
    /// <param name="facing">Facing afterwards, or null to use the spot's.</param>
    /// <param name="copies">How many copies to make, or 0 for just them.</param>
    /// <returns>False if nobody could be placed: they aren't here and can't be spawned, or the spot doesn't exist.</returns>
    bool Place(string actor, CueSpot spot, CueFacing? facing, int copies);

    /// <summary>Starts someone walking to a point using the stage's pathfinding. A group walks to spots around it.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="to">The target, in world pixels.</param>
    void Walk(string actor, Vector2 to);

    /// <summary>Whether someone is still walking where a walk sent them.</summary>
    /// <param name="key">One of the keys from Actors.</param>
    bool IsWalking(string key);

    /// <summary>Turns someone left or right.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="way">The direction.</param>
    void Face(string actor, CueFacing way);

    /// <summary>Turns someone to face someone else.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="other">Who to face.</param>
    void FaceToward(string actor, string other);

    /// <summary>Plays a clip on someone, aimed at someone or something if given.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="clip">The clip name.</param>
    /// <param name="partner">The target, or null.</param>
    /// <returns>Seconds before their next cue can run; 0 if the clip has nothing to show here.</returns>
    float Animate(string actor, string clip, string partner);

    /// <summary>Releases the poses held from the last line's clips when the next line's cues start. Downed actors stay down.</summary>
    void EndGestures();

    /// <summary>Plays a talking gesture for the line's expression (talking hand, laugh, shrug, start) if the speaker is standing here and no cue on the line has them doing something else.</summary>
    /// <param name="speaker">The speaker, as the line names them.</param>
    /// <param name="expression">The line's expression (Expressions), or null for neutral.</param>
    void Gesture(string speaker, string expression) { }

    /// <summary>Adds or removes a glow around someone.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="colour">Glow color, or null to remove it.</param>
    void Glow(string actor, Color? colour);

    /// <summary>Makes someone a memory: still there, but half transparent.</summary>
    /// <param name="actor">The actor id.</param>
    void Echo(string actor);

    /// <summary>Shows a hidden object or actor, at a position if given.</summary>
    /// <param name="thing">A map id or actor id.</param>
    /// <param name="at">Position in world pixels, or null to leave it where it is.</param>
    /// <returns>False if nothing with that id is here.</returns>
    bool Show(string thing, Vector2? at);

    /// <summary>Hides an object or actor.</summary>
    /// <param name="thing">A map id or actor id.</param>
    /// <returns>False if nothing with that id is here.</returns>
    bool Hide(string thing);

    /// <summary>Switches someone to another of their looks.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="look">The look name: one from their Cast entry, or their own id for the default.</param>
    /// <returns>False if they have no look with that name.</returns>
    bool Swap(string actor, string look);

    /// <summary>Fades a tint over the whole stage, or back to the stage's own tint.</summary>
    /// <param name="colour">The tint, or null for the stage's own.</param>
    /// <param name="seconds">Fade duration.</param>
    void Tint(Color? colour, float seconds);

    /// <summary>Starts moving the camera to look at a point.</summary>
    /// <param name="at">The point, in world pixels.</param>
    void Camera(Vector2 at);

    /// <summary>Whether the camera is still moving to where Camera sent it.</summary>
    bool CameraMoving { get; }

    /// <summary>Shakes the stage.</summary>
    /// <param name="strength">Strength, above 0 and up to 3.</param>
    void Shake(float strength);

    /// <summary>Shows the Soul-Link sigil in a state, or flashes it into one for a frame.</summary>
    /// <param name="state">The state.</param>
    /// <param name="oneFrame">Whether it's just a one-frame flash before going back.</param>
    void Sigil(SigilState state, bool oneFrame);

    /// <summary>Moves someone to another map or zone mid-scene, onto a spawn there. "you" moves the whole party.</summary>
    /// <param name="actor">The actor id.</param>
    /// <param name="mapOrZone">The destination id.</param>
    /// <param name="spawn">The spawn they arrive at.</param>
    void TravelActor(string actor, string mapOrZone, string spawn);

    /// <summary>Updates everything in progress: walking, clips, camera, tint and shake.</summary>
    /// <param name="seconds">Frame length, slowed if a slow cue is active.</param>
    void Advance(float seconds);

    /// <summary>Jumps everything in progress to its end: walkers at their targets, camera there, tint done. Used for skipping.</summary>
    void Finish();

    /// <summary>The scene is over: releases every pose, glow, echo and sigil it added. Positions and tint stay.</summary>
    void Wrap();
}
