using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

// A hero's skin and eyes: the marks sheet, the face and bare crown found from it, and recolouring.
public static partial class PeopleArt
{
    /// <summary>What a hero's or a look's marks sheet is called after its sheet (hero-druid-male-marks). Red is how much of a pixel is skin, blue how much is iris.</summary>
    internal const string MarksSuffix = "-marks";

    /// <summary>How far down from the top of the head the hairline is at the front, as a share of the head's width.</summary>
    private const float CrownFront = 0.3f;

    /// <summary>The hair grey that bare crown skin turns into, for each fixed skin tone, lightest first.</summary>
    private static readonly byte[] CrownGreys = { 150, 110, 60, 60 };

    /// <summary>A mark this strong (of 255) makes a pixel count as face or eye for the hair. A pixel this solid counts as painted.</summary>
    private const byte Marked = 128;

    /// <summary>A hero sheet's marks, one value per pixel from 0 to 255: how much of it is skin, and how much is iris.</summary>
    internal readonly record struct Marks(byte[] Skin, byte[] Iris);

    /// <summary>A marks sheet's pixels. Marks are only read while a hero is made, never drawn, so the texture is loaded on its own and let go straight after.</summary>
    private static (Color[] Pixels, int Width)? MarksPixels(string id)
    {
        using var reader = new ContentManager(_content.ServiceProvider, _content.RootDirectory);
        try
        {
            var texture = reader.Load<Texture2D>(Folder + "/" + id);
            var pixels = new Color[texture.Width * texture.Height];
            texture.GetData(pixels);
            return (pixels, texture.Width);
        }
        catch (ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>Which pixels of a sheet are its face (skin or iris, marked at least half), and which are the eyes.</summary>
    internal static (bool[] Face, bool[] Eyes) FaceOf(Marks marks)
    {
        var face = new bool[marks.Skin.Length];
        var eyes = new bool[marks.Skin.Length];
        for (int p = 0; p < marks.Skin.Length; p++)
        {
            eyes[p] = marks.Iris[p] >= Marked;
            face[p] = eyes[p] || marks.Skin[p] >= Marked;
        }
        return (face, eyes);
    }

    /// <summary>
    /// The hair grey each skin pixel would turn into as bare crown, or 0 where there's no skin. It goes by how
    /// light the painted skin is against the fixed tones: a pixel at a tone gets that tone's grey, one between
    /// two tones a grey between theirs.
    /// </summary>
    internal static byte[] CrownGreysOf(Color[] pixels, Marks marks, Color[] fixedSkin)
    {
        var greys = new byte[pixels.Length];
        if (fixedSkin is null || fixedSkin.Length == 0) return greys;
        var light = new float[fixedSkin.Length];
        for (int i = 0; i < light.Length; i++) light[i] = RigComposer.Luma(fixedSkin[i].ToVector3());
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (marks.Skin[p] == 0 || c.A == 0) continue;
            // Pixels are premultiplied, so a soft one is lightened back by its alpha.
            float l = RigComposer.Luma(c.ToVector3());
            if (c.A < 255) l *= 255f / c.A;
            float grey = CrownGreys[Math.Min(light.Length, CrownGreys.Length) - 1];
            for (int i = 0; i < light.Length; i++)
            {
                byte own = CrownGreys[Math.Min(i, CrownGreys.Length - 1)];
                if (l >= light[i])
                {
                    grey = i == 0 ? own : MathHelper.Lerp(own, CrownGreys[Math.Min(i - 1, CrownGreys.Length - 1)], (l - light[i]) / MathF.Max(light[i - 1] - light[i], 1e-4f));
                    break;
                }
            }
            greys[p] = (byte)MathF.Round(grey);
        }
        return greys;
    }

    /// <summary>
    /// Gives the skin on top of a frame's head the hair colour: in each column of the head box, from the first
    /// painted pixel down to the brow at the back of the head, or only to the hairline at the front. A pixel
    /// that's part skin takes that much of it.
    /// </summary>
    private static void Crown(Color[] pixels, byte[] crown, Marks marks, int width, int f, Rectangle head, int front, int brow, Color hair)
    {
        int x0 = f * _frame.X, hairline = (int)MathF.Ceiling(head.Width * CrownFront);
        for (int x = Math.Max(0, head.X); x < Math.Min(_frame.X, head.Right); x++)
        {
            int top = -1;
            for (int y = Math.Max(0, head.Y - 3 * _density); y < Math.Min(_frame.Y, brow) && top < 0; y++)
                if (pixels[y * width + x0 + x].A >= Marked) top = y;
            if (top < 0) continue;
            int end = Math.Min(brow, x >= front ? top + hairline : brow);
            for (int y = top; y < end; y++)
            {
                int at = y * width + x0 + x;
                if (crown[at] == 0) continue;
                Color was = pixels[at];
                Color dyed = Tint(new Color(crown[at], crown[at], crown[at]), hair);
                pixels[at] = was.A == 255 && marks.Skin[at] == 255 ? dyed : Mix(was, dyed.ToVector3() * (was.A / 255f), marks.Skin[at]);
            }
        }
    }

    /// <summary>
    /// Recolours a hero sheet by its marks. Skin is scaled, per channel, by the picked skin over the fixed
    /// lightest tone, so a pixel painted at that tone becomes the picked skin and the painted shading and blush
    /// stay as they were against it. Iris becomes the picked eye colour, as light as the pixel was against
    /// the fixed iris, so its dark rim and lighter parts stay. A pixel marked part skin or part iris changes
    /// by that much. Pixels are premultiplied, and a soft pixel keeps its alpha.
    /// </summary>
    /// <param name="pixels">The sheet.</param>
    /// <param name="marks">How much of each pixel is skin and how much is iris.</param>
    /// <param name="fixedLight">The lightest fixed skin tone the sheet is painted in.</param>
    /// <param name="skin">The picked skin, or null to leave it as painted.</param>
    /// <param name="fixedIris">The iris colour the sheet is painted in.</param>
    /// <param name="eyes">The picked eye colour, or null to leave it as painted.</param>
    internal static void Recolour(Color[] pixels, Marks marks, Color fixedLight, Color? skin, Color fixedIris, Color? eyes)
    {
        if (skin is null && eyes is null) return;
        Vector3 light = Vector3.Max(fixedLight.ToVector3(), new Vector3(1e-3f));
        float irisLight = MathF.Max(RigComposer.Luma(fixedIris.ToVector3()), 1e-3f);
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (c.A == 0) continue;
            if (skin is Color s && marks.Skin[p] > 0)
                c = Mix(c, s.ToVector3() * (c.ToVector3() / light), marks.Skin[p]);
            if (eyes is Color e && marks.Iris[p] > 0)
                c = Mix(c, e.ToVector3() * (RigComposer.Luma(c.ToVector3()) / irisLight), marks.Iris[p]);
            pixels[p] = c;
        }
    }

    /// <summary>
    /// Swaps the portrait parts' fixed skin tones for a skin (keeping each shade's ratio to the lightest, per
    /// channel) and their iris for the eyes. The portrait parts are cut in exact colours with hard alpha.
    /// </summary>
    internal static void RecolourExact(Color[] pixels, Color[] fixedSkin, Color? skin, Color[] fixedEyes, Color? eyes)
    {
        if (fixedSkin is null || fixedSkin.Length == 0) return;
        var to = new Color[fixedSkin.Length];
        if (skin is Color s)
        {
            Vector3 light = fixedSkin[0].ToVector3();
            for (int i = 0; i < to.Length; i++)
            {
                Vector3 ratio = fixedSkin[i].ToVector3() / Vector3.Max(light, new Vector3(1e-3f));
                to[i] = new Color(Vector3.Clamp(s.ToVector3() * ratio, Vector3.Zero, Vector3.One));
            }
        }
        for (int p = 0; p < pixels.Length; p++)
        {
            Color c = pixels[p];
            if (c.A < 255) continue;
            if (skin is not null)
            {
                for (int i = 0; i < fixedSkin.Length; i++)
                    if (c.R == fixedSkin[i].R && c.G == fixedSkin[i].G && c.B == fixedSkin[i].B)
                    {
                        pixels[p] = to[i];
                        goto next;
                    }
            }
            if (eyes is Color e && fixedEyes is not null)
                foreach (Color iris in fixedEyes)
                    if (c.R == iris.R && c.G == iris.G && c.B == iris.B)
                    {
                        pixels[p] = e;
                        break;
                    }
            next:;
        }
    }

    /// <summary>A premultiplied pixel moved toward a colour by a mark (255 is all the way). Its alpha stays, and no channel goes over it.</summary>
    private static Color Mix(Color from, Vector3 to, byte by)
    {
        Vector3 limit = new(from.A / 255f);
        to = Vector3.Clamp(to, Vector3.Zero, limit);
        if (by < 255) to = Vector3.Lerp(from.ToVector3(), to, by / 255f);
        return new Color(to) { A = from.A };
    }
}
