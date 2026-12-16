using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Story;

/// <summary>
/// The paintings behind big story moments: each one's layers back to front, how much each sways,
/// and what the game animates over them.
/// </summary>
/// <remarks>
/// Layered like the title: every layer uses the title's canvas (416x277 art pixels at 4x), and the
/// picture sways slowly with each layer moving its own amount for depth. Layers are
/// Content/Paintings/(id)-(layer).png, built by tools/generate_paintings.py from my title pictures.
/// Positions here are on that canvas and must match it (the lantern post's arm, the flat top of the
/// headland, the lake). The dialogue panel covers the bottom, so the important parts are above row 176.
/// </remarks>
public static class Paintings
{
    private static readonly Dictionary<string, Painting> Table = new()
    {
        ["pier-fire"] = new()
        {
            Layers = new[] { ("boards", 0.3f) },
            Rain = 65,
            Motes = new Rectangle(224, 81, 20, 29),
        },

        ["docks-watch"] = new()
        {
            Layers = new[] { ("boardwalk", 0.38f) },
            Water = new Rectangle(11, 178, 100, 42),
            WaterLayer = "boardwalk",
            Glints = 8,
            GlintColour = new Color(255, 219, 160),
        },

        ["thornbridge-after"] = new()
        {
            Layers = new[] { ("camp", 0.32f) },
            Motes = new Rectangle(92, 125, 24, 33),
        },

        ["heart-of-thorns"] = new()
        {
            Layers = new[] { ("crystal", 0.24f) },
            Motes = new Rectangle(193, 46, 78, 61),
            MoteColour = new Color(239, 109, 247),
            Water = new Rectangle(164, 165, 103, 37),
            WaterLayer = "crystal",
            Glints = 6,
            GlintColour = new Color(154, 198, 248),
        },

        ["greywatch-vigil"] = new()
        {
            Layers = new[] { ("gate", 0.35f) },
        },

        ["sunheart-theft"] = new()
        {
            Layers = new[] { ("vault", 0.2f) },
        },

        ["conservatory-terrace"] = new()
        {
            Layers = new[] { ("view", 0.22f) },
        },

        ["sunspire-orchard"] = new()
        {
            Layers = new[] { ("view", 0.22f) },
        },

        ["east-gate-dawn"] = new()
        {
            Layers = new[] { ("road", 0.3f) },
        },

        ["east-gate-city"] = new()
        {
            Layers = new[] { ("view", 0.25f) },
        },

        // P-03: the pier in the storm where you met, a boat capsized, a child running for the end of the
        // pier. Rain, lightning out at sea on the right, and the lantern swinging.
        ["pier-memory"] = new()
        {
            Layers = new[] { ("sky", 0.05f), ("sea", 0.35f), ("pier", 1f) },
            Rain = 150,
            Lightning = new Rectangle(250, 26, 140, 92),
            Lantern = new Vector2(226, 97),
            LanternLayer = "pier",
        },

        // P-03: the two of you at sixteen on the headland under a red moon, hands clasped, with the
        // Soul-Bond mark glowing where they meet. The moon glints on the lake below.
        ["red-moon"] = new()
        {
            Layers = new[] { ("sky", 0.05f), ("moon", 0.1f), ("shore", 0.35f), ("headland", 1f) },
            Figures = new[] { new Vector2(198, 156), new Vector2(216, 156) },
            FiguresLayer = "headland",
            Backlight = new Vector2(182, 88),
            Rim = new Color(250, 96, 80),
            Shadow = new Color(16, 6, 16),
            Sigil = new Vector2(207, 145),
            Water = new Rectangle(130, 154, 48, 40),
            WaterLayer = "shore",
            Glints = 6,
            GlintColour = new Color(255, 150, 120),
        },

        // P-05: Questeria on its hill at dawn, seen from the ship's rail, the sun just up behind the
        // mountains and the lake glinting under the bridge.
        ["questeria-dawn"] = new()
        {
            Layers = new[] { ("sky", 0.05f), ("clouds", 0.15f), ("gulls", 0.3f), ("city", 0.45f), ("rail", 1f) },
            Water = new Rectangle(16, 218, 240, 30),
            WaterLayer = "city",
            Glints = 12,
            GlintColour = new Color(255, 236, 190),
        },
    };

    /// <summary>Checks the table.</summary>
    /// <remarks>Throws on purpose so mistakes show up at startup: something on a layer the painting doesn't have, the wrong number of figures, or a mark with no figures.</remarks>
    static Paintings()
    {
        foreach ((string id, Painting painting) in Table)
        {
            Check(id, painting, painting.Glints > 0, painting.WaterLayer, "glints");
            Check(id, painting, painting.Figures.Count > 0, painting.FiguresLayer, "the two of you");
            Check(id, painting, painting.Lantern is not null, painting.LanternLayer, "a lantern");
            if (painting.Figures.Count is not (0 or 2)) throw new InvalidOperationException($"Painting {id} has {painting.Figures.Count} figures; it's the two of you or nobody.");
            if (painting.Sigil is not null && painting.Figures.Count == 0) throw new InvalidOperationException($"Painting {id} has the Soul-Bond's mark but nobody for it to glow between.");
        }
    }

    /// <summary>Whether a painting with this id exists.</summary>
    public static bool Exists(string id) => id is not null && Table.ContainsKey(id);

    /// <summary>Gets a painting by id. The id must exist.</summary>
    public static Painting Get(string id) =>
        Table.TryGetValue(id, out var painting) ? painting : throw new InvalidOperationException($"There's no painting called {id}.");

    /// <summary>Every painting id, for loading them all.</summary>
    public static IEnumerable<string> All => Table.Keys;

    /// <summary>Throws if a painting puts something on a layer it doesn't have.</summary>
    private static void Check(string id, Painting painting, bool used, string layer, string what)
    {
        if (!used) return;
        foreach ((string name, _) in painting.Layers)
            if (name == layer) return;
        throw new InvalidOperationException($"Painting {id} puts {what} on {layer ?? "no layer"}, which isn't one of its layers.");
    }
}
