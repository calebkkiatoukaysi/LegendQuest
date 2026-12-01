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
/// Popup. The Class Trainer (10-classes.md §4.2), and the party's Classes page: the party down the
/// left, the classes in the middle, and the picked class on the right, with its role, what it's
/// trained in, its seven skills (the ones the rank hasn't opened greyed, with the rank that does) and
/// what pressing Enter would do.
/// </summary>
/// <remarks>
/// <para>
/// From a trainer (DialogueEffect.Train) the middle is what they teach, at their price per person, and
/// each of the party shows whether they know it. Learning one pays, puts it in that person's classes at
/// rank 1 and hands over its weapons (ClassChange.Learn); a class with a trial switches them to it and
/// closes the screen for the trial to start (TrialChosen). A trainer whose Needs don't hold shows their
/// NeedText instead of a price.
/// </para>
/// <para>
/// Opened on its own (K, or the CLASSES tab on the character sheet) the middle is every class the
/// picked person knows, with its rank, and Enter switches to it (ClassChange.Equip), warning first, in
/// the action line, about armour the class isn't trained in. Q and E change who's picked, as on the
/// other sheets.
/// </para>
/// </remarks>
public class ClassTrainerScreen : GameScreen
{
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.2);

    /// <summary>The panel, and its three columns: the party, the classes, and the picked class.</summary>
    private static readonly Rectangle Panel = new(40, 24, 1520, 820);
    private static readonly Rectangle WhoColumn = new(80, 190, 300, 610);
    private static readonly Rectangle ClassColumn = new(400, 190, 400, 610);
    private static readonly Rectangle DetailColumn = new(830, 160, 690, 640);

    /// <summary>How tall a row of the party and of the classes is, and the room between rows.</summary>
    private const int WhoRow = 80, ClassRow = 92, RowGap = 6;

    /// <summary>The line along the bottom of the screen, and how long a line about what's just happened stays up.</summary>
    private const float HintTop = 856f;
    private const float SayingSeconds = 3.5f;
    private const float SayingFade = 0.5f;

    /// <summary>How many lines of the picked skill's description show under the list, and how far a skill's name starts in from its icon.</summary>
    private const int DescriptionLines = 3;
    private const int IconRoom = 30;

    private const string Separator = "  ·  ";
    private const string TrainerHint = "UP  DOWN  ·  CLASS      LEFT  RIGHT  ·  SKILL      Q  E  ·  WHO      ENTER  ·  LEARN OR SWITCH      ESC  ·  LEAVE";
    private const string ClassesHint = "UP  DOWN  ·  CLASS      LEFT  RIGHT  ·  SKILL      Q  E  ·  WHO      ENTER  ·  SWITCH      K  ·  CLOSE";

    /// <summary>The rank each of a kit's seven opens at, in ClassKit.All's order.</summary>
    private static readonly int[] OpensAt =
    {
        1, 1, ClassRanks.Opens(ClassRanks.Skill2Rank), ClassRanks.Opens(ClassRanks.Skill3Rank), ClassRanks.Opens(ClassRanks.UltimateRank),
        ClassRanks.Opens(ClassRanks.PassiveRank), ClassRanks.Opens(ClassRanks.LastPassiveRank),
    };

    /// <summary>The kit's seven in the order their ranks open them: the auto and skill 1, skills 2 and 3, the first passive, the ultimate, the last passive.</summary>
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

    /// <summary>Which of the picked class's seven skills has its words under the list.</summary>
    private int _skill;
    private readonly SaveData _game;
    private readonly TrainerDefinition _trainer;
    private readonly FormPanel _panel = new();
    private readonly HudIcons _icons = new();

    private ContentManager _content;
    private Audio.AudioManager _audio;
    private SpriteFont _font;
    private SpriteFont _detailFont;

    /// <summary>The classes in the middle, who's picked, and which class.</summary>
    private readonly List<ClassId> _classes = new();
    private int _member;
    private int _picked;

    /// <summary>Where the action line is, to be clicked.</summary>
    private Rectangle _actionArea;

    /// <summary>What's just happened, for the bottom line, its colour, and how long it's been up.</summary>
    private string _saying;
    private Color _sayingColour;
    private float _sayingAge;

    /// <summary>Raised when someone's class or weapons changed, so the map can dress them again.</summary>
    public event Action Changed;

    /// <summary>Raised as the screen closes for a trial: the trial's encounter id, and the place in the party of whoever takes it.</summary>
    public event Action<string, int> TrialChosen;

    /// <summary>Opens the trainer screen, or the party's Classes page.</summary>
    /// <param name="game">The game: its party, gold and bag.</param>
    /// <param name="trainer">The trainer, or null for the Classes page.</param>
    /// <param name="member">Who's picked first, by their place in the party.</param>
    public ClassTrainerScreen(SaveData game, TrainerDefinition trainer, int member)
    {
        IsPopup = true;
        TransitionOnTime = FadeTime;
        TransitionOffTime = FadeTime;
        _game = game;
        _trainer = trainer;
        _member = Math.Clamp(member, 0, game.Party.Count - 1);
        Refill();
    }

    private PartyMember Member => _game.Party[_member];

    private ClassId? PickedClass => _picked < _classes.Count ? _classes[_picked] : null;

    /// <summary>The class picked in the middle, for the proof run.</summary>
    internal ClassId? Picked => PickedClass;

    /// <summary>Picks a class in the middle, for the proof run, as a click on it would.</summary>
    internal void ProofPick(ClassId id)
    {
        int at = _classes.IndexOf(id);
        if (at >= 0) _picked = at;
    }

    /// <summary>Does what Enter would, for the proof run.</summary>
    internal void ProofAct() => Act();

    /// <summary>Loads the panel, the fonts and the skill icons.</summary>
    public override void Activate()
    {
        _content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        _audio = ScreenManager.Game.Services.GetService<Audio.AudioManager>();
        _panel.LoadContent(_content, ScreenManager.GraphicsDevice);
        _icons.LoadContent(_content, ScreenManager.GraphicsDevice);
        _font = _content.Load<SpriteFont>("spectral-ui");
        _detailFont = _content.Load<SpriteFont>("spectral-detail");
        _audio?.Play(Sfx.MenuConfirm);
    }

    /// <summary>Unloads everything.</summary>
    public override void Unload() => _content?.Unload();

    /// <summary>Leaving, who and which class, the mouse, and Enter.</summary>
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

        Point mouse = input.MousePosition;
        if (input.MouseMoved || input.IsNewLeftClick)
        {
            for (int i = 0; i < _game.Party.Count; i++)
                if (WhoRect(i).Contains(mouse) && input.IsNewLeftClick && i != _member) PickMember(i);
            for (int i = 0; i < _classes.Count; i++)
                if (ClassRect(i).Contains(mouse) && input.IsNewLeftClick && i != _picked) PickClass(i);
            if (PickedClass is ClassId shown)
                foreach ((SkillDefinition _, float top, bool _, int index) in SkillRows(shown))
                    if (new Rectangle(DetailColumn.Left, (int)top, DetailColumn.Width, _detailFont.LineSpacing).Contains(mouse)) _skill = index;
            if (input.IsNewLeftClick && _actionArea.Contains(mouse))
            {
                Act();
                return;
            }
        }

        if (_act.Occurred(input)) Act();
    }

    /// <summary>Runs the bottom line's clock.</summary>
    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        _sayingAge += (float)gameTime.ElapsedGameTime.TotalSeconds;
    }

    /// <summary>Draws the veil, the panel, the rows' backings and the skills' icons, then every word.</summary>
    public override void Draw(GameTime gameTime)
    {
        SpriteBatch batch = ScreenManager.SpriteBatch;
        float alpha = TransitionAlpha;

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        _panel.DrawVeil(batch, alpha, FormPanel.FullVeil);
        _panel.Draw(batch, Panel, alpha);
        for (int i = 0; i < _game.Party.Count; i++) Backing(batch, WhoRect(i), i == _member, alpha);
        for (int i = 0; i < _classes.Count; i++) Backing(batch, ClassRect(i), i == _picked, alpha);
        DrawIcons(batch, alpha);
        batch.End();

        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        DrawHeader(batch, alpha);
        DrawWho(batch, alpha);
        DrawClasses(batch, alpha);
        DrawDetail(batch, alpha);
        DrawBottomLine(batch, alpha);
        batch.End();
    }

    // Picking.

    /// <summary>Picks someone in the party, and for the Classes page their classes, keeping the pick on the class they have on.</summary>
    private void PickMember(int index)
    {
        _member = index;
        Refill();
        _audio?.Play(Sfx.MenuMove);
    }

    /// <summary>Picks a class in the middle, if there's one there.</summary>
    private void PickClass(int index)
    {
        if (index < 0 || index >= _classes.Count || index == _picked) return;
        _picked = index;
        _audio?.Play(Sfx.MenuMove);
    }

    /// <summary>The classes in the middle: the trainer's, or everything the picked person knows.</summary>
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
    }

    // Doing.

    /// <summary>What Enter does for the picked person and class, in words, its colour, and whether it can be done.</summary>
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
            return ($"ENTER  ·  {Member.Name.ToUpperInvariant()} LEARNS IT{price}{trial}", Palette.Gold, true);
        }
        if (taught?.Trial is string trialId && !TrialWon(trialId)) return ("ENTER  ·  TAKE THE TRIAL", Palette.Gold, true);
        if (Member.Class == id) return ($"{Member.Name} is a {kind.Name} now.", Palette.Note, false);
        if (ClassChange.ArmourWarning(Member, id) is string warning) return ("ENTER  ·  SWITCH ANYWAY. " + warning, Palette.Ember, true);
        return ($"ENTER  ·  SWITCH {Member.Name.ToUpperInvariant()} TO {kind.Name.ToUpperInvariant()}", Palette.Gold, true);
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

    /// <summary>Switches the picked person to the class and closes the screen for its trial.</summary>
    private void StartTrial(ClassId id, string trial)
    {
        ClassChange.Equip(Member, id, _game.Bag);
        Changed?.Invoke();
        ExitScreen();
        TrialChosen?.Invoke(trial, _member);
    }

    /// <summary>Whether a trial's been won: its Victory flag is up.</summary>
    private bool TrialWon(string trial) => EncounterCatalog.Get(trial).Victory is string flag && _game.Flags.Contains(flag);

    /// <summary>The trainer's row for a class, or null on the Classes page.</summary>
    private TrainerClass Taught(ClassId id)
    {
        if (_trainer is null) return null;
        foreach (TrainerClass taught in _trainer.Classes)
            if (taught.Class == id) return taught;
        return null;
    }

    // Laying out.

    private static Rectangle WhoRect(int i) => new(WhoColumn.Left, WhoColumn.Top + i * (WhoRow + RowGap), WhoColumn.Width, WhoRow);

    private static Rectangle ClassRect(int i) => new(ClassColumn.Left, ClassColumn.Top + i * (ClassRow + RowGap), ClassColumn.Width, ClassRow);

    /// <summary>A row's backing: enamel, brighter and trimmed in gold when it's the one picked.</summary>
    private void Backing(SpriteBatch batch, Rectangle row, bool picked, float alpha)
    {
        if (row.Bottom > Panel.Bottom - FormPanel.Padding) return;
        Texture2D pixel = ScreenManager.BlankTexture;
        batch.Draw(pixel, row, (picked ? Palette.EnamelLight * 0.55f : Palette.Enamel * 0.35f) * alpha);
        if (!picked) return;
        batch.Draw(pixel, new Rectangle(row.Left, row.Top, 4, row.Height), Palette.Trim * alpha);
    }

    /// <summary>Each skill's icon in front of its name, greyed while the rank's still to come.</summary>
    private void DrawIcons(SpriteBatch batch, float alpha)
    {
        if (PickedClass is not ClassId id) return;
        float scale = MathF.Min(1f, (_detailFont.LineSpacing - 2f) / _icons.Size);
        foreach ((SkillDefinition skill, float y, bool locked, _) in SkillRows(id))
            _icons.Draw(batch, skill.Id, new Vector2(DetailColumn.Left, y + 2), scale, (locked ? Color.Gray * 0.45f : Color.White) * alpha);
    }

    /// <summary>Where each of the picked class's seven skills goes, and whether its rank is still to come for the picked person.</summary>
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

    /// <summary>Where the skills start, under the class's name, role and training.</summary>
    private float SkillsTop() => DetailColumn.Top + _font.LineSpacing + _detailFont.LineSpacing * 4 + 8;

    // Drawing.

    /// <summary>The trainer's name and place (or CLASSES and whose), and the party's gold.</summary>
    private void DrawHeader(SpriteBatch batch, float alpha)
    {
        float top = Panel.Top + FormPanel.Padding;
        string title = _trainer?.Name.ToUpperInvariant() ?? "CLASSES";
        string under = _trainer?.Place ?? "Switch any time outside a fight. Ranks stay with the class.";
        Text.Draw(batch, _font, title, Panel.Center.X, top, Palette.Heading * alpha, Palette.FormShadow * alpha, centred: true);
        Text.Draw(batch, _detailFont, under, Panel.Center.X, top + _font.LineSpacing, Palette.Note * alpha, Palette.FormShadow * alpha, centred: true);
        Text.Draw(batch, _detailFont, Gold(_game.Gold).ToUpperInvariant(), Panel.Right - FormPanel.Padding, top, Palette.Gold * alpha, Palette.FormShadow * alpha, rightAligned: true);
    }

    /// <summary>The party: each name, with their class and rank, and from a trainer whether they know the picked class.</summary>
    private void DrawWho(SpriteBatch batch, float alpha)
    {
        Text.Draw(batch, _detailFont, "WHO", WhoColumn.Left, WhoColumn.Top - _detailFont.LineSpacing - 4, Palette.Heading * alpha, Palette.FormShadow * alpha);
        for (int i = 0; i < _game.Party.Count; i++)
        {
            PartyMember member = _game.Party[i];
            Rectangle row = WhoRect(i);
            Color name = i == _member ? Palette.Torch : Palette.Bone;
            Text.Draw(batch, _detailFont, member.Name, row.Left + 12, row.Top + 6, name * alpha, Palette.Shadow * alpha, width: row.Width - 24);
            string what = $"{ClassCatalog.Get(member.Class).Name}, rank {member.Rank}";
            if (_trainer is not null && PickedClass is ClassId id)
                what = member.Knows(id) ? $"Knows it  ·  rank {member.RankIn(id)}" : what;
            Text.Draw(batch, _detailFont, what, row.Left + 12, row.Top + 6 + _detailFont.LineSpacing, Palette.Note * alpha, Palette.Shadow * alpha, width: row.Width - 24);
        }
    }

    /// <summary>The classes: each name and role, and its price, or the picked person's rank in it.</summary>
    private void DrawClasses(SpriteBatch batch, float alpha)
    {
        string heading = _trainer is not null ? "TEACHES" : $"{Member.Name.ToUpperInvariant()} KNOWS";
        Text.Draw(batch, _detailFont, heading, ClassColumn.Left, ClassColumn.Top - _detailFont.LineSpacing - 4, Palette.Heading * alpha, Palette.FormShadow * alpha);
        for (int i = 0; i < _classes.Count; i++)
        {
            Rectangle row = ClassRect(i);
            if (row.Bottom > Panel.Bottom - FormPanel.Padding) break;
            ClassDefinition kind = ClassCatalog.Get(_classes[i]);
            Color name = i == _picked ? Palette.Torch : Palette.Heading;
            Text.Draw(batch, _font, kind.Name, row.Left + 12, row.Top + 4, name * alpha, Palette.Shadow * alpha, width: row.Width - 24);

            string status;
            Color colour = Palette.Note;
            TrainerClass taught = Taught(kind.Id);
            if (Member.Class == kind.Id) (status, colour) = ($"Equipped  ·  rank {Member.Rank}", Palette.Gold);
            else if (Member.Knows(kind.Id)) status = $"Known  ·  rank {Member.RankIn(kind.Id)}";
            else if (taught is not null) (status, colour) = (taught.Price > 0 ? Gold(taught.Price) : "Free", Palette.Gold);
            else status = kind.Role;
            if (taught?.Trial is not null && !Member.Knows(kind.Id)) status += "  ·  and a trial";
            Text.Draw(batch, _detailFont, status, row.Left + 12, row.Top + 6 + _font.LineSpacing, colour * alpha, Palette.Shadow * alpha, width: row.Width - 24);
        }
    }

    /// <summary>The picked class: its name, role and hit points, what it's trained in, its seven skills, and the action line.</summary>
    private void DrawDetail(SpriteBatch batch, float alpha)
    {
        if (PickedClass is not ClassId id)
        {
            _actionArea = Rectangle.Empty;
            return;
        }
        ClassDefinition kind = ClassCatalog.Get(id);
        float x = DetailColumn.Left, y = DetailColumn.Top, width = DetailColumn.Width;

        Text.Draw(batch, _font, kind.Name.ToUpperInvariant(), x, y, Palette.Heading * alpha, Palette.Shadow * alpha);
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
        Text.Draw(batch, _detailFont, skills, x, SkillsTop() - _detailFont.LineSpacing - 4, Palette.Heading * alpha, Palette.Shadow * alpha);

        float bottom = 0f;
        SkillDefinition described = null;
        foreach ((SkillDefinition skill, float top, bool locked, int index) in SkillRows(id))
        {
            Color name = index == _skill ? Palette.Torch : locked ? Palette.Note : Palette.Bone;
            Text.Draw(batch, _detailFont, skill.Name, x + IconRoom, top, name * alpha, Palette.Shadow * alpha);
            Text.Draw(batch, _detailFont, locked ? $"RANK {OpensAtOf(id, skill)}" : Tag(skill), x + width, top, (locked ? Palette.Note : Palette.Gold) * alpha, Palette.Shadow * alpha, rightAligned: true);
            if (index == _skill) described = skill;
            bottom = top + _detailFont.LineSpacing;
        }

        // The picked skill's words under the list: left and right, or the mouse, pick which.
        if (described is not null)
        {
            List<string> rows = Text.Wrap(described.Description.Replace("⁺", string.Empty), _detailFont, width);
            float line = bottom + 6;
            for (int i = 0; i < Math.Min(DescriptionLines, rows.Count); i++)
            {
                string text = i == DescriptionLines - 1 && rows.Count > DescriptionLines ? rows[i].TrimEnd('.', ',', ' ') + "..." : rows[i];
                Text.Draw(batch, _detailFont, text, x, line, Palette.Narration * alpha, Palette.Shadow * alpha);
                line += _detailFont.LineSpacing;
            }
            bottom = line;
        }

        (string actionText, Color colour, _) = Action();
        float actionTop = Math.Max(bottom + 10, DetailColumn.Bottom - _detailFont.LineSpacing * 2);
        List<string> wrapped = Text.Wrap(actionText, _detailFont, width);
        _actionArea = new Rectangle((int)x, (int)actionTop, (int)width, _detailFont.LineSpacing * wrapped.Count);
        foreach (string row in wrapped)
        {
            Text.Draw(batch, _detailFont, row, x, actionTop, colour * alpha, Palette.Shadow * alpha);
            actionTop += _detailFont.LineSpacing;
        }
    }

    /// <summary>The rank a skill of a class's kit opens at.</summary>
    private static int OpensAtOf(ClassId id, SkillDefinition skill)
    {
        IReadOnlyList<SkillDefinition> kit = SkillCatalog.Kit(id).All;
        for (int i = 0; i < kit.Count; i++)
            if (kit[i] == skill) return OpensAt[i];
        return 1;
    }

    /// <summary>What a class is trained in, in a line: its armour, shields, and weapons.</summary>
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

    /// <summary>What a skill costs in a fight, like "BONUS · 20 FOCUS · 9 S".</summary>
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

    /// <summary>The line along the bottom of the screen: what's just happened, fading back to the keys.</summary>
    private void DrawBottomLine(SpriteBatch batch, float alpha)
    {
        if (_saying is not null && _sayingAge < SayingSeconds)
        {
            float shown = MathHelper.Clamp((SayingSeconds - _sayingAge) / SayingFade, 0f, 1f) * alpha;
            Text.DrawCentered(batch, _detailFont, _saying, HintTop, _sayingColour * shown, Palette.FormShadow * shown);
            return;
        }
        Text.DrawCentered(batch, _detailFont, _trainer is not null ? TrainerHint : ClassesHint, HintTop, Palette.Note * alpha, Palette.FormShadow * alpha);
    }

    /// <summary>Puts a line on the bottom of the screen for a few seconds.</summary>
    private void Say(string line, Color colour)
    {
        _saying = line;
        _sayingColour = colour;
        _sayingAge = 0f;
    }

    private static string Gold(int amount) => amount.ToString(CultureInfo.InvariantCulture) + " gold";
}
