using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.World;

/// <summary>
/// The pixel look's world: a canvas the room and everyone in it are drawn onto, then copied onto the
/// screen with hard edges. It used to be ArtSettings.ArtWidth by ArtHeight art pixels, scaled up
/// twice, but that squashed the people sheets (PeopleArt.Density 2, a texel to a screen pixel) back
/// into blobs, so now it's the screen's size (CanvasScale 1). The rooms still land on whole art
/// pixels, since the camera moves in art pixels (Camera2D.Grain). The HUD, text and name plates are
/// drawn on the screen afterward.
/// </summary>
/// <remarks>
/// A screen draws its world between Begin and End, with every batch's matrix ending in Lens (or
/// Screen, for a batch in screen pixels), which shrinks screen pixels to canvas pixels.
/// </remarks>
public sealed class PixelWorld : IDisposable
{
    /// <summary>Screen pixels per canvas pixel. 1: full resolution, so the people sheets keep their detail.</summary>
    public const int CanvasScale = 1;

    private RenderTarget2D _target;
    private RenderTargetBinding[] _screen;

    /// <summary>Matrix appended to a batch in screen pixels so it lands on canvas pixels.</summary>
    public static Matrix Screen { get; } = Matrix.CreateScale(1f / CanvasScale, 1f / CanvasScale, 1f);

    /// <summary>Replaces the shake after the camera matrix: the shake snapped to a whole art pixel, then screen pixels shrunk to canvas pixels.</summary>
    /// <param name="shake">The screen shake, in screen pixels.</param>
    public static Matrix Lens(Matrix shake)
    {
        Vector3 by = shake.Translation;
        shake.Translation = new Vector3(MathF.Round(by.X / ArtSettings.ArtScale) * ArtSettings.ArtScale, MathF.Round(by.Y / ArtSettings.ArtScale) * ArtSettings.ArtScale, by.Z);
        return shake * Screen;
    }

    /// <summary>Sets the canvas as the render target and clears it.</summary>
    public void Begin(GraphicsDevice device)
    {
        _target ??= new RenderTarget2D(device, LegendQuestGame.ScreenWidth / CanvasScale, LegendQuestGame.ScreenHeight / CanvasScale, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _screen = device.GetRenderTargets();
        device.SetRenderTarget(_target);
        device.Clear(Color.Transparent);
    }

    /// <summary>Switches back to the screen and scales the canvas up onto it, point sampled.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    public void End(SpriteBatch spriteBatch)
    {
        spriteBatch.GraphicsDevice.SetRenderTargets(_screen);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        spriteBatch.Draw(_target, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight), Color.White);
        spriteBatch.End();
    }

    /// <summary>Frees the canvas.</summary>
    public void Dispose()
    {
        _target?.Dispose();
        _target = null;
    }
}
