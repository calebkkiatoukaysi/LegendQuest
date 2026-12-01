using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Components;
using LegendQuest.Rules;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// Popup that shows a skill check: the d20 with the DC above it and every modifier listed, a press to
/// roll, the tumble, then the natural roll, the total, and SUCCESS or FAILURE.
/// </summary>
/// <remarks>
/// The rules already rolled it (AbilityCheck); this only displays it, so a check comes out the same
/// whether it's shown or not, the way the Black Box's table showed what the round engine decided.
/// The die is real 3D (DiceTable, DieModel), thrown onto the panel and landing with the rolled number
/// on top. With advantage a second die is thrown next to the first and the lower one fades.
/// </remarks>
public class DiceRollOverlay : GameScreen
{
    private const string RollHint = "SPACE OR CLICK TO ROLL";
    private const string DoneHint = "SPACE OR CLICK TO GO ON";
    private const string AdvantageNote = "ADVANTAGE";
    private const string SuccessWord = "SUCCESS";
    private const string FailureWord = "FAILURE";

    /// <summary>The center panel, where the dice come to rest on it, and the area they can move in while thrown.</summary>
    private static readonly Rectangle PanelBounds = new(500, 130, 600, 650);
    private static readonly Vector2 DieCentre = new(800f, 390f);
    private static readonly Rectangle DiceArea = new(560, 215, 480, 340);

    /// <summary>Gap between the two dice with advantage, and the space between a die's bottom and the modifiers below.</summary>
    private const float PairGap = 92f;
    private const float UnderDie = 26f;

    /// <summary>Throw duration, from the press until the dice stop.</summary>
    private const float TumbleSeconds = 0.9f;

    /// <summary>When the proof run screenshots the dice in the air, in seconds into the throw: near the top of the first bounce.</summary>
    private const float ProofThrowShot = 0.12f;

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    private readonly InputAction _press = new(new[] { Buttons.A }, new[] { Keys.Space, Keys.Enter, Keys.E }, true);
    private readonly CheckResult _result;
    private readonly FormPanel _panel = new();
    private readonly DiceTable _table;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private bool _rolled;
    private bool _landed;

    /// <summary>Raised when it closes, after the result has been seen.</summary>
    public event Action Closed;

    /// <summary>Sets up a check to show.</summary>
    /// <param name="result">The check, already rolled.</param>
    public DiceRollOverlay(CheckResult result)
    {
        _result = result;
        _table = new DiceTable(DiceArea, TumbleSeconds, Dice(), result.Success ? Palette.Gold : Palette.Ember);
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;
    }

    /// <summary>Loads the panel and fonts, and builds the dice.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _table.LoadContent(_content, ScreenManager.GraphicsDevice);
    }

    /// <summary>Unloads the panel and dice.</summary>
    public override void Unload()
    {
        _content?.Unload();
        _table.Dispose();
    }

    /// <summary>A press rolls; after landing, a press continues.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_press.Occurred(input) || input.IsNewLeftClick) Press();
    }

    /// <summary>Spins, throws and lands the dice.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _table.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        if (!_rolled || _landed || !_table.Landed) return;

        _landed = true;
        _audio.Play(_result.Success ? Sfx.CheckPass : Sfx.CheckFail);
    }

    /// <summary>Draws the veil, panel, dice, label and DC, the modifiers, and after landing the total and result.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        // Render the dice to their own target first, before anything starts on the canvas.
        _table.Render(ScreenManager.GraphicsDevice);

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, PanelBounds, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        _table.Draw(spriteBatch, alpha);
        float y = PanelBounds.Top + FormPanel.Padding;
        Text.Draw(spriteBatch, _font, _result.Label, PanelBounds.Center.X, y, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        y += _font.LineSpacing;
        Text.Draw(spriteBatch, _detailFont, "DC " + _result.Dc, PanelBounds.Center.X, y, Palette.Torch * alpha, Palette.FormShadow * alpha, centred: true);

        y = DieCentre.Y + DiceTable.Radius + UnderDie;
        foreach ((string source, int amount) in _result.Modifiers)
        {
            Text.Draw(spriteBatch, _detailFont, source + "  " + Signed(amount), PanelBounds.Center.X, y, Palette.Bone * alpha, Palette.FormShadow * alpha, centred: true);
            y += _detailFont.LineSpacing;
        }
        if (_result.Advantage)
        {
            Text.Draw(spriteBatch, _detailFont, AdvantageNote, PanelBounds.Center.X, y, Palette.Gold * alpha, Palette.FormShadow * alpha, centred: true);
            y += _detailFont.LineSpacing;
        }

        if (_landed)
        {
            y += 6f;
            Text.Draw(spriteBatch, _font, "TOTAL " + _result.Total, PanelBounds.Center.X, y, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
            y += _font.LineSpacing;
            Text.Draw(spriteBatch, _font, _result.Success ? SuccessWord : FailureWord, PanelBounds.Center.X, y,
                (_result.Success ? Palette.Gold : Palette.Ember) * alpha, Palette.FormShadow * alpha, centred: true);
        }

        string hint = _landed ? DoneHint : _rolled ? string.Empty : RollHint;
        Text.Draw(spriteBatch, _detailFont, hint, PanelBounds.Center.X, PanelBounds.Bottom - FormPanel.Padding - _detailFont.LineSpacing,
            Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        spriteBatch.End();
    }

    /// <summary>For the proof run: whether the dice have landed, for a screenshot.</summary>
    internal bool ProofLanded => _landed;

    /// <summary>For the proof run: whether the dice are in the air near the top of the first bounce, for a screenshot.</summary>
    internal bool ProofThrown => _rolled && !_landed && _table.Thrown >= ProofThrowShot;

    /// <summary>For the proof run: same as a press.</summary>
    internal void ProofPress() => Press();

    /// <summary>Rolls, or continues once landed. Pressing while the dice tumble does nothing.</summary>
    private void Press()
    {
        if (IsExiting) return;

        if (!_rolled)
        {
            _rolled = true;
            _table.Throw();
            _audio.Play(Sfx.DiceRoll);
            return;
        }

        if (!_landed) return;
        ExitScreen();
        Closed?.Invoke();
    }

    /// <summary>Each die's position, its roll, and whether it's the one that counts.</summary>
    private DiceTable.Die[] Dice()
    {
        if (_result.Rolls.Count == 1) return new[] { new DiceTable.Die(DieCentre, _result.Rolls[0], true) };

        // The kept die is the first one that rolled the kept number.
        bool firstKept = _result.Rolls[0] == _result.Kept;
        return new[]
        {
            new DiceTable.Die(DieCentre - new Vector2(PairGap, 0f), _result.Rolls[0], firstKept),
            new DiceTable.Die(DieCentre + new Vector2(PairGap, 0f), _result.Rolls[1], !firstKept),
        };
    }

    /// <summary>A number with its sign, like modifiers: +2, -1, +0.</summary>
    private static string Signed(int amount) => amount < 0 ? amount.ToString() : "+" + amount;
}
