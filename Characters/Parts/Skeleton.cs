using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The cut-out skeleton that parts figures animate on (tools/rig/skeleton.py, stored in
/// parts.json): bones with parents first, each rotating around a joint on its base, plus the draw
/// order. Clips (ClipLibrary) rotate and move the bones, and Solve works out where they end up.
/// </summary>
public sealed class Skeleton
{
    private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);

    /// <summary>Builds the skeleton described in parts.json.</summary>
    /// <param name="bones">Each bone as name, parent (null for root) and joint, parents first.</param>
    /// <param name="draw">Bones back to front, in rest pose draw order.</param>
    public Skeleton(string[][] bones, string[] draw)
    {
        Names = new string[bones.Length];
        Parents = new int[bones.Length];
        Joints = new string[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            Names[i] = bones[i][0];
            Joints[i] = bones[i][2];
            Parents[i] = bones[i][1] is string parent ? _index[parent] : -1;
            _index[Names[i]] = i;
        }
        Draw = draw;
    }

    /// <summary>The skeleton the Content parts were cut for, once PartCatalog has read them. Null before.</summary>
    public static Skeleton Current { get; internal set; }

    /// <summary>Bone names, parents first.</summary>
    public string[] Names { get; }

    /// <summary>Each bone's parent index in Names. -1 for the root.</summary>
    public int[] Parents { get; }

    /// <summary>The joint each bone rotates around, by name (the bases' Joints).</summary>
    public string[] Joints { get; }

    /// <summary>Bones back to front, in rest pose draw order.</summary>
    public string[] Draw { get; }

    /// <summary>Number of bones.</summary>
    public int Count => Names.Length;

    /// <summary>A bone's index in Names, or -1 if it doesn't exist.</summary>
    public int IndexOf(string bone) => bone is not null && _index.TryGetValue(bone, out int i) ? i : -1;

    /// <summary>
    /// Solves a pose: each bone's total rotation from rest including its parents (radians, clockwise),
    /// and where its joint ends up on the picture. A bone rotates around its joint, moves by its offset
    /// and carries its children. Its scale (Sx, Sy) stretches its own piece and its children's joint
    /// offsets, the same as world() in tools/rig/skeleton.py. Also outputs each bone's full linear
    /// transform (rotation and scale, including its parents'), without the translation.
    /// </summary>
    /// <param name="pose">Each bone's rotation (degrees), offset (clip units) and scale, by index.</param>
    /// <param name="joints">Each bone's rest joint on the picture.</param>
    /// <param name="unit">Picture pixels per clip unit.</param>
    /// <param name="turns">Filled with each bone's rotation.</param>
    /// <param name="at">Filled with each bone's joint position.</param>
    /// <param name="linear">Filled with each bone's rotation and scale combined, or null.</param>
    public void Solve(BonePose[] pose, Vector2[] joints, float unit, float[] turns, Vector2[] at, Linear2[] linear)
    {
        // Each bone's full transform as a linear part plus a shift: p goes to Linear(p) + shift.
        Span<Linear2> whole = stackalloc Linear2[Count];
        Span<Vector2> shift = stackalloc Vector2[Count];
        for (int i = 0; i < Count; i++)
        {
            BonePose own = pose[i];
            float local = MathHelper.ToRadians(own.Rot);
            Vector2 joint = joints[i];
            // Its own transform around its joint: scale, rotate, then offset.
            Linear2 mine = Linear2.Turn(local) * Linear2.Stretch(own.Sx, own.Sy);
            Vector2 moved = joint + new Vector2(own.X, own.Y) * unit;
            Vector2 offset = moved - mine.Apply(joint);
            int p = Parents[i];
            if (p < 0)
            {
                turns[i] = local;
                whole[i] = mine;
                shift[i] = offset;
            }
            else
            {
                turns[i] = turns[p] + local;
                whole[i] = whole[p] * mine;
                shift[i] = whole[p].Apply(offset) + shift[p];
            }
            at[i] = whole[i].Apply(joint) + shift[i];
            if (linear is not null) linear[i] = whole[i];
        }
    }
}

/// <summary>One bone's pose: rotation from rest (degrees, clockwise), offset (clip units) and its piece's scale.</summary>
/// <param name="Rot">Rotation, in degrees.</param>
/// <param name="X">X offset.</param>
/// <param name="Y">Y offset (down).</param>
/// <param name="Sx">Horizontal scale of its piece.</param>
/// <param name="Sy">Vertical scale of its piece.</param>
public readonly record struct BonePose(float Rot, float X, float Y, float Sx, float Sy)
{
    /// <summary>The rest pose: no rotation, offset or scale.</summary>
    public static readonly BonePose Rest = new(0f, 0f, 0f, 1f, 1f);

    /// <summary>Interpolates between two poses.</summary>
    public static BonePose Lerp(BonePose a, BonePose b, float t) =>
        new(MathHelper.Lerp(a.Rot, b.Rot, t), MathHelper.Lerp(a.X, b.X, t), MathHelper.Lerp(a.Y, b.Y, t), MathHelper.Lerp(a.Sx, b.Sx, t), MathHelper.Lerp(a.Sy, b.Sy, t));
}

/// <summary>A 2D linear map (rotation, scale, or both). The first column is where a step in x goes, the second where a step in y goes.</summary>
public readonly record struct Linear2(float M11, float M12, float M21, float M22)
{
    /// <summary>The identity map.</summary>
    public static readonly Linear2 Identity = new(1f, 0f, 0f, 1f);

    /// <summary>A clockwise rotation (down the screen), in radians.</summary>
    public static Linear2 Turn(float angle)
    {
        float c = MathF.Cos(angle), s = MathF.Sin(angle);
        return new Linear2(c, -s, s, c);
    }

    /// <summary>A scale along the axes.</summary>
    public static Linear2 Stretch(float x, float y) => new(x, 0f, 0f, y);

    /// <summary>Composition: a * b applies b, then a.</summary>
    public static Linear2 operator *(Linear2 a, Linear2 b) => new(
        a.M11 * b.M11 + a.M12 * b.M21, a.M11 * b.M12 + a.M12 * b.M22,
        a.M21 * b.M11 + a.M22 * b.M21, a.M21 * b.M12 + a.M22 * b.M22);

    /// <summary>Applies the map to a point.</summary>
    public Vector2 Apply(Vector2 p) => new(M11 * p.X + M12 * p.Y, M21 * p.X + M22 * p.Y);

    /// <summary>
    /// The closest thing a sprite can draw: a rotation (radians, clockwise) taken from where a step in
    /// x goes, plus a scale along the sprite's own axes. Any shear (a scaled parent with a rotated
    /// child) is lost, which is under a pixel at the scales the clips use.
    /// </summary>
    /// <param name="angle">The rotation.</param>
    /// <param name="scale">The x and y scale. Y is negative for a mirroring map.</param>
    public void Decompose(out float angle, out Vector2 scale)
    {
        float across = MathF.Sqrt(M11 * M11 + M21 * M21);
        if (across < 1e-6f)
        {
            angle = 0f;
            scale = new Vector2(0f, M22);
            return;
        }
        angle = MathF.Atan2(M21, M11);
        scale = new Vector2(across, (M11 * M22 - M12 * M21) / across);
    }
}
