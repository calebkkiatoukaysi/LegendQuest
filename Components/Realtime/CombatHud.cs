using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The full real-time HUD (11-combat.md §1, §7): player frame, party frames, target frame, boss
/// frame, hotbar with cast and swing bars, nameplates, target ring and marker, and the hover
/// tooltip. Everything is drawn from a HudView.
/// </summary>
/// <remarks>
/// <para>
/// The combat screen builds a HudView from the battle each frame and passes it in. Call Update once
/// per frame, then DrawRing in a point-sampled batch before the characters (it's on the floor),
/// DrawArt in a point-sampled batch after them, and DrawWords in a linear-sampled batch last. Each
/// piece can still be drawn on its own; this class just lays them out together and keeps their timers.
/// </para>
/// <para>
/// The layout depends on the view: party frames start under the player's aura rows, and the target
/// frame moves under the boss frame when there's a boss (the view leaves the target out when it is
/// the boss). At returns what the mouse is over (a slot, the sigil, a party row, an aura), for clicks
/// and the tooltip. DrawWords draws the tooltip over a slot or the sigil, or by the mouse for an aura.
/// The hovered slot's Focus cost is previewed on the Focus bar.
/// </para>
/// </remarks>
public class CombatHud
{
    /// <summary>HUD parts the mouse can be over.</summary>
    public enum Part
    {
        None,
        Slot,
        Sigil,
        PartyRow,
        Aura,
    }

    /// <summary>What the mouse is over: the part, its index (slot 0 to 5, or party row), and the aura if it's one.</summary>
    /// <param name="On">Which part.</param>
    /// <param name="Index">Slot or row index, or -1.</param>
    /// <param name="Aura">The aura, for Part.Aura.</param>
    public readonly record struct Spot(Part On, int Index, AuraView Aura)
    {
        /// <summary>Nothing.</summary>
        public static readonly Spot Nothing = new(Part.None, -1, null);
    }

    /// <summary>Gap between the player's aura row and the first party frame, and between the boss frame and the target frame, in screen pixels.</summary>
    private const int PartyDrop = 6;
    private const int TargetDrop = 34;

    /// <summary>Shared art, fonts and clock.</summary>
    public HudKit Kit { get; } = new();

    /// <summary>The individual pieces, for screens that need one directly (a hit's lag, a slot's flash).</summary>
    public PlayerFrame Player { get; } = new();
    public TargetFrame Target { get; } = new();
    public PartyFrames Party { get; } = new();
    public BossFrame Boss { get; } = new();
    public Hotbar Hotbar { get; } = new();
    public Nameplates Plates { get; } = new();

    /// <summary>The hover tooltip.</summary>
    public CombatCard Card { get; } = new();

    /// <summary>Loads the sheets, icon index, fonts and tooltip.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="device">The graphics device.</param>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, GraphicsDevice device, Texture2D pixel)
    {
        Kit.LoadContent(content, device, pixel);
        Card.LoadContent(content, pixel);
    }

    /// <summary>Clears the health lags and hotbar flashes, for a new fight.</summary>
    public void Reset()
    {
        Player.Reset();
        Target.Reset();
        Party.Reset();
        Boss.Reset();
        Hotbar.Reset();
    }

    /// <summary>Advances the clock, hotbar flashes and swing timer, and lays out the frames. Call once per frame, before drawing.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="view">This frame's HUD data.</param>
    public void Update(GameTime gameTime, HudView view)
    {
        Kit.Update(gameTime);
        Hotbar.Update(Kit.Delta, view.Slots, view.Player?.Swing ?? -1f);
        Arrange(view);
    }

    /// <summary>What the mouse is over: a slot, the sigil, an aura, or a party row.</summary>
    /// <param name="mouse">Mouse position, in screen pixels.</param>
    /// <param name="view">HUD data.</param>
    public Spot At(Point mouse, HudView view)
    {
        Arrange(view);
        int slot = Hotbar.At(mouse);
        if (slot == Hotbar.SigilIndex) return view.Sigil is null ? Spot.Nothing : new Spot(Part.Sigil, slot, null);
        if (slot >= 0) return slot < view.Slots.Count && view.Slots[slot] is not null ? new Spot(Part.Slot, slot, null) : Spot.Nothing;

        AuraView aura = Player.AuraAt(mouse, view.Player)
            ?? Target.AuraAt(mouse, view.Target)
            ?? BossFrame.AuraAt(mouse, view.Boss)
            ?? (view.Party is null ? null : Party.AuraAt(mouse, view.Party));
        if (aura is not null) return new Spot(Part.Aura, -1, aura);

        int row = view.Party is null ? -1 : Party.At(mouse, view.Party.Count);
        return row >= 0 ? new Spot(Part.PartyRow, row, null) : Spot.Nothing;
    }

    /// <summary>Draws the ring under the target. Use a screen-space, point-sampled batch, before the characters.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="view">HUD data.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawRing(SpriteBatch spriteBatch, HudView view, float alpha)
    {
        NameplateView target = TargetPlate(view);
        if (target is not null) TargetMarker.DrawRing(spriteBatch, Kit, target.Feet, target.Width, target.Foe, alpha);
    }

    /// <summary>Draws the nameplates, target marker, frames and hotbar. Use a point-sampled batch, after the characters.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="view">HUD data.</param>
    /// <param name="mouse">Mouse position, for the hovered slot and its cost preview, or null.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudView view, Point? mouse, float alpha)
    {
        Spot spot = mouse is { } m ? At(m, view) : Spot.Nothing;
        Player.Spend = spot.On == Part.Slot ? view.Slots[spot.Index].FocusCost : 0;

        if (view.Plates is not null)
        {
            Plates.DrawArt(spriteBatch, Kit, view.Plates, alpha);
            NameplateView target = TargetPlate(view);
            if (target is not null) TargetMarker.DrawChevron(spriteBatch, Kit, new Vector2(target.Head.X, Nameplates.Top(Kit, target)), target.Foe, alpha);
        }
        Player.DrawArt(spriteBatch, Kit, view.Player, alpha);
        if (view.Party is not null) Party.DrawArt(spriteBatch, Kit, view.Party, alpha);
        Boss.DrawArt(spriteBatch, Kit, view.Boss, alpha);
        Target.DrawArt(spriteBatch, Kit, view.Target, alpha);
        int hovered = spot.On is Part.Slot or Part.Sigil ? spot.Index : -1;
        Hotbar.DrawArt(spriteBatch, Kit, view.Slots, view.Sigil, view.Player?.Casting, view.Player?.Swing ?? -1f, hovered, alpha);
    }

    /// <summary>Draws the names, numbers and timers, and the tooltip for whatever the mouse is over. Use a linear-sampled batch, after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="view">HUD data.</param>
    /// <param name="mouse">Mouse position for the tooltip, or null for none.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudView view, Point? mouse, float alpha)
    {
        if (view.Plates is not null) Plates.DrawWords(spriteBatch, Kit, view.Plates, alpha);
        Player.DrawWords(spriteBatch, Kit, view.Player, alpha);
        if (view.Party is not null) Party.DrawWords(spriteBatch, Kit, view.Party, alpha);
        Boss.DrawWords(spriteBatch, Kit, view.Boss, alpha);
        Target.DrawWords(spriteBatch, Kit, view.Target, alpha);
        Hotbar.DrawWords(spriteBatch, Kit, view.Slots, view.Sigil, view.Player?.Casting, alpha);

        if (mouse is not { } m) return;
        Spot spot = At(m, view);
        switch (spot.On)
        {
            case Part.Slot:
                Hotbar.Describe(Card, view.Slots[spot.Index]);
                Card.DrawAbove(spriteBatch, Hotbar.Slots()[spot.Index], alpha);
                break;
            case Part.Sigil:
                Hotbar.Describe(Card, view.Sigil);
                Card.DrawAbove(spriteBatch, Hotbar.Slots()[Hotbar.SigilIndex], alpha);
                break;
            case Part.Aura:
                AuraRow.Describe(Card, spot.Aura);
                Card.DrawByMouse(spriteBatch, m, alpha);
                break;
        }
    }

    /// <summary>Lays out the frames: party under the player's auras, target under the boss.</summary>
    private void Arrange(HudView view)
    {
        Party.Top = Player.AurasBottom(view.Player) + PartyDrop;
        Target.Top = view.Boss is null ? TargetFrame.DefaultTop : BossFrame.Bottom + TargetDrop;
    }

    /// <summary>Screen areas the HUD covers, which block mouse clicks into the world: player frame and auras, party frames, boss frame and cast bar, target frame, and the hotbar with its swing and cast bars.</summary>
    /// <param name="view">HUD data.</param>
    public IEnumerable<Rectangle> Covered(HudView view) => Covered(view, false);

    /// <summary>
    /// Screen areas the HUD covers. With <paramref name="auras"/>, also includes the aura rows beside
    /// the party frames and under the boss and target frames. Used by things drawn over the world
    /// (support banners, popups, barks) to stay clear. Mouse picking skips the aura rows, since the
    /// mouse can click through the gaps in them.
    /// </summary>
    /// <param name="view">HUD data.</param>
    /// <param name="auras">Whether to include the aura rows.</param>
    public IEnumerable<Rectangle> Covered(HudView view, bool auras)
    {
        Arrange(view);
        if (view.Player is not null)
        {
            Rectangle you = Player.Bounds;
            yield return new Rectangle(you.X, you.Y, you.Width, System.Math.Max(you.Height, Player.AurasBottom(view.Player) - you.Y));
        }
        if (view.Party is not null)
        {
            foreach (Rectangle row in Party.Rows(view.Party.Count)) yield return row;
            if (auras)
                foreach (Rectangle row in Party.AuraAreas(view.Party)) yield return row;
        }
        if (view.Boss is not null)
        {
            yield return BossFrame.Bounds;
            yield return BossFrame.CastArea;
            if (auras && BossFrame.AuraArea(view.Boss) is { IsEmpty: false } bossAuras) yield return bossAuras;
        }
        if (view.Target is not null)
        {
            yield return Target.Bounds;
            if (auras && Target.AuraArea(view.Target) is { IsEmpty: false } targetAuras) yield return targetAuras;
        }
        yield return Hotbar.Panel;
        yield return Hotbar.SwingArea;
        yield return Hotbar.CastArea;
    }

    /// <summary>The target's nameplate, or null.</summary>
    private static NameplateView TargetPlate(HudView view)
    {
        if (view.Plates is null) return null;
        foreach (NameplateView plate in view.Plates)
            if (plate.IsTarget) return plate;
        return null;
    }
}
