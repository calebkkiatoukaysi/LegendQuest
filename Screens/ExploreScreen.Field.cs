using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using LegendQuest.Characters;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;
using LegendQuest.World;

namespace LegendQuest.Screens;

/// <summary>
/// Field enemies: foes that stay in a wild room after the story passes it (EncounterCatalog.Field).
/// They have red names, you click one to fight, aggressive ones attack when you get close, and the
/// room refills a minute after they're beaten or when you come back.
/// </summary>
/// <remarks>
/// <para>
/// These are the other two ways into a fight from Story/11-combat.md §2.1. Field foes are room NPCs
/// (from the zone file or placed by EncounterCatalog), so the fight is the normal one: it starts where
/// everyone stands, the clicked foe (or the attacker) is your target, and auto attack walks you into
/// range. Beaten foes are gone for EncounterCatalog.FieldRespawnSeconds of play time; leaving and
/// coming back refills the room right away, like the game this loop is borrowed from.
/// </para>
/// <para>
/// Aggressive fields wait a moment after you enter a room or finish a fight, so you don't get pulled
/// straight back in, and they wait during conversations. The proof run's story visits don't trigger
/// them (those are scripted to the frame); its Arena stage turns aggro on (ProofFieldAggro).
/// </para>
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Seconds after entering a room or ending a fight before aggressive fields attack.</summary>
    private const float FieldCalmSeconds = 2f;

    /// <summary>Fields beaten in this room during this visit, by encounter id, with the play time they were beaten.</summary>
    private readonly Dictionary<string, double> _fieldCleared = new();

    /// <summary>Seconds left before aggressive fields can attack.</summary>
    private float _fieldCalm;

    /// <summary>Whether aggressive fields can attack in the proof run. Off for story visits, which are scripted to the frame; the Arena stage turns it on.</summary>
    internal static bool ProofFieldAggro { get; set; }

    /// <summary>Places field foes the zone file doesn't have and clears the beaten list, so entering a room refills its fields.</summary>
    /// <remarks>Called from EnterRoom after the zone file's NPCs are in _everyNpc and before RefreshPresence.</remarks>
    private void PlaceField()
    {
        _fieldCleared.Clear();
        _fieldCalm = FieldCalmSeconds;
        foreach (FieldGround ground in EncounterCatalog.GroundsIn(_zone.Id, _room.Id))
        {
            EncounterDefinition fight = EncounterCatalog.Get(ground.Encounter);
            foreach (FieldFoe foe in ground.Foes)
            {
                if (foe.At is not Vector2 at) continue;
                EnemyDefinition enemy = EnemyCatalog.Get(fight.Foes.First(line => line.Npc == foe.Npc).Enemy);
                var placed = new MapNpc(foe.Npc, enemy.Name, at / ZoneCatalog.RoomScale, Direction.Left, null, enemy.Creature is null ? enemy.Cast : null, null,
                    enemy.Creature, System.Array.Empty<string>(), null, 0f, ground.Presence);
                _everyNpc.Add(Dressed(new Npc(placed, _walk)));
            }
        }
    }

    /// <summary>The field an NPC belongs to, or null if they aren't a foe.</summary>
    private FieldGround FieldOf(Npc npc) => EncounterCatalog.GroundOf(_zone.Id, _room.Id, npc.Definition.Id);

    /// <summary>Whether an NPC is a field foe you can fight right now: in the room and no fight on.</summary>
    private bool Hostile(Npc npc) => !InCombat && _npcs.Contains(npc) && FieldOf(npc) is not null;

    /// <summary>Whether a field foe is gone for now, beaten here less than a minute of play time ago.</summary>
    private bool Resting(Npc npc) => FieldOf(npc) is FieldGround ground && _fieldCleared.ContainsKey(ground.Encounter);

    /// <summary>Starts a field fight with a foe: fight where everyone stands, that foe targeted, auto attack on.</summary>
    /// <param name="npc">The foe clicked, or the one that attacked.</param>
    private void Engage(Npc npc)
    {
        if (InCombat || _talking || FieldOf(npc) is not FieldGround ground) return;
        StopPath();
        StartFight(EncounterCatalog.Get(ground.Encounter));
        if (_battle?.Leader is not Fighter leader || _battle.Find(npc.Definition.Id) is not Fighter foe) return;
        _battle.Command(BattleCommand.Target(leader.Id, foe.Id));
        _battle.Command(BattleCommand.AutoAttack(leader.Id, true));
    }

    /// <summary>Updates fields each frame: respawns beaten ones after their minute, and lets aggressive ones attack if you're close. Returns true if a fight started.</summary>
    private bool UpdateField(GameTime gameTime)
    {
        _fieldCalm = System.MathF.Max(0f, _fieldCalm - (float)gameTime.ElapsedGameTime.TotalSeconds);

        if (_fieldCleared.Count > 0)
        {
            int before = _fieldCleared.Count;
            foreach (string id in _fieldCleared.Where(each => _game.PlaytimeSeconds - each.Value >= EncounterCatalog.FieldRespawnSeconds).Select(each => each.Key).ToList())
                _fieldCleared.Remove(id);
            if (_fieldCleared.Count != before)
            {
                RefreshPresence();
                _fieldCalm = FieldCalmSeconds;
            }
        }

        if (_fieldCalm > 0f || _talking || ProofSeed is not null && !ProofFieldAggro) return false;
        foreach (Npc npc in _npcs)
        {
            if (FieldOf(npc) is not { Aggressive: true } || Vector2.Distance(npc.Walker.Position, Leader.Position) > EncounterCatalog.AggroReach) continue;
            Engage(npc);
            return InCombat;
        }
        return false;
    }

    /// <summary>
    /// Records a won field fight. Its foes leave for a minute of play (or until you re-enter), instead of
    /// for the whole visit like story fight foes, and go back to their own spots so the field refills where it was.
    /// </summary>
    /// <remarks>Called from EndFight before room presence is worked out again. A lost field fight goes to the game-over screen, which loads the save from before it.</remarks>
    private void ClearedField()
    {
        _fieldCalm = FieldCalmSeconds;
        if (_encounter?.Kind != EncounterKind.Random) return;
        foreach (FieldGround ground in EncounterCatalog.GroundsIn(_zone.Id, _room.Id).Where(each => each.Encounter == _encounter.Id))
        {
            foreach (Npc npc in _everyNpc)
            {
                if (FieldOf(npc)?.Encounter != ground.Encounter) continue;
                npc.Walker.Release();
                npc.Walker.Position = npc.Definition.Feet;
                npc.Walker.Facing = npc.Definition.Facing;
                npc.Walker.IsWalking = false;
                npc.Walker.Opacity = 1f;
            }
            _fieldCleared[ground.Encounter] = _game.PlaytimeSeconds;
            foreach (FieldFoe foe in ground.Foes) _fallen.Remove($"{_room.Id}/{foe.Npc}");
        }
    }
}
