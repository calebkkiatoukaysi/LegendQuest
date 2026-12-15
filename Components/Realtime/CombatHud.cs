using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components.Realtime;

/// <summary>
/// The full real-time HUD (11-combat.md §1, §7): player frame, party frames, target frame, boss
/// frame, the bottom bar with the hotbar, cast and swing bars and key hints, nameplates, target ring
/// and marker, and the hover tooltip. Everything is drawn from a HudView.
/// </summary>
/// <remarks>
/// <para>
/// The combat screen builds a HudView from the battle each frame and passes it in. Call Update once
/// per frame, then DrawRing in a point-sampled batch before the characters (it's on the floor),
/// DrawArt in a point-sampled batch after them, and DrawWords in a linear-sampled batch. The tooltip
/// goes over all of that: PlaceCard once per frame, then DrawCardArt (point-sampled) and DrawCardWords
/// (linear). Each piece can still be drawn on its own; this class just lays them out together and
/// keeps their timers.
/// </para>
/// <para>
/// The layout depends on the view: party frames start under the player's aura rows, and the target
/// frame moves under the boss frame when there's a boss (the view leaves the target out when it is
/// the boss). At returns what the mouse is over (a slot, the sigil, a party row, an aura), for clicks
/// and the tooltip. The tooltip sits over the bar for a slot or the sigil, or by the mouse for an aura.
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

    /// <summary>The key hints in the bar's right wing.</summary>
    private static readonly KeyHint[] Hints = { new("TARGET", "TAB"), new("PAUSE", "ESC") };

    private readonly HintBar _hints = new();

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

    /// <summary>How visible the frames at the top are, 0 to 1. The screen fades them in as the bottom bar slides up. The bar itself doesn't fade, since it hides the strip under the raised room.</summary>
    public float FramesShown { get; set; } = 1f;

    /// <summary>Loads the sheets, icon index, fonts and tooltip.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="device">The graphics device.</param>
    /// <param name="pixel">One white pixel (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, GraphicsDevice device, Texture2D pixel)
    {
        Kit.LoadContent(content, device, pixel);
        Card.LoadContent(content, pixel);
        _hints.LoadContent(content);
    }

    /// <summary>Frees the textures the HUD made itself rather than loaded.</summary>
    public void Unload() => Kit.Unload();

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

    /// <summary>Draws the nameplates, target marker, frames, and the bottom bar with the hotbar. Use a point-sampled batch, after the characters.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="view">HUD data.</param>
    /// <param name="mouse">Mouse position, for the hovered slot and its cost preview, or null.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawArt(SpriteBatch spriteBatch, HudView view, Point? mouse, float alpha)
    {
        Spot spot = mouse is { } m ? At(m, view) : Spot.Nothing;
        Player.Spend = spot.On == Part.Slot ? view.Slots[spot.Index].FocusCost : 0;
        Party.Hovered = spot.On == Part.PartyRow ? spot.Index : -1;

        if (view.Plates is not null)
        {
            Plates.DrawArt(spriteBatch, Kit, view.Plates, alpha);
            NameplateView target = TargetPlate(view);
            if (target is not null) TargetMarker.DrawChevron(spriteBatch, Kit, new Vector2(target.Head.X, Nameplates.Top(Kit, target)), target.Foe, alpha);
        }
        float frames = alpha * FramesShown;
        Player.DrawArt(spriteBatch, Kit, view.Player, frames);
        if (view.Party is not null) Party.DrawArt(spriteBatch, Kit, view.Party, frames);
        Boss.DrawArt(spriteBatch, Kit, view.Boss, frames);
        Target.DrawArt(spriteBatch, Kit, view.Target, frames);
        int hovered = spot.On is Part.Slot or Part.Sigil ? spot.Index : -1;
        Hotbar.DrawArt(spriteBatch, Kit, view.Slots, view.Sigil, view.Player?.Casting, view.Player?.Swing ?? -1f, hovered, alpha);
        _hints.DrawCaps(spriteBatch, Hints, HintsAt, alpha, align: 1f);
    }

    /// <summary>Draws the names, numbers, timers and key hints. Use a linear-sampled batch, after DrawArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="view">HUD data.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawWords(SpriteBatch spriteBatch, HudView view, float alpha)
    {
        if (view.Plates is not null) Plates.DrawWords(spriteBatch, Kit, view.Plates, alpha);
        float frames = alpha * FramesShown;
        Player.DrawWords(spriteBatch, Kit, view.Player, frames);
        if (view.Party is not null) Party.DrawWords(spriteBatch, Kit, view.Party, frames);
        Boss.DrawWords(spriteBatch, Kit, view.Boss, frames);
        Target.DrawWords(spriteBatch, Kit, view.Target, frames);
        Hotbar.DrawWords(spriteBatch, Kit, view.Slots, view.Sigil, view.Player?.Casting, alpha);
        _hints.DrawWords(spriteBatch, Hints, HintsAt, alpha, align: 1f);
    }

    /// <summary>
    /// Fills and places the tooltip for whatever the mouse is over: above the bar for a slot or the sigil,
    /// by the mouse for an aura. Hides it over anything else. Call once per frame, before DrawCardArt.
    /// </summary>
    /// <param name="view">HUD data.</param>
    /// <param name="mouse">Mouse position, or null for none.</param>
    public void PlaceCard(HudView view, Point? mouse)
    {
        Spot spot = mouse is { } m ? At(m, view) : Spot.Nothing;
        switch (spot.On)
        {
            case Part.Slot:
                Hotbar.Describe(Card, view.Slots[spot.Index]);
                Card.PlaceAbove(OverBar(spot.Index));
                break;
            case Part.Sigil:
                Hotbar.Describe(Card, view.Sigil);
                Card.PlaceAbove(OverBar(Hotbar.SigilIndex));
                break;
            case Part.Aura:
                AuraRow.Describe(Card, spot.Aura);
                Card.PlaceByMouse(mouse.Value);
                break;
            default:
                Card.Hide();
                break;
        }
    }

    /// <summary>Draws the tooltip's plate. Use a point-sampled batch, after DrawWords.</summary>
    /// <param name="spriteBatch">Point-sampled batch.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawCardArt(SpriteBatch spriteBatch, float alpha) => Card.DrawArt(spriteBatch, alpha);

    /// <summary>Draws the tooltip's text. Use a linear-sampled batch, after DrawCardArt.</summary>
    /// <param name="spriteBatch">Linear-sampled batch.</param>
    /// <param name="alpha">Opacity.</param>
    public void DrawCardWords(SpriteBatch spriteBatch, float alpha) => Card.DrawWords(spriteBatch, alpha);

    /// <summary>Where the right wing's key hints end.</summary>
    private static Vector2 HintsAt => new(LegendQuestGame.ScreenWidth - Hotbar.WingMargin, Hotbar.HintTop);

    /// <summary>The part of the bar's top edge over a slot, for a tooltip to sit above.</summary>
    private static Rectangle OverBar(int slot)
    {
        Rectangle r = Hotbar.Slots()[slot];
        return new Rectangle(r.X, Hotbar.Dock.Y, r.Width, 1);
    }

    /// <summary>Lays out the frames: party under the player's auras, target under the boss.</summary>
    private void Arrange(HudView view)
    {
        Party.Top = Player.AurasBottom(view.Player) + PartyDrop;
        Target.Top = view.Boss is null ? TargetFrame.DefaultTop : BossFrame.Bottom + TargetDrop;
    }

    /// <summary>Screen areas the HUD covers, which block mouse clicks into the world: player frame and auras, party frames, boss frame and cast bar, target frame, and the bottom bar.</summary>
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
        yield return Hotbar.Dock;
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
