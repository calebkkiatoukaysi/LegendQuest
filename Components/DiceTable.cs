using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// 3D dice for a skill check. They float and spin slowly until thrown, then tumble, bounce and
/// roll to a stop showing the number the rules already rolled.
/// </summary>
/// <remarks>
/// The camera looks straight down from high up, so perspective is mild, and at height 0 one unit
/// is one canvas pixel. A die closer to the camera looks bigger, and its shadow (a glow in deep plum)
/// moves down-right away from a light at the top left, spreading and fading.
/// Dice are rendered to their own target at 2x with a depth buffer, then scaled down with smoothing
/// for clean edges, with an ink outline to match the art.
/// The landing is worked out backwards: the final rotation puts the rolled number on top
/// (DieModel.FaceUp), and the tumble is a spin around a horizontal axis that slows to zero there.
/// The idle rotation blends into the tumble at the start so there's no jump.
/// Nothing is random: the tumble comes from the die index and the rolled value.
/// </remarks>
public sealed class DiceTable : IDisposable
{
    /// <summary>One die: its resting spot on the canvas, the number it shows, and whether it's the one that counts.</summary>
    public readonly record struct Die(Vector2 Home, int Value, bool Kept);

    /// <summary>Die size, center to corner, in canvas pixels.</summary>
    public const float Radius = 76f;

    /// <summary>Supersampling factor for the dice render target.</summary>
    private const int Supersample = 2;

    /// <summary>Camera height and near/far planes, in canvas pixels.</summary>
    private const float CameraHeight = 900f;
    private const float NearPlane = 100f;
    private const float FarPlane = 2000f;

    /// <summary>Idle float before the throw: hover height, bob size and speed, spin axis, spin speed, and tilt.</summary>
    private const float Hover = 14f;
    private const float Bob = 4f;
    private const float BobSpeed = 2.2f;
    private static readonly Vector3 IdleAxis = Vector3.Normalize(new Vector3(0.35f, 1f, 0.25f));
    private const float IdleTurn = 0.7f;
    private const float IdleLean = 0.4f;

    /// <summary>Bounce durations in seconds (the first is the throw), and gravity in canvas pixels per second squared.</summary>
    private static readonly float[] Hops = { 0.26f, 0.15f, 0.11f, 0.08f, 0.06f, 0.045f };
    private const float Gravity = 9000f;

    /// <summary>Number of turns in a throw, how fast the spin dies out, how far it drifts, and how much of the throw the idle rotation takes to blend out.</summary>
    private const float Turns = 1.5f;
    private const float SpinFade = 2f;
    private const float Wander = 36f;
    private const float Settle = 0.6f;

    /// <summary>Small twist on landing (either way), in radians, so two dice don't look identical.</summary>
    private const float LandingTwist = 0.1f;

    /// <summary>After landing: opacity of the die that doesn't count, and the pass/fail flash strength and duration.</summary>
    private const float DroppedAlpha = 0.4f;
    private const float FlashStrength = 0.3f;
    private const float FlashSeconds = 0.5f;

    /// <summary>Shadow settings: size at rest (relative to the die), darkness, offset from the light, and per pixel of height how far it shifts, spreads and fades.</summary>
    private static readonly Vector2 ShadowSize = new(2.2f, 1.8f);
    private const float ShadowDarkness = 0.6f;
    private static readonly Vector2 ShadowOffset = new(6f, 10f);
    private static readonly Vector2 ShadowLean = new(0.35f, 0.5f);
    private const float ShadowSpread = 1f / 250f;
    private const float ShadowFade = 1f / 90f;

    /// <summary>Outline width around the dice, in canvas pixels.</summary>
    private const float Outline = 1.5f;

    private static readonly Vector2[] OutlineSteps =
    {
        new(-1f, 0f), new(1f, 0f), new(0f, -1f), new(0f, 1f),
        new(-0.7f, -0.7f), new(0.7f, -0.7f), new(-0.7f, 0.7f), new(0.7f, 0.7f),
    };

    private readonly Rectangle _area;
    private readonly float _seconds;
    private readonly Die[] _dice;
    private readonly Vector3 _flash;
    private readonly DieModel _model = new();
    private readonly Matrix _view;
    private readonly Matrix _projection;

    private readonly Vector3[] _axes;
    private readonly float[] _spins;
    private readonly Vector2[] _wander;
    private readonly float[] _rhythm;
    private readonly Matrix[] _landing;
    private readonly Quaternion[] _unwind;
    private readonly float[] _startLift;

    private RenderTarget2D _target;
    private Texture2D _glow;
    private float _clock;
    private float _thrown = -1f;

    /// <summary>Sets up the dice.</summary>
    /// <param name="area">Canvas area the dice stay inside, including the throw.</param>
    /// <param name="seconds">Throw duration, from the key press to rest.</param>
    /// <param name="dice">One die, or two with advantage.</param>
    /// <param name="flash">Flash color for the die that counts (pass or fail).</param>
    public DiceTable(Rectangle area, float seconds, IReadOnlyList<Die> dice, Color flash)
    {
        _area = area;
        _seconds = seconds;
        _dice = new Die[dice.Count];
        for (int i = 0; i < dice.Count; i++) _dice[i] = dice[i];
        _flash = flash.ToVector3() * FlashStrength;

        _view = Matrix.CreateLookAt(new Vector3(0f, 0f, CameraHeight), Vector3.Zero, Vector3.Up);
        float near = NearPlane / CameraHeight;
        _projection = Matrix.CreatePerspectiveOffCenter(-area.Width / 2f * near, area.Width / 2f * near,
            -area.Height / 2f * near, area.Height / 2f * near, NearPlane, FarPlane);

        int count = _dice.Length;
        _axes = new Vector3[count];
        _spins = new float[count];
        _wander = new Vector2[count];
        _rhythm = new float[count];
        _landing = new Matrix[count];
        _unwind = new Quaternion[count];
        _startLift = new float[count];
        for (int i = 0; i < count; i++)
        {
            // A horizontal axis (tilted a little), different for each die and each number.
            float way = 0.9f + i * 2.4f + _dice[i].Value * 0.37f;
            _axes[i] = Vector3.Normalize(new Vector3(MathF.Cos(way), MathF.Sin(way), 0.25f));
            _spins[i] = (Turns + i * 0.15f) * MathHelper.TwoPi;

            // Rolling around that axis moves it this way on the panel (canvas y is flipped).
            Vector3 rolls = Vector3.Cross(Vector3.UnitZ, _axes[i]);
            _wander[i] = Vector2.Normalize(new Vector2(rolls.X, -rolls.Y)) * Wander;
            _rhythm[i] = 1f - i * 0.1f;
        }
    }

    /// <summary>Whether the throw is over and the dice are at rest.</summary>
    public bool Landed => _thrown >= _seconds;

    /// <summary>Seconds since the throw, or less than 0 if not thrown yet.</summary>
    public float Thrown => _thrown;

    /// <summary>Builds the die model and creates the render target.</summary>
    /// <param name="content">Source of the shadow glow and the number font.</param>
    /// <param name="device">The graphics device.</param>
    public void LoadContent(ContentManager content, GraphicsDevice device)
    {
        _glow = content.Load<Texture2D>("glow");
        _model.Load(device, content.Load<SpriteFont>("spectral-number"));
        _target = new RenderTarget2D(device, _area.Width * Supersample, _area.Height * Supersample, false,
            SurfaceFormat.Color, DepthFormat.Depth24);

        for (int i = 0; i < _dice.Length; i++)
            _landing[i] = _model.FaceUp(_dice[i].Value) * Matrix.CreateRotationZ(i % 2 == 0 ? -LandingTwist : LandingTwist);
    }

    /// <summary>Throws the dice. Does nothing if already thrown.</summary>
    public void Throw()
    {
        if (_thrown >= 0f) return;

        for (int i = 0; i < _dice.Length; i++)
        {
            // The rotation to undo so the tumble starts from the idle rotation.
            Matrix tumble = _landing[i] * Matrix.CreateFromAxisAngle(_axes[i], _spins[i]);
            _unwind[i] = Quaternion.CreateFromRotationMatrix(Floating(i) * Matrix.Transpose(tumble));
            _startLift[i] = FloatingLift(i);
        }
        _thrown = 0f;
    }

    /// <summary>Advances the timers.</summary>
    /// <param name="seconds">Frame time, in seconds.</param>
    public void Update(float seconds)
    {
        _clock += seconds;
        if (_thrown >= 0f) _thrown += seconds;
    }

    /// <summary>Renders the dice in 3D to their target. Call outside a sprite batch, before drawing the canvas. Restores the canvas target after.</summary>
    public void Render(GraphicsDevice device)
    {
        RenderTargetBinding[] canvas = device.GetRenderTargets();
        device.SetRenderTarget(_target);
        device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
        device.BlendState = BlendState.AlphaBlend;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullCounterClockwise;
        device.SamplerStates[0] = SamplerState.LinearClamp;

        for (int i = 0; i < _dice.Length; i++)
        {
            (Vector2 at, float lift, Matrix turn) = Pose(i);
            var middle = new Vector3(at.X - _area.Center.X, _area.Center.Y - at.Y, DieModel.FaceDistance * Radius + lift);
            Matrix world = Matrix.CreateScale(Radius) * turn * Matrix.CreateTranslation(middle);

            bool dropped = Landed && !_dice[i].Kept;
            Vector3 glow = Landed && _dice[i].Kept ? _flash * MathF.Max(0f, 1f - (_thrown - _seconds) / FlashSeconds) : Vector3.Zero;
            _model.Draw(world, _view, _projection, dropped ? DroppedAlpha : 1f, glow);
        }

        device.SetRenderTargets(canvas);
    }

    /// <summary>Draws the shadows, outline and dice onto the canvas. Use a linear-sampled sprite batch.</summary>
    /// <param name="spriteBatch">The batch, already begun.</param>
    /// <param name="alpha">Screen fade.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        var glowMiddle = new Vector2(_glow.Width / 2f, _glow.Height / 2f);
        for (int i = 0; i < _dice.Length; i++)
        {
            (Vector2 at, float lift, _) = Pose(i);
            float dark = ShadowDarkness / (1f + lift * ShadowFade) * (Landed && !_dice[i].Kept ? DroppedAlpha : 1f);
            Vector2 size = ShadowSize * Radius * (1f + lift * ShadowSpread);
            spriteBatch.Draw(_glow, at + ShadowOffset + ShadowLean * lift, null, Palette.Shade * (dark * alpha), 0f, glowMiddle,
                size / new Vector2(_glow.Width, _glow.Height), SpriteEffects.None, 0f);
        }

        var corner = new Vector2(_area.X, _area.Y);
        const float shrink = 1f / Supersample;
        foreach (Vector2 step in OutlineSteps)
            spriteBatch.Draw(_target, corner + step * Outline, null, Palette.Ink * alpha, 0f, Vector2.Zero, shrink, SpriteEffects.None, 0f);
        spriteBatch.Draw(_target, corner, null, Color.White * alpha, 0f, Vector2.Zero, shrink, SpriteEffects.None, 0f);
    }

    /// <summary>Disposes the die model and the render target.</summary>
    public void Dispose()
    {
        _model.Dispose();
        _target?.Dispose();
    }

    /// <summary>A die's canvas position, height above rest, and rotation.</summary>
    private (Vector2 At, float Lift, Matrix Turn) Pose(int i)
    {
        if (_thrown < 0f) return (_dice[i].Home, FloatingLift(i), Floating(i));

        float u = MathHelper.Clamp(_thrown / _seconds, 0f, 1f);
        Matrix spin = Matrix.CreateFromAxisAngle(_axes[i], _spins[i] * MathF.Pow(1f - u, SpinFade));
        float settled = MathHelper.SmoothStep(0f, 1f, MathF.Min(1f, u / Settle));
        Matrix unwind = Matrix.CreateFromQuaternion(Quaternion.Slerp(_unwind[i], Quaternion.Identity, settled));

        Vector2 at = _dice[i].Home + _wander[i] * (MathF.Sin(MathF.PI * u) * (1f - u));
        return (at, Hop(_thrown / _rhythm[i], _startLift[i]), unwind * _landing[i] * spin);
    }

    /// <summary>A die's height above rest during the bounces: up from its float height, down, then smaller bounces.</summary>
    /// <param name="time">Seconds into the throw.</param>
    /// <param name="start">Float height when it was thrown.</param>
    private static float Hop(float time, float start)
    {
        foreach (float hop in Hops)
        {
            if (time < hop)
            {
                float up = (Gravity * hop * hop / 2f - start) / hop;
                return MathF.Max(0f, start + up * time - Gravity * time * time / 2f);
            }
            time -= hop;
            start = 0f;
        }
        return 0f;
    }

    /// <summary>Idle rotation: 20 facing up, tilted back, turning slowly.</summary>
    private Matrix Floating(int i) =>
        _model.FaceUp(20) * Matrix.CreateRotationX(-IdleLean) * Matrix.CreateFromAxisAngle(IdleAxis, IdleTurn * _clock + i * 1.7f);

    /// <summary>Idle float height, bobbing.</summary>
    private float FloatingLift(int i) => Hover + Bob * MathF.Sin(BobSpeed * _clock + i * 1.3f);
}
