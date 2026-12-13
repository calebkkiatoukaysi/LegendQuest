using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using LegendQuest.Components;

namespace LegendQuest.World;

/// <summary>
/// Self-test checks for the words over a room: how OverheadSpace keeps them clear of the HUD and of
/// each other, and how a toast breaks a list into rows. Runs headless as part of --simulate selftest.
/// </summary>
public static class OverheadSelfTests
{
    /// <summary>A 1600 by 900 screen with 24 px margins and a 94 px band across the top, the party cards at the top left, and a toast.</summary>
    private static readonly Rectangle Open = new(24, 94, 1552, 782);
    private static readonly Rectangle Cards = new(16, 98, 232, 300);
    private static readonly Rectangle ToastArea = new(500, 102, 600, 200);

    /// <summary>Checks the layout rules and the toast's rows.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool Layout()
    {
        var problems = new List<string>();
        var space = new OverheadSpace();

        // A line over a plaque moves up past it, a gap above.
        space.Begin(Open, Cards, Array.Empty<Rectangle>());
        var plaque = new Rectangle(700, 400, 300, 40);
        if (!space.Pin(ref plaque)) problems.Add("a plaque in the open was hidden");
        Rectangle? line = space.Fit(new Rectangle(750, 420, 200, 60));
        if (line is not Rectangle up || up.Bottom != plaque.Top - OverheadSpace.Gap) problems.Add($"a line on a plaque should sit just above it, got {line}");

        // A name on the line and the plaque goes above both, and the next one above that.
        Rectangle? name = space.Fit(new Rectangle(760, 430, 180, 40));
        if (name is not Rectangle over || line is Rectangle under && over.Intersects(under) || name?.Intersects(plaque) == true)
            problems.Add($"a name on a line and a plaque should clear both, got {name}");

        // One that would have to move past its reach is dropped.
        if (space.Fit(new Rectangle(720, 410, 250, 40), reach: 60) is Rectangle far) problems.Add($"a name that had to move past its reach was kept at {far}");

        // Beside a tall narrow post, going round the side is nearer than going over it.
        space.Begin(Open, Cards, Array.Empty<Rectangle>());
        var post = new Rectangle(800, 300, 40, 200);
        space.Pin(ref post);
        if (space.Fit(new Rectangle(780, 400, 200, 60)) is not Rectangle aside || aside.X != post.Right + OverheadSpace.Gap || aside.Y != 400)
            problems.Add("a line on a narrow post should move just past its side");

        // One whose only way clear is into the band across the top is dropped.
        space.Begin(Open, Cards, Array.Empty<Rectangle>());
        var high = new Rectangle(Open.Left, 110, Open.Width, 40);
        space.Pin(ref high);
        if (space.Fit(new Rectangle(950, 120, 200, 60)) is Rectangle top) problems.Add($"a line pushed into the top band was kept at {top}");

        // Anything on the cards moves right past them, pinned or floating.
        space.Begin(Open, Cards, Array.Empty<Rectangle>());
        var behind = new Rectangle(100, 300, 260, 40);
        space.Pin(ref behind);
        if (behind.Left < Cards.Right + OverheadSpace.CardsGap) problems.Add($"a plaque under the cards wasn't moved right of them: {behind}");
        if (space.Fit(new Rectangle(30, 200, 160, 40)) is Rectangle by && by.Left < Cards.Right + OverheadSpace.CardsGap)
            problems.Add($"a name under the cards wasn't moved right of them: {by}");

        // Something off the screen's edge is pulled on.
        var edge = new Rectangle(1500, 500, 300, 40);
        space.Pin(ref edge);
        if (edge.Right > Open.Right) problems.Add($"a plaque past the right edge wasn't pulled on screen: {edge}");

        // Under a toast: a pinned thing is hidden and a floating one dropped.
        space.Begin(Open, Cards, new[] { ToastArea });
        var hidden = new Rectangle(600, 250, 300, 40);
        if (space.Pin(ref hidden)) problems.Add("a plaque under the toast was shown");
        if (space.Fit(new Rectangle(700, 280, 200, 60), reach: 120) is Rectangle covered) problems.Add($"a line under the toast with nowhere near to go was kept at {covered}");
        if (space.Fit(new Rectangle(700, 500, 200, 60)) is null) problems.Add("a line clear of the toast was dropped");

        CheckRows(problems);

        Console.WriteLine(problems.Count == 0
            ? "Overheads: words over a room keep off the HUD and each other, and a toast's list never starts or ends a row with a dot."
            : "Overheads FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    /// <summary>A toast's list of keys breaks between items, never next to a dot.</summary>
    private static void CheckRows(List<string> problems)
    {
        // Ten pixels a letter, rows 300 wide: two or three items fit on a row.
        static float Measure(string s) => s.Length * 10f;
        List<string> rows = Toast.Rows("WASD OR CLICK TO WALK  ·  E TO TALK  ·  ALT SHOWS ALL  ·  M FOR THE MAP", 300f, Measure, s => Words(s, 300f, Measure));
        foreach (string row in rows)
        {
            string trimmed = row.Trim();
            if (trimmed.StartsWith('·') || trimmed.EndsWith('·')) problems.Add($"a toast row starts or ends with a dot: \"{row}\"");
            if (Measure(row) > 300f) problems.Add($"a toast row is wider than the toast: \"{row}\"");
        }
        if (string.Join("  ·  ", rows) != "WASD OR CLICK TO WALK  ·  E TO TALK  ·  ALT SHOWS ALL  ·  M FOR THE MAP")
            problems.Add("a toast's list lost or split an item: " + string.Join(" / ", rows));

        // Words with no dots still wrap by word.
        if (Toast.Rows("A CHEST WITH FOURTEEN GOLD AND A POTION", 200f, Measure, s => Words(s, 200f, Measure)).Count < 2)
            problems.Add("a long toast with no list didn't wrap");
    }

    /// <summary>Word wrap by a measure, like Text.Wrap.</summary>
    private static List<string> Words(string text, float width, Func<string, float> measure)
    {
        var rows = new List<string>();
        var row = new StringBuilder();
        foreach (string word in text.Split(' '))
        {
            string tried = row.Length == 0 ? word : row + " " + word;
            if (row.Length > 0 && measure(tried) > width)
            {
                rows.Add(row.ToString());
                row.Clear().Append(word);
            }
            else
            {
                row.Clear().Append(tried);
            }
        }
        if (row.Length > 0) rows.Add(row.ToString());
        return rows;
    }
}
