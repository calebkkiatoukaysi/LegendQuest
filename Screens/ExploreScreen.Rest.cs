using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using LegendQuest.Characters;
using LegendQuest.StateManagement;

namespace LegendQuest.Screens;

/// <summary>
/// HP regen between fights. Walking around gives back 1% of max HP every 2 s. Resting (R, outside a
/// fight) makes everyone kneel and get 5% back every second until they're full or you move.
/// </summary>
/// <remarks>
/// Story/11-combat.md §2.6. This is what makes fields (ExploreScreen.Field) replayable, since field
/// fights don't heal afterwards like story fights do. Resting stops when you walk, when someone talks
/// to you, or when a fight starts. Only party members regen; campers are already resting.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Regen while walking: interval in seconds and share of max HP.</summary>
    private const float RegenSeconds = 2f;
    private const float RegenShare = 0.01f;

    /// <summary>Regen while resting: interval in seconds and share of max HP.</summary>
    private const float RestSeconds = 1f;
    private const float RestShare = 0.05f;

    private readonly InputAction _rest = new(Array.Empty<Buttons>(), new[] { Keys.R }, true);

    /// <summary>Whether the party is resting, and time since the last tick.</summary>
    private bool _resting;
    private float _regenClock;

    /// <summary>R outside a fight starts or stops resting. Returns true if it used the key.</summary>
    private bool HandleRestInput(InputState input)
    {
        if (!_rest.Occurred(input) || InCombat || _talking) return false;
        if (_resting) StopResting();
        else StartResting();
        return true;
    }

    /// <summary>Puts the party down on one knee, if anyone is hurt.</summary>
    private void StartResting()
    {
        if (!AnyoneHurt())
        {
            _toast.Show("Nobody needs a rest");
            return;
        }
        StopPath();
        _resting = true;
        _regenClock = 0f;
        foreach (WalkerSprite walker in _walkers)
        {
            walker.IsWalking = false;
            walker.PlayClip("kneel");
        }
        _toast.Show("The party rests");
    }

    /// <summary>Stands everyone back up.</summary>
    private void StopResting()
    {
        if (!_resting) return;
        _resting = false;
        _regenClock = 0f;
        foreach (WalkerSprite walker in _walkers) walker.Release();
    }

    /// <summary>Ticks HP regen outside fights (faster while resting) and ends a rest that's finished or interrupted.</summary>
    private void UpdateRest(GameTime gameTime)
    {
        if (InCombat || _talking || _resting && Leader.IsWalking)
        {
            StopResting();
            if (InCombat) return;
        }

        float every = _resting ? RestSeconds : RegenSeconds;
        _regenClock += (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_regenClock < every) return;
        _regenClock -= every;

        float share = _resting ? RestShare : RegenShare;
        foreach (PartyMember member in _game.Party)
        {
            if (member.Hp <= 0 || member.Hp >= member.MaxHp) continue;
            member.Hp = Math.Min(member.MaxHp, member.Hp + Math.Max(1, (int)MathF.Round(member.MaxHp * share)));
        }

        if (_resting && !AnyoneHurt())
        {
            StopResting();
            _toast.Show("Everyone's rested");
        }
    }

    /// <summary>Whether anyone in the party is below max HP.</summary>
    private bool AnyoneHurt()
    {
        foreach (PartyMember member in _game.Party)
            if (member.Hp < member.MaxHp) return true;
        return false;
    }
}
