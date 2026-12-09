using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;

namespace LegendQuest.Components;

/// <summary>
/// Loads the three combat sheets (ability icons, condition icons and hud.png), checks them against
/// CombatIcons, and draws pieces, icons and portrait faces from them.
/// </summary>
/// <remarks>
/// Shared by the hotbar, turn order and active-character frame so they all draw the same way.
/// Pixel art, so use a point-sampled batch.
/// </remarks>
public class CombatArt
{
    /// <summary>Face crop on a standard character sheet (head and shoulders, front-facing). Same size as a portrait slot.</summary>
    public static readonly Rectangle Bust = new(4, 3, 24, 26);

    /// <summary>Ability icon sheet.</summary>
    public Texture2D Abilities { get; private set; }

    /// <summary>Condition icon sheet.</summary>
    public Texture2D Conditions { get; private set; }

    /// <summary>hud.png: frames, pips, bars, sigil, rings and projectiles.</summary>
    public Texture2D Hud { get; private set; }

    /// <summary>Loads the three sheets and checks their sizes against CombatIcons.</summary>
    public void LoadContent(ContentManager content)
    {
        Abilities = Load(content, CombatIcons.AbilitySheet);
        Conditions = Load(content, CombatIcons.ConditionSheet);
        Hud = Load(content, CombatIcons.HudSheet);
    }

    /// <summary>Draws a named piece of hud.png with its top left at a point.</summary>
    /// <param name="spriteBatch">Point-sampled, deferred batch.</param>
    /// <param name="piece">Piece name.</param>
    /// <param name="at">Top left, in screen pixels.</param>
    /// <param name="scale">Draw scale.</param>
    /// <param name="colour">Tint.</param>
    /// <param name="frame">Frame index, for pieces with more than one.</param>
    public void Piece(SpriteBatch spriteBatch, string piece, Vector2 at, float scale, Color colour, int frame = 0) =>
        spriteBatch.Draw(Hud, at, CombatIcons.Piece(piece, frame), colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

    /// <summary>Draws an ability icon.</summary>
    /// <param name="spriteBatch">Point-sampled, deferred batch.</param>
    /// <param name="source">Icon rectangle on the ability sheet (CombatIcons.Ability).</param>
    /// <param name="at">Top left, in screen pixels.</param>
    /// <param name="scale">Draw scale.</param>
    /// <param name="colour">Tint: white, or grey if it can't be used.</param>
    public void Ability(SpriteBatch spriteBatch, Rectangle source, Vector2 at, float scale, Color colour) =>
        spriteBatch.Draw(Abilities, at, source, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

    /// <summary>Draws a condition icon.</summary>
    public void Condition(SpriteBatch spriteBatch, ConditionId condition, Vector2 at, float scale, float alpha) =>
        spriteBatch.Draw(Conditions, at, CombatIcons.Condition(condition), Color.White * alpha, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

    /// <summary>Returns the face rectangle on a character's sheet, in the sheet's texels.</summary>
    /// <param name="shape">The sheet's frame shape.</param>
    /// <param name="sheet">The sheet. A painted creature's has four texels per art pixel.</param>
    public static Rectangle FaceOf(WalkerShape shape, Texture2D sheet)
    {
        if (shape.Frame == WalkerShape.Person.Frame) return Bust;

        int texels = WalkerSprite.TexelsOf(sheet, shape);
        int width = (int)shape.Figure.X;
        int height = Math.Min((int)shape.Figure.Y, width * Bust.Height / Bust.Width);
        int left = (int)(shape.Feet.X - shape.Figure.X / 2f);
        int top = (int)(shape.Feet.Y - shape.Figure.Y);
        return new Rectangle(left * texels, top * texels, width * texels, height * texels);
    }

    /// <summary>Loads one sheet and checks its size.</summary>
    private static Texture2D Load(ContentManager content, string asset)
    {
        var sheet = content.Load<Texture2D>(asset);
        CombatIcons.CheckSheet(asset, sheet);
        return sheet;
    }
}
