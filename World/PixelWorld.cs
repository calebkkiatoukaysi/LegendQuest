using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.World;

/// <summary>
/// The pixel look's world: a small canvas, ArtSettings.ArtWidth by ArtHeight art pixels, that the
/// room and everyone in it are drawn onto, then scaled up a whole number of times onto the screen
/// with hard edges, so every art pixel stays a clean square however things were rotated or
/// stretched (docs/pixel-art-brief.md §1). The HUD, text and name plates are drawn on the screen
/// afterward at full resolution.
/// </summary>
/// <remarks>
/// A screen draws its world between Begin and End, with every batch's matrix ending in Lens (or
/// Screen, for a batch in screen pixels), which shrinks screen pixels to art pixels. The camera
/// has to be on whole art pixels too: Camera2D.Grain.
/// </remarks>
public sealed class PixelWorld : IDisposable
{
    private RenderTarget2D _target;
    private RenderTargetBinding[] _screen;

    /// <summary>Matrix appended to a batch in screen pixels so it lands on art pixels.</summary>
    public static Matrix Screen { get; } = Matrix.CreateScale(1f / ArtSettings.ArtScale, 1f / ArtSettings.ArtScale, 1f);

    /// <summary>Replaces the shake after the camera matrix: the shake snapped to a whole art pixel, then screen pixels shrunk to art pixels.</summary>
    /// <param name="shake">The screen shake, in screen pixels.</param>
    public static Matrix Lens(Matrix shake)
    {
        Vector3 by = shake.Translation;
        shake.Translation = new Vector3(MathF.Round(by.X / ArtSettings.ArtScale) * ArtSettings.ArtScale, MathF.Round(by.Y / ArtSettings.ArtScale) * ArtSettings.ArtScale, by.Z);
        return shake * Screen;
    }

    /// <summary>Sets the art-pixel canvas as the render target and clears it.</summary>
    public void Begin(GraphicsDevice device)
    {
        _target ??= new RenderTarget2D(device, ArtSettings.ArtWidth, ArtSettings.ArtHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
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
