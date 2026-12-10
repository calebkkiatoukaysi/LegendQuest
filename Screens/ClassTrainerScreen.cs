using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.Rules;
using LegendQuest.Save;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// Popup for the Class Trainer (10-classes.md §4.2) and the party's Classes page. The party is on the
/// left, classes in the middle, and the selected class on the right with its role, training, its seven
/// skills (locked ones greyed with the rank that unlocks them) and what Enter would do.
/// </summary>
/// <remarks>
/// <para>
/// From a trainer (DialogueEffect.Train) the middle lists what they teach at their per-person price,
/// and each party member shows whether they know it. Learning a class pays, adds it at rank 1 and gives
/// its weapons (ClassChange.Learn). A class with a trial switches them to it and closes the screen so
/// the trial can start (TrialChosen). A trainer whose Needs aren't met shows their NeedText instead of
/// a price.
/// </para>
/// <para>
/// Opened directly (K, or the CLASSES tab on the character sheet) the middle lists every class the
/// selected member knows, with its rank, and Enter switches to it (ClassChange.Equip), first warning in
/// the action line about armor the class isn't trained in. Q and E change the selected member, like the
/// other sheets.
/// </para>
/// <para>
/// The left of the panel is the two lists under the trainer's name; the right is the selected class,
/// with what Enter does on a strip along its bottom that can also be clicked. The row the keys are on
/// has a gold marker and the one under the mouse a fainter fill. The class list scrolls if someone
/// knows more classes than fit.
/// </para>
/// </remarks>
public class ClassTrainerScreen : GameScreen
{
    /// <summary>The panel, and where its contents end above the hint bar.</summary>
    private static readonly Rectangle Panel = FormLayout.Full;
    private static readonly int ContentBottom = Panel.Bottom - Ui.Padding - HintBar.Room;

    /// <summary>Y where the two lists start: under the heading, its note, and the lists' own small headings.</summary>
    private const int ListsTop = 200;

    /// <summary>Its three columns: party and classes under the heading on the left, and the selected class down the right.</summary>
    private static readonly Rectangle WhoColumn = new(Panel.Left + Ui.Padding, ListsTop, 300, ContentBottom - ListsTop);
    private static readonly Rectangle ClassColumn = new(WhoColumn.Right + Ui.Section, ListsTop, 400, ContentBottom - ListsTop);
    private static readonly Rectangle DetailColumn = new(ClassColumn.Right + Ui.Padding + Ui.Tight, Panel.Top + Ui.Padding,
        Panel.Right - Ui.Padding - ClassColumn.Right - Ui.Padding - Ui.Tight, ContentBottom - Panel.Top - Ui.Padding);

    /// <summary>Row heights for the party and class lists, and the gap between rows.</summary>
    private const int WhoRow = 80, ClassRow = 92, RowGap = 6;

    /// <summary>Lines of skill description shown under the list, and the name's indent from its icon.</summary>
    private const int DescriptionLines = 3;
    private const int IconRoom = 30;

    /// <summary>Height of the strip along the bottom of the detail column that says what Enter does.</summary>
    private const int ActionHeight = Ui.RowHeight;

    private const string Separator = "  ·  ";

    private static readonly KeyHint[] TrainerHints = { new("CLASS", KeyCaps.Up, KeyCaps.Down), new("SKILL", KeyCaps.Left, KeyCaps.Right), KeyHint.Close };
    private static readonly KeyHint[] ClassesHints = { new("CLASS", KeyCaps.Up, KeyCaps.Down), new("SKILL", KeyCaps.Left, KeyCaps.Right), new("CLOSE", "K", "ESC") };

    /// <summary>The keys that change the selected member, drawn beside the WHO heading, and the key on the action strip.</summary>
    private static readonly string[] WhoKeys = { "Q", "E" };
    private static readonly string[] ActKey = { "ENTER" };

    /// <summary>The rank each of a kit's seven skills unlocks at, in ClassKit.All order.</summary>
    private static readonly int[] OpensAt =
    {
        1, 1, ClassRanks.Opens(ClassRanks.Skill2Rank), ClassRanks.Opens(ClassRanks.Skill3Rank), ClassRanks.Opens(ClassRanks.UltimateRank),
        ClassRanks.Opens(ClassRanks.PassiveRank), ClassRanks.Opens(ClassRanks.LastPassiveRank),
    };

    /// <summary>The kit's seven skills in unlock order: auto and skill 1, skills 2 and 3, first passive, ultimate, last passive.</summary>
    private static readonly int[] ByRank = { 0, 1, 2, 3, 5, 4, 6 };

    private readonly InputAction _close = new(new[] { Buttons.B, Buttons.Back }, new[] { Keys.Escape }, true);
    private readonly InputAction _classesKey = new(Array.Empty<Buttons>(), new[] { Keys.K }, true);
    private readonly InputAction _previousMember = new(new[] { Buttons.LeftShoulder }, new[] { Keys.Q }, true);
    private readonly InputAction _nextMember = new(new[] { Buttons.RightShoulder }, new[] { Keys.E }, true);
    private readonly InputAction _up = new(new[] { Buttons.DPadUp, Buttons.LeftThumbstickUp }, new[] { Keys.Up, Keys.W }, true);
    private readonly InputAction _down = new(new[] { Buttons.DPadDown, Buttons.LeftThumbstickDown }, new[] { Keys.Down, Keys.S }, true);
    private readonly InputAction _act = new(new[] { Buttons.A }, new[] { Keys.Enter, Keys.Space }, true);
    private readonly InputAction _left = new(new[] { Buttons.DPadLeft, Buttons.LeftThumbstickLeft }, new[] { Keys.Left, Keys.A }, true);
    private readonly InputAction _right = new(new[] { Buttons.DPadRight, Buttons.LeftThumbstickRight }, new[] { Keys.Right, Keys.D }, true);

    /// <summary>Which of the selected class's seven skills has its description shown under the list.</summary>
    private int _skill;
    private readonly SaveData _game;
    private readonly TrainerDefinition _trainer;
    private readonly FormPanel _panel = new();
    private readonly HintBar _hintBar = new();
    private readonly KeyCaps _keys = new();
    private readonly HudIcons _icons = new();

    private ContentManager _content;
    private Audio.AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;

    /// <summary>The classes in the middle, the selected member, and the selected class.</summary>
    private readonly List<ClassId> _classes = new();
    private int _member;
    private int _picked;

    /// <summary>The first class row in view, and the rows the mouse is over in each list, or -1.</summary>
    private int _classScroll;
    private int _hoverWho = -1;
    private int _hoverClass = -1;

    /// <summary>Whether the mouse is over the action strip.</summary>
    private bool _hoverAction;

    /// <summary>Raised when someone's class or weapons changed, so the map can redress them.</summary>
    public event Action Changed;

    /// <summary>Raised when the screen closes for a trial: the trial's encounter id, and the party slot of whoever takes it.</summary>
    public event Action<string, int> TrialChosen;

    /// <summary>Opens the trainer screen, or the party's Classes page.</summary>
    /// <param name="game">The game: party, gold and bag.</param>
    /// <param name="trainer">The trainer, or null for the Classes page.</param>
    /// <param name="member">Party slot of the member selected first.</param>
    public ClassTrainerScreen(SaveData game, TrainerDefinition trainer, int member)
    {
        IsPopup = true;
        Rises = true;
        TransitionOnTime = Ui.Quick;
        TransitionOffTime = Ui.Quick;
        _game = game;
        _trainer = trainer;
        _member = Math.Clamp(member, 0, game.Party.Count - 1);
        Refill();
    }

    private PartyMember Member => _game.Party[_member];

    private ClassId? PickedClass => _picked < _classes.Count ? _classes[_picked] : null;

    /// <summary>The selected class, for the proof run.</summary>
    internal ClassId? Picked => PickedClass;

    /// <summary>Selects a class in the middle like a click would, for the proof run.</summary>
    internal void ProofPick(ClassId id)
    {
        int at = _classes.IndexOf(id);
        if (at >= 0) _picked = at;
        RevealClass();
    }

    /// <summary>Does what Enter would, for the proof run.</summary>
    internal void ProofAct() => Act();

    /// <summary>Loads the panel, fonts and skill icons.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<Audio.AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _hintBar.LoadContent(_content);
        _keys.LoadContent(_content);
        _icons.LoadContent(_content, ScreenManager.GraphicsDevice);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _audio?.Play(Sfx.MenuConfirm);
    }

    /// <summary>Unloads everything.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Closing, selecting member and class, the mouse, and Enter.</summary>
    public override void HandleInput(GameTime gameTime, InputState input)
    {
        if (_close.Occurred(input) || _trainer is null && _classesKey.Occurred(input))
        {
            _audio?.Play(Sfx.MenuBack);
            ExitScreen();
            return;
        }

        if (_previousMember.Occurred(input)) PickMember((_member + _game.Party.Count - 1) % _game.Party.Count);
        if (_nextMember.Occurred(input)) PickMember((_member + 1) % _game.Party.Count);
        if (_up.Occurred(input)) PickClass(_picked - 1);
        if (_down.Occurred(input)) PickClass(_picked + 1);
        if (_left.Occurred(input)) _skill = ByRank[(Array.IndexOf(ByRank, _skill) + ByRank.Length - 1) % ByRank.Length];
        if (_right.Occurred(input)) _skill = ByRank[(Array.IndexOf(ByRank, _skill) + 1) % ByRank.Length];

        // The mouse lights the row it's over; a click picks it. The wheel scrolls the class list.
        Point mouse = input.MousePosition;
        _hoverWho = -1;
        _hoverClass = -1;
        for (int i = 0; i < _game.Party.Count; i++)
            if (WhoRect(i).Contains(mouse)) _hoverWho = i;
        for (int i = _classScroll; i < _classes.Count && i < _classScroll + ClassesShown; i++)
            if (ClassRect(i).Contains(mouse)) _hoverClass = i;
        _hoverAction = ActionArea().Contains(mouse);
        if (input.WheelTurn != 0 && ClassColumn.Contains(mouse))
            _classScroll = Math.Clamp(_classScroll - input.WheelTurn, 0, Math.Max(0, _classes.Count - ClassesShown));

        if (input.IsNewLeftClick && _hoverWho >= 0 && _hoverWho != _member) PickMember(_hoverWho);
        if (input.IsNewLeftClick && _hoverClass >= 0 && _hoverClass != _picked) PickClass(_hoverClass);
        if ((input.MouseMoved || input.IsNewLeftClick) && PickedClass is ClassId shown)
        {
            foreach ((SkillDefinition _, float top, bool _, int index) in SkillRows(shown))
                if (new Rectangle(DetailColumn.Left, (int)top, DetailColumn.Width, _detailFont.LineSpacing).Contains(mouse)) _skill = index;
        }
        if (input.IsNewLeftClick && _hoverAction)
        {
            Act();
            return;
        }

        if (_act.Occurred(input)) Act();
    }

    /// <summary>Updates the hint bar's timer.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _hintBar.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
    }

    /// <summary>Draws the veil, panel, row fills, skill icons, action strip and key caps, then all the text.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch batch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;
        KeyHint[] hints = _trainer is not null ? TrainerHints : ClassesHints;
        Vector2 footer = HintBar.FooterOf(Panel);
        Matrix rise = Rise;
        (_, _, bool canDo) = Action();
        Rectangle action = ActionArea();

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, transformMatrix: rise);
        _panel.DrawVeil(batch, alpha, Ui.FullVeil);
        _panel.Draw(batch, Panel, alpha);
        _panel.Fill(batch, new Rectangle(ClassColumn.Right + (Ui.Padding + Ui.Tight) / 2, DetailColumn.Top, 2, DetailColumn.Height), Palette.Trim * (0.5f * alpha));
        for (int i = 0; i < _game.Party.Count; i++) _panel.DrawRow(batch, WhoRect(i), i == _member, i == _hoverWho, alpha);
        for (int i = _classScroll; i < _classes.Count && i < _classScroll + ClassesShown; i++)
            _panel.DrawRow(batch, ClassRect(i), i == _picked, i == _hoverClass, alpha);
        ScrollBar.Draw(batch, ScreenManager.BlankTexture, new Rectangle(ClassColumn.Right + ScrollBar.Gap / 2, ClassColumn.Top, ScrollBar.Width, ClassColumn.Height),
            _classScroll, ClassesShown, _classes.Count, alpha);
        DrawSkillRow(batch, alpha);
        DrawIcons(batch, alpha);
        if (PickedClass is not null)
        {
            _panel.DrawRow(batch, action, canDo, canDo && _hoverAction, alpha);
            if (canDo) _keys.DrawCaps(batch, ActKey, ActKeyAt(action), alpha);
        }
        if (_game.Party.Count > 1) _keys.DrawCaps(batch, WhoKeys, WhoKeysAt(), alpha);
        _hintBar.DrawCaps(batch, hints, footer, alpha);
        batch.End();

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, transformMatrix: rise);
        DrawHeader(batch, alpha);
        DrawWho(batch, alpha);
        DrawClasses(batch, alpha);
        DrawDetail(batch, alpha);
        if (PickedClass is not null && canDo) _keys.DrawLetters(batch, ActKey, ActKeyAt(action), alpha);
        if (_game.Party.Count > 1) _keys.DrawLetters(batch, WhoKeys, WhoKeysAt(), alpha);
        _hintBar.DrawWords(batch, hints, footer, alpha, width: Panel.Width - Ui.Padding * 2);
        batch.End();
    }

    // Selection.

    /// <summary>Selects a party member (and on the Classes page, refills their classes), keeping the class they have equipped selected.</summary>
    private void PickMember(int index)
    {
        _member = index;
        Refill();
        _audio?.Play(Sfx.MenuMove);
    }

    /// <summary>Selects a class in the middle, if there's one at that index.</summary>
    private void PickClass(int index)
    {
        if (index < 0 || index >= _classes.Count || index == _picked) return;
        _picked = index;
        RevealClass();
        _audio?.Play(Sfx.MenuMove);
    }

    /// <summary>Scrolls the class list just enough to show the selected class.</summary>
    private void RevealClass()
    {
        if (_picked < _classScroll) _classScroll = _picked;
        else if (_picked >= _classScroll + ClassesShown) _classScroll = _picked - ClassesShown + 1;
        _classScroll = Math.Clamp(_classScroll, 0, Math.Max(0, _classes.Count - ClassesShown));
    }

    /// <summary>Fills the middle list: the trainer's classes, or everything the selected member knows.</summary>
    private void Refill()
    {
        ClassId? was = PickedClass;
        _classes.Clear();
        if (_trainer is not null)
        {
            foreach (TrainerClass taught in _trainer.Classes) _classes.Add(taught.Class);
        }
        else
        {
            foreach (ClassDefinition kind in ClassCatalog.All)
                if (Member.Knows(kind.Id)) _classes.Add(kind.Id);
            was = Member.Class;
        }
        _picked = was is ClassId keep && _classes.IndexOf(keep) is int at && at >= 0 ? at : 0;
        RevealClass();
    }

    // Actions.

    /// <summary>What Enter does for the selected member and class: the text for the action strip, its color, and whether it's allowed.</summary>
    private (string Text, Color Colour, bool CanDo) Action()
    {
        if (PickedClass is not ClassId id) return ("Nothing to learn here.", Palette.Note, false);
        ClassDefinition kind = ClassCatalog.Get(id);
        TrainerClass taught = Taught(id);

        if (_trainer is not null && !_trainer.Ready(_game)) return (_trainer.NeedText, Palette.Ember, false);
        if (!Member.Knows(id))
        {
            if (taught.Price > _game.Gold) return ($"{Gold(taught.Price)} to learn, and the party has {Gold(_game.Gold)}.", Palette.Ember, false);
            string price = taught.Price > 0 ? " FOR " + Gold(taught.Price).ToUpperInvariant() : " (FREE)";
            string trial = taught.Trial is not null ? ", THEN THE TRIAL" : string.Empty;
            return ($"{Member.Name.ToUpperInvariant()} LEARNS IT{price}{trial}", Palette.Gold, true);
        }
        if (taught?.Trial is string trialId && !TrialWon(trialId)) return ("TAKE THE TRIAL", Palette.Gold, true);
        if (Member.Class == id) return ($"{Member.Name} is a {kind.Name} now.", Palette.Note, false);
        if (ClassChange.ArmourWarning(Member, id) is string warning) return ("SWITCH ANYWAY. " + warning, Palette.Ember, true);
        return ($"SWITCH {Member.Name.ToUpperInvariant()} TO {kind.Name.ToUpperInvariant()}", Palette.Gold, true);
    }

    /// <summary>Does what the action line says.</summary>
    private void Act()
    {
        (string why, _, bool canDo) = Action();
        if (!canDo || PickedClass is not ClassId id)
        {
            _audio?.Play(Sfx.MenuBack);
            Say(why, Palette.Ember);
            return;
        }

        ClassDefinition kind = ClassCatalog.Get(id);
        TrainerClass taught = Taught(id);
        if (!Member.Knows(id))
        {
            _game.Gold -= taught.Price;
            List<string> given = ClassChange.Learn(Member, id, _game.Bag, _game.Party);
            _audio?.Play(taught.Price > 0 ? Sfx.Buy : Sfx.Approve);
            string line = $"{Member.Name} learned the {kind.Name}.";
            if (given.Count > 0) line += " In the bag: " + string.Join(", ", given) + ".";
            Say(line, Palette.Gold);
            if (taught.Trial is not null)
            {
                StartTrial(id, taught.Trial);
                return;
            }
            Changed?.Invoke();
            return;
        }

        if (taught?.Trial is string trial && !TrialWon(trial))
        {
            StartTrial(id, trial);
            return;
        }

        List<string> taken = ClassChange.Equip(Member, id, _game.Bag);
        _audio?.Play(Sfx.Equip);
        string switched = $"{Member.Name} is a {kind.Name} now, at rank {Member.Rank}.";
        if (taken.Count > 0) switched += " Took up: " + string.Join(", ", taken) + ".";
        Say(switched, Palette.Gold);
        Changed?.Invoke();
    }

    /// <summary>Switches the selected member to the class and closes the screen for its trial.</summary>
    private void StartTrial(ClassId id, string trial)
    {
        ClassChange.Equip(Member, id, _game.Bag);
        Changed?.Invoke();
        ExitScreen();
        TrialChosen?.Invoke(trial, _member);
    }

    /// <summary>Whether a trial has been won (its Victory flag is set).</summary>
    private bool TrialWon(string trial) => EncounterCatalog.Get(trial).Victory is string flag && _game.Flags.Contains(flag);

    /// <summary>The trainer's entry for a class, or null on the Classes page.</summary>
    private TrainerClass Taught(ClassId id)
    {
        if (_trainer is null) return null;
        foreach (TrainerClass taught in _trainer.Classes)
            if (taught.Class == id) return taught;
        return null;
    }

    // Layout.

    private static Rectangle WhoRect(int i) => new(WhoColumn.Left, WhoColumn.Top + i * (WhoRow + RowGap), WhoColumn.Width, WhoRow);

    /// <summary>A class row's box at the current scroll.</summary>
    private Rectangle ClassRect(int i) => new(ClassColumn.Left, ClassColumn.Top + (i - _classScroll) * (ClassRow + RowGap), ClassColumn.Width, ClassRow);

    /// <summary>How many class rows fit in their column.</summary>
    private static int ClassesShown => (ClassColumn.Height + RowGap) / (ClassRow + RowGap);

    /// <summary>The action strip: along the bottom of the detail column, taller if what it says needs a second line.</summary>
    private Rectangle ActionArea()
    {
        int height = ActionHeight;
        if (_detailFont is not null && PickedClass is not null)
        {
            (string text, _, bool canDo) = Action();
            height = Math.Max(height, Text.Wrap(text, _detailFont, ActionRoom(canDo)).Count * _detailFont.LineSpacing + Ui.Small);
        }
        return new Rectangle(DetailColumn.Left, DetailColumn.Bottom - height, DetailColumn.Width, height);
    }

    /// <summary>Width the action strip's words get: the strip inside its insets, less the ENTER cap if it shows.</summary>
    private float ActionRoom(bool canDo) => DetailColumn.Width - Ui.RowInset * 2 - (canDo ? _keys.Measure(ActKey) + Ui.Small : 0f);

    /// <summary>Where the ENTER cap goes on the action strip.</summary>
    private static Vector2 ActKeyAt(Rectangle action) => new(action.Left + Ui.RowInset, action.Center.Y - KeyCaps.Height / 2f);

    /// <summary>Where the Q and E caps go: at the right end of the WHO heading's line.</summary>
    private Vector2 WhoKeysAt() => new(WhoColumn.Right - _keys.Measure(WhoKeys), WhoColumn.Top - Ui.Tight - KeyCaps.Height);

    /// <summary>Draws the fill behind the skill whose description is showing.</summary>
    private void DrawSkillRow(SpriteBatch batch, float alpha)
    {
        if (PickedClass is not ClassId id) return;
        foreach ((SkillDefinition _, float top, bool _, int index) in SkillRows(id))
        {
            if (index != _skill) continue;
            var row = new Rectangle(DetailColumn.Left - Ui.Tight, (int)top, DetailColumn.Width + Ui.Tight * 2, _detailFont.LineSpacing);
            _panel.DrawRow(batch, row, true, false, alpha);
        }
    }

    /// <summary>Draws each skill's icon before its name, greyed while still locked.</summary>
    private void DrawIcons(SpriteBatch batch, float alpha)
    {
        if (PickedClass is not ClassId id) return;
        float scale = MathF.Min(1f, (_detailFont.LineSpacing - 2f) / _icons.Size);
        foreach ((SkillDefinition skill, float y, bool locked, _) in SkillRows(id))
            _icons.Draw(batch, skill.Id, new Vector2(DetailColumn.Left, y + 2), scale, (locked ? Palette.Locked : Color.White) * alpha);
    }

    /// <summary>Row position for each of the selected class's seven skills, and whether it's still locked for the selected member.</summary>
    private IEnumerable<(SkillDefinition Skill, float Y, bool Locked, int Index)> SkillRows(ClassId id)
    {
        IReadOnlyList<SkillDefinition> kit = SkillCatalog.Kit(id).All;
        int rank = Member.Knows(id) ? Member.RankIn(id) : 0;
        float y = SkillsTop();
        foreach (int i in ByRank)
        {
            if (i >= kit.Count || kit[i] is null) continue;
            yield return (kit[i], y, rank < OpensAt[i], i);
            y += _detailFont.LineSpacing;
        }
    }

    /// <summary>Y where the skills start, below the class name, role and training.</summary>
    private float SkillsTop() => DetailColumn.Top + _font.LineSpacing + _detailFont.LineSpacing * 4 + 8;

    // Drawing.

    /// <summary>Draws the trainer's name and location (or CLASSES and whose) over the two lists, and the party's gold in the panel's top right corner.</summary>
    private void DrawHeader(SpriteBatch batch, float alpha)
    {
        float middle = (WhoColumn.Left + ClassColumn.Right) / 2f, room = ClassColumn.Right - WhoColumn.Left;
        string title = _trainer?.Name.ToUpperInvariant() ?? "CLASSES";
        string under = _trainer?.Place ?? "Switch any time outside a fight. Ranks stay with the class.";
        Text.Draw(batch, _font, title, middle, FormLayout.HeadingTop(Panel, _font), Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true, width: room);
        Text.Draw(batch, _detailFont, under, middle, FormLayout.NoteTop(Panel, _font, _detailFont), Palette.Note * alpha, Palette.FormShadow * alpha, centred: true, width: room);
        Text.Draw(batch, _detailFont, Gold(_game.Gold).ToUpperInvariant(), Panel.Right - Ui.Padding, Text.CentredOn(_detailFont, Panel.Top + Ui.Padding + Text.Caps(_font).Height / 2f),
            Palette.Gold * alpha, Palette.FormShadow * alpha, rightAligned: true);
    }

    /// <summary>Draws the party list: names with class and rank, and from a trainer, whether they know the selected class.</summary>
    private void DrawWho(SpriteBatch batch, float alpha)
    {
        Text.Draw(batch, _detailFont, "WHO", WhoColumn.Left, ListHeadTop(), Palette.Trim * alpha, Palette.FormShadow * alpha);
        for (int i = 0; i < _game.Party.Count; i++)
        {
            PartyMember member = _game.Party[i];
            Rectangle row = WhoRect(i);
            Color name = i == _member ? Palette.Heading : Palette.Bone;
            Text.Draw(batch, _detailFont, member.Name, row.Left + Ui.RowInset, row.Top + 6, name * alpha, Palette.Shadow * alpha, width: row.Width - Ui.RowInset * 2, dots: true);
            string what = $"{ClassCatalog.Get(member.Class).Name}, rank {member.Rank}";
            if (_trainer is not null && PickedClass is ClassId id)
                what = member.Knows(id) ? $"Knows it  ·  rank {member.RankIn(id)}" : what;
            Text.Draw(batch, _detailFont, what, row.Left + Ui.RowInset, row.Top + 6 + _detailFont.LineSpacing, Palette.Note * alpha, Palette.Shadow * alpha, width: row.Width - Ui.RowInset * 2, dots: true);
        }
    }

    /// <summary>Y of the small heading over each list: its letters level with the Q and E caps.</summary>
    private float ListHeadTop() => Text.CentredOn(_detailFont, WhoColumn.Top - Ui.Tight - KeyCaps.Height + KeyCaps.FaceMiddle);

    /// <summary>Draws the class list: name and role, and the price or the member's rank in it.</summary>
    private void DrawClasses(SpriteBatch batch, float alpha)
    {
        string heading = _trainer is not null ? "TEACHES" : $"{Member.Name.ToUpperInvariant()} KNOWS";
        Text.Draw(batch, _detailFont, heading, ClassColumn.Left, ListHeadTop(), Palette.Trim * alpha, Palette.FormShadow * alpha);
        for (int i = _classScroll; i < _classes.Count && i < _classScroll + ClassesShown; i++)
        {
            Rectangle row = ClassRect(i);
            ClassDefinition kind = ClassCatalog.Get(_classes[i]);
            Color name = i == _picked ? Palette.Heading : Palette.Bone;
            Text.Draw(batch, _font, kind.Name, row.Left + Ui.RowInset, row.Top + 4, name * alpha, Palette.Shadow * alpha, width: row.Width - Ui.RowInset * 2);

            string status;
            Color colour = Palette.Note;
            TrainerClass taught = Taught(kind.Id);
            if (Member.Class == kind.Id) (status, colour) = ($"Equipped  ·  rank {Member.Rank}", Palette.Gold);
            else if (Member.Knows(kind.Id)) status = $"Known  ·  rank {Member.RankIn(kind.Id)}";
            else if (taught is not null) (status, colour) = (taught.Price > 0 ? Gold(taught.Price) : "Free", Palette.Gold);
            else status = kind.Role;
            if (taught?.Trial is not null && !Member.Knows(kind.Id)) status += "  ·  and a trial";
            Text.Draw(batch, _detailFont, status, row.Left + Ui.RowInset, row.Top + ClassRow - _detailFont.LineSpacing - 4, colour * alpha, Palette.Shadow * alpha, width: row.Width - Ui.RowInset * 2);
        }
    }

    /// <summary>Draws the selected class: name, role and HP, training, seven skills, the picked skill's description, and the words on the action strip.</summary>
    private void DrawDetail(SpriteBatch batch, float alpha)
    {
        if (PickedClass is not ClassId id) return;
        ClassDefinition kind = ClassCatalog.Get(id);
        float x = DetailColumn.Left, y = DetailColumn.Top - Text.Caps(_font).Top, width = DetailColumn.Width;

        Text.Draw(batch, _font, kind.Name.ToUpperInvariant(), x, y, Palette.Heading * alpha, Palette.Shadow * alpha, width: width - 220f);
        y += _font.LineSpacing;
        string hp = kind.HpModifier == 0 ? string.Empty : Separator + (kind.HpModifier > 0 ? "+" : "") + kind.HpModifier.ToString(CultureInfo.InvariantCulture) + "% hit points";
        Text.Draw(batch, _detailFont, kind.Role + hp, x, y, Palette.Note * alpha, Palette.Shadow * alpha, width: width);
        y += _detailFont.LineSpacing;
        (string armour, string weapons) = Training(kind);
        Text.Draw(batch, _detailFont, armour, x, y, Palette.Note * alpha, Palette.Shadow * alpha, width: width);
        y += _detailFont.LineSpacing;
        Text.Draw(batch, _detailFont, weapons, x, y, Palette.Note * alpha, Palette.Shadow * alpha, width: width);

        int rank = Member.Knows(id) ? Member.RankIn(id) : 0;
        string skills = rank > 0 ? $"SKILLS  ·  {Member.Name.ToUpperInvariant()} IS RANK {rank}" : "SKILLS  ·  LEARNED AT RANK 1";
        Text.Draw(batch, _detailFont, skills, x, SkillsTop() - _detailFont.LineSpacing - 4, Palette.Trim * alpha, Palette.Shadow * alpha);

        float bottom = 0f;
        SkillDefinition described = null;
        foreach ((SkillDefinition skill, float top, bool locked, int index) in SkillRows(id))
        {
            Color name = index == _skill ? Palette.Heading : locked ? Palette.Note : Palette.Bone;
            Text.Draw(batch, _detailFont, skill.Name, x + IconRoom, top, name * alpha, Palette.Shadow * alpha);
            Text.Draw(batch, _detailFont, locked ? $"RANK {OpensAtOf(id, skill)}" : Tag(skill), x + width, top, (locked ? Palette.Note : Palette.Gold) * alpha, Palette.Shadow * alpha, rightAligned: true);
            if (index == _skill) described = skill;
            bottom = top + _detailFont.LineSpacing;
        }

        // The selected skill's description under the list. Left/right or the mouse pick which.
        if (described is not null)
        {
            List<string> rows = Text.Wrap(described.Description.Replace("⁺", string.Empty), _detailFont, width);
            float line = bottom + Ui.Tight;
            for (int i = 0; i < Math.Min(DescriptionLines, rows.Count); i++)
            {
                // The last line takes whatever's left, cut short if it's too much.
                bool last = i == DescriptionLines - 1 && rows.Count > DescriptionLines;
                string text = last ? string.Join(" ", rows.GetRange(i, rows.Count - i)) : rows[i];
                Text.Draw(batch, _detailFont, text, x, line, Palette.Narration * alpha, Palette.Shadow * alpha, width: width, dots: last);
                line += _detailFont.LineSpacing;
            }
        }

        // What Enter does, on the strip: after the ENTER cap if it can be done, on its own if not, wrapped if it's long.
        (string actionText, Color colour, bool canDo) = Action();
        Rectangle action = ActionArea();
        float left = action.Right - Ui.RowInset - ActionRoom(canDo);
        List<string> said = Text.Wrap(actionText, _detailFont, ActionRoom(canDo));
        float lineY = Text.CentredOn(_detailFont, action.Center.Y - (said.Count - 1) * _detailFont.LineSpacing / 2f);
        foreach (string row in said)
        {
            Text.Draw(batch, _detailFont, row, left, lineY, colour * alpha, Palette.Shadow * alpha);
            lineY += _detailFont.LineSpacing;
        }
    }

    /// <summary>The rank a skill in a class's kit unlocks at.</summary>
    private static int OpensAtOf(ClassId id, SkillDefinition skill)
    {
        IReadOnlyList<SkillDefinition> kit = SkillCatalog.Kit(id).All;
        for (int i = 0; i < kit.Count; i++)
            if (kit[i] == skill) return OpensAt[i];
        return 1;
    }

    /// <summary>A class's training on one line: armor, shields, and weapons.</summary>
    private static (string Armour, string Weapons) Training(ClassDefinition kind)
    {
        string armour = kind.ArmourUpTo switch
        {
            ArmourCategory.None => "No armour",
            ArmourCategory.Light => "Light armour",
            ArmourCategory.Medium => "Light and medium armour",
            _ => "Any armour",
        };
        var parts = new List<string> { armour };
        if (kind.Shields) parts.Add("shields");
        var weapons = new List<string>();
        foreach (string id in ClassChange.KitWeapons(kind.Id))
        {
            string name = Items.ItemCatalog.Get(id).Name.ToLowerInvariant();
            if (!weapons.Contains(name)) weapons.Add(name);
        }
        parts.Add(kind.MartialWeapons ? "every weapon" : "simple weapons");
        return (string.Join(", ", parts) + ".", "Fights with " + string.Join(" and ", weapons) + ".");
    }

    /// <summary>A skill's combat cost, like "BONUS · 20 FOCUS · 9 S".</summary>
    private static string Tag(SkillDefinition skill)
    {
        var parts = new List<string>
        {
            skill.Kind switch
            {
                SkillKind.Auto => "AUTO",
                SkillKind.Bonus => "BONUS",
                SkillKind.Reaction => "REACTION",
                SkillKind.Passive => "PASSIVE",
                _ => skill.Ultimate ? "ULTIMATE" : "ACTION",
            },
        };
        if (skill.Focus > 0) parts.Add(skill.Focus.ToString(CultureInfo.InvariantCulture) + " FOCUS");
        if (skill.CooldownMs > 0) parts.Add((skill.CooldownMs / 1000f).ToString("0.#", CultureInfo.InvariantCulture) + " S");
        return string.Join(Separator, parts);
    }

    /// <summary>Shows a message on the hint bar for a few seconds.</summary>
    private void Say(string line, Color colour) => _hintBar.Say(line, colour);

    private static string Gold(int amount) => amount.ToString(CultureInfo.InvariantCulture) + " gold";
}
