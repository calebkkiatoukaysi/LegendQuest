using System.Collections.Generic;
using LegendQuest.Rules;

namespace LegendQuest.Characters;

/// <summary>
/// A party member's starting point: name, class, look and kit.
/// </summary>
public sealed class Origin
{
    /// <summary>Their id. Saves store party members by this.</summary>
    public required string Id { get; init; }

    /// <summary>Display name.</summary>
    public required string Name { get; init; }

    /// <summary>Their class.</summary>
    public required ClassId Class { get; init; }

    /// <summary>How they look.</summary>
    public required CharacterLook Look { get; init; }

    /// <summary>Starting item ids if different from the class's starting kit, or null to use the class's. Used for companions' own weapons.</summary>
    public IReadOnlyList<string> Kit { get; init; }

    /// <summary>Starting kit for a class: their own kit if it's their own class, otherwise that class's starting kit.</summary>
    /// <param name="classId">The class, which the creation screen can change.</param>
    public IReadOnlyList<string> KitFor(ClassId classId) => Kit is not null && classId == Class ? Kit : ClassCatalog.Get(classId).StartingKit;

    /// <summary>A new party member from this origin with the class's recommended scores, their kit, and full HP.</summary>
    public PartyMember Create()
    {
        var member = new PartyMember
        {
            Id = Id,
            Name = Name,
            Class = Class,
            Scores = ClassCatalog.Get(Class).Recommended,
            Look = Look.Copy(),
        };
        member.PutOn(KitFor(Class));
        member.Hp = member.MaxHp;
        return member;
    }
}
