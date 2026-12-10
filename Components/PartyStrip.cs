using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Components.Realtime;

namespace LegendQuest.Components;

/// <summary>
/// The party cards down the left side, under the place's name and the objective: face, name and HP
/// bar with its number for each member. The controlled character's card has the gold frame and
/// name, the card under the mouse lights up, and clicking a card switches control.
/// </summary>
/// <remarks>
/// A card is the same shape as an ally's row in a fight (PartyFrames): hud.png's portrait frame with
/// a plate beside it. Health is the same green as in a fight, and pulses when it's low. They're in
/// the top left, where the fight's frames go, so nothing of the HUD is on the floor while you walk.
/// A member has no conditions outside a fight, so there's nothing under the bar. The cards draw in a
/// point-sampled batch and the names and numbers in a linear one after.
/// </remarks>
public class PartyStrip
{
    /// <summary>Left edge and top of the first card, in screen pixels: under the plate with the place's name and the objective.</summary>
    public const int Left = 16;
    public const int Top = 98;

    /// <summary>Card size and the gap between cards.</summary>
    public const int CardWidth = 232;
    private const int CardHeight = PartyFrames.RowHeight;
    private const int CardGap = 4;

    /// <summary>Top offset of the HP bar on a card. Lower than in a fight, since there's no Focus bar under it.</summary>
    private const int HealthDrop = 36;

    /// <summary>Edge width around the controlled character's card and the card under the mouse, and the hovered edge's strength.</summary>
    private const int Edge = 2;
    private const float HoverStrength = 0.75f;

    /// <summary>Gap between the cards and something beside them (the Soul-Link sigil a scene shows).</summary>
    private const int BesideGap = 10;

    private Texture2D _panel;
    private Texture2D _hud;
    private Texture2D _pixel;
    private SpriteFont _font;
    private SpriteFont _small;

    /// <summary>Loads the plate, the portrait frames and the fonts, and makes the pixel for the bars.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice graphicsDevice)
    {
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _hud = content.Load<Texture2D>(CombatIcons.HudSheet);
        _font = content.Load<SpriteFont>(HudKit.WordsFont);
        _small = content.Load<SpriteFont>(HudKit.SmallFont);

        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    /// <summary>Disposes the pixel, since the content manager didn't make it.</summary>
    public void Unload() => _pixel?.Dispose();

    /// <summary>Draws the cards, faces and HP bars. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="party">Party members, in order.</param>
    /// <param name="figures">Their sprites, in the same order. The face comes from the recolored sheet or the imported picture.</param>
    /// <param name="leader">Index of the controlled character.</param>
    /// <param name="hovered">Index of the card under the mouse, or null.</param>
    /// <param name="clock">Time in seconds, for the low-health pulse.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCards(SpriteBatch spriteBatch, IReadOnlyList<PartyMember> party, IReadOnlyList<WalkerSprite> figures, int leader, int? hovered, float clock, float alpha)
    {
        for (int i = 0; i < party.Count; i++)
        {
            Rectangle card = Card(i);
            Rectangle plate = PartyFrames.PlateOf(card);
            HudPlate.Draw(spriteBatch, _panel, plate, alpha);
            if (i == leader) DrawEdge(spriteBatch, plate, Palette.Gold * alpha);
            else if (i == hovered) DrawEdge(spriteBatch, plate, Palette.Torch * (HoverStrength * alpha));

            Rectangle frame = PartyFrames.FaceFrame(card);
            spriteBatch.Draw(_hud, frame.Location.ToVector2(), CombatIcons.Piece(i == leader ? "portrait-current" : "portrait-party"), Color.White * alpha,
                0f, Vector2.Zero, PartyFrames.FaceScale, SpriteEffects.None, 0f);
            var portrait = new PortraitView(figures[i].Sheet, figures[i].Shape, figures[i].Art, party[i].Id);
            HudKit.Face(spriteBatch, portrait, PartyFrames.FaceWell(frame), HudKit.FaceTint(party[i].Hp <= 0, false) * alpha);

            float health = Health(party[i]);
            HudKit.Bar(spriteBatch, _pixel, HealthBar(card), health, HudKit.HealthFill(Palette.Health, health, clock), alpha);
        }
    }

    /// <summary>Draws each name and HP number on its card. Use a linear-sampled batch, after DrawCards.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="party">Party members, in order.</param>
    /// <param name="leader">Index of the controlled character.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawNames(SpriteBatch spriteBatch, IReadOnlyList<PartyMember> party, int leader, float alpha)
    {
        for (int i = 0; i < party.Count; i++)
        {
            Rectangle card = Card(i), bar = HealthBar(card);
            Color colour = i == leader ? Palette.Gold : Palette.Heading;
            Text.Draw(spriteBatch, _font, party[i].Name.ToUpperInvariant(), bar.X, card.Y + PartyFrames.NameDrop, colour * alpha, Palette.Shadow * alpha, width: bar.Width);
            string hp = party[i].Hp.ToString(CultureInfo.InvariantCulture) + " / " + party[i].MaxHp.ToString(CultureInfo.InvariantCulture);
            HudKit.Outlined(spriteBatch, _small, hp, bar.Center.ToVector2(), Color.White * alpha, alpha, align: 0.5f, middle: true);
        }
    }

    /// <summary>The card under the mouse.</summary>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    /// <param name="count">Party size.</param>
    /// <returns>Party index, or null if not over a card.</returns>
    public int? CardAt(Point mouse, int count)
    {
        for (int i = 0; i < count; i++)
            if (Card(i).Contains(mouse)) return i;
        return null;
    }

    /// <summary>Screen area the cards cover, for things that keep off them (the off-screen arrows).</summary>
    /// <param name="count">Party size.</param>
    public static Rectangle Area(int count) => new(Left, Top, CardWidth, Math.Max(0, count * (CardHeight + CardGap) - CardGap));

    /// <summary>Center of a card, for the proof run's fake mouse clicks.</summary>
    internal Point ProofCard(int index) => Card(index).Center;

    /// <summary>Top left for something of this height sitting beside the first two cards (you and the Soul-Bound), centered on the gap between them.</summary>
    /// <param name="height">Its height, in screen pixels.</param>
    public static Point Corner(int height) => new(Left + CardWidth + BesideGap, Top + CardHeight + CardGap / 2 - height / 2);

    /// <summary>A card's screen rectangle.</summary>
    private static Rectangle Card(int i) => new(Left, Top + i * (CardHeight + CardGap), CardWidth, CardHeight);

    /// <summary>The HP bar on a card.</summary>
    private static Rectangle HealthBar(Rectangle card)
    {
        Rectangle bar = PartyFrames.HealthBar(card);
        return new Rectangle(bar.X, card.Y + HealthDrop, bar.Width, PartyFrames.HealthHeight);
    }

    /// <summary>A member's health, 0 to 1.</summary>
    private static float Health(PartyMember member) => member.MaxHp > 0 ? MathHelper.Clamp((float)member.Hp / member.MaxHp, 0f, 1f) : 0f;

    /// <summary>Draws a border just outside a plate.</summary>
    private void DrawEdge(SpriteBatch spriteBatch, Rectangle plate, Color colour)
    {
        plate.Inflate(Edge, Edge);
        spriteBatch.Draw(_pixel, new Rectangle(plate.Left, plate.Top, plate.Width, Edge), colour);
        spriteBatch.Draw(_pixel, new Rectangle(plate.Left, plate.Bottom - Edge, plate.Width, Edge), colour);
        spriteBatch.Draw(_pixel, new Rectangle(plate.Left, plate.Top + Edge, Edge, plate.Height - Edge * 2), colour);
        spriteBatch.Draw(_pixel, new Rectangle(plate.Right - Edge, plate.Top + Edge, Edge, plate.Height - Edge * 2), colour);
    }
}
