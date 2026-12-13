using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The title card shown when a chapter starts: the act in small gold capitals and the
/// chapter name under it, each on a soft plum backing so it reads over a bright painting.
/// </summary>
/// <remarks>
/// Used after the ship scene for Chapter 1, and by DialogueScreen for Speakers.Chapter lines.
/// </remarks>
public class ChapterCard
{
    /// <summary>Act titles by act number. None before Act 1 or on the Prologue card.</summary>
    private static readonly string[] Acts = { null, "ACT 1  ·  THE HUNGER AT THE HEART", "ACT 2  ·  THE LONG ECLIPSE", "ACT 3  ·  SOUL-BOUND" };

    /// <summary>The Prologue card's title starts with this. It has no act line.</summary>
    private const string Prologue = "Prologue";

    /// <summary>How far above screen center the card's top is, in screen pixels.</summary>
    private const float Rise = 80f;

    /// <summary>The gap between the two lines, in screen pixels.</summary>
    private const float Gap = 10f;

    /// <summary>Backing width as a multiple of the chapter name's width in the small font.</summary>
    private const float Breadth = 2f;

    /// <summary>
    /// A line's backing height as a multiple of its capitals' height. The glow is only solid in its
    /// middle, so each line gets its own backing centered on it.
    /// </summary>
    private const float BackingTall = 6f;

    /// <summary>Backing color and the width of its soft ends, in screen pixels.</summary>
    private static readonly Color Backing = Palette.Plum;
    private const int Ends = 90;

    private SpriteFont _small;
    private SpriteFont _big;
    private Texture2D _glow;

    /// <summary>Loads the fonts and the glow texture.</summary>
    public void LoadContent(ContentManager content)
    {
        _small = content.Load<SpriteFont>("spectral-detail");
        _big = content.Load<SpriteFont>("spectral-ui");
        _glow = content.Load<Texture2D>("glow");
    }

    /// <summary>Draws the card in the middle of the screen.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="chapter">Chapter name, like "Chapter 2  ·  The Rot in the Mirewood".</param>
    /// <param name="act">Act number from the act meter.</param>
    /// <param name="shown">Opacity, 0 to 1, including the screen's fade.</param>
    public void Draw(SpriteBatch spriteBatch, string chapter, int act, float shown)
    {
        float top = LegendQuestGame.ScreenHeight / 2f - Rise;
        float below = top + _small.LineSpacing + Gap;
        float width = _small.MeasureString(chapter).X * Breadth;
        string over = chapter.StartsWith(Prologue) || act < 0 || act >= Acts.Length ? null : Acts[act];

        if (over is not null) DrawBacking(spriteBatch, _small, top, width, shown);
        DrawBacking(spriteBatch, _big, below, width, shown);
        if (over is not null) Text.DrawCentered(spriteBatch, _small, over, top, Palette.Gold * shown, Palette.Shadow * shown);
        Text.DrawCentered(spriteBatch, _big, chapter, below, Palette.Bone * shown, Palette.Shadow * shown);
    }

    /// <summary>Draws the backing for a line drawn at a Y, centered on its capitals.</summary>
    private void DrawBacking(SpriteBatch spriteBatch, SpriteFont font, float y, float width, float shown)
    {
        (float capTop, float capHeight) = Text.Caps(font);
        float middle = y + capTop + capHeight / 2f, tall = capHeight * BackingTall;
        var area = new Rectangle((int)((LegendQuestGame.ScreenWidth - width) / 2f), (int)(middle - tall / 2f), (int)width, (int)tall);
        Text.DrawBacking(spriteBatch, _glow, area, Ends, Backing * shown);
    }
}
