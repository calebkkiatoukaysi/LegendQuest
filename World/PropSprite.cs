using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// One prop on the map: its picture, where it stands, and the floor under it nobody can walk through.
/// </summary>
/// <remarks>
/// The Black Box's LobbyProp, reading what it is from a PropDefinition instead of being told in code.
/// A prop is drawn from its painted picture, Content/Props/Painted/(id).png, if
/// tools/rooms/paint_props.py has painted one: the same frames, each PaintedTexels times the size of
/// the old picture's, drawn that many times smaller, so it's one texel to a screen pixel in a room and
/// stands exactly where the old one did. Otherwise it's the old picture, a texel to a world pixel.
/// </remarks>
public class PropSprite
{
    /// <summary>Texels to a world pixel in a painted prop's picture: a room's 4 screen pixels to a world pixel.</summary>
    public const int PaintedTexels = 4;

    private Texture2D _texture;

    /// <summary>Texels to a world pixel in the picture it's drawn from: PaintedTexels, or 1 for an old one.</summary>
    private int _texels = 1;

    /// <summary>What kind of prop it is.</summary>
    public PropDefinition Definition { get; }

    /// <summary>The middle of its bottom edge, in world pixels.</summary>
    public Vector2 Foot { get; }

    /// <summary>When it's on the map.</summary>
    public MapPresence Presence { get; }

    /// <summary>The floor it takes up: none for things you can walk through, one box for most, and two for an arch, one each side of the way through.</summary>
    public IReadOnlyList<BoundingRectangle> Footprints { get; }

    /// <summary>How far it's been moved off its foot, in world pixels. Only the arrival moves anything: the ship sailing in, and its near rail with the gangplank going with it.</summary>
    public Vector2 Offset { get; set; }

    /// <summary>Which of its pictures to draw: 0 is shut (or up, or asleep), 1 is open. The ship and the gangplank have more, which the arrival steps through.</summary>
    public int Frame { get; set; }

    /// <summary>How big one of its pictures is, in world (art) pixels. Only known once it's loaded.</summary>
    public Point Size => new(_texture.Width / Definition.Frames / _texels, _texture.Height / _texels);

    /// <summary>The fill grey tools/placeholders.py paints its stand-ins with.</summary>
    private static readonly Color PlaceholderFill = new(200, 196, 190);

    /// <summary>Which loaded pictures are placeholders, worked out once each.</summary>
    private static readonly Dictionary<Texture2D, bool> Placeholders = new();

    /// <summary>
    /// Whether the picture is one of tools/placeholders.py's grey stand-ins (waiting for ChatGPT to
    /// paint it), rather than real art: most of what's painted in it is the placeholder's fill grey.
    /// </summary>
    public bool IsPlaceholder
    {
        get
        {
            if (_texture is null) return false;
            if (Placeholders.TryGetValue(_texture, out bool known)) return known;
            var pixels = new Color[_texture.Width * _texture.Height];
            _texture.GetData(pixels);
            int painted = 0, grey = 0;
            foreach (Color c in pixels)
            {
                if (c.A < 128) continue;
                painted++;
                if (c.R == PlaceholderFill.R && c.G == PlaceholderFill.G && c.B == PlaceholderFill.B) grey++;
            }
            bool placeholder = painted > 0 && grey * 4 >= painted;
            Placeholders[_texture] = placeholder;
            return placeholder;
        }
    }

    /// <summary>Puts a prop where the map says.</summary>
    /// <param name="placed">The prop and its foot, from the map.</param>
    public PropSprite(MapProp placed)
    {
        Definition = placed.Prop;
        Foot = placed.Foot;
        Presence = placed.Presence;

        Point size = Definition.Footprint;
        float left = Foot.X - size.X / 2f, top = Foot.Y - size.Y;
        var footprints = new List<BoundingRectangle>();

        if (size != Point.Zero && Definition.Gap == 0)
        {
            footprints.Add(new BoundingRectangle(left, top, size.X, size.Y));
        }
        else if (size != Point.Zero)
        {
            // An arch: a box each side of the way through.
            float side = (size.X - Definition.Gap) / 2f;
            footprints.Add(new BoundingRectangle(left, top, side, size.Y));
            footprints.Add(new BoundingRectangle(Foot.X + Definition.Gap / 2f, top, side, size.Y));
        }

        Footprints = footprints;
    }

    /// <summary>Loads the picture: the painted one if there is one, else the old one.</summary>
    /// <remarks>Throws if the picture doesn't split evenly into its frames. That means the painter and PropCatalog don't match.</remarks>
    /// <param name="content">The content manager to load with.</param>
    public void LoadContent(ContentManager content)
    {
        string painted = PaintedTexture(Definition.Texture);
        try
        {
            _texture = content.Load<Texture2D>(painted);
            _texels = PaintedTexels;
        }
        catch (ContentLoadException)
        {
            _texture = content.Load<Texture2D>(Definition.Texture);
            _texels = 1;
        }
        if (_texture.Width % (Definition.Frames * _texels) != 0 || _texture.Height % _texels != 0)
            throw new InvalidOperationException($"{(_texels == 1 ? Definition.Texture : painted)}.png is {_texture.Width} x {_texture.Height}, which doesn't split into {Definition.Frames} pictures of whole world pixels. Run tools/rooms/paint_props.py.");
    }

    /// <summary>Where a prop's painted picture is: Props/(id) becomes Props/Painted/(id).</summary>
    /// <param name="texture">The prop's own picture, by content name.</param>
    public static string PaintedTexture(string texture) =>
        texture.StartsWith("Props/", StringComparison.Ordinal) ? "Props/Painted/" + texture["Props/".Length..] : texture;

    /// <summary>Where it sorts on its map: behind everyone if it's on a wall, under everyone if it's lying on the ground, otherwise by how far down the map its foot is.</summary>
    /// <param name="mapHeight">How tall the map is, in world pixels.</param>
    public float Layer(float mapHeight) => Definition.Placement switch
    {
        PropPlacement.Wall => Layers.WorldWall,
        PropPlacement.Ground => Layers.GroundProp,
        _ => Layers.OnFloor(Foot.Y + Offset.Y - Definition.SortRise, mapHeight),
    };

    /// <summary>Draws the prop, standing on its foot.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with, in world space. Point-sampled.</param>
    /// <param name="layerDepth">Where it sorts.</param>
    /// <param name="tint">What to multiply it by: white on the map itself, the paper colour on the map screen.</param>
    public void Draw(SpriteBatch spriteBatch, float layerDepth, Color tint)
    {
        int width = _texture.Width / Definition.Frames, height = _texture.Height;
        var source = new Rectangle(Frame * width, 0, width, height);
        var origin = new Vector2(width / _texels / 2 * _texels, height);
        Vector2 at = Foot + Offset;
        spriteBatch.Draw(_texture, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), source, tint,
            0f, origin, 1f / _texels, SpriteEffects.None, layerDepth);
    }
}
