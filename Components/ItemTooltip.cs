using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Items;

namespace LegendQuest.Components;

/// <summary>
/// The item tooltip: name in its rarity color, type, stats, description, what equipping it would
/// change (better in green, worse in red), warnings for the wearer, value, and the click action.
/// </summary>
/// <remarks>
/// Text comes from ItemReadout and GearComparison so every screen describes items the same way.
/// ShowItem or ShowText builds the rows once, and they're drawn until something else is shown, so a
/// screen only calls them when the hovered or selected item changes. The card sits to the right of
/// the slot if there's room, otherwise to the left, so it never covers the slot. It's the same plate,
/// font, rule under the name and short fade-in as the room's tooltip and the fight's hover card
/// (TipLook), with a thin edge in the rarity color. The card draws in a point-sampled batch and the
/// text in a linear one after.
/// </remarks>
public class ItemTooltip
{
    /// <summary>Card width, in screen pixels.</summary>
    private const int Width = 580;

    /// <summary>Height of a gap row, as a fraction of a line.</summary>
    private const float GapShare = 0.45f;

    /// <summary>Distance from the slot and from the screen edges, in screen pixels.</summary>
    private const int Beside = 12;
    private const int Margin = 16;

    /// <summary>Edge thickness and brightness of its rarity color.</summary>
    private const int EdgeThickness = 2;
    private const float EdgeBrightness = 0.7f;

    /// <summary>Uncommon and rare colors: green and blue, matching their rims in slots.png.</summary>
    private static readonly Color UncommonColour = new(142, 196, 92);
    private static readonly Color RareColour = new(110, 168, 240);

    /// <summary>Colors for better and worse stat changes.</summary>
    private static readonly Color BetterColour = new(142, 196, 92);
    private static readonly Color WorseColour = new(240, 114, 108);

    /// <summary>The card's rows, top to bottom. Null text means a gap.</summary>
    private readonly List<(string Text, Color Colour)> _rows = new();

    private readonly TipFade _fade = new();

    private Texture2D _panel;
    private Texture2D _pixel;
    private SpriteFont _font;
    private Color _edge;
    private int _height;

    /// <summary>Whether the card has anything to show.</summary>
    public bool Showing => _rows.Count > 0;

    /// <summary>Whether there's a rule under the name: only when a line follows it.</summary>
    private bool Ruled => _rows.Count > 1 && _rows[1].Text is not null;

    /// <summary>The name color for a rarity.</summary>
    public static Color RarityColour(Rarity rarity) => rarity switch
    {
        Rarity.Uncommon => UncommonColour,
        Rarity.Rare => RareColour,
        _ => Palette.Bone,
    };

    /// <summary>Loads the panel and the font.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the edge and the rule (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _panel = content.Load<Texture2D>(HudPlate.Asset);
        _font = content.Load<SpriteFont>(TipLook.Font);
        _pixel = pixel;
    }

    /// <summary>Clears the card so it doesn't show. The next thing shown fades in.</summary>
    public void Clear()
    {
        Empty();
        _fade.Hide();
    }

    /// <summary>Empties the rows for a rebuild. The fade carries on if the same thing is shown again.</summary>
    private void Empty()
    {
        _rows.Clear();
        _height = 0;
    }

    /// <summary>Shows an item on the card.</summary>
    /// <param name="item">The item.</param>
    /// <param name="wearer">Who would wear it, for warnings, or null.</param>
    /// <param name="compareIn">Slot to compare against on the wearer, or null to skip the comparison (already worn, or not wearable).</param>
    /// <param name="price">Value or price, like "WORTH 15 GOLD", or null.</param>
    /// <param name="action">Click action, like "CLICK  ·  PUT IT ON", or null.</param>
    public void ShowItem(ItemDefinition item, PartyMember wearer, EquipmentSlot? compareIn, string price, string action)
    {
        Empty();
        _edge = RarityColour(item.Rarity);

        Add(item.Name.ToUpperInvariant(), _edge);
        Add(ItemReadout.Kind(item), Palette.Note);

        IReadOnlyList<string> stats = ItemReadout.Stats(item);
        if (stats.Count > 0) AddGap();
        foreach (string line in stats) Add(line, Palette.Bone);

        AddGap();
        Add(item.Description, Palette.Narration);

        if (wearer is not null && compareIn is EquipmentSlot slot) AddComparison(item, wearer, slot);
        if (wearer is not null)
            foreach (string warning in GearComparison.Warnings(wearer, item)) Add(warning, Palette.Ember);

        if (price is not null || action is not null) AddGap();
        if (price is not null) Add(price, Palette.Gold);
        if (action is not null) Add(action, Palette.Torch);
    }

    /// <summary>Shows plain text for something that isn't an item, like an empty slot or a key item.</summary>
    /// <param name="title">Title, in capitals.</param>
    /// <param name="line">A description line, or null.</param>
    /// <param name="action">Click action, or null.</param>
    public void ShowText(string title, string line, string action)
    {
        Empty();
        _edge = Palette.Note;

        Add(title, Palette.Bone);
        if (line is not null) Add(line, Palette.Narration);
        if (action is not null) Add(action, Palette.Torch);
    }

    /// <summary>Draws the card and its edge beside a slot. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled batch.</param>
    /// <param name="slot">The slot it's for, in screen pixels.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCard(SpriteBatch spriteBatch, Rectangle slot, float alpha)
    {
        if (!Showing) return;

        // Fades in when what it shows changes. The rows are only rebuilt then, so they're the key.
        alpha *= _fade.Step(_rows[0].Text);
        Rectangle card = Place(slot);
        HudPlate.Draw(spriteBatch, _panel, card, alpha);
        if (Ruled) TipLook.DrawRule(spriteBatch, _pixel, card, _font.LineSpacing, alpha);

        Color edge = _edge * (EdgeBrightness * alpha);
        Rectangle line = card;
        line.Inflate(EdgeThickness, EdgeThickness);
        spriteBatch.Draw(_pixel, new Rectangle(line.Left, line.Top, line.Width, EdgeThickness), edge);
        spriteBatch.Draw(_pixel, new Rectangle(line.Left, line.Bottom - EdgeThickness, line.Width, EdgeThickness), edge);
        spriteBatch.Draw(_pixel, new Rectangle(line.Left, line.Top, EdgeThickness, line.Height), edge);
        spriteBatch.Draw(_pixel, new Rectangle(line.Right - EdgeThickness, line.Top, EdgeThickness, line.Height), edge);
    }

    /// <summary>Draws the card's text. Use a linear-sampled batch, after DrawCard.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled batch.</param>
    /// <param name="slot">The same slot passed to DrawCard.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, Rectangle slot, float alpha)
    {
        if (!Showing) return;

        alpha *= _fade.Shown;
        Rectangle card = Place(slot);
        float y = card.Top + TipLook.InsetY;
        for (int i = 0; i < _rows.Count; i++)
        {
            (string text, Color colour) = _rows[i];
            if (text is null)
            {
                y += _font.LineSpacing * GapShare;
                continue;
            }

            Text.Draw(spriteBatch, _font, text, card.Left + TipLook.InsetX, y, colour * alpha, Palette.Shadow * alpha);
            y += _font.LineSpacing + (i == 0 && Ruled ? TipLook.RuleRoom : 0);
        }
    }

    /// <summary>Adds the stat changes from equipping it over what's in that slot, each green or red.</summary>
    private void AddComparison(ItemDefinition item, PartyMember wearer, EquipmentSlot slot)
    {
        ItemDefinition worn = wearer.WornIn(slot);
        AddGap();
        Add(worn is null
            ? $"On {wearer.Name}, where nothing's worn"
            : $"Against {wearer.Name}'s {worn.Name}", Palette.Note);

        IReadOnlyList<GearChange> changes = GearComparison.Compare(wearer, item, slot);
        if (changes.Count == 0) Add("No change", Palette.Note);
        foreach (GearChange change in changes) Add(change.ToString(), change.Better ? BetterColour : WorseColour);
    }

    /// <summary>Adds text, wrapped to fit, and grows the card to match.</summary>
    private void Add(string text, Color colour)
    {
        foreach (string row in Text.Wrap(text, _font, Width - TipLook.InsetX * 2))
        {
            _rows.Add((row, colour));
            _height += _font.LineSpacing;
        }
    }

    /// <summary>Adds a gap, unless the card is empty.</summary>
    private void AddGap()
    {
        if (_rows.Count == 0) return;
        _rows.Add((null, Color.Transparent));
        _height += (int)MathF.Ceiling(_font.LineSpacing * GapShare);
    }

    /// <summary>The card's rectangle: right of the slot if there's room, else left, level with its top, kept on screen.</summary>
    private Rectangle Place(Rectangle slot)
    {
        int height = _height + TipLook.InsetY * 2 + (Ruled ? TipLook.RuleRoom : 0);
        int x = slot.Right + Beside;
        if (x + Width > LegendQuestGame.ScreenWidth - Margin) x = slot.Left - Beside - Width;
        int y = Math.Clamp(slot.Top, Margin, Math.Max(Margin, LegendQuestGame.ScreenHeight - Margin - height));
        return new Rectangle(x, y, Width, height);
    }
}
