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
/// projectiles and particles, then the screen layer: nameplates, frames and hotbar (CombatHud),
/// numbers, barks, support banners, the log, the banner, the hover card and the end panel.
/// </summary>
/// <remarks>
/// Uses the room's batch order (RoomScene back, floor, front, dark) with the fight's layers mixed in
/// (ground markers under everyone, then sprites, trails, particles), so it replaces the room's Draw
/// during a fight. The foreground and any prop in front of a fighter are drawn faded so they never
/// hide a foe. The room shakes with hits and scene shake; the HUD doesn't.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Opacity of the room's foreground during a fight.</summary>
    private const float ForegroundInFight = 0.3f;

    /// <summary>Opacity of the ring under your target.</summary>
    private const float RingStrength = 0.9f;

    /// <summary>Top-right hint in a fight. Kept short so it stays clear of the target and boss frames.</summary>
    private const string CombatHint = "L  ·  LOG      ESC  ·  PAUSE";

    /// <summary>How far above the hotbar the "can't do that" line sits, in screen pixels.</summary>
    private const int RefusalRise = 16;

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
        Point size = prop.Size;
        Vector2 at = prop.Foot + prop.Offset;
        var area = new BoundingRectangle(at.X - size.X / 2f, at.Y - size.Y, size.X, size.Y);
        foreach (WalkerSprite walker in _fighters.Values)
            if (prop.Foot.Y > walker.Position.Y && area.CollidesWith(walker.Figure)) return true;
        return false;
    }

    /// <summary>Draws the fight instead of the room's own Draw.</summary>
    private void DrawCombat(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        Matrix shake = BeginWorld(_cueShake.Transform * _effects.Shake);
        Matrix world = _camera.Transform * shake;
        float pixel = _camera.Pixel;
        float alpha = TransitionAlpha;
        Color tint = WorldTint;
        HudView view = _hudView ?? BuildHudView();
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
        foreach (PropSprite prop in AllProps()) prop.Draw(spriteBatch, prop.Layer(ZoneCatalog.RoomHeight), HidesAFighter(prop) ? tint * ForegroundInFight : tint);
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
            foreach (TorchSprite torch in _torches) torch.DrawGlow(spriteBatch, GlowRadius, GlowColor);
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

        // 4. Screen layer: top band, HUD art, support banners, words, numbers (kept off everything
        //    else) and barks.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        spriteBatch.Draw(_band, new Rectangle(0, 0, LegendQuestGame.ScreenWidth, _band.Height), Color.White * alpha);
        spriteBatch.End();

        List<SupportBannerView> supports = SupportBanners();
        float supportAlpha = alpha * MathHelper.Lerp(1f, SupportsUnderBanner, _banner.Showing);
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        DrawSupportBannersArt(spriteBatch, supports, supportAlpha);
        _hud.DrawArt(spriteBatch, view, mouse, alpha);
        DrawLessonPulse(spriteBatch, alpha);
        spriteBatch.End();

        List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> barks = PlaceBarks();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _popups.Draw(spriteBatch, _camera.ToScreen, alpha, KeepOff(view, supports, barks), _plates,
            id => _fighters.TryGetValue(id, out WalkerSprite figure) ? figure.Position : null);
        DrawSupportBannersWords(spriteBatch, supports, supportAlpha);
        _hud.DrawWords(spriteBatch, view, mouse, alpha);
        DrawBubbles(spriteBatch, barks, alpha);
        DrawHeading(spriteBatch, CombatHint, LegendQuestGame.ScreenWidth - Margin, true, alpha);
        _log.Draw(spriteBatch, alpha);
        DrawRefusal(spriteBatch, alpha);
        _banner.Draw(spriteBatch, alpha);
        DrawFighterCard(spriteBatch, alpha);
        spriteBatch.End();

        // 5. End panel, toasts, and a tip card on top.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _result.DrawArt(spriteBatch, alpha);
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _result.DrawWords(spriteBatch, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp,
            transformMatrix: Matrix.CreateTranslation(0f, ToastDrop, 0f));
        _toast.Draw(spriteBatch, alpha);
        spriteBatch.End();

        DrawTutorial(spriteBatch, alpha);
        ScreenManager.FadeBackBufferToBlack(TransitionPosition);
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
    /// Screen areas the floating numbers avoid: HUD frames and aura rows, nameplates, support banners,
    /// barks, the banner, the log, the corner hint and the "can't do that" line. Also fills in _plates.
    /// </summary>
    private List<Rectangle> KeepOff(HudView view, IReadOnlyList<SupportBannerView> supports, List<(Rectangle Box, List<string> Rows, Color Colour, float Shown)> barks)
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
        _keepOff.Add(_log.Bounds);

        Vector2 hint = _detailFont.MeasureString(CombatHint);
        _keepOff.Add(new Rectangle((int)(LegendQuestGame.ScreenWidth - Margin - hint.X), (int)(HeadingY - HeadingSpread.Y), (int)hint.X, (int)(hint.Y + HeadingSpread.Y * 2f)));
        if (_refusalClock > 0f && _refusal is not null)
        {
            Vector2 refusal = _detailFont.MeasureString(_refusal.ToUpperInvariant());
            Rectangle over = Hotbar.CastArea;
            _keepOff.Add(new Rectangle((int)(over.Center.X - refusal.X / 2f), over.Y - RefusalRise - _detailFont.LineSpacing, (int)refusal.X, _detailFont.LineSpacing));
        }
        return _keepOff;
    }

    /// <summary>Draws why the last action failed, over the hotbar, fading out.</summary>
    private void DrawRefusal(SpriteBatch spriteBatch, float alpha)
    {
        if (_refusalClock <= 0f || _refusal is null) return;
        float shown = MathHelper.Clamp(_refusalClock / (RefusalSeconds / 3f), 0f, 1f) * alpha;
        Rectangle over = Hotbar.CastArea;
        Text.Draw(spriteBatch, _detailFont, _refusal.ToUpperInvariant(), over.Center.X, over.Y - RefusalRise - _detailFont.LineSpacing,
            Palette.Ember * shown, Palette.Shadow * shown, centred: true);
    }
}
