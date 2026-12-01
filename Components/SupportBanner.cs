using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Components;

/// <summary>
/// A support character's banner in combat: a ribbon with an icon and text, shown over the support's
/// figure behind the rows ("1D6 TO A WRAITH") and at the end of the turn order ("ODELLE'S CREW  ·
/// END OF ROUND"). A support waiting on something also gets a progress ring that fills over rounds.
/// </summary>
/// <remarks>
/// Uses hud.png's support-banner piece at 2x, three-sliced: four art pixels at each end (the
/// swallowtail on the right), with the middle four stretched to fit the text. It's lit when the
/// support will act at the end of this round, and dim before its first round, after its last, or
/// once a script has dismissed it. The ring is hud.png's progress-ring, one frame per eighth.
/// </remarks>
public class SupportBanner
{
    /// <summary>HUD art scale.</summary>
    private const float Scale = 2f;

    /// <summary>Banner end cap and middle widths, in art pixels.</summary>
    private const int Cap = 4;
    private const int Middle = 4;

    /// <summary>Icon inset from the left, gap after the icon, and space after the text for the swallowtail, in screen pixels.</summary>
    private const int IconInset = 8;
    private const int IconGap = 6;
    private const int TailRoom = 18;

    /// <summary>Brightness of a dim banner.</summary>
    private const float Dim = 0.45f;

    /// <summary>Gap between the banner and its ring, in screen pixels.</summary>
    private const int RingGap = 4;

    private CombatArt _art;
    private SpriteFont _font;

    /// <summary>Banner height on screen.</summary>
    public static int Height => (int)(CombatIcons.Piece("support-banner").Height * Scale);

    /// <summary>Ring size on screen.</summary>
    public static int RingSize => (int)(CombatIcons.Piece("progress-ring").Width * Scale);

    /// <summary>Loads the font and keeps the shared combat art.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="art">The combat sheets.</param>
    public void LoadContent(ContentManager content, CombatArt art)
    {
        _font = content.Load<SpriteFont>("spectral-detail");
        _art = art;
    }

    /// <summary>Width of a banner with the given text, on screen.</summary>
    public int Width(string text) => IconInset + CombatIcons.AbilitySize + IconGap + (int)MathF.Ceiling(_font.MeasureString(text ?? string.Empty).X) + TailRoom;

    /// <summary>Ring rectangle: just right of the banner, vertically centered on it.</summary>
    public static Rectangle Ring(Rectangle banner) => new(banner.Right + RingGap, banner.Center.Y - RingSize / 2, RingSize, RingSize);

    /// <summary>Draws the ribbon, icon and ring. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, deferred batch.</param>
    /// <param name="area">Banner area on screen: Height tall and Width wide.</param>
    /// <param name="icon">Icon rectangle on the ability sheet, or null for none.</param>
    /// <param name="lit">Whether the support acts at the end of this round.</param>
    /// <param name="progress">Ring fill, 0 to 1, or null for no ring.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, Rectangle area, Rectangle? icon, bool lit, float? progress, float alpha)
    {
        Color colour = Color.White * ((lit ? 1f : Dim) * alpha);
        Rectangle source = CombatIcons.Piece("support-banner");
        int cap = Math.Min((int)(Cap * Scale), area.Width / 2);
        spriteBatch.Draw(_art.Hud, new Rectangle(area.X, area.Y, cap, area.Height), new Rectangle(source.X, source.Y, Cap, source.Height), colour);
        spriteBatch.Draw(_art.Hud, new Rectangle(area.X + cap, area.Y, area.Width - cap * 2, area.Height), new Rectangle(source.X + Cap, source.Y, Middle, source.Height), colour);
        spriteBatch.Draw(_art.Hud, new Rectangle(area.Right - cap, area.Y, cap, area.Height), new Rectangle(source.Right - Cap, source.Y, Cap, source.Height), colour);

        if (icon is Rectangle face)
            _art.Ability(spriteBatch, face, new Vector2(area.X + IconInset, area.Center.Y - CombatIcons.AbilitySize / 2), 1f, colour);

        if (progress is float share)
        {
            int frames = CombatIcons.Frames("progress-ring");
            int frame = Math.Clamp((int)MathF.Round(share * (frames - 1)), 0, frames - 1);
            _art.Piece(spriteBatch, "progress-ring", Ring(area).Location.ToVector2(), Scale, Color.White * alpha, frame);
        }
    }

    /// <summary>Draws the banner text. Use a linear-sampled batch after DrawArt.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="area">Banner area on screen.</param>
    /// <param name="text">The text.</param>
    /// <param name="lit">Whether the support acts at the end of this round.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, Rectangle area, string text, bool lit, float alpha)
    {
        float x = area.X + IconInset + CombatIcons.AbilitySize + IconGap;
        Text.Draw(spriteBatch, _font, text, x, area.Center.Y - _font.LineSpacing / 2f, (lit ? Palette.Torch : Palette.Note) * alpha, Palette.Shadow * alpha);
    }
}
