using System;
using Microsoft.Xna.Framework;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// The map camera. Eases after the character you control, never shows past the map edge, zooms in
/// whole-number steps, and gives SpriteBatch.Begin its matrix.
/// </summary>
/// <remarks>
/// Based on The Black Box's Camera2D, which used Matrix.CreateTranslation from the parallax tutorial
/// to follow the player. The difference is the world is in art pixels now and the camera does the
/// scaling, so zoom is just the scale: 2x, 3x or 4x, never in between, so every art pixel stays a
/// square of whole screen pixels. The offset is still rounded to whole screen pixels, since tiles
/// shimmer otherwise. In a room it's locked (LockTo) to the room's zoom and only slides sideways,
/// since a room is exactly as tall as the screen.
/// </remarks>
public class Camera2D
{
    /// <summary>How fast the camera catches up to its target. Higher is tighter.</summary>
    private const float Stiffness = 7f;

    /// <summary>Starting zoom. All art is drawn for 3x.</summary>
    private const int DefaultZoom = 3;

    /// <summary>View size in screen pixels.</summary>
    public Point ViewSize { get; }

    /// <summary>The room in world pixels (art pixels). The view never goes outside it. Not always whole pixels: a room with people bigger is its canvas pixels over a bigger zoom.</summary>
    public BoundingRectangle Bounds { get; set; }

    /// <summary>World point at the center of the view.</summary>
    public Vector2 Centre { get; private set; }

    /// <summary>Screen pixels per art pixel.</summary>
    public int Zoom { get; private set; } = DefaultZoom;

    /// <summary>Left edge of the view in world pixels, exactly where it's drawn from. Room layers scroll against this.</summary>
    public float Left => Offset.X / (float)Zoom;

    /// <summary>Size in screen pixels of the pixels the world is drawn in: 1, or an art pixel (ArtSettings.ArtScale) in the pixel look. The view and anything snapped to Pixel move in steps of this.</summary>
    public int Grain { get; set; } = 1;

    /// <summary>Size in world pixels of one drawn pixel: a screen pixel, or an art pixel in the pixel look. Things snap to this so they move one pixel at a time.</summary>
    public float Pixel => (float)Grain / Zoom;

    /// <summary>Top left of the view in screen pixels, rounded so the world sits on whole pixels (whole art pixels in the pixel look).</summary>
    private Point Offset => new(
        (int)MathF.Round((Centre.X * Zoom - ViewSize.X / 2f) / Grain) * Grain,
        (int)MathF.Round((Centre.Y * Zoom - ViewSize.Y / 2f) / Grain) * Grain);

    /// <summary>The visible part of the world in world pixels, rounded out to whole pixels.</summary>
    public Rectangle View
    {
        get
        {
            Point offset = Offset;
            return new Rectangle(offset.X / Zoom, offset.Y / Zoom, ViewSize.X / Zoom + 2, ViewSize.Y / Zoom + 2);
        }
    }

    /// <summary>World-to-screen matrix for SpriteBatch.Begin: scale, then scroll.</summary>
    public Matrix Transform
    {
        get
        {
            Point offset = Offset;
            return Matrix.CreateScale(Zoom, Zoom, 1f) * Matrix.CreateTranslation(-offset.X, -offset.Y, 0f);
        }
    }

    /// <summary>Creates a camera for a view of the given size.</summary>
    /// <param name="viewSize">Window size in screen pixels.</param>
    public Camera2D(Point viewSize)
    {
        ViewSize = viewSize;
    }

    /// <summary>Converts a screen point to world space, e.g. to find what the mouse is over.</summary>
    /// <param name="screen">The point in screen pixels.</param>
    public Vector2 ToWorld(Vector2 screen) => Vector2.Transform(screen, Matrix.Invert(Transform));

    /// <summary>Converts a world point to screen space, e.g. to draw text over it.</summary>
    /// <param name="world">The point in world pixels.</param>
    public Vector2 ToScreen(Vector2 world) => Vector2.Transform(world, Transform);

    /// <summary>Locks the camera to a room: its bounds and its fixed zoom.</summary>
    /// <param name="bounds">The room in world pixels.</param>
    /// <param name="zoom">Screen pixels per world pixel: the room's RoomDefinition.Zoom.</param>
    public void LockTo(BoundingRectangle bounds, int zoom)
    {
        Bounds = bounds;
        Zoom = zoom;
        Centre = Clamp(Centre);
    }

    /// <summary>Jumps the camera straight to a point with no easing. Used on the first frame.</summary>
    /// <param name="target">The world point to look at.</param>
    public void SnapTo(Vector2 target) => Centre = Clamp(target);

    /// <summary>Eases the camera toward a point.</summary>
    /// <remarks>Exponential easing, so it moves the same at any frame rate.</remarks>
    /// <param name="target">The world point to follow.</param>
    /// <param name="gameTime">The frame's timing.</param>
    public void Follow(Vector2 target, GameTime gameTime)
    {
        float t = 1f - MathF.Exp(-Stiffness * (float)gameTime.ElapsedGameTime.TotalSeconds);
        Centre = Clamp(Vector2.Lerp(Centre, target, t));
    }

    /// <summary>Whether the camera is close to a point it's following: within a distance of it, or of the closest the view can get given the map edges.</summary>
    /// <param name="target">The world point.</param>
    /// <param name="within">Distance in world pixels.</param>
    public bool IsNear(Vector2 target, float within) => Vector2.Distance(Centre, Clamp(target)) <= within;

    /// <summary>Keeps the view inside the map.</summary>
    private Vector2 Clamp(Vector2 centre)
    {
        float halfW = ViewSize.X / 2f / Zoom, halfH = ViewSize.Y / 2f / Zoom;

        // If the map is smaller than the view on an axis, just center it.
        float x = Bounds.Width <= halfW * 2f ? Bounds.X + Bounds.Width / 2f : Math.Clamp(centre.X, Bounds.Left + halfW, Bounds.Right - halfW);
        float y = Bounds.Height <= halfH * 2f ? Bounds.Y + Bounds.Height / 2f : Math.Clamp(centre.Y, Bounds.Top + halfH, Bounds.Bottom - halfH);
        return new Vector2(x, y);
    }
}
