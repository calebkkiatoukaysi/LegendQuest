using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>
/// The shape of someone's sheet frames: frame size, feet position, click box, shadow, and the floor
/// they block.
/// </summary>
/// <remarks>
/// Every person uses one shape, the 32x48 frame from The Black Box with feet at (16, 46), so the
/// paperdoll layers and townsfolk sheets all cut the same way. Creatures are bigger and each has its
/// own shape in Creatures. WalkerSprite cuts and draws using whichever it's given.
/// </remarks>
/// <param name="Frame">Frame size, in art pixels.</param>
/// <param name="Feet">Feet position in a frame (middle of the bottom of the soles), in art pixels. The frame is drawn from this point.</param>
/// <param name="Figure">Click box: width, and height up from the feet, in art pixels.</param>
/// <param name="Shadow">Shadow width and height, in art pixels.</param>
/// <param name="Footprint">Floor nobody can walk through: width, and depth up from the feet, in art pixels.</param>
public sealed record WalkerShape(Point Frame, Vector2 Feet, Vector2 Figure, Vector2 Shadow, Vector2 Footprint)
{
    /// <summary>A person: anyone from the paperdoll or a townsfolk sheet. Their footprint matches the party's feet box so nobody walks through anybody.</summary>
    public static WalkerShape Person { get; } = new(
        Frame: new Point(32, 48),
        Feet: new Vector2(16f, 46f),
        Figure: new Vector2(14f, 42f),
        Shadow: new Vector2(16f, 5f),
        Footprint: new Vector2(10f, 4f));

    /// <summary>What's wrong with it, or null if valid: the frame has a size, the feet are inside it, and the figure, shadow and footprint have a size and fit inside it.</summary>
    public string Problem()
    {
        if (Frame.X <= 0 || Frame.Y <= 0) return $"has a frame {Frame.X} by {Frame.Y}, which is nothing";
        if (Feet.X < 0f || Feet.X > Frame.X || Feet.Y <= 0f || Feet.Y > Frame.Y)
            return $"has its feet at {Feet.X}, {Feet.Y}, which is outside its {Frame.X} by {Frame.Y} frame";
        if (Figure.X <= 0f || Figure.Y <= 0f || Figure.X > Frame.X || Figure.Y > Feet.Y)
            return $"has a figure {Figure.X} by {Figure.Y}, which doesn't fit in its frame over its feet";
        if (Shadow.X <= 0f || Shadow.Y <= 0f || Shadow.X > Frame.X)
            return $"has a shadow {Shadow.X} by {Shadow.Y}, which is nothing or wider than its frame";
        if (Footprint.X <= 0f || Footprint.Y <= 0f || Footprint.X > Frame.X)
            return $"has a footprint {Footprint.X} by {Footprint.Y}, which is nothing or wider than its frame";
        return null;
    }
}
