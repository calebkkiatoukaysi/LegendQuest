using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;
using LegendQuest.Story;
using LegendQuest.Tutorial;
using LegendQuest.World;
using SupportView = LegendQuest.Combat.Realtime.SupportView;

namespace LegendQuest.Screens;

/// <summary>
/// Support allies in a fight: their sprites behind the party, a banner over each with a ring filling
/// up to their next action, and their shot and net visuals.
/// </summary>
/// <remarks>
/// Story/11-combat.md §5.4. A support is drawn as whoever the encounter says (EncounterSupport.Figure):
/// a benched party member, an NPC in the room, or a sprite made for it (an origin, cast member, enemy,
/// creature, townsfolk sheet, or an NPC from another zone). They stand along the back edge of the
/// fight band behind the party (BattleArena.SupportSpot); room NPCs walk there, the rest fade in. The
/// banner says what it does, lights up briefly when it acts, and dims when a script stands it down.
/// The ring fills to its next turn, or to the end of a hold (Sera at the crystal). When it acts, the
/// sprite swings or shoots, an arrow flies if it shoots, and its name pops up; damage lands with the
/// arrow. Supports can't be hit, so nothing is drawn under them.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Height of a support's banner above its head, in screen pixels.</summary>
    private const int SupportBannerRise = 14;

    /// <summary>Gap kept between a support's banner or name and the HUD frames, in screen pixels.</summary>
    private const int HudClear = 6;

    /// <summary>Spacing between supports along the back edge, in world pixels.</summary>
    private const float SupportSpacing = 22f;

    /// <summary>How long a banner stays lit after the support acts, in ms.</summary>
    private const int SupportLitMs = 700;

    /// <summary>Support sprites by support id.</summary>
    private readonly Dictionary<string, WalkerSprite> _supportFigures = new();

    /// <summary>Original positions of room NPCs used as supports, so they can walk back.</summary>
    private readonly Dictionary<WalkerSprite, Vector2> _supportHomes = new();

    /// <summary>When each support shot lands, by target foe id, so the damage lands with it.</summary>
    private readonly Dictionary<string, float> _supportShot = new();

    /// <summary>A support banner for drawing: id, text, icon, whether it's lit, and ring progress.</summary>
    private sealed record SupportBannerView(string Id, string Line, Rectangle? Icon, bool Lit, float? Progress);

    /// <summary>Moves each support sprite to its spot behind the party. Room NPCs walk there; others fade in.</summary>
    private void PlaceSupports()
    {
        _supportFigures.Clear();
        _supportHomes.Clear();
        _supportShot.Clear();

        IReadOnlyList<SupportView> supports = _battle.Supports;
        Vector2 spot = ToScreen(_battle.Arena.SupportSpot);
        float ahead = Leader.Position.X >= spot.X ? -1f : 1f;
        for (int i = 0; i < supports.Count; i++)
        {
            if (SupportFigure(supports[i].Figure) is not WalkerSprite walker) continue;

            float x = Math.Clamp(spot.X + ahead * i * SupportSpacing, _battle.Arena.Left, _battle.Arena.Right);
            var stand = new Vector2(x, _room.BackEdgeAt(x) + BattleFloor.Inset);
            Direction facing = Leader.Position.X >= x ? Direction.Right : Direction.Left;
            _supportFigures[supports[i].Id] = walker;
            if (walker.Opacity <= 0f)
            {
                walker.Position = stand;
                walker.Facing = facing;
                ArriveIn(walker);
                continue;
            }

            if (!_benched.ContainsKey(walker)) _supportHomes[walker] = walker.Position;
            _benched.Remove(walker);
            WalkTo(walker, stand, facing, StandBackLeast, StandBackMost);
        }
    }

    /// <summary>Removes the supports. Room NPCs go back to where they stood; the rest leave with the other fight sprites.</summary>
    private void PackSupportsAway()
    {
        foreach ((WalkerSprite walker, Vector2 home) in _supportHomes)
        {
            walker.Position = home;
            walker.IsWalking = false;
            walker.Release();
        }
        foreach (WalkerSprite walker in _supportFigures.Values) walker.InFight = false;
        _supportHomes.Clear();
        _supportFigures.Clear();
        _supportShot.Clear();
    }

    /// <summary>The sprite for a support: a benched party member, a non-fighting room NPC, or a new sprite. Null if there's nobody to draw.</summary>
    /// <param name="figure">EncounterSupport.Figure.</param>
    private WalkerSprite SupportFigure(string figure)
    {
        var fighting = new HashSet<WalkerSprite>(_fighters.Values);
        int member = _game.Party.FindIndex(each => each.Id == figure);
        if (member >= 0 && !fighting.Contains(_walkers[member])) return _walkers[member];

        Npc standing = _npcs.Find(npc => (npc.Definition.Id == figure || npc.Definition.Cast == figure) && !fighting.Contains(npc.Walker));
        if (standing is not null) return standing.Walker;

        return MadeFigure(figure) is WalkerSprite made ? Spawn(made) : null;
    }

    /// <summary>Builds a sprite for a support who isn't in the room: an origin in their gear, cast member, enemy, creature, townsfolk sheet, or an NPC from another zone, using their imported sprite if they have one.</summary>
    private WalkerSprite MadeFigure(string figure)
    {
        if (Origins.Exists(figure)) return GuestWalker(figure);
        if (Cast.Get(figure) is CastMember cast && (cast.Look is not null || cast.Sheet is not null))
            return new WalkerSprite { Sheet = cast.Sheet is not null ? _content.Load<Texture2D>(Townsfolk.Texture(cast.Sheet)) : SheetFor(cast.Look), Art = ImportedArt.Get(figure) };
        if (EnemyCatalog.Exists(figure)) return EnemyWalker(EnemyCatalog.Get(figure));
        if (Creatures.Get(figure) is Creature creature) return new WalkerSprite { Shape = creature.Shape, Sheet = CreatureSheet(creature), Art = ImportedArt.Get(figure) };
        if (Townsfolk.Contains(figure)) return new WalkerSprite { Sheet = _content.Load<Texture2D>(Townsfolk.Texture(figure)), Art = ImportedArt.Get(figure) };

        foreach (ZoneDefinition zone in ZoneCatalog.All)
            foreach (RoomDefinition room in zone.Rooms)
                foreach (MapNpc npc in room.Npcs)
                    if (npc.Id == figure || npc.Cast == figure)
                        return new WalkerSprite { Shape = npc.Creature is null ? WalkerShape.Person : Creatures.Get(npc.Creature).Shape, Sheet = NpcSheet(npc), Art = ArtFor(npc) };
        return null;
    }

    /// <summary>All support banners for drawing: lit briefly when acting, ring filling to the next turn (or the end of a hold).</summary>
    /// <remarks>The text is their name, plus what they did only while lit. A long line showing the whole fight covered the middle of the screen.</remarks>
    private List<SupportBannerView> SupportBanners()
    {
        var views = new List<SupportBannerView>();
        foreach (SupportView support in _battle.Supports)
        {
            EncounterSupport definition = SupportOf(support.Id);
            bool lit = !support.Off && support.LastMs >= 0 && _battle.NowMs - support.LastMs < SupportLitMs;
            string line = Components.Realtime.HudKit.Caps(lit ? definition?.Ability?.Text ?? support.Name : support.Name);
            float? progress = null;
            if (support.Progress) progress = (float)_battle.SurviveShare;
            else if (!support.Off && definition?.Ability is not null && support.EveryMs > 0)
                progress = MathHelper.Clamp(1f - (support.NextMs - _battle.NowMs) / (float)support.EveryMs, 0f, 1f);
            views.Add(new SupportBannerView(support.Id, line, SupportIcon(definition?.Ability), lit, progress));
        }
        return views;
    }

    /// <summary>The encounter's support with this id, or null.</summary>
    private EncounterSupport SupportOf(string id)
    {
        foreach (EncounterSupport support in _encounter.Supports)
            if (support.Id == id) return support;
        return null;
    }

    /// <summary>Banner icon: a net for holding a foe, a bow for shooting, the spell icon for fire or light, a blade otherwise, none if it does nothing.</summary>
    private static Rectangle? SupportIcon(SupportAbility ability)
    {
        if (ability is null) return null;
        if (ability.Condition == ConditionId.Restrained) return CombatIcons.Ability(AbilityId.Entangle);
        if (ability.Condition is not null && ability.Damage.IsNone) return CombatIcons.Ability(AbilityId.Help);
        return ability.Type switch
        {
            DamageType.Piercing => CombatIcons.Ability("ranged-attack"),
            DamageType.Fire => CombatIcons.Ability(AbilityId.FireBolt),
            DamageType.Radiant => CombatIcons.Ability(AbilityId.SacredFlame),
            _ => CombatIcons.Ability(AbilityId.Attack),
        };
    }

    /// <summary>Where a support's banner goes over its sprite on screen, kept on screen and off the HUD frames.</summary>
    private Rectangle SupportBannerOver(WalkerSprite walker, SupportBannerView view)
    {
        Vector2 head = HeadOnScreen(walker);
        int width = _supportBanner.Width(view.Line);
        int extra = view.Progress is null ? 0 : SupportBanner.RingSize;
        int x = Math.Clamp((int)(head.X - (width + extra) / 2f), (int)Margin, Math.Max((int)Margin, LegendQuestGame.ScreenWidth - (int)Margin - width - extra));
        return ClearOfHud(new Rectangle(x, (int)(head.Y - SupportBannerRise - SupportBanner.Height), width + extra, SupportBanner.Height), extra);
    }

    /// <summary>Moves a box off any HUD frame it overlaps: below frames in the top half, above frames in the bottom half (the hotbar). Repeats if the move lands it on another frame, cast bar or aura row.</summary>
    /// <param name="box">The box, in screen pixels.</param>
    /// <param name="trim">Width the box keeps for itself (a banner's ring), taken off the result.</param>
    private Rectangle ClearOfHud(Rectangle box, int trim = 0)
    {
        if (_hudView is not null)
        {
            var covered = new List<Rectangle>(_hud.Covered(_hudView, true));
            for (int pass = 0; pass < 8; pass++)
            {
                Rectangle hit = covered.Find(frame => frame.Intersects(box));
                if (hit.IsEmpty) break;
                box.Y = hit.Center.Y < LegendQuestGame.ScreenHeight / 2 ? hit.Bottom + HudClear : hit.Top - HudClear - box.Height;
            }
        }
        box.Width -= trim;
        return box;
    }

    /// <summary>Where a support's name pops up when it acts, in world pixels: above its banner, on screen, or below the banner if above would hit a HUD frame.</summary>
    private Vector2 SupportNameAt(WalkerSprite by, string id, string name)
    {
        Vector2 size = _popups.WordSize(name);
        SupportBannerView view = SupportBanners().Find(each => each.Id == id);
        Rectangle banner = view is null ? Rectangle.Empty : SupportBannerOver(by, view);
        var at = view is null ? _camera.ToScreen(NumbersAt(by)) : new Vector2(banner.Center.X, banner.Top - HudClear);
        float half = size.X / 2f;
        at.X = Math.Clamp(at.X, Margin + half, Math.Max(Margin + half, LegendQuestGame.ScreenWidth - Margin - half));
        var word = new Rectangle((int)(at.X - half), (int)(at.Y - size.Y), (int)size.X, (int)size.Y);
        if (!banner.IsEmpty && _hudView is not null)
            foreach (Rectangle frame in _hud.Covered(_hudView, true))
                if (frame.Intersects(word))
                {
                    at.Y = banner.Bottom + HudClear + size.Y;
                    break;
                }
        return _camera.ToWorld(at);
    }

    /// <summary>Draws the banner art over the supports. Goes in the point-sampled screen batch.</summary>
    private void DrawSupportBannersArt(SpriteBatch spriteBatch, IReadOnlyList<SupportBannerView> views, float alpha)
    {
        foreach (SupportBannerView view in views)
        {
            if (!_supportFigures.TryGetValue(view.Id, out WalkerSprite walker) || walker.Opacity <= 0f) continue;
            _supportBanner.DrawArt(spriteBatch, SupportBannerOver(walker, view), view.Icon, view.Lit, view.Progress, walker.Opacity * alpha);
        }
    }

    /// <summary>Draws the banner text over the supports. Goes in the linear-sampled screen batch.</summary>
    private void DrawSupportBannersWords(SpriteBatch spriteBatch, IReadOnlyList<SupportBannerView> views, float alpha)
    {
        foreach (SupportBannerView view in views)
        {
            if (!_supportFigures.TryGetValue(view.Id, out WalkerSprite walker) || walker.Opacity <= 0f) continue;
            _supportBanner.DrawWords(spriteBatch, SupportBannerOver(walker, view), view.Line, view.Lit, walker.Opacity * alpha);
        }
    }

    /// <summary>Plays a support's action: the sprite swings or shoots at its target, an arrow flies if it shoots (damage lands with it), a net or buff appears if that's what it does, and its name pops up.</summary>
    private void CueSupport(BattleEvent happened)
    {
        EncounterSupport support = SupportOf(happened.ActorId);
        WalkerSprite on = FighterWalker(happened.TargetId);
        Lesson(TutorialCatalog.CombatAllies);
        if (support is null || !_supportFigures.TryGetValue(support.Id, out WalkerSprite by)) return;

        if (on is not null) by.Face(on.Position);
        string name = support.Name.ToUpperInvariant();
        _popups.Word(SupportNameAt(by, support.Id, name), name, Palette.Gold);
        SupportAbility ability = support.Ability;
        bool shoots = ability is not null && !ability.Damage.IsNone && Shoots(ability.Text);
        if (!shoots || on is null)
        {
            by.PlayMove(on is null ? "cast" : "auto-one-hand-1");
            if (on is not null && ability?.Condition is not null) _effects.Motes(ChestOf(on) - new Vector2(0f, 18f), new Point(18, 10), Palette.Bone, true);
            return;
        }

        by.PlayMove("auto-bow-1");
        Vector2 from = by.BonePosition("hand_near"), to = ChestOf(on);
        _effects.Launch(CombatStyle.Arrow, from, to, SupportFlightSeconds, null);
        Play("swing-bow", by, QuietVolume);
        if (happened.TargetId is string foe) _supportShot[foe] = _shownMs + SupportFlightSeconds * 1000f;
    }

    /// <summary>Whether a support shoots from where it stands (so an arrow flies): its text mentions an arrow, bow, bolt or crossbow.</summary>
    private static bool Shoots(string text)
    {
        if (text is null) return false;
        foreach (string word in ShotWords)
            if (text.Contains(word, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>Words in a support's text that mean it shoots.</summary>
    private static readonly string[] ShotWords = { "arrow", "bow", "bolt", "crossbow" };
}
