using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The d20 as a 3D icosahedron with a number on each face, lit from the top left. DiceTable throws
/// it; this class only handles how it looks and which rotation shows a given number.
/// </summary>
/// <remarks>
/// Only the number font is loaded. The twelve corners are (0, ±1, ±φ), (±1, ±φ, 0) and (±φ, 0, ±1),
/// and a face is any three corners that are all one edge apart. Faces don't share vertices, so each
/// is lit flat like a cut facet. Opposite faces add up to 21 like a real d20: odd numbers on one
/// half, alternating high and low, and evens opposite them.
/// The face textures are painted once at load onto a 5x4 sheet of triangles: ivory with a lighter
/// rim and ink edge, and the number in ink, its top toward the face's first corner. 6 and 9 are
/// underlined so they can't be mixed up.
/// </remarks>
public sealed class DieModel : IDisposable
{
    /// <summary>Distance from the die's center to a face's center, for corners at distance 1. A die resting on a face has its center this high.</summary>
    public const float FaceDistance = 0.7947f;

    /// <summary>The golden ratio, used for the icosahedron's corners.</summary>
    private static readonly float Phi = (1f + MathF.Sqrt(5f)) / 2f;

    /// <summary>Face sheet: cell size in texels, and cells across and down.</summary>
    private const int Cell = 160;
    private const int Columns = 5;
    private const int Rows = 4;

    /// <summary>Triangle margin inside its cell, ink edge width, and lighter rim width, in texels.</summary>
    private const float CellMargin = 4f;
    private const float EdgeWidth = 1.8f;
    private const float RimWidth = 5f;

    /// <summary>Digit height as a fraction of the face height, and the 6/9 underline's gap, thickness and width (fraction of the digit).</summary>
    private const float NumberHeight = 0.33f;
    private const float UnderlineGap = 5f;
    private const float UnderlineThickness = 4f;
    private const float UnderlineWidth = 0.8f;

    /// <summary>Face color and rim color. Edges and numbers are ink.</summary>
    private static readonly Color Ivory = new(244, 236, 222);
    private static readonly Color Rim = new(255, 252, 244);

    /// <summary>Lighting: a warm key light with specular from the top left front, a dim cool fill from the bottom right, and ambient.</summary>
    private static readonly Vector3 LampDirection = Vector3.Normalize(new Vector3(0.55f, -0.6f, -0.58f));
    private static readonly Vector3 LampColour = new(0.7f, 0.66f, 0.6f);
    private static readonly Vector3 ShineColour = new(0.42f, 0.4f, 0.36f);
    private static readonly Vector3 FillDirection = Vector3.Normalize(new Vector3(-0.5f, 0.6f, -0.6f));
    private static readonly Vector3 FillColour = new(0.14f, 0.15f, 0.2f);
    private static readonly Vector3 RoomLight = new(0.45f, 0.43f, 0.46f);
    private const float ShineSharpness = 20f;

    private readonly Matrix[] _faceUp = new Matrix[21];

    private GraphicsDevice _device;
    private VertexBuffer _vertices;
    private Texture2D _faces;
    private BasicEffect _effect;

    /// <summary>Builds the die mesh and paints the faces.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="numbers">Font for the numbers.</param>
    public void Load(GraphicsDevice device, SpriteFont numbers)
    {
        _device = device;
        _faces = PaintFaces(device, numbers);

        Vector3[] corners = Corners();
        List<int[]> faces = Faces(corners);
        int[] numbering = Numbering(corners, faces);

        var vertices = new VertexPositionNormalTexture[faces.Count * 3];
        for (int f = 0; f < faces.Count; f++)
        {
            Vector3 apex = corners[faces[f][0]], second = corners[faces[f][1]], third = corners[faces[f][2]];
            Vector3 middle = (apex + second + third) / 3f;
            Vector3 normal = Vector3.Normalize(middle);
            Vector3 up = Vector3.Normalize(apex - middle);
            Vector3 right = Vector3.Cross(up, normal);
            int number = numbering[f];

            // Rotation that turns this face toward the camera (+Z) with its top up (+Y). The rows are the
            // face's right, up and normal, so the transpose maps them back to the axes.
            _faceUp[number] = Matrix.Transpose(new Matrix(
                right.X, right.Y, right.Z, 0f,
                up.X, up.Y, up.Z, 0f,
                normal.X, normal.Y, normal.Z, 0f,
                0f, 0f, 0f, 1f));

            (Vector2 top, Vector2 left, Vector2 rightCorner) = SheetCorners(number);
            bool secondOnLeft = Vector3.Dot(second - middle, right) < 0f;
            vertices[f * 3] = new VertexPositionNormalTexture(apex, normal, top);
            vertices[f * 3 + 1] = new VertexPositionNormalTexture(second, normal, secondOnLeft ? left : rightCorner);
            vertices[f * 3 + 2] = new VertexPositionNormalTexture(third, normal, secondOnLeft ? rightCorner : left);
        }

        _vertices = new VertexBuffer(device, VertexPositionNormalTexture.VertexDeclaration, vertices.Length, BufferUsage.WriteOnly);
        _vertices.SetData(vertices);

        _effect = new BasicEffect(device)
        {
            TextureEnabled = true,
            Texture = _faces,
            LightingEnabled = true,
            PreferPerPixelLighting = true,
            AmbientLightColor = RoomLight,
            SpecularColor = Vector3.One,
            SpecularPower = ShineSharpness,
        };
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight0.Direction = LampDirection;
        _effect.DirectionalLight0.DiffuseColor = LampColour;
        _effect.DirectionalLight0.SpecularColor = ShineColour;
        _effect.DirectionalLight1.Enabled = true;
        _effect.DirectionalLight1.Direction = FillDirection;
        _effect.DirectionalLight1.DiffuseColor = FillColour;
        _effect.DirectionalLight1.SpecularColor = Vector3.Zero;
        _effect.DirectionalLight2.Enabled = false;
    }

    /// <summary>The rotation that shows a number's face to the camera, right side up.</summary>
    /// <param name="number">1 to 20.</param>
    public Matrix FaceUp(int number) => _faceUp[number];

    /// <summary>Draws the die. The caller sets the render state (depth, culling, blending).</summary>
    /// <param name="world">World matrix. The mesh has corners at distance 1 from its center.</param>
    /// <param name="view">View matrix.</param>
    /// <param name="projection">Projection matrix.</param>
    /// <param name="alpha">Opacity.</param>
    /// <param name="glow">Emissive color added on top of the lighting (black for none).</param>
    public void Draw(Matrix world, Matrix view, Matrix projection, float alpha, Vector3 glow)
    {
        _effect.World = world;
        _effect.View = view;
        _effect.Projection = projection;
        _effect.Alpha = alpha;
        _effect.EmissiveColor = glow;

        _device.SetVertexBuffer(_vertices);
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawPrimitives(PrimitiveType.TriangleList, 0, _vertices.VertexCount / 3);
        }
    }

    /// <summary>Disposes the vertex buffer, face sheet and effect.</summary>
    public void Dispose()
    {
        _vertices?.Dispose();
        _faces?.Dispose();
        _effect?.Dispose();
    }

    /// <summary>The twelve corners, normalized to distance 1.</summary>
    private static Vector3[] Corners()
    {
        var corners = new List<Vector3>();
        foreach (float a in new[] { -1f, 1f })
            foreach (float b in new[] { -Phi, Phi })
            {
                corners.Add(new Vector3(0f, a, b));
                corners.Add(new Vector3(a, b, 0f));
                corners.Add(new Vector3(b, 0f, a));
            }
        return corners.ConvertAll(Vector3.Normalize).ToArray();
    }

    /// <summary>The twenty faces: every three corners one edge apart, wound clockwise from outside (the cull order the GPU uses).</summary>
    private static List<int[]> Faces(Vector3[] corners)
    {
        float edge = float.MaxValue;
        for (int i = 1; i < corners.Length; i++) edge = MathF.Min(edge, Vector3.DistanceSquared(corners[0], corners[i]));
        bool Joined(int i, int j) => Vector3.DistanceSquared(corners[i], corners[j]) < edge * 1.01f;

        var faces = new List<int[]>();
        for (int i = 0; i < corners.Length; i++)
            for (int j = i + 1; j < corners.Length; j++)
                for (int k = j + 1; k < corners.Length; k++)
                {
                    if (!Joined(i, j) || !Joined(j, k) || !Joined(i, k)) continue;
                    Vector3 facing = Vector3.Cross(corners[j] - corners[i], corners[k] - corners[i]);
                    bool outward = Vector3.Dot(facing, corners[i] + corners[j] + corners[k]) > 0f;
                    faces.Add(outward ? new[] { i, k, j } : new[] { i, j, k });
                }
        return faces;
    }

    /// <summary>The number on each face. Faces on one half get odd numbers, alternating high and low, and each opposite face gets 21 minus that.</summary>
    private static int[] Numbering(Vector3[] corners, List<int[]> faces)
    {
        // Any direction not perpendicular to a face splits them 10 and 10.
        Vector3 way = Vector3.Normalize(new Vector3(0.3f, 0.5f, 1f));
        Vector3[] middles = faces.ConvertAll(f => corners[f[0]] + corners[f[1]] + corners[f[2]]).ToArray();
        var half = new List<int>();
        for (int f = 0; f < faces.Count; f++)
            if (Vector3.Dot(middles[f], way) > 0f) half.Add(f);
        half.Sort((a, b) => Vector3.Dot(middles[b], way).CompareTo(Vector3.Dot(middles[a], way)));

        var numbering = new int[faces.Count];
        for (int k = 0; k < half.Count; k++)
        {
            int f = half[k];
            int number = k % 2 == 0 ? k + 1 : 20 - k;
            numbering[f] = number;
            for (int g = 0; g < faces.Count; g++)
                if (Vector3.DistanceSquared(middles[g], -middles[f]) < 1e-4f) numbering[g] = 21 - number;
        }
        return numbering;
    }

    /// <summary>A face triangle within its cell, in texels: top, bottom left, bottom right.</summary>
    private static (Vector2 Top, Vector2 Left, Vector2 Right) CellTriangle()
    {
        float side = Cell - CellMargin * 2f;
        float height = side * MathF.Sqrt(3f) / 2f;
        float top = (Cell - height) / 2f;
        return (new Vector2(Cell / 2f, top), new Vector2(CellMargin, top + height), new Vector2(Cell - CellMargin, top + height));
    }

    /// <summary>Top-left of a number's cell on the sheet, in texels.</summary>
    private static Vector2 CellCorner(int number) => new((number - 1) % Columns * Cell, (number - 1) / Columns * Cell);

    /// <summary>A number's triangle on the sheet, in texture coordinates.</summary>
    private static (Vector2 Top, Vector2 Left, Vector2 Right) SheetCorners(int number)
    {
        var size = new Vector2(Cell * Columns, Cell * Rows);
        Vector2 corner = CellCorner(number);
        (Vector2 top, Vector2 left, Vector2 right) = CellTriangle();
        return ((corner + top) / size, (corner + left) / size, (corner + right) / size);
    }

    /// <summary>Paints the face sheet: each triangle in ivory with rim and edge, then the numbers in ink.</summary>
    private static Texture2D PaintFaces(GraphicsDevice device, SpriteFont numbers)
    {
        int width = Cell * Columns, height = Cell * Rows;
        (Vector2 top, Vector2 left, Vector2 right) = CellTriangle();

        // Every cell's blank face is the same, so one is painted and copied to the rest.
        var cell = new Color[Cell * Cell];
        for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                var at = new Vector2(x + 0.5f, y + 0.5f);
                float inside = MathF.Min(InFrom(at, top, left, right), MathF.Min(InFrom(at, left, right, top), InFrom(at, right, top, left)));
                Color face = Color.Lerp(Rim, Ivory, MathHelper.Clamp((inside - EdgeWidth) / RimWidth, 0f, 1f));
                cell[y * Cell + x] = Color.Lerp(Palette.Ink, face, MathHelper.Clamp(inside - EdgeWidth + 0.5f, 0f, 1f));
            }
        var plain = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int column = 0; column < Columns; column++)
                Array.Copy(cell, y % Cell * Cell, plain, y * width + column * Cell, Cell);

        RenderTargetBinding[] was = device.GetRenderTargets();
        using var ground = new Texture2D(device, width, height);
        using var pixel = new Texture2D(device, 1, 1);
        using var sheet = new RenderTarget2D(device, width, height);
        using var batch = new SpriteBatch(device);
        ground.SetData(plain);
        pixel.SetData(new[] { Color.White });

        device.SetRenderTarget(sheet);
        device.Clear(Palette.Ink);
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        batch.Draw(ground, Vector2.Zero, Color.White);
        SpriteFont.Glyph digit = numbers.GetGlyphs()['0'];
        for (int number = 1; number <= 20; number++)
            PaintNumber(batch, numbers, digit, pixel, number);
        batch.End();
        device.SetRenderTargets(was);

        // Copy off the render target so it's a normal texture that can't get cleared.
        var painted = new Color[width * height];
        sheet.GetData(painted);
        var faces = new Texture2D(device, width, height);
        faces.SetData(painted);
        return faces;
    }

    /// <summary>Draws one number centered on its face (height from NumberHeight), underlined if it's 6 or 9.</summary>
    private static void PaintNumber(SpriteBatch batch, SpriteFont numbers, SpriteFont.Glyph digit, Texture2D pixel, int number)
    {
        (Vector2 top, Vector2 left, _) = CellTriangle();
        Vector2 middle = CellCorner(number) + new Vector2(top.X, top.Y + (left.Y - top.Y) * 2f / 3f);
        float scale = NumberHeight * (left.Y - top.Y) / digit.BoundsInTexture.Height;
        float tall = digit.BoundsInTexture.Height * scale;

        string text = number.ToString();
        float wide = numbers.MeasureString(text).X * scale;
        var at = new Vector2(middle.X - wide / 2f, middle.Y - tall / 2f - digit.Cropping.Y * scale);
        batch.DrawString(numbers, text, at, Palette.Ink, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

        if (number is 6 or 9)
        {
            float line = digit.BoundsInTexture.Width * scale * UnderlineWidth;
            batch.Draw(pixel, new Vector2(middle.X - line / 2f, middle.Y + tall / 2f + UnderlineGap), null, Palette.Ink, 0f, Vector2.Zero,
                new Vector2(line, UnderlineThickness), SpriteEffects.None, 0f);
        }
    }

    /// <summary>Distance of a point inside a triangle's edge, toward the third corner. Negative is outside.</summary>
    private static float InFrom(Vector2 point, Vector2 from, Vector2 to, Vector2 third)
    {
        Vector2 along = Vector2.Normalize(to - from);
        var across = new Vector2(-along.Y, along.X);
        if (Vector2.Dot(across, third - from) < 0f) across = -across;
        return Vector2.Dot(across, point - from);
    }
}
