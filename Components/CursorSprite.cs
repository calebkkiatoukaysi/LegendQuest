using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The mouse cursor, drawn by the game so it can change shape: arrow, walk ring, hand, speech bubble,
/// blocked circle, and a door over doors and stairs.
/// </summary>
/// <remarks>
/// A game service like the audio manager, so any screen can set the shape. It resets to the arrow
/// after every draw, so screens only set it when they want something else. Drawn last, over every
/// screen, so it also shows up in proof screenshots.
/// </remarks>
public class CursorSprite
{
    /// <summary>Frame size in cursors.png (art pixels) and draw scale. Must match CURSOR in tools/generate_ui.py.</summary>
    private const int FrameSize = 16;
    private const float Scale = 2f;

    /// <summary>The click point of each frame: the arrow's tip, the center for the rest. In CursorShape order.</summary>
    private static readonly Vector2[] Hotspots = { new(1, 1), new(8, 8), new(8, 8), new(8, 8), new(8, 8), new(8, 8) };

    private Texture2D _sheet;

    /// <summary>Which cursor to draw this frame.</summary>
    public CursorShape Shape { get; set; }

    /// <summary>Loads the cursor sheet.</summary>
    public void LoadContent(ContentManager content) => _sheet = content.Load<Texture2D>("cursors");

    /// <summary>Draws the cursor at the mouse if it's over the window, then resets to the arrow.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="spriteBatch">The SpriteBatch to render with. Begin and End are called here.</param>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Point mouse)
    {
        var window = new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight);
        if (window.Contains(mouse))
        {
            int frame = (int)Shape;
            var source = new Rectangle(frame * FrameSize, 0, FrameSize, FrameSize);

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(_sheet, mouse.ToVector2(), source, Color.White, 0f, Hotspots[frame], Scale, SpriteEffects.None, 0f);
            spriteBatch.End();
        }

        Shape = CursorShape.Default;
    }
}
