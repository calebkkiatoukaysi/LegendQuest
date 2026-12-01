using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// A grid of item slots, like the bag or a shop. Each slot shows an icon, a count in the corner, and
/// an optional label under it (like a price). Extra rows scroll, with a scroll bar.
/// </summary>
/// <remarks>
/// It only lays out and draws. The screen fills it and decides what clicks do. Slots are indexed
/// left to right, top to bottom. The screen tracks the keyboard selection: Step moves it, Reveal
/// scrolls to it, and EnterFrom picks where it lands when coming in from the side. Cells draw in a
/// point-sampled batch and text in a linear one after.
/// </remarks>
public class ItemGrid
{
    /// <summary>Gap between slots, in screen pixels.</summary>
    private const int Gap = 4;

    /// <summary>Scroll bar width and its gap from the slots, in screen pixels.</summary>
    private const int BarWidth = 4;
    private const int BarGap = 8;

    /// <summary>Count text inset from the slot's right edge, and its height above the bottom, in screen pixels.</summary>
    private const float CountInset = 6f;
    private const float CountRise = 30f;

    /// <summary>Gap between a slot and its label, in screen pixels.</summary>
    private const float LabelDrop = 2f;

    /// <summary>Icon opacity for a greyed-out slot.</summary>
    private const float DimAlpha = 0.4f;

    /// <summary>Scroll bar track and thumb colors.</summary>
    private static readonly Color BarTrack = new(48, 42, 108);
    private static readonly Color BarThumb = new(246, 198, 96);

    private readonly List<GridEntry> _entries = new();
    private readonly Point _origin;
    private readonly int _columns;
    private readonly int _rows;
    private readonly int _labelHeight;

    private Texture2D _pixel;

    /// <summary>Creates a grid.</summary>
    /// <param name="origin">Top left of the first slot, in screen pixels.</param>
    /// <param name="columns">Slots across.</param>
    /// <param name="rows">Visible rows. More will scroll.</param>
    /// <param name="labelHeight">Space under each slot for a label, in screen pixels, or 0 for none.</param>
    public ItemGrid(Point origin, int columns, int rows, int labelHeight)
    {
        _origin = origin;
        _columns = columns;
        _rows = rows;
        _labelHeight = labelHeight;
    }

    /// <summary>Number of filled slots.</summary>
    public int Count => _entries.Count;

    /// <summary>First visible row.</summary>
    public int Scroll { get; private set; }

    /// <summary>The visible slot area including labels, in screen pixels.</summary>
    public Rectangle Bounds => new(_origin.X, _origin.Y, WidthOf(_columns), _rows * RowPitch - Gap);

    /// <summary>Vertical distance between rows, labels included.</summary>
    private int RowPitch => ItemIcons.Size + _labelHeight + Gap;

    /// <summary>Total rows, never fewer than the visible rows.</summary>
    private int TotalRows => Math.Max(_rows, (_entries.Count + _columns - 1) / _columns);

    /// <summary>Width of a grid with this many columns, so a screen can center it before creating it.</summary>
    /// <param name="columns">Slots across.</param>
    /// <returns>Width in screen pixels.</returns>
    public static int WidthOf(int columns) => columns * ItemIcons.Size + (columns - 1) * Gap;

    /// <summary>Sets the pixel used for the scroll bar.</summary>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    public void LoadContent(Texture2D pixel) => _pixel = pixel;

    /// <summary>Replaces the grid's contents. Keeps the scroll position if it's still valid.</summary>
    /// <param name="entries">Entries, in order.</param>
    public void Fill(IEnumerable<GridEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries);
        Scroll = Math.Clamp(Scroll, 0, TotalRows - _rows);
    }

    /// <summary>A slot's screen rectangle at the current scroll. Can be outside Bounds when scrolled out of view.</summary>
    /// <param name="index">Slot index, from 0.</param>
    public Rectangle CellAt(int index)
    {
        int column = index % _columns, row = index / _columns - Scroll;
        return new Rectangle(_origin.X + column * (ItemIcons.Size + Gap), _origin.Y + row * RowPitch, ItemIcons.Size, ItemIcons.Size);
    }

    /// <summary>The filled, visible slot under a point.</summary>
    /// <param name="point">Screen position (the mouse).</param>
    /// <returns>Slot index, or -1 for none.</returns>
    public int IndexAt(Point point)
    {
        if (!Bounds.Contains(point)) return -1;
        for (int i = Scroll * _columns; i < _entries.Count && i < (Scroll + _rows) * _columns; i++)
            if (CellAt(i).Contains(point)) return i;
        return -1;
    }

    /// <summary>Scrolls by some rows, clamped to the content.</summary>
    /// <param name="rows">Positive scrolls down, negative up.</param>
    public void ScrollBy(int rows) => Scroll = Math.Clamp(Scroll + rows, 0, TotalRows - _rows);

    /// <summary>Scrolls just enough to show a slot.</summary>
    /// <param name="index">Slot index.</param>
    public void Reveal(int index)
    {
        int row = index / _columns;
        if (row < Scroll) Scroll = row;
        else if (row >= Scroll + _rows) Scroll = row - _rows + 1;
    }

    /// <summary>The slot one step from another: a column across, a row down, or both.</summary>
    /// <remarks>Moving down onto a short last row lands on the last slot, so the selection never hits an empty slot.</remarks>
    /// <param name="index">Starting slot.</param>
    /// <param name="across">-1 left, 1 right, 0 neither.</param>
    /// <param name="down">-1 up, 1 down, 0 neither.</param>
    /// <returns>The slot, or -1 if the step leaves the grid, so the screen can move the selection elsewhere.</returns>
    public int Step(int index, int across, int down)
    {
        int column = index % _columns + across, row = index / _columns + down;
        if (column < 0 || column >= _columns || row < 0) return -1;

        int next = row * _columns + column;
        if (next < _entries.Count) return next;
        return down > 0 && row * _columns < _entries.Count ? _entries.Count - 1 : -1;
    }

    /// <summary>Where the selection lands when coming into the grid from the side: the visible row closest to it, on the edge it came in from.</summary>
    /// <param name="y">Screen y it came from, in screen pixels.</param>
    /// <param name="fromLeft">True to land in the first column, false for the last.</param>
    /// <returns>Slot index, or -1 if the grid is empty.</returns>
    public int EnterFrom(float y, bool fromLeft)
    {
        if (_entries.Count == 0) return -1;

        int row = Scroll + Math.Clamp((int)((y - _origin.Y) / RowPitch), 0, _rows - 1);
        int first = row * _columns;
        if (first >= _entries.Count) return _entries.Count - 1;
        return fromLeft ? first : Math.Min(first + _columns - 1, _entries.Count - 1);
    }

    /// <summary>Draws every visible slot (empty ones too), the items, and the scroll bar if needed. Use a point-sampled, deferred batch.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="icons">Icons and wells.</param>
    /// <param name="focused">Highlighted slot (keyboard or mouse), or -1.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawCells(SpriteBatch spriteBatch, ItemIcons icons, int focused, float alpha)
    {
        for (int i = Scroll * _columns; i < (Scroll + _rows) * _columns; i++)
        {
            Rectangle cell = CellAt(i);
            icons.DrawWell(spriteBatch, cell, i == focused && i < _entries.Count ? WellLook.Hover : WellLook.Plain, alpha);
            if (i < _entries.Count) icons.DrawItem(spriteBatch, cell, _entries[i].Item, alpha * (_entries[i].Dim ? DimAlpha : 1f));
        }

        if (TotalRows <= _rows) return;

        Rectangle bounds = Bounds;
        var track = new Rectangle(bounds.Right + BarGap, bounds.Top, BarWidth, bounds.Height);
        int thumbTop = track.Top + track.Height * Scroll / TotalRows;
        int thumbHeight = track.Height * _rows / TotalRows;
        spriteBatch.Draw(_pixel, track, BarTrack * alpha);
        spriteBatch.Draw(_pixel, new Rectangle(track.X, thumbTop, BarWidth, thumbHeight), BarThumb * alpha);
    }

    /// <summary>Draws the stack counts and the labels. Use a linear-sampled batch, after DrawCells.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="font">Font to use (the detail font).</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawWords(SpriteBatch spriteBatch, SpriteFont font, float alpha)
    {
        for (int i = Scroll * _columns; i < _entries.Count && i < (Scroll + _rows) * _columns; i++)
        {
            GridEntry entry = _entries[i];
            Rectangle cell = CellAt(i);
            if (entry.Count > 1)
                Text.Draw(spriteBatch, font, entry.Count.ToString(CultureInfo.InvariantCulture), cell.Right - CountInset, cell.Bottom - CountRise,
                    Palette.Bone * alpha, Palette.Shadow * alpha, rightAligned: true);
            if (_labelHeight > 0 && entry.Label is not null)
                Text.Draw(spriteBatch, font, entry.Label, cell.Center.X, cell.Bottom + LabelDrop, entry.LabelColour * alpha, Palette.Shadow * alpha, centred: true);
        }
    }
}
