using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// One prop on the map: its image, position, and the floor under it that can't be walked through.
/// </summary>
/// <remarks>
/// The Black Box's LobbyProp, but reading its setup from a PropDefinition instead of code. Uses the
/// painted image, Content/Props/Painted/(id).png, if tools/rooms/paint_props.py has made one: same
/// frames, each PaintedTexels times the old image's size, drawn that many times smaller, so it's one
/// texel per screen pixel in a room and stands exactly where the old one did. Otherwise, or if the
/// painted one is a grey stand-in and the old one is ChatGPT's art, it uses the old image, one texel
/// per world pixel. A prop is part of the room's painting, so in a room with people bigger
/// (RoomDefinition.People) its picture, footprint and light are that much smaller in world pixels,
/// and it looks just as big next to the painting as in a street.
/// </remarks>
public class PropSprite
{
    /// <summary>Texels per painting unit in a painted prop image: a street's 4 screen pixels per world pixel.</summary>
    public const int PaintedTexels = 4;

    private Texture2D _texture;

    /// <summary>Texels per painting unit in the loaded image: PaintedTexels, or 1 for an old one.</summary>
    private int _texels = 1;

    /// <summary>The room's people: painting units per world pixel.</summary>
    private readonly float _people;

    /// <summary>The prop's definition.</summary>
    public PropDefinition Definition { get; }

    /// <summary>Middle of its bottom edge, in world pixels.</summary>
    public Vector2 Foot { get; }

    /// <summary>When it's on the map.</summary>
    public MapPresence Presence { get; }

    /// <summary>Floor it blocks: none for walk-through props, one box for most, and two for an arch (one each side of the gap).</summary>
    public IReadOnlyList<BoundingRectangle> Footprints { get; }

    /// <summary>Offset from its foot, in world pixels. Only the arrival moves props: the ship sailing in, with its near rail and gangplank.</summary>
    public Vector2 Offset { get; set; }

    /// <summary>Which frame to draw: 0 is closed (or up, or asleep), 1 is open. The ship and gangplank have more, which the arrival steps through.</summary>
    public int Frame { get; set; }

    /// <summary>Size of one frame in world (art) pixels. Only known after loading.</summary>
    public Vector2 Size => new Vector2(_texture.Width / Definition.Frames / _texels, _texture.Height / _texels) / _people;

    /// <summary>The fill grey tools/placeholders.py uses for its stand-ins.</summary>
    private static readonly Color PlaceholderFill = new(200, 196, 190);

    /// <summary>Which images are placeholders, by content name. By name, not texture, since each zone loads its own copy and reading one back off the graphics card stalled every zone's first room.</summary>
    private static readonly Dictionary<string, bool> Placeholders = new(StringComparer.Ordinal);

    /// <summary>
    /// Whether its own image is a grey stand-in: the painted one (Props/Painted), or the old one if it
    /// has no painted one. It may still draw ChatGPT's old picture. A room's painting stands in for most
    /// of these.
    /// </summary>
    public bool Unpainted { get; private set; }

    /// <summary>
    /// Whether an image is one of tools/placeholders.py's grey stand-ins (waiting for ChatGPT art)
    /// instead of real art: most of its painted pixels are the placeholder grey.
    /// </summary>
    /// <param name="name">The image's content name.</param>
    /// <param name="texture">The image, loaded.</param>
    private static bool IsPlaceholder(string name, Texture2D texture)
    {
        if (Placeholders.TryGetValue(name, out bool known)) return known;
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        int painted = 0, grey = 0;
        foreach (Color c in pixels)
        {
            if (c.A < 128) continue;
            painted++;
            if (c.R == PlaceholderFill.R && c.G == PlaceholderFill.G && c.B == PlaceholderFill.B) grey++;
        }
        bool placeholder = painted > 0 && grey * 4 >= painted;
        Placeholders[name] = placeholder;
        return placeholder;
    }

    /// <summary>Places a prop where the map says.</summary>
    /// <param name="placed">The prop and its foot, from the map.</param>
    /// <param name="people">The room's RoomDefinition.People. The prop is drawn and stands this many times smaller in world pixels.</param>
    public PropSprite(MapProp placed, float people)
    {
        Definition = placed.Prop;
        Foot = placed.Foot;
        Presence = placed.Presence;
        _people = people;

        Vector2 size = Definition.Footprint.ToVector2() / people;
        float gap = Definition.Gap / people;
        float left = Foot.X - size.X / 2f, top = Foot.Y - size.Y;
        var footprints = new List<BoundingRectangle>();

        if (size != Vector2.Zero && Definition.Gap == 0)
        {
            footprints.Add(new BoundingRectangle(left, top, size.X, size.Y));
        }
        else if (size != Vector2.Zero)
        {
            // An arch: one box each side of the gap.
            float side = (size.X - gap) / 2f;
            footprints.Add(new BoundingRectangle(left, top, side, size.Y));
            footprints.Add(new BoundingRectangle(Foot.X + gap / 2f, top, side, size.Y));
        }

        Footprints = footprints;
    }

    /// <summary>Loads the image: the painted one if it exists, otherwise the old one. A grey painted one gives way to an old one that's real art.</summary>
    /// <remarks>Throws if the image doesn't split evenly into its frames, which means the painter and PropCatalog don't match.</remarks>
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
        Unpainted = IsPlaceholder(_texels == PaintedTexels ? painted : Definition.Texture, _texture);

        // ChatGPT's old picture beats a grey painted stand-in.
        if (Unpainted && _texels == PaintedTexels)
        {
            var old = content.Load<Texture2D>(Definition.Texture);
            if (!IsPlaceholder(Definition.Texture, old))
            {
                _texture = old;
                _texels = 1;
            }
        }
        if (_texture.Width % (Definition.Frames * _texels) != 0 || _texture.Height % _texels != 0)
            throw new InvalidOperationException($"{(_texels == 1 ? Definition.Texture : painted)}.png is {_texture.Width} x {_texture.Height}, which doesn't split into {Definition.Frames} pictures of whole world pixels. Run tools/rooms/paint_props.py.");
    }

    /// <summary>Content name of a prop's painted image: Props/(id) becomes Props/Painted/(id).</summary>
    /// <param name="texture">The prop's original image content name.</param>
    public static string PaintedTexture(string texture) =>
        texture.StartsWith("Props/", StringComparison.Ordinal) ? "Props/Painted/" + texture["Props/".Length..] : texture;

    /// <summary>Sort depth on its map: behind everyone if on a wall, under everyone if on the ground, otherwise by how far down the map its foot is.</summary>
    /// <param name="mapHeight">Map height in world pixels.</param>
    public float Layer(float mapHeight) => Definition.Placement switch
    {
        PropPlacement.Wall => Layers.WorldWall,
        PropPlacement.Ground => Layers.GroundProp,
        _ => Layers.OnFloor(Foot.Y + Offset.Y - Definition.SortRise / _people, mapHeight),
    };

    /// <summary>Draws the prop standing on its foot, snapped to a whole painting unit so it sits on the painting's grid.</summary>
    /// <param name="spriteBatch">The SpriteBatch, in world space. Point-sampled.</param>
    /// <param name="layerDepth">Sort depth.</param>
    /// <param name="tint">Color multiplier: white on the map, the paper color on the map screen.</param>
    public void Draw(SpriteBatch spriteBatch, float layerDepth, Color tint)
    {
        int width = _texture.Width / Definition.Frames, height = _texture.Height;
        var source = new Rectangle(Frame * width, 0, width, height);
        var origin = new Vector2(width / _texels / 2 * _texels, height);
        Vector2 at = (Foot + Offset) * _people;
        spriteBatch.Draw(_texture, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)) / _people, source, tint,
            0f, origin, 1f / (_texels * _people), SpriteEffects.None, layerDepth);
    }
}
