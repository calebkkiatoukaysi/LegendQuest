using System.Numerics;

namespace LegendQuest.Combat.Realtime;

/// <summary>
/// An order for a fighter, from the player for the leader or from the AI for everyone else.
/// </summary>
/// <remarks>
/// Commands are the only way to affect a fight. Battle.Command queues one and the next Step applies
/// it before anything else that tick, so the game and simulator get the same fight from the same
/// commands. A Use on an out-of-reach target walks into reach first. One that can't be done at all
/// (no Focus, on cooldown) is refused with a Denied event.
/// </remarks>
/// <param name="Kind">What to do.</param>
/// <param name="ActorId">Fighter id of who does it.</param>
/// <param name="TargetId">Fighter id of the target, or null.</param>
/// <param name="SkillId">The skill, for Use.</param>
/// <param name="Point">The destination, for MoveTo.</param>
/// <param name="On">On or off, for AutoAttack.</param>
public sealed record BattleCommand(CommandKind Kind, string ActorId, string TargetId = null, string SkillId = null, Vector2 Point = default, bool On = true)
{
    /// <summary>Picks a target (a foe to fight, an ally to heal), or clears it with null. Targeting a foe turns the auto attack on.</summary>
    public static BattleCommand Target(string actor, string target) => new(CommandKind.Target, actor, target);

    /// <summary>Walks to a point. Moving cancels a cast that has a cast time.</summary>
    public static BattleCommand MoveTo(string actor, Vector2 point) => new(CommandKind.MoveTo, actor, Point: point);

    /// <summary>Uses a skill on someone, or null to let the skill choose (target, nearest foe, most hurt ally, or self).</summary>
    public static BattleCommand Use(string actor, string skill, string target = null) => new(CommandKind.Use, actor, target, skill);

    /// <summary>Drinks the best healing potion in the bag.</summary>
    public static BattleCommand Potion(string actor) => new(CommandKind.Potion, actor);

    /// <summary>Uses the Soul-Link Strike on a foe (or the current target).</summary>
    public static BattleCommand SoulLink(string actor, string target = null) => new(CommandKind.SoulLink, actor, target);

    /// <summary>Turns the auto attack on or off.</summary>
    public static BattleCommand AutoAttack(string actor, bool on) => new(CommandKind.AutoAttack, actor, On: on);

    /// <summary>Helps a Downed ally up: a 2 s channel standing next to them.</summary>
    public static BattleCommand Help(string actor, string target) => new(CommandKind.Help, actor, target);

    /// <summary>Stops the current walk, queued skill or cast.</summary>
    public static BattleCommand Stop(string actor) => new(CommandKind.Stop, actor);
}

/// <summary>The kind of BattleCommand.</summary>
public enum CommandKind
{
    /// <summary>Pick a target.</summary>
    Target,

    /// <summary>Walk somewhere.</summary>
    MoveTo,

    /// <summary>Use a skill.</summary>
    Use,

    /// <summary>Drink a potion.</summary>
    Potion,

    /// <summary>The Soul-Link Strike.</summary>
    SoulLink,

    /// <summary>Turn the auto attack on or off.</summary>
    AutoAttack,

    /// <summary>Help a Downed ally up.</summary>
    Help,

    /// <summary>Stop.</summary>
    Stop,
}
