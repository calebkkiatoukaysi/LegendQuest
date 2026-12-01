using System.Collections.Generic;
using LegendQuest.Save;

namespace LegendQuest.Tutorial;

/// <summary>
/// The tutorial tips for one game: which were seen, whether tips are on, the current one, and the
/// queue.
/// </summary>
/// <remarks>
/// Draws nothing. TutorialPanel shows Current and asks for Next. A tip counts as seen as soon as it
/// shows, not when it's dismissed, so quitting with one on screen won't bring it back. Seen tips
/// are in the save (SaveData.Tips), so it's once per game, not per session, and a new game teaches
/// everything again. Tips that trigger at once queue up and show one at a time. One that's already
/// done before its turn (you already talked to someone) is dropped. A screen that shows tips makes
/// one of these with its game and settings, plus a TutorialPanel.
/// </remarks>
public sealed class Tutorials
{
    private readonly SaveData _game;
    private readonly Settings _settings;
    private readonly List<TutorialTip> _waiting = new();

    /// <summary>Whether the proof run has shown a tip for a picture. It shows even while tips are quiet.</summary>
    private bool _proofing;

    /// <summary>When true, no tip shows on its own regardless of settings. The proof run sets this so its pictures stay the same and nothing waits on a key press it can't make.</summary>
    public static bool Quiet { get; set; }

    /// <summary>Sets up the tips for a game.</summary>
    /// <param name="game">The game. Its save tracks which tips were seen.</param>
    /// <param name="settings">The settings, for the TUTORIAL TIPS option. Read every time so changes apply right away.</param>
    public Tutorials(SaveData game, Settings settings)
    {
        _game = game;
        _settings = settings;
    }

    /// <summary>Whether tips are on: TUTORIAL TIPS is on and it's not a proof run, or the proof run has shown one.</summary>
    public bool On => _proofing || (!Quiet && _settings.TutorialTips);

    /// <summary>The tip currently showing, or null.</summary>
    public TutorialTip Current { get; private set; }

    /// <summary>Current values for the tip slots, by slot name (like your class's Focus under "focus"). A screen sets this before the tip shows.</summary>
    public Dictionary<string, string> Filling { get; } = new();

    /// <summary>A tip's body with slots filled from Filling, or its defaults.</summary>
    public string Words(TutorialTip tip) => tip.Words(Filling);

    /// <summary>How many tips were seen this game, for the tip that says where they all are.</summary>
    public int SeenCount => _game.Tips.Count;

    /// <summary>Whether a tip was seen this game, or what it teaches was already done.</summary>
    public bool Seen(string tipId) => _game.Tips.Contains(tipId);

    /// <summary>Queues a tip, unless tips are off, it was seen, or it's already showing or queued. Safe to call every frame.</summary>
    /// <param name="tipId">The tip's id in TutorialCatalog.</param>
    /// <returns>True if it was queued.</returns>
    /// <exception cref="System.ArgumentException">No tip has that id, so there's a typo where it's called.</exception>
    public bool Show(string tipId)
    {
        TutorialTip tip = TutorialCatalog.Get(tipId);
        if (Quiet || !On || Seen(tipId) || Current == tip || _waiting.Contains(tip)) return false;

        _waiting.Add(tip);
        return true;
    }

    /// <summary>Marks what a tip teaches as done: it counts as seen, it's dismissed if showing, and dropped if queued.</summary>
    /// <remarks>Counted even with tips off, so turning them back on won't teach something you already know.</remarks>
    /// <param name="tipId">The tip's id in TutorialCatalog.</param>
    /// <exception cref="System.ArgumentException">No tip has that id.</exception>
    public void Complete(string tipId)
    {
        TutorialTip tip = TutorialCatalog.Get(tipId);
        _game.Tips.Add(tipId);
        _waiting.Remove(tip);
        if (Current == tip) Dismiss();
    }

    /// <summary>Shows the next queued tip if there's room, and marks it seen.</summary>
    /// <returns>The tip, or null if one is already showing, none are queued, or tips are off (which clears the queue).</returns>
    public TutorialTip Next()
    {
        if (!On)
        {
            Clear();
            return null;
        }
        if (Current is not null || _waiting.Count == 0) return null;

        Current = _waiting[0];
        _waiting.RemoveAt(0);
        _game.Tips.Add(Current.Id);
        return Current;
    }

    /// <summary>Dismisses the current tip: GOT IT, a click, or its timer running out.</summary>
    public void Dismiss()
    {
        Current = null;
        _proofing = false;
    }

    /// <summary>Dismisses the current tip and clears the queue, for when tips are turned off.</summary>
    public void Clear()
    {
        _waiting.Clear();
        Dismiss();
    }

    /// <summary>For the proof run, where tips are quiet: puts a tip first in the queue regardless of Quiet and settings so a picture can show its card. It's dismissed the normal ways.</summary>
    internal void ProofShow(string tipId)
    {
        TutorialTip tip = TutorialCatalog.Get(tipId);
        _waiting.Remove(tip);
        _waiting.Insert(0, tip);
        _proofing = true;
    }
}
