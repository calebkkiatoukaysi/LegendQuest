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
/// on top. With advantage a second die is thrown next to the first and the lower one fades. The panel
/// is as tall as its modifiers need, with room kept for the total and result so it doesn't grow when
/// the dice land.
/// </remarks>
public class DiceRollOverlay : GameScreen
{
    private const string AdvantageNote = "ADVANTAGE";
    private const string SuccessWord = "SUCCESS";
    private const string FailureWord = "FAILURE";

    private static readonly KeyHint[] RollHints = { new("ROLL", "ENTER", KeyCaps.Click) };
    private static readonly KeyHint[] DoneHints = { new("NEXT", "ENTER", KeyCaps.Click) };

    /// <summary>Down from the panel's top: where the dice come to rest, and half the size of the area they can move in while thrown.</summary>
    private const int DieDrop = 236;
    private static readonly Point DiceReach = new(240, 170);

    /// <summary>Gap between the two dice with advantage, and the space between a die's bottom and the modifiers below.</summary>
    private const float PairGap = 92f;
    private const int UnderDie = Ui.Section + Ui.Hair;

    /// <summary>Height of a modifier's line, and of the total and the result under them, in screen pixels.</summary>
    private const int ModifierLine = 32;
    private const int ResultLine = 46;

    /// <summary>Throw duration, from the press until the dice stop.</summary>
    private const float TumbleSeconds = 0.9f;

    /// <summary>When the proof run screenshots the dice in the air, in seconds into the throw: near the top of the first bounce.</summary>
    private const float ProofThrowShot = 0.12f;

    private readonly InputAction _press = new(new[] { Buttons.A }, new[] { Keys.Space, Keys.Enter, Keys.E }, true);
    private readonly CheckResult _result;
    private readonly FormPanel _panel = new();
    private readonly HintBar _hintBar = new();
    private readonly Chip _chip = new();
    private readonly DiceTable _table;

    /// <summary>The panel, and where the dice rest on it.</summary>
    private readonly Rectangle _bounds;
    private readonly Vector2 _dieCentre;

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

        // Sized from fixed line heights, since the dice need their spot before the fonts are loaded.
        int lines = result.Modifiers.Count + (result.Advantage ? 1 : 0);
        int height = DieDrop + (int)DiceTable.Radius + UnderDie + lines * ModifierLine + Ui.Tight + ResultLine * 2 + HintBar.Room + Ui.Padding;
        _bounds = FormLayout.Centred(Ui.NarrowWidth, height);
        _dieCentre = new Vector2(_bounds.Center.X, _bounds.Top + DieDrop);
        var area = new Rectangle((int)_dieCentre.X - DiceReach.X, (int)_dieCentre.Y - DiceReach.Y, DiceReach.X * 2, DiceReach.Y * 2);

        _table = new DiceTable(area, TumbleSeconds, Dice(), result.Success ? Palette.Gold : Palette.Ember);
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;
    }

    /// <summary>Loads the panel and fonts, and builds the dice.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _hintBar.LoadContent(_content);
        _chip.LoadContent(_content, ScreenManager.BlankTexture);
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

    /// <summary>Draws the veil, panel, dice, label and DC, the modifiers, and after landing the total and result, with the hint along the bottom.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        float middle = _bounds.Center.X;
        Vector2 footer = HintBar.FooterOf(_bounds);
        KeyHint[] hints = _landed ? DoneHints : _rolled ? null : RollHints;

        // Render the dice to their own target first, before anything starts on the canvas.
        _table.Render(ScreenManager.GraphicsDevice);

        // The DC sits in a chip under the check's name.
        string dc = "DC " + _result.Dc;
        var chipAt = new Vector2(middle - _chip.Measure(dc, false) / 2f, _bounds.Top + Ui.Padding + FormLayout.HeadHeight(_font, null) + Ui.Small);

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        _panel.DrawVeil(spriteBatch, alpha);
        _panel.Draw(spriteBatch, _bounds, alpha);
        _chip.DrawPlate(spriteBatch, chipAt, dc, Palette.Trim, alpha);
        if (hints is not null) _hintBar.DrawCaps(spriteBatch, hints, footer, alpha);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        _table.Draw(spriteBatch, alpha);
        Text.Draw(spriteBatch, _font, _result.Label, middle, FormLayout.HeadingTop(_bounds, _font), Palette.Heading * alpha, Palette.FormShadow * alpha,
            centred: true, width: _bounds.Width - Ui.Padding * 2);
        _chip.DrawWords(spriteBatch, chipAt, dc, Palette.Torch, alpha);

        float y = _dieCentre.Y + DiceTable.Radius + UnderDie;
        foreach ((string source, int amount) in _result.Modifiers)
        {
            Text.Draw(spriteBatch, _detailFont, source + "  " + Signed(amount), middle, Text.CentredOn(_detailFont, y + ModifierLine / 2f),
                Palette.Bone * alpha, Palette.FormShadow * alpha, centred: true);
            y += ModifierLine;
        }
        if (_result.Advantage)
        {
            Text.Draw(spriteBatch, _detailFont, AdvantageNote, middle, Text.CentredOn(_detailFont, y + ModifierLine / 2f),
                Palette.Gold * alpha, Palette.FormShadow * alpha, centred: true);
            y += ModifierLine;
        }

        if (_landed)
        {
            y += Ui.Tight;
            Text.Draw(spriteBatch, _font, "TOTAL " + _result.Total, middle, Text.CentredOn(_font, y + ResultLine / 2f),
                Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
            y += ResultLine;
            Text.Draw(spriteBatch, _font, _result.Success ? SuccessWord : FailureWord, middle, Text.CentredOn(_font, y + ResultLine / 2f),
                (_result.Success ? Palette.Gold : Palette.Ember) * alpha, Palette.FormShadow * alpha, centred: true);
        }

        if (hints is not null) _hintBar.DrawWords(spriteBatch, hints, footer, alpha);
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
        if (_result.Rolls.Count == 1) return new[] { new DiceTable.Die(_dieCentre, _result.Rolls[0], true) };

        // The kept die is the first one that rolled the kept number.
        bool firstKept = _result.Rolls[0] == _result.Kept;
        return new[]
        {
            new DiceTable.Die(_dieCentre - new Vector2(PairGap, 0f), _result.Rolls[0], firstKept),
            new DiceTable.Die(_dieCentre + new Vector2(PairGap, 0f), _result.Rolls[1], !firstKept),
        };
    }

    /// <summary>A number with its sign, like modifiers: +2, -1, +0.</summary>
    private static string Signed(int amount) => amount < 0 ? amount.ToString() : "+" + amount;
}
