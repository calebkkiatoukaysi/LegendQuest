using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace LegendQuest.Story;

/// <summary>
/// One of the story paintings: its layers back to front, and what moves over them.
/// </summary>
/// <remarks>
/// Everything is in art pixels on the painting canvas (416x277, drawn at 4x, the middle 400x225 on
/// screen). Something drawn "on" a layer is drawn just above it and sways with it, so layers in
/// front still cover it. Anything a painting doesn't set keeps its default.
/// </remarks>
public sealed class Painting
{
    /// <summary>Layers back to front: the file name suffix (Content/Paintings/(id)-(layer).png) and how much it sways.</summary>
    public required IReadOnlyList<(string Layer, float Depth)> Layers { get; init; }

    /// <summary>Raindrops falling at once over everything. 0 for none.</summary>
    public int Rain { get; init; }

    /// <summary>Where lightning strikes on the first layer (the sky). Bolts start along the top edge of this. Empty for none.</summary>
    public Rectangle Lightning { get; init; }

    /// <summary>The water area that glints. Empty for none.</summary>
    public Rectangle Water { get; init; }

    /// <summary>The layer the glinting water is on.</summary>
    public string WaterLayer { get; init; }

    /// <summary>Glints on the water at once.</summary>
    public int Glints { get; init; }

    /// <summary>Glint tint, the color of the light they reflect.</summary>
    public Color GlintColour { get; init; } = Color.White;

    /// <summary>Area for the rising sparks or dust, on the front layer. Empty for none.</summary>
    public Rectangle Motes { get; init; }

    /// <summary>The colour of the rising sparks or dust.</summary>
    public Color MoteColour { get; init; } = new(255, 183, 87);

    /// <summary>Feet positions for the two figures seen from behind: you, then the Soul-Bound. Empty for none.</summary>
    public IReadOnlyList<Vector2> Figures { get; init; } = Array.Empty<Vector2>();

    /// <summary>The layer the two figures stand on.</summary>
    public string FiguresLayer { get; init; }

    /// <summary>Position of the light behind the figures, which rims their silhouettes.</summary>
    public Vector2 Backlight { get; init; }

    /// <summary>Rim light color on the silhouettes.</summary>
    public Color Rim { get; init; }

    /// <summary>Silhouette color.</summary>
    public Color Shadow { get; init; }

    /// <summary>Where the Soul-Bond mark glows (where your hands meet), or null for none. On the figures' layer.</summary>
    public Vector2? Sigil { get; init; }

    /// <summary>The hook a lantern swings from, or null for none.</summary>
    public Vector2? Lantern { get; init; }

    /// <summary>The layer the lantern hangs on.</summary>
    public string LanternLayer { get; init; }
}
