using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

/// <summary>
/// The canvas every screen draws on (always ScreenWidth by ScreenHeight), and how it's scaled to
/// fit a window of any size.
/// </summary>
/// <remarks>
/// The game used to draw straight to a 1600x900 window, which is about two thirds of a laptop
/// screen at 200% scaling, so everything looked small. Now screens draw to this canvas and it's
/// scaled to fill the window, keeping its aspect ratio (black bars otherwise). Whole-number scales
/// are point sampled. Other scales are point sampled up to the next whole number, then shrunk
/// smoothly the rest of the way, so pixels never come out uneven and edges only blur by a pixel.
/// The mouse is mapped back to the canvas, so no screen knows the window isn't 1600x900.
/// </remarks>
public class ScreenCanvas
{
    /// <summary>Max fraction of the screen a new window takes each way. The rest is for the title bar and taskbar.</summary>
    private const float WindowShare = 0.88f;

    private readonly Game _game;
    private readonly GraphicsDeviceManager _graphics;
    private RenderTarget2D _canvas;
    private RenderTarget2D _sharpened;
    private SpriteBatch _spriteBatch;
    private bool _resizing;

    /// <summary>Where the canvas is drawn in the window, in window pixels.</summary>
    public Rectangle Shown { get; private set; } = new(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight);

    /// <summary>The canvas itself, for the proof run to save.</summary>
    public RenderTarget2D Target => _canvas;

    /// <summary>Whether the game is full screen.</summary>
    public bool FullScreen => _graphics.IsFullScreen;

    /// <summary>Stores the game and its graphics.</summary>
    public ScreenCanvas(Game game, GraphicsDeviceManager graphics)
    {
        _game = game;
        _graphics = graphics;
    }

    /// <summary>Sizes the window for the current screen, full screen or not, and lets it be resized freely.</summary>
    public void SetUp(bool fullScreen)
    {
        _game.Window.AllowUserResizing = true;
        _game.Window.ClientSizeChanged += Resized;

        // Borderless, so switching doesn't change the display mode and make the screen blink.
        _graphics.HardwareModeSwitch = false;
        SetFullScreen(fullScreen);
    }

    /// <summary>Creates the canvas and the batch that scales it up.</summary>
    public void LoadContent(GraphicsDevice device)
    {
        // Preserve contents, so a screen can draw to its own target for a moment (the 3D dice do) and come
        // back to the canvas unchanged.
        _canvas = new RenderTarget2D(device, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight, false,
            SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _spriteBatch = new SpriteBatch(device);
    }

    /// <summary>Switches to full screen, or back to the biggest window that fits.</summary>
    public void SetFullScreen(bool on)
    {
        DisplayMode screen = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        Point size = on ? new Point(screen.Width, screen.Height) : Fitted(screen);

        _resizing = true;
        _graphics.IsFullScreen = on;
        _graphics.PreferredBackBufferWidth = size.X;
        _graphics.PreferredBackBufferHeight = size.Y;
        _graphics.ApplyChanges();
        _resizing = false;

        Place();
    }

    /// <summary>Sets the canvas as the render target. First thing every frame.</summary>
    public void Begin(GraphicsDevice device) => device.SetRenderTarget(_canvas);

    /// <summary>Scales the canvas onto the window. Last thing every frame.</summary>
    public void Present(GraphicsDevice device)
    {
        Rectangle shown = Shown;
        float scale = shown.Width / (float)LegendQuestGame.ScreenWidth;
        int whole = (int)MathF.Ceiling(scale - 0.001f);
        Texture2D picture = _canvas;

        // Not a whole-number scale: scale up to the next whole number first.
        if (scale > 1f && MathF.Abs(scale - MathF.Round(scale)) > 0.001f)
        {
            Point big = new(LegendQuestGame.ScreenWidth * whole, LegendQuestGame.ScreenHeight * whole);
            if (_sharpened is null || _sharpened.Width != big.X)
            {
                _sharpened?.Dispose();
                _sharpened = new RenderTarget2D(device, big.X, big.Y);
            }
            device.SetRenderTarget(_sharpened);
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _spriteBatch.Draw(_canvas, new Rectangle(0, 0, big.X, big.Y), Color.White);
            _spriteBatch.End();
            picture = _sharpened;
        }

        device.SetRenderTarget(null);
        device.Clear(Color.Black);
        bool exact = MathF.Abs(scale - MathF.Round(scale)) <= 0.001f && scale >= 1f;
        _spriteBatch.Begin(samplerState: exact ? SamplerState.PointClamp : SamplerState.LinearClamp);
        _spriteBatch.Draw(picture, shown, Color.White);
        _spriteBatch.End();
    }

    /// <summary>Converts a window position to canvas pixels.</summary>
    public Point ToCanvas(Point window)
    {
        Rectangle shown = Shown;
        return new Point(
            (int)MathF.Floor((window.X - shown.X) * (float)LegendQuestGame.ScreenWidth / shown.Width),
            (int)MathF.Floor((window.Y - shown.Y) * (float)LegendQuestGame.ScreenHeight / shown.Height));
    }

    /// <summary>The biggest window with the canvas's aspect ratio that fits on a screen with some room to spare.</summary>
    private static Point Fitted(DisplayMode screen)
    {
        float scale = MathF.Min(screen.Width * WindowShare / LegendQuestGame.ScreenWidth,
            screen.Height * WindowShare / LegendQuestGame.ScreenHeight);
        scale = MathF.Max(scale, 0.5f);
        return new Point((int)(LegendQuestGame.ScreenWidth * scale), (int)(LegendQuestGame.ScreenHeight * scale));
    }

    /// <summary>When the window is resized, makes the back buffer match.</summary>
    private void Resized(object sender, EventArgs e)
    {
        if (_resizing || _graphics.IsFullScreen) return;

        Rectangle client = _game.Window.ClientBounds;
        if (client.Width <= 0 || client.Height <= 0) return;

        _resizing = true;
        _graphics.PreferredBackBufferWidth = client.Width;
        _graphics.PreferredBackBufferHeight = client.Height;
        _graphics.ApplyChanges();
        _resizing = false;

        Place();
    }

    /// <summary>Works out where the canvas goes in the window: as big as fits, centered.</summary>
    private void Place()
    {
        int width = _graphics.PreferredBackBufferWidth, height = _graphics.PreferredBackBufferHeight;
        float scale = MathF.Min(width / (float)LegendQuestGame.ScreenWidth, height / (float)LegendQuestGame.ScreenHeight);
        int w = (int)MathF.Round(LegendQuestGame.ScreenWidth * scale), h = (int)MathF.Round(LegendQuestGame.ScreenHeight * scale);
        Shown = new Rectangle((width - w) / 2, (height - h) / 2, w, h);
    }
}
