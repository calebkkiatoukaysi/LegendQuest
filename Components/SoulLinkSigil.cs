using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Combat;

namespace LegendQuest.Components;

/// <summary>
/// The Soul-Link sigil (two clasped hands) shown by a scene outside combat, beside the first two
/// party cards (yours and the Soul-Bound's). In combat the sigil is hotbar slot 7 instead
/// (Components/Realtime/Hotbar).
/// </summary>
/// <remarks>
/// Scene sigil cues show it (Mark and DrawMark) in the state they ask for: gold for On and Gold, gold
/// with a glow for Glow, violet, broken grey for Grey and Cold, nothing for Off, and the two flicker
/// states as a flash.
/// </remarks>
public class SoulLinkSigil
{
    /// <summary>Draw scale beside the party cards.</summary>
    private const float MarkScale = 3f;

    /// <summary>Glow brightness at the low point of its pulse, relative to the peak.</summary>
    private const float GlowLeast = 0.6f;

    /// <summary>Flicker duration, in seconds.</summary>
    private const float FlickerSeconds = 0.09f;

    /// <summary>Duration of a one-frame flash from a sigil cue: 1/30 s (03-art-overhaul.md §4.4).</summary>
    private const float OneFrameSeconds = 1f / 30f;

    /// <summary>Glow pulse speed, in radians per second.</summary>
    private const float PulseRate = 3.2f;

    /// <summary>How far the glow extends past the sigil (fraction of its size), and its brightness.</summary>
    private const float GlowReach = 0.55f;
    private const float GlowStrength = 0.55f;

    private CombatArt _art;
    private Texture2D _glow;
    private float _clock;

    /// <summary>The state a sigil cue set, or null if none; plus a flash on top and its time left.</summary>
    private SigilState? _marked;
    private SigilState _flash;
    private float _flashLeft;

    /// <summary>Sigil size on screen, in screen pixels.</summary>
    public static int Size => (int)(CombatIcons.Piece("soul-link-gold").Width * MarkScale);

    /// <summary>Whether a scene is showing it, in a visible state or a flash.</summary>
    public bool Marked => _flashLeft > 0f || _marked is SigilState state && state != SigilState.Off;

    /// <summary>Loads the glow and keeps the shared combat art.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="art">The combat sheets.</param>
    public void LoadContent(ContentManager content, CombatArt art)
    {
        _glow = content.Load<Texture2D>("glow");
        _art = art;
    }

    /// <summary>Sets the state from a sigil cue, or flashes it. The two flicker states are always flashes, and any state can be one frame if the cue says so.</summary>
    /// <param name="state">The state.</param>
    /// <param name="oneFrame">Whether it only lasts one frame, then goes back to the previous state.</param>
    public void Mark(SigilState state, bool oneFrame)
    {
        if (!oneFrame && state is not (SigilState.FlickerGold or SigilState.FlickerViolet))
        {
            _marked = state;
            return;
        }
        _flash = state;
        _flashLeft = oneFrame ? OneFrameSeconds : FlickerSeconds;
    }

    /// <summary>Hides whatever a scene set.</summary>
    public void Unmark()
    {
        _marked = null;
        _flashLeft = 0f;
    }

    /// <summary>Advances the glow pulse and any flash.</summary>
    public void Update(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _clock += seconds;
        _flashLeft = MathF.Max(0f, _flashLeft - seconds);
    }

    /// <summary>Draws the sigil in its current state at a point. Use a point-sampled batch.</summary>
    /// <param name="spriteBatch">Screen-space, point-sampled, deferred batch.</param>
    /// <param name="at">Top left, in screen pixels.</param>
    /// <param name="alpha">Screen fade.</param>
    public void DrawMark(SpriteBatch spriteBatch, Point at, float alpha)
    {
        SigilState? state = _flashLeft > 0f ? _flash : _marked;
        string piece = state switch
        {
            SigilState.On or SigilState.Gold or SigilState.Glow or SigilState.FlickerGold => "soul-link-gold",
            SigilState.Violet => "soul-link-violet",
            SigilState.Grey or SigilState.Cold => "soul-link-broken",
            SigilState.FlickerViolet => "soul-link-flicker",
            _ => null,
        };
        if (piece is null) return;

        var bounds = new Rectangle(at.X, at.Y, Size, Size);
        if (state == SigilState.Glow)
        {
            float breathe = 0.5f + 0.5f * MathF.Sin(_clock * PulseRate);
            Rectangle glow = bounds;
            glow.Inflate((int)(bounds.Width * GlowReach), (int)(bounds.Height * GlowReach));
            spriteBatch.Draw(_glow, glow, Palette.Gold * (GlowStrength * MathHelper.Lerp(GlowLeast, 1f, breathe) * alpha));
        }
        _art.Piece(spriteBatch, piece, bounds.Location.ToVector2(), MarkScale, Color.White * alpha);
    }
}
