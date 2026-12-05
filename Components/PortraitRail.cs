using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;

namespace LegendQuest.Components;

/// <summary>
/// The column of party portraits on the left of the inventory, then the camp members under an
/// "AT CAMP" label. The selected one has a gold edge, and clicking a card selects it.
/// </summary>
/// <remarks>
/// Same cards as the party strip on the map (PartyStrip), but vertical and without names, since
/// the names are on the panel beside them: the face from the baked sheet and an HP bar along the
/// bottom. Camp members are drawn slightly faded. Cards draw in a point-sampled batch and the camp
/// label in a linear one after.
/// </remarks>
public class PortraitRail
{
    /// <summary>Position of the first card, in screen pixels.</summary>
    private const int Left = 28;
    private const int Top = 30;

    /// <summary>Card size and the gap between cards.</summary>
    private const int CardWidth = 96;
    private const int CardHeight = 100;
    private const int CardGap = 8;

    /// <summary>Space above the camp cards for the "AT CAMP" label.</summary>
    private const int CampRoom = 40;

    /// <summary>Panel nine-slice settings, same as PartyStrip's cards.</summary>
    private const int PanelFrame = 32;
    private const int PanelCorner = 12;
    private const float PanelScale = 2f;

    /// <summary>Face crop on a sheet, same as PartyStrip's: head and shoulders of the front-facing standing frame, in art pixels.</summary>
    private static readonly Rectangle Bust = new(4, 3, 24, 26);

    /// <summary>Face scale, and its top offset on the card.</summary>
    private const float PortraitScale = 3f;
    private const int PortraitTop = 6;

    /// <summary>HP bar inset from the card sides, offset from the bottom, and height.</summary>
    private const int BarInset = 12;
    private const int BarBottom = 8;
    private const int BarHeight = 6;

    /// <summary>Edge width around the selected card, and the opacity of the hover edge.</summary>
    private const int Edge = 2;
    private const float HoverEdge = 0.5f;

    /// <summary>Opacity of camp members' faces.</summary>
    private const float CampAlpha = 0.65f;

    /// <summary>Label over the camp cards.</summary>
    private const string CampLine = "AT CAMP";

    private static readonly Color BarBack = new(44, 36, 92);
    private static readonly Color BarFill = new(232, 84, 96);

    private Texture2D _panel;
    private Texture2D _pixel;
    private SpriteFont _font;

    /// <summary>Loads the panel and the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the bars and edges (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _panel = content.Load<Texture2D>("panel");
        _font = content.Load<SpriteFont>("spectral-detail");
        _pixel = pixel;
    }

    /// <summary>A card's screen rectangle.</summary>
    /// <param name="index">Card index: party first, then camp.</param>
    /// <param name="partyCount">Party size, so camp cards go under the label.</param>
    public static Rectangle Card(int index, int partyCount) => new(
        Left,
        Top + index * (CardHeight + CardGap) + (index >= partyCount ? CampRoom : 0),
        CardWidth,
        CardHeight);

    /// <summary>The card under a point.</summary>
    /// <param name="point">Screen position (the mouse).</param>
    /// <param name="count">Total cards.</param>
    /// <param name="partyCount">How many are party members.</param>
    /// <returns>Card index, or -1 for none.</returns>
    public static int CardAt(Point point, int count, int partyCount)
    {
        for (int i = 0; i < count; i++)
            if (Card(i, partyCount).Contains(point)) return i;
        return -1;
    }

    /// <summary>Draws the cards, faces, HP bars and edges. Use a point-sampled, deferred batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="members">Party members, then camp members.</param>
    /// <param name="sheets">Their baked sheets, in the same order.</param>
    /// <param name="partyCount">How many are party members.</param>
    /// <param name="selected">Selected index.</param>
    /// <param name="hovered">Hovered index, or -1.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    /// <param name="faces">Their figures, whose portrait is drawn (same as the HUD and party strip), or null to use the baked sheet's bust.</param>
    public void DrawCards(SpriteBatch spriteBatch, IReadOnlyList<PartyMember> members, IReadOnlyList<Texture2D> sheets, int partyCount,
        int selected, int hovered, float alpha, IReadOnlyList<ImportedFigure> faces = null)
    {
        for (int i = 0; i < members.Count; i++)
        {
            Rectangle card = Card(i, partyCount);
            float faded = alpha * (i >= partyCount ? CampAlpha : 1f);
            NineSlice.Draw(spriteBatch, _panel, card, Point.Zero, PanelFrame, PanelCorner, PanelScale, Color.White * alpha, Layers.PanelPlate);

            var face = new Vector2(card.Center.X - Bust.Width * PortraitScale / 2f, card.Top + PortraitTop);
            var size = new Point((int)(Bust.Width * PortraitScale), (int)(Bust.Height * PortraitScale));
            // Companions use their dialogue portrait. The sheet crop only fits the old sprite layout.
            if (PlayerPortraits.CastBust(members[i].Id, size) is Texture2D cast)
                spriteBatch.Draw(cast, face, null, Color.White * faded, 0f, Vector2.Zero, 1f, SpriteEffects.None, Layers.Portrait);
            else if (faces is not null && i < faces.Count && faces[i] is ImportedFigure art)
                spriteBatch.Draw(art.Portrait(size), face, null, Color.White * faded, 0f, Vector2.Zero, 1f, SpriteEffects.None, Layers.Portrait);
            else
                spriteBatch.Draw(sheets[i], face, Bust, Color.White * faded, 0f, Vector2.Zero, PortraitScale, SpriteEffects.None, Layers.Portrait);

            PartyMember member = members[i];
            var bar = new Rectangle(card.Left + BarInset, card.Bottom - BarBottom - BarHeight, card.Width - BarInset * 2, BarHeight);
            float health = member.MaxHp > 0 ? MathHelper.Clamp((float)member.Hp / member.MaxHp, 0f, 1f) : 0f;
            spriteBatch.Draw(_pixel, bar, BarBack * alpha);
            spriteBatch.Draw(_pixel, new Rectangle(bar.Left, bar.Top, (int)MathF.Round(bar.Width * health), bar.Height), BarFill * faded);

            if (i == selected) DrawEdge(spriteBatch, card, Palette.Gold * alpha);
            else if (i == hovered) DrawEdge(spriteBatch, card, Palette.Bone * (HoverEdge * alpha));
        }
    }

    /// <summary>Draws the "AT CAMP" label if anyone's at camp. Use a linear-sampled batch, after DrawCards.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="count">Total cards.</param>
    /// <param name="partyCount">How many are party members.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, int count, int partyCount, float alpha)
    {
        if (count <= partyCount) return;

        Rectangle first = Card(partyCount, partyCount);
        Text.Draw(spriteBatch, _font, CampLine, first.Center.X, first.Top - CampRoom + (CampRoom - _font.LineSpacing) / 2f + CardGap / 2f,
            Palette.Note * alpha, Palette.Shadow * alpha, centred: true);
    }

    /// <summary>Draws a thin edge around a card.</summary>
    private void DrawEdge(SpriteBatch spriteBatch, Rectangle card, Color colour)
    {
        Rectangle edge = card;
        edge.Inflate(Edge, Edge);
        spriteBatch.Draw(_pixel, new Rectangle(edge.Left, edge.Top, edge.Width, Edge), colour);
        spriteBatch.Draw(_pixel, new Rectangle(edge.Left, edge.Bottom - Edge, edge.Width, Edge), colour);
        spriteBatch.Draw(_pixel, new Rectangle(edge.Left, edge.Top, Edge, edge.Height), colour);
        spriteBatch.Draw(_pixel, new Rectangle(edge.Right - Edge, edge.Top, Edge, edge.Height), colour);
    }
}
