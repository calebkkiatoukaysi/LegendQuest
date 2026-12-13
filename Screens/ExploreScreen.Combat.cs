using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.Components;
using LegendQuest.Components.Realtime;
using LegendQuest.Dialogue;
using LegendQuest.Items;
using LegendQuest.Rules;
using LegendQuest.Story;
using LegendQuest.Tutorial;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Fights in the current room: starting one where everyone stands, and ending it with loot, XP, class
/// points, level-ups and the follow-up conversation, or the loss conversation for a losable fight, or
/// game over with the difficulty's options.
/// </summary>
/// <remarks>
/// <para>
/// There's no separate arena and nobody walks to a slot (Story/11-combat.md §2.1). A conversation ends
/// with DialogueEffect.Fight and the fight starts in place when it closes. The game autosaves first so
/// a lost fight can be retried. BattleRoster says who's in it. Everyone in the room fights from where
/// they stand (party, NPCs who turn hostile, guests present), and absent foes and guests appear at the
/// encounter's spots (BattleFloor builds the arena from the room's band and fight range). The Battle
/// gets the difficulty, story flags, bag, room darkness and sky, you as leader, and a seed (the proof
/// run's own, so its fights replay). During the fight exits, doors, triggers and scenes wait. Bystanders
/// step back to the back edge to watch a non-lethal fight, or leave by the nearest room edge for a
/// lethal one, and come back after. Benched party members step back and watch.
/// </para>
/// <para>
/// The rest is in other partials: CombatLoop steps the engine and places fighters, CombatCues plays
/// each event's visuals and sounds, CombatInput handles mouse and keys, CombatHudView builds the HUD
/// views, CombatDraw draws it, CombatCards is the hover card, CombatAllies has supports and guests,
/// CombatTutorial teaches it, and CombatProof drives it for the proof run. Party members never die
/// permanently: everyone gets up on 1 HP after a win or after losing a losable fight. A foe that dies
/// leaves the room for the rest of the visit; its presence flag keeps it gone after.
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Min and max time for bystanders to step out of the way or leave the room, and to come back after.</summary>
    private const float StandBackLeast = 0.35f;
    private const float StandBackMost = 1.6f;

    /// <summary>How far in from the back edge of the floor bystanders stand to watch, in world pixels.</summary>
    private const float StandBackInset = 1f;

    /// <summary>How far past the room's edge someone leaving a lethal fight walks, in world pixels, so they're off the floor.</summary>
    private const float EdgeOut = 24f;

    /// <summary>Fade-in time for someone appearing in a fight.</summary>
    private const float ArriveSeconds = 0.5f;

    /// <summary>Pause menu text during a fight, instead of the usual line.</summary>
    private const string NoSaving = "NO SAVING MID-FIGHT: THE AUTOSAVE IS FROM JUST BEFORE IT.";

    /// <summary>End panel headings.</summary>
    private const string VictoryHeading = "VICTORY";
    private const string DefeatHeading = "DEFEAT";

    /// <summary>The meter that darkens the world in Act 2, and the stage from which it counts as dark for skills that care (Story/05-script-act2.md).</summary>
    private const string EclipseMeter = "eclipse-stage";
    private const int EclipseDark = 3;

    /// <summary>Combat sprite sheets, and all the fight-only screen parts.</summary>
    private readonly CombatArt _combatArt = new();
    private readonly CombatEffects _effects = new();
    private readonly DamagePopups _popups = new();
    private readonly TurnBanner _banner = new();
    private readonly CombatLog _log = new();
    private readonly CombatCard _card = new();
    private readonly CombatHud _hud = new();
    private readonly SoulLinkSigil _sigil = new();
    private readonly SupportBanner _supportBanner = new();
    private readonly CombatResult _result = new();

    /// <summary>Every fighter's sprite by fight id: party walkers, NPCs who turned, and anyone who appeared.</summary>
    private readonly Dictionary<string, WalkerSprite> _fighters = new();

    /// <summary>Sprites for fighters who appeared from nowhere (foes, guests, supports). They aren't room NPCs, so the fight draws and updates them itself.</summary>
    private readonly List<WalkerSprite> _spawned = new();

    /// <summary>Room NPCs killed in a fight, as room/id. Kept out of their room for the rest of this zone visit (RefreshPresence skips them).</summary>
    private readonly HashSet<string> _fallen = new();

    /// <summary>Bystanders who stepped back or left the room, and where they stood, to go back to.</summary>
    private readonly Dictionary<Npc, Vector2> _standingBack = new();

    /// <summary>Benched party members, and where they stood.</summary>
    private readonly Dictionary<WalkerSprite, Vector2> _benched = new();

    /// <summary>Which way each sprite faces once it reaches its spot out of the fight's way.</summary>
    private readonly Dictionary<WalkerSprite, Direction> _restFacing = new();

    /// <summary>Names of party members who got back up after the fight, for a line each once the panel closes.</summary>
    private readonly List<string> _backUp = new();

    /// <summary>The current fight, or null.</summary>
    private Battle _battle;
    private EncounterDefinition _encounter;

    /// <summary>Difficulty for this fight: the setting (Balanced in the proof run), or Story if retrying on Story.</summary>
    private Difficulty _fightDifficulty;

    /// <summary>Encounter to start when the current conversation ends (set by OnDialogue), or null.</summary>
    private string _fightAfterTalk;

    /// <summary>The character you controlled before the fight, to switch back after.</summary>
    private int _leaderBeforeFight;

    /// <summary>Whether the combat sheets and components are loaded on this screen.</summary>
    private bool _combatLoaded;

    /// <summary>Whether the fight's end has been handled: the panel is up, or game over.</summary>
    private bool _fightEnded;

    /// <summary>Whether the fight was given to the party from the game-over screen (WIN THIS FIGHT), so it ends as a win regardless of the engine.</summary>
    private bool _handedWin;

    /// <summary>Whether a fight is on.</summary>
    private bool InCombat => _battle is not null;

    /// <summary>Whether the fight is won, or was given to the party.</summary>
    private bool FightWon => _handedWin || _battle?.Outcome == FightOutcome.Won;

    /// <summary>Starts the fight the save was made at, if it was saved as a fight start. Loading it restarts the fight.</summary>
    /// <returns>True if one started.</returns>
    private bool ResumeSavedFight()
    {
        if (InCombat || _game.Fight is not string id) return false;
        StartFight(EncounterCatalog.Get(id));
        return true;
    }

    /// <summary>Starts the fight the last conversation asked for, if any.</summary>
    private void StartAwaitedFight()
    {
        if (_fightAfterTalk is not string id) return;
        _fightAfterTalk = null;
        StartFight(EncounterCatalog.Get(id));
    }

    /// <summary>
    /// Starts a fight in this room where everyone stands: autosave, roster and positions, the arena from
    /// the room's floor, the Battle, supports to their spots and bystanders out of the way, battle music,
    /// and the fight's name banner.
    /// </summary>
    /// <param name="encounter">The fight.</param>
    private void StartFight(EncounterDefinition encounter)
    {
        if (InCombat) return;

        LoadCombat();
        Halt();
        StopPath();
        _banter = null;
        _banterNext = null;
        foreach (Npc npc in _npcs) npc.Arrive();
        foreach (WalkerSprite walker in _walkers) walker.IsWalking = false;
        _toast.Clear();
        _game.Fight = encounter.Id;
        if (!Autosave()) _toast.Show(AutosaveFailedLine);

        _encounter = encounter;
        _leaderBeforeFight = _game.Leader;
        _fighters.Clear();
        _spawned.Clear();
        _standingBack.Clear();
        _benched.Clear();
        _restFacing.Clear();
        _backUp.Clear();
        _fightEnded = false;
        _handedWin = false;
        _wonCued = false;
        _cooling.Clear();

        _fightDifficulty = RetryState.Start(encounter.Id, ProofSeed is null ? _audio.Settings.Mode : Difficulty.Balanced);
        bool Flag(string flag) => _game.Flags.Contains(flag);
        List<CombatantSetup> setups = BattleRoster.Build(encounter, encounter.Alone ? new[] { _game.LeaderMember } : _game.Party, Flag);

        // You lead as the player character; if you're benched, the first party member leads.
        string leaderId = setups.Any(each => each.Id == Origins.You && each.Member is not null && !each.Guest)
            ? Origins.You
            : setups.FirstOrDefault(each => each.Side == Side.Party && !each.Guest)?.Id;
        int leaderIndex = _game.Party.FindIndex(each => each.Id == leaderId);
        if (leaderIndex >= 0) _game.Leader = leaderIndex;

        // Everyone in the room fights from where they stand; the rest appear.
        for (int i = 0; i < setups.Count; i++)
        {
            WalkerSprite walker = FigureFor(setups[i]);
            _fighters[setups[i].Id] = walker;
            if (!_spawned.Contains(walker)) setups[i] = setups[i] with { At = ToEngine(walker.Position) };
        }
        for (int i = 0; i < _game.Party.Count; i++)
            if (!_fighters.ContainsKey(_game.Party[i].Id)) _benched[_walkers[i]] = _walkers[i].Position;

        BattleArena arena = BattleFloor.For(_room, Leader.Position, FoesStanding(setups));
        var rules = new BattleRules(_fightDifficulty, Flag, leaderId, _game.Bag)
        {
            Dark = _room.Dark || _game.Meter(EclipseMeter) >= EclipseDark,
            Outdoors = _room.Kind == RoomKind.Street,
        };
        ulong seed = ProofSeed is int proof ? (ulong)proof : (ulong)_random.NextInt64();
        _battle = new Battle(encounter, setups, rules, seed, arena);

        foreach (Fighter fighter in _battle.Fighters)
        {
            if (!_fighters.TryGetValue(fighter.Id, out WalkerSprite walker)) continue;
            Ready(walker, fighter);
            if (!fighter.Present) continue;
            walker.Position = ToScreen(fighter.Position);
            if (_spawned.Contains(walker)) ArriveIn(walker);
        }

        PlaceSupports();
        ClearTheFloor();
        ApplyFightSettings();

        _audio.BeginBattle(encounter.Music);
        _log.Clear();
        _popups.Clear();
        _effects.Clear();
        _hud.Reset();
        _result.Hide();
        _log.Add($"{encounter.Name.ToUpperInvariant()}: the fight begins.", Palette.Gold);
        if (_fightDifficulty != Difficulty.Balanced) _log.Add($"ON {_fightDifficulty.ToString().ToUpperInvariant()}.", Palette.Note);
        _banner.Show(encounter.Name.ToUpperInvariant(), BannerLine(encounter), encounter.Boss ? Palette.Ember : Palette.Gold);

        BeginLoop();
        BeginLessons();
    }

    /// <summary>Text under the fight's name banner: the win condition, if it isn't "beat every foe".</summary>
    private static string BannerLine(EncounterDefinition encounter)
    {
        if (encounter.SurviveSeconds > 0) return $"HOLD FOR {encounter.SurviveSeconds} SECONDS";
        if (encounter.YieldsAt > 0f || encounter.Nonlethal) return "TO YIELD, NOT TO THE DEATH";
        return encounter.Boss ? "A FIGHT FOR YOUR LIVES" : "TO ARMS";
    }

    /// <summary>Average position of the foes standing in the room, or null if there are none.</summary>
    private Vector2? FoesStanding(IReadOnlyList<CombatantSetup> setups)
    {
        Vector2 sum = Vector2.Zero;
        int count = 0;
        foreach (CombatantSetup setup in setups)
        {
            if (setup.Side != Side.Foes || setup.At is not System.Numerics.Vector2 at) continue;
            sum += ToScreen(at);
            count++;
        }
        return count == 0 ? null : sum / count;
    }

    /// <summary>Applies the fight's display settings, at the start and every frame (they can change from the pause menu): screen shake, hit flashes and damage numbers.</summary>
    private void ApplyFightSettings()
    {
        WalkerSprite.Flashes = _audio.Settings.HitFlashes;
        _effects.Shaker.Strength = _audio.Settings.Shake;
        _popups.Shown = _audio.Settings.DamageNumbers;
    }

    /// <summary>Gets a sprite ready to fight: combat stance and the weapon the engine gives it.</summary>
    private static void Ready(WalkerSprite walker, Fighter fighter)
    {
        walker.InFight = true;
        walker.WeaponKind = WeaponKinds.Clip(fighter.Form?.Weapon ?? fighter.WeaponKind);
        walker.ReadyStyle = fighter.ClassId is ClassId job
            ? ClassCatalog.Get(job).InterimKit.ToString().ToLowerInvariant() : null;
        walker.Facing = fighter.Facing < 0 ? Direction.Left : Direction.Right;
        walker.Release();
    }

    /// <summary>Fades in a sprite that just appeared, the way its kind arrives (Arrival).</summary>
    private void ArriveIn(WalkerSprite walker)
    {
        walker.Opacity = 0f;
        FadeTo(walker, 1f, ArriveSeconds);
        Arrival(walker);
    }

    /// <summary>Room point to engine point.</summary>
    private static System.Numerics.Vector2 ToEngine(Vector2 point) => new(point.X, point.Y);

    /// <summary>Engine point to room point.</summary>
    private static Vector2 ToScreen(System.Numerics.Vector2 point) => new(point.X, point.Y);

    /// <summary>The sprite for a fighter: a party walker, a room NPC who turns, a guest in the room, or a new one for a foe or guest who appears.</summary>
    private WalkerSprite FigureFor(CombatantSetup setup)
    {
        int member = _game.Party.FindIndex(each => each.Id == setup.Id);
        if (member >= 0 && setup.Side == Side.Party && !setup.Guest) return _walkers[member];

        if (setup.Side == Side.Foes)
        {
            EncounterFoe foe = FoeOf(setup.Id);
            if (foe?.Npc is string npcId) return Turning(npcId).Walker;
            return Spawn(EnemyWalker(EnemyCatalog.Get(foe?.Enemy ?? setup.Enemy.Id)));
        }

        Npc standing = _npcs.Find(npc => npc.Definition.Id == setup.Id || npc.Definition.Cast == setup.Id);
        return standing?.Walker ?? Spawn(GuestWalker(setup.Id));
    }

    /// <summary>The sprite for someone joining mid-fight: their existing one if they're in the fight or room, otherwise a new one.</summary>
    private WalkerSprite FigureForJoiner(Fighter fighter)
    {
        if (_fighters.TryGetValue(fighter.Id, out WalkerSprite known)) return known;
        WalkerSprite walker;
        if (fighter.Side == Side.Foes && fighter.Enemy is EnemyDefinition enemy) walker = Spawn(EnemyWalker(enemy));
        else if (fighter.Kind == FighterKind.Summon && fighter.Enemy is EnemyDefinition summoned) walker = Spawn(SummonWalker(summoned));
        else
        {
            Npc standing = _npcs.Find(npc => npc.Definition.Id == fighter.Id || npc.Definition.Cast == fighter.Id);
            walker = standing?.Walker ?? Spawn(GuestWalker(fighter.Id));
        }
        _fighters[fighter.Id] = walker;
        Ready(walker, fighter);
        return walker;
    }

    /// <summary>The encounter's entry for a foe, by fight id, or null.</summary>
    private EncounterFoe FoeOf(string id)
    {
        for (int i = 0; i < _encounter.Foes.Count; i++)
            if (FightRoster.FoeId(_encounter.Foes[i], i) == id) return _encounter.Foes[i];
        return null;
    }

    /// <summary>The room NPC a foe entry names, present or not. The fight brings them out regardless of flags, since the encounter needs them.</summary>
    /// <remarks>Throws if the room has no NPC with that id, which means a mistake in EncounterCatalog or the zone file (ZoneCatalog checks every encounter's NPCs are in one room).</remarks>
    private Npc Turning(string npcId)
    {
        Npc npc = _everyNpc.Find(each => each.Definition.Id == npcId)
            ?? throw new InvalidOperationException($"Encounter {_encounter.Id} has npc {npcId}, but room {_room.Id} of Zones/{_zone.Id}.txt has nobody called that.");
        if (!_npcs.Contains(npc)) _npcs.Add(npc);
        return npc;
    }

    /// <summary>Sets up a sprite that isn't a room NPC to fight: loads its shadow, hides it until it arrives, and lets the fight draw it.</summary>
    private WalkerSprite Spawn(WalkerSprite walker)
    {
        walker.LoadContent(_content);
        walker.Opacity = 0f;
        _spawned.Add(walker);
        return walker;
    }

    /// <summary>A sprite for a foe from its stat block: its creature or cast sheet, plus its imported sprite if it has one.</summary>
    private WalkerSprite EnemyWalker(EnemyDefinition enemy)
    {
        if (enemy.Creature is not null)
        {
            Creature creature = Creatures.Get(enemy.Creature);
            return new WalkerSprite { Shape = creature.Shape, Sheet = CreatureSheet(creature), Art = ImportedArt.Get(enemy.Id) };
        }

        CastMember cast = Cast.Get(enemy.Cast);
        Texture2D sheet = cast.Sheet is not null ? _content.Load<Texture2D>(Townsfolk.Texture(cast.Sheet)) : SheetFor(cast.Look);
        return new WalkerSprite { Sheet = sheet, Art = ImportedArt.Get(enemy.Id) };
    }

    /// <summary>A sprite for an ally a skill summons (the Watch, the Order's knights): their cast look, otherwise their stat block's.</summary>
    private WalkerSprite SummonWalker(EnemyDefinition enemy)
    {
        string look = enemy.Id switch
        {
            "watchman" => "watch",
            "gilded-order-knight" => "royal-guard",
            _ => null,
        };
        if (look is not null && MadeFigure(look) is WalkerSprite made) return made;
        return EnemyWalker(enemy);
    }

    /// <summary>A sprite for a guest not in the room: a companion in their origin gear, or a stat block's, plus their imported sprite if they have one.</summary>
    private WalkerSprite GuestWalker(string guest)
    {
        if (!Origins.Exists(guest)) return EnemyWalker(EnemyCatalog.Get(guest));

        PartyMember member = Origins.Create(guest);
        return new WalkerSprite { Sheet = SheetFor(member.Look, Paperdoll.GearOf(member)), Art = ImportedArt.For(member) };
    }

    /// <summary>Walks a sprite somewhere at walking speed, clamped between two durations, and turns it when it arrives.</summary>
    /// <returns>How long it takes.</returns>
    private float WalkTo(WalkerSprite walker, Vector2 to, Direction facing, float least, float most)
    {
        float seconds = Math.Clamp(Vector2.Distance(walker.Position, to) / WalkSpeed, least, most);
        Glide(walker, to, seconds);
        _restFacing[walker] = facing;
        return seconds;
    }

    /// <summary>Moves bystanders out of the way: to the back edge to watch a non-lethal fight, or out the nearest room edge for a lethal one. Benched party members step back either way.</summary>
    private void ClearTheFloor()
    {
        var fighting = new HashSet<WalkerSprite>(_fighters.Values);
        fighting.UnionWith(_supportFigures.Values);
        float middle = Leader.Position.X;

        foreach (Npc npc in _npcs)
        {
            if (fighting.Contains(npc.Walker) || npc.Definition.Aboard is not null) continue;
            _standingBack[npc] = npc.Walker.Position;
            Vector2 to = _encounter.Nonlethal ? StandBack(npc.Walker.Position) : OutOfTheRoom(npc.Walker.Position);
            Direction watching = npc.Walker.Position.X < middle ? Direction.Right : Direction.Left;
            WalkTo(npc.Walker, to, watching, StandBackLeast, StandBackMost);
        }

        foreach ((WalkerSprite walker, Vector2 home) in _benched)
        {
            if (fighting.Contains(walker)) continue;
            WalkTo(walker, StandBack(home), Direction.Right, StandBackLeast, StandBackMost);
        }
    }

    /// <summary>Everyone who moved out of the way walks back to where they stood, while the end panel is up.</summary>
    private void ComeBack()
    {
        foreach ((Npc npc, Vector2 home) in _standingBack) WalkTo(npc.Walker, home, npc.Walker.Facing, StandBackLeast, StandBackMost);
        foreach ((WalkerSprite walker, Vector2 home) in _benched) WalkTo(walker, home, walker.Facing, StandBackLeast, StandBackMost);
    }

    /// <summary>Where someone steps back to: the back edge of the floor behind them.</summary>
    /// <param name="feet">Their position, in world pixels.</param>
    private Vector2 StandBack(Vector2 feet) => new(feet.X, _room.BackEdgeAt(feet.X) + StandBackInset);

    /// <summary>Where someone leaves the room: just past the nearer end, at the same depth.</summary>
    /// <param name="feet">Their position, in world pixels.</param>
    private Vector2 OutOfTheRoom(Vector2 feet) => new(feet.X < _room.Width / 2f ? -EdgeOut : _room.Width + EdgeOut, feet.Y);

    /// <summary>A fighter's sprite by fight id, or null.</summary>
    private WalkerSprite FighterWalker(string id) => id is null ? null : _fighters.GetValueOrDefault(id);

    /// <summary>A fighter by id, or null.</summary>
    private Fighter FighterOf(string id) => _battle?.Find(id);

    /// <summary>Whether a room NPC died in a fight earlier this zone visit, so they stay gone.</summary>
    private bool Fallen(Npc npc) => _fallen.Contains(FallenKey(npc));

    /// <summary>Key for _fallen: room and NPC id, since room NPCs are recreated every time the room is entered.</summary>
    private string FallenKey(Npc npc) => $"{_room.Id}/{npc.Definition.Id}";

    /// <summary>Handles the end of the fight once everything has played: the end panel, or game over with the difficulty's options, or the loss panel for a losable fight. Bystanders come back while it's up.</summary>
    private void EndOfFight()
    {
        _fightEnded = true;
        ComeBack();

        if (FightWon)
        {
            RetryState.Won(_encounter.Id);
            _battle.ApplyToParty();
            var lines = new List<(string Text, Color Colour)>();
            AwardExperience(lines);

            (int gold, List<string> loot) = RollLoot();
            if (gold > 0) lines.Add(($"+{gold} GOLD", Palette.Gold));
            if (loot.Count > 0) lines.Add(("INTO THE BAG", Palette.Note));

            _audio.EndBattle(true);
            _result.Show(VictoryHeading, Palette.Gold, lines, loot);
            Lesson(TutorialCatalog.CombatVictory);
            return;
        }

        _battle.ApplyToParty();
        if (_encounter.Lost is null)
        {
            RetryState.Lost(_encounter.Id);
            // Stop the battle music and play the defeat jingle under the game-over screen.
            _audio.EndBattle(false);
            ScreenManager.AddScreen(new GameOverScreen(_encounter.Id, RetryState.Options(_encounter.Id, _fightDifficulty), ConcedeFight));
            return;
        }

        _audio.EndBattle(false);
        _result.Show(DefeatHeading, Palette.Ember, new[] { ("THE FIGHT IS LOST, BUT NOT THE STORY.", Palette.Bone) }, Array.Empty<string>());
    }

    /// <summary>WIN THIS FIGHT from the game-over screen: the fight is given to the party and the win plays out.</summary>
    private void ConcedeFight()
    {
        if (!InCombat) return;
        _handedWin = true;
        _fightEnded = false;
        _endClock = 0f;
    }

    /// <summary>Gives the fight's XP to the whole party and the campers, each at their own level (Leveling.AwardFight), and class points to everyone who fought (ClassRanks.AwardFight). Adds a panel line for each, and for each level or rank gained.</summary>
    /// <param name="lines">The panel's lines, to add to.</param>
    private void AwardExperience(List<(string Text, Color Colour)> lines)
    {
        int xp = LevelTable.FightXp(_encounter, _game.Party[0].Level);
        IReadOnlyList<string> levelled = Leveling.AwardFight(_encounter, _game.Party.Concat(_game.Camp));

        var fought = new List<PartyMember>();
        foreach (Fighter fighter in _battle.Fighters)
            if (fighter.Kind == FighterKind.Member && fighter.Member is PartyMember member) fought.Add(member);
        int points = ClassRanks.Award(_encounter.Kind);
        IReadOnlyList<string> ranked = ClassRanks.AwardFight(_encounter.Kind, fought);

        if (xp > 0) lines.Add(($"+{xp} XP", Palette.Gold));
        if (points > 0) lines.Add(($"+{points} CLASS POINTS", Palette.Gold));
        foreach (string line in levelled) lines.Add((line.ToUpperInvariant(), Palette.Heading));
        foreach (string line in ranked) lines.Add((line.ToUpperInvariant(), Palette.Heading));
        if (levelled.Count + ranked.Count > 0) Play(SoundKeys.LevelUp, null);
    }

    /// <summary>Rolls loot from every dead foe plus the fight's own treasure, adds gold stolen mid-fight and the party's share of the takings, and puts it all in the gold and bag.</summary>
    /// <returns>The gold, and every item (one entry each).</returns>
    private (int Gold, List<string> Loot) RollLoot()
    {
        int gold = 0;
        var loot = new List<string>();

        void Take(string table)
        {
            LootResult found = LootTableCatalog.Get(table).Roll(_random);
            gold += found.Gold;
            loot.AddRange(found.Items);
        }

        foreach (Fighter fighter in _battle.Fighters)
            if (fighter.Side == Side.Foes && fighter.IsDead && fighter.Enemy?.LootTable is string drops) Take(drops);
        if (_encounter.LootTable is string treasure) Take(treasure);

        // Pick Pocket and similar skills: a share of a foe's purse, whether or not it died.
        foreach ((string foe, int share) in _battle.Stolen)
            if (_battle.Find(foe)?.Enemy?.LootTable is string purse)
                gold += LootTableCatalog.Get(purse).Roll(_random).Gold * share / 100;
        gold += gold * _battle.GoldBonusPct / 100;

        Inventory bag = _game.Bag;
        foreach (string id in loot) bag.Add(id);
        _game.Gold += gold;
        return (gold, loot);
    }

    /// <summary>The panel was closed: packs the fight away, applies the difficulty's healing after a won story fight, and plays the follow-up conversation (or the loss one).</summary>
    private void DismissResult()
    {
        bool won = FightWon;
        _result.Hide();
        if (won && _encounter.Victory is string flag) _game.Flags.Add(flag);

        // Nobody dies permanently: anyone down gets up on 1 HP, then a won story fight heals by the
        // difficulty's amount.
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (fighter.Kind != FighterKind.Member || fighter.Member is not PartyMember member) continue;
            if (member.Hp <= 0)
            {
                member.Hp = 1;
                if (!_backUp.Contains(fighter.Name)) _backUp.Add(fighter.Name);
            }
            if (won && _encounter.Kind != EncounterKind.Random)
                member.Hp += DifficultyRules.HealAfterStoryFight(_fightDifficulty, member.Hp, member.MaxHp);
        }

        string then = won ? _encounter.Then : _encounter.Lost;
        EndFight();
        foreach (string name in _backUp) _toast.Show($"{name} is back on their feet");
        Converse(DialogueCatalog.Get(then), null);
    }

    /// <summary>Packs the fight away: dead removed from the room, supports gone or back in place, everyone standing again (bystanders back where they were), the party following you, and the zone's music.</summary>
    private void EndFight()
    {
        _game.Fight = null;
        foreach (Fighter fighter in _battle.Fighters)
        {
            if (fighter.Side != Side.Foes || !fighter.IsDead) continue;
            Npc npc = _npcs.Find(standing => standing.Walker == FighterWalker(fighter.Id));
            if (npc is not null) _fallen.Add(FallenKey(npc));
        }

        foreach (WalkerSprite walker in _fighters.Values)
        {
            walker.Release();
            walker.InFight = false;
            walker.WeaponKind = null;
            walker.IsWalking = false;
            if (!_spawned.Contains(walker)) walker.Opacity = 1f;
        }
        foreach ((Npc npc, Vector2 home) in _standingBack)
        {
            npc.Walker.Position = home;
            npc.Walker.IsWalking = false;
        }
        foreach ((WalkerSprite walker, Vector2 home) in _benched)
        {
            walker.Position = home;
            walker.IsWalking = false;
        }
        PackSupportsAway();

        _battle = null;
        _fighters.Clear();
        _spawned.Clear();
        _standingBack.Clear();
        _benched.Clear();
        _restFacing.Clear();
        _glides.Clear();
        _fades.Clear();
        _barks.Clear();
        _effects.Clear();
        _popups.Clear();
        _banner.Clear();
        EndLoop();
        _game.Leader = Math.Clamp(_leaderBeforeFight, 0, _walkers.Count - 1);

        _audio.PlaySong(_zone.Music);
        ClearedField();
        RefreshPresence();
        BuildNav();
        SeedTrail();
    }

    /// <summary>Opens the pause menu in a fight: no INVENTORY (gear can't change mid-fight), a line explaining there's no saving, and the difficulty locked.</summary>
    private void OpenCombatPause()
    {
        Halt();
        ScreenManager.AddScreen(new PauseMenuScreen(null, NoSaving, lockDifficulty: true));
    }

    /// <summary>Loads the combat sheets and components the first time a fight (or a scene's sigil) needs them.</summary>
    private void LoadCombat()
    {
        if (_combatLoaded) return;
        _combatLoaded = true;

        Texture2D pixel = ScreenManager.BlankTexture;
        _combatArt.LoadContent(_content);
        _effects.LoadContent(_content);
        _popups.LoadContent(_content);
        _banner.LoadContent(_content, pixel);
        _log.LoadContent(_content);
        _card.LoadContent(_content, pixel);
        _hud.LoadContent(_content, ScreenManager.GraphicsDevice, pixel);
        _supportBanner.LoadContent(_content, _combatArt);
        _sigil.LoadContent(_content, _combatArt);
        _result.LoadContent(_content, pixel);

        // A tip waits for the fight's banner to go, so the card never covers it.
        _tutorialPanel.Wait = () => InCombat && _banner.Left > 0f;
    }
}
