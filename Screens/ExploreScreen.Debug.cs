using System;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// Debug-build test keys. F9 switches the controlled character to the next class (all 25, in ClassId
/// order) and dresses them in its kit. F10 gives them the class points for the next rank.
/// Used to try class skills in a fight without playing up to them.
/// </summary>
/// <remarks>
/// In release builds HandleDebugInput does nothing. The changes get saved, so use a scratch game.
/// </remarks>
public partial class ExploreScreen
{
#if DEBUG
    private readonly InputAction _debugClass = new(Array.Empty<Buttons>(), new[] { Keys.F9 }, true);
    private readonly InputAction _debugRank = new(Array.Empty<Buttons>(), new[] { Keys.F10 }, true);

    /// <summary>F9 and F10 handling for the controlled character. Shows a line saying what changed. Returns true if one was pressed.</summary>
    private bool HandleDebugInput(InputState input)
    {
        PartyMember member = _game.LeaderMember;
        if (_debugClass.Occurred(input))
        {
            ClassId next = (ClassId)(((int)member.Class + 1) % Enum.GetValues<ClassId>().Length);
            member.Class = next;
            member.Learn(next);
            member.Equipment.Clear();
            member.PutOn(Origins.KitFor(member.Id, next));
            member.Hp = member.MaxHp;
            _walkers[_game.Leader].Sheet = SheetFor(member.Look, Paperdoll.GearOf(member));
            _toast.Show($"DEBUG: {member.Name} is a {Rules.ClassCatalog.Get(next).Name}, rank {member.Rank}");
            return true;
        }
        if (_debugRank.Occurred(input) && member.Rank < Combat.ClassRanks.MaxRank)
        {
            member.AddClassPoints(Combat.ClassRanks.PointsFor(member.Rank + 1) - member.PointsIn(member.Class));
            _toast.Show($"DEBUG: {member.Name} is {Rules.ClassCatalog.Get(member.Class).Name} rank {member.Rank}");
            return true;
        }
        return false;
    }
#else
    /// <summary>Does nothing in release builds.</summary>
    private bool HandleDebugInput(InputState input) => false;
#endif
}
