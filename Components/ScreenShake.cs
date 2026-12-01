using System;
using Microsoft.Xna.Framework;

namespace LegendQuest.Components;

/// <summary>Screen shake strength, from the options.</summary>
public enum ShakeStrength
{
    /// <summary>Normal strength.</summary>
    Full,

    /// <summary>A third as strong, and no kick.</summary>
    Reduced,

    /// <summary>No shake.</summary>
    Off,
}

/// <summary>What caused a shake, which sets how much trauma it adds (ScreenShake.TraumaOf).</summary>
public enum ShakeCause
{
    /// <summary>An auto attack or other light hit. Adds nothing, since everyone does these every two seconds.</summary>
    Light,

    /// <summary>A heavy melee skill landing.</summary>
    Heavy,

    /// <summary>A spell or shot hitting one target.</summary>
    Spell,

    /// <summary>A spell hitting several targets (a burst, a ground marker resolving).</summary>
    AreaSpell,

    /// <summary>A killing blow.</summary>
    Kill,

    /// <summary>The player taking a hit.</summary>
    PlayerHit,

    /// <summary>The player taking a big hit: more than a fifth of their max HP.</summary>
    PlayerBigHit,

    /// <summary>A boss slam or big area attack.</summary>
    BossSlam,

    /// <summary>A body hitting the floor: a knockdown or death.</summary>
    Land,

    /// <summary>A party member going down.</summary>
    Downed,
}

/// <summary>
/// Screen shake when a hit lands. Its Transform goes after the camera's in SpriteBatch.Begin, so the
/// whole map shakes and zooms in slightly toward the hit, then settles.
/// </summary>
/// <remarks>
/// A smaller version of The Black Box's ScreenShake. A fight has lots of hits, so a hit is a nudge
/// and a crit a jolt, never enough to lose your place. Hits add "trauma" (0 to 1) that decays over
/// time, and the shake is trauma squared so it fades out smoothly. The zoom keeps the edge of the map
/// from showing. TraumaOf sets how much each event adds (from the feel spec): nothing for auto
/// attacks, a little for spells, more for heavy skills, crits and kills. A heavy hit also kicks the
/// view a few pixels in the hit direction (Kick with a direction), springing back in about 0.1 s.
/// Strength comes from the options: Reduced is a third as much with no kick, Off is nothing.
/// </remarks>
public class ScreenShake
{
    /// <summary>Max shift at full trauma, in screen pixels.</summary>
    /// <remarks>Less vertical than horizontal, since the screen is wider than it is tall.</remarks>
    private const float MaxShiftX = 9f;
    private const float MaxShiftY = 5f;

    /// <summary>Max zoom at full trauma. 0.02 is 2%.</summary>
    private const float MaxZoom = 0.02f;

    /// <summary>Trauma lost per second. The biggest hit is gone in a little over half a second.</summary>
    private const float Recovery = 1.8f;

    /// <summary>Wobble speed in radians per second. Each axis uses a different multiple so it never moves in a circle.</summary>
    private const float Wobble = 47f;

    /// <summary>Strength multiplier for Reduced.</summary>
    private const float ReducedShare = 1f / 3f;

    /// <summary>Kick: screen pixels per unit of trauma, max distance, and spring-back rate per second.</summary>
    private const float KickPixels = 12f;
    private const float KickMost = 5f;
    private const float KickReturn = 22f;

    /// <summary>Extra trauma a crit adds.</summary>
    public const float CriticalTrauma = 0.2f;

    private float _trauma;
    private float _clock;
    private Vector2 _focus;
    private Vector2 _kick;

    /// <summary>The matrix to apply after the camera's. Identity when not shaking.</summary>
    public Matrix Transform { get; private set; } = Matrix.Identity;

    /// <summary>Shake strength from the options. Starts at Full.</summary>
    public ShakeStrength Strength { get; set; } = ShakeStrength.Full;

    /// <summary>Trauma an event adds at full strength, 0 to 1. A crit adds CriticalTrauma more.</summary>
    /// <param name="cause">The event.</param>
    /// <param name="critical">Whether it was a crit.</param>
    public static float TraumaOf(ShakeCause cause, bool critical = false)
    {
        float trauma = cause switch
        {
            ShakeCause.Light => 0f,
            ShakeCause.Heavy => 0.25f,
            ShakeCause.Spell => 0.15f,
            ShakeCause.AreaSpell => 0.3f,
            ShakeCause.Kill => 0.4f,
            ShakeCause.PlayerHit => 0.2f,
            ShakeCause.PlayerBigHit => 0.45f,
            ShakeCause.BossSlam => 0.5f,
            ShakeCause.Land => 0.12f,
            ShakeCause.Downed => 0.35f,
            _ => 0f,
        };
        return MathF.Min(1f, trauma + (critical ? CriticalTrauma : 0f));
    }

    /// <summary>Adds shake for a hit, zooming toward where it landed.</summary>
    /// <remarks>The focus is clamped away from the edges so the zoom always covers the shift (MaxShift / MaxZoom from each side).</remarks>
    /// <param name="amount">Strength, 0 to 1, at full strength. Adds up, capped at 1.</param>
    /// <param name="focus">Hit position, in screen pixels.</param>
    public void Kick(float amount, Vector2 focus) => Kick(amount, focus, Vector2.Zero);

    /// <summary>Adds shake for a hit, zooming toward where it landed, and kicks the view a few pixels in the hit direction.</summary>
    /// <param name="amount">Strength, 0 to 1, at full strength.</param>
    /// <param name="focus">Hit position, in screen pixels.</param>
    /// <param name="direction">Hit direction (attacker to target), any length. Zero for no kick.</param>
    public void Kick(float amount, Vector2 focus, Vector2 direction)
    {
        float share = Strength switch
        {
            ShakeStrength.Off => 0f,
            ShakeStrength.Reduced => ReducedShare,
            _ => 1f,
        };
        if (share <= 0f || amount <= 0f) return;
        _trauma = MathHelper.Clamp(_trauma + amount * share, 0f, 1f);

        const float insetX = MaxShiftX / MaxZoom, insetY = MaxShiftY / MaxZoom;
        _focus = new Vector2(
            MathHelper.Clamp(focus.X, insetX, LegendQuestGame.ScreenWidth - insetX),
            MathHelper.Clamp(focus.Y, insetY, LegendQuestGame.ScreenHeight - insetY));

        if (Strength == ShakeStrength.Full && direction != Vector2.Zero)
        {
            _kick += Vector2.Normalize(direction) * amount * KickPixels;
            if (_kick.Length() > KickMost) _kick = Vector2.Normalize(_kick) * KickMost;
        }
    }

    /// <summary>Adds the shake for an event type (TraumaOf), with a kick if it has a direction.</summary>
    /// <param name="cause">The event.</param>
    /// <param name="critical">Whether it was a crit.</param>
    /// <param name="focus">Position, in screen pixels.</param>
    /// <param name="direction">Hit direction, or zero for none.</param>
    public void Kick(ShakeCause cause, bool critical, Vector2 focus, Vector2 direction = default) =>
        Kick(TraumaOf(cause, critical), focus, direction);

    /// <summary>Stops the shake immediately.</summary>
    public void Clear()
    {
        _trauma = 0f;
        _kick = Vector2.Zero;
        Transform = Matrix.Identity;
    }

    /// <summary>Decays the shake and builds this frame's matrix.</summary>
    public void Update(GameTime gameTime) => Update((float)gameTime.ElapsedGameTime.TotalSeconds);

    /// <summary>Decays the shake and builds this frame's matrix.</summary>
    /// <param name="elapsed">Seconds since the last update.</param>
    public void Update(float elapsed)
    {
        _clock += elapsed;
        _trauma = MathF.Max(0f, _trauma - Recovery * elapsed);
        _kick *= MathF.Exp(-KickReturn * elapsed);
        if (_kick.LengthSquared() < 0.04f) _kick = Vector2.Zero;

        if (_trauma <= 0f && _kick == Vector2.Zero)
        {
            Transform = Matrix.Identity;
            return;
        }

        float shake = _trauma * _trauma;
        float x = MathF.Round(MaxShiftX * shake * MathF.Sin(_clock * Wobble) * MathF.Cos(_clock * Wobble * 0.31f) + _kick.X);
        float y = MathF.Round(MaxShiftY * shake * MathF.Sin(_clock * Wobble * 1.37f + 1.3f) + _kick.Y);
        float zoom = 1f + MaxZoom * shake;

        // Scale around the focus, then shift, like zooming a camera on a point. The shift is in whole
        // pixels so the tiles don't shimmer while it settles.
        Transform = Matrix.CreateTranslation(-_focus.X, -_focus.Y, 0f)
            * Matrix.CreateScale(zoom, zoom, 1f)
            * Matrix.CreateTranslation(_focus.X + x, _focus.Y + y, 0f);
    }
}
