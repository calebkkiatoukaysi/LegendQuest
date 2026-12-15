using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using LegendQuest.World;

namespace LegendQuest.Characters;

/// <summary>
/// Self-test checks for the character sprites (people.json): which sheet a room NPC is drawn with.
/// Runs headless as part of --simulate selftest.
/// </summary>
public static partial class PeopleSelfTests
{
    /// <summary>Checks that NPCs use their own sheet when they have one, and the aliases.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool NpcSheets()
    {
        var problems = new List<string>();
        string path = Path.Combine(AppContext.BaseDirectory, "Content", PeopleArt.Folder, "people.json");
        if (!PeopleArt.ReadManifest(path))
        {
            Console.WriteLine("People: no people.json in the build, nothing to check.");
            return true;
        }

        // A townsfolk-sheet NPC with their own painted sheet uses it.
        string innkeeper = PeopleArt.NpcArtId(Npc("innkeeper", "baker"));
        if (innkeeper != "innkeeper") problems.Add($"the innkeeper (sheet baker) is drawn as {innkeeper ?? "nothing"}, not innkeeper");
        if (PeopleArt.NpcArtId(Npc("shopkeeper", "trader")) != "shopkeeper") problems.Add("the chandler (sheet trader) isn't drawn from shopkeeper");

        // Without their own sheet they keep the townsfolk sheet.
        string customer = PeopleArt.NpcArtId(Npc("no-such-person", "trader"));
        if (customer != "trader") problems.Add($"an NPC with no sheet of their own is drawn as {customer ?? "nothing"}, not their townsfolk sheet trader");

        if (PeopleArt.Resolve("refugee-mother") != "hedda") problems.Add($"refugee-mother resolves to {PeopleArt.Resolve("refugee-mother") ?? "nothing"}, not hedda");
        if (PeopleArt.Resolve("elara-hooded") != "elara") problems.Add($"elara-hooded resolves to {PeopleArt.Resolve("elara-hooded") ?? "nothing"}, not elara");

        Console.WriteLine(problems.Count == 0
            ? "People: NPCs use their own sheet first, and the aliases hold."
            : "People FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    /// <summary>A plain townsfolk NPC on a sheet, for the checks.</summary>
    private static MapNpc Npc(string id, string sheet) =>
        new(id, id, Vector2.Zero, Direction.Right, sheet, null, null, null, Array.Empty<string>(), null, 0f, MapPresence.Always);

    // Hero gear checks. Small sheets painted in memory: 32 x 32 frames, feet at (16, 30), the body a
    // block at x 12-19, y 4-29, the head box at (11, 4, 10, 8). The fight set's body has its own colour.

    private const int Size = 32;
    private static readonly Color MovesBody = new(100, 60, 30), FightBody = new(110, 60, 30), ClassBody = new(60, 100, 30);
    private static readonly Color Skin = new(240, 200, 160), Grey = new(190, 190, 190), Iron = new(150, 160, 170), Gold = new(220, 180, 40), Shield = new(20, 40, 250);

    /// <summary>The colour of cell i of a test weapon: its own green, and the cell number in blue.</summary>
    private static Color Blade(int green, int cell) => new(10, green, cell * 10 + 5);

    // The hash of the test druid's sheet as Hero() made it before gear was added, with the bare crown
    // under its hair filled in.
    private const ulong TodayHash = 0x607ddea96c0731a5;

    /// <summary>Checks that the player's sprite is built from what they wear, with the fallbacks, and the cache follows gear.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool HeroGearChecks()
    {
        var problems = new List<string>();
        var passed = new List<string>();
        void Check(string name, Func<string> body)
        {
            string problem;
            try
            {
                problem = body();
            }
            catch (Exception e)
            {
                problem = e.GetType().Name + ": " + e.Message;
            }
            if (problem is null) passed.Add(name);
            else problems.Add(name + ": " + problem);
        }

        Paint(looks: false);
        Check("no-looks-same-as-today", NoLooksSameAsToday);
        Paint(looks: true);
        Check("leather-longsword-shield", LeatherLongswordShield);
        Check("greatsword-two-hand", GreatswordTwoHand);
        Check("missing-look-falls-back", MissingLookFallsBack);
        Check("no-look-no-sheet-is-null", NoLookNoSheet);
        Check("class-sheet-helmet-only", ClassSheetHelmetOnly);
        Check("iron-helm-and-hide-helm", IronHelm);
        Check("circlet-on-hair", Circlet);
        Check("stoneborn-grip-moves", StonebornGrip);
        Check("off-hand-behind-body", OffHandBehind);
        Check("cache-follows-gear", CacheFollowsGear);
        Check("bow-frames", BowFrames);
        Check("skill-action-frames", SkillActionFrames);
        Check("crossbow-frames", CrossbowFrames);
        Check("grip-in-world", GripInWorld);
        Check("swing-turns", SwingTurns);
        Check("bare-has-no-weapon", BareHasNoWeapon);
        Check("gear-report", GearReportNotes);
        Check("hair-keeps-face-clear", HairKeepsFaceClear);
        Check("hair-covers-crown", HairCoversCrown);
        Check("marked-skin-keeps-shading", MarkedSkinKeepsShading);
        Check("iris-keeps-shading", IrisKeepsShading);
        Check("soft-edges-blend", SoftEdgesBlend);

        PeopleArt.InMemory.Clear();
        PeopleArt.ReadManifest(Path.Combine(AppContext.BaseDirectory, "Content", PeopleArt.Folder, "people.json"));
        Console.WriteLine(problems.Count == 0
            ? "People: heroes wear their gear (" + string.Join(", ", passed) + ")."
            : "People FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    private static string NoLooksSameAsToday()
    {
        PartyMember druid = Hero(ClassId.Druid, Ancestry.Stoneborn, "longsword", "wooden-shield", "iron-helm");
        HeroGear gear = HeroGear.For(druid);
        if (gear?.Sheet != "hero-druid-male" || gear.Weapon is not null || gear.OffHand is not null || gear.Helm is not null || !gear.Hair)
            return $"with no looks the druid should be on the class sheet with only hair, got {gear}";
        ulong hash = Hash(Build(druid).Pixels);
        return hash == TodayHash ? null : $"the sheet changed from today's (hash {hash:x}, expected {TodayHash:x})";
    }

    private static string LeatherLongswordShield()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        HeroGear gear = HeroGear.For(fighter);
        if (gear?.Look != "leather-male" || gear.Set != "fight" || gear.Weapon != "weapon-longsword" || gear.OffHand != "shield-round")
            return $"expected leather, the fight set, longsword and round shield, got {gear}";
        PeopleArt.Composed built = Build(fighter);
        // Frame 10's grip is at (20, 16) at 50 degrees, so cell 2, with its grip (2, 6) on the point.
        if (At(built, 10, 20, 16) != Blade(200, 2) || At(built, 10, 27, 16) != Blade(200, 2))
            return $"the longsword isn't laid at frame 10's grip with cell 2 (found {At(built, 10, 20, 16)})";
        if (At(built, 7, 27, 16).A != 0) return "a weapon is drawn on the talk frame, which has nothing in hand";
        if (At(built, 8, 13, 20) != FightBody) return "frame 8 isn't from the fight set";
        return null;
    }

    private static string GreatswordTwoHand()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        fighter.Equip("greatsword", EquipmentSlot.MainHand);
        HeroGear gear = HeroGear.For(fighter);
        if (gear?.Set != "fight" || !gear.TwoHands || gear.Weapon != "weapon-greatsword" || gear.OffHand is not null)
            return $"expected the fight set held in both hands with a greatsword and no shield, got {gear}";
        PeopleArt.Composed built = Build(fighter);
        if (At(built, 8, 13, 20) != FightBody) return "frame 8 isn't from the fight set";
        if (Array.IndexOf(built.Pixels, Shield) >= 0) return "the shield is still laid";
        // Frame 10's rod is at 50 degrees, but the off hand at (12, 16) is close, so the handle runs through it at 0.
        if (At(built, 10, 20, 16) != Blade(210, 0) || built.Grips[10]?.Degrees != 0f)
            return $"the greatsword doesn't run through both hands on frame 10 (found {At(built, 10, 20, 16)}, {built.Grips[10]?.Degrees})";
        // Frame 11's off hand is far away, so the rod's 50 degrees stays.
        if (At(built, 11, 20, 16) != Blade(210, 2)) return "the greatsword on frame 11 doesn't keep the rod's angle";
        // A bow user falls back to the fight set while the bow set isn't painted.
        fighter.Equip("longbow", EquipmentSlot.MainHand);
        return HeroGear.For(fighter)?.Set == "fight" ? null : "a bow with no bow set painted doesn't fall back to the fight set";
    }

    private static string MissingLookFallsBack()
    {
        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, "quarterstaff", "wooden-shield", null, "scale-mail");
        HeroGear gear = HeroGear.For(druid);
        if (gear?.Sheet != "look-leather-male" || gear.Weapon != "weapon-staff" || gear.OffHand != "shield-round")
            return $"scale with only leather painted should be leather with the staff and shield, got {gear}";
        PeopleArt.Composed built = Build(druid);
        if (Array.IndexOf(built.Pixels, ClassBody) >= 0) return "the druid class sheet shows through";
        return At(built, 8, 20, 16) == Blade(220, 0) ? null : "the staff isn't in the hand";
    }

    private static string NoLookNoSheet()
    {
        PartyMember wizard = Hero(ClassId.Wizard, Ancestry.Human, null, null, null);
        wizard.Pronouns = Pronouns.She;
        return HeroGear.For(wizard) is null && PeopleArt.Recipe(wizard) is null ? null : "a female wizard with no look and no class sheet should get nothing";
    }

    private static string ClassSheetHelmetOnly()
    {
        PartyMember druid = Hero(ClassId.Druid, Ancestry.Human, "quarterstaff", "wooden-shield", "iron-helm");
        druid.Pronouns = Pronouns.She;
        HeroGear gear = HeroGear.For(druid);
        if (gear?.Sheet != "hero-druid-female" || gear.Weapon is not null || gear.OffHand is not null || gear.Helm != "helm-full-female")
            return $"the class sheet should get the helmet and no weapon or shield, got {gear}";
        PeopleArt.Composed built = Build(druid);
        return At(built, 0, 15, 3) == Iron ? null : "the helmet isn't on the class sheet";
    }

    private static string IronHelm()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, null, null, "iron-helm", "leather-armour");
        fighter.Look.HairPart = "hair-09";
        HeroGear gear = HeroGear.For(fighter);
        if (gear?.Helm != "helm-full-male" || gear.Hair) return $"an iron helm should replace the hair, got {gear}";
        PeopleArt.Composed built = Build(fighter);
        if (At(built, 0, 15, 3) != Iron) return "the helm isn't laid";
        if (At(built, 0, 20, 10).A != 0) return "the hair shows under the helm";
        fighter.Look.HideHelm = true;
        gear = HeroGear.For(fighter);
        if (gear?.Helm is not null || !gear.Hair) return $"with hide helm on, the hair should show and no helm, got {gear}";
        built = Build(fighter);
        return At(built, 0, 20, 10).A != 0 && At(built, 0, 15, 3) != Iron ? null : "with hide helm on, the hair isn't laid or the helm still is";
    }

    private static string Circlet()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, null, null, "circlet-of-focus", "leather-armour");
        HeroGear gear = HeroGear.For(fighter);
        if (gear?.Helm != "helm-circlet-male" || !gear.Hair) return $"a circlet should sit on the hair, got {gear}";
        PeopleArt.Composed built = Build(fighter);
        return At(built, 0, 20, 10).A != 0 && At(built, 0, 15, 5) == Gold ? null : "the hair or the circlet is missing";
    }

    private static string StonebornGrip()
    {
        PartyMember stone = Hero(ClassId.Fighter, Ancestry.Stoneborn, "longsword", null, null, "leather-armour");
        PeopleArt.Composed built = Build(stone);
        // 5 rows go between the head and the feet (14, 17, 20, 22, 25). Four are below the grip at y 16.
        if (built.Grips[10]?.At != new Point(20, 20)) return $"frame 10's grip should move from (20, 16) to (20, 20), got {built.Grips[10]?.At}";
        int blade = 0;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                if (At(built, 10, x, y) == Blade(200, 2)) blade++;
        if (blade != 8) return $"the longsword lost rows: {blade} of 8 pixels";
        return At(built, 10, 20, 20) == Blade(200, 2) ? null : "the longsword isn't at the moved grip";
    }

    private static string OffHandBehind()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        PeopleArt.Composed built = Build(fighter);
        // Frame 9 has the shield behind, at (12, 16) with its grip (2, 2): x 10-14, the body from x 12.
        for (int y = 14; y <= 18; y++)
            for (int x = 12; x <= 14; x++)
                if (At(built, 9, x, y) == Shield) return $"the shield behind covers the body at ({x}, {y})";
        if (At(built, 9, 10, 16) != Shield) return "the shield behind isn't drawn beside the body";
        return At(built, 8, 13, 16) == Shield ? null : "the shield on frame 8 (in front) isn't over the body";
    }

    private static string CacheFollowsGear()
    {
        PartyMember fighter = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        PartyMember twin = Hero(ClassId.Fighter, Ancestry.Human, "longsword", "wooden-shield", null, "leather-armour");
        string before = PeopleArt.Signature(fighter);
        PeopleSheet first = PeopleArt.HeroSheet(fighter);
        fighter.Equip("shortsword", EquipmentSlot.MainHand);
        if (PeopleArt.Signature(fighter) == before) return "changing the main hand doesn't change the signature";
        PeopleSheet second = PeopleArt.HeroSheet(fighter);
        if (first is null || second is null || ReferenceEquals(first, second)) return "the sheet wasn't rebuilt";
        if (!PeopleArt.IsRetiring(first) || PeopleArt.IsCached(first)) return "the old sheet wasn't retired";
        PeopleArt.NextFrame();
        if (PeopleArt.IsRetiring(first)) return "the old sheet wasn't disposed on the next frame";

        // A sheet another hero still wears stays.
        PeopleSheet shared = PeopleArt.HeroSheet(twin);
        fighter.Equip("longsword", EquipmentSlot.MainHand);
        if (!ReferenceEquals(PeopleArt.HeroSheet(fighter), shared)) return "two heroes in the same gear don't share a sheet";
        fighter.Equip("greatsword", EquipmentSlot.MainHand);
        PeopleArt.HeroSheet(fighter);
        return PeopleArt.IsRetiring(shared) ? "a sheet another hero wears was retired" : null;
    }

    /// <summary>A hero in the test gear: male, painted skin tone 2, with the items in their slots.</summary>
    private static PartyMember Hero(ClassId cls, Ancestry ancestry, string main, string off, string head, string body = null)
    {
        var member = new PartyMember { Id = Origins.You, Class = cls, Look = new CharacterLook { Ancestry = ancestry, SkinTint = 2 } };
        if (body is not null) member.Equip(body, EquipmentSlot.Body);
        if (main is not null) member.Equip(main, EquipmentSlot.MainHand);
        if (off is not null) member.Equip(off, EquipmentSlot.OffHand);
        if (head is not null) member.Equip(head, EquipmentSlot.Head);
        return member;
    }

    private static PeopleArt.Composed Build(PartyMember member) => PeopleArt.Compose(PeopleArt.Recipe(member));

    private static Color At(PeopleArt.Composed built, int f, int x, int y) => built.Pixels[y * built.Width + f * Size + x];

    private static ulong Hash(Color[] pixels)
    {
        ulong hash = 14695981039346656037;
        foreach (Color c in pixels) hash = (hash ^ c.PackedValue) * 1099511628211;
        return hash;
    }

    /// <summary>Paints the test sheets in memory and reads a people.json for them, with or without the gear art.</summary>
    private static void Paint(bool looks)
    {
        PeopleArt.InMemory.Clear();
        const string head = "[11,4,10,8]";
        string heads = Repeat(head, 16), skin = "[\"f0c8a0\"]";
        var json = new System.Text.StringBuilder();
        json.Append("{\"frame\":[32,32],\"feet\":[16,30],");
        json.Append($"\"sheets\":{{\"hero-druid-male\":{{\"frames\":16,\"heads\":[{heads}],\"skin\":{skin},\"height\":26}},");
        json.Append($"\"hero-druid-female\":{{\"frames\":16,\"heads\":[{heads}],\"skin\":{skin},\"height\":26}}}},");
        json.Append($"\"hair\":{{\"tousled-male\":{{\"frames\":16,\"hero\":\"hero-druid-male\",\"heads\":[{heads}]}}}}");
        Sheet("hero-druid-male", 16, _ => ClassBody);
        Sheet("hero-druid-female", 16, _ => ClassBody);
        Sheet("hair-tousled-male", 16, null, (p, w, f) =>
        {
            Fill(p, w, f, 11, 2, 20, 5, Grey);
            Fill(p, w, f, 20, 6, 20, 20, Grey);
        });
        if (looks)
        {
            var grips = new List<string>();
            var offHand = new List<string>();
            for (int f = 0; f < 24; f++)
            {
                // Nothing in hand on talk (7) and down (14, 22). Frames 10 and 11 grip at 50 degrees; 11's off hand is far away.
                grips.Add(f is 7 or 14 or 22 ? "null" : f is 10 or 11 ? "[20,16,50]" : "[20,16,0]");
                offHand.Add(f == 11 ? "[2,28,0]" : $"[12,16,{(f is 8 or 12 ? 1 : 0)}]");
            }
            json.Append(",\"looks\":{\"leather-male\":{\"frames\":24,\"sheets\":[\"moves\",\"fight\"],\"height\":26,");
            json.Append($"\"heads\":[{Repeat(head, 24)}],\"skin\":{skin},\"grips\":[{string.Join(",", grips)}],\"offhand\":[{string.Join(",", offHand)}]}}}},");
            json.Append("\"weapons\":{");
            foreach (string shape in new[] { "longsword", "greatsword", "staff" })
                json.Append($"\"{shape}\":{{\"cell\":[12,12],\"angles\":16,\"grips\":[{Repeat("[2,6]", 16)}]}},");
            json.Length--;
            json.Append("},\"shields\":{\"round\":{\"cell\":[5,5],\"grip\":[2,2]}},");
            json.Append($"\"helms\":{{\"full-male\":{{\"frames\":16,\"heads\":[{heads}],\"covers_hair\":true}},");
            json.Append($"\"full-female\":{{\"frames\":16,\"heads\":[{heads}],\"covers_hair\":true}},");
            json.Append($"\"circlet-male\":{{\"frames\":16,\"heads\":[{heads}],\"covers_hair\":false}}}}");
            // The bow set (16-23) isn't painted, so it stays empty.
            Sheet("look-leather-male", 24, f => f < 8 ? MovesBody : f < 16 ? FightBody : null);
            int green = 200;
            foreach (string shape in new[] { "longsword", "greatsword", "staff" })
            {
                var pixels = new Color[16 * 12 * 12];
                for (int cell = 0; cell < 16; cell++)
                    for (int x = 2; x <= 9; x++) pixels[6 * 16 * 12 + cell * 12 + x] = Blade(green, cell);
                PeopleArt.InMemory["weapon-" + shape] = (pixels, 16 * 12);
                green += 10;
            }
            var shield = new Color[5 * 5];
            Array.Fill(shield, Shield);
            PeopleArt.InMemory["shield-round"] = (shield, 5);
            Sheet("helm-full-male", 16, null, (p, w, f) => Fill(p, w, f, 11, 2, 20, 6, Iron));
            Sheet("helm-full-female", 16, null, (p, w, f) => Fill(p, w, f, 11, 2, 20, 6, Iron));
            Sheet("helm-circlet-male", 16, null, (p, w, f) => Fill(p, w, f, 12, 5, 19, 5, Gold));
        }
        json.Append('}');
        PeopleArt.ReadJson(json.ToString());
    }

    private static string Repeat(string item, int count) => string.Join(",", System.Linq.Enumerable.Repeat(item, count));

    /// <summary>Paints a test sheet: on each frame a body of that frame's colour (none if null) with a skin face, or a custom paint.</summary>
    private static void Sheet(string id, int frames, Func<int, Color?> body, Action<Color[], int, int> paint = null)
    {
        int w = frames * Size;
        var pixels = new Color[w * Size];
        for (int f = 0; f < frames; f++)
        {
            if (body?.Invoke(f) is Color colour)
            {
                Fill(pixels, w, f, 12, 4, 19, 29, colour);
                Fill(pixels, w, f, 14, 6, 17, 9, Skin);
            }
            paint?.Invoke(pixels, w, f);
        }
        PeopleArt.InMemory[id] = (pixels, w);
        // Its marks: the test skin and the test iris, wherever they're painted.
        PeopleArt.InMemory.Remove(id + PeopleArt.MarksSuffix);
        MarkPainted(id);
    }

    private static void Fill(Color[] pixels, int width, int f, int left, int top, int right, int bottom, Color colour)
    {
        for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++) pixels[y * width + f * Size + x] = colour;
    }

    // Portrait gear checks. A finished hero portrait painted in memory: 8 x 8 faces, two expressions,
    // each a flat colour. Armour layers fill the bottom two rows, hats the top row.

    private const int Grid = 8;
    private static readonly string[] FaceRows = { "neutral", "smile" };
    private static readonly Color ChainTone = new(120, 130, 140), LeatherTone = new(140, 90, 50), HelmTone = new(90, 95, 100), CapTone = new(110, 70, 40), CircletTone = new(230, 190, 60);

    /// <summary>The colour of expression row r on the test portrait.</summary>
    private static Color FaceTone(int r) => new(200, 150 + r * 20, 120);

    /// <summary>Checks that a hero's portrait shows their armour look and helmet, with the fallbacks, and is the same as today with no armour painted.</summary>
    /// <returns>True if every check passed.</returns>
    public static bool PortraitGearChecks()
    {
        var problems = new List<string>();
        var passed = new List<string>();
        void Check(string name, Func<string> body)
        {
            string problem;
            try
            {
                problem = body();
            }
            catch (Exception e)
            {
                problem = e.GetType().Name + ": " + e.Message;
            }
            if (problem is null) passed.Add(name);
            else problems.Add(name + ": " + problem);
        }

        Check("chain-on-hero-female-3", ChainOnHeroFemale3);
        Check("no-armour-layer-same-as-today", NoArmourLayerSameAsToday);
        Check("missing-look-falls-back", PortraitLookFallsBack);
        Check("cap-and-helm-hats", CapAndHelmHats);
        Check("hide-helm-no-hat", HideHelmNoHat);
        Check("armour-change-redraws", ArmourChangeRedraws);
        Check("grey-hair-takes-colour", GreyHairTakesColour);
        Check("hairstyle-repaint", HairstyleRepaint);

        PeopleArt.InMemory.Clear();
        PlayerPortraits.InMemoryHeroes.Clear();
        PeopleArt.ReadManifest(Path.Combine(AppContext.BaseDirectory, "Content", PeopleArt.Folder, "people.json"));
        Console.WriteLine(problems.Count == 0
            ? "People: portraits wear the armour and helmet (" + string.Join(", ", passed) + ")."
            : "People FAIL: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    private static string ChainOnHeroFemale3()
    {
        PartyMember hero = PortraitHero("chain-mail", null);
        var painted = new HashSet<string> { "armour-leather-hero-female-3", "armour-chain-hero-female-3" };
        string armour = PlayerPortraits.ArmourOf(hero, "hero-female-3", painted);
        if (armour != "armour-chain-hero-female-3") return $"chain mail on hero-female-3 picks {armour ?? "nothing"}";

        // The whole portrait: the chain layer over both expressions, the face above it kept.
        string id = Finished(hero);
        PaintPortraits($"armour-chain-{id}", $"armour-leather-{id}");
        PlayerPortraits.Painted built = PlayerPortraits.Paint(PlayerPortraits.Recipe(hero));
        for (int r = 0; r < FaceRows.Length; r++)
        {
            if (Face(built, r, 3, 7) != ChainTone || Face(built, r, 0, 6) != ChainTone) return $"the chain isn't laid on expression {FaceRows[r]}";
            if (Face(built, r, 3, 2) != FaceTone(r)) return $"the face on expression {FaceRows[r]} changed above the chin";
        }
        return built.Rows.Length == FaceRows.Length ? null : $"expected {FaceRows.Length} rows, got {built.Rows.Length}";
    }

    private static string GreyHairTakesColour()
    {
        PartyMember hero = PortraitHero("chain-mail", null);
        string id = Finished(hero);
        PaintPortraits($"armour-chain-{id}");
        // Hair in the mid grey on top, and one strand hanging over the chain.
        Color grey = PlayerPortraits.HairGreys[1];
        Color[] face = PlayerPortraits.InMemoryHeroes[id].Pixels;
        for (int r = 0; r < FaceRows.Length; r++)
            foreach ((int x, int y) in new[] { (2, 0), (3, 0), (0, 7) })
                face[(r * Grid + y) * Grid + x] = grey;
        Color pick = Swatches.Pick(Swatches.Hair, 4).Value;
        hero.Look.HairTint = 4;
        if (PlayerPortraits.HeroHairColour(hero) != pick) return "the picked hair colour isn't the hero's";
        PlayerPortraits.Painted built = PlayerPortraits.Paint(PlayerPortraits.Recipe(hero));
        Color want = PeopleArt.Tint(grey, pick);
        for (int r = 0; r < FaceRows.Length; r++)
        {
            if (Face(built, r, 2, 0) != want) return $"the grey hair on expression {FaceRows[r]} isn't tinted";
            if (Face(built, r, 0, 7) != want) return $"the chain covers the hair on expression {FaceRows[r]}";
            if (Face(built, r, 1, 7) != ChainTone) return $"the chain beside the hair is gone on expression {FaceRows[r]}";
            if (Face(built, r, 3, 2) != FaceTone(r)) return $"the face on expression {FaceRows[r]} changed";
        }
        // Without grey hair the portrait keeps its painted colour, and so does the sprite.
        PaintPortraits($"armour-chain-{id}");
        if (PlayerPortraits.HeroHairColour(hero) == pick) return "a portrait without grey hair took the picked colour";
        return null;
    }

    private static string HairstyleRepaint()
    {
        PartyMember hero = PortraitHero("chain-mail", null);
        string id = Finished(hero);
        PaintPortraits($"armour-chain-{id}");
        string own = PlayerPortraits.HeroHairStyle(hero);
        string other = Array.Find(PeopleArt.Hairstyles, s => s != own), missing = Array.FindLast(PeopleArt.Hairstyles, s => s != own && s != other);
        // The repaint: the same portrait with its own tone, so it shows which sheet was used.
        var repaint = new Color[Grid * Grid * FaceRows.Length];
        Array.Fill(repaint, LeatherTone);
        PlayerPortraits.InMemoryHeroes[$"{id}-{other}"] = (repaint, Grid, FaceRows);

        IReadOnlyList<string> styles = PlayerPortraits.HeroStylesOf(hero.Look.Portrait, PeopleArt.BaseOf(hero));
        if (styles.Count != 2 || styles[0] != own || styles[1] != other) return $"the face's hairstyles are {string.Join(", ", styles)}";
        hero.Look.HairStyle = other;
        PlayerPortraits.PortraitRecipe recipe = PlayerPortraits.Recipe(hero);
        if (recipe.Sheet != $"{id}-{other}") return $"picking {other} uses {recipe.Sheet}";
        if (PlayerPortraits.HeroHairStyle(hero) != other) return "the sprite's hair doesn't follow the repaint";
        // The repaint wears its portrait's armour.
        PlayerPortraits.Painted built = PlayerPortraits.Paint(recipe);
        if (Face(built, 0, 3, 7) != ChainTone || Face(built, 0, 3, 2) != LeatherTone) return "the repaint isn't drawn with its portrait's armour";
        // A hairstyle with no repaint keeps the face's own portrait and hair.
        hero.Look.HairStyle = missing;
        if (PlayerPortraits.Recipe(hero).Sheet != id || PlayerPortraits.HeroHairStyle(hero) != own) return $"{missing}, not painted, doesn't fall back to the face's own";
        return null;
    }

    private static string NoArmourLayerSameAsToday()
    {
        PartyMember hero = PortraitHero("chain-mail", null);
        string id = Finished(hero);
        // Armour painted for another portrait only.
        PaintPortraits(id == "hero-female-3" ? "armour-chain-hero-female-4" : "armour-chain-hero-female-3");
        PlayerPortraits.PortraitRecipe recipe = PlayerPortraits.Recipe(hero);
        if (recipe.Layers.Length != 0) return "a layer is laid with no armour painted for this portrait: " + recipe.Layers[0].Name;
        Color[] today = PlayerPortraits.InMemoryHeroes[id].Pixels;
        Color[] pixels = PlayerPortraits.Paint(recipe).Pixels;
        if (pixels.Length != today.Length) return "the sheet changed size";
        for (int i = 0; i < pixels.Length; i++)
            if (pixels[i] != today[i]) return $"pixel {i} changed from the finished portrait";
        return null;
    }

    private static string PortraitLookFallsBack()
    {
        PartyMember hero = PortraitHero("scale-mail", null);
        string id = Finished(hero);
        var both = new HashSet<string> { $"armour-chain-{id}", $"armour-leather-{id}" };
        if (PlayerPortraits.ArmourOf(hero, id, both) != $"armour-leather-{id}") return "scale with leather and chain painted should fall back to leather";
        var chain = new HashSet<string> { $"armour-chain-{id}" };
        if (PlayerPortraits.ArmourOf(hero, id, chain) != $"armour-chain-{id}") return "scale with only chain painted should fall back to chain";
        PartyMember bare = PortraitHero(null, null);
        if (PlayerPortraits.ArmourOf(bare, id, chain) != $"armour-chain-{id}") return "no armour with only chain painted should fall back to chain";
        hero.Equip("leather-armour", EquipmentSlot.Body);
        return PlayerPortraits.ArmourOf(hero, id, both) == $"armour-leather-{id}" ? null : "worn leather doesn't pick leather";
    }

    private static string CapAndHelmHats()
    {
        PartyMember hero = PortraitHero("leather-armour", "leather-cap");
        PaintPortraits();
        if (HatLaid(hero) != "hat-cap-female") return $"the leather cap picks {HatLaid(hero) ?? "no hat"}";
        if (Face(PlayerPortraits.Paint(PlayerPortraits.Recipe(hero)), 1, 4, 0) != CapTone) return "the cap isn't laid on the smile";
        hero.Equip("iron-helm", EquipmentSlot.Head);
        if (HatLaid(hero) != "hat-helm-female") return $"the iron helm picks {HatLaid(hero) ?? "no hat"}";
        PlayerPortraits.Painted built = PlayerPortraits.Paint(PlayerPortraits.Recipe(hero));
        if (Face(built, 0, 4, 0) != HelmTone || Face(built, 1, 4, 0) != HelmTone) return "the helm isn't laid on every expression";
        hero.Equip("circlet-of-focus", EquipmentSlot.Head);
        return HatLaid(hero) == "hat-circlet-female" ? null : $"the circlet picks {HatLaid(hero) ?? "no hat"}";
    }

    private static string HideHelmNoHat()
    {
        PartyMember hero = PortraitHero("leather-armour", "iron-helm");
        hero.Look.HideHelm = true;
        PaintPortraits();
        if (HatLaid(hero) is string hat) return "with hide helm on, the portrait still gets " + hat;
        return Face(PlayerPortraits.Paint(PlayerPortraits.Recipe(hero)), 0, 4, 0) == FaceTone(0) ? null : "with hide helm on, the top of the head changed";
    }

    private static string ArmourChangeRedraws()
    {
        PartyMember hero = PortraitHero("chain-mail", null);
        string id = Finished(hero);
        PaintPortraits($"armour-chain-{id}", $"armour-leather-{id}");
        string seen = PeopleArt.Signature(hero);
        string key = PlayerPortraits.Recipe(hero).Key;
        hero.Equip("leather-armour", EquipmentSlot.Body);
        if (PeopleArt.Signature(hero) == seen) return "changing armour doesn't change the signature, so the portrait isn't redrawn";
        if (PlayerPortraits.Recipe(hero).Key == key) return "changing armour doesn't change the portrait's cache key";
        return Face(PlayerPortraits.Paint(PlayerPortraits.Recipe(hero)), 0, 3, 7) == LeatherTone ? null : "the leather isn't laid after the change";
    }

    /// <summary>A female hero in the test armour and helmet, with no face picked.</summary>
    private static PartyMember PortraitHero(string body, string head)
    {
        var member = new PartyMember { Id = Origins.You, Class = ClassId.Fighter, Pronouns = Pronouns.She, Look = new CharacterLook() };
        if (body is not null) member.Equip(body, EquipmentSlot.Body);
        if (head is not null) member.Equip(head, EquipmentSlot.Head);
        return member;
    }

    /// <summary>The finished portrait a test hero picks.</summary>
    private static string Finished(PartyMember member) => PlayerPortraits.HeroPortraitOf(member.Look?.Portrait, PeopleArt.BaseOf(member));

    /// <summary>The hat layer a hero's portrait gets, or null.</summary>
    private static string HatLaid(PartyMember member)
    {
        foreach ((string name, _) in PlayerPortraits.Recipe(member).Layers)
            if (name.StartsWith("hat-", StringComparison.Ordinal)) return name;
        return null;
    }

    private static Color Face(PlayerPortraits.Painted built, int row, int x, int y) => built.Pixels[(row * Grid + y) * Grid + x];

    /// <summary>Paints the test portraits in memory and reads a people.json listing them, with the armour layers given.</summary>
    private static void PaintPortraits(params string[] armour)
    {
        PeopleArt.InMemory.Clear();
        PlayerPortraits.InMemoryHeroes.Clear();
        for (int n = 1; n <= PlayerPortraits.HeroPortraitsPerBase; n++)
        {
            string hero = "hero-female-" + n;
            var face = new Color[Grid * Grid * FaceRows.Length];
            for (int r = 0; r < FaceRows.Length; r++) Array.Fill(face, FaceTone(r), r * Grid * Grid, Grid * Grid);
            PlayerPortraits.InMemoryHeroes[hero] = (face, Grid, FaceRows);
            foreach ((string look, Color tone) in new[] { ("chain", ChainTone), ("leather", LeatherTone) })
                PeopleArt.InMemory[$"portrait-armour-{look}-{hero}"] = (Band(6, 7, tone), Grid);
        }
        PeopleArt.InMemory["portrait-hat-helm-female"] = (Band(0, 0, HelmTone), Grid);
        PeopleArt.InMemory["portrait-hat-cap-female"] = (Band(0, 0, CapTone), Grid);
        PeopleArt.InMemory["portrait-hat-circlet-female"] = (Band(1, 1, CircletTone), Grid);
        string listed = string.Join(",", System.Linq.Enumerable.Select(armour, a => $"\"{a}\""));
        PeopleArt.ReadJson("{\"portraits\":{\"grid\":8,\"faces\":{\"bright-female\":[\"neutral\",\"smile\"]}," +
            $"\"layers\":[\"hat-helm-female\",\"hat-cap-female\",\"hat-circlet-female\"],\"armour\":[{listed}]}}}}");
    }

    /// <summary>A test layer: rows top to bottom filled with a colour, the rest clear.</summary>
    private static Color[] Band(int top, int bottom, Color colour)
    {
        var pixels = new Color[Grid * Grid];
        Array.Fill(pixels, colour, top * Grid, (bottom - top + 1) * Grid);
        return pixels;
    }
}
