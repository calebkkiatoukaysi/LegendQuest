using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// Builds parts for the menus off the main thread so changing a look never stalls a frame: the
/// creation screen's big figure (LargeWhenReady), the grid thumbnails (ThumbnailWhenReady), and the
/// stand-in clothes for someone whose own aren't painted yet.
/// </summary>
/// <remarks>
/// Building a figure (Composed) only works on pixel arrays, so it runs on the thread pool. Only the
/// textures are made on the main thread when it's done. Screens ask every frame and get null (or
/// the old one) until it's ready, so a new hairstyle appears a moment later instead of freezing the
/// game. At most MostAtOnce run at a time, and cached thumbnails are capped at KeptThumbnails.
/// </remarks>
public static partial class PartCatalog
{
    /// <summary>Clothes worn in rooms until their own armor is painted, by base. The first one painted on it is used.</summary>
    private static readonly string[] StandIns = { "armor-traveller", "armor-traveller-f" };

    /// <summary>
    /// Builds menu figures right away on the main thread instead of in the background. Used by the
    /// proof run so each screenshot shows what it set up.
    /// </summary>
    public static bool Synchronous { get; set; }

    /// <summary>How many figures are built at once off the main thread.</summary>
    private const int MostAtOnce = 2;

    /// <summary>Max cached thumbnails. The least recently drawn are dropped first.</summary>
    private const int KeptThumbnails = 240;

    /// <summary>Bones shown in a portrait: the head and around it.</summary>
    private static readonly HashSet<string> PortraitBones = new(StringComparer.Ordinal) { "head", "torso", "arm_near_up", "arm_far_up" };

    /// <summary>Background builds in progress, by key.</summary>
    private static readonly Dictionary<string, Task<(RigComposer.Result Result, bool HasBody, float RigPx, string Base)?>> Pending = new(StringComparer.Ordinal);

    /// <summary>Requests that turned out to make nothing (an unpainted face), so they aren't tried again.</summary>
    private static readonly HashSet<string> MakesNothing = new(StringComparer.Ordinal);

    /// <summary>Thumbnails by outfit and size, and the order they were last drawn (oldest first).</summary>
    private static readonly Dictionary<string, Texture2D> Thumbnails = new(StringComparer.Ordinal);
    private static readonly LinkedList<string> ThumbnailOrder = new();

    /// <summary>The stand-in armor for a base: traveller's clothes painted for it, or null.</summary>
    private static PartImage StandIn(string onBase)
    {
        foreach (string id in StandIns)
            if (Part(id) is PartImage armor && armor.Base == onBase) return armor;
        return null;
    }

    /// <summary>Whether a part shows in a portrait: a head or shoulder piece, or anything on the head.</summary>
    private static bool InPortrait(PartImage part) =>
        part.Bone is string bone ? PortraitBones.Contains(bone) : part.Slot is PartSlot.Head or PartSlot.Face or PartSlot.Facial or PartSlot.Helm or PartSlot.Marks;

    /// <summary>
    /// The outfit for someone with a set face before they're dressed: their own recipe's, or the
    /// player's on that face's base, with their own head piece. Same as what ForMember builds. Used
    /// for thumbnails.
    /// </summary>
    /// <param name="id">A party member's id, or null.</param>
    /// <param name="face">The face.</param>
    public static Outfit OutfitForFace(string id, string face) =>
        Pick(id, face) is (string name, PartsFile.RecipeEntry recipe) ? Headed(Outfit.Of(name, recipe, face) with { Helm = OwnHead(id, recipe, face) }) : null;

    /// <summary>How many builds are running now.</summary>
    private static int Running => Pending.Values.Count(task => !task.IsCompleted);

    /// <summary>
    /// The creation screen's big figure for an outfit (Large) if it's built. Otherwise returns null and
    /// starts building it in the background. The caller keeps drawing the old one until then. Always
    /// null if the face isn't painted (see MakesNothing).
    /// </summary>
    /// <param name="outfit">The outfit.</param>
    /// <param name="height">Standard adult height in it, in pixels at room scale.</param>
    public static ImportedFigure LargeWhenReady(Outfit outfit, int height)
    {
        if (_device is null || outfit is null) return null;
        string key = outfit.Key + "@" + height.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach ((string k, ImportedFigure kept) in Larges)
            if (k == key) return kept;
        if (MakesNothing.Contains(key) || !Finished(key, false, outfit, out var made)) return null;
        if (made is not (RigComposer.Result result, bool hasBody, float rigPx, string onBase))
        {
            MakesNothing.Add(key);
            return null;
        }
        return KeepLarge(key, outfit, height, result, hasBody, rigPx, onBase);
    }

    /// <summary>Whether an outfit asked for by LargeWhenReady can't be made (its face isn't painted).</summary>
    /// <param name="outfit">The outfit.</param>
    /// <param name="height">The height it was asked for at.</param>
    public static bool CantMake(Outfit outfit, int height) =>
        outfit is null || MakesNothing.Contains(outfit.Key + "@" + height.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>
    /// A head-and-shoulders portrait of an outfit for a grid, `size` big, if it's built. Otherwise
    /// null, and it starts building in the background. Cached, dropping the oldest past KeptThumbnails.
    /// </summary>
    /// <param name="outfit">The outfit.</param>
    /// <param name="size">Thumbnail size.</param>
    public static Texture2D ThumbnailWhenReady(Outfit outfit, Point size)
    {
        if (_device is null || outfit is null) return null;
        string key = "thumb|" + outfit.Key + "@" + size.X.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x" + size.Y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (Thumbnails.TryGetValue(key, out Texture2D thumbnail))
        {
            ThumbnailOrder.Remove(key);
            ThumbnailOrder.AddLast(key);
            return thumbnail;
        }
        if (MakesNothing.Contains(key) || !Finished(key, true, outfit, out var made)) return null;
        if (made is not (RigComposer.Result result, _, _, _))
        {
            MakesNothing.Add(key);
            return null;
        }
        thumbnail = ImportedFigure.PortraitOf(_device, result.Pixels, result.Width, result.Height, result.Head, size);
        Thumbnails[key] = thumbnail;
        ThumbnailOrder.AddLast(key);
        while (ThumbnailOrder.Count > KeptThumbnails)
        {
            string oldest = ThumbnailOrder.First.Value;
            ThumbnailOrder.RemoveFirst();
            Thumbnails[oldest].Dispose();
            Thumbnails.Remove(oldest);
        }
        return thumbnail;
    }

    /// <summary>
    /// Whether the build for `key` is done, returning it if so. Otherwise starts it in the background
    /// (if fewer than MostAtOnce are running) and returns false.
    /// </summary>
    private static bool Finished(string key, bool headOnly, Outfit outfit, out (RigComposer.Result Result, bool HasBody, float RigPx, string Base)? made)
    {
        made = null;
        if (Pending.TryGetValue(key, out var task))
        {
            if (!task.IsCompleted) return false;
            Pending.Remove(key);
            if (task.IsFaulted) throw task.Exception!.GetBaseException();
            made = task.Result;
            return true;
        }
        if (Synchronous)
        {
            made = Composed(outfit, headOnly);
            return true;
        }
        if (Running < MostAtOnce) Pending[key] = Task.Run(() => Composed(outfit, headOnly));
        return false;
    }

    /// <summary>
    /// The inventory's picture of an outfit (Picture) if it's built. Otherwise null, and it starts
    /// building in the background. The caller keeps drawing the last one until then.
    /// </summary>
    /// <param name="outfit">The outfit.</param>
    /// <param name="height">Standard adult height in it, in pixels.</param>
    public static Standing PictureWhenReady(Outfit outfit, int height)
    {
        if (_device is null || outfit is null) return null;
        string key = "picture|" + outfit.Key + "@" + height.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string kept = outfit.Key + "@" + height.ToString(System.Globalization.CultureInfo.InvariantCulture);
        foreach ((string k, Standing picture) in Pictures)
            if (k == kept) return picture;
        if (MakesNothing.Contains(key) || !Finished(key, false, outfit, out var made)) return null;
        if (made is not (RigComposer.Result result, bool hasBody, _, _))
        {
            MakesNothing.Add(key);
            return null;
        }
        return KeepPicture(kept, height, result, hasBody);
    }

    /// <summary>Makes a Large figure from a finished build and caches it with the last few.</summary>
    private static ImportedFigure KeepLarge(string key, Outfit outfit, int height, RigComposer.Result result, bool hasBody, float rigPx, string onBase)
    {
        var info = new ImportedArtInfo(outfit.Name, "standard", "person", new[] { result.Width, result.Height },
            new[] { result.Root.X, result.Root.Y }, new[] { result.Head.X, result.Head.Y, result.Head.Width, result.Head.Height }, SourceCanvas);
        var figure = new ImportedFigure(_device, info, result.Pixels, _file.StandardHeight * ImportedArt.RoomHeight / height, hasBody, result.Layers, result.Joints, rigPx, onBase);
        Larges.Add((key, figure));
        if (Larges.Count > KeptLarges)
        {
            Larges[0].Figure.Dispose();
            Larges.RemoveAt(0);
        }
        return figure;
    }
}
