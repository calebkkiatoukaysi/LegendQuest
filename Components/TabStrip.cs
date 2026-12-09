using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.StateManagement;

namespace LegendQuest.Components;

/// <summary>
/// A row of tabs, with the keys that switch them drawn as key caps at its ends. Used by HOW TO
/// PLAY, the inventory, the zone map and character creation, so tabs look the same everywhere.
/// </summary>
/// <remarks>
/// Each tab is a button plate. The open one stays lit in gold with a gold bar under it and its name
/// bright. One the mouse is on glows pale. One the keys are on gets a gold frame round it. The rest
/// are quiet, with their names in the note color. A screen whose keys switch tabs directly just
/// calls Update and listens to Picked; character creation hands the plates to its menu instead
/// (Plates), so the keys can walk onto a tab like any other entry.
/// </remarks>
public class TabStrip
{
    /// <summary>Gap between tabs, and between the strip and the key caps at its ends, in screen pixels.</summary>
    private const int TabGap = Ui.Tight;
    private const int KeyGap = Ui.Small;

    /// <summary>Size of a tab's name as a fraction of the font, and the padding each side of the widest name when the tabs size themselves.</summary>
    private const float NameScale = 0.7f;
    private const int NamePadding = 26;

    /// <summary>The bar under the open tab: its gap below the plate, and how far it's inset from the plate's ends.</summary>
    private const int BarGap = 6;
    private const int BarInset = 9;

    /// <summary>The frame round the tab the keys are on: how far outside the plate it sits, and its thickness.</summary>
    private const int FocusGap = 2;
    private const int FocusWidth = 2;

    private readonly List<ButtonSprite> _tabs = new();
    private readonly string[] _before;
    private readonly string[] _after;
    private readonly int _tabWidth;
    private readonly KeyCaps _keys = new();

    private Texture2D _pixel;
    private Vector2 _beforeAt;
    private Vector2 _afterAt;

    /// <summary>Which tab is open.</summary>
    public int Open { get; set; }

    /// <summary>Opacity, 0 to 1. Screens fade it with their transition.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>Raised when a tab that isn't open is clicked, with its index.</summary>
    public event Action<int> Picked;

    /// <summary>The tabs' plates, for a menu that wants the keys to reach them.</summary>
    public IReadOnlyList<ButtonSprite> Plates => _tabs;

    /// <summary>Height of the strip on screen: a tab and the bar under it.</summary>
    public static int Height => Ui.RowHeight + BarGap + Ui.Marker;

    /// <summary>Creates a strip.</summary>
    /// <param name="names">The tabs' names, left to right.</param>
    /// <param name="before">Keys that go back a tab, drawn before the strip, or null.</param>
    /// <param name="after">Keys that go on a tab, drawn after it, or null.</param>
    /// <param name="tabWidth">Width of every tab, or 0 to fit the widest name.</param>
    public TabStrip(IReadOnlyList<string> names, string[] before = null, string[] after = null, int tabWidth = 0)
    {
        _before = before ?? Array.Empty<string>();
        _after = after ?? Array.Empty<string>();
        _tabWidth = tabWidth;
        for (int i = 0; i < names.Count; i++)
        {
            int index = i;
            var tab = new ButtonSprite(names[i], Vector2.Zero, Palette.Bone) { Quiet = true };
            tab.Clicked += () =>
            {
                if (index != Open) Picked?.Invoke(index);
            };
            _tabs.Add(tab);
        }
    }

    /// <summary>Loads the plates and key caps, and sizes every tab the same.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the bar and frame (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _pixel = pixel;
        _keys.LoadContent(content);

        SpriteFont font = content.Load<SpriteFont>("spectral-ui");
        float widest = 0f;
        foreach (ButtonSprite tab in _tabs) widest = MathF.Max(widest, font.MeasureString(tab.Label).X);
        int width = _tabWidth > 0 ? _tabWidth : (int)MathF.Ceiling(widest * NameScale) + NamePadding * 2;

        // Every name is the same size: as big as the widest one allows.
        float scale = MathF.Min(NameScale, (width - ButtonSprite.RimInset * 2f) / widest);
        foreach (ButtonSprite tab in _tabs)
        {
            tab.Size = new Point(width, Ui.RowHeight);
            tab.LabelScale = scale;
            tab.LabelInset = ButtonSprite.RimInset;
            tab.LoadContent(content);
        }
    }

    /// <summary>Total width of the strip on screen, key caps included.</summary>
    public float Width()
    {
        float tabs = _tabs.Count * _tabs[0].Size.X + (_tabs.Count - 1) * TabGap;
        float before = _before.Length > 0 ? _keys.Measure(_before) + KeyGap : 0f;
        float after = _after.Length > 0 ? _keys.Measure(_after) + KeyGap : 0f;
        return before + tabs + after;
    }

    /// <summary>Places the strip, with its tabs centered on a point. Call after LoadContent.</summary>
    /// <param name="centreX">Center of the tabs, in screen pixels. The key caps go either side.</param>
    /// <param name="top">Top of the tabs.</param>
    public void LayOut(float centreX, float top)
    {
        int width = _tabs[0].Size.X;
        float tabs = _tabs.Count * width + (_tabs.Count - 1) * TabGap;
        float left = MathF.Round(centreX - tabs / 2f);
        for (int i = 0; i < _tabs.Count; i++)
            _tabs[i].Center = new Vector2(left + i * (width + TabGap) + width / 2f, top + Ui.RowHeight / 2f);

        float capTop = top + (Ui.RowHeight - KeyCaps.Height) / 2f;
        _beforeAt = new Vector2(left - KeyGap - _keys.Measure(_before), capTop);
        _afterAt = new Vector2(left + tabs + KeyGap, capTop);
    }

    /// <summary>Updates the tabs' glow and checks for a click. Not for a strip whose plates a menu updates.</summary>
    public void Update(GameTime gameTime, InputState input)
    {
        foreach (ButtonSprite tab in _tabs) tab.Update(gameTime, input);
    }

    /// <summary>Clears any hover or half-finished click, when the screen gets focus back.</summary>
    public void Reset()
    {
        foreach (ButtonSprite tab in _tabs) tab.Reset();
    }

    /// <summary>Draws the plates, the bar under the open tab, the frame round a focused one, and the key caps. Use a point-sampled batch, before DrawLabels.</summary>
    public void DrawPlates(GameTime gameTime, SpriteBatch spriteBatch)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            ButtonSprite tab = _tabs[i];
            bool open = i == Open;
            tab.Lit = open;
            tab.Accent = open ? Palette.Torch : Palette.Bone;
            tab.Opacity = Opacity;
            tab.DrawPlate(gameTime, spriteBatch);

            Rectangle plate = tab.Bounds;
            if (open)
            {
                var bar = new Rectangle(plate.Left + BarInset, plate.Bottom + BarGap, plate.Width - BarInset * 2, Ui.Marker);
                spriteBatch.Draw(_pixel, bar, null, Palette.Trim * Opacity, 0f, Vector2.Zero, SpriteEffects.None, Layers.ButtonAccent);
            }
            if (tab.Focused) DrawFocus(spriteBatch, plate);
        }

        if (_before.Length > 0) _keys.DrawCaps(spriteBatch, _before, _beforeAt, Opacity);
        if (_after.Length > 0) _keys.DrawCaps(spriteBatch, _after, _afterAt, Opacity);
    }

    /// <summary>Draws the tabs' names and the letters on the key caps. Use a linear-sampled batch, after DrawPlates.</summary>
    public void DrawLabels(SpriteBatch spriteBatch)
    {
        foreach (ButtonSprite tab in _tabs) tab.DrawLabel(spriteBatch);
        if (_before.Length > 0) _keys.DrawLetters(spriteBatch, _before, _beforeAt, Opacity);
        if (_after.Length > 0) _keys.DrawLetters(spriteBatch, _after, _afterAt, Opacity);
    }

    /// <summary>Draws the gold frame round the tab the keys are on, just outside its plate.</summary>
    private void DrawFocus(SpriteBatch spriteBatch, Rectangle plate)
    {
        plate.Inflate(FocusGap + FocusWidth, FocusGap + FocusWidth);
        Color colour = Palette.Gold * Opacity;
        Line(spriteBatch, new Rectangle(plate.Left, plate.Top, plate.Width, FocusWidth), colour);
        Line(spriteBatch, new Rectangle(plate.Left, plate.Bottom - FocusWidth, plate.Width, FocusWidth), colour);
        Line(spriteBatch, new Rectangle(plate.Left, plate.Top, FocusWidth, plate.Height), colour);
        Line(spriteBatch, new Rectangle(plate.Right - FocusWidth, plate.Top, FocusWidth, plate.Height), colour);
    }

    /// <summary>Fills a thin rectangle on the accent layer.</summary>
    private void Line(SpriteBatch spriteBatch, Rectangle area, Color colour) =>
        spriteBatch.Draw(_pixel, area, null, colour, 0f, Vector2.Zero, SpriteEffects.None, Layers.ButtonAccent);
}
