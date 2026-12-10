using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>Heroes are recoloured by their marks sheet, so painted shading stays, and soft edges blend.</summary>
public static partial class PeopleSelfTests
{
    /// <summary>The skin and iris marks of a test sheet's pixel: red is how much is skin, blue how much is iris.</summary>
    private static void Mark(string id, int f, int x, int y, byte skin, byte iris)
    {
        (Color[] sheet, int w) = PeopleArt.InMemory[id];
        if (!PeopleArt.InMemory.TryGetValue(id + PeopleArt.MarksSuffix, out (Color[] Pixels, int Width) marks))
            marks = (new Color[sheet.Length], w);
        marks.Pixels[y * w + f * Size + x] = new Color(skin, (byte)0, iris, (byte)255);
        PeopleArt.InMemory[id + PeopleArt.MarksSuffix] = marks;
    }

    /// <summary>Marks every pixel of a test sheet that's the test skin or the test iris.</summary>
    private static void MarkPainted(string id)
    {
        (Color[] sheet, int w) = PeopleArt.InMemory[id];
        for (int p = 0; p < sheet.Length; p++)
            if (sheet[p] == Skin || sheet[p] == TestIris)
                Mark(id, p % w / Size, p % w % Size, p / w, (byte)(sheet[p] == Skin ? 255 : 0), (byte)(sheet[p] == TestIris ? 255 : 0));
    }

    /// <summary>Whether two colours are within one step of each other on every channel.</summary>
    private static bool Near(Color a, Color b) =>
        Math.Abs(a.R - b.R) <= 1 && Math.Abs(a.G - b.G) <= 1 && Math.Abs(a.B - b.B) <= 1 && Math.Abs(a.A - b.A) <= 1;

    private static Color Scaled(Color c, float by, byte alpha = 255) => new((byte)MathF.Round(c.R * by), (byte)MathF.Round(c.G * by), (byte)MathF.Round(c.B * by), alpha);

    /// <summary>The druid's class sheet with one tone of skin and blue eyes, no hair.</summary>
    private static void PaintMarked(Action<Color[], int, int> paint)
    {
        string head = Repeat("[11,4,10,8]", 16);
        PeopleArt.InMemory.Clear();
        Sheet("hero-druid-male", 16, _ => ClassBody, paint);
        PeopleArt.ReadJson("{\"frame\":[32,32],\"feet\":[16,30],\"sheets\":{\"hero-druid-male\":{\"frames\":16,\"heads\":[" + head
            + "],\"skin\":[\"f0c8a0\"],\"eyes\":[\"3c78d2\"],\"height\":26}},\"hair\":{\"tousled-male\":{\"frames\":16,\"hero\":\"hero-druid-male\",\"heads\":["
            + head + "]}}}");
    }

    private static string MarkedSkinKeepsShading()
    {
        // A shaded skin pixel at (14, 9), half as light as the tone, the same colour unmarked on the body at
        // (13, 20), and a pixel at (15, 9) marked half skin.
        Color shade = Scaled(Skin, 0.5f);
        PaintMarked((p, w, f) =>
        {
            Fill(p, w, f, 14, 9, 14, 9, shade);
            Fill(p, w, f, 13, 20, 13, 20, shade);
        });
        Mark("hero-druid-male", 0, 14, 9, 255, 0);
        Mark("hero-druid-male", 0, 15, 9, 128, 0);

        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, null, null, null);
        druid.Look.SkinTint = 9;
        Color skin = Swatches.Pick(Swatches.Skin, 9).Value;
        PeopleArt.Composed built = PeopleArt.Compose(PeopleArt.Recipe(druid) with { HairId = null });
        if (At(built, 0, 16, 7) != skin) return $"plain skin isn't the picked skin: {At(built, 0, 16, 7)}";
        if (!Near(At(built, 0, 14, 9), Scaled(skin, 0.5f))) return $"shaded skin lost its shade: {At(built, 0, 14, 9)}, wanted {Scaled(skin, 0.5f)}";
        if (At(built, 0, 13, 20) != shade) return $"an unmarked pixel in a skin colour was recoloured: {At(built, 0, 13, 20)}";
        var half = new Color((Skin.R + skin.R) / 2, (Skin.G + skin.G) / 2, (Skin.B + skin.B) / 2);
        return Near(At(built, 0, 15, 9), half) ? null : $"a pixel marked half skin is {At(built, 0, 15, 9)}, wanted about {half}";
    }

    private static string IrisKeepsShading()
    {
        // An eye across (15..17, 7): the white, a dark part of the iris, and the iris as painted.
        Color white = new(250, 250, 250), dark = Scaled(TestIris, 0.5f);
        PaintMarked((p, w, f) =>
        {
            Fill(p, w, f, 15, 7, 15, 7, white);
            Fill(p, w, f, 16, 7, 16, 7, dark);
            Fill(p, w, f, 17, 7, 17, 7, TestIris);
        });
        Mark("hero-druid-male", 0, 16, 7, 0, 255);

        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, null, null, null);
        druid.Look.EyeTint = 5;
        Color eyes = Swatches.Pick(Swatches.Eyes, 5).Value;
        PeopleArt.Composed built = PeopleArt.Compose(PeopleArt.Recipe(druid) with { HairId = null });
        if (At(built, 0, 17, 7) != eyes) return $"the iris isn't the picked eye colour: {At(built, 0, 17, 7)}";
        if (!Near(At(built, 0, 16, 7), Scaled(eyes, 0.5f))) return $"the dark of the iris lost its shade: {At(built, 0, 16, 7)}, wanted {Scaled(eyes, 0.5f)}";
        return At(built, 0, 15, 7) == white ? null : $"the white of the eye changed: {At(built, 0, 15, 7)}";
    }

    private static string SoftEdgesBlend()
    {
        // A half-clear skin pixel beside the head at (11, 7), premultiplied, and hair with a half-clear
        // pixel over the body at (15, 12).
        const byte half = 128;
        Color softSkin = Scaled(Skin, half / 255f, half), softGrey = Scaled(Grey, half / 255f, half);
        PaintMarked((p, w, f) => Fill(p, w, f, 11, 7, 11, 7, softSkin));
        Mark("hero-druid-male", 0, 11, 7, 255, 0);
        Sheet("hair-tousled-male", 16, null, (p, w, f) =>
        {
            Fill(p, w, f, 11, 2, 20, 3, Grey);
            Fill(p, w, f, 15, 12, 15, 12, softGrey);
        });

        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, null, null, null);
        druid.Look.SkinTint = 9;
        Color skin = Swatches.Pick(Swatches.Skin, 9).Value;
        PeopleArt.HeroRecipe recipe = PeopleArt.Recipe(druid) with { HairId = "tousled-male" };
        PeopleArt.Composed built = PeopleArt.Compose(recipe);
        if (!Near(At(built, 0, 11, 7), Scaled(skin, half / 255f, half)))
            return $"a half-clear skin pixel is {At(built, 0, 11, 7)}, wanted {Scaled(skin, half / 255f, half)}";
        Color hair = PeopleArt.Tint(Grey, recipe.HairColour);
        if (At(built, 0, 12, 3) != hair) return "the solid hair isn't laid";
        var mixed = new Color((hair.R * half + ClassBody.R * (255 - half)) / 255, (hair.G * half + ClassBody.G * (255 - half)) / 255,
            (hair.B * half + ClassBody.B * (255 - half)) / 255);
        if (!Near(At(built, 0, 15, 12), mixed)) return $"half-clear hair over the body is {At(built, 0, 15, 12)}, wanted about {mixed}";

        // A shield behind the body shows through a half-clear body pixel by the half that's clear. Frame 9
        // has it behind at (12, 16), covering x 10 to 14, and the body starts at x 12.
        Paint(looks: true);
        (Color[] look, int lookWidth) = PeopleArt.InMemory["look-leather-male"];
        look[16 * lookWidth + 9 * Size + 12] = Scaled(FightBody, half / 255f, half);
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        PeopleArt.Composed armed = Build(fighter);
        if (At(armed, 9, 13, 16) != FightBody) return "the shield behind covers the solid body";
        var through = new Color((FightBody.R * half + Shield.R * (255 - half)) / 255, (FightBody.G * half + Shield.G * (255 - half)) / 255,
            (FightBody.B * half + Shield.B * (255 - half)) / 255);
        return Near(At(armed, 9, 12, 16), through) ? null : $"a half-clear body pixel over the shield is {At(armed, 9, 12, 16)}, wanted about {through}";
    }
}
