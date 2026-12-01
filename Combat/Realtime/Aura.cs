namespace LegendQuest.Combat.Realtime;

/// <summary>
/// An aura on a fighter: its definition, source, time left, stacks, and remaining shield or uses.
/// </summary>
/// <remarks>The engine changes it; the screen only reads it for the aura rows (icon, timer, stacks, border by Beneficial).</remarks>
public sealed class Aura
{
    /// <summary>Creates an aura. Battle.ApplyAura puts it on someone.</summary>
    internal Aura(AuraDefinition definition, Fighter source, SkillDefinition skill, int startMs, int dc)
    {
        Definition = definition;
        Source = source;
        Skill = skill;
        StartMs = startMs;
        Dc = dc;
        Stacks = 1;
        Charges = definition.Charges;
    }

    /// <summary>The aura's definition.</summary>
    public AuraDefinition Definition { get; }

    /// <summary>Its id.</summary>
    public string Id => Definition.Id;

    /// <summary>Its name.</summary>
    public string Name => Definition.Name;

    /// <summary>True if it helps the bearer.</summary>
    public bool Beneficial => Definition.Beneficial;

    /// <summary>Who applied it, or null (a support, the room).</summary>
    public Fighter Source { get; internal set; }

    /// <summary>The source's id, or null.</summary>
    public string SourceId => Source?.Id;

    /// <summary>The skill that applied it, or null.</summary>
    public SkillDefinition Skill { get; }

    /// <summary>Fight time it was applied or last refreshed.</summary>
    public int StartMs { get; internal set; }

    /// <summary>Fight time it expires, or 0 if it doesn't.</summary>
    public int EndsAtMs { get; internal set; }

    /// <summary>Total duration from the last refresh, or 0 if it doesn't expire.</summary>
    public int TotalMs => EndsAtMs == 0 ? 0 : EndsAtMs - StartMs;

    /// <summary>Time left at a given fight time.</summary>
    public int RemainingMs(int now) => EndsAtMs == 0 ? 0 : System.Math.Max(0, EndsAtMs - now);

    /// <summary>Current stacks.</summary>
    public int Stacks { get; internal set; }

    /// <summary>Temporary HP left on a shield.</summary>
    public int Amount { get; internal set; }

    /// <summary>Uses left before it's gone (Mirror Image's images).</summary>
    public int Charges { get; internal set; }

    /// <summary>DC for saves against it.</summary>
    public int Dc { get; }

    /// <summary>Fight time of the next tick.</summary>
    internal int NextTickMs { get; set; }

    /// <summary>True if it's one of the source's concentration auras.</summary>
    internal bool Concentration { get; set; }

    /// <summary>True once it's removed, so loops can skip it before the sweep.</summary>
    internal bool Gone { get; set; }
}
