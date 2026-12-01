using System.Collections.Generic;

namespace LegendQuest.World;

/// <summary>
/// A min-heap: items go in with a priority and the lowest comes out first. Used as A*'s open list.
/// </summary>
/// <remarks>
/// A standard binary heap in a list: children of i are at 2i + 1 and 2i + 2, and an entry is never
/// bigger than its children. Push and pop each walk up or down the tree once. Not from a course tutorial.
/// </remarks>
/// <typeparam name="T">The item type.</typeparam>
public class BinaryHeap<T>
{
    private readonly List<(T Item, float Priority)> _entries = new();

    /// <summary>Number of items.</summary>
    public int Count => _entries.Count;

    /// <summary>Adds an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="priority">Lower comes out first.</param>
    public void Push(T item, float priority)
    {
        _entries.Add((item, priority));

        // Sift up until the parent isn't bigger.
        int i = _entries.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (_entries[parent].Priority <= _entries[i].Priority) break;
            (_entries[parent], _entries[i]) = (_entries[i], _entries[parent]);
            i = parent;
        }
    }

    /// <summary>Removes the item with the lowest priority.</summary>
    /// <returns>The item. Check Count first.</returns>
    public T Pop()
    {
        T top = _entries[0].Item;

        int last = _entries.Count - 1;
        _entries[0] = _entries[last];
        _entries.RemoveAt(last);

        // Sift down, swapping with the smaller child, until neither child is smaller.
        int i = 0;
        while (true)
        {
            int left = 2 * i + 1, right = left + 1, smallest = i;
            if (left < _entries.Count && _entries[left].Priority < _entries[smallest].Priority) smallest = left;
            if (right < _entries.Count && _entries[right].Priority < _entries[smallest].Priority) smallest = right;
            if (smallest == i) break;
            (_entries[smallest], _entries[i]) = (_entries[i], _entries[smallest]);
            i = smallest;
        }

        return top;
    }
}
