using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Characters;

/// <summary>
/// The color presets from character-palettes.png, and the palette swap that recolors a baked
/// sheet to a look.
/// </summary>
/// <remarks>
/// Based on CharacterPalettes from The Black Box, with more parts. generate_paperdoll.py writes
/// every preset to the PNG, one row each, key shades first, so the colors are read from there and
/// can't get out of sync. Blocks are in the script's order and match the LookOptions list lengths.
/// </remarks>
public class CharacterPalettes
{
    /// <summary>Row blocks from top to bottom, and how many presets each has.</summary>
    private static readonly int[] Blocks =
    {
        LookOptions.Skins.Count,
        LookOptions.HairColours.Count,
        LookOptions.Eyes.Count,
        LookOptions.Shirts.Count,
        LookOptions.Vests.Count,
        LookOptions.LegsColours.Count,
        // The cloak block has no row for "none".
        LookOptions.Cloaks.Count - 1,
    };

    private Color[][][] _blocks;

    /// <summary>Reads every preset from character-palettes.png.</summary>
    /// <remarks>Throws if the PNG has the wrong number of rows, which means the script and LookOptions don't match.</remarks>
    public void LoadContent(ContentManager content)
    {
        Texture2D palettes = content.Load<Texture2D>("character-palettes");

        int rows = 0;
        foreach (int count in Blocks) rows += count;
        if (palettes.Height != rows)
            throw new InvalidOperationException($"character-palettes.png has {palettes.Height} rows; LookOptions needs {rows}. Run tools/generate_paperdoll.py.");

        var pixels = new Color[palettes.Width * palettes.Height];
        palettes.GetData(pixels);

        int row = 0;
        _blocks = new Color[Blocks.Length][][];
        for (int b = 0; b < Blocks.Length; b++) _blocks[b] = ReadBlock(pixels, palettes.Width, ref row, Blocks[b]);
    }

    /// <summary>Recolors a baked sheet's pixels to a look, in place.</summary>
    /// <remarks>
    /// Each key shade is swapped for the same shade of the chosen preset. Only runs when a look is
    /// baked. Uses GetData and SetData like the sprite tutorials, no shader.
    /// </remarks>
    /// <param name="pixels">The sheet in its key colors.</param>
    /// <param name="look">The presets to apply. Out of range ones wrap around.</param>
    public void Recolour(Color[] pixels, CharacterLook look)
    {
        int[] picked =
        {
            look.Skin, look.HairColour, look.Eyes, look.Shirt, look.Vest, look.LegsColour,
            // No cloak means the cape isn't drawn, so any preset works.
            Math.Max(0, look.Cloak - 1),
        };

        var swap = new Dictionary<Color, Color>();
        for (int b = 0; b < Blocks.Length; b++)
        {
            Color[] key = _blocks[b][0], chosen = _blocks[b][LookOptions.Wrap(picked[b], Blocks[b])];
            for (int i = 0; i < key.Length && i < chosen.Length; i++) swap[key[i]] = chosen[i];
        }

        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].A == byte.MaxValue && swap.TryGetValue(pixels[i], out Color swapped))
                pixels[i] = swapped;
        }
    }

    /// <summary>Reads one block of rows. A transparent pixel ends a ramp early.</summary>
    private static Color[][] ReadBlock(Color[] pixels, int width, ref int row, int count)
    {
        var block = new Color[count][];
        for (int i = 0; i < count; i++, row++)
        {
            var ramp = new List<Color>(width);
            for (int x = 0; x < width; x++)
            {
                Color c = pixels[row * width + x];
                if (c.A == 0) break;
                ramp.Add(c);
            }
            block[i] = ramp.ToArray();
        }
        return block;
    }
}
