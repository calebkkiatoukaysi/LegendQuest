using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;

namespace LegendQuest.Components;

/// <summary>
/// The party cards in the bottom left: face, name and HP bar for each member. The controlled
/// character's card is raised with a highlight edge, and clicking a card switches control.
/// </summary>
/// <remarks>
/// The face is cut from the character's own sheet (head and shoulders of the front-facing standing
/// frame) and scaled up, so it always matches their walking sprite, recolors included. Characters
/// drawn from an imported picture use its portrait at the same size. Conditions go under the bar
/// when there are any.
/// </remarks>
public class PartyStrip
{
    /// <summary>Distance from the screen's left and bottom edges, in screen pixels.</summary>
    private const int Margin = 24;

    /// <summary>Card size, gap between cards, and how far the controlled character's card is raised.</summary>
    private const int CardWidth = 150;
    private const int CardHeight = 150;
    private const int CardGap = 10;
    private const int LeaderRaise = 8;

    /// <summary>Panel nine-slice settings. Smaller scale than the forms so the corners don't crowd the card.</summary>
    private const int PanelFrame = 32;
    private const int PanelCorner = 12;
    private const float PanelScale = 2f;

    /// <summary>Face crop on a sheet: head and shoulders of the front-facing standing frame, in art pixels.</summary>
    private static readonly Rectangle Bust = new(4, 3, 24, 26);

    /// <summary>Face scale, and its top offset on the card.</summary>
    private const float PortraitScale = 3f;
    private const int PortraitTop = 14;

    /// <summary>HP bar inset from the card sides, offset from the bottom, and height.</summary>
    private const int BarInset = 16;
    private const int BarBottom = 16;
    private const int BarHeight = 8;

    /// <summary>Highlight edge width around the controlled character's card, in screen pixels.</summary>
    private const int LeaderEdge = 2;

    private static readonly Color BarBack = new(44, 36, 92);
    private static readonly Color BarFill = new(232, 84, 96);

    private Texture2D _panel;
    private Texture2D _pixel;
    private SpriteFont _font;

    /// <summary>Loads the panel and font, and makes the pixel for the bars.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice)
    {
        _panel = content.Load<Texture2D>("panel");
        _font = content.Load<SpriteFont>("spectral-detail");

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Disposes the pixel, since the content manager didn't make it.</summary>
    public void Unload() => _pixel?.Dispose();

    /// <summary>Draws the cards, faces and HP bars. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, back-to-front batch.</param>
    /// <param name="party">Party members, in order.</param>
    /// <param name="figures">Their sprites, in the same order. The face comes from the recolored sheet or the imported picture.</param>
    /// <param name="leader">Index of the controlled character.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCards(SpriteBatch spriteBatch, IReadOnlyList<PartyMember> party, IReadOnlyList<WalkerSprite> figures, int leader, float alpha)
    {
        for (int i = 0; i < party.Count; i++)
        {
            Rectangle card = Card(i, leader);
            NineSlice.Draw(spriteBatch, _panel, card, Point.Zero, PanelFrame, PanelCorner, PanelScale, Color.White * alpha, Layers.PanelPlate);

            if (i == leader)
            {
                Rectangle edge = card;
                edge.Inflate(LeaderEdge, LeaderEdge);
                Fill(spriteBatch, new Rectangle(edge.Left, edge.Top, edge.Width, LeaderEdge), Palette.Torch * alpha, Layers.Selection);
                Fill(spriteBatch, new Rectangle(edge.Left, edge.Bottom - LeaderEdge, edge.Width, LeaderEdge), Palette.Torch * alpha, Layers.Selection);
                Fill(spriteBatch, new Rectangle(edge.Left, edge.Top, LeaderEdge, edge.Height), Palette.Torch * alpha, Layers.Selection);
                Fill(spriteBatch, new Rectangle(edge.Right - LeaderEdge, edge.Top, LeaderEdge, edge.Height), Palette.Torch * alpha, Layers.Selection);
            }

            var face = new Vector2(card.Center.X - Bust.Width * PortraitScale / 2f, card.Top + PortraitTop);
            var size = new Point((int)(Bust.Width * PortraitScale), (int)(Bust.Height * PortraitScale));
            // Companions use their dialogue portrait. The sheet crop only fits the old sprite layout.
            if (PlayerPortraits.CastBust(party[i].Id, size) is Texture2D cast)
                spriteBatch.Draw(cast, face, null, Color.White * alpha, 0f, Vector2.Zero, 1f, SpriteEffects.None, Layers.Portrait);
            else if (figures[i].Art is ImportedFigure art)
                spriteBatch.Draw(art.Portrait(size), face, null, Color.White * alpha, 0f, Vector2.Zero, 1f, SpriteEffects.None, Layers.Portrait);
            else
                spriteBatch.Draw(figures[i].Sheet, face, Bust, Color.White * alpha, 0f, Vector2.Zero, PortraitScale, SpriteEffects.None, Layers.Portrait);

            PartyMember member = party[i];
            var bar = new Rectangle(card.Left + BarInset, card.Bottom - BarBottom - BarHeight, card.Width - BarInset * 2, BarHeight);
            Fill(spriteBatch, bar, BarBack * alpha, Layers.BarBack);
            float health = member.MaxHp > 0 ? MathHelper.Clamp((float)member.Hp / member.MaxHp, 0f, 1f) : 0f;
            Fill(spriteBatch, new Rectangle(bar.Left, bar.Top, (int)MathF.Round(bar.Width * health), bar.Height), BarFill * alpha, Layers.BarFill);
        }
    }

    /// <summary>Draws each name on its card. Use a linear-sampled batch, after DrawCards.</summary>
    /// <param name="spriteBatch">Screen-space, back-to-front batch.</param>
    /// <param name="party">Party members, in order.</param>
    /// <param name="leader">Index of the controlled character.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawNames(SpriteBatch spriteBatch, IReadOnlyList<PartyMember> party, int leader, float alpha)
    {
        for (int i = 0; i < party.Count; i++)
        {
            Rectangle card = Card(i, leader);
            float y = card.Top + PortraitTop + Bust.Height * PortraitScale + 2f;
            Color colour = i == leader ? Palette.Heading : Palette.Note;
            Text.Draw(spriteBatch, _font, party[i].Name.ToUpperInvariant(), card.Center.X, y, colour * alpha, Palette.Shadow * alpha, centred: true);
        }
    }

    /// <summary>The card under the mouse.</summary>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    /// <param name="count">Party size.</param>
    /// <param name="leader">Index of the controlled character (their card is raised).</param>
    /// <returns>Party index, or null if not over a card.</returns>
    public int? CardAt(Point mouse, int count, int leader)
    {
        for (int i = 0; i < count; i++)
            if (Card(i, leader).Contains(mouse)) return i;
        return null;
    }

    /// <summary>Center of a card, for the proof run's fake mouse clicks.</summary>
    internal Point ProofCard(int index, int leader) => Card(index, leader).Center;

    /// <summary>Top left for something of this height sitting just above the first card, clear of the raised leader card.</summary>
    /// <param name="height">Its height, in screen pixels.</param>
    public static Point Corner(int height) => new(Margin, LegendQuestGame.ScreenHeight - Margin - CardHeight - LeaderRaise - CardGap - height);

    /// <summary>A card's screen rectangle.</summary>
    private static Rectangle Card(int i, int leader) => new(
        Margin + i * (CardWidth + CardGap),
        LegendQuestGame.ScreenHeight - Margin - CardHeight - (i == leader ? LeaderRaise : 0),
        CardWidth,
        CardHeight);

    /// <summary>Fills a rectangle with a flat color.</summary>
    private void Fill(SpriteBatch spriteBatch, Rectangle area, Color color, float layer) =>
        spriteBatch.Draw(_pixel, area, null, color, 0f, Vector2.Zero, SpriteEffects.None, layer);
}
