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
/// Popup. A conversation: the scene dims, whoever's speaking has their face and name on the panel,
/// the line types out, and a question's options are numbered under it.
/// </summary>
/// <remarks>
/// It only shows what DialogueRunner says; the runner has the rules. A check opens the dice over it
/// and the next line waits till they're put away. A painting can sit behind a line, with the panel
/// kept as small as the words let it so the painting shows, a card line is big in the middle of
/// the screen, and a chapter's line is its card, the same one the ship coming in ends on. If a
/// painting has the two of you in it, you and the Soul-Bound are baked when it opens and handed to
/// the painting. A voice is heard and not seen: whoever it is has their face on the panel, tinted
/// violet and faded, and no name over the line. Approval, gold, items, whoever joins, whoever goes
/// to wait at camp and whoever goes away come up as toasts, and everything the runner did goes out
/// through Happened as it happens, so the map under it can catch up (someone leaving, someone
/// joining). Nothing under it moves while it's up, unless a line's stage cues move it: a
/// CutsceneDirector plays each line's cues on the stage under it (the map) before the line shows,
/// and the script's closing cues once the last line's put away. While they play the panel's down,
/// and Escape or a click skips them. The fade they bring is drawn here, over the painting and under
/// the panel.
/// </remarks>
public class DialogueScreen : GameScreen
{
    private const string NextHint = "ENTER  ·  NEXT";
    private const string LastHint = "ENTER  ·  DONE";
    private const string ChooseHint = "1-4 OR CLICK  ·  CHOOSE";

    /// <summary>Where the panel goes: across the bottom, as tall as what's on it.</summary>
    private const int PanelLeft = 170;
    private const int PanelWidth = 1260;
    private const int PanelBottom = 870;
    private const int Inset = 30;

    /// <summary>The face's well: a pixel portrait's 96 art pixels three times over (docs/pixel-art-brief.md §1), and the frame round it.</summary>
    private const int PortraitSize = PortraitKit.Grid * 3;
    private const int PortraitFrame = 14;

    /// <summary>Where the words start, past the face, and how wide they wrap.</summary>
    private const int TextLeft = Inset + PortraitSize + PortraitFrame + 26;
    private const int TextWidth = PanelWidth - TextLeft - Inset;

    /// <summary>An option's row: how tall, how far its words start past the number and the icon, and the icon's size on screen.</summary>
    private const int OptionRow = 36;
    private const int OptionIndent = 70;
    private const int IconSize = 24;

    /// <summary>The face on a sheet: the head and shoulders of the frame facing down.</summary>
    private static readonly Rectangle Bust = new(4, 4, 24, 24);

    /// <summary>The icons beside options, in dialogue-icons.png: 12 art pixels square, in this order.</summary>
    private const int IconCell = 12;
    private enum Icon { Die, Heart, Lock, Honorable, Pragmatic, Witty }

    /// <summary>How dark the scene goes behind the panel, and behind a card.</summary>
    private static readonly Color Veil = new Color(44, 30, 82) * 0.3f;
    private static readonly Color CardVeil = new Color(36, 24, 70) * 0.84f;

    /// <summary>A card's words: the short ones are drawn in the title's face, the long ones wrap in the UI face.</summary>
    private const int ShortCard = 26;
    private const int CardWidth = 1100;

    /// <summary>How far up from the bottom of the screen the hint under a card goes.</summary>
    private const float CardHintRise = 60f;

    /// <summary>What a voice's face is drawn with: the violet of force in a fight, at 70%, so it's someone heard and not there.</summary>
    private static readonly Color VoiceTint = new Color(178, 142, 255) * 0.7f;

    /// <summary>The bar a question on a clock drains, and its colour.</summary>
    private const int ClockHeight = 6;
    private static readonly Color ClockColor = new(222, 182, 98);

    /// <summary>How long a painting takes to fade in or out behind the lines.</summary>
    private const float PaintingFade = 0.6f;

    /// <summary>Letters a second at each text speed. Instant shows the whole line.</summary>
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

    /// <summary>Whether the line the runner's on is up, its cues done; whether its cues have started (they wait behind the dice); and whether the closing cues are playing.</summary>
    private bool _lineUp;
    private bool _staged;
    private bool _closing;

    /// <summary>Raised once the conversation's over, as the screen goes, with where it sends the party ("map spawn"), or null.</summary>
    public event Action<string> Finished;

    /// <summary>Raised for everything the conversation does, as it does it.</summary>
    public event Action<DialogueEvent> Happened;

    /// <summary>Gets a conversation ready to play against a game.</summary>
    /// <param name="script">What gets said.</param>
    /// <param name="game">The game it changes.</param>
    /// <param name="speaker">Who a speaker id is: their name, the sheet their face comes off, and the imported picture whose head is their face instead, or null.</param>
    /// <param name="random">Where the dice come from.</param>
    /// <param name="stage">Where its stage cues play: the map it's over, or null for none (the creation screen's), where only the fades, the waits and the sounds do anything.</param>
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

    /// <summary>Loads the panel, the fonts, the icons, the chapter's card and the paintings (with the two of you, if you're in one), and starts the first line's cues.</summary>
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

    /// <summary>Unloads everything, the board's pixel and the painting's silhouettes.</summary>
    public override void Unload()
    {
        _board.Unload();
        _paintings.Unload();
        _content?.Unload();
    }

    /// <summary>Shows the rest of a line, goes on, or picks an option: by key, by number, or by the mouse. While the cues play, Escape or a click skips them.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="input">The input this frame.</param>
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

    /// <summary>Plays the cues, types the line out once they're done, runs a question's clock, fades the painting, and runs the toasts.</summary>
    /// <param name="gameTime">The frame's timing.</param>
    /// <param name="otherScreenHasFocus">Whether a screen above has the input.</param>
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

    /// <summary>Draws the painting or the veil, the board, the cues' fade, then the card (or the chapter's card) or the panel with the face, the name, the line and the options, then the toasts. Only the first three while the cues play.</summary>
    /// <param name="gameTime">The frame's timing.</param>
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

        // The cues' fade covers all of that, and goes with the screen as it closes, not before.
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        if (_director.Blackout > 0f)
            spriteBatch.Draw(ScreenManager.BlankTexture, screen, Color.Black * (_director.Blackout * (IsExiting ? alpha : 1f)));

        // While the dice are up the panel waits behind them with nothing on it, so it isn't drawn at
        // all, and nor is it while the cues play.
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

    /// <summary>For the proof run: the same as pressing Enter, which shows the rest of a line, goes on, or picks the option that's selected. Like Enter, it does nothing while the cues play.</summary>
    internal void ProofAdvance()
    {
        if (_waiting || !_lineUp) return;
        if (_shown < Length()) _shown = Length();
        else if (_options.Count == 0) Continue();
        else Choose(_selected);
    }

    /// <summary>For the proof run: the same as Escape while the cues play, which puts them at their end and brings the line up.</summary>
    internal void ProofSkip()
    {
        if (!_waiting && !_lineUp) Skip();
    }

    /// <summary>For the proof run: whether it's waiting on an option to be picked, with the question typed out.</summary>
    internal bool ProofAsking => !_waiting && _lineUp && _options.Count > 0 && _shown >= Length();

    /// <summary>For the proof run: the line that's up, so a shot can wait for the right one, or null while its cues play.</summary>
    internal DialogueNode ProofLine => _lineUp ? _runner.Current : null;

    /// <summary>For the proof run: finishes typing the line, and nothing else, so a shot shows all of it.</summary>
    internal void ProofFinishLine()
    {
        if (_lineUp) _shown = Math.Max(_shown, Length());
    }

    /// <summary>For the proof run: picks an option by its place on the panel, from 0, once the line's typed.</summary>
    internal void ProofChoose(int index)
    {
        if (_waiting || !_lineUp) return;
        _shown = Length();
        if (index < _options.Count) Choose(index);
    }

    /// <summary>Goes on past a line that isn't a question.</summary>
    private void Continue()
    {
        _audio.Play(Sfx.MenuMove);
        _runner.Continue();
        Settle();
    }

    /// <summary>Picks an option, if it's open.</summary>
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

    /// <summary>Moves the selection between the options, wrapping round.</summary>
    private void Move(int step)
    {
        _selected = (_selected + step + _options.Count) % _options.Count;
        _audio.Play(Sfx.MenuMove);
    }

    /// <summary>Catches up with the runner: plays out what it did, then starts its line's cues, or the closing's if it's over.</summary>
    /// <remarks>A check puts the dice up first, and the cues and the line wait behind them. The line's said, and what it does happens, as it comes up after its cues.</remarks>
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

    /// <summary>Starts the line's cues, unless the dice are up or they've started already, and shows the line if there's nothing to wait for.</summary>
    private void Stage()
    {
        if (_waiting || _staged || _runner.IsOver) return;

        _staged = true;
        _director.Play(_runner.Current.Cues, Where(_runner.Current));
        CatchUp();
    }

    /// <summary>Once the cues are done: the line's said and comes up, with its painting, its sound and its options; or the screen closes after the closing's.</summary>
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

    /// <summary>Puts the cues that are playing at their end, which brings the line up.</summary>
    private void Skip()
    {
        _director.Skip();
        CatchUp();
    }

    /// <summary>The last line's put away: the closing cues, then the screen closes. Not while the dice are up; they call this as they go.</summary>
    private void Finish()
    {
        if (_waiting || _closing) return;

        _closing = true;
        _director.Play(_runner.Script.Closing, "the closing");
        CatchUp();
    }

    /// <summary>A backdrop cue has come: the line's painting goes up now. Under a full fade it's up at once, since there's nothing to see it fade in.</summary>
    private void ShowBackdrop()
    {
        _painting = _runner.Current?.Painting;
        if (_painting is not null) _lastPainting = _painting;
        if (_director.Blackout >= 1f) _paintingAlpha = _painting is null ? 0f : 1f;
    }

    /// <summary>Which line a node is, for the log: its id, or where it is in the script.</summary>
    private string Where(DialogueNode node)
    {
        if (node.Id is not null) return node.Id;
        int at = 0;
        while (_runner.Script.Nodes[at] != node) at++;
        return "line " + at;
    }

    /// <summary>Turns one thing the runner did into a toast, a sound, or the dice, and passes it on.</summary>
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

    /// <summary>What someone who's just joined, gone to wait or gone away is called: their own name if they're in the party, the camp or away, or their origin's if they're somehow in none of them.</summary>
    private string NameOf(string id) =>
        (_game.Member(id) ?? _game.Camp.Find(waiting => waiting.Id == id) ?? _game.Away.Find(gone => gone.Id == id))?.Name ?? Origins.NameOf(id);

    /// <summary>Closes the screen and says where the party's to go, once the stage has let go of what the scene put up.</summary>
    private void Close()
    {
        if (IsExiting) return;
        _director.End();
        ExitScreen();
        Finished?.Invoke(_travel);
    }

    /// <summary>Whether any line of this conversation shows a painting the two of you are in.</summary>
    private bool ShowsFigures()
    {
        foreach (DialogueNode node in _runner.Script.Nodes)
            if (node.Painting is not null && Paintings.Get(node.Painting).Figures.Count > 0) return true;
        return false;
    }

    /// <summary>Bakes you and the Soul-Bound off the paperdoll and hands your sheets to the paintings for your silhouettes. The sheets go once they have.</summary>
    private void BakeFigures()
    {
        PartyMember soulBound = _game.Member(Origins.SoulBound);
        if (soulBound is null) return;

        _paperdoll.LoadContent(_content);
        using Texture2D you = _paperdoll.Compose(ScreenManager.GraphicsDevice, _game.You.Look);
        using Texture2D them = _paperdoll.Compose(ScreenManager.GraphicsDevice, soulBound.Look);
        _paintings.SetFigures(you, them);
    }

    /// <summary>The first option that can be picked, or 0.</summary>
    private int FirstOpen()
    {
        for (int i = 0; i < _options.Count; i++)
            if (_options[i].Open) return i;
        return 0;
    }

    /// <summary>The panel: as tall as the name, the line and the options need, from the bottom of the screen up.</summary>
    /// <remarks>Without a painting there's always room for three rows of words, so it doesn't jump about from line to line. Over a painting or the quest board it's only as tall as the line, so as much of what's behind shows as can.</remarks>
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
    /// The speaker's face, in its frame, on the left of the panel: their pixel portrait at the line's
    /// expression, bobbing while the words type out (PortraitKit), or for someone without one their
    /// picture's face made into pixel art the same way, or the bust off their sheet. A voice's is tinted.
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
        // The player and the Soul-Bound: their portrait put together from the new portrait parts, if theirs are there.
        if (PeopleArt.MemberOf(art) is PartyMember member && PlayerPortraits.For(member) is (Texture2D composed, string[] rows))
        {
            _portraits.Draw(spriteBatch, node.Speaker, composed, rows, node.Expression, face, _shown < Length(), tint * alpha);
            return;
        }
        if (art is not null) _portraits.Draw(spriteBatch, node.Speaker, art.PixelPortrait(PortraitKit.Grid), face, _shown < Length(), tint * alpha);
        else if (sheet is not null) spriteBatch.Draw(sheet, face, Bust, tint * alpha);
    }

    /// <summary>The icon beside each option that has one: a die for a check, a heart for a flirt, the voice for a voice's, a lock for the rest that need something.</summary>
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

    /// <summary>A question on a clock: the bar draining along the top of the panel.</summary>
    private void DrawClock(SpriteBatch spriteBatch, DialogueNode node, Rectangle panel, float alpha)
    {
        if (node.Seconds <= 0f || _options.Count == 0 || _shown < Length()) return;
        float left = MathHelper.Clamp(1f - _clock / node.Seconds, 0f, 1f);
        var bar = new Rectangle(panel.Left + Inset, panel.Top - ClockHeight - 6, (int)((panel.Width - Inset * 2) * left), ClockHeight);
        spriteBatch.Draw(ScreenManager.BlankTexture, bar, ClockColor * alpha);
    }

    /// <summary>The speaker's name (none for a voice) and how they say it, the line as far as it's typed, the options once it's done, and the hint.</summary>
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

    /// <summary>A card: the line big in the middle of the screen.</summary>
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

    /// <summary>A chapter's card: the act over the chapter's name, on its smudge in the middle of the screen.</summary>
    private void DrawChapter(SpriteBatch spriteBatch, float alpha)
    {
        _chapterCard.Draw(spriteBatch, TextTokens.Fill(_shownNode.Line, _game), _game.Meter(Meters.Act), alpha);
        DrawCardHint(spriteBatch, alpha);
    }

    /// <summary>The hint under a card, across the bottom of the screen: the key to go on, or that it's the end.</summary>
    private void DrawCardHint(SpriteBatch spriteBatch, float alpha) =>
        Text.DrawCentered(spriteBatch, _detailFont, NextIsLast() ? LastHint : NextHint, LegendQuestGame.ScreenHeight - CardHintRise,
            Palette.Note * alpha, Palette.Shadow * alpha);

    /// <summary>Whether a line is shown as a card, big in the middle of the screen with no panel: a card, or a chapter's card.</summary>
    private static bool IsCard(DialogueNode node) => node.Speaker is Speakers.Card or Speakers.Chapter;

    /// <summary>How far down the panel the line starts: under the speaker's name, or right at the top for the narrator over a painting, who has no name to make room for.</summary>
    private int LineTop(DialogueNode node)
    {
        bool named = node.Speaker != Speakers.Narrator || node.Painting is null;
        return Inset - 4 + (named ? _detailFont.LineSpacing + 8 : 0);
    }

    /// <summary>How far into the panel the words and the options start: past the face, or near the edge for the narrator, who has none.</summary>
    private static int WordsLeft(DialogueNode node) => node.Speaker == Speakers.Narrator ? Inset * 2 : TextLeft;

    /// <summary>Where the options start on the panel: under the line.</summary>
    private int OptionTop(Rectangle panel, DialogueNode node) =>
        panel.Top + LineTop(node) + Math.Max(1, _wrapped.Count) * _font.LineSpacing + 12;

    /// <summary>Which option the mouse is over, or -1.</summary>
    private int OptionAt(Point mouse)
    {
        if (_shownNode is null || _options.Count == 0) return -1;
        Rectangle panel = PanelBounds(_shownNode);
        int top = OptionTop(panel, _shownNode);
        for (int i = 0; i < _options.Count; i++)
            if (new Rectangle(panel.Left + WordsLeft(_shownNode), top + i * OptionRow, TextWidth, OptionRow).Contains(mouse)) return i;
        return -1;
    }

    /// <summary>The icon an option gets, or null for none.</summary>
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

    /// <summary>Whether going on from this line ends the conversation, so the hint can say DONE.</summary>
    private bool NextIsLast()
    {
        DialogueNode node = _runner.Current;
        if (node is null) return true;
        if (node.Next == DialogueScript.End) return true;
        return node.Next is null && _runner.Script.Nodes[^1] == node;
    }

    /// <summary>How many letters the whole line is, with the gaps where it wraps.</summary>
    private int Length()
    {
        int length = -1;
        foreach (string row in _wrapped) length += row.Length + 1;
        return Math.Max(0, length);
    }
}
