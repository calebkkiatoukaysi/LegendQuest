using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Collisions;

namespace LegendQuest.World;

/// <summary>
/// Draws a room: its painted layers with their scales and parallax, its tile strip, the small
/// moving things in it, and its darkness.
/// </summary>
/// <remarks>
/// <para>
/// The layers are Content/Rooms/(Paint)/sky, far, mid and fore, painted by tools/rooms/paint_all.py
/// (or tools/rooms/generate_room_placeholders.py for rooms without a recipe yet). A layer is always
/// screen height, 900 canvas pixels, at whatever resolution it was painted, so each is drawn at
/// RoomHeight / its height. A painted layer is 900 texels tall, one texel per screen pixel; a
/// placeholder's sky and foreground are 225 tall (4 screen pixels per texel), far 450 (2) and mid
/// 300 (3). A layer wider than the graphics profile's max texture width is split into (layer)-0,
/// (layer)-1 and so on, drawn side by side. A layer with parallax p scrolls p times as far as the
/// room: sky 0.1, far 0.3, mid and tile strip 1, foreground 1.15. A flat room has no sky or far
/// layer and nothing scrolls: an interior, or a room painted as one image, which
/// tools/rooms/cut_room.py turns into a mid layer (opaque down to the floor band, or with its
/// painted floor) plus an optional foreground. Mid-layer buildings stand on the floor band's
/// back edge with doorways on their door boxes, and doors.txt next to the layers says where each
/// doorway is painted (DoorArt). If a non-flat room is missing a painted layer, its scenery lines
/// are drawn from the prop images instead. The tile strip's tiles are placeholders, so it's only
/// drawn in a room without a painted mid layer; every room now paints its own floor.
/// </para>
/// <para>
/// A pixel-art room (tools/rooms/cut_pixel_room.py) is 450 texels tall, two screen pixels per
/// texel, and its layers.txt says "layered" plus each layer's parallax. Each layer is as wide as the
/// room and scrolls around the room's middle instead of its left end, so with the camera centered
/// every layer sits where it was painted and slow layers never run out at either end.
/// </para>
/// <para>
/// Everything here is drawn in painting units, the canvas pixels over RoomScale, with a scale for
/// the room's people in front of the camera's matrix. In a street that's world pixels. In a room with people bigger
/// (RoomDefinition.People, 1.5 indoors) the matrix shrinks it that much into the smaller world and the
/// camera zooms in that much more, so the painting, its lights and life look just as they would at
/// the street scale while everyone standing in the room comes out bigger.
/// </para>
/// <para>
/// To use it in ExploreScreen:
/// </para>
/// <list type="number">
/// <item>On entering a room, <c>new RoomScene(room)</c> and <c>LoadContent(Game.Services, GraphicsDevice)</c>;
/// on leaving, <c>Unload()</c>. It has its own content manager, so a room's images are freed with it.</item>
/// <item>Lock the camera to it: <c>camera.LockTo(scene.Bounds, room.Zoom)</c>.</item>
/// <item>Each frame, <c>Update(gameTime)</c>.</item>
/// <item>To draw, outside any batch: <c>DrawBack</c>, then the world batch (back to front, each prop and
/// walker at <c>Depth(feet)</c>), then <c>DrawFront</c>, then <c>DrawDark</c>, then glows, indicators and
/// screen UI. Each of the three starts and ends its own batches and takes the cue's screen shake
/// (ScreenShake.Transform) so the painting shakes with the people. In a dark room DrawDark resets
/// the canvas alpha after the sky and far layer, so it must come after DrawBack.</item>
/// <item>Footsteps use <c>SurfaceAt(feet)</c>; the indicators outline <c>DoorArt(door)</c> on hover and put
/// the badge over it, while clicks still use the door's own Area.</item>
/// </list>
/// </remarks>
public sealed class RoomScene
{
    /// <summary>Screen pixels per art pixel for each layer drawn from prop images when it isn't painted. A painting unit is RoomScale screen pixels.</summary>
    private const float FarScale = 2f, MidScale = 3f, ForeScale = 4f;

    /// <summary>How far each layer scrolls per world pixel of camera movement, unless the room is flat.</summary>
    private const float SkyParallax = 0.1f, FarParallax = 0.3f, ForeParallax = 1.15f;

    /// <summary>Half the screen width in painting units. Things in scrolling layers are placed relative to this so they line up when the camera is centered on them.</summary>
    private const float HalfView = LegendQuestGame.ScreenWidth / 2f / ZoneCatalog.RoomScale;

    /// <summary>How far above the floor's back edge far-layer props stand, in painting units, when drawn from props.</summary>
    private const float FarGround = 10f;

    /// <summary>How much of a foreground prop sinks below the bottom of the screen, when drawn from props.</summary>
    private const float ForeSink = 0.18f;

    /// <summary>Unpainted sky colors, top to horizon: the title's blue fading to pink.</summary>
    private static readonly Color[] SkyBands =
    {
        new(78, 124, 210), new(112, 158, 230), new(168, 184, 240), new(226, 184, 224), new(252, 214, 206),
    };

    private readonly RoomDefinition _room;

    /// <summary>Painting units to world pixels: shrinks by the room's people. The identity in a street.</summary>
    private readonly Matrix _painting;

    private readonly Tilemap _strip;
    private readonly LifeLoops _life;
    private readonly Dictionary<string, BoundingRectangle> _doorArt = new();

    /// <summary>What each unpainted layer is drawn from: a prop image, its first frame, and its foot position in the layer in painting units.</summary>
    private readonly Dictionary<string, List<(Texture2D Texture, Rectangle Source, Vector2 Foot)>> _pieces = new();

    private ContentManager _content;
    private LightMap _lightMap;
    /// <summary>Each painted layer's pieces, left to right (usually one), or null if not painted.</summary>
    private List<Texture2D> _sky, _far, _mid, _fore;
    private Texture2D _pixel;

    /// <summary>Whether the room has no sky or far layer: an interior, or a street painted as one image. Nothing scrolls.</summary>
    private bool _flat;

    /// <summary>Parallax for the sky, far layer and foreground: the defaults, or what a layered room's layers.txt says.</summary>
    private float _skyParallax = SkyParallax, _farParallax = FarParallax, _foreParallax = ForeParallax;

    /// <summary>Whether scrolling layers scroll around the room's middle (layered rooms, where each is as wide as the room) instead of its left end.</summary>
    private bool _centred;

    /// <summary>Sets up a room to draw. Nothing loads until LoadContent.</summary>
    /// <param name="room">The room.</param>
    public RoomScene(RoomDefinition room)
    {
        _room = room;
        _painting = Matrix.CreateScale(1f / room.People, 1f / room.People, 1f);
        _strip = new Tilemap(room.Tiles, new Point(0, (int)MathF.Round(room.TilesTop * room.People)));
        _life = new LifeLoops(room);
    }

    /// <summary>The room in world pixels. The camera locks to this.</summary>
    public BoundingRectangle Bounds => new(0f, 0f, _room.Width, _room.Height);

    /// <summary>The room's width in painting units.</summary>
    private float PaintedWidth => _room.Width * _room.People;

    /// <summary>Loads the room's layers, tiles, doorways and life loop images, and builds its darkness.</summary>
    /// <param name="services">The game's services, for the room's own content manager.</param>
    /// <param name="device">The device, for textures made in code.</param>
    public void LoadContent(IServiceProvider services, GraphicsDevice device)
    {
        _content = new ContentManager(services, "Content");
        _strip.LoadContent(_content);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });

        (bool declaredFlat, bool foreground) = ReadLayerMode();
        if (_room.Kind == RoomKind.Street && !declaredFlat)
        {
            _sky = Layer("sky");
            _far = Layer("far");
        }
        _flat = declaredFlat || _sky is null && _far is null;
        _mid = Layer("mid");
        _fore = foreground ? Layer("fore") : null;
        if (_far is null && !_flat) ComposePieces("far", _farParallax, FarScale);
        if (_mid is null) ComposePieces("mid", 1f, MidScale);
        // A painted room whose layers.txt says no foreground gets none; the prop trees don't fill in for it.
        if (_fore is null && !_flat && foreground) ComposePieces("fore", Parallax(_foreParallax), ForeScale);

        ReadDoorArt();
        _life.LoadContent(_content);

        if (!_room.Dark) return;
        var painted = new Rectangle(0, 0, (int)MathF.Round(PaintedWidth), (int)ZoneCatalog.RoomHeight);
        _lightMap = new LightMap(painted, _room.Ambient, Lights());
        _lightMap.LoadContent(device);
    }

    /// <summary>Frees everything the room loaded or created.</summary>
    public void Unload()
    {
        _lightMap?.Unload();
        _pixel?.Dispose();
        _content?.Dispose();
    }

    /// <summary>Runs the life loops.</summary>
    public void Update(GameTime gameTime) => _life.Update(gameTime);

    /// <summary>Draws everything behind the people, with no shake: sky and far layer (unless flat), tile strip (only if the mid layer isn't painted), mid layer, and the life behind everyone.</summary>
    /// <param name="gameTime">The frame's timing, for the water ripples.</param>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    /// <param name="tint">The room's light color, multiplied into everything.</param>
    public void DrawBack(GameTime gameTime, SpriteBatch spriteBatch, Camera2D camera, Color tint) =>
        DrawBack(gameTime, spriteBatch, camera, tint, Matrix.Identity);

    /// <summary>Draws everything behind the people: sky and far layer (unless flat), tile strip (only if the mid layer isn't painted), mid layer, and the life behind everyone.</summary>
    /// <param name="gameTime">The frame's timing, for the water ripples.</param>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    /// <param name="tint">The room's light color, multiplied into everything.</param>
    /// <param name="shake">The screen shake after the camera: ScreenShake.Transform.</param>
    public void DrawBack(GameTime gameTime, SpriteBatch spriteBatch, Camera2D camera, Color tint, Matrix shake)
    {
        Matrix world = _painting * camera.Transform * shake;
        if (!_flat)
        {
            // Excluded from the dark: a painted night sky already has its own lighting.
            BlendState blend = _lightMap is null ? BlendState.AlphaBlend : LightMap.OutOfTheDark;
            spriteBatch.Begin(SpriteSortMode.Deferred, blend, SamplerState.PointClamp, transformMatrix: world);
            float skyLeft = LayerLeft(camera, _skyParallax);
            if (_sky is not null) DrawLayer(spriteBatch, _sky, skyLeft, tint);
            else DrawSkyBands(spriteBatch, skyLeft, tint);
            _life.DrawSky(spriteBatch, skyLeft, tint);
            float farLeft = LayerLeft(camera, _farParallax);
            if (_far is not null) DrawLayer(spriteBatch, _far, farLeft, tint);
            else DrawPieces(spriteBatch, "far", farLeft, FarScale, tint);
            spriteBatch.End();
        }

        // The tile strip's tiles are placeholders. A painted room has its own floor, so the strip would
        // only show through gaps in the painting.
        if (_mid is null)
        {
            spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
            _strip.Draw(gameTime, spriteBatch, Painted(camera.View), tint);
            spriteBatch.End();
        }

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        if (_mid is not null) DrawLayer(spriteBatch, _mid, 0f, tint);
        else DrawPieces(spriteBatch, "mid", 0f, MidScale, tint);
        _life.DrawMid(spriteBatch, tint);
        spriteBatch.End();

        _life.DrawBehind(spriteBatch, world);
    }

    /// <summary>Draws what's in front of the people, with no shake: the foreground and the life in front of everyone.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    /// <param name="tint">The room's light color.</param>
    public void DrawFront(SpriteBatch spriteBatch, Camera2D camera, Color tint) => DrawFront(spriteBatch, camera, tint, Matrix.Identity);

    /// <summary>Draws what's in front of the people: the foreground and the life in front of everyone.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    /// <param name="tint">The room's light color.</param>
    /// <param name="shake">The screen shake after the camera: ScreenShake.Transform.</param>
    public void DrawFront(SpriteBatch spriteBatch, Camera2D camera, Color tint, Matrix shake)
    {
        Matrix world = _painting * camera.Transform * shake;
        float left = LayerLeft(camera, Parallax(_foreParallax));
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        if (_fore is not null) DrawLayer(spriteBatch, _fore, left, tint);
        else DrawPieces(spriteBatch, "fore", left, ForeScale, tint);
        spriteBatch.End();

        _life.DrawFront(spriteBatch, world);
    }

    /// <summary>In a dark room, with no shake, draws the darkness over the floor, mid layer, people and foreground (not the sky or far layer), then the candle glow. Does nothing in a lit room.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    public void DrawDark(SpriteBatch spriteBatch, Camera2D camera) => DrawDark(spriteBatch, camera, Matrix.Identity);

    /// <summary>In a dark room, draws the darkness over the floor, mid layer, people and foreground (not the sky or far layer), then the candle glow. Does nothing in a lit room.</summary>
    /// <param name="spriteBatch">The SpriteBatch, not begun.</param>
    /// <param name="camera">The camera, locked to the room.</param>
    /// <param name="shake">The screen shake after the camera: ScreenShake.Transform.</param>
    public void DrawDark(SpriteBatch spriteBatch, Camera2D camera, Matrix shake)
    {
        if (_lightMap is null) return;

        Matrix world = _painting * camera.Transform * shake;
        _lightMap.DrawMasked(spriteBatch, world);
        spriteBatch.Begin(SpriteSortMode.Deferred, Blends.PremultipliedAdditive, SamplerState.LinearClamp, transformMatrix: world);
        _life.DrawLight(spriteBatch);
        spriteBatch.End();
    }

    /// <summary>The ground surface at a point, for footsteps: the tile strip's tile there.</summary>
    /// <param name="feet">The point in world pixels.</param>
    public Surface SurfaceAt(Vector2 feet) => _strip.SurfaceAt(feet * _room.People);

    /// <summary>Layer depth for something with its feet here. Lower on the floor is further in front.</summary>
    /// <param name="feet">Foot position in world pixels.</param>
    public float Depth(Vector2 feet) => Layers.OnFloor(feet.Y, _room.Height);

    /// <summary>Where a door's doorway is painted, in world pixels, for its hover outline and badge. Falls back to its own box if not painted.</summary>
    /// <param name="door">One of the room's doors.</param>
    public BoundingRectangle DoorArt(RoomDoor door) => _doorArt.TryGetValue(door.Id, out BoundingRectangle art) ? art : door.Area;

    /// <summary>A layer's parallax in this room. None in a flat room.</summary>
    private float Parallax(float outdoors) => _flat ? 1f : outdoors;

    /// <summary>Where a layer's left edge goes in painting units for the camera position, snapped to a whole drawn pixel so it doesn't shimmer. Relative to the room's middle in a layered room.</summary>
    private float LayerLeft(Camera2D camera, float parallax)
    {
        float left = camera.Left * _room.People, pixel = camera.Pixel * _room.People;
        float from = _centred ? PaintedWidth / 2f - HalfView : 0f;
        return MathF.Round((1f - parallax) * (left - from) / pixel) * pixel;
    }

    /// <summary>A view of the world in painting units, rounded out to whole units, for the tile strip.</summary>
    private Rectangle Painted(Rectangle view)
    {
        float people = _room.People;
        if (people == 1f) return view;
        int left = (int)MathF.Floor(view.Left * people), top = (int)MathF.Floor(view.Top * people);
        return new Rectangle(left, top, (int)MathF.Ceiling(view.Right * people) - left, (int)MathF.Ceiling(view.Bottom * people) - top);
    }

    /// <summary>Draws a painted layer with its left edge at an x in painting units: each piece at the scale its height gives (the layer is room height), each starting where the last ended.</summary>
    private static void DrawLayer(SpriteBatch spriteBatch, List<Texture2D> pieces, float left, Color tint)
    {
        float x = left;
        foreach (Texture2D piece in pieces)
        {
            float scale = ZoneCatalog.RoomHeight / piece.Height;
            spriteBatch.Draw(piece, new Vector2(x, 0f), null, tint, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            x += piece.Width * scale;
        }
    }

    /// <summary>Loads one painted layer: the single image, or its pieces (name-0, name-1 ...) if it was too wide. Null if not painted.</summary>
    private List<Texture2D> Layer(string name)
    {
        Texture2D whole = TryLoad($"Rooms/{_room.Paint}/{name}");
        if (whole is not null) return new List<Texture2D> { whole };

        var pieces = new List<Texture2D>();
        for (Texture2D piece; (piece = TryLoad($"Rooms/{_room.Paint}/{name}-{pieces.Count}")) is not null;) pieces.Add(piece);
        return pieces.Count > 0 ? pieces : null;
    }

    /// <summary>Loads an image from the room's content manager, or null if it's missing.</summary>
    private Texture2D TryLoad(string asset)
    {
        try
        {
            return _content.Load<Texture2D>(asset);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>Prepares an unpainted layer's scenery lines to draw from prop images, each prop where the painter would have put it.</summary>
    private void ComposePieces(string layer, float parallax, float scale)
    {
        var pieces = new List<(Texture2D, Rectangle, Vector2)>();
        float back = float.MaxValue, people = _room.People;
        foreach (Vector2 point in _room.Floor) back = MathF.Min(back, point.Y * people);

        foreach (RoomScenery line in _room.Scenery)
        {
            if (line.Layer != layer || !PropCatalog.TryGet(line.Prop, out PropDefinition prop)) continue;

            Texture2D texture = _content.Load<Texture2D>(prop.Texture);
            var source = new Rectangle(0, 0, texture.Width / prop.Frames, texture.Height);
            float x = HalfView + parallax * (line.X * people - HalfView);
            float y = layer switch
            {
                "far" => back - FarGround,
                "mid" => _room.BackEdgeAt(line.X) * people,
                _ => ZoneCatalog.RoomHeight + source.Height * scale / ZoneCatalog.RoomScale * ForeSink,
            };
            pieces.Add((texture, source, new Vector2(x, y)));
        }
        _pieces[layer] = pieces;
    }

    /// <summary>Draws an unpainted layer's props, each standing on its foot.</summary>
    private void DrawPieces(SpriteBatch spriteBatch, string layer, float left, float scale, Color tint)
    {
        if (!_pieces.TryGetValue(layer, out var pieces)) return;

        foreach ((Texture2D texture, Rectangle source, Vector2 foot) in pieces)
        {
            var origin = new Vector2(source.Width / 2, source.Height);
            spriteBatch.Draw(texture, new Vector2(left + foot.X, foot.Y), source, tint, 0f, origin,
                scale / ZoneCatalog.RoomScale, SpriteEffects.None, 0f);
        }
    }

    /// <summary>Unpainted sky: the title's colors in bands down to the floor.</summary>
    private void DrawSkyBands(SpriteBatch spriteBatch, float left, Color tint)
    {
        float band = ZoneCatalog.RoomHeight / SkyBands.Length;
        for (int i = 0; i < SkyBands.Length; i++)
        {
            var area = new Rectangle((int)left, (int)(i * band), (int)MathF.Ceiling(PaintedWidth), (int)MathF.Ceiling(band));
            spriteBatch.Draw(_pixel, area, new Color(SkyBands[i].ToVector4() * tint.ToVector4()));
        }
    }

    /// <summary>Reads doors.txt, where the painter lists each doorway: id x y width height, in canvas pixels. Kept in world pixels for the indicators.</summary>
    /// <exception cref="InvalidOperationException">If a line is malformed. A room without doors.txt just has no painted doorways.</exception>
    private void ReadDoorArt()
    {
        string path = $"{_content.RootDirectory}/Rooms/{_room.Paint}/doors.txt";
        string[] lines;
        try
        {
            using Stream stream = TitleContainer.OpenStream(path);
            using var reader = new StreamReader(stream);
            lines = reader.ReadToEnd().Split('\n');
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return;
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line[0] == ';') continue;

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var numbers = new float[4];
            if (parts.Length != 5 || !TryNumbers(parts, numbers))
                throw new InvalidOperationException($"{path} line {i + 1}: a doorway is id x y width height, not \"{line}\".");

            float scale = _room.Zoom;
            _doorArt[parts[0]] = new BoundingRectangle(numbers[0] / scale, numbers[1] / scale, numbers[2] / scale, numbers[3] / scale);
        }
    }

    /// <summary>
    /// Reads layers.txt if the room has one. Either "flat" then "foreground yes|no" (an explicit flat
    /// layout, so stale XNBs can't bring back a removed sky or foreground), or "layered", then
    /// "parallax" with each scrolling layer's name and amount ("parallax sky 0.15 far 0.5 fore 1"),
    /// then "foreground yes|no", which sets the parallaxes and scrolls them around the room's middle.
    /// </summary>
    private (bool Flat, bool Foreground) ReadLayerMode()
    {
        string path = $"{_content.RootDirectory}/Rooms/{_room.Paint}/layers.txt";
        try
        {
            using Stream stream = TitleContainer.OpenStream(path);
            using var reader = new StreamReader(stream);
            var lines = new List<string>();
            for (string line; (line = reader.ReadLine()) is not null;)
            {
                string text = line.Trim();
                if (text.Length > 0 && text[0] != ';') lines.Add(text);
            }
            if (lines.Count == 3 && lines[0] == "layered" && IsForeground(lines[2]))
            {
                ReadParallax(path, lines[1]);
                _centred = true;
                return (false, lines[2] == "foreground yes");
            }
            if (lines.Count != 2 || lines[0] != "flat" || !IsForeground(lines[1]))
                throw new InvalidOperationException($"{path}: expected flat, then foreground yes/no; or layered, parallax, then foreground yes/no.");
            return (true, lines[1] == "foreground yes");
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return (false, true);
        }
    }

    private static bool IsForeground(string line) => line is "foreground yes" or "foreground no";

    /// <summary>Reads a layered room's "parallax sky 0.15 far 0.5 fore 1" line into the layer parallaxes.</summary>
    private void ReadParallax(string path, string line)
    {
        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length % 2 != 1 || parts[0] != "parallax")
            throw new InvalidOperationException($"{path}: expected parallax, then each layer's name and how far it slides.");
        for (int i = 1; i < parts.Length; i += 2)
        {
            if (!float.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float slide))
                throw new InvalidOperationException($"{path}: {parts[i + 1]} isn't a number.");
            switch (parts[i])
            {
                case "sky": _skyParallax = slide; break;
                case "far": _farParallax = slide; break;
                case "fore": _foreParallax = slide; break;
                default: throw new InvalidOperationException($"{path}: there's no {parts[i]} layer to slide.");
            }
        }
    }

    /// <summary>Reads the four numbers after a doorway's id.</summary>
    private static bool TryNumbers(string[] parts, float[] numbers)
    {
        for (int i = 0; i < numbers.Length; i++)
            if (!float.TryParse(parts[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out numbers[i])) return false;
        return true;
    }

    /// <summary>Every light pool in the room in painting units, like the darkness they're cut from: lit props plus the room's own lights.</summary>
    private List<(Vector2 Pool, float Reach, float Strength)> Lights()
    {
        float people = _room.People;
        var lights = new List<(Vector2 Pool, float Reach, float Strength)>();
        foreach (MapProp placed in _room.Props)
            if (placed.Prop.Light is { } light) lights.Add((placed.Foot * people + light.Pool, light.Reach, light.Strength));
        foreach (MapLight light in _room.Lights) lights.Add((light.Pool * people, light.Reach * people, light.Strength));
        return lights;
    }
}
