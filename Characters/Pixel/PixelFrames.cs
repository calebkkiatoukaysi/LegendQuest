using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>A cached sprite frame of a pixel figure: its texture, where the picture and its white silhouette (for the hit flash) are on it, and the feet position.</summary>
public sealed class PixelFrame
{
    /// <summary>Creates a frame on a texture.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="source">Where the picture is on it.</param>
    /// <param name="flash">Where the white silhouette is on it.</param>
    /// <param name="feet">Feet position, in art pixels from the picture's top left.</param>
    public PixelFrame(Texture2D texture, Rectangle source, Rectangle flash, Vector2 feet)
    {
        Texture = texture;
        Source = source;
        Flash = flash;
        Feet = feet;
    }

    /// <summary>The texture.</summary>
    public Texture2D Texture { get; }

    /// <summary>Where the picture is on the texture.</summary>
    public Rectangle Source { get; }

    /// <summary>Where the white silhouette is on the texture.</summary>
    public Rectangle Flash { get; }

    /// <summary>Feet position on the picture, in art pixels from Source's top left.</summary>
    public Vector2 Feet { get; }

    /// <summary>The last game frame it was drawn in (PixelFrames.Now), so a frame still on screen isn't freed.</summary>
    public long Used { get; set; }
}

/// <summary>
/// Cache of pixel figure frames. A figure's pose at a given step of a clip looks the same every
/// time the clip comes around, and for everyone sharing the figure, so it's posed once
/// (PixelPoser) and reused.
/// </summary>
/// <remarks>
/// Frames are keyed by figure, clip, step, and skirt and cape swing (in SwingStep degree steps).
/// Only steady poses are cached. Poses still blending from the last clip, squashed by a hit, or
/// with a blade smear are drawn on the walker's own texture instead. A step that looks the same as
/// the one before (most of a breath) reuses that frame. Past Most frames, the least recently used
/// are dropped, but never one drawn in the last few frames.
/// </remarks>
public static class PixelFrames
{
    /// <summary>Degrees of swing that make a different frame.</summary>
    public const float SwingStep = 3f;

    /// <summary>The step used for a clip's held last pose.</summary>
    public const int Held = int.MaxValue;

    /// <summary>Max cached frames, and how many game frames a frame must go unused before it can be dropped.</summary>
    private const int Most = 1500, Idle = 30;

    /// <summary>Cache key for a frame.</summary>
    /// <param name="Rig">The figure.</param>
    /// <param name="Clip">The clip, or null for the rest pose.</param>
    /// <param name="Step">Step into the clip at ArtSettings.PoseRate per second. Held for the last pose.</param>
    /// <param name="Skirt">Skirt swing, in SwingSteps.</param>
    /// <param name="Cape">Cape swing, in SwingSteps.</param>
    public readonly record struct Key(PixelRig Rig, Clip Clip, int Step, int Skirt, int Cape);

    private static readonly Dictionary<Key, PixelFrame> Kept = new();

    /// <summary>The current game frame number, counted by Tick.</summary>
    public static long Now { get; private set; }

    /// <summary>Counts a game frame. Called once per frame from the game's Draw.</summary>
    public static void Tick() => Now++;

    /// <summary>Gets the cached frame for a key, if there is one.</summary>
    public static bool TryGet(Key key, out PixelFrame frame)
    {
        if (!Kept.TryGetValue(key, out frame)) return false;
        // One picture can be shared by several steps and may have been freed with the first of them.
        if (!frame.Texture.IsDisposed) return true;
        Kept.Remove(key);
        frame = null;
        return false;
    }

    /// <summary>Caches a frame, dropping the least recently used ones if there are too many.</summary>
    public static void Add(Key key, PixelFrame frame)
    {
        if (Kept.Count >= Most) Trim();
        frame.Used = Now;
        Kept[key] = frame;
    }

    /// <summary>Drops every frame. Used when the figures are rebuilt.</summary>
    public static void Clear()
    {
        foreach (PixelFrame frame in Kept.Values) frame.Texture.Dispose();
        Kept.Clear();
    }

    /// <summary>Drops the least recently used quarter of the frames, keeping any drawn in the last Idle game frames.</summary>
    private static void Trim()
    {
        var old = new List<(long Used, Key Key)>();
        foreach ((Key key, PixelFrame frame) in Kept)
            if (Now - frame.Used > Idle) old.Add((frame.Used, key));
        old.Sort((a, b) => a.Used.CompareTo(b.Used));
        for (int i = 0; i < Math.Min(old.Count, Most / 4); i++)
        {
            Kept.Remove(old[i].Key, out PixelFrame frame);
            if (!frame.Texture.IsDisposed) frame.Texture.Dispose();
        }
    }
}
