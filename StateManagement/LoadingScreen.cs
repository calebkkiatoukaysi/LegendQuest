// Adapted from the Game State Management sample from Microsoft XNA Game Studio 4.0
// Archived at https://github.com/SimonDarksideJ/GameStateManagementSample

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Components;

namespace LegendQuest.StateManagement;

/// <summary>
/// Switches between two sets of screens. Every screen on the stack exits, and once they've all
/// transitioned off, the new screens are added.
/// </summary>
/// <remarks>
/// Same as the sample, except the "Loading..." text is optional and set by me, so moving between
/// maps can show a line in between (like the door in The Black Box). The screen in between is plum,
/// the same plum every screen fades through, with the line in cream over a short gold rule.
/// </remarks>
public class LoadingScreen : GameScreen
{
    /// <summary>How long the line takes to fade in, and how long it stays before the next screens load.</summary>
    private const float LineFadeSeconds = 0.6f;
    private const float LineHoldSeconds = 1.4f;

    /// <summary>The gold rule under the line: its width and thickness, and the gap above it, in screen pixels.</summary>
    private const int RuleWidth = 220;
    private const int RuleHeight = 2;
    private const int RuleGap = 6;

    private readonly GameScreen[] _screensToLoad;
    private readonly string _line;

    private bool _otherScreensAreGone;
    private float _held;
    private SpriteFont _font;
    private ContentManager _content;

    private LoadingScreen(string line, GameScreen[] screensToLoad)
    {
        _line = line;
        _screensToLoad = screensToLoad;
    }

    /// <summary>Exits every screen on the stack and loads the new ones once they're gone.</summary>
    /// <param name="screenManager">The manager.</param>
    /// <param name="line">A line to show in between, or null for none.</param>
    /// <param name="screensToLoad">The screens to add, bottom first.</param>
    public static void Load(ScreenManager screenManager, string line, params GameScreen[] screensToLoad)
    {
        foreach (GameScreen screen in screenManager.GetScreens())
            screen.ExitScreen();

        screenManager.AddScreen(new LoadingScreen(line, screensToLoad));
    }

    /// <summary>Loads the font for the line.</summary>
    public override void Activate()
    {
        if (_line is null) return;

        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _font = _content.Load<SpriteFont>("spectral-ui");
    }

    /// <summary>Unloads the font.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Once every other screen is gone (and the line has shown long enough), adds the next screens.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has the input.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        if (!_otherScreensAreGone) return;

        if (_line is not null && _held < LineHoldSeconds)
        {
            _held += (float)gameTime.ElapsedGameTime.TotalSeconds;
            return;
        }

        ScreenManager.RemoveScreen(this);

        foreach (GameScreen screen in _screensToLoad)
        {
            if (screen is not null) ScreenManager.AddScreen(screen);
        }

        // Loading can take a second and the fixed timestep would try to catch up all at once, so reset it.
        ScreenManager.Game.ResetElapsedTime();
    }

    /// <summary>Checks if it's the only screen left. From then on it fills the screen with plum, and draws the line if there is one.</summary>
    /// <remarks>Checked in Draw like the sample, so the old screens' last fade frame gets drawn first. They fade to the same plum, so nothing jumps.</remarks>
    /// <param name="gameTime">The frame's timing.</param>
    public override void Draw(GameTime gameTime)
    {
        if (ScreenState == ScreenState.Active && ScreenManager.GetScreens().Length == 1)
            _otherScreensAreGone = true;

        if (!_otherScreensAreGone) return;

        ScreenManager.FadeBackBufferToPlum(1f);
        if (_font is null) return;

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float y = (LegendQuestGame.ScreenHeight - _font.LineSpacing) / 2f;
        float alpha = Ui.EaseOut(_held / LineFadeSeconds);

        spriteBatch.Begin(SpriteSortMode.BackToFront, BlendState.AlphaBlend, SamplerState.LinearClamp);
        Text.DrawCentered(spriteBatch, _font, _line, y, Palette.Heading * alpha, Palette.Shadow * alpha);
        var rule = new Rectangle((LegendQuestGame.ScreenWidth - RuleWidth) / 2, (int)(y + _font.LineSpacing) + RuleGap, RuleWidth, RuleHeight);
        spriteBatch.Draw(ScreenManager.BlankTexture, rule, null, Palette.Trim * alpha, 0f, Vector2.Zero, SpriteEffects.None, Layers.Text);
        spriteBatch.End();
    }
}
