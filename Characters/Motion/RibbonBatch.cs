using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters.Motion;

/// <summary>
/// Additive strips of light drawn as triangles: weapon trails, bolt streaks, beams. Call Begin with
/// the camera matrix, add quads and strips in world pixels, then End.
/// </summary>
/// <remarks>
/// SpriteBatch only draws rectangles and a trail needs to bend, so this uses DrawUserPrimitives
/// with a BasicEffect and per-vertex colors. Colors are premultiplied and drawn with
/// Blends.PremultipliedAdditive, so overlapping trails get brighter like the sparks do. Everything
/// between Begin and End is one draw call. For things that should also darken, like a ground marker
/// on a bright floor, pass BlendState.AlphaBlend to Begin (colors still premultiplied).
/// </remarks>
public sealed class RibbonBatch : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private VertexPositionColor[] _vertices = new VertexPositionColor[1536];
    private int _count;
    private bool _begun;
    private BlendState _blend;

    /// <summary>Creates a batch for a device.</summary>
    public RibbonBatch(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { VertexColorEnabled = true, TextureEnabled = false, LightingEnabled = false };
    }

    /// <summary>Starts collecting, in world pixels.</summary>
    /// <param name="world">Matrix from world pixels to the screen (the camera's, including shake).</param>
    /// <param name="blend">Blend state. Defaults to Blends.PremultipliedAdditive.</param>
    public void Begin(Matrix world, BlendState blend = null)
    {
        _blend = blend ?? Blends.PremultipliedAdditive;
        Viewport view = _device.Viewport;
        _effect.World = world;
        _effect.View = Matrix.Identity;
        _effect.Projection = Matrix.CreateOrthographicOffCenter(0f, view.Width, view.Height, 0f, 0f, 1f);
        _count = 0;
        _begun = true;
    }

    /// <summary>Adds a quad: a to b on one edge, d to c on the other, with a premultiplied color per corner.</summary>
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        if (!_begun) return;
        Room(6);
        Put(a, ca); Put(b, cb); Put(c, cc);
        Put(a, ca); Put(c, cc); Put(d, cd);
    }

    /// <summary>Adds a triangle with a premultiplied color per corner.</summary>
    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        if (!_begun) return;
        Room(3);
        Put(a, ca); Put(b, cb); Put(c, cc);
    }

    /// <summary>Adds a straight band between two points, bright in the middle and fading out at the edges.</summary>
    /// <param name="from">Start, in world pixels.</param>
    /// <param name="to">End.</param>
    /// <param name="width">Width, in world pixels.</param>
    /// <param name="start">Color at the start (premultiplied).</param>
    /// <param name="end">Color at the end.</param>
    public void Band(Vector2 from, Vector2 to, float width, Color start, Color end)
    {
        Vector2 along = to - from;
        if (along.LengthSquared() < 1e-6f) return;
        Vector2 across = Vector2.Normalize(new Vector2(-along.Y, along.X)) * (width / 2f);
        Quad(from + across, to + across, to, from, Color.Transparent, Color.Transparent, end, start);
        Quad(from, to, to - across, from - across, start, end, Color.Transparent, Color.Transparent);
    }

    /// <summary>Adds a disc as a triangle fan, bright in the middle and fading to the rim, or a ring if it has a hole.</summary>
    /// <param name="centre">Center, in world pixels.</param>
    /// <param name="radii">Horizontal and vertical radius (floor rings are flattened).</param>
    /// <param name="inner">Color at the center or at the hole's edge (premultiplied).</param>
    /// <param name="outer">Color at the rim.</param>
    /// <param name="hole">Hole size, 0 to 1.</param>
    /// <param name="segments">Number of segments.</param>
    /// <param name="from">Start angle in radians, for a partial disc.</param>
    /// <param name="sweep">Sweep angle in radians.</param>
    public void Disc(Vector2 centre, Vector2 radii, Color inner, Color outer, float hole = 0f, int segments = 24, float from = 0f, float sweep = MathHelper.TwoPi)
    {
        for (int i = 0; i < segments; i++)
        {
            float a0 = from + sweep * i / segments, a1 = from + sweep * (i + 1) / segments;
            var d0 = new Vector2(MathF.Cos(a0), MathF.Sin(a0));
            var d1 = new Vector2(MathF.Cos(a1), MathF.Sin(a1));
            Vector2 o0 = centre + d0 * radii, o1 = centre + d1 * radii;
            if (hole <= 0f) Triangle(centre, o0, o1, inner, outer, outer);
            else Quad(centre + d0 * radii * hole, o0, o1, centre + d1 * radii * hole, inner, outer, outer, inner);
        }
    }

    /// <summary>An ellipse with a one-pixel soft edge on both sides of its rim.</summary>
    public void SoftRing(Vector2 centre, Vector2 radii, Color colour, float hole = 0.93f, int segments = 128)
    {
        Vector2 fringe = new(1.25f, 1.25f);
        for (int i = 0; i < segments; i++)
        {
            float a = MathHelper.TwoPi * i / segments, b = MathHelper.TwoPi * (i + 1) / segments;
            var d0 = new Vector2(MathF.Cos(a), MathF.Sin(a));
            var d1 = new Vector2(MathF.Cos(b), MathF.Sin(b));
            Vector2 inner = radii * hole, softInner = Vector2.Max(Vector2.Zero, inner - fringe);
            Quad(centre + d0 * softInner, centre + d0 * inner, centre + d1 * inner, centre + d1 * softInner,
                Color.Transparent, colour, colour, Color.Transparent);
            Quad(centre + d0 * inner, centre + d0 * radii, centre + d1 * radii, centre + d1 * inner,
                colour, colour, colour, colour);
            Quad(centre + d0 * radii, centre + d0 * (radii + fringe), centre + d1 * (radii + fringe), centre + d1 * radii,
                colour, Color.Transparent, Color.Transparent, colour);
        }
    }

    /// <summary>Draws everything collected since Begin.</summary>
    public void End()
    {
        _begun = false;
        if (_count < 3) return;
        _device.BlendState = _blend;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, _count / 3);
        }
        _count = 0;
    }

    /// <summary>Disposes the effect.</summary>
    public void Dispose() => _effect.Dispose();

    private void Room(int more)
    {
        if (_count + more <= _vertices.Length) return;
        Array.Resize(ref _vertices, Math.Max(_vertices.Length * 2, _count + more));
    }

    private void Put(Vector2 p, Color c) => _vertices[_count++] = new VertexPositionColor(new Vector3(p, 0f), c);
}
