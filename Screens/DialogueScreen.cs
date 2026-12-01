using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Audio;
using LegendQuest.Characters;
using LegendQuest.Components;
using LegendQuest.Dialogue;
using LegendQuest.Items;
using LegendQuest.Save;
using LegendQuest.StateManagement;
using LegendQuest.Story;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Conversation popup: the scene dims, the speaker's portrait and name show on the panel, the line
/// types out, and a question's options are numbered under it.
/// </summary>
/// <remarks>
/// It only displays what DialogueRunner says; the runner has the rules. A check opens the dice overlay
/// and the next line waits until it closes. A line can have a painting behind it, with the panel kept
/// as small as the text allows so the painting shows. Card lines show big in the middle of the screen,
/// and chapter lines show the chapter card (the same one the ship arrival ends on). If a painting has
/// you and the Soul-Bound in it, your sprites are baked when it opens and passed to the painting. A
/// voice is heard, not seen: their portrait is tinted violet and faded, with no name. Approval, gold,
/// items, joining, going to camp and leaving show as toasts, and everything the runner does is raised
/// through Happened so the map underneath can update (someone leaving or joining). Nothing underneath
/// moves while it's open unless a line's stage cues move it: a CutsceneDirector plays each line's cues
/// on the map before the line shows, and the script's closing cues after the last line. While cues
/// play the panel is hidden, and Escape or a click skips them. Their fade is drawn here, over the
/// painting and under the panel.
/// </remarks>
public class DialogueScreen : GameScreen
{
    private const string NextHint = "ENTER  ·  NEXT";
    private const string LastHint = "ENTER  ·  DONE";
    private const string ChooseHint = "1-4 OR CLICK  ·  CHOOSE";

    /// <summary>Panel position: across the bottom, as tall as its contents.</summary>
    private const int PanelLeft = 170;
    private const int PanelWidth = 1260;
    private const int PanelBottom = 870;
    private const int Inset = 30;

    /// <summary>The portrait well: a 96 art pixel pixel portrait at 3x (docs/pixel-art-brief.md §1), and its frame.</summary>
    private const int PortraitSize = PortraitKit.Grid * 3;
    private const int PortraitFrame = 14;

    /// <summary>Where the text starts (past the portrait) and its wrap width.</summary>
    private const int TextLeft = Inset + PortraitSize + PortraitFrame + 26;
    private const int TextWidth = PanelWidth - TextLeft - Inset;

    /// <summary>Option row layout: height, text offset past the number and icon, and icon size on screen.</summary>
    private const int OptionRow = 36;
    private const int OptionIndent = 70;
    private const int IconSize = 24;

    /// <summary>The face crop on a sheet: head and shoulders of the down-facing frame.</summary>
    private static readonly Rectangle Bust = new(4, 4, 24, 24);

    /// <summary>Option icons in dialogue-icons.png: 12 art pixels square, in this order.</summary>
    private const int IconCell = 12;
    private enum Icon { Die, Heart, Lock, Honorable, Pragmatic, Witty }

    /// <summary>How dark the scene gets behind the panel, and behind a card.</summary>
    private static readonly Color Veil = new Color(44, 30, 82) * 0.3f;
    private static readonly Color CardVeil = new Color(36, 24, 70) * 0.84f;

    /// <summary>Card text: short ones use the title font, long ones wrap in the UI font.</summary>
    private const int ShortCard = 26;
    private const int CardWidth = 1100;

    /// <summary>Height of the hint under a card above the bottom of the screen.</summary>
    private const float CardHintRise = 60f;

    /// <summary>Tint for a voice's portrait: the force violet from combat, at 70%, so they read as heard but not present.</summary>
    private static readonly Color VoiceTint = new Color(178, 142, 255) * 0.7f;

    /// <summary>The timer bar for a timed question, and its color.</summary>
    private const int ClockHeight = 6;
    private static readonly Color ClockColor = new(222, 182, 98);

    /// <summary>Fade time for a painting behind the lines.</summary>
    private const float PaintingFade = 0.6f;

    /// <summary>Letters per second for each text speed. Instant shows the whole line.</summary>
    private static readonly Dictionary<TextSpeed, float> LettersPerSecond = new()
    {
        [TextSpeed.Slow] = 28f,
        [TextSpeed.Normal] = 55f,
        [TextSpeed.Fast] = 110f,
        [TextSpeed.Instant] = float.PositiveInfinity,
    };

    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    private readonly InputAction _next = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space, Keys.E }, true);
    private readonly InputAction _up = new(new[] { Buttons.DPadUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _skip = new(new[] { Buttons.Start, Buttons.Back }, new[] { Keys.Escape }, true);
    private static readonly Keys[] Numbers = { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };

    private readonly DialogueRunner _runner;
    private readonly SaveData _game;
    private readonly Func<string, (string Name, Texture2D Sheet, ImportedFigure Art)> _speaker;
    private readonly ICutsceneStage _stage;
    private readonly FormPanel _panel = new();
    private readonly PaintingSprite _paintings = new();
    private readonly Paperdoll _paperdoll = new();
    private readonly QuestBoardSprite _board = new();
    private readonly ChapterCard _chapterCard = new();
    private readonly Toast _toast = new();
    private PortraitKit _portraits;

    private ContentManager _content;
    private AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;
    private SpriteFont _titleFont;
    private Texture2D _icons;
    private List<string> _wrapped = new();
    private IReadOnlyList<ShownOption> _options = new ShownOption[0];
    private DialogueNode _shownNode;
    private float _shown;
    private int _selected;
    private float _clock;
    private bool _waiting;
    private string _painting;
    private string _lastPainting;
    private float _paintingAlpha;
    private string _travel;
    private CutsceneDirector _director;

    /// <summary>Whether the current line is showing (its cues done), whether its cues have started (they wait behind the dice), and whether the closing cues are playing.</summary>
    private bool _lineUp;
    private bool _staged;
    private bool _closing;

    /// <summary>Raised when the conversation ends and the screen closes, with where it sends the party ("map spawn"), or null.</summary>
    public event Action<string> Finished;

    /// <summary>Raised for everything the conversation does, as it happens.</summary>
    public event Action<DialogueEvent> Happened;

    /// <summary>Sets up a conversation to play against a game.</summary>
    /// <param name="script">The conversation.</param>
    /// <param name="game">The game it changes.</param>
    /// <param name="speaker">Looks up a speaker id: name, portrait sheet, and imported sprite (whose head is used instead), or null.</param>
    /// <param name="random">The RNG for dice.</param>
    /// <param name="stage">Where stage cues play: the map underneath, or null for none (creation screen scripts), where only fades, waits and sounds do anything.</param>
    public DialogueScreen(DialogueScript script, SaveData game, Func<string, (string Name, Texture2D Sheet, ImportedFigure Art)> speaker, Random random, ICutsceneStage stage = null)
    {
        _game = game;
        _speaker = speaker;
        _stage = stage;
        _runner = new DialogueRunner(script, game, random);

        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;
    }

    /// <summary>Loads the panel, fonts, icons, chapter card and paintings (with you two baked in if needed), and starts the first line's cues.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _director = new CutsceneDirector(_stage, _game, _audio, _runner.Script.Id);
        _director.Backdrop += ShowBackdrop;
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _portraits = new PortraitKit(_content);
        _paintings.LoadContent(_content);
        if (ShowsFigures()) BakeFigures();
        _board.LoadContent(_content, ScreenManager.GraphicsDevice);
        _chapterCard.LoadContent(_content);
        _toast.LoadContent(_content);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _titleFont = _content.Load<SpriteFont>("spectral-title");
        _icons = _content.Load<Texture2D>("dialogue-icons");

        Settle();
        _paintingAlpha = _painting is null ? 0f : 1f;
    }

    /// <summary>Unloads everything, including the board's pixel texture and the painting silhouettes.</summary>
    public override void Unload()
    {
        _board.Unload();
        _paintings.Unload();
        _content?.Unload();
    }

    /// <summary>Shows the rest of a line, continues, or picks an option, by key, number or mouse. While cues play, Escape or a click skips them.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_waiting) return;
        if (!_lineUp)
        {
            if (_skip.Occurred(input) || input.IsNewLeftClick) Skip();
            return;
        }

        bool typing = _shown < Length();
        bool pressed = _next.Occurred(input) || input.IsNewLeftClick && _options.Count == 0;

        if (typing)
        {
            if (pressed || input.IsNewLeftClick) _shown = Length();
            return;
        }

        if (_options.Count == 0)
        {
            if (pressed) Continue();
            return;
        }

        if (_up.Occurred(input)) Move(-1);
        if (_down.Occurred(input)) Move(1);

        for (int i = 0; i < Numbers.Length && i < _options.Count; i++)
        {
            if (!input.IsNewKeyPress(Numbers[i])) continue;
            Choose(i);
            return;
        }

        int hovered = OptionAt(input.MousePosition);
        if (hovered >= 0 && input.MouseMoved && hovered != _selected)
        {
            _selected = hovered;
            _audio.Play(Sfx.MenuMove);
        }
        if (input.IsNewLeftClick && hovered >= 0) Choose(hovered);
        else if (_next.Occurred(input)) Choose(_selected);
    }

    /// <summary>Plays the cues, types the line once they're done, runs a timed question's clock, fades the painting, and updates toasts.</summary>
    /// <param name="gameTime">Frame time.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has input focus.</param>
    /// <param name="coveredByOtherScreen">Whether a non-popup screen is on top.</param>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);

        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _paintings.Update(gameTime);
        _board.Update(gameTime);
        _toast.Update(gameTime);
        _portraits.Update(seconds);

        float target = _painting is null ? 0f : 1f;
        _paintingAlpha = MathHelper.Clamp(_paintingAlpha + Math.Sign(target - _paintingAlpha) * seconds / PaintingFade, 0f, 1f);
        if (_painting is not null) _lastPainting = _painting;

        _director.Update(seconds);
        CatchUp();
        if (_waiting || !_lineUp) return;
        _shown += LettersPerSecond[_audio.Settings.Typing] * seconds;

        DialogueNode node = _runner.Current;
        if (node.Seconds <= 0f || _options.Count == 0 || _shown < Length()) return;

        _clock += seconds;
        if (_clock < node.Seconds) return;

        _runner.TimeOut();
        Settle();
    }

    /// <summary>Draws the painting or veil, the board, the cue fade, then the card (or chapter card) or the panel with portrait, name, line and options, then toasts. Only the first three while cues play.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        DialogueNode node = _shownNode;
        if (node is null) return;
        bool card = IsCard(node);
        bool shown = _lineUp && !_waiting;

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        var screen = new Rectangle(0, 0, LegendQuestGame.ScreenWidth, LegendQuestGame.ScreenHeight);
        if (_lastPainting is not null && _paintingAlpha > 0f)
        {
            spriteBatch.Draw(ScreenManager.BlankTexture, screen, Palette.Plum * (alpha * _paintingAlpha));
            _paintings.Draw(spriteBatch, _lastPainting, alpha * _paintingAlpha);
        }
        spriteBatch.Draw(ScreenManager.BlankTexture, screen, (card && _painting is null ? CardVeil : Veil) * alpha);
        spriteBatch.End();

        if (node.Board)
        {
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
            _board.Draw(spriteBatch, alpha);
            spriteBatch.End();
        }

        // The cue fade covers all of that, and fades with the screen as it closes, not before.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        if (_director.Blackout > 0f)
            spriteBatch.Draw(ScreenManager.BlankTexture, screen, Color.Black * (_director.Blackout * (IsExiting ? alpha : 1f)));

        // While the dice are up, or while cues play, the panel would be empty, so it isn't drawn.
        Rectangle panel = PanelBounds(node);
        if (!card && shown)
        {
            _panel.Draw(spriteBatch, panel, alpha);
            DrawPortrait(spriteBatch, node, panel, alpha);
            DrawIcons(spriteBatch, node, panel, alpha);
            DrawClock(spriteBatch, node, panel, alpha);
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        if (_lineUp && node.Speaker == Speakers.Chapter) DrawChapter(spriteBatch, alpha);
        else if (_lineUp && card) DrawCard(spriteBatch, alpha);
        else if (shown) DrawWords(spriteBatch, node, panel, alpha);
        _toast.Draw(spriteBatch, alpha);
        spriteBatch.End();
    }

    /// <summary>For the proof run: same as Enter, which shows the rest of a line, continues, or picks the selected option. Does nothing while cues play, like Enter.</summary>
    internal void ProofAdvance()
    {
        if (_waiting || !_lineUp) return;
        if (_shown < Length()) _shown = Length();
        else if (_options.Count == 0) Continue();
        else Choose(_selected);
    }

    /// <summary>For the proof run: same as Escape while cues play, which jumps them to their end and shows the line.</summary>
    internal void ProofSkip()
    {
        if (!_waiting && !_lineUp) Skip();
    }

    /// <summary>For the proof run: whether it's waiting for an option to be picked, with the question fully typed.</summary>
    internal bool ProofAsking => !_waiting && _lineUp && _options.Count > 0 && _shown >= Length();

    /// <summary>For the proof run: the current line, so a screenshot can wait for the right one. Null while its cues play.</summary>
    internal DialogueNode ProofLine => _lineUp ? _runner.Current : null;

    /// <summary>For the proof run: finishes typing the line and nothing else, so a screenshot shows all of it.</summary>
    internal void ProofFinishLine()
    {
        if (_lineUp) _shown = Math.Max(_shown, Length());
    }

    /// <summary>For the proof run: picks an option by its index on the panel (from 0) once the line is typed.</summary>
    internal void ProofChoose(int index)
    {
        if (_waiting || !_lineUp) return;
        _shown = Length();
        if (index < _options.Count) Choose(index);
    }

    /// <summary>Continues past a line that isn't a question.</summary>
    private void Continue()
    {
        _audio.Play(Sfx.MenuMove);
        _runner.Continue();
        Settle();
    }

    /// <summary>Picks an option, if it's available.</summary>
    private void Choose(int index)
    {
        if (index < 0 || index >= _options.Count) return;
        if (!_options[index].Open)
        {
            _audio.Play(Sfx.MenuBack);
            return;
        }

        _audio.Play(Sfx.MenuConfirm);
        _runner.Choose(_options[index]);
        Settle();
    }

    /// <summary>Moves the selection between options, wrapping around.</summary>
    private void Move(int step)
    {
        _selected = (_selected + step + _options.Count) % _options.Count;
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Syncs with the runner: handles what it did, then starts its line's cues, or the closing cues if it's over.</summary>
    /// <remarks>A check shows the dice first, and the cues and line wait behind them. The line is said and its effects happen when it comes up after its cues.</remarks>
    private void Settle()
    {
        foreach (DialogueEvent happened in _runner.Drain()) Cue(happened);

        _lineUp = false;
        _staged = false;
        if (_runner.IsOver)
        {
            _painting = null;
            Finish();
            return;
        }

        _shownNode = _runner.Current;
        _options = new ShownOption[0];
        Stage();
    }

    /// <summary>Starts the line's cues unless the dice are up or they already started, and shows the line if there's nothing to wait for.</summary>
    private void Stage()
    {
        if (_waiting || _staged || _runner.IsOver) return;

        _staged = true;
        _director.Play(_runner.Current.Cues, Where(_runner.Current));
        CatchUp();
    }

    /// <summary>Once the cues are done: the line is said and shown with its painting, sound and options; or the screen closes after the closing cues.</summary>
    private void CatchUp()
    {
        if (_director.Playing) return;
        if (_closing)
        {
            Close();
            return;
        }
        if (!_staged || _lineUp) return;

        DialogueNode node = _runner.Current;
        _runner.Say();
        _stage?.Gesture(node.Speaker, node.Expression);
        foreach (DialogueEvent happened in _runner.Drain()) Cue(happened);

        _lineUp = true;
        _options = _runner.Options();
        _selected = FirstOpen();
        _shown = 0f;
        _clock = 0f;
        _wrapped = Text.Wrap(TextTokens.Fill(node.Line, _game), _font, IsCard(node) ? CardWidth : TextWidth);
        if (IsCard(node)) _shown = Length();
        _painting = node.Painting;
        if (node.Sound is Sfx sound) _audio.Play(sound);
    }

    /// <summary>Jumps the playing cues to their end, which shows the line.</summary>
    private void Skip()
    {
        _director.Skip();
        CatchUp();
    }

    /// <summary>After the last line: plays the closing cues, then closes the screen. Not while the dice are up; they call this when they close.</summary>
    private void Finish()
    {
        if (_waiting || _closing) return;

        _closing = true;
        _director.Play(_runner.Script.Closing, "the closing");
        CatchUp();
    }

    /// <summary>A backdrop cue: shows the line's painting now. Under a full fade it appears instantly, since there's nothing to see.</summary>
    private void ShowBackdrop()
    {
        _painting = _runner.Current?.Painting;
        if (_painting is not null) _lastPainting = _painting;
        if (_director.Blackout >= 1f) _paintingAlpha = _painting is null ? 0f : 1f;
    }

    /// <summary>A node's label for the log: its id, or its position in the script.</summary>
    private string Where(DialogueNode node)
    {
        if (node.Id is not null) return node.Id;
        int at = 0;
        while (_runner.Script.Nodes[at] != node) at++;
        return "line " + at;
    }

    /// <summary>Turns a runner event into a toast, a sound, or the dice, and passes it on.</summary>
    private void Cue(DialogueEvent happened)
    {
        switch (happened.Kind)
        {
            case DialogueEventKind.Check:
                _waiting = true;
                var dice = new DiceRollOverlay(happened.Check);
                dice.Closed += () =>
                {
                    _waiting = false;
                    if (_runner.IsOver) Finish();
                    else Stage();
                };
                ScreenManager.AddScreen(dice);
                break;

            case DialogueEventKind.Meter:
                if (happened.Amount == 0) break;
                MeterDefinition meter = Meters.Get(happened.Id);
                if (meter.Companion is null || !_game.InParty(meter.Companion)) break;
                bool approves = happened.Amount > 0;
                _toast.Show(_game.Member(meter.Companion).Name + (approves ? " approves" : " disapproves"));
                _audio.Play(approves ? Sfx.Approve : Sfx.Disapprove);
                break;

            case DialogueEventKind.Gold:
                _toast.Show(happened.Amount + " gold");
                _audio.Play(Sfx.Pickup);
                break;

            case DialogueEventKind.Item:
                if (happened.Amount == 0) break;
                _toast.Show("Received  ·  " + (KeyItems.Exists(happened.Id) ? KeyItems.Get(happened.Id).Name
                    : ItemCatalog.Get(happened.Id).Name + (happened.Amount > 1 ? " x" + happened.Amount : string.Empty)));
                _audio.Play(Sfx.Pickup);
                break;

            case DialogueEventKind.Recruited:
                _toast.Show(NameOf(happened.Id) + (happened.Amount switch
                {
                    1 => " joins the party",
                    0 => " will wait at " + ZoneCatalog.Get(ZoneCatalog.Camp).Name,
                    _ => " leaves the party",
                }));
                _audio.Play(Sfx.Waypoint);
                break;

            case DialogueEventKind.Experience:
                if (happened.Amount <= 0) break;
                _toast.Show("+" + happened.Amount + " XP");
                _audio.Play(Sfx.Pickup);
                break;

            case DialogueEventKind.LevelUp:
                _toast.Show(NameOf(happened.Id) + " reaches level " + happened.Amount);
                _audio.Play(Sfx.Approve);
                break;

            case DialogueEventKind.Travel:
                _travel = happened.Id;
                break;
        }
        Happened?.Invoke(happened);
    }

    /// <summary>Name for someone who just joined, went to camp or left: their own name if they're in the party, camp or away list, otherwise their origin's.</summary>
    private string NameOf(string id) =>
        (_game.Member(id) ?? _game.Camp.Find(waiting => waiting.Id == id) ?? _game.Away.Find(gone => gone.Id == id))?.Name ?? Origins.NameOf(id);

    /// <summary>Closes the screen and reports where the party goes, once the stage has released what the scene added.</summary>
    private void Close()
    {
        if (IsExiting) return;
        _director.End();
        ExitScreen();
        Finished?.Invoke(_travel);
    }

    /// <summary>Whether any line in this conversation shows a painting with you two in it.</summary>
    private bool ShowsFigures()
    {
        foreach (DialogueNode node in _runner.Script.Nodes)
            if (node.Painting is not null && Paintings.Get(node.Painting).Figures.Count > 0) return true;
        return false;
    }

    /// <summary>Bakes you and the Soul-Bound from the paperdoll and gives the sheets to the paintings for your silhouettes. The sheets are released after.</summary>
    private void BakeFigures()
    {
        PartyMember soulBound = _game.Member(Origins.SoulBound);
        if (soulBound is null) return;

        _paperdoll.LoadContent(_content);
        using Texture2D you = _paperdoll.Compose(ScreenManager.GraphicsDevice, _game.You.Look);
        using Texture2D them = _paperdoll.Compose(ScreenManager.GraphicsDevice, soulBound.Look);
        _paintings.SetFigures(you, them);
    }

    /// <summary>The first available option, or 0.</summary>
    private int FirstOpen()
    {
        for (int i = 0; i < _options.Count; i++)
            if (_options[i].Open) return i;
        return 0;
    }

    /// <summary>The panel rectangle: tall enough for the name, line and options, from the bottom of the screen up.</summary>
    /// <remarks>Without a painting there's always room for three rows of text, so it doesn't jump around between lines. Over a painting or the quest board it's only as tall as the line, so as much of the background shows as possible.</remarks>
    private Rectangle PanelBounds(DialogueNode node)
    {
        int rows = node.Painting is null && !node.Board ? Math.Max(3, _wrapped.Count) : Math.Max(1, _wrapped.Count);
        int options = _options.Count == 0 ? 0 : 12 + _options.Count * OptionRow;
        int height = Inset + 4 + LineTop(node) + rows * _font.LineSpacing + options + _detailFont.LineSpacing;
        int portrait = PortraitSize + Inset * 2;
        if (node.Speaker != Speakers.Narrator) height = Math.Max(height, portrait);
        return new Rectangle(PanelLeft, PanelBottom - height, PanelWidth, height);
    }

    /// <summary>
    /// Draws the speaker's portrait in its frame on the left of the panel: their pixel portrait at the
    /// line's expression, bobbing while text types (PortraitKit); for someone without one, their sprite's
    /// face pixelated the same way, or the bust from their sheet. Voices are tinted.
    /// </summary>
    private void DrawPortrait(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (node.Speaker == Speakers.Narrator) return;

        int size = PortraitSize;
        var face = new Rectangle(panel.Left + Inset, panel.Top + Inset, size, size);
        _panel.Draw(spriteBatch, new Rectangle(face.X - PortraitFrame, face.Y - PortraitFrame, size + PortraitFrame * 2, size + PortraitFrame * 2), alpha);
        string voice = Speakers.VoiceOf(node.Speaker);
        Color tint = voice is null ? Color.White : VoiceTint;
        if (_portraits.Draw(spriteBatch, voice ?? node.Speaker, node.Expression, face, _shown < Length(), tint * alpha)) return;

        (_, Texture2D sheet, ImportedFigure art) = _speaker(node.Speaker);
        // The player and the Soul-Bound: their portrait built from the new portrait parts, if they exist.
        if (PeopleArt.MemberOf(art) is PartyMember member && PlayerPortraits.For(member) is (Texture2D composed, string[] rows))
        {
            _portraits.Draw(spriteBatch, node.Speaker, composed, rows, node.Expression, face, _shown < Length(), tint * alpha);
            return;
        }
        if (art is not null) _portraits.Draw(spriteBatch, node.Speaker, art.PixelPortrait(PortraitKit.Grid), face, _shown < Length(), tint * alpha);
        else if (sheet is not null) spriteBatch.Draw(sheet, face, Bust, tint * alpha);
    }

    /// <summary>Draws the icon next to each option that has one: a die for a check, a heart for flirting, the voice icon for a voice, a lock for other requirements.</summary>
    private void DrawIcons(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (_shown < Length()) return;
        for (int i = 0; i < _options.Count; i++)
        {
            if (IconFor(_options[i]) is not Icon icon) continue;
            var at = new Rectangle(panel.Left + WordsLeft(node) + 34, OptionTop(panel, node) + i * OptionRow + (OptionRow - IconSize) / 2, IconSize, IconSize);
            var source = new Rectangle((int)icon * IconCell, 0, IconCell, IconCell);
            spriteBatch.Draw(_icons, at, source, Color.White * (_options[i].Open ? alpha : alpha * 0.5f));
        }
    }

    /// <summary>A timed question: the timer bar draining along the top of the panel.</summary>
    private void DrawClock(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (node.Seconds <= 0f || _options.Count == 0 || _shown < Length()) return;
        float left = MathHelper.Clamp(1f - _clock / node.Seconds, 0f, 1f);
        var bar = new Rectangle(panel.Left + Inset, panel.Top - ClockHeight - 6, (int)((panel.Width - Inset * 2) * left), ClockHeight);
        spriteBatch.Draw(ScreenManager.BlankTexture, bar, ClockColor * alpha);
    }

    /// <summary>Draws the speaker's name (none for a voice) and delivery, the line as far as it's typed, the options once it's done, and the hint.</summary>
    private void DrawWords(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        bool narrator = node.Speaker == Speakers.Narrator;
        float left = panel.Left + WordsLeft(node), top = panel.Top + Inset - 4f;

        if (!narrator)
        {
            float after = left;
            if (Speakers.VoiceOf(node.Speaker) is null)
            {
                string name = TextTokens.Fill(_speaker(node.Speaker).Name, _game).ToUpperInvariant();
                Text.Draw(spriteBatch, _detailFont, name, left, top, Palette.Torch * alpha, Palette.FormShadow * alpha);
                after += _detailFont.MeasureString(name).X + 18f;
            }
            if (node.Direction is not null)
                Text.Draw(spriteBatch, _detailFont, TextTokens.Fill(node.Direction, _game), after, top, Palette.Note * alpha, Palette.FormShadow * alpha);
        }

        int letters = (int)_shown;
        float y = panel.Top + LineTop(node);
        Color words = narrator ? Palette.Narration : Palette.Bone;
        foreach (string row in _wrapped)
        {
            string part = letters >= row.Length ? row : row[..Math.Max(0, letters)];
            Text.Draw(spriteBatch, _font, part, left, y, words * alpha, Palette.FormShadow * alpha);
            letters -= row.Length + 1;
            y += _font.LineSpacing;
        }

        bool typed = _shown >= Length();
        if (typed)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                ShownOption option = _options[i];
                float rowY = OptionTop(panel, node) + i * OptionRow + (OptionRow - _detailFont.LineSpacing) / 2f;
                Color colour = !option.Open ? Palette.Note : i == _selected ? Palette.Torch : Palette.Bone;
                string text = (i + 1) + ".";
                Text.Draw(spriteBatch, _detailFont, text, panel.Left + WordsLeft(node), rowY, colour * alpha, Palette.FormShadow * alpha);
                string said = TextTokens.Fill(option.Option.Text, _game);
                if (!option.Open) said += "   [" + option.Reason + "]";
                else if (option.Option.Check is DialogueCheck check) said = "[" + check.Label + " DC " + check.Dc + "]  " + said;
                Text.Draw(spriteBatch, _detailFont, said, panel.Left + WordsLeft(node) + OptionIndent, rowY, colour * alpha, Palette.FormShadow * alpha);
            }
        }

        string hint = !typed ? string.Empty : _options.Count > 0 ? ChooseHint : NextIsLast() ? LastHint : NextHint;
        Text.Draw(spriteBatch, _detailFont, hint, panel.Right - Inset, panel.Bottom - Inset - _detailFont.LineSpacing + 6f,
            Palette.Note * alpha, Palette.FormShadow * alpha, rightAligned: true);
    }

    /// <summary>Draws a card: the line big in the middle of the screen.</summary>
    private void DrawCard(SpriteBatch spriteBatch, float alpha)
    {
        string text = TextTokens.Fill(_shownNode.Line, _game);
        if (text.Length <= ShortCard)
        {
            float y = (LegendQuestGame.ScreenHeight - _titleFont.LineSpacing) / 2f;
            Text.DrawCentered(spriteBatch, _titleFont, text, y, Palette.Bone * alpha, Palette.Shadow * alpha);
        }
        else
        {
            float y = (LegendQuestGame.ScreenHeight - _wrapped.Count * _font.LineSpacing) / 2f;
            foreach (string row in _wrapped)
            {
                Text.DrawCentered(spriteBatch, _font, row, y, Palette.Bone * alpha, Palette.Shadow * alpha);
                y += _font.LineSpacing;
            }
        }
        DrawCardHint(spriteBatch, alpha);
    }

    /// <summary>Draws a chapter card: the act over the chapter name, on its smudge in the middle of the screen.</summary>
    private void DrawChapter(SpriteBatch spriteBatch, float alpha)
    {
        _chapterCard.Draw(spriteBatch, TextTokens.Fill(_shownNode.Line, _game), _game.Meter(Meters.Act), alpha);
        DrawCardHint(spriteBatch, alpha);
    }

    /// <summary>Draws the hint under a card at the bottom of the screen: the key to continue, or that it's the end.</summary>
    private void DrawCardHint(SpriteBatch spriteBatch, float alpha) =>
        Text.DrawCentered(spriteBatch, _detailFont, NextIsLast() ? LastHint : NextHint, LegendQuestGame.ScreenHeight - CardHintRise,
            Palette.Note * alpha, Palette.Shadow * alpha);

    /// <summary>Whether a line shows as a card (big in the middle, no panel): a card or a chapter card.</summary>
    private static bool IsCard(DialogueNode node) => node.Speaker is Speakers.Card or Speakers.Chapter;

    /// <summary>Y offset of the line in the panel: below the speaker's name, or at the top for the narrator over a painting, who has no name.</summary>
    private int LineTop(DialogueNode node)
    {
        bool named = node.Speaker != Speakers.Narrator || node.Painting is null;
        return Inset - 4 + (named ? _detailFont.LineSpacing + 8 : 0);
    }

    /// <summary>X offset of the text and options in the panel: past the portrait, or near the edge for the narrator, who has none.</summary>
    private static int WordsLeft(DialogueNode node) => node.Speaker == Speakers.Narrator ? Inset * 2 : TextLeft;

    /// <summary>Y where the options start on the panel: below the line.</summary>
    private int OptionTop(Rectangle panel, DialogueNode node) =>
        panel.Top + LineTop(node) + Math.Max(1, _wrapped.Count) * _font.LineSpacing + 12;

    /// <summary>The option under the mouse, or -1.</summary>
    private int OptionAt(Point mouse)
    {
        if (_shownNode is null || _options.Count == 0) return -1;
        Rectangle panel = PanelBounds(_shownNode);
        int top = OptionTop(panel, _shownNode);
        for (int i = 0; i < _options.Count; i++)
            if (new Rectangle(panel.Left + WordsLeft(_shownNode), top + i * OptionRow, TextWidth, OptionRow).Contains(mouse)) return i;
        return -1;
    }

    /// <summary>An option's icon, or null for none.</summary>
    private static Icon? IconFor(ShownOption shown)
    {
        DialogueOption option = shown.Option;
        if (option.Check is not null) return Icon.Die;
        if (option.Flirt) return Icon.Heart;
        foreach (DialogueCondition condition in option.Conditions)
        {
            if (condition.Kind != ConditionKind.Voice) continue;
            return Enum.Parse<Voice>(condition.Id) switch
            {
                Voice.Honorable => Icon.Honorable,
                Voice.Pragmatic => Icon.Pragmatic,
                _ => Icon.Witty,
            };
        }
        return option.Conditions.Count > 0 ? Icon.Lock : null;
    }

    /// <summary>Whether continuing from this line ends the conversation, so the hint can say DONE.</summary>
    private bool NextIsLast()
    {
        DialogueNode node = _runner.Current;
        if (node is null) return true;
        if (node.Next == DialogueScript.End) return true;
        return node.Next is null && _runner.Script.Nodes[^1] == node;
    }

    /// <summary>The line's total letter count, including wrap breaks.</summary>
    private int Length()
    {
        int length = -1;
        foreach (string row in _wrapped) length += row.Length + 1;
        return Math.Max(0, length);
    }
}
