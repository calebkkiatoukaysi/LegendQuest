using System;
using LegendQuest.Components.Realtime;
using Microsoft.Xna.Framework;
using Vector2 = System.Numerics.Vector2;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// Self-test checks for how a fight looks that can be worked out without a window: two attackers on
/// one foe not standing in a column where one hides the other, the HUD's face and head read off the
/// sheet a fighter is drawn with, and times in the HUD's lines written like its timers.
/// </summary>
internal static partial class SelfTests
{
    /// <summary>Runs every layout check and prints a line for each.</summary>
    public static bool Layout()
    {
        Console.WriteLine();
        Console.WriteLine("Layout: where fighters stand and what the fight HUD reads off their sprites.");
        bool passed = true;
        foreach ((string name, Func<string> check) in LayoutChecks)
        {
            string problem;
            try
            {
                problem = check();
            }
            catch (Exception fault)
            {
                problem = $"threw {fault.GetType().Name}: {fault.Message}";
            }
            passed &= problem is null;
            Console.WriteLine($"  {name}: {(problem is null ? "ok" : "FAIL (" + problem + ")")}");
        }
        return passed;
    }

    /// <summary>The checks, by name.</summary>
    private static readonly (string Name, Func<string> Check)[] LayoutChecks =
    {
        ("A second attacker doesn't walk into a column with the first", SecondAttackerFlanks),
        ("Two in a column on one foe spread out", ColumnSpreads),
        ("A support's time reads like the timers", SupportTimeReads),
        ("A sheet's head is its figure's top, not a staff tip", SheetHeadTop),
        ("A sheet's bust is cut around its head", SheetBustOnHead),
    };

    /// <summary>A scripted fight against one footman in the middle of the floor, with you and the Soul-Bound both run by the party AI.</summary>
    private static (Battle Battle, Fighter Me, Fighter Friend, Fighter Foe) OneFoe()
    {
        var encounter = new EncounterDefinition
        {
            Id = "selftest-one", Name = "Self-test", ExpectedLevel = 5,
            Foes = new[] { new EncounterFoe("hollowed-footman", null, Slot.Of(Side.Foes, 1)) },
        };
        var (battle, me, friend, foe) = Scripted(ClassId.Fighter, encounter, aiDrivesYou: true);
        foe.Position = battle.Arena.Middle;
        me.Hp = me.MaxHp;
        friend.Hp = friend.MaxHp;
        return (battle, me, friend, foe);
    }

    /// <summary>You stand level with the footman. The Soul-Bound walks up from behind you and must pick a spot out of your column.</summary>
    private static string SecondAttackerFlanks()
    {
        var (battle, me, friend, foe) = OneFoe();
        me.Position = foe.Position - new Vector2(Ranges.Melee * 0.85f, 0f);
        friend.Position = me.Position - new Vector2(60f, -10f);
        for (int until = battle.NowMs + 3000; battle.NowMs < until && battle.Outcome == FightOutcome.Ongoing; battle.Step())
        {
            if (friend.Goal is not Vector2 goal || friend.Target != foe) continue;
            Vector2 mine = me.Goal ?? me.Position;
            return Battle.InColumn(goal, mine) ? $"the Soul-Bound heads to {goal.X:F0},{goal.Y:F0}, in a column with you at {mine.X:F0},{mine.Y:F0}" : null;
        }
        return "the Soul-Bound never set off for the footman";
    }

    /// <summary>You and the Soul-Bound both in reach of the footman, one a lane in front of the other. Within 3 s one moves out of the column.</summary>
    private static string ColumnSpreads()
    {
        var (battle, me, friend, foe) = OneFoe();
        me.Position = foe.Position - new Vector2(Ranges.Melee * 0.85f, 0f);
        friend.Position = me.Position + new Vector2(2f, 22f);
        Run(battle, 3000);
        return Battle.InColumn(me.Position, friend.Position)
            ? $"still in a column after 3 s: you at {me.Position.X:F0},{me.Position.Y:F0}, the Soul-Bound at {friend.Position.X:F0},{friend.Position.Y:F0}" : null;
    }

    private static string SupportTimeReads()
    {
        string line = HudKit.Caps("A net over one Gull: Restrained 4 s");
        if (line != "A NET OVER ONE GULL: RESTRAINED 4s") return $"reads \"{line}\"";
        string plain = HudKit.Caps("Watch crossbows: 1d6 to a raider");
        return plain == "WATCH CROSSBOWS: 1D6 TO A RAIDER" ? null : $"a line with no time reads \"{plain}\"";
    }

    /// <summary>A 60 by 80 frame: a 20-wide head from row 20, a body under it, and a 2-wide staff beside it reaching up to row 4.</summary>
    private static XnaColor[] Figure(out Point frame)
    {
        const int Wide = 60, Tall = 80;
        frame = new Point(Wide, Tall);
        var pixels = new XnaColor[Wide * Tall];
        void Fill(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++) pixels[y * Wide + x] = XnaColor.White;
        }
        Fill(20, 20, 40, 38);
        Fill(16, 38, 44, 78);
        Fill(48, 4, 50, 60);
        return pixels;
    }

    private static string SheetHeadTop()
    {
        XnaColor[] pixels = Figure(out Point frame);
        int top = SheetFigure.Tops(pixels, frame.X, frame, 1, 1)[0];
        return top == 20 ? null : $"top at row {top}, not the head's 20";
    }

    private static string SheetBustOnHead()
    {
        XnaColor[] pixels = Figure(out Point frame);
        Rectangle bust = SheetFigure.BustArea(pixels, frame, new Point(24, 26), 1);
        if (bust.IsEmpty) return "no bust";
        if (bust.Top > 20 || bust.Top < 16) return $"starts at row {bust.Top}, not just above the head at 20";
        if (Math.Abs(bust.Center.X - 30) > 1) return $"centred on x {bust.Center.X}, not the head's 30";
        if (bust.Left > 20 || bust.Right < 40) return $"cuts the head: {bust}";
        return Math.Abs(bust.Width * 26 - bust.Height * 24) <= 26 ? null : $"{bust.Width} by {bust.Height} isn't the well's shape";
    }
}
