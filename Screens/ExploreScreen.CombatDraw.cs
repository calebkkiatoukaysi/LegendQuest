using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Characters.Motion;
using LegendQuest.Collisions;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Draws a fight: the room and fighters, floor markers and the target ring, darkness, weapon trails,
/// projectiles and particles, then the screen layer: nameplates, frames and the bottom bar
/// (CombatHud), numbers, barks, support banners, the log, the banner, the hover cards and the end panel.
/// </summary>
/// <remarks>
/// Uses the room's batch order (RoomScene back, floor, front, dark) with the fight's layers mixed in
/// (ground markers under everyone, then sprites, trails, particles), so it replaces the room's Draw
/// during a fight. The foreground and any prop in front of a fighter are drawn faded so they never
/// hide a foe. The room shakes with hits and scene shake; the HUD doesn't. The bottom bar would cover
/// the front of the floor, so the view is raised while it's up (SlideFightBar): the bar slides in when
/// a fight starts and the room rises with it, and both settle back when it ends.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Opacity of the room's foreground during a fight.</summary>
    private const float ForegroundInFight = 0.3f;

    /// <summary>Opacity of the ring under your target.</summary>
    private const float RingStrength = 0.9f;

    /// <summary>How far above the bottom bar the "can't do that" line sits, in screen pixels.</summary>
    private const int RefusalRise = 10;

    /// <summary>How long the bottom bar takes to slide in or out, in seconds.</summary>
    private const float BarSlideSeconds = 0.3f;

    /// <summary>How far in the bottom bar is: 0 away, 1 up for a fight.</summary>
    private float _barUp;

    /// <summary>Max width of the bark lane before a line wraps, and the gap between lines, in screen pixels.</summary>
    private const float BarkLaneWidth = 640f;
    private const int BarkLaneGap = 4;

    /// <summary>Opacity of the support banners while the main banner is up, so it doesn't show through.</summary>
    private const float SupportsUnderBanner = 0.2f;

    /// <summary>Areas the floating numbers avoid this frame, and nameplates by id. Reused to avoid allocating every frame.</summary>
    private readonly List<Rectangle> _keepOff = new();
    private readonly List<(string Id, Rectangle Box)> _plates = new();

    /// <summary>Whether a prop covers a fighter, so it gets drawn faded like the foreground.</summary>
    private bool HidesAFighter(PropSprite prop)
    {
        Vector2 size = prop.Size;
        Vector2 at = prop.Foot + prop.Offset;
        var area = new BoundingRectangle(at.X - size.X / 2f, at.Y - size.Y, size.X, size.Y);
        foreach (WalkerSprite walker in _fighters.Values)
            if (prop.Foot.Y > walker.Position.Y && area.CollidesWith(walker.Figure)) return true;
        return false;
    }

    /// <summary>
    /// Slides the fight's bottom bar a step in or out and raises the view to match, so the floor's
    /// front edge stays above the bar and nobody's feet are under it. The frames at the top fade in
    /// with it.
    /// </summary>
    /// <remarks>
    /// The room is as tall as the screen, so the camera can't look lower by itself. While the bar is
    /// up the camera's bounds go that much below the room and the camera is held at the bottom of
    /// them. The strip of nothing under the room is always behind the bar. Runs from Draw, before the
    /// world, so it keeps going while the fight is paused.
    /// </remarks>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="up">Whether the bar is coming in (a fight is on) or leaving.</param>
    private void SlideFightBar(GameTime gameTime, bool up)
    {
        float step = (float)gameTime.ElapsedGameTime.TotalSeconds / BarSlideSeconds;
        _barUp = up ? MathF.Min(1f, _barUp + step) : MathF.Max(0f, _barUp - step);
        float eased = _barUp * _barUp * (3f - 2f * _barUp);
        Hotbar.Drop = (int)MathF.Round(Hotbar.DockHeight * (1f - eased));
        _hud.FramesShown = eased;

        // Whole world pixels, and never more than the bar covers.
        BoundingRectangle room = _scene.Bounds;
        int zoom = _camera.Zoom;
        float floorToBottom = (room.Bottom - FloorFront()) * zoom;
        int most = (int)MathF.Ceiling(Hotbar.FightLift(floorToBottom) / (float)zoom);
        int lift = Math.Clamp((int)(most * eased), 0, Math.Max(0, (Hotbar.DockHeight - Hotbar.Drop) / zoom));
        _camera.Bounds = new BoundingRectangle(room.X, room.Y, room.Width, room.Height + lift);
        _camera.SnapTo(new Vector2(_camera.Centre.X, lift > 0 ? float.MaxValue : _camera.Centre.Y));
    }

    /// <summary>The front edge of the room's floor at its lowest, in world pixels.</summary>
    private float FloorFront()
    {
        float front = float.MinValue;
        foreach (Vector2 point in _room.Floor) front = MathF.Max(front, point.Y);
        return front;
    }

    /// <summary>Draws the fight instead of the room's own Draw.</summary>
    private void DrawCombat(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        bool sliding = _barUp < 1f;
        SlideFightBar(gameTime, true);
        Matrix shake = BeginWorld(_cueShake.Transform * _effects.Shake);
        Matrix world = _camera.Transform * shake;
        float pixel = _camera.Pixel;
        float alpha = TransitionAlpha;
        Color tint = WorldTint;
        // The view moves while the bar slides in, so the plates are placed again for this frame.
        if (_hudView is null || sliding) _hudView = BuildHudView();
        HudView view = _hudView;
        Point? mouse = _proofAutoplay && _proofAim is null ? null : _mouse;

        // 1. Room background, floor markers and target ring, then everything on the floor sorted
        //    by depth, then the faded foreground.
        _scene.DrawBack(gameTime, spriteBatch, _camera, tint, shake);
        _effects.DrawGround(world);
        // The ring is laid out in screen pixels; in the pixel look it gets scaled down with the floor.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: _inPixelWorld ? PixelWorld.Screen : Matrix.Identity);
        _hud.DrawRing(spriteBatch, view, alpha * RingStrength);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        foreach (PropSprite prop in AllProps()) prop.Draw(spriteBatch, prop.Layer(_room.Height), HidesAFighter(prop) ? tint * ForegroundInFight : tint);
        foreach (TorchSprite torch in _torches) torch.Draw(spriteBatch, Layers.WallFlame);
        foreach (Npc npc in _npcs) npc.Walker.Draw(spriteBatch, OnFloor(npc.Walker.Position), pixel, tint);
        foreach (WalkerSprite walker in _walkers) walker.Draw(spriteBatch, OnFloor(walker.Position), pixel, tint);
        foreach (WalkerSprite walker in _spawned) walker.Draw(spriteBatch, OnFloor(walker.Position), pixel, tint);
        spriteBatch.End();
        _scene.DrawFront(spriteBatch, _camera, tint * ForegroundInFight, shake);

        // 2. Darkness for dark rooms, with torch light over it.
        _scene.DrawDark(spriteBatch, _camera, shake);
        if (_room.Dark)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, Blends.PremultipliedAdditive, SamplerState.LinearClamp, transformMatrix: world);
            foreach (TorchSprite torch in _torches) torch.DrawGlow(spriteBatch, GlowRadius / _room.People, GlowColor);
            spriteBatch.End();
        }

        // 3. Weapon trails, light particles and projectiles.
        if (_effects.Ribbons is RibbonBatch ribbons)
        {
            ribbons.Begin(world);
            foreach (WalkerSprite walker in _fighters.Values) walker.DrawTrail(ribbons);
            ribbons.End();
        }
        _effects.DrawParticles(spriteBatch, world);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: world);
        _effects.DrawFlying(spriteBatch);
        spriteBatch.End();
        EndWorld(spriteBatch);

        // 4. Screen layer: HUD art, support banners and the log's plate, then words, numbers (kept
        //    off everything else), barks, the banner and a toast.
        List<SupportBannerView> supports = SupportBanners();
        float supportAlpha = alpha * MathHelper.Lerp(1f, SupportsUnderBanner, _banner.Showing);
        PlaceCards(view, mouse);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        DrawSupportBannersArt(spriteBatch, supports, supportAlpha);
        _hud.DrawArt(spriteBatch, view, mouse, alpha);
        _log.DrawArt(spriteBatch, alpha);
        DrawLessonPulse(spriteBatch, alpha);
        spriteBatch.End();

        List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> barks = PlaceBarks();
        float toastTop = FightToastTop(view);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _popups.Draw(spriteBatch, _camera.ToScreen, alpha, KeepOff(view, supports, barks, toastTop), _plates,
            id => _fighters.TryGetValue(id, out WalkerSprite figure) ? figure.Position : null);
        DrawSupportBannersWords(spriteBatch, supports, supportAlpha);
        _hud.DrawWords(spriteBatch, view, alpha);
        _log.DrawWords(spriteBatch, alpha);
        DrawBubbles(spriteBatch, barks, alpha);
        DrawRefusal(spriteBatch, alpha);
        _banner.Draw(spriteBatch, alpha);
        _toast.Draw(spriteBatch, alpha, toastTop);
        spriteBatch.End();

        // 5. The hover card over all of that: its plate, then its words.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _hud.DrawCardArt(spriteBatch, alpha);
        _card.DrawArt(spriteBatch, alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _hud.DrawCardWords(spriteBatch, alpha);
        _card.DrawWords(spriteBatch, alpha);
        spriteBatch.End();

        // 6. End panel, and a tip card on top.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _result.DrawArt(spriteBatch, alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _result.DrawWords(spriteBatch, alpha);
        spriteBatch.End();

        DrawTutorial(spriteBatch, alpha);
        ScreenManager.FadeBackBufferToPlum(TransitionPosition);
    }

    /// <summary>
    /// Places the barks (lines said mid-fight) in their own lane across the middle of the screen, below the
    /// HUD frames, oldest at the top. Over the speaker's head they covered nameplates and numbers, and each
    /// line already names the speaker. Lines waiting for the banner to go aren't placed.
    /// </summary>
    private List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> PlaceBarks()
    {
        var bubbles = new List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)>();
        int top = HudClear;
        foreach ((WalkerSprite _, string text, float clock, float length) in _barks)
        {
            if (clock < 0f) continue;
            List<string> rows = Text.Wrap(text, _detailFont, BarkLaneWidth);
            float width = 0f;
            foreach (string row in rows) width = MathF.Max(width, _detailFont.MeasureString(row).X);
            float height = rows.Count * _detailFont.LineSpacing;
            var box = new Rectangle((int)(LegendQuestGame.ScreenWidth / 2f - width / 2f - LineSpread.X), top,
                (int)(width + LineSpread.X * 2f), (int)(height + LineSpread.Y * 2f));
            box = ClearOfHud(box);

            float shown = MathHelper.Clamp(MathF.Min(clock / BanterFadeInSeconds, (length - clock) / BanterFadeOutSeconds), 0f, 1f);
            bubbles.Add((box, rows, Palette.Torch, shown));
            top = box.Bottom + BarkLaneGap;
        }
        return bubbles;
    }

    /// <summary>
    /// Places this frame's hover card: the HUD's for a slot, the sigil or an aura, or the fighter under
    /// the mouse's. Both keep off the banner while it's across the screen.
    /// </summary>
    private void PlaceCards(HudView view, Point? mouse)
    {
        _hud.Card.Avoid.Clear();
        _card.Avoid.Clear();
        if (_banner.Area is Rectangle banner)
        {
            _hud.Card.Avoid.Add(banner);
            _card.Avoid.Add(banner);
        }
        _hud.PlaceCard(view, mouse);
        PlaceFighterCard();
    }

    /// <summary>
    /// Top of a toast's text in a fight: where it goes in a room, moved down past any frame, aura row,
    /// the log or the banner it would cover.
    /// </summary>
    private float FightToastTop(HudView view)
    {
        float top = ToastTop;
        for (int pass = 0; pass < 8 && _toast.Area(top) is Rectangle area; pass++)
        {
            Rectangle hit = Rectangle.Empty;
            foreach (Rectangle frame in _hud.Covered(view, true))
                if (frame.Intersects(area) && frame.Bottom > hit.Bottom) hit = frame;
            if (_log.Shown && _log.Bounds.Intersects(area) && _log.Bounds.Bottom > hit.Bottom) hit = _log.Bounds;
            if (_banner.Area is Rectangle banner && banner.Intersects(area) && banner.Bottom > hit.Bottom) hit = banner;
            if (hit.IsEmpty || hit.Bottom > LegendQuestGame.ScreenHeight / 2) break;
            top += hit.Bottom + HudClear - area.Y;
        }
        return top;
    }

    /// <summary>
    /// Screen areas the floating numbers avoid: HUD frames and aura rows, nameplates, support banners,
    /// barks, the banner, the log, a hover card, a toast and the "can't do that" line. Also fills in _plates.
    /// </summary>
    private List<Rectangle> KeepOff(HudView view, IReadOnlyList<SupportBannerView> supports, List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> barks, float toastTop)
    {
        _keepOff.Clear();
        _plates.Clear();
        _keepOff.AddRange(_hud.Covered(view, true));
        if (view.Plates is not null)
            foreach (NameplateView plate in view.Plates)
            {
                Rectangle bounds = Nameplates.Bounds(_hud.Kit, plate);
                _keepOff.Add(bounds);
                _plates.Add((plate.Id, bounds));
            }
        foreach (SupportBannerView support in supports)
            if (_supportFigures.TryGetValue(support.Id, out WalkerSprite walker) && walker.Opacity > 0f) _keepOff.Add(SupportBannerOver(walker, support));
        foreach ((Rectangle box, _, _, _) in barks) _keepOff.Add(box);
        if (_banner.Area is Rectangle banner) _keepOff.Add(banner);
        if (_log.Shown) _keepOff.Add(_log.Bounds);
        if (_hud.Card.Area is Rectangle slotCard) _keepOff.Add(slotCard);
        if (_card.Area is Rectangle fighterCard) _keepOff.Add(fighterCard);
        if (_toast.Area(toastTop) is Rectangle toast) _keepOff.Add(toast);

        if (_refusalClock > 0f && _refusal is not null)
        {
            Vector2 refusal = _detailFont.MeasureString(_refusal.ToUpperInvariant());
            _keepOff.Add(new Rectangle((int)(LegendQuestGame.ScreenWidth / 2f - refusal.X / 2f), RefusalTop, (int)refusal.X, _detailFont.LineSpacing));
        }
        return _keepOff;
    }

    /// <summary>Top of the "can't do that" line: just over the bottom bar.</summary>
    private int RefusalTop => Hotbar.Dock.Y - RefusalRise - _detailFont.LineSpacing;

    /// <summary>Draws why the last action failed, over the bottom bar, fading out. Outlined, since it's over the floor.</summary>
    private void DrawRefusal(SpriteBatch spriteBatch, float alpha)
    {
        if (_refusalClock <= 0f || _refusal is null) return;
        float shown = MathHelper.Clamp(_refusalClock / (RefusalSeconds / 3f), 0f, 1f) * alpha;
        HudKit.Outlined(spriteBatch, _detailFont, _refusal.ToUpperInvariant(), new Vector2(LegendQuestGame.ScreenWidth / 2f, RefusalTop), Palette.Ember * shown, shown, align: 0.5f);
    }
}
