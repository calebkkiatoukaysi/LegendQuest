using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// A torch flame and its flickering light. The flame comes from a sheet made by
/// tools/rooms/paint_life.py (Rooms/Life/flame, or Rooms/Life/candle for small ones), and the light
/// is the glow texture drawn additively on top.
/// </summary>
/// <remarks>
/// The steady pool of light is baked into the background. This only adds the moving part, which is
/// cheaper than relighting every frame. The flicker is three sine waves at speeds that never line
/// up, so it doesn't look looped, and each torch gets different phases (seeded from its position)
/// so two torches never flicker in sync.
/// </remarks>
public class TorchSprite
{
    /// <summary>Flame frame width in art pixels, and frame count. A sheet can use any texels per art pixel (frame width is Width / Frames). Must match FLAME in tools/rooms/paint_life.py.</summary>
    private const int FrameWidth = 12;
    private const int Frames = 6;

    /// <summary>Seconds per flame frame.</summary>
    private const float FrameTime = 0.09f;

    /// <summary>Height of the flame tip above its base, in art pixels. The light is centered halfway up.</summary>
    private const float TipHeight = 13f;

    /// <summary>The three flicker waves: speed (radians per second) and how much each changes the brightness.</summary>
    private static readonly (float Speed, float Depth)[] FlickerWaves = { (7.3f, 0.08f), (13.1f, 0.05f), (23.7f, 0.04f) };

    /// <summary>Light brightness with all three waves at zero.</summary>
    private const float FlickerBase = 0.85f;

    private readonly float[] _phases = new float[FlickerWaves.Length];
    private readonly float _frameOffset;

    private readonly string _sheet;
    private Texture2D _flame;
    private Texture2D _glow;
    private float _clock;

    /// <summary>Light brightness this frame, about 0.7 to 1.</summary>
    private float _flicker = FlickerBase;

    /// <summary>Bottom center of the flame, where it sits in its holder.</summary>
    public Vector2 Position { get; }

    /// <summary>Flame scale: 1 is FrameWidth art pixels across.</summary>
    public float Scale { get; }

    /// <summary>Creates a torch.</summary>
    /// <param name="position">Bottom center of the flame.</param>
    /// <param name="scale">Flame scale: 1 is FrameWidth art pixels across.</param>
    /// <param name="sheet">Content name of the flame sheet: a torch, or a smaller candle.</param>
    public TorchSprite(Vector2 position, float scale, string sheet = "Rooms/Life/flame")
    {
        Position = position;
        Scale = scale;
        _sheet = sheet;

        // Seeded from the position so each torch flickers differently, but the same way every time.
        var random = new Random((int)(position.X * 31f + position.Y * 17f));
        for (int i = 0; i < _phases.Length; i++) _phases[i] = (float)random.NextDouble() * MathHelper.TwoPi;
        _frameOffset = (float)random.NextDouble() * Frames * FrameTime;
    }

    /// <summary>Loads the flame sheet and the glow.</summary>
    public void LoadContent(ContentManager content)
    {
        _flame = content.Load<Texture2D>(_sheet);
        _glow = content.Load<Texture2D>("glow");
    }

    /// <summary>Advances the flame animation and flicker.</summary>
    public void Update(GameTime gameTime)
    {
        _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;

        _flicker = FlickerBase;
        for (int i = 0; i < FlickerWaves.Length; i++)
            _flicker += FlickerWaves[i].Depth * MathF.Sin(_clock * FlickerWaves[i].Speed + _phases[i]);
    }

    /// <summary>Draws the flame. Use the point-sampled batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="layerDepth">Sort depth.</param>
    public void Draw(SpriteBatch spriteBatch, float layerDepth)
    {
        int frame = (int)((_clock + _frameOffset) / FrameTime) % Frames;
        int width = _flame.Width / Frames, height = _flame.Height;
        var source = new Rectangle(frame * width, 0, width, height);
        var origin = new Vector2(width / 2, height);

        spriteBatch.Draw(_flame, Position, source, Color.White, 0f, origin, Scale * FrameWidth / width, SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws the flickering light around the flame. Use an additive, linear-sampled batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="radius">Light radius, in the same units as Position.</param>
    /// <param name="color">Light color at full strength (premultiplied, so scale it down to dim it).</param>
    public void DrawGlow(SpriteBatch spriteBatch, float radius, Color color)
    {
        Vector2 centre = Position - new Vector2(0f, TipHeight * Scale / 2f);
        var area = new Rectangle((int)(centre.X - radius), (int)(centre.Y - radius), (int)(radius * 2f), (int)(radius * 2f));
        spriteBatch.Draw(_glow, area, color * _flicker);
    }
}
