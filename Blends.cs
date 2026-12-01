using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest;

/// <summary>Blend states the built-in ones don't cover.</summary>
public static class Blends
{
    /// <summary>Additive blending for premultiplied-alpha content like torch light and embers.</summary>
    /// <remarks>
    /// Same one The Black Box used for its eye glow. The built-in BlendState.Additive multiplies by alpha
    /// again, which the content pipeline already did, so glows came out dim. Setting the source factor
    /// to One fixes it.
    /// </remarks>
    public static readonly BlendState PremultipliedAdditive = new()
    {
        ColorSourceBlend = Blend.One,
        AlphaSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.One,
        AlphaDestinationBlend = Blend.One,
    };
}
