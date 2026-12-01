using System;
using LegendQuest.Characters;
using LegendQuest.Save;
using LegendQuest.Story;

namespace LegendQuest.Dialogue;

/// <summary>
/// Something that must be true for a line to play or an option to be available: a flag, a meter or
/// two, your voice, who's in the party, your class, the act, a key item, or any one of several.
/// </summary>
/// <param name="Kind">What it checks.</param>
/// <param name="Id">The flag, meter, voice, party member, class or key item, by name. For a comparison, the meter that has to be higher.</param>
/// <param name="Amount">The number a meter or the act is checked against. For a comparison, 1 for greater than, 0 for greater or equal. Unused otherwise.</param>
public readonly record struct DialogueCondition(ConditionKind Kind, string Id, int Amount = 0)
{
    /// <summary>For a comparison, the meter Id is compared to. Null otherwise.</summary>
    public string Against { get; init; }

    /// <summary>For AnyOf, the conditions where one must be true. Null otherwise.</summary>
    public DialogueCondition[] Children { get; init; }

    /// <summary>A flag is set.</summary>
    public static DialogueCondition Is(string flag) => new(ConditionKind.Flag, flag);

    /// <summary>A flag isn't set.</summary>
    public static DialogueCondition Not(string flag) => new(ConditionKind.NotFlag, flag);

    /// <summary>A meter is at least this.</summary>
    public static DialogueCondition AtLeast(string meter, int amount) => new(ConditionKind.MeterAtLeast, meter, amount);

    /// <summary>A meter is below this.</summary>
    public static DialogueCondition Below(string meter, int amount) => new(ConditionKind.MeterBelow, meter, amount);

    /// <summary>Someone is in the party (not at camp and not away).</summary>
    public static DialogueCondition With(string origin) => new(ConditionKind.InParty, origin);

    /// <summary>Someone isn't in the party: at camp, away, or never recruited.</summary>
    public static DialogueCondition Without(string origin) => new(ConditionKind.NotInParty, origin);

    /// <summary>You speak in this voice.</summary>
    public static DialogueCondition Speaks(Voice voice) => new(ConditionKind.Voice, voice.ToString());

    /// <summary>You're this class.</summary>
    public static DialogueCondition IsClass(ClassId id) => new(ConditionKind.Class, id.ToString());

    /// <summary>The story is in this act, according to the act meter (set by each act's card).</summary>
    public static DialogueCondition InAct(int act) => new(ConditionKind.Act, Meters.Act, act);

    /// <summary>You have a key item.</summary>
    public static DialogueCondition Has(string item) => new(ConditionKind.HasItem, item);

    /// <summary>You don't have a key item.</summary>
    public static DialogueCondition Lacks(string item) => new(ConditionKind.LacksItem, item);

    /// <summary>One meter is greater than another ("a>b") or greater or equal ("a>=b"), like Kael's loyalty to the Soul-Bound against his loyalty to you.</summary>
    /// <remarks>Parsed here once. Anything that isn't meter, sign, meter is kept whole as the Id with nothing to compare, so Problem reports it at startup.</remarks>
    /// <param name="comparison">Two meter ids with &gt; or &gt;= between them, no spaces.</param>
    public static DialogueCondition Compare(string comparison)
    {
        int sign = comparison?.IndexOf('>') ?? -1;
        if (sign < 0) return new(ConditionKind.MeterCompare, comparison);

        bool orEqual = sign + 1 < comparison.Length && comparison[sign + 1] == '=';
        string right = comparison[(sign + (orEqual ? 2 : 1))..];
        return new(ConditionKind.MeterCompare, comparison[..sign], orEqual ? 0 : 1) { Against = right };
    }

    /// <summary>You have at least this much gold, for an option that costs some.</summary>
    public static DialogueCondition HasGold(int amount) => new(ConditionKind.GoldAtLeast, "gold", amount);

    /// <summary>Any one of these is true. A locked option using it shows what the first one needs.</summary>
    public static DialogueCondition AnyOf(params DialogueCondition[] conditions) => new(ConditionKind.AnyOf, null) { Children = conditions };

    /// <summary>Whether it's true in this game.</summary>
    public bool Holds(SaveData game) => Kind switch
    {
        ConditionKind.Flag => game.Flags.Contains(Id),
        ConditionKind.NotFlag => !game.Flags.Contains(Id),
        ConditionKind.MeterAtLeast => game.Meter(Id) >= Amount,
        ConditionKind.MeterBelow => game.Meter(Id) < Amount,
        ConditionKind.Voice => game.Voice.ToString() == Id,
        ConditionKind.InParty => game.InParty(Id),
        ConditionKind.Class => game.You.Class.ToString() == Id,
        ConditionKind.NotInParty => !game.InParty(Id),
        ConditionKind.MeterCompare => game.Meter(Id) - game.Meter(Against) >= Amount,
        ConditionKind.Act => game.Meter(Meters.Act) == Amount,
        ConditionKind.HasItem => game.Items.Contains(Id),
        ConditionKind.LacksItem => !game.Items.Contains(Id),
        ConditionKind.AnyOf => AnyHolds(game),
        ConditionKind.GoldAtLeast => game.Gold >= Amount,
        _ => throw new InvalidOperationException($"A condition can't look at {Kind}."),
    };

    /// <summary>What a greyed-out option says it needs, in capitals.</summary>
    /// <remarks>A comparison just says it's locked, since those meters are hidden.</remarks>
    public string Reason => Kind switch
    {
        ConditionKind.Voice or ConditionKind.Class => Id.ToUpperInvariant(),
        ConditionKind.MeterAtLeast => Id.ToUpperInvariant() + " " + Amount,
        ConditionKind.Act => "ACT " + Amount,
        ConditionKind.HasItem when KeyItems.Exists(Id) => KeyItems.Get(Id).Name.ToUpperInvariant(),
        ConditionKind.AnyOf when Children is { Length: > 0 } => Children[0].Reason,
        ConditionKind.GoldAtLeast => Amount + " GOLD",
        _ => "LOCKED",
    };

    /// <summary>What's wrong with it, or null if it's valid.</summary>
    /// <remarks>AnyOf has no Id, so it's checked first.</remarks>
    public string Problem() => Kind switch
    {
        ConditionKind.AnyOf => ChildProblem(),
        _ when string.IsNullOrWhiteSpace(Id) => "names nothing",
        ConditionKind.MeterAtLeast or ConditionKind.MeterBelow when !Meters.Exists(Id) => $"names a meter, {Id}, that doesn't exist",
        ConditionKind.Voice when !Enum.TryParse(Id, out Voice _) => $"names a voice, {Id}, that doesn't exist",
        ConditionKind.Class when !Enum.TryParse(Id, out ClassId _) => $"names a class, {Id}, that doesn't exist",
        ConditionKind.InParty or ConditionKind.NotInParty when !Origins.Exists(Id) => $"names {Id}, who has no origin",
        ConditionKind.MeterCompare when Against is null => $"compares {Id}, which isn't one meter > or >= another",
        ConditionKind.MeterCompare when !Meters.Exists(Id) => $"compares a meter, {Id}, that doesn't exist",
        ConditionKind.MeterCompare when !Meters.Exists(Against) => $"compares a meter, {Against}, that doesn't exist",
        ConditionKind.Act when Amount < Meters.Get(Meters.Act).Min || Amount > Meters.Get(Meters.Act).Max => $"names act {Amount}, which there isn't",
        ConditionKind.HasItem or ConditionKind.LacksItem when !KeyItems.Exists(Id) => $"names an item, {Id}, that doesn't exist",
        ConditionKind.GoldAtLeast when Amount < 1 => $"asks for {Amount} gold, and it has to be some",
        _ => null,
    };

    /// <summary>Whether any of an AnyOf's conditions is true.</summary>
    private bool AnyHolds(SaveData game)
    {
        foreach (DialogueCondition child in Children)
            if (child.Holds(game)) return true;
        return false;
    }

    /// <summary>What's wrong with an AnyOf: it's empty, or the first problem among its conditions.</summary>
    private string ChildProblem()
    {
        if (Children is null || Children.Length == 0) return "is any of nothing";
        foreach (DialogueCondition child in Children)
            if (child.Problem() is string problem) return $"is any of several, one of which {problem}";
        return null;
    }
}
