using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>Hair never covers the face, and never leaves a bald crown.</summary>
public static partial class PeopleSelfTests
{
    private static readonly Color TestIris = new(0x3c, 0x78, 0xd2);

    private static string HairKeepsFaceClear()
    {
        // The druid's class sheet with an eye at (17, 7) on the skin face (x 14-17, y 6-9, head box x 11-20,
        // y 4-11) on every frame but 1, and two hairs: one covering the whole head, one with nothing in it.
        string head = Repeat("[11,4,10,8]", 16);
        PeopleArt.InMemory.Clear();
        Sheet("hero-druid-male", 16, _ => ClassBody, (p, w, f) => { if (f != 1) Fill(p, w, f, 17, 7, 17, 7, TestIris); });
        Sheet("hair-tousled-male", 16, null, (p, w, f) => Fill(p, w, f, 11, 2, 20, 11, Grey));
        Sheet("hair-cropped-male", 16, null);
        PeopleArt.ReadJson("{\"frame\":[32,32],\"feet\":[16,30],\"sheets\":{\"hero-druid-male\":{\"frames\":16,\"heads\":[" + head
            + "],\"skin\":[\"f0c8a0\"],\"eyes\":[\"3c78d2\"],\"height\":26}},\"hair\":{\"tousled-male\":{\"frames\":16,\"hero\":\"hero-druid-male\",\"heads\":["
            + head + "]},\"cropped-male\":{\"frames\":16,\"hero\":\"hero-druid-male\",\"heads\":[" + head + "]}}}");

        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, null, null, null);
        PeopleArt.HeroRecipe recipe = PeopleArt.Recipe(druid);
        PeopleArt.Composed bald = PeopleArt.Compose(recipe with { HairId = "cropped-male" });
        PeopleArt.Composed haired = PeopleArt.Compose(recipe with { HairId = "tousled-male" });
        Color hair = At(haired, 0, 12, 3);
        if (hair.A == 0) return "the hair isn't laid at all";
        // The front of the face below the brow shows: skin, and the eye in the player's eye colour.
        if (At(haired, 0, 16, 8) != At(bald, 0, 16, 8)) return $"hair covers the face at (16, 8): {At(haired, 0, 16, 8)}";
        if (At(haired, 0, 17, 7) != At(bald, 0, 17, 7)) return $"hair covers the eye at (17, 7): {At(haired, 0, 17, 7)}";
        // The fringe, the back of the head and hair over clothes stay.
        if (At(haired, 0, 16, 5) != hair) return "the fringe above the brow is gone";
        if (At(haired, 0, 14, 8) != hair) return "the hair over the back of the head is gone";
        if (At(haired, 0, 19, 10) != hair) return "the hair over the clothes in front of the face is gone";
        // With the eyes showing, the brow is just above them (row 6 shows); with no eyes it's a third of the
        // way down the head (row 7), so the fringe covers row 6 on frame 1.
        if (At(haired, 0, 16, 6) != At(bald, 0, 16, 6)) return "with eyes, the face from the row above them is covered";
        if (At(haired, 1, 16, 8) != At(bald, 1, 16, 8)) return $"with no eyes, hair covers the face at (16, 8) on frame 1: {At(haired, 1, 16, 8)}";
        return At(haired, 1, 16, 6) == hair ? null : "with no eyes, the fringe doesn't come down to the brow on frame 1";
    }

    private static string HairCoversCrown()
    {
        // Skin over the whole top of the head (x 12-19, y 4-9) with an eye at (17, 7), so the brow is row 6.
        // The cropped hair only covers the back of row 4, as if cut on a smaller head.
        string head = Repeat("[11,4,10,8]", 16);
        PeopleArt.InMemory.Clear();
        Sheet("hero-druid-male", 16, _ => ClassBody, (p, w, f) =>
        {
            Fill(p, w, f, 12, 4, 19, 9, Skin);
            Fill(p, w, f, 17, 7, 17, 7, TestIris);
        });
        Sheet("hair-cropped-male", 16, null, (p, w, f) => Fill(p, w, f, 12, 4, 14, 4, Grey));
        PeopleArt.ReadJson("{\"frame\":[32,32],\"feet\":[16,30],\"sheets\":{\"hero-druid-male\":{\"frames\":16,\"heads\":[" + head
            + "],\"skin\":[\"f0c8a0\"],\"eyes\":[\"3c78d2\"],\"height\":26}},\"hair\":{\"cropped-male\":{\"frames\":16,\"hero\":\"hero-druid-male\",\"heads\":["
            + head + "]}}}");

        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, null, null, null);
        PeopleArt.HeroRecipe recipe = PeopleArt.Recipe(druid) with { HairId = "cropped-male" };
        PeopleArt.Composed haired = PeopleArt.Compose(recipe);
        PeopleArt.Composed bald = PeopleArt.Compose(recipe with { HairId = null });
        Color crown = PeopleArt.Tint(new Color(150, 150, 150), recipe.HairColour);
        if (At(haired, 0, 12, 4) != PeopleArt.Tint(Grey, recipe.HairColour)) return "the cropped hair isn't laid";
        // Bare skin on top takes the hair colour: the whole back down to the brow, the front down to the hairline.
        if (At(haired, 0, 13, 5) != crown) return $"the bare back of the crown at (13, 5) is {At(haired, 0, 13, 5)}";
        if (At(haired, 0, 18, 4) != crown) return $"the bare front of the crown at (18, 4) is {At(haired, 0, 18, 4)}";
        // The forehead from the brow down, and the face, stay skin.
        if (At(haired, 0, 18, 6) != At(bald, 0, 18, 6)) return "the brow row was filled";
        if (At(haired, 0, 17, 7) != At(bald, 0, 17, 7)) return "the eye was filled";
        // Bald stays bald.
        return At(bald, 0, 18, 4) == At(bald, 0, 18, 6) ? null : "a bald head got a crown";
    }
}
