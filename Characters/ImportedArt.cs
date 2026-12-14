using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;
using LegendQuest.Story;

namespace LegendQuest.Characters;

/// <summary>
/// Character art made in ChatGPT and cut by tools/import_character.py: every
/// Content/Characters/Art/(id).png with its .json, drawn instead of the paperdoll or sheet for
/// that id.
/// </summary>
/// <remarks>
/// <para>
/// LoadAll reads and checks every .json at startup, so --validate checks them too. The id must
/// belong to someone in the game's tables (origin, companion, Cast, enemy, creature or townsfolk
/// sheet) or be a variant (id.variant), the numbers must make sense, and the picture must exist.
/// LoadContent builds an ImportedFigure for each and Get returns them. Characters without art keep
/// their old look.
/// </para>
/// <para>
/// Some ids reuse someone else's picture (SharedPictures): foes who are one of the Cast in a fight,
/// listed in Story/13-art-prompts.md. tools/import_character.py reads this table too, so keep one
/// pair per line.
/// </para>
/// </remarks>
public static class ImportedArt
{
    /// <summary>Folder of the pictures and their .json, under Content.</summary>
    public const string Folder = "Characters/Art";

    /// <summary>Height of a standard adult in the files, head to feet, in file pixels. tools/import_character.py scales to this.</summary>
    public const int FileHeight = 512;

    /// <summary>Height of a standard adult in a room, in canvas pixels (03-art-overhaul.md §2.4).</summary>
    public const int RoomHeight = 196;

    /// <summary>Ids drawn with another id's picture (Story/13-art-prompts.md §3.7.1).</summary>
    private static readonly Dictionary<string, string> SharedPictures = new()
    {
        ["red-gull-thug"] = "red-gull",
        ["red-gull-bruiser"] = "red-gull",
        ["bosun-grell"] = "grell",
        ["kael-decoy"] = "kael",
    };

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Every picture by id, read by LoadAll and prepared by LoadContent.</summary>
    private static readonly SortedDictionary<string, ImportedArtInfo> Infos = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, ImportedFigure> Figures = new();

    /// <summary>Reads and checks every imported .json, and checks the shared pictures against game data.</summary>
    /// <remarks>Throws on the first bad file so a bad import fails at startup.</remarks>
    public static void LoadAll()
    {
        foreach ((string id, string picture) in SharedPictures)
        {
            if (!EnemyCatalog.Exists(id) || !Knows(picture))
                throw new InvalidOperationException($"ImportedArt draws {id} with {picture}'s picture, but {id} isn't an enemy or {picture} isn't anyone.");
        }

        Infos.Clear();
        string folder = Path.Combine(AppContext.BaseDirectory, "Content", Folder);
        if (!Directory.Exists(folder)) return;

        foreach (string path in Directory.GetFiles(folder, "*.json"))
        {
            string id = Path.GetFileNameWithoutExtension(path);
            string where = $"Content/{Folder}/{id}.json";
            ImportedArtInfo info;
            try
            {
                info = JsonSerializer.Deserialize<ImportedArtInfo>(File.ReadAllText(path), Options);
            }
            catch (JsonException unreadable)
            {
                throw new InvalidOperationException($"{where} isn't readable: {unreadable.Message}", unreadable);
            }

            string whose = id.Split('.')[0];
            if (info is null || info.Id != id)
                throw new InvalidOperationException($"{where} says it's {info?.Id ?? "nobody"}'s picture, not {id}'s.");
            if (!Knows(whose))
                throw new InvalidOperationException($"{where} is for {id}, who isn't anyone in the game: an origin, a companion, one of the Cast, an enemy, a creature or a townsfolk sheet, or a variant of one.");
            if (SharedPictures.TryGetValue(whose, out string shared))
                throw new InvalidOperationException($"{where} is for {whose}, who's drawn with {shared}'s picture. Import it as {shared} instead.");
            if (info.Problem() is string problem)
                throw new InvalidOperationException($"{where} {problem}. Import it again with tools/import_character.py.");
            if (!File.Exists(Path.ChangeExtension(path, ".xnb")))
                throw new InvalidOperationException($"{where} has no picture built beside it: Content/{Folder}/{id}.png isn't in Content.mgcb.");
            Infos[id] = info;
        }
    }

    /// <summary>Builds a figure for every picture LoadAll found. Each uses its own content manager so the full-size file can be unloaded after shrinking.</summary>
    /// <remarks>Throws if a picture's size doesn't match its .json.</remarks>
    public static void LoadContent(IServiceProvider services, GraphicsDevice device)
    {
        Figures.Clear();
        using var content = new ContentManager(services, "Content");
        foreach ((string id, ImportedArtInfo info) in Infos)
        {
            var picture = content.Load<Texture2D>(Folder + "/" + id);
            if (picture.Width != info.Size[0] || picture.Height != info.Size[1])
                throw new InvalidOperationException($"Content/{Folder}/{id}.png is {picture.Width} by {picture.Height}, but its .json says {info.Size[0]} by {info.Size[1]}. Import it again with tools/import_character.py.");

            var pixels = new Color[picture.Width * picture.Height];
            picture.GetData(pixels);
            Figures[id] = new ImportedFigure(device, info, pixels);
        }
    }

    /// <summary>
    /// The figure for an id: its own picture, a shared one, one built from parts (PartCatalog), or
    /// null if none exists and the old look is kept.
    /// </summary>
    /// <param name="id">An origin, cast, enemy, creature or townsfolk id, or a Cast look name. Null returns null.</param>
    public static ImportedFigure Get(string id)
    {
        if (id is null) return null;
        if (Figures.TryGetValue(id, out ImportedFigure figure)) return PeopleArt.Tagged(figure, id);
        if (SharedPictures.TryGetValue(id, out string shared)) return PeopleArt.Tagged(Figures.GetValueOrDefault(shared) ?? PartCatalog.Figure(shared) ?? PartCatalog.CrowdFigure(id), id);
        return PeopleArt.Tagged(PartCatalog.Figure(id) ?? PartCatalog.CrowdFigure(id), id);
    }

    /// <summary>A party member's figure, using the painted face picked at creation if there is one, otherwise Get.</summary>
    public static ImportedFigure For(PartyMember member) => PeopleArt.Tagged(PartCatalog.Dress(member) ?? Get(member.Id), member);

    /// <summary>Whether an id exists in the game's tables.</summary>
    private static bool Knows(string id) =>
        Origins.Exists(id) || Meters.IsCompanion(id) || Cast.Get(id) is not null || EnemyCatalog.Exists(id) || Creatures.Get(id) is not null || Townsfolk.Contains(id);
}
