using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>Bow and crossbow frames, and the painted grip in the world.</summary>
public static partial class PeopleSelfTests
{
    private static string BowFrames()
    {
        // The selftest doesn't load the rig, so load it for the clips.
        if (ClipLibrary.Get("auto-bow-1") is null) PartCatalog.LoadAll();
        Clip one = ClipLibrary.Get("auto-bow-1"), two = ClipLibrary.Get("auto-bow-2");
        if (one is null || two is null) return "the bow clips aren't loaded";
        // auto-bow-1 lets go at 0.35 s: draw before 60% of that, then full draw, then loose.
        int?[] got = { Frame(one, 0.10f), Frame(one, 0.30f), Frame(one, 0.36f) };
        if (got[0] != 9 || got[1] != 12 || got[2] != 10) return $"auto-bow-1 should be draw, full draw, loose (9, 12, 10), got {string.Join(", ", got)}";
        // auto-bow-2 lets go at 0.2 s.
        if (Frame(two, 0.15f) != 12) return $"auto-bow-2 at 0.15 s should be full draw, got {Frame(two, 0.15f)}";
        // A class sheet keeps today's frames.
        if (WalkerSprite.ClipFrame(one, 0.30f, null, "bow") == 12) return "a class sheet uses the bow frames";
        return null;

        static int? Frame(Clip clip, float t) => WalkerSprite.ClipFrame(clip, t, "fight-bow", "bow");
    }

    private static string CrossbowFrames()
    {
        if (ClipLibrary.Get("auto-crossbow-1") is null) PartCatalog.LoadAll();
        Clip shot = ClipLibrary.Get("auto-crossbow-1");
        if (shot is null) return "the crossbow clip isn't loaded";
        // It lets go at 0.35 s: wind-up before, strike after.
        int? before = WalkerSprite.ClipFrame(shot, 0.30f, "fight", "crossbow"), after = WalkerSprite.ClipFrame(shot, 0.36f, "fight", "crossbow");
        return before == 9 && after == 10 ? null : $"a crossbow should wind up until it lets go, then strike, got {before} and {after}";
    }

    private static string GripInWorld()
    {
        var sheet = new PeopleSheet(null, 16, new Point(32, 32), new Vector2(16, 30)) { Grips = new GripPoint?[] { new(new Point(20, 16), 0f), null } };
        Vector2 feet = new(100, 200), scale = new(2, 2);
        Vector2? right = WalkerSprite.GripInWorld(sheet, 0, feet, false, scale), left = WalkerSprite.GripInWorld(sheet, 0, feet, true, scale);
        if (right != new Vector2(109, 173)) return $"facing right the grip should be at (109, 173), got {right}";
        if (left != new Vector2(91, 173)) return $"facing left it should mirror about the feet to (91, 173), got {left}";
        return WalkerSprite.GripInWorld(sheet, 1, feet, false, scale) is null ? null : "a frame with nothing in hand has a grip";
    }
}
