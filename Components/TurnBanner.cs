using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace LegendQuest.Components;

/// <summary>
/// The banner across the middle of the screen when a fight starts or the turn changes: YOUR TURN,
/// or whose turn it is, with a line under it.
/// </summary>
/// <remarks>
/// A band of the soft backing with thin rules above and below, gold for the party and orange
/// for enemies. It slides in, holds long enough to read, and fades, without pausing anything: the
/// fight keeps going under it. A new one replaces the current one.
/// </remarks>
public class TurnBanner
{
    /// <summary>Slide-in, hold and fade-out times, in seconds. A fight runs these on its clock, so the hold is 1.25 s of real time, enough to read a fight's name and the line under it.</summary>
    private const float InSeconds = 0.18f;
    private const float HoldSeconds = 1f;
    private const float OutSeconds = 0.3f;

    /// <summary>Slide-in distance, in screen pixels.</summary>
    private const float Slide = 36f;

    /// <summary>Vertical center of the banner, in screen pixels: over the fight, under the turn order.</summary>
    private const float MiddleY = 360f;

    /// <summary>Title scale relative to the UI font.</summary>
    private const float TitleScale = 1.35f;

    /// <summary>How far the backing extends past the text, and the gap and thickness of the rules, in screen pixels.</summary>
    private static readonly Vector2 Spread = new(120f, 18f);
    private const float RuleGap = 10f;
    private const int RuleThickness = 2;

    /// <summary>Rule length relative to the text width.</summary>
    private const float RuleShare = 1.2f;

    /// <summary>Rule brightness relative to the heading.</summary>
    private const float RuleStrength = 0.8f;

    private SpriteFont _title;
    private SpriteFont _detail;
    private Texture2D _glow;
    private Texture2D _pixel;

    private string _heading;
    private string _line;
    private Color _colour;
    private float _clock = float.MaxValue;

    /// <summary>Loads the fonts and the glow texture for the backing.</summary>
    /// <param name="content">The content manager to load with.</param>
    /// <param name="pixel">One white pixel for the rules (the screen manager's BlankTexture).</param>
    public void LoadContent(ContentManager content, Texture2D pixel)
    {
        _title = content.Load<SpriteFont>("spectral-ui");
        _detail = content.Load<SpriteFont>("spectral-detail");
        _glow = content.Load<Texture2D>("glow");
        _pixel = pixel;
    }

    /// <summary>Shows a banner, replacing the current one.</summary>
    /// <param name="heading">Main text, in capitals.</param>
    /// <param name="line">Line under it, or null.</param>
    /// <param name="colour">Color of the heading and rules.</param>
    public void Show(string heading, string line, Color colour)
    {
        _heading = heading;
        _line = line;
        _colour = colour;
        _clock = 0f;
    }

    /// <summary>Seconds left on the current banner, or 0 if none.</summary>
    public float Left => _heading is null || _clock == float.MaxValue ? 0f : MathF.Max(0f, InSeconds + HoldSeconds + OutSeconds - _clock);

    /// <summary>
    /// Screen area the current banner covers (backing, rules and slide), or null if none. Used so
    /// popups over the fight can stay clear of it.
    /// </summary>
    public Rectangle? Area
    {
        get
        {
            if (Left <= 0f) return null;
            (float width, float height) = Measure();
            int reach = (int)MathF.Max(width * RuleShare / 2f, width / 2f + Spread.X / 2f);
            float centre = LegendQuestGame.ScreenWidth / 2f;
            int top = (int)(MiddleY - height / 2f - Spread.Y), bottom = (int)MathF.Ceiling(MiddleY + height / 2f + Spread.Y);
            return new Rectangle((int)(centre - Slide) - reach, top, reach * 2 + (int)Slide, bottom - top);
        }
    }

    /// <summary>Combined width and height of the heading and the line under it, in screen pixels.</summary>
    private (float Width, float Height) Measure()
    {
        Vector2 headingSize = _title.MeasureString(_heading) * TitleScale;
        Vector2 lineSize = _line is null ? Vector2.Zero : _detail.MeasureString(_line);
        return (MathF.Max(headingSize.X, lineSize.X), headingSize.Y + lineSize.Y);
    }

    /// <summary>How visible the banner is now, 0 to 1, including fades. 0 if none is up.</summary>
    public float Showing
    {
        get
        {
            float length = InSeconds + HoldSeconds + OutSeconds;
            if (_heading is null || _clock >= length) return 0f;
            return MathF.Min(MathHelper.Clamp(_clock / InSeconds, 0f, 1f), MathHelper.Clamp((length - _clock) / OutSeconds, 0f, 1f));
        }
    }

    /// <summary>Hides the banner immediately.</summary>
    public void Clear() => _clock = float.MaxValue;

    /// <summary>Advances the banner's timer.</summary>
    public void Update(GameTime gameTime)
    {
        if (_clock < float.MaxValue) _clock += (float)gameTime.ElapsedGameTime.TotalSeconds;
    }

    /// <summary>Draws the banner if one is up.</summary>
    /// <param name="spriteBatch">Screen-space, linear-sampled, deferred batch.</param>
    /// <param name="alpha">Screen fade.</param>
    public void Draw(SpriteBatch spriteBatch, float alpha)
    {
        float length = InSeconds + HoldSeconds + OutSeconds;
        if (_heading is null || _clock >= length) return;

        float coming = MathHelper.Clamp(_clock / InSeconds, 0f, 1f);
        float going = MathHelper.Clamp((length - _clock) / OutSeconds, 0f, 1f);
        float shown = MathF.Min(coming, going) * alpha;
        float x = LegendQuestGame.ScreenWidth / 2f - Slide * (1f - coming) * (1f - coming);

        Vector2 headingSize = _title.MeasureString(_heading) * TitleScale;
        Vector2 lineSize = _line is null ? Vector2.Zero : _detail.MeasureString(_line);
        float width = MathF.Max(headingSize.X, lineSize.X);
        float height = headingSize.Y + lineSize.Y;
        float top = MiddleY - height / 2f;

        var area = new Rectangle((int)(x - width / 2f), (int)(top - Spread.Y), (int)width, (int)(height + Spread.Y * 2f));
        Text.DrawBacking(spriteBatch, _glow, area, (int)Spread.X, Palette.Backing * shown);

        int rule = (int)(width * RuleShare);
        Color ruleColour = _colour * (RuleStrength * shown);
        spriteBatch.Draw(_pixel, new Rectangle((int)(x - rule / 2f), (int)(top - RuleGap), rule, RuleThickness), ruleColour);
        spriteBatch.Draw(_pixel, new Rectangle((int)(x - rule / 2f), (int)(top + height + RuleGap), rule, RuleThickness), ruleColour);

        var headingAt = new Vector2(MathF.Round(x - headingSize.X / 2f), MathF.Round(top));
        spriteBatch.DrawString(_title, _heading, headingAt + Palette.ShadowOffset, Palette.Shadow * shown, 0f, Vector2.Zero, TitleScale, SpriteEffects.None, 0f);
        spriteBatch.DrawString(_title, _heading, headingAt, _colour * shown, 0f, Vector2.Zero, TitleScale, SpriteEffects.None, 0f);

        if (_line is not null)
            Text.Draw(spriteBatch, _detail, _line, x, top + headingSize.Y, Palette.Bone * shown, Palette.Shadow * shown, centred: true);
    }
}
