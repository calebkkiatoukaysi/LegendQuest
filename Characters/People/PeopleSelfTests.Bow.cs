using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Characters;

/// <summary>Bow and crossbow frames, the painted grip in the world, and the weapon swinging between frames.</summary>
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

    private static string SkillActionFrames()
    {
        if (ClipLibrary.Get("skill-fighter-cleave") is null) PartCatalog.LoadAll();

        var checks = new (string Skill, string Set, string Weapon, float Time, int Frame)[]
        {
            ("fighter-cleave", "fight", "one-hand", 0.27f, 9),
            ("fighter-cleave", "fight", "one-hand", 0.29f, 10),
            ("fighter-cleave", "fight", "one-hand", 0.69f, 8),
            ("wizard-fireball", "fight", "staff", 0.72f, 9),
            ("wizard-fireball", "fight", "staff", 0.76f, 11),
            ("hemomancer-crimson-tide", "fight", "staff", 0.69f, 11),
            ("rogue-shadow-dance", "fight", "dagger", 0.26f, 10),
            ("rogue-shadow-dance", "fight", "dagger", 0.45f, 9),
            ("rogue-shadow-dance", "fight", "dagger", 0.52f, 10),
            ("paladin-raise-shield", "fight", "one-hand", 0.21f, 12),
            ("lodge-ranger-rain-of-arrows", "fight-bow", "bow", 0.71f, 11),
            ("lodge-ranger-rain-of-arrows", "fight-bow", "bow", 1.24f, 8),
            ("lodge-ranger-volley", "fight-bow", "bow", 0.31f, 10),
            ("lodge-ranger-volley", "fight-bow", "bow", 0.37f, 9),
            ("lodge-ranger-volley", "fight-bow", "bow", 0.44f, 12),
            ("lodge-ranger-volley", "fight-bow", "bow", 0.47f, 10),
            ("lodge-ranger-hunters-mark", "fight-bow", "bow", 0.21f, 7),
            ("wizard-fireball", "fight", "crossbow", 0.76f, 11),
            ("paladin-raise-shield", "fight-bow", "bow", 0.21f, 8),
        };
        foreach (var (skill, set, weapon, time, expected) in checks)
        {
            Clip clip = ClipLibrary.Get("skill-" + skill);
            if (clip is null) return $"missing clip for {skill}";
            int? frame = WalkerSprite.ClipFrame(clip, time, set, weapon);
            if (frame != expected) return $"{skill} at {time}s should use frame {expected}, got {frame}";
        }
        return null;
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

    private static string SwingTurns()
    {
        // Wind-up at 200 to strike at 30: forward goes clockwise through 295, the short way back through 115.
        float forward = HeroGear.Turn(200f, 30f, true, 0.5f), shortWay = HeroGear.Turn(200f, 30f, false, 0.5f);
        if (MathF.Abs(forward - 295f) > 0.5f) return $"halfway forward should be 295, got {forward}";
        if (MathF.Abs(shortWay - 115f) > 0.5f) return $"halfway the short way should be 115, got {shortWay}";
        if (HeroGear.Turn(200f, 30f, true, 1f) != 30f || HeroGear.Turn(200f, 30f, true, 0f) != 200f) return "a turn doesn't start and end on its angles";
        return HeroGear.Nearest(forward, 16) == 13 ? null : $"halfway forward should use cell 13, got {HeroGear.Nearest(forward, 16)}";
    }

    private static string BareHasNoWeapon()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        PeopleArt.Composed built = Build(fighter);
        if (built.Bare is null) return "a hero with a weapon has no sheet without it";
        int Count(Color[] pixels) => Array.FindAll(pixels, c => c.R == 10 && c.G == 200).Length;
        if (Count(built.Pixels) == 0) return "the baked sheet has no longsword";
        if (Count(built.Bare) != 0) return "the sheet without the weapon still has longsword pixels";
        // The shield is still on it.
        return Array.IndexOf(built.Bare, Shield) >= 0 ? null : "the sheet without the weapon lost the shield";
    }

    private static string GearReportNotes()
    {
        // With no gear art, nothing fails and everything is listed as missing.
        PeopleArt.ReadJson("{\"frame\":[32,32],\"feet\":[16,30]}");
        var (notes, problems) = GearReport.Check();
        if (problems.Count > 0) return "with no gear art it fails: " + string.Join("; ", problems);
        if (!notes.Exists(n => n.StartsWith("10 of 10 male looks", StringComparison.Ordinal))) return "the missing looks aren't listed: " + string.Join("; ", notes);

        // A look with a fight sheet and no grips at all fails, naming the look.
        string nulls = string.Join(",", System.Linq.Enumerable.Repeat("null", 24));
        PeopleArt.ReadJson("{\"frame\":[32,32],\"feet\":[16,30],\"looks\":{\"chain-male\":{\"frames\":24,\"sheets\":[\"moves\",\"fight\"],\"height\":26,\"grips\":[" + nulls + "],\"offhand\":[" + nulls + "]}}}");
        (_, problems) = GearReport.Check();
        return problems.Exists(p => p.Contains("chain-male", StringComparison.Ordinal) && p.Contains("fight", StringComparison.Ordinal))
            ? null : "a fight sheet with no grips doesn't fail: " + string.Join("; ", problems);
    }
}
