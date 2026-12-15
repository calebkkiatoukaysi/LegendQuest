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
/// Conversation popup: the scene dims, the speaker's portrait shows on the panel with their name on a
/// plate over its top edge, the line types out, and a question's options are numbered under it.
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
/// painting and under the panel, in plum like every fade.
/// <para>
/// The answer the keys are on has a lit row and a gold chevron; the one under the mouse has a
/// fainter row, and a click picks it. An answer with a skill check shows the check in a chip at the
/// end of its row, and a locked one shows what it needs the same way. A timed question has a bar
/// draining over the answers. The keys to go on or choose are key caps in the panel's corner.
/// </para>
/// </remarks>
public class DialogueScreen : GameScreen
{
    private static readonly KeyHint[] NextHints = { new("NEXT", "ENTER", KeyCaps.Click) };
    private static readonly KeyHint[] LastHints = { new("DONE", "ENTER", KeyCaps.Click) };

    /// <summary>The hint under a question, by how many answers it has.</summary>
    private static readonly KeyHint[][] ChooseHints =
    {
        new KeyHint[] { new("CHOOSE", "1", KeyCaps.Click) }, new KeyHint[] { new("CHOOSE", "1-2", KeyCaps.Click) },
        new KeyHint[] { new("CHOOSE", "1-3", KeyCaps.Click) }, new KeyHint[] { new("CHOOSE", "1-4", KeyCaps.Click) },
    };

    /// <summary>Panel position: across the bottom, as tall as its contents. The inset is the panel's own, so the portrait's frame sits snug in its border.</summary>
    private const int PanelWidth = Ui.WideWidth;
    private const int PanelLeft = (LegendQuestGame.ScreenWidth - PanelWidth) / 2;
    private const int PanelBottom = LegendQuestGame.ScreenHeight - Ui.Margin;
    private const int Inset = 30;

    /// <summary>The portrait well: a 96 art pixel pixel portrait at 3x (docs/pixel-art-brief.md §1), and its frame.</summary>
    private const int PortraitSize = PortraitKit.Grid * 3;
    private const int PortraitFrame = 14;

    /// <summary>Where the text starts (past the portrait) and its wrap width.</summary>
    private const int TextLeft = Inset + PortraitSize + PortraitFrame + 26;
    private const int TextWidth = PanelWidth - TextLeft - Inset;

    /// <summary>Option row layout: height, how far the row's fill reaches left of the text column, and from the column's left the number, the icon and the answer.</summary>
    private const int OptionRow = 40;
    private const int RowReach = 12;
    private const int NumberIndent = 30;
    private const int IconIndent = 56;
    private const int OptionIndent = 90;
    private const int IconSize = 24;

    /// <summary>Gap above the answers, and the extra a timed question's bar takes there.</summary>
    private const int OptionsGap = Ui.Small;
    private const int ClockRoom = Ui.Small;

    /// <summary>The name plate over the panel's top edge: its height, how far its left end sits left of the text column, and the gap between the name and the delivery.</summary>
    private const int PlateHeight = FormPanel.PlateLeast;
    private const int PlateReach = 14;
    private const int PlatePadding = FormPanel.PlateEdge + Ui.Small;

    /// <summary>The chevron beside the answer the keys are on: the east one in indicators.png. Cell size, its row, and draw scale.</summary>
    private const int ChevronCell = 18;
    private const int ChevronRow = 2;
    private const float ChevronScale = 2f;

    /// <summary>The face crop on a sheet: head and shoulders of the down-facing frame.</summary>
    private static readonly Rectangle Bust = new(4, 4, 24, 24);

    /// <summary>Option icons in dialogue-icons.png: 12 art pixels square, in this order.</summary>
    private const int IconCell = 12;
    private enum Icon { Die, Heart, Lock, Honorable, Pragmatic, Witty }

    /// <summary>How much the scene dims behind the panel, and behind a card.</summary>
    private static readonly Color Veil = Palette.Veil * Ui.Veil;
    private static readonly Color CardVeil = Palette.Veil * Ui.FullVeil;

    /// <summary>Card text: short ones use the title font, long ones wrap in the UI font.</summary>
    private const int ShortCard = 26;
    private const int CardWidth = 1100;


    /// <summary>Tint for a voice's portrait: the force violet from combat, at 70%, so they read as heard but not present.</summary>
    private static readonly Color VoiceTint = new Color(178, 142, 255) * 0.7f;

    /// <summary>The timer bar for a timed question: its height, and the share of the time left at which it turns from gold to ember.</summary>
    private const int ClockHeight = 6;
    private const float ClockLow = 0.25f;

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
    private readonly HintBar _hintBar = new();
    private readonly Chip _chip = new();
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
    private Texture2D _chevrons;
    private List<string> _wrapped = new();
    private IReadOnlyList<ShownOption> _options = new ShownOption[0];
    private DialogueNode _shownNode;
    private float _shown;
    private int _selected;

    /// <summary>The answer the mouse is over, or -1. It's lit fainter than the one the keys are on.</summary>
    private int _hovered = -1;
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
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;
    }

    /// <summary>Loads the panel, fonts, icons, chapter card and the paintings its lines show (with you two baked in if needed), and starts the first line's cues.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<AudioManager>();
        _director = new CutsceneDirector(_stage, _game, _audio, _runner.Script.Id);
        _director.Backdrop += ShowBackdrop;
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _hintBar.LoadContent(_content);
        _chip.LoadContent(_content, ScreenManager.BlankTexture);
        _portraits = new PortraitKit(_content);
        _paintings.LoadContent(_content, PaintingsShown());
        if (ShowsFigures()) BakeFigures();
        _board.LoadContent(_content, ScreenManager.GraphicsDevice);
        _chapterCard.LoadContent(_content);
        _toast.LoadContent(_content);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _titleFont = _content.Load<SpriteFont>("spectral-title");
        _icons = _content.Load<Texture2D>("dialogue-icons");
        _chevrons = _content.Load<Texture2D>("indicators");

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

        // The mouse lights the answer it's over without moving the keys' selection; a click picks it.
        int hovered = OptionAt(input.MousePosition);
        if (hovered >= 0 && hovered != _hovered) _audio.Play(Sfx.MenuMove);
        _hovered = hovered;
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
        KeyHint[] hints = Hints();
        Vector2 cardHints = new(LegendQuestGame.ScreenWidth / 2f, LegendQuestGame.ScreenHeight - Ui.Padding - HintBar.Height);

        if (node.Board)
        {
            // The board ends above the name tag, or the panel if there's no tag.
            Rectangle under = PanelBounds(node), tag = PlateBounds(node, under);
            _board.Draw(spriteBatch, alpha, tag.IsEmpty ? under.Top : tag.Top);
        }

        // The cue fade covers all of that, and fades with the screen as it closes, not before.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        if (_director.Blackout > 0f)
            spriteBatch.Draw(ScreenManager.BlankTexture, screen, Palette.Fade * (_director.Blackout * (IsExiting ? alpha : 1f)));
        spriteBatch.End();

        // While the dice are up, or while cues play, the panel would be empty, so it isn't drawn.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: Rise);
        Rectangle panel = PanelBounds(node);
        if (!card && shown)
        {
            _panel.Draw(spriteBatch, panel, alpha);
            DrawPortrait(spriteBatch, node, panel, alpha);
            DrawNamePlate(spriteBatch, node, panel, alpha);
            DrawOptionPlates(spriteBatch, node, panel, alpha);
            DrawClock(spriteBatch, node, panel, alpha);
            if (hints is not null) _hintBar.DrawCaps(spriteBatch, hints, HintsAt(panel), alpha, align: 1f);
        }
        else if (_lineUp && card && hints is not null)
        {
            _hintBar.DrawCaps(spriteBatch, hints, cardHints, alpha);
        }
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: Rise);
        if (_lineUp && node.Speaker == Speakers.Chapter) DrawChapter(spriteBatch, alpha);
        else if (_lineUp && card) DrawCard(spriteBatch, alpha);
        else if (shown) DrawWords(spriteBatch, node, panel, alpha);
        if (_lineUp && card && hints is not null) _hintBar.DrawWords(spriteBatch, hints, cardHints, alpha);
        else if (!card && shown && hints is not null) _hintBar.DrawWords(spriteBatch, hints, HintsAt(panel), alpha, align: 1f);
        spriteBatch.End();

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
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
        _hovered = -1;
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

    /// <summary>The paintings this conversation's lines show.</summary>
    private IEnumerable<string> PaintingsShown()
    {
        foreach (DialogueNode node in _runner.Script.Nodes)
            if (node.Painting is not null) yield return node.Painting;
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
    /// <remarks>Without a painting there's always room for three rows of text (or the line and its answers, if that's more), so it doesn't jump around between lines. Over a painting or the quest board it's only as tall as the line, so as much of the background shows as possible.</remarks>
    private Rectangle PanelBounds(DialogueNode node)
    {
        // The answers count toward the three rows, so a short question isn't left with a blank band under them.
        int options = _options.Count == 0 ? 0 : OptionsGap + (Timed(node) ? ClockRoom : 0) + _options.Count * OptionRow;
        int words = Math.Max(1, _wrapped.Count) * _font.LineSpacing + options;
        if (node.Painting is null && !node.Board) words = Math.Max(words, 3 * _font.LineSpacing);
        int height = LineTop(node) + words + Ui.Tight + HintBar.Height + Inset;
        int portrait = PortraitSize + Inset * 2;
        if (node.Speaker != Speakers.Narrator) height = Math.Max(height, portrait);
        return new Rectangle(PanelLeft, PanelBottom - height, PanelWidth, height);
    }

    /// <summary>Whether a line is a timed question.</summary>
    private bool Timed(DialogueNode node) => node.Seconds > 0f && _options.Count > 0;

    /// <summary>The hints for the line as it stands: none while it types, how to choose under a question, otherwise how to go on.</summary>
    private KeyHint[] Hints()
    {
        if (_shown < Length()) return null;
        if (_options.Count > 0) return ChooseHints[Math.Min(_options.Count, ChooseHints.Length) - 1];
        return NextIsLast() ? LastHints : NextHints;
    }

    /// <summary>Where the hint bar ends on the panel: its bottom right corner, inside the inset.</summary>
    private static Vector2 HintsAt(Rectangle panel) => new(panel.Right - Inset, panel.Bottom - Inset - HintBar.Height);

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

    /// <summary>The speaker's name (none for a voice) and how the line is delivered, as the name plate shows them. Both empty for the narrator.</summary>
    private (string Name, string Delivery) PlateWords(DialogueNode node)
    {
        if (node.Speaker == Speakers.Narrator) return (string.Empty, string.Empty);
        string name = Speakers.VoiceOf(node.Speaker) is null ? TextTokens.Fill(_speaker(node.Speaker).Name, _game).ToUpperInvariant() : string.Empty;
        string delivery = node.Direction is null ? string.Empty : TextTokens.Fill(node.Direction, _game);
        return (name, delivery);
    }

    /// <summary>The name plate's area: over the panel's top edge, starting just left of the text, as wide as its words. Empty if there's nothing to say on it.</summary>
    private Rectangle PlateBounds(DialogueNode node, Rectangle panel)
    {
        (string name, string delivery) = PlateWords(node);
        if (name.Length == 0 && delivery.Length == 0) return Rectangle.Empty;

        float words = _detailFont.MeasureString(name).X + _detailFont.MeasureString(delivery).X + (name.Length > 0 && delivery.Length > 0 ? Ui.Gap : 0);
        return new Rectangle(panel.Left + WordsLeft(node) - PlateReach, panel.Top - PlateHeight / 2, (int)MathF.Ceiling(words) + PlatePadding * 2, PlateHeight);
    }

    /// <summary>Draws the plate the speaker's name sits on.</summary>
    private void DrawNamePlate(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        Rectangle plate = PlateBounds(node, panel);
        if (!plate.IsEmpty) _panel.DrawPlate(spriteBatch, plate, alpha);
    }

    /// <summary>An answer's row on the panel: from just left of the text column to the panel's inset.</summary>
    private Rectangle OptionBounds(Rectangle panel, DialogueNode node, int index) =>
        new(panel.Left + WordsLeft(node) - RowReach, OptionTop(panel, node) + index * OptionRow, panel.Right - Inset - (panel.Left + WordsLeft(node) - RowReach), OptionRow - 2);

    /// <summary>The words in an answer's chip, or null if it has none: its check and DC, or what it needs if it's locked.</summary>
    private static string ChipWords(ShownOption option)
    {
        if (!option.Open) return option.Reason;
        return option.Option.Check is DialogueCheck check ? check.Label.ToUpperInvariant() + "  DC " + check.Dc : null;
    }

    /// <summary>Where an answer's chip goes: at the right end of its row.</summary>
    private Vector2 ChipAt(Rectangle row, string words) =>
        new(row.Right - Ui.Tight - _chip.Measure(words, icon: true), row.Top + (row.Height - Chip.Height) / 2);

    /// <summary>
    /// Draws what sits under the answers' words: the lit row and chevron for the one the keys are on, a
    /// fainter row for the one under the mouse, each answer's icon (a heart for flirting, the voice's
    /// icon for a voice), and its chip (a die for a check, a lock for something it needs).
    /// </summary>
    private void DrawOptionPlates(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (_shown < Length()) return;
        for (int i = 0; i < _options.Count; i++)
        {
            ShownOption option = _options[i];
            Rectangle row = OptionBounds(panel, node, i);
            bool picked = i == _selected, hovered = i == _hovered;
            if (picked || hovered) _panel.DrawRow(spriteBatch, row, picked, hovered, alpha);
            if (picked)
            {
                var chevron = new Rectangle(0, ChevronRow * ChevronCell, ChevronCell, ChevronCell);
                var at = new Vector2(row.Left + Ui.Marker + 2, row.Center.Y - ChevronCell * ChevronScale / 2f);
                spriteBatch.Draw(_chevrons, at, chevron, Color.White * alpha, 0f, Vector2.Zero, ChevronScale, SpriteEffects.None, 0f);
            }

            float dim = option.Open ? alpha : alpha * 0.5f;
            Icon? icon = IconFor(option);
            if (icon is Icon inline && inline is not (Icon.Die or Icon.Lock))
            {
                var well = new Rectangle(panel.Left + WordsLeft(node) + IconIndent, row.Center.Y - IconSize / 2, IconSize, IconSize);
                spriteBatch.Draw(_icons, well, new Rectangle((int)inline * IconCell, 0, IconCell, IconCell), Color.White * dim);
            }

            if (ChipWords(option) is not string words) continue;
            Icon mark = option.Open ? Icon.Die : Icon.Lock;
            _chip.DrawPlate(spriteBatch, ChipAt(row, words), words, option.Open ? Palette.Trim : Palette.Note * 0.6f, alpha,
                _icons, new Rectangle((int)mark * IconCell, 0, IconCell, IconCell));
        }
    }

    /// <summary>A timed question: the timer bar draining in its track above the answers, gold until the last of the time, then ember.</summary>
    private void DrawClock(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (!Timed(node) || _shown < Length()) return;
        float left = MathHelper.Clamp(1f - _clock / node.Seconds, 0f, 1f);
        Rectangle first = OptionBounds(panel, node, 0);
        var track = new Rectangle(first.Left, first.Top - ClockRoom, first.Width, ClockHeight);
        spriteBatch.Draw(ScreenManager.BlankTexture, track, Palette.Well * alpha);
        spriteBatch.Draw(ScreenManager.BlankTexture, new Rectangle(track.X, track.Y, (int)(track.Width * left), track.Height),
            (left > ClockLow ? Palette.Torch : Palette.Ember) * alpha);
    }

    /// <summary>Draws the speaker's name (none for a voice) and delivery on the plate, the line as far as it's typed, and the answers with their chips once it's done.</summary>
    private void DrawWords(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        bool narrator = node.Speaker == Speakers.Narrator;
        float left = panel.Left + WordsLeft(node);

        Rectangle plate = PlateBounds(node, panel);
        if (!plate.IsEmpty)
        {
            (string name, string delivery) = PlateWords(node);
            float x = plate.Left + PlatePadding, y = Text.CentredOn(_detailFont, plate.Center.Y);
            Text.Draw(spriteBatch, _detailFont, name, x, y, Palette.Torch * alpha, Palette.FormShadow * alpha);
            if (name.Length > 0) x += _detailFont.MeasureString(name).X + Ui.Gap;
            Text.Draw(spriteBatch, _detailFont, delivery, x, y, Palette.Note * alpha, Palette.FormShadow * alpha);
        }

        int letters = (int)_shown;
        float lineY = panel.Top + LineTop(node);
        Color words = narrator ? Palette.Narration : Palette.Bone;
        foreach (string row in _wrapped)
        {
            string part = letters >= row.Length ? row : row[..Math.Max(0, letters)];
            Text.Draw(spriteBatch, _font, part, left, lineY, words * alpha, Palette.FormShadow * alpha);
            letters -= row.Length + 1;
            lineY += _font.LineSpacing;
        }

        if (_shown < Length()) return;
        for (int i = 0; i < _options.Count; i++)
        {
            ShownOption option = _options[i];
            Rectangle row = OptionBounds(panel, node, i);
            float rowY = Text.CentredOn(_detailFont, row.Center.Y);
            bool picked = i == _selected;
            Color colour = !option.Open ? Palette.Note : picked ? Palette.Heading : Palette.Bone;
            Text.Draw(spriteBatch, _detailFont, (i + 1).ToString(), left + NumberIndent, rowY,
                (!option.Open ? Palette.Note : picked ? Palette.Torch : Palette.Note) * alpha, Palette.FormShadow * alpha);

            // The answer keeps clear of its chip, shrinking a little if it has to.
            float end = row.Right - Ui.Small;
            if (ChipWords(option) is string chip)
            {
                Vector2 at = ChipAt(row, chip);
                _chip.DrawWords(spriteBatch, at, chip, option.Open ? Palette.Torch : Palette.Note, alpha, icon: true);
                end = at.X - Ui.Small;
            }
            Text.Draw(spriteBatch, _detailFont, TextTokens.Fill(option.Option.Text, _game), left + OptionIndent, rowY, colour * alpha, Palette.FormShadow * alpha,
                width: end - (left + OptionIndent));
        }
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
    }

    /// <summary>Draws a chapter card: the act over the chapter name, on its smudge in the middle of the screen.</summary>
    private void DrawChapter(SpriteBatch spriteBatch, float alpha) =>
        _chapterCard.Draw(spriteBatch, TextTokens.Fill(_shownNode.Line, _game), _game.Meter(Meters.Act), alpha);

    /// <summary>Whether a line shows as a card (big in the middle, no panel): a card or a chapter card.</summary>
    private static bool IsCard(DialogueNode node) => node.Speaker is Speakers.Card or Speakers.Chapter;

    /// <summary>Y offset of the line in the panel: clear of the name plate's lower half, or right at the top for the narrator over a painting, where the panel is kept small.</summary>
    private static int LineTop(DialogueNode node)
    {
        bool named = node.Speaker != Speakers.Narrator || node.Painting is null;
        return Inset - 4 + (named ? Ui.Tight : 0);
    }

    /// <summary>X offset of the text and options in the panel: past the portrait, or near the edge for the narrator, who has none.</summary>
    private static int WordsLeft(DialogueNode node) => node.Speaker == Speakers.Narrator ? Inset * 2 : TextLeft;

    /// <summary>Y where the options start on the panel: below the line, and below the timer bar if the question has one.</summary>
    private int OptionTop(Rectangle panel, DialogueNode node) =>
        panel.Top + LineTop(node) + Math.Max(1, _wrapped.Count) * _font.LineSpacing + OptionsGap + (Timed(node) ? ClockRoom : 0);

    /// <summary>The option under the mouse, or -1.</summary>
    private int OptionAt(Point mouse)
    {
        if (_shownNode is null || _options.Count == 0) return -1;
        Rectangle panel = PanelBounds(_shownNode);
        for (int i = 0; i < _options.Count; i++)
            if (OptionBounds(panel, _shownNode, i).Contains(mouse)) return i;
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
