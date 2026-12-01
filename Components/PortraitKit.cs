using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Dialogue;

namespace LegendQuest.Components;

/// <summary>
/// Pixel-art dialogue portraits: a front-facing face per speaker, one row per expression, plus
/// simple idle and talking motion.
/// </summary>
/// <remarks>
/// tools/pixel/portrait_kit.py converts ChatGPT's paintings (tools/source/pixel/portraits/) into
/// Content/Portraits/&lt;id&gt;.png, one 96 x 96 face per expression in Dialogue/Expressions.cs's
/// order, plus portraits.json listing which expressions each sheet has. The id is the speaker's
/// (sera, brannock) or a variant's (brannock-sling). A missing expression falls back to the nearest
/// one (Expressions.Nearest). Speakers without a sheet use their own picture converted to pixel art
/// at the same size (ImportedFigure.PixelPortrait), with one face.
///
/// The motion needs no extra frames: faces breathe (down one art pixel every few seconds), bob
/// while a line is typing, and dip when the expression changes. Cold doesn't move (Expressions.Cold).
/// Each move is one art pixel down, done by cropping rows off the bottom, so the well never shows a
/// gap and pixels stay square.
/// </remarks>
public sealed class PortraitKit
{
    /// <summary>Face size, in art pixels.</summary>
    public const int Grid = 96;

    /// <summary>Breath cycle length, and the fraction of it spent one pixel down.</summary>
    private const float BreathSeconds = 3.4f;
    private const float BreathDown = 0.45f;

    /// <summary>Seconds per up/down step while text is typing.</summary>
    private const float TalkBeat = 0.13f;

    /// <summary>Dip duration when the expression changes.</summary>
    private const float DipSeconds = 0.14f;

    private static Dictionary<string, string[]> _rows;
    private static Dictionary<string, string> _aliases;

    private readonly ContentManager _content;
    private readonly Dictionary<string, Texture2D> _sheets = new(StringComparer.Ordinal);
    private float _time;
    private float _dip;
    private string _shownId;
    private string _shownFace;

    /// <summary>Sets up the portraits. Reads the manifest on first use.</summary>
    /// <param name="content">Content manager to load sheets with. They unload with it.</param>
    public PortraitKit(ContentManager content)
    {
        _content = content;
        if (_rows is null) (_rows, _aliases) = ReadManifest(content.RootDirectory);
    }

    /// <summary>Whether there's a pixel portrait for an id.</summary>
    /// <param name="id">Speaker or variant id.</param>
    /// <summary>A portrait sheet's expressions in row order, or null if it isn't listed.</summary>
    public static string[] RowsOf(string id)
    {
        if (_rows is null) (_rows, _aliases) = ReadManifest("Content");
        return id is not null && _rows.TryGetValue(id, out string[] rows) ? rows : null;
    }

    public static bool Has(string id) => id is not null && _rows is not null && _rows.ContainsKey(Resolve(id));

    /// <summary>The portrait id a speaker uses: their own, or an alias from portraits.json (refugee-mother uses Hedda's).</summary>
    private static string Resolve(string id) =>
        id is not null && _aliases is not null && _aliases.TryGetValue(id, out string to) ? to : id;

    /// <summary>Advances the breathing, talking and dip timers.</summary>
    /// <param name="seconds">Frame time, in seconds.</param>
    public void Update(float seconds)
    {
        _time += seconds;
        _dip = Math.Max(0f, _dip - seconds);
    }

    /// <summary>
    /// Draws a speaker's face with an expression into a well, if they have a portrait. Scaled by whole
    /// art pixels to fit the well.
    /// </summary>
    /// <param name="spriteBatch">A point-sampled batch.</param>
    /// <param name="id">Speaker id.</param>
    /// <param name="expression">The line's expression, or null for neutral.</param>
    /// <param name="well">Target area; square.</param>
    /// <param name="talking">Whether the line is still typing, so the face bobs.</param>
    /// <param name="tint">Tint color.</param>
    /// <returns>Whether there was a portrait to draw.</returns>
    public bool Draw(SpriteBatch spriteBatch, string id, string expression, Rectangle well, bool talking, Color tint)
    {
        if (!Has(id)) return false;
        id = Resolve(id);

        string face = Pick(id, expression);
        Shown(id, face);
        Place(spriteBatch, Sheet(id), Array.IndexOf(_rows[id], face) * Grid, well, Offset(expression, talking), tint);
        return true;
    }

    /// <summary>
    /// Draws a face that isn't on a sheet (ImportedFigure.PixelPortrait, for speakers without their own
    /// portrait: the player, the Soul-Bound, crowd members) the same way, with breathing and talking.
    /// It has only one face, so it doesn't dip.
    /// </summary>
    /// <param name="spriteBatch">A point-sampled batch.</param>
    /// <param name="id">Speaker id, so a new speaker starts still.</param>
    /// <param name="face">The face, Grid pixels square.</param>
    /// <param name="well">Target area; square.</param>
    /// <param name="talking">Whether the line is still typing.</param>
    /// <param name="tint">Tint color.</param>
    public void Draw(SpriteBatch spriteBatch, string id, Texture2D face, Rectangle well, bool talking, Color tint)
    {
        Shown(id, null);
        Place(spriteBatch, face, 0, well, Offset(null, talking), tint);
    }

    /// <summary>
    /// Draws a face from a sheet outside the cast's (PlayerPortraits: the player's and Soul-Bound's,
    /// built from parts) at the line's expression or the nearest one, with the same breathing,
    /// talking and dip.
    /// </summary>
    /// <param name="spriteBatch">A point-sampled batch.</param>
    /// <param name="id">Speaker id.</param>
    /// <param name="sheet">The sheet, one Grid-square face per row.</param>
    /// <param name="rows">The expression on each row.</param>
    /// <param name="expression">The line's expression, or null for neutral.</param>
    /// <param name="well">Target area; square.</param>
    /// <param name="talking">Whether the line is still typing.</param>
    /// <param name="tint">Tint color.</param>
    public void Draw(SpriteBatch spriteBatch, string id, Texture2D sheet, IReadOnlyList<string> rows, string expression, Rectangle well, bool talking, Color tint)
    {
        string face = rows.Count > 0 ? rows[0] : Expressions.Neutral;
        foreach (string near in Expressions.Nearest(expression))
        {
            int at = IndexOf(rows, near);
            if (at >= 0)
            {
                face = near;
                break;
            }
        }
        Shown(id, face);
        Place(spriteBatch, sheet, Math.Max(0, IndexOf(rows, face)) * Grid, well, Offset(expression, talking), tint);
    }

    private static int IndexOf(IReadOnlyList<string> rows, string face)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i] == face) return i;
        return -1;
    }

    /// <summary>Tracks who's shown with what face. A new speaker starts still; an expression change on the same speaker dips.</summary>
    private void Shown(string id, string face)
    {
        if (id == _shownId && face == _shownFace) return;
        if (id == _shownId) _dip = DipSeconds;
        _shownId = id;
        _shownFace = face;
    }

    /// <summary>Draws the Grid-square face at row `top` centered in a well, scaled by whole art pixels, moved `down` pixels with that many rows cropped off the bottom.</summary>
    private static void Place(SpriteBatch spriteBatch, Texture2D picture, int top, Rectangle well, int down, Color tint)
    {
        int scale = Math.Max(1, well.Width / Grid);
        var source = new Rectangle(0, top, Grid, Grid - down);
        var at = new Rectangle(well.X + (well.Width - Grid * scale) / 2, well.Y + (well.Height - Grid * scale) / 2 + down * scale,
            Grid * scale, (Grid - down) * scale);
        spriteBatch.Draw(picture, at, source, tint);
    }

    /// <summary>How many art pixels down the face is this frame: 0 or 1.</summary>
    private int Offset(string expression, bool talking)
    {
        if (expression == Expressions.Cold) return 0;
        if (_dip > 0f) return 1;
        if (talking) return (int)(_time / TalkBeat) % 2;
        return _time % BreathSeconds / BreathSeconds < BreathDown ? 1 : 0;
    }

    /// <summary>The face to show for an expression: that one, or the nearest the sheet has.</summary>
    private static string Pick(string id, string expression)
    {
        string[] rows = _rows[id];
        foreach (string face in Expressions.Nearest(expression))
            if (Array.IndexOf(rows, face) >= 0) return face;
        return rows[0];
    }

    /// <summary>A portrait's sheet, loaded the first time it's drawn.</summary>
    private Texture2D Sheet(string id)
    {
        if (!_sheets.TryGetValue(id, out Texture2D sheet))
            _sheets[id] = sheet = _content.Load<Texture2D>("Portraits/" + id);
        return sheet;
    }

    /// <summary>Reads each sheet's expressions and the aliases from portraits.json. Returns empty if the file isn't there.</summary>
    private static (Dictionary<string, string[]>, Dictionary<string, string>) ReadManifest(string root)
    {
        var rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var aliases = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            using Stream stream = TitleContainer.OpenStream(Path.Combine(root, "Portraits", "portraits.json"));
            using JsonDocument doc = JsonDocument.Parse(stream);
            foreach (JsonProperty portrait in doc.RootElement.GetProperty("portraits").EnumerateObject())
            {
                var faces = new List<string>();
                foreach (JsonElement face in portrait.Value.EnumerateArray()) faces.Add(face.GetString());
                if (faces.Count > 0) rows[portrait.Name] = faces.ToArray();
            }
            if (doc.RootElement.TryGetProperty("aliases", out JsonElement named))
                foreach (JsonProperty alias in named.EnumerateObject()) aliases[alias.Name] = alias.Value.GetString();
        }
        catch (FileNotFoundException)
        {
        }
        catch (DirectoryNotFoundException)
        {
        }
        return (rows, aliases);
    }
}
