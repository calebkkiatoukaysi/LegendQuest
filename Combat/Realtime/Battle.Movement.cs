using System;
using System.Numerics;

namespace LegendQuest.Combat.Realtime;

/// <summary>Reach distances from 11-combat.md §2.2, in world pixels between two fighters' feet.</summary>
public static class Ranges
{
    /// <summary>Swords, axes, fists, claws, bites.</summary>
    public const float Melee = 30f;

    /// <summary>Spears, polearms, whips.</summary>
    public const float Reach = 42f;

    /// <summary>Thrown weapons, short spells.</summary>
    public const float Short = 100f;

    /// <summary>Bows, crossbows, most spells.</summary>
    public const float Long = 220f;

    /// <summary>Anywhere in the room.</summary>
    public const float Room = 100000f;

    /// <summary>Pixels for a skill range.</summary>
    public static float Of(SkillRange range) => range switch
    {
        SkillRange.Melee => Melee,
        SkillRange.Reach => Reach,
        SkillRange.Short => Short,
        SkillRange.Long => Long,
        SkillRange.Room => Room,
        SkillRange.Self => 0f,
        _ => Melee,
    };

    /// <summary>A weapon's reach in pixels: melee, reach, or long for ranged weapons.</summary>
    /// <param name="reach">The weapon's reach, from its properties or stat block.</param>
    public static float Of(LegendQuest.Reach reach) => reach switch
    {
        LegendQuest.Reach.Reach => Reach,
        LegendQuest.Reach.Ranged or LegendQuest.Reach.AnyRow => Long,
        _ => Melee,
    };
}

/// <summary>Walking, reach, facing, and keeping fighters from overlapping.</summary>
public sealed partial class Battle
{
    /// <summary>
    /// Personal space between two fighters' feet, as an ellipse: wide across the room, shallower in
    /// depth. A figure is about 30-40 px across the shoulders, so two at the same depth need most of
    /// that. Two a lane apart in depth draw one clearly behind the other. Big creatures widen it (full
    /// size across, half in depth).
    /// </summary>
    private const float PersonalAcross = 26f, PersonalDown = 20f;

    /// <summary>Extra width of personal space between two on the same side, since allies never need to be in reach of each other.</summary>
    private const float AllyRoom = 6f;

    /// <summary>Clear space a spot around a target needs. Bigger than personal space so a crowd fills free spots before getting pushed into taken ones.</summary>
    private const float SpotAcross = 34f, SpotDown = 24f;

    /// <summary>Depth gap between lanes around a target, before adding 60% of its size. A bit more than personal space so lanes don't push each other.</summary>
    private const float Lane = 22f;

    /// <summary>
    /// How much depth counts toward reach compared to width: half. On a side-on floor you can hit
    /// someone a lane in front or behind as easily as someone level but a bit further away, so
    /// attackers in the lanes can stand almost a full reach across instead of crowding in.
    /// </summary>
    private const float DepthReach = 0.5f;

    /// <summary>Share of their reach someone stands at from their target, so a nudge doesn't push them out of reach.</summary>
    private const float StandShare = 0.85f;

    /// <summary>Minimum share of their stand-off a melee fighter stands across from their target in any lane. Any closer and they're drawn over or under it.</summary>
    private const float Beside = 0.6f;

    /// <summary>Extra cost (in walk pixels) of a spot on the target's far side. Small, so a second attacker flanks instead of queuing behind the first.</summary>
    private const float FarSide = 10f;

    /// <summary>Cost of a spot inside a foe's filling marker. Higher than any walk or crowding, so nobody picks one.</summary>
    private const float InTheMarker = 400f;

    /// <summary>How often someone in reach but crowded looks for a freer spot, and how much crowding (Crowding's score) counts.</summary>
    private const int ResettleMs = 1000;
    private const float Crowded = 12f;

    /// <summary>How close to a goal counts as arrived.</summary>
    private const float Arrived = 1.5f;

    /// <summary>
    /// Two figures stand in a column when they're this close across and this close in depth. On a
    /// side-on floor a figure is taller than the floor is deep, so the one in front hides the one behind.
    /// </summary>
    internal const float ColumnAcross = 14f, ColumnDepth = 40f;

    /// <summary>How much standing in a column with someone counts (Crowding's score) when right in line with them. Less the further apart across.</summary>
    private const float Stacked = 30f;

    /// <summary>Whether two people's feet stand in a column (ColumnAcross, ColumnDepth), so one is drawn over the other.</summary>
    internal static bool InColumn(Vector2 a, Vector2 b) => MathF.Abs(a.X - b.X) < ColumnAcross && MathF.Abs(a.Y - b.Y) < ColumnDepth;

    /// <summary>A skill's reach for someone: the weapon's for a weapon skill, otherwise the skill's own.</summary>
    internal float RangeOf(Fighter f, SkillDefinition skill)
    {
        if (skill.Range == SkillRange.Weapon) return Ranges.Of(f.MainAttack.Reach);
        return Ranges.Of(skill.Range);
    }

    /// <summary>True if a skill reaches its target from where the user stands.</summary>
    public bool InReach(Fighter f, SkillDefinition skill, Fighter target)
    {
        if (skill.Target is SkillTarget.Self or SkillTarget.None || target is null || target == f || skill.Range == SkillRange.Room) return true;
        return Reaching(f.Position, target.Position) <= RangeOf(f, skill) + f.Size + target.Size;
    }

    /// <summary>Reach distance between two points: full distance across, DepthReach in depth.</summary>
    internal static float Reaching(Vector2 a, Vector2 b)
    {
        float across = b.X - a.X, down = (b.Y - a.Y) * DepthReach;
        return MathF.Sqrt(across * across + down * down);
    }

    /// <summary>Walks someone toward a target until within reach, to a free spot around it (SpotBy).</summary>
    internal void Approach(Fighter f, Fighter target, float reach)
    {
        if (target is null || target == f) return;
        SetGoal(f, SpotBy(f, target, reach));
    }

    /// <summary>
    /// Where someone should stand to reach a target in a side-on fight. In melee, on either side of the
    /// target in staggered depth lanes (level with it, then a lane in front and behind, a bit closer
    /// since depth counts half: Reaching). Round a big target each also has a step in, far enough
    /// across to be out of a column with someone at the first. At range, back on their own side at
    /// about 4/5 of their reach, in lanes at three distances. Each spot is scored by walk distance, a
    /// small cost for the far side, crowding (Crowding, which counts standing in a column), and a big
    /// cost for being in a foe's marker. The cheapest wins. The spot they're already heading to gets a
    /// small discount so they don't flip between two, and with <paramref name="here"/> their current
    /// position is a free option too. The result: the first attacker stands level with the target,
    /// the second on the far side (or a step in, round a big one), the rest in the lanes. It's all
    /// math on positions, so it replays from the seed. Big targets have spots further out and lanes
    /// further apart.
    /// </summary>
    private Vector2 SpotBy(Fighter f, Fighter target, float reach, bool here = false)
    {
        Vector2 from = target.Position;
        float across = f.Position.X - from.X;
        int ownSide = MathF.Abs(across) > 0.5f ? MathF.Sign(across) : (f.Side == Side.Party ? -1 : 1);
        float lane = Lane + target.Size * 0.6f;
        float stand = StandOff(f, target, reach, out bool melee);
        float beside = melee ? stand * Beside : 0f;

        Vector2 best = from + new Vector2(ownSide * stand, 0f);
        float bestCost = float.MaxValue;
        if (here)
        {
            best = f.Position;
            bestCost = Crowding(f, target, f.Position, beside) + (DangerAt(f, f.Position) is not null ? InTheMarker : 0f);
        }
        void Consider(Vector2 spot, bool farSide)
        {
            Vector2 kept = Arena.Clamp(spot);
            float cost = Vector2.Distance(f.Position, kept) * 0.35f + Vector2.Distance(spot, kept) * 3f + (farSide ? FarSide : 0f);
            if (f.Goal is Vector2 goal && Vector2.Distance(goal, kept) < 6f) cost -= 8f;
            cost += Crowding(f, target, kept, beside);
            if (DangerAt(f, kept) is not null) cost += InTheMarker;
            if (cost < bestCost)
            {
                bestCost = cost;
                best = kept;
            }
        }

        if (melee)
        {
            foreach (int side in new[] { ownSide, -ownSide })
                foreach (float down in new[] { 0f, lane, -lane })
                {
                    float reached = down * DepthReach;
                    float along = MathF.Sqrt(MathF.Max(0f, stand * stand - reached * reached));
                    if (along < beside) continue;
                    Consider(from + new Vector2(side * along, down), side != ownSide);
                    // Round a big target there's room for a step in, out of the column of anyone already standing there.
                    if (along - ColumnAcross >= beside) Consider(from + new Vector2(side * (along - ColumnAcross), down), side != ownSide);
                }
        }
        else
        {
            float own = Math.Clamp(f.Position.Y - from.Y, -stand * 0.5f, stand * 0.5f);
            foreach (float share in new[] { 1f, 0.85f, 1.12f })
                foreach (float down in new[] { own, own + lane, own - lane, own + lane * 2f, own - lane * 2f })
                {
                    float distance = stand * share, reached = down * DepthReach;
                    float along = MathF.Sqrt(MathF.Max(0f, distance * distance - reached * reached));
                    Consider(from + new Vector2(ownSide * along, down), false);
                }
        }
        return best;
    }

    /// <summary>Stand-off distance from a target: a bit inside reach, and past both bodies in melee. Also returns whether it's melee (reach weapon or less).</summary>
    private static float StandOff(Fighter f, Fighter target, float reach, out bool melee)
    {
        melee = reach <= Ranges.Reach + 1f;
        return MathF.Max(6f, MathF.Min(reach, 220f) * (melee ? StandShare : 0.8f)) + target.Size + (melee ? f.Size : 0f);
    }

    /// <summary>
    /// How crowded a spot is. Measures overlap with the space (SpotAcross by SpotDown, wider for big
    /// creatures) of everyone standing except the chooser and their target, using where they're
    /// walking to or else where they are. 0 when clear, up to 60 per fighter right on it, and up to
    /// Stacked more for standing in a column with them (InColumn), where one hides the other. In
    /// melee, up to 40 more for being closer than <paramref name="beside"/> across from the target,
    /// where the two would be drawn on top of each other.
    /// </summary>
    private float Crowding(Fighter f, Fighter target, Vector2 spot, float beside)
    {
        float cost = 0f;
        float off = MathF.Abs(spot.X - target.Position.X);
        if (off < beside) cost += 40f * (1f - off / beside);
        foreach (Fighter other in _fighters)
        {
            if (other == f || other == target || !other.IsStanding) continue;
            Vector2 at = other.Goal ?? other.Position;
            float sizes = f.Size + other.Size;
            float x = (spot.X - at.X) / (SpotAcross + sizes), y = (spot.Y - at.Y) / (SpotDown + sizes * 0.5f);
            float inside = x * x + y * y;
            if (inside < 1f) cost += 60f * (1f - inside);
            float apart = MathF.Abs(spot.X - at.X), column = ColumnAcross + sizes;
            if (apart < column && MathF.Abs(spot.Y - at.Y) < ColumnDepth + sizes * 0.5f) cost += Stacked * (1f - apart * apart / (column * column));
        }
        return cost;
    }

    /// <summary>Now and then moves someone who is in reach but crowded to a freer spot, if one is worth the walk (SpotBy, with staying put as an option).</summary>
    private void Resettle(Fighter f)
    {
        if (NowMs < f.ResettleAtMs) return;
        f.ResettleAtMs = NowMs + ResettleMs;
        Fighter target = f.Target;
        if (!f.AutoAttackOn || !f.Chase || f.Order is not null || f.Goal is not null || !CanMove(f)) return;
        if (target is null || !Hostile(f, target) || !target.IsStanding || !InReach(f, f.Auto, target) || Danger(f) is not null) return;
        float reach = RangeOf(f, f.Auto);
        float stand = StandOff(f, target, reach, out bool melee);
        if (Crowding(f, target, f.Position, melee ? stand * Beside : 0f) < Crowded) return;
        Vector2 spot = SpotBy(f, target, reach, here: true);
        if (Vector2.Distance(spot, f.Position) > 3f) SetGoal(f, spot);
    }

    /// <summary>Sets where someone is walking, and raises an event if it's somewhere new.</summary>
    internal void SetGoal(Fighter f, Vector2 goal)
    {
        goal = Arena.Clamp(goal);
        if (f.Goal is Vector2 old && Vector2.Distance(old, goal) < 4f) return;
        if (Vector2.Distance(f.Position, goal) < Arrived)
        {
            f.Goal = null;
            return;
        }
        f.Goal = goal;
        float speed = SpeedOf(f);
        Emit(new BattleEvent
        {
            Kind = BattleEventKind.Moved, ActorId = f.Id, Position = goal,
            DurationMs = speed <= 0f ? 0 : (int)(Vector2.Distance(f.Position, goal) / speed * 1000f),
        });
    }

    /// <summary>Current walk speed in world pixels per second: their speed, ±25% from auras, half if Slowed.</summary>
    internal float SpeedOf(Fighter f)
    {
        double pct = Sum(f, Stat.SpeedPct, default);
        float speed = f.WalkSpeed * (float)Math.Max(0.2, 1.0 + pct / 100.0);
        if (Has(f, ConditionId.Slowed)) speed *= 0.5f;
        return speed;
    }

    /// <summary>Takes a step toward their goal, if they can move.</summary>
    private void Walk(Fighter f)
    {
        if (f.Goal is not Vector2 goal) return;
        if (!CanMove(f)) return;
        Vector2 to = goal - f.Position;
        float distance = to.Length();
        float step = SpeedOf(f) * TickMs / 1000f;
        if (distance <= step || distance < Arrived)
        {
            f.Position = goal;
            f.Goal = null;
        }
        else f.Position = Arena.Clamp(f.Position + Steer(f, to / distance, distance) * step);
        if (MathF.Abs(to.X) > 0.5f && f.Action is null) f.Facing = to.X > 0 ? 1 : -1;
    }

    /// <summary>
    /// Walk direction toward the goal, bent up or down to go around anyone in the way (whose personal
    /// space the line crosses within the next 40 px, short of the goal). This makes going to a target's
    /// far side walk around it instead of into it. They go around on whichever side they're already
    /// on, or toward the goal's depth, or toward the middle of the floor.
    /// </summary>
    private Vector2 Steer(Fighter f, Vector2 heading, float distance)
    {
        if (distance < 8f) return heading;
        Vector2 goal = f.Goal ?? f.Position;
        float bend = 0f;
        foreach (Fighter other in _fighters)
        {
            if (other == f || !other.IsStanding) continue;
            Vector2 apart = other.Position - f.Position;
            float ahead = Vector2.Dot(apart, heading);
            if (ahead <= 0f || ahead > MathF.Min(40f, distance - 4f)) continue;
            Vector2 off = f.Position + heading * ahead - other.Position;
            float sizes = f.Size + other.Size;
            float x = off.X / (PersonalAcross + sizes), y = off.Y / (PersonalDown + sizes * 0.5f);
            float inside = x * x + y * y;
            if (inside >= 1f) continue;
            float way = MathF.Abs(off.Y) > 0.5f ? MathF.Sign(off.Y)
                : MathF.Abs(goal.Y - other.Position.Y) > 0.5f ? MathF.Sign(goal.Y - other.Position.Y)
                : other.Position.Y <= Arena.Middle.Y ? 1f : -1f;
            bend += way * (1f - inside);
        }
        if (bend == 0f) return heading;
        return Vector2.Normalize(heading + new Vector2(0f, Math.Clamp(bend, -1f, 1f) * 1.2f));
    }

    /// <summary>Turns someone to face a point.</summary>
    internal static void Face(Fighter f, Vector2 point)
    {
        float dx = point.X - f.Position.X;
        if (MathF.Abs(dx) > 0.5f) f.Facing = dx > 0 ? 1 : -1;
    }

    /// <summary>
    /// Pushes apart anyone inside someone else's personal space (PersonalAcross by PersonalDown, wider
    /// for big creatures). Each moves half, in a fixed order, straight out along the line between them
    /// to the ellipse's edge. Side by side pushes across; one behind the other pushes in depth, which
    /// is the shorter move.
    /// </summary>
    private void Separate()
    {
        for (int i = 0; i < _fighters.Count; i++)
        {
            Fighter a = _fighters[i];
            if (!a.IsStanding) continue;
            for (int j = i + 1; j < _fighters.Count; j++)
            {
                Fighter b = _fighters[j];
                if (!b.IsStanding) continue;
                float sizes = a.Size + b.Size;
                float wide = PersonalAcross + (a.Side == b.Side ? AllyRoom : 0f) + sizes, deep = PersonalDown + sizes * 0.5f;
                Vector2 apart = b.Position - a.Position;
                float x = apart.X / wide, y = apart.Y / deep;
                float inside = MathF.Sqrt(x * x + y * y);
                if (inside >= 1f) continue;
                Vector2 push = inside < 0.01f
                    ? new Vector2(0f, (j % 2 == 0 ? 1f : -1f) * deep / 2f)
                    : apart * ((1f / inside - 1f) / 2f);
                bool aFixed = !CanMove(a) || a.Size > b.Size;
                bool bFixed = !CanMove(b) || b.Size > a.Size;
                if (aFixed && bFixed) continue;
                if (aFixed) b.Position = Arena.Clamp(b.Position + push * 2f);
                else if (bFixed) a.Position = Arena.Clamp(a.Position - push * 2f);
                else
                {
                    a.Position = Arena.Clamp(a.Position - push);
                    b.Position = Arena.Clamp(b.Position + push);
                }
            }
        }
    }

    /// <summary>Moves someone to a point instantly (knockback, pull, dash), kept on the floor, and raises an event.</summary>
    internal void Shove(Fighter f, Vector2 to, BattleEventKind kind, Fighter by)
    {
        f.Position = Arena.Clamp(to);
        f.Goal = null;
        Emit(new BattleEvent { Kind = kind, ActorId = by?.Id, TargetId = f.Id, Position = f.Position });
        if (kind != BattleEventKind.Moved && f.Action is { InMotion: false }) Interrupt(f, kind == BattleEventKind.Pulled ? "pulled" : "knocked back");
    }
}
