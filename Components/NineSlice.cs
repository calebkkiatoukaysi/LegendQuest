using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// Draws a fixed-size pixel art frame stretched to any rectangle, in nine pieces.
/// </summary>
/// <remarks>
/// Corners keep their size, edges stretch one way, and the middle stretches both. Shared by the
/// buttons and panels. Taken straight from The Black Box.
/// </remarks>
public static class NineSlice
{
    /// <summary>Draws one frame of the texture stretched to fill the destination.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="texture">The sheet with the frame.</param>
    /// <param name="destination">Area to fill, in screen pixels.</param>
    /// <param name="origin">Top-left of the frame in the sheet.</param>
    /// <param name="frameSize">Frame size, in texture pixels.</param>
    /// <param name="cornerSize">Corner size, in texture pixels.</param>
    /// <param name="scale">Draw scale, so the corners keep their size.</param>
    /// <param name="tint">Tint color.</param>
    /// <param name="layerDepth">Sort key for the batch. See Layers.</param>
    public static void Draw(SpriteBatch spriteBatch, Texture2D texture, Rectangle destination,
        Point origin, int frameSize, int cornerSize, float scale, Color tint, float layerDepth)
    {
        int corner = (int)MathF.Round(cornerSize * scale);

        // Don't let the two corners on an axis overlap on a small plate.
        int cornerX = Math.Min(corner, destination.Width / 2);
        int cornerY = Math.Min(corner, destination.Height / 2);

        int[] sourceX = { 0, cornerSize, frameSize - cornerSize, frameSize };
        int[] sourceY = { 0, cornerSize, frameSize - cornerSize, frameSize };
        int[] destX = { destination.Left, destination.Left + cornerX, destination.Right - cornerX, destination.Right };
        int[] destY = { destination.Top, destination.Top + cornerY, destination.Bottom - cornerY, destination.Bottom };

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                var piece = new Rectangle(
                    destX[column],
                    destY[row],
                    destX[column + 1] - destX[column],
                    destY[row + 1] - destY[row]);

                if (piece.Width <= 0 || piece.Height <= 0) continue;

                var source = new Rectangle(
                    origin.X + sourceX[column],
                    origin.Y + sourceY[row],
                    sourceX[column + 1] - sourceX[column],
                    sourceY[row + 1] - sourceY[row]);

                spriteBatch.Draw(texture, piece, source, tint, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
            }
        }
    }
}
