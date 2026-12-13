using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components.Realtime;
using LegendQuest.Items;
using LegendQuest.Rules;
using CastView = LegendQuest.Components.Realtime.CastView;

namespace LegendQuest.Screens;

/// <summary>
/// Builds the HudView from the engine state every frame (Story/11-combat.md §1): your frame, party
/// rows, the target frame with cast bar and auras, the boss frame, the hotbar with cooldown sweeps,
/// and nameplates for everyone else.
/// </summary>
/// <remarks>
/// The HUD views (Components/Realtime/Views) never see the engine. Times are converted from engine ms
/// to seconds and fractions are 0 to 1. Your swing timer shows while auto attack is on and there's a
/// foe. A foe's nameplate shows its telegraph filling up to when the hit lands. Locked hotbar slots
/// show the rank that unlocks them; the potion slot counts healing potions in the bag.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>How far down a sprite's box the head is, as a fraction. Imported sprites have room above the head.</summary>
    private const float HeadRoom = 0.12f;

    /// <summary>The HUD built this frame.</summary>
    private HudView _hudView;

    /// <summary>Engine ms to seconds.</summary>
    private static float Seconds(int ms) => ms / 1000f;

    /// <summary>Builds this frame's HUD from the fight.</summary>
    private HudView BuildHudView()
    {
        Fighter leader = _battle.Leader;
        FighterHudView player = leader is null ? null : HudOf(leader, isPlayer: true);

        var party = new List<FighterHudView>();
        foreach (Fighter fighter in _battle.Fighters)
            if (fighter.Side == Side.Party && fighter != leader && fighter.Present && !fighter.HasLeft) party.Add(HudOf(fighter));

        Fighter aimed = leader?.Target is { Present: true, HasLeft: false } target && !(target.IsDead && target.Side == Side.Foes) ? target : null;
        BossView boss = null;
        Fighter framed = aimed;
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (!fighter.Present || fighter.IsDead || fighter.HasLeft || !_battle.IsBoss(fighter)) continue;
            PhaseView phases = _battle.Phase(fighter);
            var thresholds = new List<float>();
            for (int i = 1; i < phases.Shares.Count; i++) thresholds.Add((float)phases.Shares[i]);
            boss = new BossView(HudOf(fighter), null, phases.Current, thresholds, phases.Name?.ToUpperInvariant());
            // The boss frame already shows the boss's health, cast and auras, so skip a duplicate
            // target frame. A targeted add keeps its own.
            if (framed == fighter) framed = null;
            break;
        }

        var slots = new List<SlotView>();
        SoulLinkView sigil = null;
        if (leader is not null)
        {
            IReadOnlyList<Combat.Realtime.BarSlot> bar = _battle.Bar(leader);
            for (int key = 1; key <= Hotbar.SlotCount; key++)
            {
                Combat.Realtime.BarSlot slot = bar.FirstOrDefault(each => each.Key == key);
                slots.Add(slot is null ? EmptySlot(key) : SlotOf(leader, slot));
            }
            if (bar.FirstOrDefault(each => each.Key == Battle.SoulLinkKey) is Combat.Realtime.BarSlot link)
                sigil = new SoulLinkView(link.Charges, Battle.SoulLinkCharges, !link.Unlocked, DuoDown(), 0f,
                    Text: "When you and the Soul-Bound both land a hit on the same foe within 3 seconds, the bond charges. Twice charged, the two of you strike it as one: both weapons and 1d8 radiant, a sure hit.");
        }

        return new HudView(player, party, framed is null ? null : HudOf(framed), boss, slots, sigil, Plates(leader, aimed));
    }

    /// <summary>A fighter as the frames show them.</summary>
    /// <param name="fighter">The fighter.</param>
    /// <param name="isPlayer">Whether it's your own frame, which shows your swing timer.</param>
    private FighterHudView HudOf(Fighter fighter, bool isPlayer = false)
    {
        PortraitView portrait = PortraitView.Of(FighterWalker(fighter.Id), fighter.Id);
        bool foe = fighter.Side == Side.Foes;

        var auras = new List<AuraView>();
        foreach (Aura aura in fighter.Auras)
        {
            if (aura.TotalMs > 0 && _battle.Remaining(aura) <= 0) continue;
            string icon = aura.Definition.Condition is ConditionId condition ? condition.ToString().ToLowerInvariant() : aura.Id;
            auras.Add(new AuraView(icon, aura.Name, aura.Stacks, Seconds(_battle.Remaining(aura)), Seconds(aura.TotalMs), aura.Beneficial,
                aura.Skill?.Description, aura.Source is Fighter source && source != fighter ? source.Name : null));
        }

        float swing = -1f;
        if (isPlayer && fighter.AutoAttackOn && fighter.Target is not null && fighter.SwingTotalMs > 0)
            swing = MathHelper.Clamp(1f - fighter.SwingLeftMs / (float)fighter.SwingTotalMs, 0f, 1f);

        return new FighterHudView(fighter.Id, fighter.Name, LineOf(fighter), portrait, foe,
            fighter.Hp, fighter.MaxHp, fighter.TempHp, fighter.Focus, foe ? 0 : Fighter.MaxFocus, fighter.BaseAc,
            auras, CastOf(fighter), swing, fighter.IsDown, fighter.DeathSuccesses, fighter.DeathFailures,
            fighter == _battle.Leader?.Target, fighter.IsDead || fighter.HasLeft);
    }

    /// <summary>The line under a name: "LEVEL 3 SWORDHAND  ·  RANK 2" for party members, a guest's class, or a foe's kind.</summary>
    /// <remarks>Uses the member's current level and rank, so a rank earned at the end shows on the victory panel.</remarks>
    private static string LineOf(Fighter fighter)
    {
        if (fighter.Member is PartyMember member)
        {
            string cls = ClassCatalog.Get(member.Class).Name.ToUpperInvariant();
            return fighter.Kind == FighterKind.Member ? $"LEVEL {member.Level} {cls}  ·  RANK {member.Rank}" : cls;
        }
        if (fighter.Side == Side.Party) return "ALLY";
        if (fighter.Enemy is EnemyDefinition enemy) return enemy.Beast ? "BEAST" : enemy.Undead ? "UNDEAD" : "FOE";
        return "FOE";
    }

    /// <summary>What a fighter is casting or winding up, for the cast bar, or null.</summary>
    private CastView CastOf(Fighter fighter)
    {
        if (fighter.Casting is not Combat.Realtime.CastView cast) return null;
        float length = Math.Max(1, cast.ImpactMs - cast.StartMs);
        float through = MathHelper.Clamp((_battle.NowMs - cast.StartMs) / length, 0f, 1f);
        return new CastView(cast.Name.ToUpperInvariant(), cast.SkillId, through, Seconds(Math.Max(0, cast.ImpactMs - _battle.NowMs)), cast.Interruptible);
    }

    /// <summary>One hotbar slot.</summary>
    private SlotView SlotOf(Fighter leader, Combat.Realtime.BarSlot slot)
    {
        SkillDefinition skill = slot.Skill;
        string key = slot.Key.ToString(CultureInfo.InvariantCulture);
        if (!slot.Unlocked)
            return new SlotView(null, key, skill.Name, 0, 0f, 0f, 0f, 0f, false, slot.WhyNot, true, true, 0f, 0f,
                Text: skill.Description, Locked: $"RANK {slot.UnlockRank}");

        bool potion = slot.Key == Battle.PotionKey;
        string icon = potion ? "drink-potion" : skill.Id;
        if (slot.Key == 1 && leader.Auto?.Id is string auto) icon = WeaponKinds.Shoots(leader.WeaponKind) && skill.Weapon ? "auto-ranged" : auto;
        return new SlotView(icon, key, skill.Name, slot.FocusCost, Seconds(slot.CooldownLeftMs), Seconds(slot.CooldownTotalMs),
            Seconds(slot.GcdLeftMs), Seconds(slot.GcdTotalMs), slot.Usable, slot.WhyNot, slot.Affordable, slot.InReach, 0f, 0f,
            Count: potion ? HealingPotions().ToString(CultureInfo.InvariantCulture) : null,
            Detail: DetailOf(slot), Text: skill.Description);
    }

    /// <summary>An empty hotbar slot.</summary>
    private static SlotView EmptySlot(int key) =>
        new(null, key.ToString(CultureInfo.InvariantCulture), "Empty", 0, 0f, 0f, 0f, 0f, false, "Nothing in the kit goes here", true, true, 0f, 0f, Locked: "—");

    /// <summary>A slot card's numbers line: Focus cost, cooldown and range.</summary>
    private static string DetailOf(Combat.Realtime.BarSlot slot)
    {
        var parts = new List<string>();
        if (slot.FocusCost > 0) parts.Add($"{slot.FocusCost} FOCUS");
        if (slot.CooldownTotalMs > 0) parts.Add($"{Seconds(slot.CooldownTotalMs).ToString("0.#", CultureInfo.InvariantCulture)} s COOLDOWN");
        if (slot.Skill.CastMs > 0) parts.Add($"{Seconds(slot.Skill.CastMs).ToString("0.#", CultureInfo.InvariantCulture)} s CAST");
        parts.Add(slot.Skill.Range.ToString().ToUpperInvariant());
        return string.Join("  ·  ", parts);
    }

    /// <summary>Total healing potions in the bag.</summary>
    private int HealingPotions()
    {
        int count = 0;
        foreach (ItemDefinition item in ItemCatalog.All)
            if (item.Kind == ItemKind.Consumable && !item.Heals.IsNone) count += _game.Bag.Count(item.Id);
        return count;
    }

    /// <summary>Whether you or the Soul-Bound is down, which strains the bond.</summary>
    private bool DuoDown()
    {
        foreach (string duo in new[] { Origins.You, Origins.SoulBound })
            if (FighterOf(duo) is { IsDown: true } or { IsDead: true }) return true;
        return false;
    }

    /// <summary>Nameplates for everyone but you, back to front: name, health, telegraph, and the target ring and marker.</summary>
    private List<NameplateView> Plates(Fighter leader, Fighter aimed)
    {
        var plates = new List<NameplateView>();
        var order = new List<(Fighter Fighter, WalkerSprite Walker)>();
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (fighter == leader || !fighter.Present || fighter.HasLeft || fighter.IsDead || fighter.Vanished) continue;
            if (!_fighters.TryGetValue(fighter.Id, out WalkerSprite walker) || walker.Opacity <= 0.05f) continue;
            order.Add((fighter, walker));
        }
        order.Sort((a, b) => a.Walker.Position.Y.CompareTo(b.Walker.Position.Y));

        foreach ((Fighter fighter, WalkerSprite walker) in order)
        {
            Vector2 head = _camera.ToScreen(HeadOf(walker, fighter.IsDown));
            Vector2 feet = _camera.ToScreen(walker.Position);
            float width = walker.ShadowSize.X * _camera.Zoom;
            TelegraphView warn = null;
            if (fighter.Side == Side.Foes && fighter.Casting is Combat.Realtime.CastView cast)
            {
                float length = Math.Max(1, cast.ImpactMs - cast.StartMs);
                warn = new TelegraphView(cast.SkillId, MathHelper.Clamp((_battle.NowMs - cast.StartMs) / length, 0f, 1f));
            }
            string numbers = _showAll || fighter == aimed ? $"{fighter.Hp} / {fighter.MaxHp}" : null;
            plates.Add(new NameplateView(fighter.Id, fighter.Name, head, feet, width, (float)fighter.HpShare, fighter.Side == Side.Foes,
                fighter == aimed, warn, fighter.IsDown, numbers));
        }
        return Unheaped(plates);
    }

    /// <summary>The fight stance's frame on a full character sheet (WalkerSprite.People's ready frame).</summary>
    private const int ReadyFrame = 8;

    /// <summary>
    /// Top of someone's head in the room. Someone drawn from a character sheet uses that sheet's
    /// figure: the fight stance, or the frame they're lying on when down. So a name sits on its own
    /// fighter's head, not at their picture's height. Anyone else uses their figure's box.
    /// </summary>
    /// <param name="walker">Their sprite.</param>
    /// <param name="down">Whether they're down.</param>
    private static Vector2 HeadOf(WalkerSprite walker, bool down)
    {
        if (walker.People is PeopleSheet sheet)
        {
            int frame = down ? walker.PeopleFrame(sheet) : sheet.Frames > ReadyFrame ? ReadyFrame : 0;
            if (SheetFigure.HeadHeight(sheet, frame) is float high) return new Vector2(walker.Position.X, walker.Position.Y - high);
        }
        var box = walker.Figure;
        return new Vector2(walker.Position.X, box.Top + box.Height * (walker.DrawsArt ? HeadRoom : 0f));
    }

    /// <summary>Vertical gap kept between nameplates, in screen pixels.</summary>
    private const int PlateGap = 2;

    /// <summary>
    /// Moves overlapping nameplates apart. Going from front to back, a plate that would overlap one in
    /// front of it moves up above it, so crowded names stack. The target ring stays at the feet.
    /// </summary>
    /// <param name="plates">The plates, back to front.</param>
    private List<NameplateView> Unheaped(List<NameplateView> plates)
    {
        var placed = new List<Rectangle>();
        for (int i = plates.Count - 1; i >= 0; i--)
        {
            NameplateView plate = plates[i];
            for (int tries = 0; tries < plates.Count; tries++)
            {
                Rectangle box = PlateBox(plate);
                int clash = placed.FindIndex(other => other.Intersects(box));
                if (clash < 0) break;
                plate = plate with { Head = plate.Head - new Vector2(0f, box.Bottom - placed[clash].Top + PlateGap) };
            }
            plates[i] = plate;
            placed.Add(PlateBox(plate));
        }
        return plates;
    }

    /// <summary>Screen area a nameplate covers: as wide as its name or bar, from the top of its telegraph or name down to the head.</summary>
    private Rectangle PlateBox(NameplateView plate)
    {
        float wide = MathF.Max(_hud.Kit.Small.MeasureString(plate.Name).X, PlateBarRoom) + PlateGap * 2;
        float top = Nameplates.Top(_hud.Kit, plate);
        return new Rectangle((int)(plate.Head.X - wide / 2f), (int)top, (int)wide, (int)MathF.Max(1f, plate.Head.Y - top));
    }

    /// <summary>Width of a nameplate's bar in screen pixels, used for short names' boxes.</summary>
    private const float PlateBarRoom = 80f;
}
