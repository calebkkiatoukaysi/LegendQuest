using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// What the fight HUD reads off a character sprite sheet (PeopleArt) someone is drawn with: how high
/// their head is on each frame, for nameplates, and a head and shoulders cut from the standing frame,
/// for portrait wells. So both match the figure on screen.
/// </summary>
/// <remarks>
/// A row only counts as part of the figure where it has a few solid pixels side by side, so a thin
/// staff or feather tip sticking up doesn't count as the head. The bust is centred on the widest solid
/// run in the top rows (the head, not a staff beside it) and shrunk to the well by averaging, since
/// the frame is bigger than the well. Both are worked out once per sheet and kept.
/// </remarks>
public static class SheetFigure
{
    /// <summary>Alpha from which a pixel counts as solid.</summary>
    private const byte Solid = 128;

    /// <summary>Solid pixels side by side a row needs to count as the figure, per texel of density. Thinner than this is a staff or a feather.</summary>
    private const int RunPerDensity = 3;

    /// <summary>How much of the figure's height the bust shows from the top of its head, how far above the head it starts, and how far down the head rows go for finding its middle.</summary>
    private const float BustShare = 0.4f, BustAbove = 0.03f, HeadShare = 0.15f;

    private static readonly ConditionalWeakTable<Texture2D, int[]> TopsKept = new();
    private static readonly Dictionary<(Texture2D Sheet, Point Size), Texture2D> Busts = new();

    /// <summary>The texture a sheet's figure is read from: without the weapon if walkers draw it themselves.</summary>
    private static Texture2D Body(PeopleSheet sheet) => sheet.Bare ?? sheet.Texture;

    /// <summary>Height of a frame's figure above the feet, in world pixels, or null if the sheet has no texture.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="frame">Frame index.</param>
    public static float? HeadHeight(PeopleSheet sheet, int frame)
    {
        if (sheet is null || Body(sheet) is not Texture2D texture || texture.IsDisposed) return null;
        if (!TopsKept.TryGetValue(texture, out int[] tops))
        {
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            tops = Tops(pixels, texture.Width, sheet.Frame, sheet.Frames, PeopleArt.Density);
            TopsKept.AddOrUpdate(texture, tops);
        }
        int top = tops[Math.Clamp(frame, 0, tops.Length - 1)];
        return top < 0 ? null : (sheet.Feet.Y - top) * PeopleArt.TexelSize;
    }

    /// <summary>A head and shoulders from a sheet's standing frame, sized to a well. Made once per sheet and size.</summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="size">The well's size, in screen pixels.</param>
    /// <returns>The bust, or null if the sheet has no texture or the frame is empty.</returns>
    public static Texture2D Bust(PeopleSheet sheet, Point size)
    {
        if (sheet is null || Body(sheet) is not Texture2D texture || texture.IsDisposed || size.X <= 0 || size.Y <= 0) return null;
        if (Busts.TryGetValue((texture, size), out Texture2D kept) && !kept.IsDisposed) return kept;

        Point frame = sheet.Frame;
        var pixels = new Color[frame.X * frame.Y];
        texture.GetData(0, new Rectangle(0, 0, frame.X, frame.Y), pixels, 0, pixels.Length);
        Rectangle area = BustArea(pixels, frame, size, PeopleArt.Density);
        if (area.IsEmpty) return null;

        var bust = new Texture2D(texture.GraphicsDevice, size.X, size.Y);
        bust.SetData(Shrink(pixels, frame, area, size));
        Busts[(texture, size)] = bust;
        return bust;
    }

    /// <summary>The top row of the figure in each frame of a strip, or -1 for an empty frame.</summary>
    /// <param name="pixels">The strip's pixels.</param>
    /// <param name="width">The strip's width.</param>
    /// <param name="frame">Frame size.</param>
    /// <param name="frames">Frame count.</param>
    /// <param name="density">Texels per art pixel.</param>
    internal static int[] Tops(Color[] pixels, int width, Point frame, int frames, int density)
    {
        var tops = new int[Math.Max(1, frames)];
        for (int f = 0; f < tops.Length; f++)
        {
            tops[f] = -1;
            for (int y = 0; y < frame.Y && tops[f] < 0; y++)
                if (LongestRun(pixels, y * width + f * frame.X, frame.X, out _) >= RunPerDensity * density) tops[f] = y;
        }
        return tops;
    }

    /// <summary>
    /// Where the bust is cut from a frame: from just above the head down a share of the figure's
    /// height, as wide as the well's shape, centred on the head. Empty if the frame is empty.
    /// </summary>
    /// <param name="pixels">The frame's pixels.</param>
    /// <param name="frame">Frame size.</param>
    /// <param name="well">The well's size, for the shape.</param>
    /// <param name="density">Texels per art pixel.</param>
    internal static Rectangle BustArea(Color[] pixels, Point frame, Point well, int density)
    {
        int top = Tops(pixels, frame.X, frame, 1, density)[0];
        if (top < 0) return Rectangle.Empty;
        int bottom = top;
        for (int y = frame.Y - 1; y > top; y--)
            if (LongestRun(pixels, y * frame.X, frame.X, out _) > 0)
            {
                bottom = y;
                break;
            }
        int tall = bottom - top + 1;

        // The head's middle: the middle of each top row's widest solid run, weighted by its width.
        float sum = 0f, weight = 0f;
        for (int y = top; y <= top + Math.Max(1, (int)(tall * HeadShare)); y++)
        {
            int run = LongestRun(pixels, y * frame.X, frame.X, out float middle);
            if (run < RunPerDensity * density) continue;
            sum += middle * run;
            weight += run;
        }
        float centre = weight > 0f ? sum / weight : frame.X / 2f;

        int high = Math.Max(1, (int)MathF.Round(tall * BustShare));
        int wide = Math.Max(1, (int)MathF.Round(high * well.X / (float)well.Y));
        int from = top - (int)MathF.Round(tall * BustAbove);
        return new Rectangle((int)MathF.Round(centre - wide / 2f), from, wide, high);
    }

    /// <summary>The longest run of solid pixels in a row, and its middle (x within the row, between pixels for an even run).</summary>
    private static int LongestRun(Color[] pixels, int start, int length, out float middle)
    {
        int best = 0, run = 0;
        middle = 0f;
        for (int x = 0; x < length; x++)
        {
            run = pixels[start + x].A >= Solid ? run + 1 : 0;
            if (run > best)
            {
                best = run;
                middle = x + 1 - run / 2f;
            }
        }
        return best;
    }

    /// <summary>Shrinks an area of a frame to a size by averaging the pixels under each one. Outside the frame is clear.</summary>
    private static Color[] Shrink(Color[] pixels, Point frame, Rectangle area, Point size)
    {
        var shrunk = new Color[size.X * size.Y];
        float stepX = area.Width / (float)size.X, stepY = area.Height / (float)size.Y;
        for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                int x0 = area.X + (int)(x * stepX), x1 = Math.Max(x0 + 1, area.X + (int)((x + 1) * stepX));
                int y0 = area.Y + (int)(y * stepY), y1 = Math.Max(y0 + 1, area.Y + (int)((y + 1) * stepY));
                Vector4 total = Vector4.Zero;
                int count = 0;
                for (int sy = y0; sy < y1; sy++)
                    for (int sx = x0; sx < x1; sx++)
                    {
                        count++;
                        if (sx >= 0 && sy >= 0 && sx < frame.X && sy < frame.Y) total += pixels[sy * frame.X + sx].ToVector4();
                    }
                shrunk[y * size.X + x] = new Color(total / Math.Max(1, count));
            }
        return shrunk;
    }
}
