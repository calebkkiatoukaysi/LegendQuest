namespace LegendQuest.Combat.Realtime;

/// <summary>Lets the party AI control the leader, for the proof run that plays every story fight by itself.</summary>
/// <remarks>
/// When on, the AI thinks for the leader like everyone else on the party's side (Think only skips
/// the player-controlled fighter), and the screen stops sending the leader's commands. Nothing else
/// changes: the same seed and commands still give the same fight.
/// </remarks>
public sealed partial class Battle
{
    /// <summary>True if the party AI also controls the leader, like in the simulator.</summary>
    public bool LeaderAutoplay { get; set; }

    /// <summary>True if the player controls this fighter right now: the leader, while autoplay is off.</summary>
    private bool DrivenByPlayer(Fighter f) => f == Leader && !LeaderAutoplay;
}
