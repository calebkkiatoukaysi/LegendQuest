using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components.Realtime;
using LegendQuest.Items;
using LegendQuest.Rules;

namespace LegendQuest.Components;

/// <summary>
/// The character sheet on the inventory's right page: ancestry, role and XP, the six ability scores
/// and saves, proficiency and attacks, and the class skills, with the picked one's cost and
/// description under them.
/// </summary>
/// <remarks>
/// Numbers come from the same places combat uses (CombatStats, LevelTable, SkillCatalog), so they
/// always match. The skills sit in two columns so all seven fit with room under them for the picked
/// one's cost and description; keys or the mouse pick one. Level and class aren't repeated here,
/// since they're under the name on the left. Anything that still doesn't fit is left off. Tiles draw
/// in a point-sampled batch, text in a linear one.
/// </remarks>
public class CharacterSheet
{
    /// <summary>Base spell save DC before proficiency and the casting modifier (5e).</summary>
    private const int SpellDcBase = 8;

    /// <summary>Gaps between score tiles, between sections and under a heading, in screen pixels.</summary>
    private const int TileGap = Ui.Tight;
    private const int SectionGap = Ui.Gap;
    private const int HeadingGap = 2;

    /// <summary>X offsets of the to-hit and damage columns from the sheet's left edge.</summary>
    private const float HitColumn = 220f;
    private const float DamageColumn = 330f;

    /// <summary>Separator between parts of a line.</summary>
    private const string Separator = "  ·  ";

    /// <summary>The six abilities in display order.</summary>
    private static readonly Ability[] Abilities = Enum.GetValues<Ability>();

    private readonly StatTiles _tiles = new();

    /// <summary>Skill icons, the same ones the hotbar uses.</summary>
    private readonly HudIcons _icons = new();

    /// <summary>Space before a skill name for its icon, the number of skill columns, and the gap between them, in screen pixels.</summary>
    private const int IconRoom = 30;
    private const int SkillColumns = 2;
    private const int ColumnGap = Ui.Section;
    private readonly List<(string Text, float X, float Y, Color Colour, bool Right)> _words = new();
    private readonly List<(Rectangle Tile, string Name, string Number, string Under)> _scores = new();

    /// <summary>The skills, left to right then down: each one's cell, whether it's still locked, and the rank that opens it.</summary>
    private readonly List<(Rectangle Row, SkillDefinition Skill, bool Locked, int Opens)> _abilities = new();

    private SpriteFont _detailFont;
    private Rectangle _area;
    private float _detailTop;
    private int _picked;

    /// <summary>Loads the fonts, tiles and skill icons.</summary>
    public void LoadContent(ContentManager content, GraphicsDevice device)
    {
        _tiles.LoadContent(content);
        _icons.LoadContent(content, device);
        _detailFont = content.Load<SpriteFont>("spectral-detail");
    }

    /// <summary>Lays out the sheet for a party member in the given screen area. Keeps the picked skill if it still exists.</summary>
    public void Show(PartyMember member, Rectangle area)
    {
        _area = area;
        _words.Clear();
        _scores.Clear();
        _abilities.Clear();

        float y = area.Top;
        y = LayOutHeader(member, y);
        y = LayOutScores(member, y + SectionGap);
        y = LayOutAttacks(member, y + SectionGap);
        LayOutAbilities(member, y + SectionGap);
        _picked = Math.Clamp(_picked, 0, Math.Max(0, _abilities.Count - 1));
    }

    /// <summary>Picks the first skill.</summary>
    public void PickFirst() => _picked = 0;

    /// <summary>Moves the pick one skill across or one row up or down, stopping at the edges of the list.</summary>
    /// <param name="across">-1 left, 1 right, 0 neither.</param>
    /// <param name="down">-1 up, 1 down, 0 neither.</param>
    /// <returns>True if the pick moved.</returns>
    public bool Move(int across, int down)
    {
        int next = _picked + across + down * SkillColumns;
        if (next < 0 || next >= _abilities.Count || next == _picked) return false;
        _picked = next;
        return true;
    }

    /// <summary>Picks the skill under the mouse, if any.</summary>
    /// <returns>True if the pick changed.</returns>
    public bool PickAt(Point point)
    {
        for (int i = 0; i < _abilities.Count; i++)
        {
            if (!_abilities[i].Row.Contains(point) || i == _picked) continue;
            _picked = i;
            return true;
        }
        return false;
    }

    /// <summary>Draws the score tiles, the picked skill's row, and the skill icons. Use a point-sampled batch, before DrawWords.</summary>
    /// <param name="spriteBatch">The SpriteBatch to render with.</param>
    /// <param name="panel">The screen's panel art, for the picked row's fill.</param>
    /// <param name="alpha">Screen fade, 0 to 1.</param>
    public void DrawTiles(SpriteBatch spriteBatch, FormPanel panel, float alpha)
    {
        foreach ((Rectangle tile, _, _, _) in _scores) _tiles.DrawTile(spriteBatch, tile, alpha);

        // The picked skill's row, reaching a little past the text each side.
        if (_picked < _abilities.Count)
        {
            Rectangle picked = _abilities[_picked].Row;
            picked.Inflate(Ui.Tight, 0);
            panel.DrawRow(spriteBatch, picked, true, false, alpha);
        }

        // Skill icons, faded if the rank isn't reached yet.
        float scale = MathF.Min(1f, (_detailFont.LineSpacing - 2f) / _icons.Size);
        foreach ((Rectangle row, SkillDefinition skill, bool locked, _) in _abilities)
        {
            float drop = (row.Height - _icons.Size * scale) / 2f;
            _icons.Draw(spriteBatch, skill.Id, new Vector2(row.Left, MathF.Round(row.Top + drop)), scale, (locked ? Palette.Locked : Color.White) * alpha);
        }
    }

    /// <summary>Draws all the text, highlighting the picked skill and showing its description. Use a linear-sampled batch, after DrawTiles.</summary>
    public void DrawWords(SpriteBatch spriteBatch, float alpha)
    {
        foreach ((string text, float x, float y, Color colour, bool right) in _words)
            Text.Draw(spriteBatch, _detailFont, text, x, y, colour * alpha, Palette.Shadow * alpha, rightAligned: right);

        foreach ((Rectangle tile, string name, string number, string under) in _scores)
            _tiles.DrawWords(spriteBatch, tile, name, number, under, Palette.Gold, alpha);

        for (int i = 0; i < _abilities.Count; i++)
        {
            (Rectangle row, SkillDefinition skill, bool locked, _) = _abilities[i];
            Color colour = i == _picked ? Palette.Heading : locked ? Palette.Note : Palette.Bone;
            Text.Draw(spriteBatch, _detailFont, skill.Name, row.Left + IconRoom, row.Top, colour * alpha, Palette.Shadow * alpha,
                width: row.Width - IconRoom, dots: true);
        }

        if (_picked >= _abilities.Count) return;

        // Under the list: what the picked skill costs (or the rank that opens it), then what it does.
        (_, SkillDefinition picked, bool shut, int opens) = _abilities[_picked];
        float top = _detailTop;
        if (top + _detailFont.LineSpacing > _area.Bottom) return;
        Text.Draw(spriteBatch, _detailFont, shut ? $"OPENS AT RANK {opens}" : Tag(picked), _area.Left, top,
            (shut ? Palette.Note : Palette.Gold) * alpha, Palette.Shadow * alpha);
        top += _detailFont.LineSpacing;
        foreach (string row in Text.Wrap(picked.Description, _detailFont, _area.Width))
        {
            if (top + _detailFont.LineSpacing > _area.Bottom) break;
            Text.Draw(spriteBatch, _detailFont, row, _area.Left, top, Palette.Narration * alpha, Palette.Shadow * alpha);
            top += _detailFont.LineSpacing;
        }
    }

    /// <summary>Lays out one line: ancestry and role (if it fits) on the left, XP to next level on the right.</summary>
    /// <returns>Y where the next section starts.</returns>
    private float LayOutHeader(PartyMember member, float y)
    {
        ClassDefinition kind = ClassCatalog.Get(member.Class);

        // The role is only shown if there's room beside the XP.
        string who = member.Look.Ancestry + Separator + kind.Role, next = ToNextLevel(member);
        if (_detailFont.MeasureString(who + Separator + next).X > _area.Width) who = member.Look.Ancestry.ToString();
        Word(who, _area.Left, y, Palette.Note);
        Word(next, _area.Right, y, Palette.Note, right: true);
        return y + _detailFont.LineSpacing;
    }

    /// <summary>Text like "480 XP TO LEVEL 3", or "HIGHEST LEVEL".</summary>
    private static string ToNextLevel(PartyMember member)
    {
        if (member.Level >= LevelTable.MaxLevel) return "HIGHEST LEVEL";
        int left = Math.Max(0, LevelTable.ToNext(member.Level) - member.Xp);
        return left.ToString(CultureInfo.InvariantCulture) + " XP TO LEVEL " + (member.Level + 1).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Lays out a tile per ability score, with the save bonus under it (gold if proficient).</summary>
    /// <returns>Y where the next section starts.</returns>
    private float LayOutScores(PartyMember member, float y)
    {
        int width = (_area.Width - TileGap * (Abilities.Length - 1)) / Abilities.Length;
        for (int i = 0; i < Abilities.Length; i++)
        {
            Ability ability = Abilities[i];
            var tile = new Rectangle(_area.Left + i * (width + TileGap), (int)y, width, _tiles.TallHeight);
            _scores.Add((tile, CombatStats.Abbreviation(ability), member.Scores[ability].ToString(CultureInfo.InvariantCulture),
                ItemReadout.Signed(member.Scores.Modifier(ability))));

            int save = CombatStats.SaveBonus(member, ability);
            bool trained = save != member.Scores.Modifier(ability);
            Word("SAVE " + ItemReadout.Signed(save), tile.Center.X, tile.Bottom, trained ? Palette.Gold : Palette.Note, centred: true);
        }
        return y + _tiles.TallHeight + _detailFont.LineSpacing;
    }

    /// <summary>Lays out proficiency, main and off-hand attacks, spell attack and DC, and an untrained armor warning.</summary>
    /// <returns>Y where the next section starts.</returns>
    private float LayOutAttacks(PartyMember member, float y)
    {
        Word("TO HIT", _area.Left + HitColumn, y, Palette.Note);
        Word("DAMAGE", _area.Left + DamageColumn, y, Palette.Note);
        int proficiency = LevelTable.Proficiency(member.Level);
        Word("PROFICIENCY " + ItemReadout.Signed(proficiency), _area.Right, y, Palette.Gold, right: true);
        y = Heading("ATTACKS", y);
        y = Attack(CombatStats.Weapon(member, EquipmentSlot.MainHand) ?? CombatStats.Unarmed(member.Scores, member.Level), y);
        if (CombatStats.Weapon(member, EquipmentSlot.OffHand) is AttackProfile offHand) y = Attack(offHand, y);

        if (CombatStats.CastingAbility(member) is Ability casting)
        {
            int modifier = member.Scores.Modifier(casting);
            Word("Spells (" + CombatStats.Abbreviation(casting) + ")", _area.Left, y, Palette.Bone);
            Word(ItemReadout.Signed(proficiency + modifier + CombatStats.SpellAttackBonus(member)), _area.Left + HitColumn, y, Palette.Gold);
            Word("Save DC " + (SpellDcBase + proficiency + modifier).ToString(CultureInfo.InvariantCulture), _area.Left + DamageColumn, y, Palette.Bone);
            y += _detailFont.LineSpacing;
        }

        if (CombatStats.ArmourUntrained(member))
        {
            Word("Untrained armour: disadvantage on attacks, no spells.", _area.Left, y, Palette.Ember);
            y += _detailFont.LineSpacing;
        }
        return y;
    }

    /// <summary>Lays out one attack row: name, to-hit and damage.</summary>
    /// <returns>Y where the next row starts.</returns>
    private float Attack(AttackProfile attack, float y)
    {
        string damage = attack.Damage + " " + attack.DamageType.ToString().ToLowerInvariant();
        if (!attack.Extra.IsNone) damage += " + " + attack.Extra + " " + attack.ExtraType.ToString().ToLowerInvariant();

        Word(attack.Name, _area.Left, y, Palette.Bone);
        Word(ItemReadout.Signed(attack.Bonus), _area.Left + HitColumn, y, Palette.Gold);
        Word(damage, _area.Left + DamageColumn, y, Palette.Bone);
        return y + _detailFont.LineSpacing;
    }

    /// <summary>Rank that unlocks each kit skill, in ClassKit.All order: auto, skill 1, skill 2, skill 3, ultimate, two passives.</summary>
    private static readonly int[] OpensAt =
    {
        1, 1, ClassRanks.Opens(ClassRanks.Skill2Rank), ClassRanks.Opens(ClassRanks.Skill3Rank), ClassRanks.Opens(ClassRanks.UltimateRank),
        ClassRanks.Opens(ClassRanks.PassiveRank), ClassRanks.Opens(ClassRanks.LastPassiveRank),
    };

    /// <summary>Lays out the class skills with icons and costs (locked ones show their unlock rank), plus rank and CP in the heading.</summary>
    private void LayOutAbilities(PartyMember member, float y)
    {
        int points = member.PointsIn(member.Class);
        string next = member.Rank >= ClassRanks.MaxRank ? "HIGHEST RANK"
            : $"{ClassRanks.PointsFor(member.Rank + 1) - points} CP TO RANK {member.Rank + 1}";
        Word(next, _area.Right, y, Palette.Note, right: true);
        y = Heading($"SKILLS  ·  RANK {member.Rank}  ·  {points} CP", y);
        IReadOnlyList<SkillDefinition> kit = SkillCatalog.Kit(member.Class).All;
        int width = (_area.Width - ColumnGap * (SkillColumns - 1)) / SkillColumns, line = _detailFont.LineSpacing;
        for (int i = 0; i < kit.Count; i++)
        {
            SkillDefinition skill = kit[i];
            if (skill is null) continue;

            // Left to right, then down a row.
            int column = _abilities.Count % SkillColumns, row = _abilities.Count / SkillColumns;
            if (y + (row + 1) * line > _area.Bottom) break;
            int opens = i < OpensAt.Length ? OpensAt[i] : 1;
            _abilities.Add((new Rectangle(_area.Left + column * (width + ColumnGap), (int)y + row * line, width, line), skill, member.Rank < opens, opens));
        }
        int rows = (_abilities.Count + SkillColumns - 1) / SkillColumns;
        _detailTop = y + rows * line + Ui.Tight;
    }

    /// <summary>A skill's kind, Focus cost and cooldown, like "BONUS  ·  20 FOCUS  ·  12 S".</summary>
    private static string Tag(SkillDefinition skill)
    {
        var parts = new List<string>
        {
            skill.Kind switch
            {
                SkillKind.Auto => "AUTO ATTACK",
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

    /// <summary>Lays out a section heading.</summary>
    /// <returns>Y where the first row goes.</returns>
    private float Heading(string text, float y)
    {
        Word(text, _area.Left, y, Palette.Heading);
        return y + _detailFont.LineSpacing + HeadingGap;
    }

    /// <summary>Adds text to the sheet if it fits above the bottom of the area.</summary>
    private void Word(string text, float x, float y, Color colour, bool right = false, bool centred = false)
    {
        if (y + _detailFont.LineSpacing > _area.Bottom) return;

        float left = centred ? x - _detailFont.MeasureString(text).X / 2f : x;
        _words.Add((text, left, y, colour, right));
    }
}
