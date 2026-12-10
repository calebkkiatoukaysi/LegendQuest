using System;
using Microsoft.Xna.Framework;
using LegendQuest.Combat.Realtime;
using LegendQuest.Items;

namespace LegendQuest.Characters;

/// <summary>
/// What the player or the Soul-Bound wears on their sprite: the sheet they're drawn from, its fight
/// set, and the weapon, off-hand item and helmet laid on it (docs/plans/gear-contract.md).
/// </summary>
/// <param name="Sheet">Texture to build from: a look strip (look-leather-male), or the class sheet (hero-druid-male) when no look is painted.</param>
/// <param name="Look">The look's name in people.json (leather-male), or null on the class sheet.</param>
/// <param name="Set">fight or fight-bow, or null on the class sheet.</param>
/// <param name="Weapon">The main-hand weapon's texture (weapon-longsword), or null.</param>
/// <param name="OffHand">The off-hand item's texture (shield-round, or weapon-dagger for a second blade), or null.</param>
/// <param name="Helm">The helmet's texture (helm-full-male), or null.</param>
/// <param name="Hair">Whether their hair is laid.</param>
/// <param name="TwoHands">A big weapon with the off hand free: its handle goes through both hands when they're close.</param>
internal sealed record HeroGear(string Sheet, string Look, string Set, string Weapon, string OffHand, string Helm, bool Hair, bool TwoHands = false)
{
    /// <summary>Armour looks, most-worn first. A missing look falls back to the first painted one (tools/pixel/gear_table.py's LOOKS).</summary>
    public static readonly string[] Looks = { "leather", "chain", "scale", "robe", "hide", "clothes", "padded", "studded", "chain-shirt", "plate" };

    /// <summary>The fight sets in the order they sit in a look strip, after its 8 walking frames.</summary>
    public static readonly string[] Sets = { "fight", "fight-bow" };

    /// <summary>How close the off hand must be to the weapon hand (texels) to hold a two-hander too.</summary>
    public static float TwoHandReach => 14f * PeopleArt.Density;

    /// <summary>A weapon's or shield's pixels, the width of its picture, and its cells and grip points.</summary>
    internal sealed record Picture(Color[] Pixels, int Width, PeopleArt.GearInfo Info);

    /// <summary>What a hero wears, or null if there's no look and no class sheet for them (then today's figure is drawn).</summary>
    public static HeroGear For(PartyMember member)
    {
        string onBase = PeopleArt.BaseOf(member);
        string helm = HelmOf(member, onBase);
        bool hair = helm is null || !PeopleArt.Helms[helm["helm-".Length..]].CoversHair;

        // Their armour's look, or the nearest painted one, or the class sheet with only the helmet.
        string look = LookOf(member.WornIn(EquipmentSlot.Body)) + "-" + onBase;
        if (!Painted(look)) look = Array.Find(Looks, l => Painted(l + "-" + onBase)) is string near ? near + "-" + onBase : null;
        if (look is null) return PeopleArt.HeroId(member) is string hero ? new HeroGear(hero, null, null, null, null, helm, hair) : null;

        ItemDefinition main = member.WornIn(EquipmentSlot.MainHand);
        string set = SetOf(main);
        if (!PeopleArt.Looks[look].Sets.Contains(set)) set = "fight";
        bool twoHands = member.WornIn(EquipmentSlot.OffHand) is null
            && WeaponKinds.Of(main) is WeaponKind.TwoHand or WeaponKind.Polearm or WeaponKind.Staff or WeaponKind.Crossbow;
        return new HeroGear("look-" + look, look, set, WeaponOf(main), OffHandOf(member.WornIn(EquipmentSlot.OffHand)), helm, hair, twoHands);
    }

    /// <summary>The look an armour shows: its Layer without armour-, or clothes for travelling clothes and no armour.</summary>
    public static string LookOf(ItemDefinition body)
    {
        string layer = body?.Layer;
        return layer is not null && layer.StartsWith("armour-", StringComparison.Ordinal) ? layer["armour-".Length..] : "clothes";
    }

    /// <summary>The fight set for a main-hand weapon: the bow set for bows, otherwise the fight set. Every other weapon is painted in one hand.</summary>
    public static string SetOf(ItemDefinition main) => WeaponKinds.Of(main) == WeaponKind.Bow ? "fight-bow" : "fight";

    /// <summary>Whether a look can be worn: its walking frames and fight set are cut.</summary>
    private static bool Painted(string look) =>
        PeopleArt.Looks.TryGetValue(look, out PeopleArt.SheetInfo info) && info.Sets.Contains("moves") && info.Sets.Contains("fight");

    /// <summary>A weapon's texture if its shape is painted, or null.</summary>
    private static string WeaponOf(ItemDefinition item)
    {
        string layer = item?.Kind == ItemKind.Weapon ? item.Layer : null;
        return layer is not null && layer.StartsWith("weapon-", StringComparison.Ordinal) && PeopleArt.Weapons.ContainsKey(layer["weapon-".Length..]) ? layer : null;
    }

    /// <summary>The off-hand item's texture: a shield, or a second weapon. Null if it isn't painted.</summary>
    private static string OffHandOf(ItemDefinition item)
    {
        if (item?.Kind != ItemKind.Shield) return WeaponOf(item);
        string layer = item.Layer;
        return layer is not null && layer.StartsWith("shield-", StringComparison.Ordinal) && PeopleArt.Shields.ContainsKey(layer["shield-".Length..]) ? layer : null;
    }

    /// <summary>The helmet's texture (helm-&lt;kind&gt;-&lt;base&gt;), or null if they hide it, wear none, or it isn't painted.</summary>
    private static string HelmOf(PartyMember member, string onBase)
    {
        if (member.Look?.HideHelm == true) return null;
        string layer = member.WornIn(EquipmentSlot.Head)?.Layer;
        if (layer is null || !layer.StartsWith("helm-", StringComparison.Ordinal)) return null;
        string key = layer["helm-".Length..] + "-" + onBase;
        return PeopleArt.Helms.ContainsKey(key) ? "helm-" + key : null;
    }

    /// <summary>
    /// Lays the gear on one frame, after the body, hair and helmet are on: the off-hand item when it's
    /// behind (only where the frame is empty), then the weapon, then the off-hand item when it's in front.
    /// </summary>
    public static void Lay(Color[] into, int width, Point frame, int f, GripPoint? grip, OffHandPoint? off, Picture weapon, Picture offHand)
    {
        if (off is OffHandPoint o && !o.Front && offHand is not null) Put(into, width, frame, f, o.At, offHand, OffHandCell(offHand, grip), true);
        // Nothing in the hand on this frame means no weapon.
        if (grip is GripPoint g && weapon is not null) Put(into, width, frame, f, g.At, weapon, Nearest(g.Degrees, weapon.Info.Grips.Length), false);
        if (off is OffHandPoint p && p.Front && offHand is not null) Put(into, width, frame, f, p.At, offHand, OffHandCell(offHand, grip), false);
    }

    /// <summary>
    /// A two-hander's grip when the off hand is close: the handle runs from the off hand through the
    /// weapon hand, so both fists are on it. Otherwise the rod's own angle.
    /// </summary>
    public static GripPoint? BothHands(GripPoint? grip, OffHandPoint? off)
    {
        if (grip is not GripPoint g || off is not OffHandPoint o) return grip;
        Vector2 along = (g.At - o.At).ToVector2();
        float length = along.Length();
        if (length < 1f || length > TwoHandReach) return grip;
        return g with { Degrees = MathHelper.ToDegrees(MathF.Atan2(along.Y, along.X)) };
    }

    /// <summary>
    /// An angle part way through a turn from one to another (u from 0 to 1, eased). Forward turns
    /// clockwise, the way a swing goes facing right; otherwise it goes the short way.
    /// </summary>
    public static float Turn(float from, float to, bool forward, float u)
    {
        float delta = ((to - from) % 360f + 360f) % 360f;
        if (!forward && delta > 180f) delta -= 360f;
        u = MathHelper.Clamp(u, 0f, 1f);
        float eased = u * u * (3f - 2f * u);
        return ((from + delta * eased) % 360f + 360f) % 360f;
    }

    /// <summary>The cell whose angle is nearest a grip angle (cell i is turned i * 360 / count degrees).</summary>
    public static int Nearest(float degrees, int count)
    {
        int i = (int)MathF.Round(degrees / (360f / count));
        return (i % count + count) % count;
    }

    /// <summary>A shield's one picture, or a second blade turned like the main one (hanging down when the main hand is empty).</summary>
    private static int OffHandCell(Picture offHand, GripPoint? grip) =>
        offHand.Info.Grips.Length == 1 ? 0 : Nearest(grip?.Degrees ?? 90f, offHand.Info.Grips.Length);

    /// <summary>Puts one cell of a picture on a frame with its grip point on a point. Behind, it only shows where the frame is clear. Soft edges blend.</summary>
    private static void Put(Color[] into, int width, Point frame, int f, Point at, Picture picture, int cell, bool behind)
    {
        Point size = picture.Info.Cell, grip = picture.Info.Grips[cell];
        int x0 = f * frame.X, cx = cell * size.X;
        for (int y = 0; y < size.Y; y++)
            for (int x = 0; x < size.X; x++)
            {
                Color c = picture.Pixels[y * picture.Width + cx + x];
                if (c.A == 0) continue;
                int tx = at.X - grip.X + x, ty = at.Y - grip.Y + y;
                if (tx < 0 || ty < 0 || tx >= frame.X || ty >= frame.Y) continue;
                int i = ty * width + x0 + tx;
                if (behind) into[i] = PeopleArt.Over(into[i], c);
                else into[i] = c.A == 255 ? c : PeopleArt.Over(c, into[i]);
            }
    }
}
