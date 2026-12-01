using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Audio;
using LegendQuest.Particles;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// The animated background behind the title and its menus: Questeria across the lake at twilight.
/// The layers sway, clouds drift, two floating islands bob (one with a waterfall), the terrace banners
/// wave, a tower crystal pulses, petals fall from the trees and light motes rise off the water. This is
/// the sample's BackgroundScreen.
/// </summary>
/// <remarks>
/// The layers work like the parallax tutorial's, except nothing scrolls: the whole view sways slowly
/// side to side and each layer moves by its own share, the sky barely and the terrace the most, so it
/// reads as near and far. Every image is cut by tools/cut_supplied.py from art I made with ChatGPT,
/// as art pixels drawn at 4x. Like The Black Box's box screen it only transitions off when told to
/// exit, not when something covers it, so it stays up behind the options and save slots.
/// </remarks>
public class TitleBackgroundScreen : GameScreen
{
    /// <summary>Art scale. Every image on the title uses the same scale so all pixels are the same size.</summary>
    private const float Scale = 4f;

    /// <summary>Layer canvas size in art pixels, and how many rows are hidden off the top. Must match TITLE_W and TITLE_H in tools/cut_supplied.py.</summary>
    /// <remarks>It's 16 wider than the window so it can sway 8 each way. The top 6 rows are cut so the castle spires just fit.</remarks>
    private const int CanvasWidth = 416;
    private const int CanvasHeight = 277;
    private const int HiddenTop = 6;

    /// <summary>How far the nearest layer sways each way in art pixels, and the length of one sway in seconds.</summary>
    private const float SwayReach = 8f;
    private const float SwaySeconds = 26f;

    /// <summary>Each layer's share of the sway: the sky least, the terrace all of it.</summary>
    private const float SkyDepth = 0.12f;
    private const float FarDepth = 0.35f;
    private const float CityDepth = 0.55f;
    private const float NearDepth = 1f;

    /// <summary>Cloud cell size in clouds.png. Must match CLOUD_W and CLOUD_H in tools/cut_supplied.py.</summary>
    private static readonly Point CloudCell = new(132, 60);

    /// <summary>Drifting clouds: cell, Y on the canvas, and speed (art pixels per second, leftward).</summary>
    private static readonly (int Cell, float Y, float Speed)[] Clouds =
    {
        (0, 4f, 3f), (4, 40f, 4.5f), (2, 58f, 2.2f), (5, 18f, 2.8f),
    };

    /// <summary>Top-left of the floating island on the canvas: under the title on the left, above the mountains.</summary>
    private static readonly Vector2 IslandAt = new(114f, 60f);

    /// <summary>Island bob height in art pixels, and the length of one bob.</summary>
    private const float BobReach = 1.5f;
    private const float BobSeconds = 7f;

    /// <summary>The three animated loops: frame size, frame count, seconds per frame, and canvas position (top-left of a frame). Must match TITLE_LOOPS.</summary>
    private static readonly Point WaterfallFrame = new(34, 69);
    private const int WaterfallFrames = 6;
    private const float WaterfallFrameTime = 0.1f;
    private static readonly Vector2 WaterfallAt = new(232f, 50f);

    private static readonly Point SpireFrame = new(30, 74);
    private const int SpireFrames = 8;
    private const float SpireFrameTime = 0.26f;
    private static readonly Vector2 SpireAt = new(54f, 82f);

    private static readonly Point BannerFrame = new(34, 66);
    private const int BannerFrames = 8;
    private const float BannerFrameTime = 0.12f;
    private static readonly Vector2[] BannersAt = { new(109f, 150f), new(267f, 150f) };

    /// <summary>Twinkling stars: count, area of the canvas, RNG seed (so they're always in the same spots), twinkle speed, color, and max size (mote.png is 8 pixels wide).</summary>
    private const int Stars = 18;
    private static readonly Rectangle StarField = new(104, 8, 200, 64);
    private const int StarSeed = 580;
    private const float TwinkleRate = 1.6f;
    private static readonly Color StarColor = new(220, 226, 255);
    private const float StarScale = 0.9f;

    /// <summary>Where petals spawn (the two blossom trees) and motes rise from (the lake), on the canvas.</summary>
    private static readonly Rectangle[] Blossom = { new(0, 6, 124, 80), new(326, 6, 90, 80) };
    private static readonly Rectangle Lake = new(70, 168, 280, 44);

    /// <summary>Max petals and motes at once, and seconds between spawns.</summary>
    private const int MaxPetals = 60;
    private const int MaxSparkles = 50;
    private const float PetalGap = 0.35f;
    private const float SparkleGap = 0.22f;

    /// <summary>Scene fade in/out time.</summary>
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.8);

    private readonly PetalParticleSystem _petals = new(MaxPetals);
    private readonly SparkleParticleSystem _sparkles = new(MaxSparkles);
    private readonly Vector2[] _stars = new Vector2[Stars];
    private readonly float[] _starPhases = new float[Stars];
    private readonly float[] _cloudX = new float[Clouds.Length];

    private ContentManager _content;
    private Texture2D _sky;
    private Texture2D _city;
    private Texture2D _foreground;
    private Texture2D _clouds;
    private Texture2D _island;
    private Texture2D _waterfall;
    private Texture2D _spire;
    private Texture2D _banner;
    private Texture2D _mote;

    private float _clock;
    private float _petalClock;
    private float _sparkleClock;

    /// <summary>Places the stars and clouds, and sets the fade times.</summary>
    /// <remarks>Seeded, so the stars are in the same spots every time.</remarks>
    public TitleBackgroundScreen()
    {
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;

        var random = new Random(StarSeed);
        for (int i = 0; i < Stars; i++)
        {
            _stars[i] = new Vector2(random.Next(StarField.Left, StarField.Right), random.Next(StarField.Top, StarField.Bottom));
            _starPhases[i] = (float)random.NextDouble() * MathHelper.TwoPi;
        }
        for (int i = 0; i < Clouds.Length; i++) _cloudX[i] = i * CanvasWidth / (float)Clouds.Length;
    }

    /// <summary>Loads every layer and loop, the petals and motes, and starts the title music.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");

        _sky = _content.Load<Texture2D>("Title/sky");
        _city = _content.Load<Texture2D>("Title/city");
        _foreground = _content.Load<Texture2D>("Title/foreground");
        _clouds = _content.Load<Texture2D>("Title/clouds");
        _island = _content.Load<Texture2D>("Title/island");
        _waterfall = _content.Load<Texture2D>("Title/waterfall");
        _spire = _content.Load<Texture2D>("Title/spire");
        _banner = _content.Load<Texture2D>("Title/banner");
        _mote = _content.Load<Texture2D>("mote");
        _petals.LoadContent(_content);
        _sparkles.LoadContent(_content);

        ScreenManager.Game.Services.GetService<AudioManager>().PlaySong(Track.Title);
    }

    /// <summary>Unloads everything.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Updates the clock, clouds, petals and motes. Never treats itself as covered, so it keeps drawing under the menus.</summary>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has input focus.</param>
    /// <param name="coveredByOtherScreen">Ignored on purpose (see the class remarks).</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, false);

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += elapsed;

        // A cloud past the left edge wraps back in on the right.
        for (int i = 0; i < Clouds.Length; i++)
        {
            _cloudX[i] -= Clouds[i].Speed * elapsed;
            if (_cloudX[i] < -CloudCell.X) _cloudX[i] += CanvasWidth + CloudCell.X;
        }

        _petalClock -= elapsed;
        if (_petalClock <= 0f)
        {
            _petals.Fall(OnScreen(Blossom[RandomHelper.Next(0, Blossom.Length)], NearDepth));
            _petalClock = PetalGap;
        }

        _sparkleClock -= elapsed;
        if (_sparkleClock <= 0f)
        {
            _sparkles.Rise(OnScreen(Lake, CityDepth));
            _sparkleClock = SparkleGap;
        }

        _petals.Update(gameTime);
        _sparkles.Update(gameTime);
    }

    /// <summary>Draws the scene back to front, stars over the sky, then petals and motes.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;

        // 1. The scene in draw order (deferred, not sorted): sky, things in it, city, tower, terrace
        //    and its banners. Point sampling keeps the pixels square.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        DrawLayer(spriteBatch, _sky, SkyDepth);
        for (int i = 0; i < Clouds.Length; i++)
        {
            var cell = new Rectangle(Clouds[i].Cell * CloudCell.X, 0, CloudCell.X, CloudCell.Y);
            DrawArt(spriteBatch, _clouds, cell, new Vector2(_cloudX[i], Clouds[i].Y), SkyDepth);
        }
        // The two islands bob out of sync so they don't look attached.
        DrawArt(spriteBatch, _island, _island.Bounds, IslandAt + new Vector2(0f, Bob(0f)), FarDepth);
        DrawArt(spriteBatch, _waterfall, Frame(WaterfallFrame, WaterfallFrames, WaterfallFrameTime, 0),
            WaterfallAt + new Vector2(0f, Bob(0.4f)), FarDepth);
        DrawLayer(spriteBatch, _city, CityDepth);
        DrawArt(spriteBatch, _spire, Frame(SpireFrame, SpireFrames, SpireFrameTime, 0), SpireAt, CityDepth);
        DrawLayer(spriteBatch, _foreground, NearDepth);
        for (int i = 0; i < BannersAt.Length; i++)
            DrawArt(spriteBatch, _banner, Frame(BannerFrame, BannerFrames, BannerFrameTime, i * BannerFrames / 2), BannersAt[i], NearDepth);
        spriteBatch.End();

        // 2. Twinkling stars, additive and soft, over the open sky.
        spriteBatch.Begin(SpriteSortMode.Deferred, Blends.PremultipliedAdditive, SamplerState.LinearClamp);
        for (int i = 0; i < Stars; i++)
        {
            float twinkle = 0.5f + 0.5f * MathF.Sin(_clock * TwinkleRate + _starPhases[i]);
            Vector2 at = ToScreen(_stars[i], SkyDepth);
            spriteBatch.Draw(_mote, at, null, StarColor * (twinkle * twinkle * twinkle), 0f,
                new Vector2(_mote.Width / 2f), StarScale * (0.5f + 0.5f * twinkle), SpriteEffects.None, 0f);
        }
        spriteBatch.End();

        // 3. Petals in front of everything, light motes over that.
        _petals.Draw(spriteBatch, Matrix.Identity);
        _sparkles.Draw(spriteBatch, Matrix.Identity);

        ScreenManager.FadeBackBufferToBlack(TransitionPosition);
    }

    /// <summary>An island's current bob offset.</summary>
    /// <param name="phase">Starting point in the bob, 0 to 1.</param>
    private float Bob(float phase) => MathF.Sin((_clock / BobSeconds + phase) * MathHelper.TwoPi) * BobReach;

    /// <summary>Draws a full canvas layer, swayed by its share.</summary>
    private void DrawLayer(SpriteBatch spriteBatch, Texture2D layer, float depth) =>
        DrawArt(spriteBatch, layer, new Rectangle(0, 0, CanvasWidth, CanvasHeight), Vector2.Zero, depth);

    /// <summary>Draws part of an image with its top-left at a canvas point, swayed by its layer's share.</summary>
    private void DrawArt(SpriteBatch spriteBatch, Texture2D texture, Rectangle source, Vector2 canvas, float depth)
    {
        Vector2 at = ToScreen(canvas, depth);
        spriteBatch.Draw(texture, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), source, Color.White,
            0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
    }

    /// <summary>Screen position of a canvas point right now, for a layer that takes `depth` of the sway.</summary>
    /// <remarks>The canvas center is the window center, and the top HiddenTop rows are off screen.</remarks>
    private Vector2 ToScreen(Vector2 canvas, float depth)
    {
        float sway = MathF.Sin(_clock / SwaySeconds * MathHelper.TwoPi) * SwayReach * depth;
        float left = (LegendQuestGame.ScreenWidth / Scale - CanvasWidth) / 2f + sway;
        return new Vector2((canvas.X + left) * Scale, (canvas.Y - HiddenTop) * Scale);
    }

    /// <summary>A canvas area on screen right now, for spawning particles in.</summary>
    private Rectangle OnScreen(Rectangle canvas, float depth)
    {
        Vector2 at = ToScreen(canvas.Location.ToVector2(), depth);
        return new Rectangle((int)at.X, (int)at.Y, (int)(canvas.Width * Scale), (int)(canvas.Height * Scale));
    }

    /// <summary>The current frame of a loop, as a source rectangle.</summary>
    /// <param name="size">Frame size.</param>
    /// <param name="frames">Number of frames in the strip.</param>
    /// <param name="frameTime">Seconds per frame.</param>
    /// <param name="offset">Frame offset from the clock, so two of the same loop aren't in sync.</param>
    private Rectangle Frame(Point size, int frames, float frameTime, int offset)
    {
        int frame = ((int)(_clock / frameTime) + offset) % frames;
        return new Rectangle(frame * size.X, 0, size.X, size.Y);
    }
}
