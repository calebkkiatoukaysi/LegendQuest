using System;
using Microsoft.Xna.Framework;
using LegendQuest.Combat;
using LegendQuest.Combat.Realtime;

namespace LegendQuest.Screens;

/// <summary>
/// Fight hooks for the proof run: let the party AI drive the leader, aim at a fighter, show the log,
/// close the end-of-fight panel, and judge how busy the screen is for picking a screenshot.
/// </summary>
/// <remarks>
/// It all goes through the player's code path. Aiming moves the proof run's fake mouse (ProofStep moves
/// it every frame) over a fighter and ProofClick in ExploreScreen.Proof clicks it. With autoplay on the
/// AI controls the leader (Battle.LeaderAutoplay), and the end panel closes itself after a while.
/// </remarks>
public partial class ExploreScreen
{
    /// <summary>Whether a fight is on.</summary>
    internal bool ProofInFight => InCombat;

    /// <summary>Whether the end-of-fight panel is showing.</summary>
    internal bool ProofFightOver => InCombat && _result.Showing;

    /// <summary>Lets the party AI control the leader too, so the fight plays itself.</summary>
    /// <param name="on">Whether autoplay is on.</param>
    /// <param name="speed">Speed multiplier over the fight clock, at least 1 (1 for the proof run's screenshots, so they show fights at the speed a player sees them).</param>
    internal void ProofAutoplay(bool on = true, float speed = 1f)
    {
        _proofAutoplay = on;
        _combatSpeed = FightClock * MathHelper.Max(speed, 1f);
        if (_battle is not null) _battle.LeaderAutoplay = on;
    }

    /// <summary>Drawn frames the proof run takes to play some fight time at the fight clock.</summary>
    /// <param name="fightSeconds">Fight time, in seconds.</param>
    private static int ProofFightFrames(float fightSeconds) => (int)MathF.Round(fightSeconds / ProofFrameSeconds / FightClock);

    /// <summary>Moves the fake mouse to the middle of a fighter's sprite.</summary>
    /// <param name="id">Fighter id: an origin id, a room NPC id, or a spawned foe's ("sea-wraith-1").</param>
    internal void ProofAimAtFighter(string id)
    {
        if (FighterWalker(id) is { } walker) ProofAimAt(walker.Position - new Vector2(0f, walker.Size.Y / 2f));
    }

    /// <summary>Id of the living foe nearest the leader, or null.</summary>
    internal string ProofNearestFoe() => _battle?.Leader is Fighter leader ? NearestFoe(leader)?.Id : null;

    /// <summary>Whether the leader has a target.</summary>
    internal bool ProofTargeted => _battle?.Leader?.Target is not null;

    /// <summary>Shows or hides the combat log, like L.</summary>
    internal void ProofShowLog(bool shown) => _log.Shown = shown;

    /// <summary>Closes the end-of-fight panel like Enter, once it's been up long enough.</summary>
    internal void ProofContinue()
    {
        if (_result.Ready) DismissResult();
    }

    /// <summary>How busy the fight looks this frame, for picking a screenshot: one per fighter mid-move plus one per floating number.</summary>
    private int ProofBusy()
    {
        int busy = 0;
        foreach (Fighter fighter in _battle.Fighters)
            if (fighter.Present && !fighter.IsOut && _fighters.TryGetValue(fighter.Id, out var walker) && walker.Move is { IsAction: true }) busy++;
        foreach (Fighter fighter in _battle.Fighters) busy += _popups.CountOver(fighter.Id);
        return busy;
    }
}
